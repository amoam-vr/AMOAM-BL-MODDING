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
        private Difference next;
        private Difference prev;

        private int target = 0;
        private int playerCount => MMPlayer.players.Count;

        internal void OnEnable()
        {
            specCam = transform.Find("SpectatorCamera");
            specName = transform.Find("SpecMenu/Canvas/TargetName").GetComponent<Text>();
            nextBtn = transform.Find("SpecMenu/Canvas/Next/NEXT").gameObject;
            prevBtn = transform.Find("SpecMenu/Canvas/Prev/PREV").gameObject;

            next = Differencer.Track(() => nextBtn.activeSelf, () =>
            {
                if (nextBtn.activeSelf) SwitchTarget(true);
            });

            prev = Differencer.Track(() => prevBtn.activeSelf, () =>
            {
                if (prevBtn.activeSelf) SwitchTarget(false);
            });
        }

        internal void OnDisable()
        {
            next.Close();
            prev.Close();
        }

        internal void Update()
        {
            if (targetHead != null)
            {
                specCam.position = targetHead.position + targetHead.forward * 0.3f;
                specCam.rotation = targetHead.rotation;
            }
        }

        private void SwitchTarget(bool direction)
        {
            if (MMCore.gameRunning)
            {
                int targetFindAttempts = 50;

                while (targetFindAttempts > 0)
                {
                    targetFindAttempts--;

                    if (direction)
                    {
                        target++;

                        if (target >= playerCount) target = 0;
                    }
                    else
                    {
                        target--;

                        if (target <= 0) target = playerCount - 1;
                    }

                    if (MMPlayer.players[target].alive) targetFindAttempts = 0;
                }

                MMPlayer newTarg = MMPlayer.players[target];

                targetHead = newTarg.rig.Find("PhysicsRig/Head");
                specName.text = newTarg.name;
            }
        }
    }
}
