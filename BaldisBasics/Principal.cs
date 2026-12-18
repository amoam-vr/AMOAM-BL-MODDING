using Il2CppSLZ.Marrow;
using Il2CppSLZ.SFX;
using MelonLoader;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace BaldisBasics
{
    [RegisterTypeInIl2Cpp]
    public class PrincipalController : MonoBehaviour
    {
        public NavMeshAgent navigator;
        public bool chasingLocalPlayer = false;
        public bool chasingSomeoneElse = false;
        
        
        private SimpleSFX noRunning;
        private SimpleSFX whistle;
        private Text detentionText;
        private GameObject doorLogic;
        private Vector3 lastPos = new();
        private float detentionTime = 15;
        private bool canWander = true;
        private bool audioCooldown = false;
        private int chaseSync = 0;

        public void WanderSFX()
        {
            if (!audioCooldown)
            {
                audioCooldown = true;

                Scheduler.Schedule(() =>
                {
                    whistle.RANDOMPLAY();

                    audioCooldown = false;
                }, 15);
            }
        }

        private void Sync(bool others)
        {
            //BBM.Broadcast(string.Format("SYNC_PRINCIPAL:_,X:{0},Y:{1},Z:{2}", transform.position.x, transform.position.y, transform.position.z), others ? LabFusion.Network.RelayType.ToOtherClients : LabFusion.Network.RelayType.ToClients);
        }

        private void SyncNav(Vector3 goTo, bool others)
        {
            BBM.Broadcast(string.Format("PRINCIPAL_NAVIGATE:_,X:{0},Y:{1},Z:{2}", goTo.x, goTo.y, goTo.z), others ? LabFusion.Network.RelayType.ToOtherClients : LabFusion.Network.RelayType.ToClients);
        }

        internal void OnEnable()
        {
            navigator = GetComponent<NavMeshAgent>();
            noRunning = transform.Find("SFX/NoRunning").GetComponent<SimpleSFX>();
            whistle = transform.Find("SFX/Whistle").GetComponent<SimpleSFX>();
            detentionText = transform.Find("/Map/Doors/OfficeDoor/Detention/Text").GetComponent<Text>();
            doorLogic = transform.Find("/Map/Doors/OfficeDoor/Logic").gameObject;

            transform.Find("CaptureZone").gameObject.AddComponent<Trigger>().OnHit = (Collider hit, GameObject receiver) =>
            {
                if (BBPlayer.Me.chest != null && hit.transform.Equals(BBPlayer.Me.chest) && chasingLocalPlayer)
                {
                    BBM.Broadcast("PRINCIPAL_CHASING:False");

                    Sync(true);

                    BBPlayer.Me.rig.GetComponent<RigManager>().Teleport(new Vector3(3, 0, 7));

                    detentionText.gameObject.SetActive(true);
                    doorLogic.SetActive(false);

                    detentionTime = 15;

                    detentionText.text = "Detention! " + detentionTime;

                    chasingLocalPlayer = false;
                }
            };
        }

        internal void FixedUpdate()
        {
            if (BBPlayer.Me.chest == null) return;

            Vector3 sight = transform.position + Vector3.up;

            if (!Physics.Raycast(sight, BBPlayer.Me.chest.position - sight, out RaycastHit raycast, 200, 257)) return;

            detentionTime = MathF.Max(detentionTime - Time.unscaledDeltaTime, 0);

            detentionText.text = "Detention! " + Mathf.Ceil(detentionTime);

            if (detentionTime <= 0)
            {
                detentionText.gameObject.SetActive(false);
                doorLogic.SetActive(true);
            }

            if (raycast.collider.transform.root == BBPlayer.Me.chest.root && Vector3.Scale(BBPlayer.Me.chestRB.velocity, new(1, 0, 1)).magnitude > 3 && !chasingLocalPlayer && detentionTime <= 0 && !chasingSomeoneElse && !BBCore.IsBaldi)
            {
                BBM.Broadcast("PRINCIPAL_CHASING:True", LabFusion.Network.RelayType.ToOtherClients);

                chasingLocalPlayer = true;

                navigator.destination = BBPlayer.Me.chest.position;

                noRunning.SIMPLEPLAY();
            }

            if (chasingLocalPlayer)
            {
                navigator.destination = BBPlayer.Me.chest.position;

                chaseSync = Mathf.Max(0, chaseSync - 1);

                if (chaseSync <= 0)
                {
                    chaseSync = 25;

                    SyncNav(navigator.destination, true);
                }
            }

            if (Vector3.Distance(transform.position, lastPos) < 0.004f && canWander && BBCore.IsBaldi)
            {
                canWander = false;

                Vector3 dest = Vector3.Scale(Random.insideUnitSphere, new(100, 0, 100));

                Sync(false);
                SyncNav(dest, false);

                Scheduler.Schedule(() =>
                {
                    canWander = true;
                }, 0.5f);
            }

            lastPos = transform.position;
        }
    }
}
