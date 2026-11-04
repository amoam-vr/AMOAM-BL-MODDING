using Il2CppSLZ.SFX;
using MelonLoader;
using UnityEngine;
using UnityEngine.AI;

namespace BaldisBasics
{
    [RegisterTypeInIl2Cpp]
    public class Principal : MonoBehaviour
    {
        private NavMeshAgent navigator;
        private SimpleSFX noRunning;
        private bool chasingLocalPlayer = false;

        internal void OnEnable()
        {
            navigator = GetComponent<NavMeshAgent>();
            noRunning = transform.Find("SFX/NoRunning").GetComponent<SimpleSFX>();


            transform.Find("CaptureZone").gameObject.AddComponent<Trigger>().OnHit = (Collider hit, GameObject receiver) =>
            {
                if (hit.transform.root.gameObject.name.Equals("RigManager(bonelab) [0]") && hit.gameObject.name.Equals("Chest") && chasingLocalPlayer)
                {

                }
            };
        }
    }
}
