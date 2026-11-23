using Il2CppSLZ.Marrow;
using Il2CppSLZ.SFX;
using MelonLoader;
using UnityEngine;

namespace BaldisBasics
{
    [RegisterTypeInIl2Cpp]
    public class RulerController : MonoBehaviour
    {
        public float rulerSpeed = 0;

        private Grip grip;
        private Difference gripChange;
        private bool active = false;
        private bool catchCooldown = false;
        private Trigger trigger;
        private Transform? owner;
        private SimpleSFX slap;
        private float teleportCooldown = 1.5f;
        private float maxMoveDistance = 7;
        private float cachedMoveSpeed = 0;
        private GameObject teleportHitbox;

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

                    if (hit.transform == grip.GetHand().otherHand.transform && teleportCooldown <= 0)
                    {
                        teleportCooldown = Mathf.Lerp(1f, 0.2f, Mathf.Clamp(rulerSpeed, 0, 100) / 100);
                        
                        slap.SIMPLEPLAY();

                        Physics.Raycast(ownerView.position, ownerView.forward, out RaycastHit raycast, 500, 1);

                        Vector3 tp = Vector3.Scale(Vector3.MoveTowards(ownerView.position, raycast.point, maxMoveDistance), new Vector3(1, 0, 1));

                        GameObject tpHitbox = Instantiate(teleportHitbox, tp, Quaternion.identity);
                        tpHitbox.SetActive(true);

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

                    cachedMoveSpeed = ownerRemap.maxVelocity;

                    ownerRemap.maxVelocity = 0.01f;
                }
                else
                {
                    if (owner != null) ownerRemap.maxVelocity = cachedMoveSpeed;

                    owner = null;

                    cachedMoveSpeed = 0;
                }
            });
        }

        internal void FixedUpdate()
        {
            teleportCooldown = Mathf.Max(0, teleportCooldown - Time.fixedDeltaTime);

            if (owner != null && BBCore.IsBaldi && !catchCooldown)
            {
                foreach (BBPlayer player in BBPlayer.players)
                {
                    if (Vector3.Distance(player.chest.position, transform.position) < 0.5f && !player.hidden && player.alive)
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
    }
}
