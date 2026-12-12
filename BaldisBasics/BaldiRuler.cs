using Il2CppSLZ.Marrow;
using Il2CppSLZ.SFX;
using MelonLoader;
using UnityEngine;

namespace BaldisBasics
{
    [RegisterTypeInIl2Cpp]
    public class RulerController : MonoBehaviour
    {
        public static int rulerSpeed = 0;
        public static SimpleSFX slap;
        
        private static float teleportCooldown = 0;
        private static Vector3 origin = new(1.125f, 1.141f, 7);

        public static float maxMoveDistance = 4f;
        public static float minRulerCooldown = 0.5f;
        public static float maxRulerCooldown = 1.5f;
        public static float catchDistance = 1.5f;

        private Grip grip;
        private Difference gripChange;
        private Trigger trigger;
        private Transform? owner;
        private GameObject teleportHitbox;
        private bool active = false;
        private bool catchCooldown = false;
        private float cachedMoveSpeed = 2;

        private RigManager ownerRig => owner.GetComponent<RigManager>();
        private Transform ownerView => owner.Find("VRControllerRig/TrackingSpace/Headset");
        private RemapRig ownerRemap => owner.Find("RemapHeptaRig").GetComponent<RemapRig>();

        internal void OnEnable()
        {
            grip = transform.Find("Grip").GetComponent<Grip>();
            slap = transform.Find("Slap").GetComponent<SimpleSFX>();

            teleportHitbox = transform.Find("TeleportHitbox").gameObject;

            if (trigger == null)
            {
                trigger = transform.Find("HitTrigger").gameObject.AddComponent<Trigger>();
                trigger.OnHit = (Collider hit, GameObject receiver) =>
                {
                    if (!active || !BBCore.gameActive) return;

                    if (hit.transform == grip.GetHand().otherHand.transform && teleportCooldown <= 0 && BBCore.IsBaldi)
                    {
                        foreach (MeshCollider bsoda in FindObjectsOfType<MeshCollider>())
                        {
                            Transform spray = bsoda.transform.root;

                            MelonLogger.Msg("FOUND " + bsoda.name + " IS " + Vector3.Distance(spray.position, transform.position) + " METERS AWAY");

                            if (spray.gameObject.name.Equals("BSodaSpray") && Vector3.Distance(spray.position, transform.position) < 2) return;
                        }

                        teleportCooldown = Mathf.Lerp(maxRulerCooldown, minRulerCooldown, ((float)Mathf.Clamp(rulerSpeed, 0, 100)) / 100);
                        MelonLogger.Msg("RULER SPEED IS NOW " + rulerSpeed + " (" + teleportCooldown + " SECONDS)");

                        slap.SIMPLEPLAY();

                        Physics.Raycast(ownerView.position, ownerView.forward, out RaycastHit raycast, 500, 1);

                        Vector3 tp = Vector3.Scale(Vector3.MoveTowards(ownerView.position, raycast.point, maxMoveDistance), new Vector3(1, 0, 1));

                        GameObject tpHitbox = Instantiate(teleportHitbox, tp, Quaternion.identity);
                        tpHitbox.SetActive(true);

                        BBM.Broadcast("RULER_SLAP", LabFusion.Network.RelayType.ToOtherClients);

                        Scheduler.Schedule(() =>
                        {
                            ownerRig.Teleport(Vector3.Scale(tpHitbox.transform.position, new(1, 0, 1)));
                            
                            Destroy(tpHitbox);
                        }, 0.1f);
                    }
                };
            }

            gripChange = Differencer.Track(() => grip.GetHand(), () =>
            {
                active = grip.GetHand() != null && grip.GetHand().transform.root.GetComponent<RigManager>()._avatar.name.Contains("Baldi"); 

                if (active)
                {
                    owner = grip.GetHand().transform.root;

                    cachedMoveSpeed = Mathf.Max(2, ownerRemap.maxVelocity);

                    ownerRemap.maxVelocity = 0.01f;
                }
                else
                {
                    if (owner != null) ownerRemap.maxVelocity = cachedMoveSpeed;

                    owner = null;
                }
            });
        }

        internal void FixedUpdate()
        {
            teleportCooldown = Mathf.Max(0, teleportCooldown - Time.fixedDeltaTime);

            if (transform.position.y < -1)
            {
                transform.position = origin;
                transform.rotation = new();

                if (ownerRemap != null) ownerRemap.maxVelocity = cachedMoveSpeed;
            }

            if (owner != null && BBCore.IsBaldi && !catchCooldown)
            {
                foreach (BBPlayer player in BBPlayer.players)
                {
                    if (Vector3.Distance(player.chest.position, transform.position) < catchDistance && !player.hidden && player.alive && !player.avatar.Contains("Baldi"))
                    {
                        catchCooldown = true;

                        BBM.Broadcast("CATCH_PLAYER:" + (int)player.playerSlot);
                        
                        Scheduler.Schedule(() =>
                        {
                            catchCooldown = false;
                        }, 1);

                        break;
                    }
                }
            }
        }

        internal void OnDisable()
        {
            gripChange.Close();
        }

        public void SpeedUp(int speed)
        {
            rulerSpeed = Mathf.Min(100, rulerSpeed + speed);
        }
    }
}
