using Il2CppSLZ.Marrow;
using Il2CppSLZ.SFX;
using Il2CppUltEvents;
using LabFusion.Marrow.Integration;
using MelonLoader;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace BaldisBasics
{
    [RegisterTypeInIl2Cpp]
    public class PlaytimeController : MonoBehaviour
    {
        private Transform? caughtPlayer;
        private RemapRig? cachedRemap;
        private Difference? jumpRopeState;
        
        public NavMeshAgent navigator;
        public SimpleSFX randomSFX;
        public GameObject jumpRopeTrigger;
        public Rigidbody rb;
        
        private Animator animator;
        private SimpleSFX failSFX;
        private SimpleSFX readyGoSFX;
        private GameObject jumpRopeContainer;
        private Vector3 lastPos = new();
        private bool canWander = true;
        private bool audioCooldown = false;
        private bool catchCooldown = false;

        private float cachedPlayerSpeed = 0;

        public void WanderSFX()
        {
            if (!audioCooldown)
            {
                audioCooldown = true;

                Scheduler.Schedule(() =>
                {
                    randomSFX.RANDOMPLAY();

                    audioCooldown = false;
                }, 15);
            }
        }

        private void Sync()
        {
            //BBM.Broadcast(string.Format("SYNC_PLAYTIME:_,X:{0},Y:{1},Z:{2}", transform.position.x, transform.position.y, transform.position.z));
        }

        internal void OnEnable()
        {
            navigator = GetComponent<NavMeshAgent>();
            animator = GetComponent<Animator>();
            failSFX = transform.Find("SFX/JumpFail").GetComponent<SimpleSFX>();
            readyGoSFX = transform.Find("SFX/ReadyGoSFX").GetComponent<SimpleSFX>();
            randomSFX = transform.Find("SFX/Random").GetComponent<SimpleSFX>();
            jumpRopeContainer = transform.Find("JumpRope").gameObject;
            jumpRopeTrigger = transform.Find("JumpRopeZone").gameObject;
            rb = GetComponent<Rigidbody>();

            Transform failZone = transform.Find("JumpRope/FailZone");

            // MINIGAME COMPLETED

            jumpRopeState = Differencer.Track(() => jumpRopeContainer.activeSelf, () =>
            {
                if (!jumpRopeContainer.activeSelf && cachedRemap != null)
                {
                    cachedRemap.maxVelocity = cachedPlayerSpeed;

                    BBM.Broadcast("PLAYTIME_WANDERING:True");
                }
            });

            // MINIGAME START

            jumpRopeTrigger.AddComponent<Trigger>().OnHit = (Collider hit, GameObject receiver) =>
            {
                if (hit.transform.root.gameObject.name.Equals("RigManager(bonelab) [0]") && hit.gameObject.name.Equals("Chest") && !BBCore.IsBaldi && !catchCooldown)
                {
                    if (BBPlayer.Me.hidden) return;

                    catchCooldown = true;

                    BBM.Broadcast("PLAYTIME_WANDERING:False");

                    Sync();

                    jumpRopeTrigger.SetActive(false);

                    caughtPlayer = hit.transform.root;

                    MelonLogger.Msg("PREVIOUS FORWARD: " + jumpRopeContainer.transform.forward);
                    jumpRopeContainer.transform.forward = Vector3.ProjectOnPlane(jumpRopeContainer.transform.position - caughtPlayer.Find("PhysicsRig/Chest").position, Vector3.up).normalized;
                    MelonLogger.Msg("NEW FORWARD: " + jumpRopeContainer.transform.forward);
                    
                    caughtPlayer.GetComponent<RigManager>().Teleport(failZone.position);

                    cachedRemap = caughtPlayer.Find("RemapHeptaRig").GetComponent<RemapRig>();
                    cachedPlayerSpeed = cachedRemap.maxVelocity;
                    cachedRemap.maxVelocity = 0.01f;

                    navigator.enabled = false;
                    rb.isKinematic = true;

                    animator.SetTrigger("StartJumpRope");
                    
                    readyGoSFX.SIMPLEPLAY();

                    Scheduler.Schedule(() =>
                    {
                        catchCooldown = false;
                    }, 1);
                }
            };

            // MINIGAME FAIL

            failZone.gameObject.AddComponent<Trigger>().OnHit = (Collider hit, GameObject receiver) =>
            {
                if (hit.transform.root.gameObject.name.Equals("RigManager(bonelab) [0]"))
                {
                    animator.SetTrigger("ResetJumpRope");

                    failSFX.SIMPLEPLAY();
                }
            };
        }

        internal void FixedUpdate()
        {
            if (Vector3.Distance(transform.position, lastPos) < 0.004f && canWander && BBCore.IsBaldi)
            {
                canWander = false;

                Vector3 dest = Vector3.Scale(Random.insideUnitSphere, new(100, 0, 100));

                Sync();

                BBM.Broadcast(string.Format("PLAYTIME_NAVIGATE:_,X:{0},Y:{1},Z:{2}", dest.x, dest.y, dest.z));

                Scheduler.Schedule(() =>
                {
                    canWander = true;
                }, 0.5f);
            }

            lastPos = transform.position;
        }
    }
}
