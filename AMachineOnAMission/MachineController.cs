using AMachineOnAMission.Extra;
using AMachineOnAMission.Utility;
using Il2CppSLZ.Marrow;
using Il2CppSLZ.Marrow.Warehouse;
using Il2CppUltEvents;
using LabFusion.Marrow.Integration;
using MelonLoader;
using UnityEngine;
using Debug = AMachineOnAMission.Utility.Debug;
using Object = UnityEngine.Object;

namespace AMachineOnAMission.Main
{
    [RegisterTypeInIl2Cpp]
    public class MachineController : MonoBehaviour
    {
        private List<HitCollector> hitCollectors = new();
        private List<ModifiedServo> modifiedServos = new();
        private List<ModifiedJoint> modifiedJoints = new();
        private List<UltEventHolder> ults = new();
        private List<LifeCycleEvents> lifeCycles = new();
        private List<RPCVariable> rpcVars = new();
        private List<RPCEvent> rpcEvents = new();
        private List<Rigidbody> physRBs = new();

        private RigManager rig;
        private Player_Health health;
        private RemapRig remapRig;
        private PhysicsRig physicsRig;
        private PhysTorso physTorso;
        private PhysHand lPhysHand;
        private PhysHand rPhysHand;
        private BaseController leftController;
        private BaseController rightController;
        private Haptor leftHaptor;
        private Haptor rightHaptor;
        private Func<bool> leftFistState;
        private Func<bool> rightFistState;
        private Rigidbody feet;
        private Vector2 smoothMovement = new();

        private Transform physRig;
        private Transform head;
        private Transform leftHand;
        private Transform rightHand;
        private float safeTimeScale => Mathf.Clamp(Time.timeScale, 0.001f, 1000);

        private float moveSpeed = 6;
        private float moveFastSpeed = 16;
        private float jumpCharge = 0;
        private float jumpPower = 0;
        private float acceleration = 0.1f;

        private bool isAMOAM = false;
        private bool wasAMOAM = false;
        private bool leftHolding = false;
        private bool rightHolding = false;
        private bool leftPunchCooldown = false;
        private bool rightPunchCooldown = false;

        private JointDrive extremeUpperJoint = new JointDrive()
        {
            m_PositionSpring = 100000000000,
            m_PositionDamper = 5000000,
            maximumForce = Mathf.Infinity
        };

        private JointDrive extremeLowerJoint = new JointDrive()
        {
            m_PositionSpring = 10000000000,
            m_PositionDamper = 50000000,
            maximumForce = Mathf.Infinity
        };

        private JointDrive extremeKnee = new JointDrive()
        {
            m_PositionSpring = 90000000,
            m_PositionDamper = 2000000,
            maximumForce = Mathf.Infinity
        };

        private string[] arms =
        {
            "ShoulderLf",
            "ElbowLf",
            "Hand (left)",
            "ShoulderRt",
            "ElbowRt",
            "Hand (right)"
        };

