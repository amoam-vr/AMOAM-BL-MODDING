using Il2CppSLZ.Marrow;
using Il2CppSLZ.Marrow.Warehouse;
using LabFusion.Marrow.Integration;
using MelonLoader;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BaldisBasics
{
    [RegisterTypeInIl2Cpp]
    public class GameManager : MonoBehaviour
    {
        private bool gameActive = false;
        private Difference? startButton;
        private Difference? startRPCReceiver;
        private GameObject startGame;
        private GameObject startGameRPCReceive;
        private GameObject blackboardMenu;
        private RPCEvent startGameRPC;
        private List<Transform> rtps;
        private bool IsBaldi => Player.Avatar.Contains("Baldi");

        internal void Awake()
        {
            blackboardMenu = transform.Find("Content").gameObject;
            blackboardMenu.SetActive(true);
            startGame = blackboardMenu.transform.Find("Canvas/Start Game/START").gameObject;
            startGameRPC = transform.Find("RPC_StartGame").GetComponent<RPCEvent>();
            startGameRPCReceive = startGameRPC.transform.Find("START").gameObject;

            startButton = Differencer.Track(() => startGame.activeSelf, () =>
            {
                if (startGame.activeSelf && !gameActive && IsBaldi)
                {
                    startGameRPC.Invoke();
                }
            });

            startRPCReceiver = Differencer.Track(() => startGameRPCReceive.activeSelf, () =>
            {
                gameActive = true;

                if (IsBaldi)
                {
                    foreach (CrateSpawner notebookSpawner in Object.FindObjectsOfType<CrateSpawner>())
                    {
                        if (notebookSpawner.gameObject.name.Contains("Notebook"))
                        {
                            notebookSpawner.SpawnSpawnable();
                        }
                    }
                }
                else
                {
                    Player.Rig.GetComponent<RigManager>().Teleport(rtps[UnityEngine.Random.Range(0, 4)]);
                }
            });
        }

        internal void OnDestroy()
        {
            startButton?.Close();
            startRPCReceiver?.Close();
        }
    }
}
