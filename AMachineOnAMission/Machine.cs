using AMachineOnAMission.Utility;
using Il2CppSLZ.Marrow.Warehouse;
using MelonLoader;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = AMachineOnAMission.Utility.Debug;
using Object = UnityEngine.Object;
using Rig = AMachineOnAMission.Utility.Rig;

[assembly: MelonInfo(typeof(AMachineOnAMission.Main.Machine), "AMOAM", "♾️", "AMOAM")]
[assembly: MelonGame("Stress Level Zero", "BONELAB")]
[assembly: MelonColor(255, 255, 60, 0)]
[assembly: MelonAuthorColor(255, 0, 0, 0)]

namespace AMachineOnAMission.Main
{
    public class Machine : MelonMod
    {
        private Action FixedUpdateHook;
        private bool inScene = false;

        public override void OnInitializeMelon()
        {
            Debug.Log("BEGIN");

            FixedUpdateHook += Differencer.UpdateDiffs;
            FixedUpdateHook += Scheduler.UpdateSchedule;

            Differencer.Track(() => SceneManager.sceneCount, () =>
            {
                if (SceneManager.sceneCount == 1 && GameObject.Find("GameplaySystems [0]") != null)
                {
                    inScene = true;

                    GameObject.Find("RigManager(bonelab) [0]").AddComponent<MachineController>();
                }

                if (SceneManager.sceneCount > 1 && inScene)
                {
                    inScene = false;
                }
            });
        }

        public override void OnUpdate()
        {
            if (Input.GetKeyDown(KeyCode.M) && Input.GetKey(KeyCode.LeftControl))
            {
                Rig.RigManager.SwapAvatarCrate(new Barcode("AMOAM.AMOAM.Avatar.AMOAM"), true);
            }
        }

        public override void OnFixedUpdate()
        {
            FixedUpdateHook?.Invoke();
        }
    }
}
