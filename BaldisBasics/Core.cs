using Il2CppSLZ.Bonelab;
using Il2CppSLZ.Marrow.Interaction;
using MelonLoader;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

[assembly: MelonInfo(typeof(BaldisBasics.Core), "Baldi's Basics", "1.0.0", "AMOAM")]
[assembly: MelonGame("Stress Level Zero", "BONELAB")]

namespace BaldisBasics
{
    public class Core : MelonMod
    {
        public override void OnInitializeMelon()
        {
            Scheduler.ScheduleInf(() =>
            {
                foreach (NavMeshAgent agent in Object.FindObjectsOfType<NavMeshAgent>(true))
                {
                    if (agent.gameObject.name.Contains("Playtime") && agent.GetComponent<PlaytimeController>() == null) agent.gameObject.AddComponent<PlaytimeController>();
                    if (agent.gameObject.name.Contains("Principal") && agent.GetComponent<PrincipalController>() == null) agent.gameObject.AddComponent<PrincipalController>();
                }

                foreach (MarrowEntity me in Object.FindObjectsOfType<MarrowEntity>(true))
                {
                    if (me.gameObject.name.Contains("Ruler") && me.GetComponent<RulerController>() == null) me.gameObject.AddComponent<RulerController>();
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
                    if (cursor.gameObject.name == "BaldiCursor")
                    {
                        cursor.transform.parent.parent.gameObject.AddComponent<GameManager>();
                    }
                }
            }, 5);
        }

        public override void OnFixedUpdate()
        {
            Scheduler.UpdateSchedule();
            Differencer.UpdateDiffs();
        }
    }
}
