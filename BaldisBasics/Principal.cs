using Il2CppSLZ.Marrow;
using Il2CppSLZ.SFX;
using MelonLoader;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace BaldisBasics
{
    [RegisterTypeInIl2Cpp]
    public class PrincipalController : MonoBehaviour
    {
        private NavMeshAgent navigator;
        private SimpleSFX noRunning;
        private bool chasingLocalPlayer = false;
        private float detentionTime = 15;
        private Text detentionText;
        private GameObject doorLogic;

        internal void OnEnable()
        {
            navigator = GetComponent<NavMeshAgent>();
            noRunning = transform.Find("SFX/NoRunning").GetComponent<SimpleSFX>();
            detentionText = transform.Find("/Map/Doors/OfficeDoor/Detention/Text").GetComponent<Text>();
            doorLogic = transform.Find("/Map/Doors/OfficeDoor/Logic").gameObject;

            transform.Find("CaptureZone").gameObject.AddComponent<Trigger>().OnHit = (Collider hit, GameObject receiver) =>
            {
                if (Player.Chest != null && hit.transform.Equals(Player.Chest) && chasingLocalPlayer)
                {
                    Player.Rig.GetComponent<RigManager>().Teleport(new Vector3(3, 0, 7));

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
            if (Player.Chest == null || Player.Avatar.Contains("Baldi")) return;

            Vector3 sight = transform.position + Vector3.up;

            if (!Physics.Raycast(sight, Player.Chest.position - sight, out RaycastHit raycast, 200, 257)) return;

            detentionTime = MathF.Max(detentionTime - Time.unscaledDeltaTime, 0);

            detentionText.text = "Detention! " + Mathf.Ceil(detentionTime);

            if (detentionTime <= 0)
            {
                detentionText.gameObject.SetActive(false);
                doorLogic.SetActive(true);
            }

            if (raycast.collider.transform.root == Player.Chest.root && Player.RemapRig.travState == RemapRig.TraversalState.Jog && !chasingLocalPlayer && detentionTime <= 0)
            {
                chasingLocalPlayer = true;

                navigator.destination = Player.Chest.position;

                noRunning.SIMPLEPLAY();
            }

            if (chasingLocalPlayer)
            {
                navigator.destination = Player.Chest.position;
            }
        }
    }
}
