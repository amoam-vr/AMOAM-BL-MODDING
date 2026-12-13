using BoneLib.BoneMenu;
using BoneLib.Notifications;
using MelonLoader;
using MurderMystery.Utility;
using LabFusion.Entities;
using LabFusion.Player;
using LabFusion.SDK.Modules;
using Il2CppSLZ.Marrow;
using Il2CppSLZ.Marrow.SceneStreaming;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;
using Object = UnityEngine.Object;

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
        public string name = "";
        public Transform rig;
        public GameObject? corpse = null;
        public List<AudioSource> voice;

        public void ToggleVoice(bool enabled)
        {
            foreach (AudioSource v in voice)
            {
                v.mute = !enabled;
            }
        }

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
                if (plr.id == id) return plr;
            }

            return null;
        }

        public void Teleport(Vector3 location)
        {
            rig.GetComponent<RigManager>().Teleport(location);
        }

        public static void Reset()
        {
            players.Clear();

            me = null;
        }
    }

    public class MMCore : MelonMod
    {
        private enum Side
        {
            Left,
            Right
        }

        public static bool gameRunning = false;
        public static bool inLobby = false;
        public static GameObject specRoom;
        
        private static int murdererCount = 1;
        private static int detectiveCount = 1;
        private static Page mainPage;
        private static FunctionElement gameStateBtn;
        private static AssetBundle assets;
        private static GameObject timer;
        private static Text timerLabel;
        private static Side tSide;

        private static Texture2D survivorIcon => assets.LoadAsset<Texture2D>("Assets/_Projects/MurderMystery/Icons/Innocent_Icon.png");
        private static Texture2D detectiveIcon => assets.LoadAsset<Texture2D>("Assets/_Projects/MurderMystery/Icons/Detective_Icon.png");
        private static Texture2D murdererIcon => assets.LoadAsset<Texture2D>("Assets/_Projects/MurderMystery/Icons/Murderer_Icon.png");
        private static GameObject spectatorRoom => assets.LoadAsset<GameObject>("Assets/_Projects/MurderMystery/Prefabs/SpectatorRoom.prefab");
        private static GameObject timerAsset => assets.LoadAsset<GameObject>("Assets/_Projects/MurderMystery/Prefabs/Timer.prefab");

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

            mainPage.CreateEnum("Timer Side", new(1, 1, 1), tSide, newSide =>
            {

            });

            mainPage.CreateFunction("Run Timer", new(0, 1, 1), () =>
            {

            });

            assets = BundleLoader.LoadBundle("MurderMystery.mm_assets.bundle");
            assets.hideFlags = HideFlags.DontUnloadUnusedAsset;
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

                                Transform rig = np.MarrowEntity.transform.root;

                                MMPlayer.players.Add(new()
                                {
                                    id = (byte)plr,
                                    alive = true,
                                    rig = rig,
                                    role = roles[plr],
                                    voice = new(rig.Find("PhysicsRig/Head").GetComponentsInChildren<AudioSource>()),
                                    name = np.Username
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

                        if (timer == null)
                        {
                            bool side = tSide == Side.Left;

                            timer = Object.Instantiate(timerAsset, Vector3.zero, new(), MMPlayer.Me.rig.Find(side ? "PhysicsRig/ElbowLf" : "PhysicsRig/ElbowRt"));
                            timer.transform.localPosition = side ? new() : new();
                            timer.transform.localRotation = side ? Quaternion.EulerAngles(0, 0, 0) : Quaternion.EulerAngles(0, 0, 0);

                            timerLabel = timer.transform.Find("Canvas/Text").GetComponent<Text>();
                        }

                        MMPlayer.Me.rig.gameObject.AddComponent<PlayerTracker>();
                        PlayerTracker.dead = false;

                        if (specRoom == null)
                        {
                            specRoom = Object.Instantiate(spectatorRoom, new(0, -1000, 0), new(), null);
                            specRoom.AddComponent<SpectatorLobby>();
                        }

                        MMPlayer.Me.Teleport(Object.FindObjectOfType<PlayerMarker>().transform.position);
                        inLobby = false;

                        Player_Health myHealth = MMPlayer.Me.rig.GetComponent<Player_Health>();
                        float oldHealth = Mathf.Min(myHealth.max_Health, 15);
                        
                        myHealth.max_Health = Mathf.Infinity;
                        myHealth.curr_Health = Mathf.Infinity;
                        
                        Scheduler.Schedule(() =>
                        {
                            myHealth.max_Health = oldHealth;
                            myHealth.curr_Health = oldHealth;
                        }, 10);

                        gameRunning = true;
                    }
                    else
                    {
                        EndGame(0);
                    }

                    gameStateBtn.ElementColor = gameRunning ? new(1, 0, 0) : new(0, 1, 0);
                    gameStateBtn.ElementName = gameRunning ? "STOP GAME" : "START GAME";

                    break;
                case "PLAYER_DIED":
                    MMPlayer victim = MMPlayer.FromID(byte.Parse(data[0].Value));

                    if (victim.alive)
                    {
                        victim.ToggleVoice(false);

                        Scheduler.Schedule(() =>
                        {
                            GameObject body = victim.rig.GetComponent<RigManager>()._avatar.gameObject;

                            victim.corpse = Object.Instantiate(body, body.transform.position, body.transform.rotation, null);
                        }, 2);

                        Scheduler.Schedule(() =>
                        {
                            victim.ToggleVoice(true);
                        }, 4);
                    }

                    victim.alive = false;

                    Scheduler.Schedule(() =>
                    {
                        int murderersLeft = 0;
                        int playersLeft = 0;

                        foreach (MMPlayer plr in MMPlayer.players)
                        {
                            if (plr.alive)
                            {
                                playersLeft++;

                                if (plr.role == 2) murderersLeft++;
                            }
                        }
                        
                        bool murderWin = playersLeft == murderersLeft;

                        if (murderersLeft == 0 || murderWin) EndGame(murderWin ? 2 : 1);
                    }, 5);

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

        private static void EndGame(int endCode)
        {
            if (PlayerTracker.Instance != null) Object.Destroy(PlayerTracker.Instance);
            if (timer != null) Object.Destroy(timer);

            foreach (MMPlayer plr in MMPlayer.players)
            {
                if (plr.corpse != null) Object.Destroy(plr.corpse);
            }

            Scheduler.Schedule(() =>
            {
                MMPlayer.Me.Teleport(specRoom.transform.position);
                
                MMPlayer.Reset();
            }, endCode == 0 ? 0.1f : 5);


            gameRunning = false;

            switch (endCode)
            {
                case 0:
                    Notify("Game Stopped");

                    break;
                case 1:
                    Notify("CIVILIANS\nWIN", NotificationType.CustomIcon, icon: survivorIcon);

                    break;
                case 2:
                    Notify("MURDERERS\nWIN", NotificationType.CustomIcon, icon: murdererIcon);

                    break;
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
