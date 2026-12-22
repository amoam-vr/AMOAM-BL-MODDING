using Il2Cpp;
using Il2CppSLZ.Bonelab;
using Il2CppSLZ.Marrow;
using Il2CppSLZ.Marrow.Interaction;
using Il2CppSLZ.Marrow.Pool;
using Il2CppSLZ.Marrow.SceneStreaming;
using Il2CppSLZ.Marrow.Warehouse;
using Il2CppSLZ.SFX;
using LabFusion.Entities;
using LabFusion.Player;
using LabFusion.SDK.Modules;
using MelonLoader;
using UnityEngine;
using UnityEngine.AI;
using BoneLib.BoneMenu;
using Object = UnityEngine.Object;
using Page = BoneLib.BoneMenu.Page;
using Il2CppSLZ.Marrow.Zones;

[assembly: MelonInfo(typeof(BaldisBasics.BBCore), "Baldi's Basics", "1.0.0", "AMOAM")]
[assembly: MelonGame("Stress Level Zero", "BONELAB")]

namespace BaldisBasics
{
    internal class BBPlayer
    {
        public static List<BBPlayer> players = new();

        public byte playerSlot;
        public bool hidden = false;
        public bool alive = false;
        public Transform chest;
        public Transform rig;
        public Rigidbody chestRB;
        public string avatar => rig.GetComponent<RigManager>()._avatar.gameObject.name;
        public RemapRig remapRig => rig.Find("RemapHeptaRig").GetComponent<RemapRig>();
        
        private static BBPlayer? me = null;
        
        public static BBPlayer? Me
        {
            get
            {
                if (me == null)
                {
                    foreach (BBPlayer bbp in players)
                    {
                        if (bbp.rig.gameObject.name.Contains("RigManager(bonelab)"))
                        {
                            me = bbp;

                            break;
                        }
                    }
                }

                return me;
            }
        }

        public static BBPlayer? FromRig(Transform rig)
        {
            foreach (BBPlayer bbp in players)
            {
                if (bbp.rig == rig) return bbp;
            }

            return null;
        }

        public static BBPlayer? FromID(byte id)
        {
            foreach (BBPlayer bbp in players)
            {
                if (bbp.playerSlot == id) return bbp;
            }

            return null;
        }

        public static void Reset()
        {
            me = null;
            players.Clear();
        }
    }

    public class BBCore : MelonMod
    {
        public static BBCore Instance;

        public static bool IsBaldi => BBPlayer.Me.avatar.Contains("Baldi");
        public static bool gameActive = false;
        public static int activeNotebooks = 0;

        private static Transform spawn => Object.FindObjectOfType<PlayerMarker>().transform;

        private static bool gameSetup = false;
        private static bool exiting = false;
        private static Difference? startButton;
        private static GameObject? startGame;
        private static GameObject? blackboardMenu;
        private static PlaytimeController? playtime;
        private static PrincipalController? principal;
        private static RulerController? ruler;
        private static GameObject? exitPhase;
        private static SimpleSFX? exitPhaseSFX;
        private static SimpleSFX? escapeSFX;
        private static SimpleSFX? gameOverSFX;
        private static SimpleSFX? deathSFX;
        private static FloatElement rulerMinimumSpeed;
        private static FloatElement rulerMaximumSpeed;
        private static FloatElement rulerTeleportDistance;

