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
using BoneLib;
using Il2CppSLZ.Marrow.Warehouse;
using Il2CppSLZ.Marrow.Pool;

[assembly: MelonInfo(typeof(MurderMystery.MMCore), "Murder Mystery", "1.0.0", "AMOAM")]
[assembly: MelonGame("Stress Level Zero", "BONELAB")]
[assembly: MelonColor(255, 200, 20, 20)]

namespace MurderMystery
{
    internal class MMPlayer
    {
        public byte id;
        public bool alive = true;
        public int role = 0; // 0 = Civilian, 1 = Detective, 2 = Murderer
        public string name = "";
        public Transform rig;
        public GameObject? corpse = null;
        public List<AudioSource> voice;
        public List<Renderer> knifeRenderers;
        public WeaponSlot gun;
        public WeaponSlot knife;

        public void ToggleVoice(bool enabled)
        {
            foreach (AudioSource v in voice)
            {
                v.mute = !enabled;
            }
        }

        public void ToggleKnife(bool show)
        {
            foreach (Renderer knifeRenderer in knifeRenderers)
            {
                knifeRenderer.enabled = show;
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
        public static GameObject? specRoom;
        
        private static int murdererCount = 1;
        private static int detectiveCount = 1;
        private static Page mainPage;
        private static FunctionElement gameStateBtn;
        private static AssetBundle assets;
        private static GameObject? timer;
        private static Text? timerLabel;
        private static Side tSide;
        private static int roundTime = 600;
        private static int roundTimer = 600;
        private static float secondTime = 1;
        private static Vector3 lobbyPos = new(0, -1000, 0);
        private static bool timerRunning = false;
        private static bool swapRolePriority = false;
        private static bool TimerRunning
        {
            get
            {
                return timerRunning;
            }

            set
            {
                timerRunning = value;

                roundTimer = roundTime;

                if (!timerRunning) return;

                SpawnTimer();
            }
        }

        private static Texture2D survivorIcon => assets.LoadAsset<Texture2D>("Assets/_Projects/MurderMystery/Icons/Innocent_Icon.png");
        private static Texture2D detectiveIcon => assets.LoadAsset<Texture2D>("Assets/_Projects/MurderMystery/Icons/Detective_Icon.png");
        private static Texture2D murdererIcon => assets.LoadAsset<Texture2D>("Assets/_Projects/MurderMystery/Icons/Murderer_Icon.png");
        private static GameObject spectatorRoom => assets.LoadAsset<GameObject>("Assets/_Projects/MurderMystery/Prefabs/SpectatorRoom.prefab");
        private static GameObject timerAsset => assets.LoadAsset<GameObject>("Assets/_Projects/MurderMystery/Prefabs/Timer.prefab");
        private static GameObject gunSpawner => assets.LoadAsset<GameObject>("Assets/_Projects/MurderMystery/Prefabs/GunSpawner.prefab");
        private static GameObject knifeSpawner => assets.LoadAsset<GameObject>("Assets/_Projects/MurderMystery/Prefabs/KnifeSpawner.prefab");

        public override void OnInitializeMelon()
        {
            Hooking.OnLevelUnloaded += () =>
            {
                TimerRunning = false;
                gameRunning = false;

                specRoom = null;
                timer = null;
                timerLabel = null;

                MMPlayer.Reset();

                gameStateBtn.ElementColor = new(0, 1, 0);
                gameStateBtn.ElementName = "START GAME";
            };

            ModuleManager.RegisterModule<MMM>();

            mainPage = Page.Root.CreatePage("Murder Mystery", new(1, 0, 0));
            
            gameStateBtn = mainPage.CreateFunction("START GAME", new(0, 1, 0), () =>
            {
                if (!PlayerIDManager.LocalID.IsHost) return;

                string roles = "";
                
                if (!gameRunning)
                {
                    List<int> newRoles = new();

                    for (int p = 0; p < PlayerIDManager.PlayerCount; p++)
                    {
                        newRoles.Add(0);
                    }

                    if (swapRolePriority)
                    {
                        AssignRoles(1, detectiveCount, newRoles);
                        AssignRoles(2, murdererCount, newRoles);
                    }
                    else
                    {
                        AssignRoles(2, murdererCount, newRoles);
                        AssignRoles(1, detectiveCount, newRoles);
                    }

                    foreach (int role in newRoles)
                    {
                        roles += "," + role;
                    }

                    TimerRunning = true;
                }

                MMM.Broadcast("SET_GAME:" + (!gameRunning).ToString() + roles);
            });

            mainPage.CreateFunction("Toggle Timer State", new(0, 1, 1), () =>
            {
                if (!PlayerIDManager.LocalID.IsHost) return;

                TimerRunning = !TimerRunning;
            });
            
            mainPage.CreateInt("Murderers", new(0.7f, 0.1f, 0.1f), murdererCount, 1, 1, 10, newMurderers =>
            {
                if (!PlayerIDManager.LocalID.IsHost) return;

                murdererCount = newMurderers;
            });

            mainPage.CreateInt("Detectives", new(0.1f, 0.1f, 0.7f), detectiveCount, 1, 1, 10, newDetectives =>
            {
                if (!PlayerIDManager.LocalID.IsHost) return;

                detectiveCount = newDetectives;
            });

            //mainPage.CreateEnum("Timer Side", new(1, 1, 1), tSide, newSide =>
            //{
            //    tSide = (Side)newSide;
            //});

            mainPage.CreateInt("Round Time", new(1, 1, 1), roundTime, 10, 10, 3600, newTime =>
            {
                roundTime = newTime;

                if (gameRunning || timerRunning) return;

                roundTimer = roundTime;

                MMM.Broadcast("SET_TIMER:" + roundTime);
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

                        MMPlayer.Me.rig.gameObject.AddComponent<PlayerTracker>();
                        PlayerTracker.dead = false;

                        if (specRoom == null)
                        {
                            specRoom = Object.Instantiate(spectatorRoom, lobbyPos, new(), null);
                            specRoom.AddComponent<SpectatorLobby>();
                        }

                        MMPlayer.Me.Teleport(Object.FindObjectOfType<PlayerMarker>().transform.position);
                        inLobby = false;

                        Player_Health myHealth = MMPlayer.Me.rig.GetComponent<Player_Health>();
                        
                        myHealth.max_Health = 100;
                        myHealth.curr_Health = 100;
                        
                        // SPAWN GUNS AND KNIVES AS HOST

                        if (PlayerIDManager.LocalID.IsHost)
                        {
                            Scheduler.Schedule(() =>
                            {
                                foreach (MMPlayer p in MMPlayer.players)
                                {
                                    bool detective = p.role == 1;

                                    if (p.role == 1)
                                    {
                                        Object.Instantiate(gunSpawner, lobbyPos + new Vector3(2, 0.1f, p.id), new(), null).GetComponentInChildren<CrateSpawner>().SpawnSpawnable();
                                    }

                                    if (p.role == 2)
                                    {
                                        Object.Instantiate(knifeSpawner, lobbyPos + new Vector3(-2, 0.1f, p.id), new(), null).GetComponentInChildren<CrateSpawner>().SpawnSpawnable();
                                    }
                                }
                            }, 6);

                            Scheduler.Schedule(() =>
                            {
                                if (PlayerIDManager.LocalID.IsHost)
                                {
                                    foreach (MMPlayer p in MMPlayer.players)
                                    {
                                        if (p.role == 1)
                                        {
                                            p.rig.Find("PhysicsRig/");
                                        }
                                    }
                                }
                            }, 10);
                        }

                        // ASSIGN EACH GUN AND KNIFE TO THEIR RESPECTIVE PLAYER

                        Scheduler.Schedule(() =>
                        {
                            foreach (MMPlayer p in MMPlayer.players)
                            {
                                foreach (Poolee item in Object.FindObjectsOfType<Poolee>(true))
                                {
                                    if (p.role == 1 && item.gameObject.name.Contains("handgun_PT8_Alaris") && Vector3.Distance(item.transform.position, new(2, 0, p.id)) < 0.5f)
                                    {
                                        p.gun = item.GetComponent<WeaponSlot>();

                                        break;
                                    }

                                    if (p.role == 2 && item.gameObject.name.Contains("Knife_Combat") && Vector3.Distance(item.transform.position, new(2, 0, p.id)) < 0.5f)
                                    {
                                        p.knife = item.GetComponent<WeaponSlot>();

                                        p.knifeRenderers = new(item.GetComponentsInChildren<Renderer>());

                                        p.ToggleKnife(false);

                                        break;
                                    }
                                }
                            }
                        }, 8);

                        gameRunning = true;

                        SpawnTimer();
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
                case "SET_TIMER":
                    SpawnTimer();

                    int newTime = int.Parse(data[0].Value);

                    if (timerLabel != null) timerLabel.text = ClockFormat(newTime);

                    if (newTime <= 0)
                    {
                        if (gameRunning)
                        {
                            EndGame(1);
                        }
                        else
                        {
                            Notify("Timer Ended!", title: "Timer");
                        }
                    }

                    break;
            }
        }

        private static void AssignRoles(int role, int count, List<int> rs)
        {
            for (int r = 0; r < count; r++)
            {
                int assignAttempts = 50;

                while (assignAttempts > 0)
                {
                    int roleSlot = Random.Range(0, count);

                    if (rs[roleSlot] == 0)
                    {
                        rs[roleSlot] = role;

                        assignAttempts = 0;
                    }

                    assignAttempts--;
                }
            }
        }

        private static void EndGame(int endCode)
        {
            TimerRunning = false;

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

            gameStateBtn.ElementColor = new(0, 1, 0);
            gameStateBtn.ElementName = "START GAME";
        }

        private static void Notify(string message, NotificationType type = NotificationType.Information, float displayTime = 1.5f, Texture2D? icon = null, string title = "Murder Mystery")
        {
            Notifier.Send(new()
            {
                ShowTitleOnPopup = true,
                Title = title,
                Message = message,
                Type = type,
                PopupLength = displayTime,
                CustomIcon = icon
            });
        }

        private static string ClockFormat(int seconds)
        {
            int minutes = Mathf.FloorToInt((float)seconds / 60);

            int remainderSeconds = seconds - minutes * 60;

            return minutes + ":" + (remainderSeconds < 10 ? "0" : "") + remainderSeconds;
        }

        private static void SpawnTimer()
        {
            if (timer != null) return;
            
            bool side = tSide == Side.Left;
            
            timer = Object.Instantiate(timerAsset, GameObject.Find("/RigManager(bonelab) [0]/PhysicsRig/Elbow" + (side ? "Lf" : "Rt")).transform);
            timer.transform.localPosition = side ? new(0.07f, 0.07f, 0.15f) : new(0.07f, 0.07f, 0.15f);
            timer.transform.localRotation = side ? Quaternion.Euler(45, 270, 0) : Quaternion.Euler(45, 270, 0);
            timer.transform.localScale = Vector3.one * 0.5f;

            timerLabel = timer.transform.Find("Canvas/Text").GetComponent<Text>();
            timerLabel.text = ClockFormat(roundTime);
        }

        public override void OnFixedUpdate()
        {
            MMM.UpdateQueue();
            Differencer.UpdateDiffs();
            Scheduler.UpdateSchedule();

            if (!timerRunning) return;

            secondTime = Mathf.Max(0, secondTime - Time.fixedUnscaledDeltaTime);

            if (secondTime > 0) return;
            
            secondTime = 1;

            roundTimer = Mathf.Max(0, roundTimer - 1);

            MMM.Broadcast("SET_TIMER:" + roundTimer);

            if (roundTimer <= 0) timerRunning = false;
        }

        public override void OnUpdate()
        {
            bool ctrl = Input.GetKey(KeyCode.LeftControl);

            if (Input.GetKeyDown(KeyCode.R) && ctrl)
            {
                gameRunning = false;
                TimerRunning = false;

                MMPlayer.Reset();
            }

            if (Input.GetKeyDown(KeyCode.S) && ctrl)
            {
                swapRolePriority = !swapRolePriority;

                MelonLogger.Msg(swapRolePriority ? "DETECTIVES WILL BE ASSIGNED FIRST" : "MURDERERS WILL BE ASSIGNED FIRST");
            }
        }
    }
}
