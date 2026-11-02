using System.Text.RegularExpressions;
using AMachineOnAMission.Utility;
using BoneLib;
using Il2CppSLZ.Marrow;
using Il2CppSLZ.Marrow.Warehouse;
using LabFusion.Player;
using MelonLoader;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Il2CppSLZ.Marrow.UnityExtensions.TransformExtensions;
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
        private Difference? avatarSwitch;
        private bool inScene = false;

        public override void OnInitializeMelon()
        {
            Debug.Log("BEGIN");

            FixedUpdateHook += Differencer.UpdateDiffs;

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

            //Hooking.OnLevelLoaded += level =>
            //{
            //    avatarSwitch = Differencer.Track(() => Rig.Avatar, () =>
            //    {
            //        Debug.Log("AVATAR CHANGED TO: " + Regex.Replace(Rig.Avatar, ".{7}$", "").ToUpper());

            //        if (Rig.Avatar.Contains("AMOAM"))
            //        {
            //            controller = Rig.Root.gameObject.AddComponent<MachineController>();
            //        }
            //        else
            //        {
            //            if (controller != null) Object.Destroy(controller);
            //        }
            //    });
            //};

            //Hooking.OnLevelUnloaded += () =>
            //{
            //    avatarSwitch?.Close();
            //};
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