        private void AvatarSwitch()
        {
            Debug.Log("AVATAR IS NOW: " + rig._avatar.name.ToUpper());

            isAMOAM = rig._avatar.name.Contains("AMOAM_V3");

            if (!wasAMOAM && !isAMOAM) return;
            
            // STAT MODIFIERS

            health.curr_Health = isAMOAM ? Mathf.Infinity : 10;
            health.max_Health = isAMOAM ? Mathf.Infinity : 10;

            physicsRig._pelvisForceInternalMult = isAMOAM ? 1000000000 : 1;
            physicsRig._maxStepHeight = isAMOAM ? 5 : 1;
            physTorso._spineForceMult = isAMOAM ? 1000000000 : 1;

            // COMPONENT MODIFIERS

            if (!isAMOAM)
            {
                foreach (ModifiedServo ms in modifiedServos) { ms?.Reset(); }
                foreach (ModifiedJoint mj in modifiedJoints) { mj?.Reset(); }

                ults.Clear();
                rpcVars.Clear();
                rpcEvents.Clear();
                lifeCycles.Clear();
            }
            else
            {
                lPhysHand.maxTorque = Mathf.Infinity;
                lPhysHand._forceMultiplier = Mathf.Infinity;

                rPhysHand.maxTorque = Mathf.Infinity;
                rPhysHand._forceMultiplier = Mathf.Infinity;
                
                rig._avatar._strengthLower = 1000000000;
                rig._avatar._strengthUpper = 1000000000;
                rig._avatar._strengthGrip = 1000000000;
                rig._avatar._massTotal = 4000;

                Scheduler.Schedule(() =>
                {
                    SendRPC("Superstats");
                }, 0.3f);

                physicsRig.SetAvatar(rig._avatar);

                ults = new(gameObject.GetComponentsInChildren<UltEventHolder>());
                rpcVars = new(gameObject.GetComponentsInChildren<RPCVariable>());
                rpcEvents = new(gameObject.GetComponentsInChildren<RPCEvent>());
                lifeCycles = new(gameObject.GetComponentsInChildren<LifeCycleEvents>());

                foreach (Servo servo in physRig.GetComponentsInChildren<Servo>())
                {
                    JointDrive extremeJoint = servo.gameObject.name == "Knee" ? extremeKnee : extremeLowerJoint;

                    foreach (string part in arms)
                    {
                        if (servo.gameObject.name == part)
                        {
                            extremeJoint = extremeUpperJoint;

                            break;
                        }
                    }

                    modifiedServos.Add(new(servo));

                    servo.angularXDriveBase = extremeJoint;
                    servo.angularYZDriveBase = extremeJoint;
                    servo.xDriveBase = extremeJoint;
                    servo.yDriveBase = extremeJoint;
                    servo.zDriveBase = extremeJoint;
                }
            }

            wasAMOAM = isAMOAM;
        }

