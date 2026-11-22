using Il2Cpp;
using Il2CppSLZ.Bonelab;
using Il2CppSLZ.Marrow;
using Il2CppSLZ.Marrow.Interaction;
using Il2CppSLZ.Marrow.Pool;
using Il2CppSLZ.Marrow.Warehouse;
using Il2CppSLZ.SFX;
using LabFusion.Entities;
using LabFusion.Player;
using LabFusion.SDK.Modules;
using MelonLoader;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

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
        public Transform rig;
        
        public static BBPlayer? me = null;
        
        public static BBPlayer? Me
        {
            get
            {
                if (me == null)
                {
                    foreach (BBPlayer bbp in players)
                    {
                        if (bbp.rig.gameObject.name == "RigManager(bonelab) [0]")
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
    }

    public class BBCore : MelonMod
    {
        public static BBCore Instance;

        public static bool IsBaldi => Player.Avatar.Contains("Baldi");
        public static bool gameActive = false;
        
        public int activeNotebooks = 0;
        
        private bool gameSetup = false;
        private Difference? startButton;
        private GameObject startGame;
        private GameObject blackboardMenu;
        private List<Transform> rtps;
        private PlaytimeController playtime;
        private PrincipalController principal;
        private RulerController ruler;
        private GameObject exitPhase;
        private SimpleSFX exitPhaseSFX;

        public override void OnInitializeMelon()
        {
            Instance = this;

            ModuleManager.RegisterModule<BBM>();

            BoneLib.Hooking.OnLevelUnloaded += () =>
            {
                gameSetup = false;
                gameActive = false;
                startButton?.Close();
                BBPlayer.players.Clear();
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
                    if (col.gameObject.name.Equals("BlueLocker") && col.gameObject.GetComponent<BlueLocker>() == null)
                    {
                        col.gameObject.AddComponent<BlueLocker>();
                    }
                }

                foreach (LaserCursor cursor in Object.FindObjectsOfType<LaserCursor>(true))
                {
                    if (cursor.gameObject.name == "BaldiCursor" && !gameSetup)
                    {
                        GameSetup(cursor.transform.parent.parent);
                    }
                }

                foreach (SimpleSFX sfx in Object.FindObjectsOfType<SimpleSFX>(true))
                {
                    if (sfx.gameObject.name == "AllNotebooksComplete" && exitPhaseSFX == null) exitPhaseSFX = sfx;
                }

                foreach (PlayerTeleport pt in Object.FindObjectsOfType<PlayerTeleport>(true))
                {
                    if (pt.gameObject.name == "ExitPhase" && exitPhase == null) exitPhase = pt.gameObject;
                }
            }, 5);
        }

        private void GameSetup(Transform manager)
        {
            blackboardMenu = manager.Find("Content").gameObject;
            blackboardMenu.SetActive(true);
            startGame = blackboardMenu.transform.Find("Canvas/Start Game/START").gameObject;

            startButton = Differencer.Track(() => startGame.activeSelf, () =>
            {
                if (startGame.activeSelf && !gameActive && IsBaldi) BBM.Broadcast("START_ROUND");
            });

            gameSetup = true;
        }

        public void ReceiveMessage(List<StringKey> data, PlayerID sender)
        {
            switch (data[0].Key)
            {
                case "START_ROUND":
                    if (IsBaldi)
                    {
                        foreach (CrateSpawner notebookSpawner in Object.FindObjectsOfType<CrateSpawner>())
                        {
                            if (notebookSpawner.gameObject.name.Contains("Notebook")) notebookSpawner.SpawnSpawnable();
                        }
                    }
                    else
                    {
                        Player.Rig.GetComponent<RigManager>().Teleport(rtps[UnityEngine.Random.Range(0, 4)]);
                    }

                    for (int plr = 0; plr < 20; plr++)
                    {
                        PlayerID id = PlayerIDManager.GetPlayerID((byte)plr);

                        if (id != null)
                        {
                            NetworkPlayerManager.TryGetPlayer(id, out NetworkPlayer np);

                            BBPlayer.players.Add(new()
                            {
                                playerSlot = (byte)plr,
                                rig = np.MarrowEntity.transform.root
                            });
                        }
                    }

                    playtime.gameObject.SetActive(true);
                    principal.gameObject.SetActive(true);

                    blackboardMenu.SetActive(false);
                    gameActive = true;

                    break;
                case "PLAYTIME_WANDERING":
                    bool playtimeWandering = bool.Parse(data[0].Value);

                    playtime.navigator.enabled = playtimeWandering;
                    playtime.rb.isKinematic = !playtimeWandering;
                    playtime.jumpRopeTrigger.SetActive(playtimeWandering);
                    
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
                case "REGISTER_NOTEBOOK":
                    activeNotebooks++;

                    ruler.rulerSpeed = 0;

                    break;
                case "NOTEBOOK_FAILED":
                    ruler.rulerSpeed += 5;

                    break;
                case "NOTEBOOK_COMPLETED":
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

                    ruler.rulerSpeed += 15;

                    activeNotebooks--;

                    if (activeNotebooks <= 0)
                    {
                        Scheduler.Schedule(() =>
                        {
                            exitPhase.SetActive(true);
                            exitPhaseSFX.SIMPLEPLAY();
                        }, 3);
                    }

                    break;
            }
        }

        public override void OnFixedUpdate()
        {
            Scheduler.UpdateSchedule();
            Differencer.UpdateDiffs();
            BBM.UpdateQueue();
        }
    }
}