        public override void OnInitializeMelon()
        {
            Instance = this;

            ModuleManager.RegisterModule<BBM>();

            Page mainMenu = Page.Root.CreatePage("Baldi's Basics", new(0, 1, 0));

            rulerMinimumSpeed = mainMenu.CreateFloat("Fastest Ruler Speed", new(1, 1, 1), RulerController.minRulerCooldown, 0.1f, 0.1f, 5, val =>
            {
                BBM.Broadcast("MIN_RULER_SPEED:" + val);
            });

            rulerMaximumSpeed = mainMenu.CreateFloat("Slowest Ruler Speed", new(1, 1, 1), RulerController.maxRulerCooldown, 0.1f, 0.1f, 5, val =>
            {
                BBM.Broadcast("MAX_RULER_SPEED:" + val);
            });

            rulerTeleportDistance = mainMenu.CreateFloat("Ruler Teleport Distance", new(1, 1, 1), RulerController.maxMoveDistance, 1, 0.5f, 50, val =>
            {
                BBM.Broadcast("MAX_RULER_DISTANCE:" + val);
            });

            BoneLib.Hooking.OnLevelUnloaded += () =>
            {
                gameSetup = false;
                gameActive = false;
                startGame = null;
                blackboardMenu = null;
                ruler = null;
                exitPhase = null;
                exitPhaseSFX = null;
                escapeSFX = null;
                gameOverSFX = null;
                deathSFX = null;
                playtime = null;
                principal = null;

                BBPlayer.Reset();
            };

            Scheduler.ScheduleInf(() =>
            {
                foreach (NavMeshAgent agent in Object.FindObjectsOfType<NavMeshAgent>(true))
                {
                    if (agent.gameObject.name.Contains("Playtime") && agent.GetComponent<PlaytimeController>() == null) playtime = agent.gameObject.AddComponent<PlaytimeController>();
                    if (agent.gameObject.name.Contains("Principal") && agent.GetComponent<PrincipalController>() == null) principal = agent.gameObject.AddComponent<PrincipalController>();
                }

                foreach (MarrowEntity me in Object.FindObjectsOfType<MarrowEntity>(true))
                {
                    if (me.gameObject.name.Contains("Ruler") && me.GetComponent<RulerController>() == null) ruler = me.gameObject.AddComponent<RulerController>();
                    if (me.gameObject.name.Contains("Notebook") && me.GetComponent<NotebookController>() == null) me.gameObject.AddComponent<NotebookController>();
                }

                foreach (BoxCollider col in Object.FindObjectsOfType<BoxCollider>(true))
                {
                    if (col.gameObject.name.Equals("BlueLocker") && col.gameObject.GetComponent<BlueLocker>() == null) col.gameObject.AddComponent<BlueLocker>();
                    if (col.gameObject.name.Equals("Exit") && col.gameObject.GetComponent<Trigger>() == null)
                    {
                        col.gameObject.AddComponent<Trigger>().OnHit = (Collider hit, GameObject receiver) =>
                        {
                            if (exiting && hit.gameObject.name.Equals("Chest"))
                            {
                                BBPlayer.Me.rig.GetComponent<RigManager>().Teleport(spawn.position);

                                exiting = false;

                                BBM.Broadcast("PLAYER_ESCAPED:" + PlayerIDManager.LocalSmallID);

                                exitPhase.SetActive(false);
                            }
                        };
                    }
                }

                foreach (LaserCursor cursor in Object.FindObjectsOfType<LaserCursor>(true))
                {
                    if (cursor.gameObject.name == "BaldiCursor" && !gameSetup) GameSetup(cursor.transform.parent.parent);
                }

                foreach (SimpleSFX sfx in Object.FindObjectsOfType<SimpleSFX>(true))
                {
                    if (sfx.gameObject.name == "AllNotebooksComplete" && exitPhaseSFX == null) exitPhaseSFX = sfx;
                    if (sfx.gameObject.name == "Escape" && escapeSFX == null) escapeSFX = sfx;
                    if (sfx.gameObject.name == "GameOver" && gameOverSFX == null) gameOverSFX = sfx;
                    if (sfx.gameObject.name == "Death" && deathSFX == null) deathSFX = sfx;
                }

                foreach (PlayerTeleport pt in Object.FindObjectsOfType<PlayerTeleport>(true))
                {
                    if (pt.gameObject.name == "ExitPhase" && exitPhase == null) exitPhase = pt.gameObject;
                }

                foreach (CrateSpawner cs in Object.FindObjectsOfType<CrateSpawner>(true))
                {
                    try
                    {
                        GameObject vendingMachine = cs.transform.parent.gameObject;

                        if (vendingMachine.name.Equals("SodaMachine") && vendingMachine.GetComponent<VendingMachine>() == null) vendingMachine.AddComponent<VendingMachine>();
                    } catch { }
                }
            }, 2);
        }

