using Il2CppSLZ.Marrow;
using Il2CppSLZ.SFX;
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
        private GameObject jumpRopeContainer;
        private Transform jumpRopeTrigger;

        private float cachedPlayerSpeed = 0;

        internal void OnEnable()
        {
            navigator = GetComponent<NavMeshAgent>();
            animator = GetComponent<Animator>();
            failSFX = transform.Find("SFX/JumpFail").GetComponent<SimpleSFX>();
            jumpRopeContainer = transform.Find("JumpRope").gameObject;
            jumpRopeTrigger = transform.Find("JumpRopeZone");

            Transform failZone = transform.Find("JumpRope/FailZone");

            jumpRopeState = Differencer.Track(() => jumpRopeContainer.activeSelf, () =>
            {
                if (!jumpRopeContainer.activeSelf && cachedRemap != null)
                {
                    cachedRemap.maxVelocity = cachedPlayerSpeed;
                    navigator.speed = 4.5f;
                }
            });

            jumpRopeTrigger.gameObject.AddComponent<Trigger>().OnHit = (Collider hit, GameObject receiver) =>
            {
                if (hit.transform.root.gameObject.name.Equals("RigManager(bonelab) [0]"))
                {
                    jumpRopeTrigger.GetComponent<Collider>().enabled = false;

                    caughtPlayer = hit.transform.root;

                    cachedRemap = caughtPlayer.Find("RemapHeptaRig").GetComponent<RemapRig>();
                    cachedPlayerSpeed = cachedRemap.maxVelocity;
                    cachedRemap.maxVelocity = 0.01f;

                    navigator.speed = 0;
                    
                    transform.Find("AntiStop").gameObject.SetActive(false);
                    transform.Find("RPCs/CatchPlayerRPC").GetComponent<RPCVector3>().SetValue(transform.position);

                    caughtPlayer.GetComponent<RigManager>().Teleport(failZone.position);

                    animator.SetTrigger("StartJumpRope");
                }
            };

            failZone.gameObject.AddComponent<Trigger>().OnHit = (Collider hit, GameObject receiver) =>
            {
                if (hit.transform.root.gameObject.name.Equals("RigManager(bonelab) [0]"))
                {
                    animator.SetTrigger("ResetJumpRope");

                    failSFX.SIMPLEPLAY(0);
                }
            };
        }

        internal void OnDisable()
        {
            jumpRopeState?.Close();
        }
    }
}
