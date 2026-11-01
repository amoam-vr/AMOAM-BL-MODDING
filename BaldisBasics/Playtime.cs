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
        private NavMeshAgent navigator;
        private Animator animator;
        private SimpleSFX failSFX;
        private GameObject jumpRopeContainer;
        private Difference jumpRopeState;

        private float cachedPlayerSpeed = 0;

        internal void OnEnable()
        {
            navigator = GetComponent<NavMeshAgent>();
            animator = GetComponent<Animator>();
            failSFX = transform.Find("SFX/JumpFail").GetComponent<SimpleSFX>();
            jumpRopeContainer = transform.Find("JumpRope").gameObject;

            Transform failZone = transform.Find("JumpRope/FailZone");

            jumpRopeState = Differencer.Track(() => jumpRopeContainer.activeSelf, () =>
            {

            });

            transform.Find("JumpRopeZone").gameObject.AddComponent<HitCollector>().OnHit = (Collision hit, GameObject receiver) =>
            {
                if (hit.transform.root.gameObject.name.Equals("RigManager(bonelab) [0]"))
                {
                    caughtPlayer = hit.transform.root;

                    RemapRig playerRemapRig = caughtPlayer.Find("RemapHeptaRig").GetComponent<RemapRig>();
                    cachedPlayerSpeed = playerRemapRig.maxVelocity;
                    playerRemapRig.maxVelocity = 0;

                    navigator.speed = 0;
                    
                    transform.Find("AntiStop").gameObject.SetActive(false);
                    transform.Find("RPCs/CatchPlayerRPC").GetComponent<RPCEvent>().Invoke();

                    caughtPlayer.GetComponent<RigManager>().Teleport(failZone.position);

                    animator.SetTrigger("StartJumpRope");
                }
            };

            failZone.gameObject.AddComponent<HitCollector>().OnHit = (Collision hit, GameObject receiver) =>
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
            jumpRopeState.Close();
        }
    }
}
