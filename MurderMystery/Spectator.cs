using UnityEngine;
using MelonLoader;
using UnityEngine.UI;
using MurderMystery.Utility;

namespace MurderMystery
{
    [RegisterTypeInIl2Cpp]
    internal class SpectatorLobby : MonoBehaviour
    {
        private Transform specCam;
        private Transform targetHead;
        private GameObject nextBtn;
        private GameObject prevBtn;
        private Text specName;

        private int target = 0;
        private int playerCount => MMPlayer.players.Count;

        internal void OnEnable()
        {
            specCam = transform.Find("SpectatorCamera");
            specName = transform.Find("SpecMenu/Canvas/TargetName").GetComponent<Text>();
            nextBtn = transform.Find("SpecMenu/Canvas/Next/NEXT").gameObject;
            prevBtn = transform.Find("SpecMenu/Canvas/Prev/PREV").gameObject;

            Differencer.Track(() => nextBtn.activeSelf, () =>
            {
                if (nextBtn.activeSelf)
                {
                    target++;

                    if (target >= playerCount) target = 0;

                    SwitchTarget(target);
                }
            });

            Differencer.Track(() => prevBtn.activeSelf, () =>
            {
                if (prevBtn.activeSelf)
                {
                    target--;

                    if (target <= 0) target = playerCount - 1;

                    SwitchTarget(target);
                }
            });
        }

        internal void Update()
        {
            if (targetHead != null)
            {
                specCam.position = targetHead.position + targetHead.forward;
            }
        }

        private void SwitchTarget(int targ)
        {
            if (MMCore.gameRunning)
            {
                MMPlayer newTarg = MMPlayer.players[targ];

                targetHead = newTarg.rig.Find("PhysicsRig/Head");
                specName.text = newTarg.name;
            }
        }
    }
}