        public void Start()
        {
            // RIG COLLECTION
            Debug.Log("ATTACHING...");

            rig = transform.GetComponent<RigManager>();
            health = transform.GetComponent<Player_Health>();
            remapRig = transform.Find("RemapHeptaRig").GetComponent<RemapRig>();
            physRig = transform.Find("PhysicsRig");
            physicsRig = physRig.GetComponent<PhysicsRig>();
            head = physRig.Find("Head");
            feet = physRig.Find("Feet").GetComponent<Rigidbody>();
            leftHand = physRig.Find("Hand (left)");
            rightHand = physRig.Find("Hand (right)");
            physTorso = physRig.Find("Pelvis").GetComponent<PhysTorso>();
            leftController = transform.Find("VRControllerRig/TrackingSpace/ControllerLf").GetComponent<BaseController>();
            rightController = transform.Find("VRControllerRig/TrackingSpace/ControllerRt").GetComponent<BaseController>();
            leftHaptor = leftController.GetComponent<Haptor>();
            rightHaptor = rightController.GetComponent<Haptor>();
            lPhysHand = leftHand.GetComponent<PhysHand>();
            rPhysHand = rightHand.GetComponent<PhysHand>();

            physRBs = new(physRig.GetComponentsInChildren<Rigidbody>());
            
            Debug.Log("ATTACHED");

            // AVATAR SWITCH HOOK

            Differencer.Track(() => rig._avatar, AvatarSwitch);

            // COMPONENT APPLICATION

            foreach (Collider col in physRig.GetComponentsInChildren<Collider>())
            {
                HitCollector hc = col.gameObject.AddComponent<HitCollector>();

                hc.OnHit += (Collision hit, GameObject receiver) =>
                {
                    if (!isAMOAM || transform.root.Equals(hit.transform.root)) return;
                    
                    foreach (Rigidbody rb in hit.transform.root.GetComponentsInChildren<Rigidbody>())
                    {
                        rb.mass = Mathf.Min(rb.mass, 10);
                        rb.ResetInertiaTensor();
                    }

                    if (hit.rigidbody == null)
                    {
                        if (Vector3.Distance(hit.contacts[0].normal, Vector3.up) < 0.2f)
                        {
                            if (jumpPower - jumpCharge > 0.2f)
                            {
                                jumpPower = 0;
                                jumpCharge = 0;
                                
                                // LANDING FX
                            }
                        }

                        if (Vector3.Distance(hit.contacts[0].normal, Vector3.down) < 0.2f && jumpCharge > 0)
                        {
                            jumpCharge = -jumpCharge;
                        }
                    }
                    
                    if ((receiver.gameObject.name.Equals("Hand (left)") || receiver.gameObject.name.Equals("l_fingers_col")) && leftFistState() && !leftPunchCooldown)
                    {
                        if (hit.rigidbody != null) hit.rigidbody.velocity = leftHand.forward * 1000;

                        leftPunchCooldown = true;

                        InvokeUlt("LPFX");
                        SendRPC("LeftPunch");

                        leftHaptor.SENDHAPTIC(0.2f, 0.1f, 10, 3);

                        Scheduler.Schedule(() => leftPunchCooldown = false, 0.5f);
                    }

                    if ((receiver.gameObject.name.Equals("Hand (right)") || receiver.gameObject.name.Equals("r_fingers_col")) && rightFistState() && !rightPunchCooldown)
                    {
                        if (hit.rigidbody != null) hit.rigidbody.velocity = leftHand.forward * 1000;

                        rightPunchCooldown = true;

                        InvokeUlt("RPFX");
                        SendRPC("RightPunch");

                        rightHaptor.SENDHAPTIC(0.2f, 0.1f, 10, 3);

                        Scheduler.Schedule(() => rightPunchCooldown = false, 0.5f);
                    }
                };

                hitCollectors.Add(hc);
            }

            Hand leftHandGrip = leftHand.GetComponent<Hand>();
            Hand rightHandGrip = rightHand.GetComponent<Hand>();

            void ProcessGrip(ConfigurableJoint target, GameObject hand)
            {
                target.breakForce = Mathf.Infinity;
                target.breakTorque = Mathf.Infinity;

                foreach (ConfigurableJoint handJoint in hand.GetComponents<ConfigurableJoint>())
                {
                    if (handJoint.connectedBody.gameObject.Equals(target.gameObject))
                    {
                        Debug.Log("MODIFIED GRIP JOINT " + target.gameObject.name);

                        handJoint.breakForce = Mathf.Infinity;
                        handJoint.breakTorque = Mathf.Infinity;
                        handJoint.angularXMotion = ConfigurableJointMotion.Locked;
                        handJoint.angularYMotion = ConfigurableJointMotion.Locked;
                        handJoint.angularZMotion = ConfigurableJointMotion.Locked;

                        break;
                    }
                }
            }

            Differencer.Track(() => leftHandGrip._forearmJoint, () =>
            {
                if (!isAMOAM) return;
                
                leftHolding = leftHandGrip._forearmJoint != null;

                if (leftHolding) ProcessGrip(leftHandGrip._forearmJoint, leftHandGrip.gameObject);
            });

            Differencer.Track(() => rightHandGrip._forearmJoint, () =>
            {
                if (!isAMOAM) return;
                
                rightHolding = rightHandGrip._forearmJoint != null;

                if (rightHolding) ProcessGrip(rightHandGrip._forearmJoint, rightHandGrip.gameObject);
            });

            Differencer.Track(() => rightController.GetAButton(), () =>
            {
                if (!isAMOAM) return;
                
                if (rightController.GetAButton())
                {
                    jumpCharge = 0;
                    jumpPower = 0;
                }
                else
                {
                    if (jumpCharge > 0.3f) jumpPower = jumpCharge;
                }
            });

            leftFistState = () => leftController.GetPrimaryInteractionButton() && leftController.GetSecondaryInteractionButton() && !leftHolding;
            rightFistState = () => rightController.GetPrimaryInteractionButton() && rightController.GetSecondaryInteractionButton() && !rightHolding;

            Differencer.Track(() => leftFistState.Invoke(), () =>
            {
                if (!isAMOAM) return;

                SetLifeCycle("LeftFistFire", leftFistState());
                SendRPC("LeftFistFire", leftFistState());
            });

            Differencer.Track(() => rightFistState.Invoke(), () =>
            {
                if (!isAMOAM) return;
                
                SetLifeCycle("RightFistFire", rightFistState());
                SendRPC("RightFistFire", rightFistState());
            });

            Debug.Log("RIG COMPLETED");

            AvatarSwitch();
        }

