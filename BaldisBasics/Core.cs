using Il2CppSLZ.Bonelab;
using Il2CppSLZ.Marrow;
using Il2CppSLZ.Marrow.Interaction;
using Il2CppSLZ.Marrow.Warehouse;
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
                        if (bbp.rig.gameObject.name == "RigManager(bonelab) [0]") return bbp;
                    }
                }

                return null;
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
        
        private bool gameSetup = false;
        private bool gameActive = false;
        private Difference? startButton;
        private GameObject startGame;
        private GameObject blackboardMenu;
        private List<Transform> rtps;
        private PlaytimeController playtime;
        private PrincipalController principal;
        private int activeNotebooks = 0;

        public override void OnInitializeMelon()
        {
            Instance = this;

            ModuleManager.RegisterModule<BBM>();

            BoneLib.Hooking.OnLevelUnloaded += () =>
            {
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
                    if (me.gameObject.name.Contains("Ruler") && me.GetComponent<RulerController>() == null) me.gameObject.AddComponent<RulerController>();
                    if (me.gameObject.name.Contains("Notebook") && me.GetComponent<NotebookController>() == null) me.gameObject.AddComponent<NotebookController>();
                }

                foreach (BoxCollider col in Object.FindObjectsOfType<BoxCollider>())
                {
                    if (col.gameObject.name.Equals("BlueLocker") && col.gameObject.GetComponent<BlueLocker>() == null)
                    {
                        col.gameObject.AddComponent<BlueLocker>();
                    }
                }

                foreach (LaserCursor cursor in Object.FindObjectsOfType<LaserCursor>())
                {
                    if (cursor.gameObject.name == "BaldiCursor" && !gameSetup)
                    {
                        GameSetup(cursor.transform.parent.parent);
                    }
                }
            }, 5);
        }

        public void RegisterNotebook()
        {
            activeNotebooks++;
        }

        private void GameSetup(Transform manager)
        {
            blackboardMenu = manager.Find("Content").gameObject;
            blackboardMenu.SetActive(true);
            startGame = blackboardMenu.transform.Find("Canvas/Start Game/START").gameObject;

            startButton = Differencer.Track(() => startGame.activeSelf, () =>
            {
                if (startGame.activeSelf && !gameActive && IsBaldi)
                {
                    BBM.Broadcast("START_ROUND");
                }
            });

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

            gameSetup = true;
        }

        public void ReceiveMessage(List<StringKey> data, PlayerID sender)
        {
            switch (data[0].Key)
            {
                case "START_ROUND":
                    gameActive = true;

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

                    playtime.gameObject.SetActive(true);
                    principal.gameObject.SetActive(true);

                    blackboardMenu.SetActive(false);
                    break;
                case "PLAYTIME_WANDERING":
                    bool playtimeWandering = bool.Parse(data[0].Value);

                    playtime.navigator.enabled = playtimeWandering;
                    playtime.rb.isKinematic = !playtimeWandering;
                    playtime.jumpRopeTrigger.SetActive(playtimeWandering);
                    
                    break;
                case "PLAYTIME_WANDER":
                    playtime.GetComponent<NavMeshAgent>().destination = new(float.Parse(data[1].Value), float.Parse(data[2].Value), float.Parse(data[3].Value));
                    playtime.randomSFX.RANDOMPLAY();

                    break;
                case "SYNC_PLAYTIME":
                    playtime.transform.position = new(float.Parse(data[1].Value), float.Parse(data[2].Value), float.Parse(data[3].Value));
                    
                    break;
                case "SYNC_PRINCIPAL":
                    principal.transform.position = new(float.Parse(data[1].Value), float.Parse(data[2].Value), float.Parse(data[3].Value));
                    
                    
                    break;
            }
        }

        public override void OnFixedUpdate()
        {
            Scheduler.UpdateSchedule();
            Differencer.UpdateDiffs();
            BBM.UpdateQueue();

            if (!IsBaldi) return;
            

        }
    }
}
