using LabFusion.Player;
using MelonLoader;
using UnityEngine;
using BoneLib.BoneMenu;

[assembly: MelonInfo(typeof(MurderMystery.Core.MurderMystery), "Murder Mystery", "1.0.0", "AMOAM")]
[assembly: MelonGame("Stress Level Zero", "BONELAB")]
[assembly: MelonColor(200, 20, 20, 0)]

namespace MurderMystery.Core
{
    internal class MMPlayer
    {
        public byte id;
        public bool alive = true;
        public int role = 0;
        public Transform rig;

        public static List<MMPlayer> players = new();
        private static MMPlayer? me = null;

        public static MMPlayer? Me
        {
            get
            {
                if (me == null)
                {
                    foreach (MMPlayer plr in players)
                    {
                        if (plr.rig.gameObject.name.Contains("RigManager(bonelab)"))
                        {
                            me = plr;

                            break;
                        }
                    }
                }

                return me;
            }
        }
    }

    public class MurderMystery : MelonMod
    {
        private Page mainPage;

        public override void OnInitializeMelon()
        {
            mainPage = Page.Root.CreatePage("Murder Mystery", new(1, 0, 0));
            mainPage.CreateFunction("START GAME", new(0, 1, 0), () =>
            {

            });

        }
    }
}
