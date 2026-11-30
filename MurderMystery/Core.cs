using BoneLib.BoneMenu;
using BoneLib.Notifications;
using MurderMystery.Utility;
using LabFusion.Entities;
using LabFusion.Player;
using LabFusion.SDK.Modules;
using MelonLoader;
using UnityEngine;
using Random = UnityEngine.Random;

[assembly: MelonInfo(typeof(MurderMystery.MMCore), "Murder Mystery", "1.0.0", "AMOAM")]
[assembly: MelonGame("Stress Level Zero", "BONELAB")]
[assembly: MelonColor(255, 200, 20, 20)]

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

        public static MMPlayer? FromID(byte id)
        {
            foreach (MMPlayer plr in players)
            {
                if (plr.id == id)
                {
                    return plr;
                }
            }

            return null;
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
        private static AssetBundle icons;
        private static Texture2D survivorIcon => icons.LoadAsset<Texture2D>("Assets/_Projects/MurderMystery/Icons/Innocent_Icon.png");
        private static Texture2D detectiveIcon => icons.LoadAsset<Texture2D>("Assets/_Projects/MurderMystery/Icons/Detective_Icon.png");
        private static Texture2D murdererIcon => icons.LoadAsset<Texture2D>("Assets/_Projects/MurderMystery/Icons/Murderer_Icon.png");

        public override void OnInitializeMelon()
        {
            ModuleManager.RegisterModule<MMM>();

            mainPage = Page.Root.CreatePage("Murder Mystery", new(1, 0, 0));
            
            gameStateBtn = mainPage.CreateFunction("START GAME", new(0, 1, 0), () =>
            {
                string roles = "";
                
                if (!gameRunning)
                {

                    foreach (int role in ShuffleRoles(PlayerIDManager.PlayerCount))
                    {
                        roles += "," + role;
                    }
                }

                MMM.Broadcast("SET_GAME:" + (!gameRunning).ToString() + roles);
            });

            mainPage.CreateInt("Murderers", new(0.7f, 0.1f, 0.1f), murdererCount, 1, 1, 10, newMurderers =>
            {
                murdererCount = newMurderers;
            });

            mainPage.CreateInt("Detectives", new(0.1f, 0.1f, 0.7f), detectiveCount, 1, 1, 10, newDetectives =>
            {
                detectiveCount = newDetectives;
            });

            icons = BundleLoader.LoadBundle("MurderMystery.mm_icons.bundle");
            icons.hideFlags = HideFlags.DontUnloadUnusedAsset;
        }

        public static void ReceiveMessage(List<StringKey> data, PlayerID sender)
        {
            switch (data[0].Key)
            {
                case "SET_GAME":
                    bool running = bool.Parse(data[0].Value);

                    if (running)
                    {
                        List<int> roles = new();

                        for (int role = 0; role < PlayerIDManager.PlayerCount; role++)
                        {
                            roles.Add(int.Parse(data[role + 1].Key));
                        }

                        for (int plr = 0; plr < roles.Count; plr++)
                        {
                            PlayerID? newPlayer = PlayerIDManager.GetPlayerID((byte)plr);

                            if (newPlayer != null)
                            {
                                NetworkPlayerManager.TryGetPlayer(newPlayer, out NetworkPlayer np);

                                MMPlayer.players.Add(new()
                                {
                                    id = (byte)plr,
                                    alive = true,
                                    rig = np.MarrowEntity.transform.root,
                                    role = roles[plr]
                                });
                            }
                        }

                        switch (MMPlayer.Me.role)
                        {
                            case 0:
                                Notify("You are a:\nCIVILIAN", type: NotificationType.CustomIcon, icon: survivorIcon);

                                break;
                            case 1:
                                Notify("You are a:\nDETECTIVE", type: NotificationType.CustomIcon, icon: detectiveIcon);

                                break;
                            case 2:
                                Notify("You are a:\nMURDERER", type: NotificationType.CustomIcon, icon: murdererIcon);

                                break;
                        }

                        gameRunning = true;
                    }
                    else
                    {
                        MMPlayer.Reset();

                        Notify("Game Ended");

                        gameRunning = false;
                    }

                    gameStateBtn.ElementColor = gameRunning ? new(1, 0, 0) : new(0, 1, 0);
                    gameStateBtn.ElementName = gameRunning ? "STOP GAME" : "START GAME";

                    break;
                case "PLAYER_DIED":
                    MMPlayer.FromID(byte.Parse(data[0].Value)).alive = false;

                    break;
            }
        }

        private static List<int> ShuffleRoles(int playerCount)
        {
            List<int> roles = new();

            for (int p = 0; p < playerCount; p++)
            {
                roles.Add(0);
            }
            
            for (int murd = 0; murd < murdererCount; murd++)
            {
                int assignAttempts = 50;

                while (assignAttempts > 0)
                {
                    int roleSlot = Random.Range(0, playerCount);

                    if (roles[roleSlot] == 0)
                    {
                        roles[roleSlot] = 2;

                        assignAttempts = 0;
                    }

                    assignAttempts--;
                }
            }
            
            for (int det = 0; det < detectiveCount; det++)
            {
                int assignAttempts = 50;

                while (assignAttempts > 0)
                {
                    int roleSlot = Random.Range(0, playerCount);

                    if (roles[roleSlot] == 0)
                    {
                        roles[roleSlot] = 1;

                        assignAttempts = 0;
                    }

                    assignAttempts--;
                }
            }

            return roles;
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
                CustomIcon = icon
            });
        }

        public override void OnFixedUpdate()
        {
            MMM.UpdateQueue();
            Differencer.UpdateDiffs();
            Scheduler.UpdateSchedule();
        }
    }
}
