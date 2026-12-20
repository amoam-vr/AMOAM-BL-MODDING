using Il2CppSLZ.Marrow.Pool;
using Il2CppSLZ.Marrow.Warehouse;
using Il2CppSLZ.SFX;
using MelonLoader;
using UnityEngine;

namespace BaldisBasics
{
    [RegisterTypeInIl2Cpp]
    internal class VendingMachine : MonoBehaviour
    {
        public CrateSpawner bsodaDispenser;
        private SimpleSFX dispenseSound;

        internal void OnEnable()
        {
            bsodaDispenser = GetComponentInChildren<CrateSpawner>();
            dispenseSound = transform.Find("Dispenser").GetComponent<SimpleSFX>();

            Vector3 dispenser = bsodaDispenser.transform.position;

            transform.Find("CoinSlot/Receiver").gameObject.AddComponent<Trigger>().OnHit = (Collider hit, GameObject receiver) =>
            {
                GameObject coin = hit.transform.root.gameObject;

                if (!coin.name.Contains("Quarter")) return;

                coin.GetComponent<Poolee>().Despawn();

                BBM.Broadcast(string.Format("VEND_SODA,X:{0},Y:{1},Z:{2}", dispenser.x, dispenser.y, dispenser.z), LabFusion.Network.RelayType.ToServer);
            };
        }

        public void Vend()
        {
            bsodaDispenser.SpawnSpawnable();

            dispenseSound.SIMPLEPLAY();
        }
    }
}
