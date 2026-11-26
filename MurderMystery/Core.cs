using LabFusion.Player;
using MelonLoader;
using UnityEngine;
using BoneLib.BoneMenu;
using LabFusion.Entities;
using Random = UnityEngine.Random;
using BoneLib.Notifications;

[assembly: MelonInfo(typeof(MurderMystery.MMCore), "Murder Mystery", "1.0.0", "AMOAM")]
[assembly: MelonGame("Stress Level Zero", "BONELAB")]
[assembly: MelonColor(200, 20, 20, 0)]

namespace MurderMystery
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

        public static void Reset()
        {
            players.Clear();

            me = null;
        }
    }

    public class MMCore : MelonMod
    {
        private static Page mainPage;
        private static FunctionElement gameStateBtn;
        private static bool gameRunning = false;
        private static int murdererCount = 1;
        private static int detectiveCount = 1;
        private static Texture2D survivorIcon;
        private static Texture2D detectiveIcon;
        private static Texture2D murdererIcon;

        public override void OnInitializeMelon()
        {
            mainPage = Page.Root.CreatePage("Murder Mystery", new(1, 0, 0));
            
            gameStateBtn = mainPage.CreateFunction("START GAME", new(0, 1, 0), () =>
            {
                SetGameState(!gameRunning);
            });

            mainPage.CreateInt("Murderers", new(0.7f, 0.1f, 0.1f), murdererCount, 1, 1, 10, newMurderers =>
            {
                murdererCount = newMurderers;
            });

            mainPage.CreateInt("Detectives", new(0.1f, 0.1f, 0.7f), detectiveCount, 1, 1, 10, newDetectives =>
            {
                detectiveCount = newDetectives;
            });
        }

        private void SetGameState(bool running)
        {
            gameRunning = running;
            gameStateBtn.ElementColor = gameRunning ? new(1, 0, 0) : new(0, 1, 0);
            gameStateBtn.ElementName = gameRunning ? "STOP GAME" : "START GAME";

            if (gameRunning)
            {
                for (int plr = 0; plr < 20; plr++)
                {
                    PlayerID? newPlayer = PlayerIDManager.GetPlayerID((byte)plr);

                    if (newPlayer != null)
                    {
                        NetworkPlayerManager.TryGetPlayer(newPlayer, out NetworkPlayer np);

                        MMPlayer player = new()
                        {
                            id = (byte)plr,
                            alive = true,
                            rig = np.MarrowEntity.transform.root,
                            role = 0
                        };
                    }
                }

                for (int det = 0; det < detectiveCount; det++)
                {
                    int assignAttempts = 50;

                    while (assignAttempts > 0)
                    {
                        MMPlayer newDet = MMPlayer.players[Random.Range(0, MMPlayer.players.Count)];

                        if (newDet.role == 0)
                        {
                            newDet.role = 1;

                            assignAttempts = 0;
                        }
                        
                        assignAttempts--;
                    }
                }

                for (int murd = 0; murd < murdererCount; murd++)
                {
                    int assignAttempts = 50;

                    while (assignAttempts > 0)
                    {
                        MMPlayer newMurd = MMPlayer.players[Random.Range(0, MMPlayer.players.Count)];

                        if (newMurd.role == 0)
                        {
                            newMurd.role = 2;

                            assignAttempts = 0;
                        }
                        
                        assignAttempts--;
                    }
                }

                foreach (MMPlayer p in MMPlayer.players)
                {
                    switch (p.role)
                    {
                        case 0:
                            Notify("You are a Survivor", icon: survivorIcon);

                            break;
                        case 1:
                            Notify("You are a Detective:", icon: detectiveIcon);

                            break;
                        case 2:
                            Notify("You are a Murderer:", icon: murdererIcon);

                            break;
                    }
                }
            }
            else
            {
                MMPlayer.Reset();
            }
        }

        private static void Notify(string message, NotificationType type = NotificationType.Information, float displayTime = 1.5f, Texture2D? icon = null)
        {
            Notifier.Send(new()
            {
                ShowTitleOnPopup = true,
                Title = "Murder Mystery",
                Message = message,
                Type = type,
                PopupLength = displayTime,
                CustomIcon = icon == null ? default : icon
            });
        }
    }
}
