using Il2CppSLZ.Bonelab;
using MelonLoader;
using UnityEngine;
using Toolbox.Utility;
using Object = UnityEngine.Object;

[assembly: MelonInfo(typeof(Toolbox.Main), "Toolbox", "1.0.0", "AMOAM")]
[assembly: MelonGame("Stress Level Zero", "BONELAB")]
[assembly: MelonColor(255, 100, 100, 100)]
[assembly: MelonAuthorColor(255, 255, 60, 0)]

namespace Toolbox
{
    public class Main : MelonMod
    {
        public override void OnInitializeMelon()
        {
            Scheduler.ScheduleInf(() =>
            {
                foreach (PageItemView piv in Object.FindObjectsOfType<PageItemView>(true))
                {
                    if (piv.gameObject.name.Equals("button_Region_W") && piv.transform.parent.GetComponent<MenuAttacher>() == null)
                    {
                        piv.transform.parent.gameObject.AddComponent<MenuAttacher>();
                    }
                }
            }, 2);
        }

        public override void OnFixedUpdate()
        {
            Scheduler.UpdateSchedule();
            Differencer.UpdateDiffs();
        }
    }
}
