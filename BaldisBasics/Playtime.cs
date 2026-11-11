using Il2CppSLZ.Marrow;
using Il2CppSLZ.SFX;
using Il2CppUltEvents;
using LabFusion.Marrow.Integration;
using MelonLoader;
using UnityEngine;
using UnityEngine.AI;

namespace BaldisBasics
{
    [RegisterTypeInIl2Cpp]
    public class PlaytimeController : MonoBehaviour
    {
        private Transform? caughtPlayer;
        private RemapRig? cachedRemap;
        private Difference? jumpRopeState;
        
        private NavMeshAgent navigator;
        private Animator animator;
        private SimpleSFX failSFX;
        private SimpleSFX readyGoSFX;
        private GameObject jumpRopeContainer;
        private GameObject jumpRopeTrigger;
        private UltEventHolder wander;
        private DelayedUltEventHolder reenableZone;
        private Rigidbody rb;

        private float cachedPlayerSpeed = 0;

        internal void OnEnable()
        {
            navigator = GetComponent<NavMeshAgent>();
            animator = GetComponent<Animator>();
            failSFX = transform.Find("SFX/JumpFail").GetComponent<SimpleSFX>();
            readyGoSFX = transform.Find("SFX/ReadyGoSFX").GetComponent<SimpleSFX>();
            jumpRopeContainer = transform.Find("JumpRope").gameObject;
            jumpRopeTrigger = transform.Find("JumpRopeZone").gameObject;
            wander = transform.Find("Wander").GetComponent<UltEventHolder>();
            reenableZone = GetComponent<DelayedUltEventHolder>();
            rb = GetComponent<Rigidbody>();

            Transform failZone = transform.Find("JumpRope/FailZone");

            //Differencer.Track(() => jumpRopeTrigger.activeSelf, () =>
            //{
            //    MelonLogger.Msg("JUMP ROPE TRIGGER IS " + (jumpRopeTrigger.activeSelf ? "ON" : "OFF"));
            //});

            // MINIGAME COMPLETED

            jumpRopeState = Differencer.Track(() => jumpRopeContainer.activeSelf, () =>
            {
                if (!jumpRopeContainer.activeSelf && cachedRemap != null)
                {
                    cachedRemap.maxVelocity = cachedPlayerSpeed;

                    navigator.enabled = true;
                    rb.isKinematic = false;

                    transform.Find("RPCs/MinigameCompleteRPC").GetComponent<RPCVector3>().SetValue(transform.position);

                    wander.Invoke();
                    reenableZone.Invoke();
                }
            });

            // MINIGAME START

            jumpRopeTrigger.AddComponent<Trigger>().OnHit = (Collider hit, GameObject receiver) =>
            {
                if (hit.transform.root.gameObject.name.Equals("RigManager(bonelab) [0]") && hit.gameObject.name.Equals("Chest") && !Player.Avatar.Contains("Baldi"))
                {
                    jumpRopeTrigger.SetActive(false);

                    caughtPlayer = hit.transform.root;
                    caughtPlayer.GetComponent<RigManager>().Teleport(failZone.position);

                    cachedRemap = caughtPlayer.Find("RemapHeptaRig").GetComponent<RemapRig>();
                    cachedPlayerSpeed = cachedRemap.maxVelocity;
                    cachedRemap.maxVelocity = 0.01f;

                    navigator.enabled = false;
                    rb.isKinematic = true;

                    transform.Find("AntiStop").gameObject.SetActive(false);
                    transform.Find("RPCs/CatchPlayerRPC").GetComponent<RPCVector3>().SetValue(transform.position);

                    animator.SetTrigger("StartJumpRope");
                    
                    readyGoSFX.SIMPLEPLAY();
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

        internal void OnDisable()
        {
            jumpRopeState?.Close();
        }
    }
}