        public void FixedUpdate()
        {
            if (!isAMOAM) return;

            // ================================ PERFECT MOVEMENT ================================ \\

            float speedMult = remapRig.travState == RemapRig.TraversalState.Walk ? moveSpeed : moveFastSpeed;

            bool moveMode = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.D);

            Vector2 inputMovement = new();

            if (moveMode)
            {
                inputMovement.y = (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0);
                inputMovement.x = (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
            }
            else
            {
                inputMovement.y = Input.GetAxisRaw("Vertical");
                inputMovement.x = Input.GetAxisRaw("Horizontal");
            }

            smoothMovement = Vector2.MoveTowards(smoothMovement, inputMovement.normalized, acceleration);

            Vector3 movement = Vector3.ProjectOnPlane(head.forward, Vector3.up) * smoothMovement.y + Vector3.ProjectOnPlane(head.right, Vector3.up) * smoothMovement.x;

            if (smoothMovement.magnitude > 0.01f) MoveRBs(movement * speedMult * Mathf.Max(1, jumpPower / 2) * (1 / safeTimeScale), new(1, 0, 1));
            
            // ================================ PERFECT VERTICALITY ================================ \\

            if (rightController.GetAButton())
            {
                jumpCharge += Time.fixedUnscaledDeltaTime * 5;
            }

            if (jumpPower > 0)
            {
                MoveRBs(Vector3.up * jumpCharge * (1 + jumpPower), Vector3.up);

                jumpCharge -= Time.fixedUnscaledDeltaTime * 10;

                if (jumpCharge < -jumpPower) jumpPower = 0;
            }
        }

        public void Update()
        {
            if (Input.GetKeyDown(KeyCode.M) && Input.GetKey(KeyCode.LeftControl))
            {
                rig.SwapAvatarCrate(new Barcode("AMOAM.AMOAM.Avatar.AMOAM"), true);
                rig.Teleport(rig.transform.Find("PhysicsRig/Chest").position);
            }
        }

        private void MoveRBs(Vector3 motion, Vector3 weight)
        {
            foreach (Rigidbody rb in physRBs)
            {
                rb.velocity = new(
                    Mathf.Lerp(rb.velocity.x, motion.x, weight.x),
                    Mathf.Lerp(rb.velocity.y, motion.y, weight.y),
                    Mathf.Lerp(rb.velocity.z, motion.z, weight.z)    
                );
            }
        }

        private void InvokeUlt(string name)
        {
            foreach (UltEventHolder ult in ults)
            {
                if (ult.gameObject.name.Equals(name)) ult.Invoke();
            }
        }

        private void SetLifeCycle(string name, bool state)
        {
            foreach (LifeCycleEvents lc in lifeCycles)
            {
                if (lc.gameObject.name.Equals(name)) lc.enabled = state;
            }
        }

        private void SendRPC(string name, object value)
        {
            foreach (RPCVariable rpc in rpcVars)
            {
                if (rpc.gameObject.name.Equals(name))
                {
                    switch (value.GetType().ToString())
                    {
                        case "System.Boolean":
                            ((RPCBool)rpc).SetValue((bool)value);

                            break;
                    }

                    break;
                }
            }
        }

        private void SendRPC(string name)
        {
            foreach (RPCEvent rpc in rpcEvents)
            {
                if (rpc.gameObject.name.Equals(name))
                {
                    rpc.Invoke();

                    break;
                }
            }
        }
    }
}