        private void GameSetup(Transform manager)
        {
            blackboardMenu = manager.Find("Content").gameObject;
            blackboardMenu.transform.Find("Canvas").gameObject.SetActive(true);
            blackboardMenu.transform.Find("NotInstalled").gameObject.SetActive(false);
            blackboardMenu.SetActive(true);

            startGame = blackboardMenu.transform.Find("Canvas/Start Game/START").gameObject;

            startButton = Differencer.Track(() => startGame.activeSelf, () =>
            {
                if (startGame.activeSelf && !gameActive) BBM.Broadcast("START_ROUND");
            });

            gameSetup = true;
        }

        public void ReceiveMessage(List<StringKey> data, PlayerID sender)
        {
            switch (data[0].Key)
            {
                case "START_ROUND":
                    for (int plr = 0; plr < 20; plr++)
                    {
                        PlayerID id = PlayerIDManager.GetPlayerID((byte)plr);

                        if (id != null)
                        {
                            NetworkPlayerManager.TryGetPlayer(id, out NetworkPlayer np);

                            Transform playerRig = np.MarrowEntity.transform.root;

                            BBPlayer newPlayer = new()
                            {
                                playerSlot = (byte)plr,
                                rig = playerRig,
                                chest = playerRig.Find("PhysicsRig/Chest"),
                                chestRB = playerRig.Find("PhysicsRig/Chest").GetComponent<Rigidbody>(),
                                alive = true
                            };

                            MelonLogger.Msg(np.Username + "'S RIG IS " + newPlayer.rig);
                            MelonLogger.Msg(np.Username + "'S CHEST IS " + newPlayer.chest);
                            MelonLogger.Msg(np.Username + " IS " + newPlayer.avatar);
                            MelonLogger.Msg("REGISTERED " + np.Username);

                            BBPlayer.players.Add(newPlayer);
                        }
                    }

                    if (!IsBaldi)
                    {
                        foreach (CrateSpawner notebookSpawner in Object.FindObjectsOfType<CrateSpawner>())
                        {
                            if (notebookSpawner.gameObject.name.Contains("Notebook")) notebookSpawner.SpawnSpawnable();
                        }

                        BBPlayer.Me.rig.GetComponent<RigManager>().Teleport(GameObject.Find("Map/GameSpawn").transform.position);
                    }

                    playtime.gameObject.SetActive(true);
                    principal.gameObject.SetActive(true);
                    blackboardMenu.SetActive(false);

                    gameActive = true;
                    activeNotebooks = 7;
                    RulerController.rulerSpeed = 0;

                    break;
                case "PLAYTIME_WANDERING":
                    bool playtimeWandering = bool.Parse(data[0].Value);

                    playtime.navigator.enabled = playtimeWandering;
                    playtime.rb.isKinematic = !playtimeWandering;

                    if (playtimeWandering)
                    {
                        Scheduler.Schedule(() =>
                        {
                            playtime.jumpRopeTrigger.SetActive(true);
                        }, 15);
                    }
                    else
                    {
                        playtime.jumpRopeTrigger.SetActive(false);
                    }
                    
                    break;
                case "PLAYTIME_NAVIGATE":
                    playtime.navigator.destination = new(float.Parse(data[1].Value), float.Parse(data[2].Value), float.Parse(data[3].Value));
                    playtime.WanderSFX();

                    break;
                case "SYNC_PLAYTIME":
                    playtime.transform.position = new(float.Parse(data[1].Value), float.Parse(data[2].Value), float.Parse(data[3].Value));
                    
                    break;
                case "PRINCIPAL_NAVIGATE":
                    principal.navigator.destination = new(float.Parse(data[1].Value), float.Parse(data[2].Value), float.Parse(data[3].Value));
                    principal.WanderSFX();

                    break;
                case "PRINCIPAL_CHASING":
                    bool chasing = bool.Parse(data[0].Value);

                    principal.chasingSomeoneElse = chasing;
                    break;
                case "SYNC_PRINCIPAL":
                    principal.transform.position = new(float.Parse(data[1].Value), float.Parse(data[2].Value), float.Parse(data[3].Value));
                    
                    break;
                case "NOTEBOOK_FAILED":
                    ruler.SpeedUp(3);

                    break;
                case "NOTEBOOK_COMPLETED":
                    ruler.SpeedUp(10);

                    activeNotebooks--;

                    if (activeNotebooks <= 0)
                    {
                        Scheduler.Schedule(() =>
                        {
                            exiting = true;
                            exitPhase.SetActive(true);
                            exitPhaseSFX.SIMPLEPLAY();
                        }, 3);
                    }

                    foreach (NotebookController notebook in Object.FindObjectsOfType<NotebookController>(true))
                    {
                        if (notebook.gameObject.name.Contains(data[0].Value))
                        {
                            Scheduler.Schedule(() =>
                            {
                                notebook.GetComponent<Poolee>().Despawn();
                            }, 1);
                        }
                    }

                    break;
                case "PLAYER_ESCAPED":
                    BBPlayer.FromID(byte.Parse(data[0].Value)).alive = false;

                    if (IsBaldi) GameOverCheck();

                    break;
                case "CATCH_PLAYER":
                    byte caughtPlayer = byte.Parse(data[0].Value);

                    if (caughtPlayer == PlayerIDManager.LocalSmallID)
                    {
                        BBPlayer.Me.rig.GetComponent<Player_Health>().healthMode = Health.HealthMode.Mortal;
                        BBPlayer.Me.rig.GetComponent<Player_Health>().ApplyKillDamage();

                        deathSFX.SIMPLEPLAY();

                        Scheduler.Schedule(() =>
                        {
                            BBPlayer.Me.rig.GetComponent<RigManager>().Teleport(spawn.position);
                        }, 2);

                        exitPhase.SetActive(false);
                    }

                    BBPlayer.FromID(caughtPlayer).alive = false;

                    if (IsBaldi) GameOverCheck();

                    break;
                case "GAME_OVER":
                    gameActive = false;

                    playtime.gameObject.SetActive(false);
                    principal.gameObject.SetActive(false);

                    exitPhase.SetActive(false);

                    gameOverSFX.SIMPLEPLAY();

                    Scheduler.Schedule(() =>
                    {
                        BBPlayer.Me.rig.GetComponent<RigManager>().Teleport(GameObject.Find("Map/GameSpawn").transform.position);
                    }, 4);

                    break;
                case "RULER_SLAP":
                    if (!IsBaldi) RulerController.slap.SIMPLEPLAY();
                    
                    break;
                case "MIN_RULER_SPEED":
                    RulerController.minRulerCooldown = rulerMinimumSpeed.Value = float.Parse(data[0].Value);

                    break;
                case "MAX_RULER_SPEED":
                    RulerController.maxRulerCooldown = rulerMaximumSpeed.Value = float.Parse(data[0].Value);

                    break;
                case "MAX_RULER_DISTANCE":
                    RulerController.maxMoveDistance = rulerTeleportDistance.Value = float.Parse(data[0].Value);

                    break;
                case "VEND_SODA":
                    Vector3 sodaDispenser = new(float.Parse(data[1].Value), float.Parse(data[2].Value), float.Parse(data[3].Value));

                    foreach (VendingMachine vend in Object.FindObjectsOfType<VendingMachine>())
                    {
                        if (Vector3.Distance(vend.transform.position, sodaDispenser) < 2) vend.Vend();
                    }

                    break;
            }
        }

        private void GameOverCheck()
        {
            int inGame = BBPlayer.players.Count;
            
            foreach (BBPlayer bbp in BBPlayer.players)
            {
                if (!bbp.alive) inGame--;
            }

            if (inGame <= 1 && IsBaldi) BBM.Broadcast("GAME_OVER");
        }

        public override void OnFixedUpdate()
        {
            Scheduler.UpdateSchedule();
            Differencer.UpdateDiffs();
            BBM.UpdateQueue();
        }
    }
}
