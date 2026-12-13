using MelonLoader;
using UnityEngine;

namespace BaldisBasics
{
    [RegisterTypeInIl2Cpp]
    internal class VendingMachine : MonoBehaviour
    {
        private Difference onCoined;
        private GameObject coined;

        internal void OnEnable()
        {
            coined = transform.Find("CoinSlot/Receiver/COINED").gameObject;

            onCoined = Differencer.Track(() => coined.activeSelf, () =>
            {
                if (coined.activeSelf)
                {
                    Vector3 coin = coined.transform.position;

                    BBM.Broadcast(string.Format("VEND_SODA,X:{0},Y:{1},Z:{2}", coin.x, coin.y, coin.z));
                }
            });
        }

        internal void OnDisable()
        {
            onCoined.Close();
        }
    }
}
