using Il2CppSLZ.Marrow.Pool;
using Il2CppSLZ.Marrow.Warehouse;
using MelonLoader;
using UnityEngine;

namespace BaldisBasics
{
    [RegisterTypeInIl2Cpp]
    internal class VendingMachine : MonoBehaviour
    {
        public CrateSpawner bsodaDispenser;

        internal void OnEnable()
        {
            bsodaDispenser = transform.Find("Dispenser").GetComponent<CrateSpawner>();

            Vector3 dispenser = bsodaDispenser.transform.position;

            transform.Find("CoinSlot/Receiver").gameObject.AddComponent<Trigger>().OnHit = (Collider hit, GameObject receiver) =>
            {
                hit.transform.root.GetComponent<Poolee>().Despawn();

                BBM.Broadcast(string.Format("SPAWN_BSODA,X:{0},Y:{1},Z:{2}", dispenser.x, dispenser.y, dispenser.z), LabFusion.Network.RelayType.ToServer);
            };
        }
    }
}
