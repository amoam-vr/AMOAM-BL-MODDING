using Il2CppSLZ.Marrow;
using MelonLoader;
using UnityEngine;

namespace BaldisBasics
{
    //public static class Player
    //{
    //    public static GameObject? Rig
    //    {
    //        get
    //        {
    //            return GameObject.Find("RigManager(bonelab) [0]");
    //        }
    //    }

    //    public static string Avatar
    //    {
    //        get
    //        {
    //            string avt = "";

    //            if (Rig != null) avt = Rig.GetComponent<RigManager>()._avatar.gameObject.name;

    //            return avt;
    //        }
    //    }

    //    public static RemapRig? RemapRig
    //    {
    //        get
    //        {
    //            RemapRig? rr = null;

    //            if (Rig != null) rr = Rig.transform.Find("RemapHeptaRig").GetComponent<RemapRig>();

    //            return rr;
    //        }
    //    }

    //    public static Transform? Chest
    //    {
    //        get
    //        {
    //            Transform? chest = null;

    //            if (Rig != null) chest = Rig.transform.Find("PhysicsRig/Chest");

    //            return chest;
    //        }
    //    }
    //}

    public class ScheduledAction
    {
        public Action action;
        public float delay = 1;
        public float originalDelay = 1;
        public int executions = 1;
        public bool infinite = false;

        public void End()
        {
            infinite = false;
            executions = 0;
        }
    }

    internal class Scheduler
    {
        private static List<ScheduledAction?> schedule = new();

        public static void UpdateSchedule()
        {
            if (schedule.Count == 0) return;

            for (int s = schedule.Count - 1; s >= 0; s--)
            {
                if (schedule[s] == null)
                {
                    schedule.RemoveAt(s);

                    continue;
                }

                schedule[s].delay = Mathf.Max(0, schedule[s].delay - Time.fixedUnscaledDeltaTime);

                if (schedule[s].delay <= 0)
                {
                    try { schedule[s].action.Invoke(); } catch (Exception e) { MelonLoader.MelonLogger.Error("ERROR WHILE EXECUTING SCHEDULE:\n" + e.ToString()); }

                    schedule[s].delay = schedule[s].originalDelay;
                    schedule[s].executions--;

                    if (!schedule[s].infinite && schedule[s].executions <= 0)
                    {
                        schedule.RemoveAt(s);
                    }
                }
            }
        }

        public static ScheduledAction Schedule(Action action, float time, int executions = 1)
        {
            ScheduledAction normalSchedule = new()
            {
                action = action,
                delay = time,
                originalDelay = time,
                executions = executions
            };

            schedule.Add(normalSchedule);

            return normalSchedule;
        }

        public static ScheduledAction ScheduleInf(Action action, float time)
        {
            ScheduledAction infSchedule = new()
            {
                action = action,
                delay = time,
                originalDelay = time,
                infinite = true
            };

            schedule.Add(infSchedule);

            return infSchedule;
        }
    }

    internal class Difference
    {
        public object? last;
        public Func<object?> current;
        public Action onDiff;
        public bool running = true;

        public void Close()
        {
            running = false;
        }
    }

    internal static class Differencer
    {
        private static List<Difference> diffs = new();

        public static void UpdateDiffs()
        {
            if (diffs.Count == 0) return;

            for (int d = diffs.Count - 1; d >= 0; d--)
            {
                if (diffs[d] == null || !diffs[d].running) diffs.RemoveAt(d);
            }

            foreach (Difference diff in diffs)
            {
                if (diff.current.Invoke() != null && diff.last != null && !diff.last.Equals(diff.current.Invoke()))
                {
                    diff.onDiff.Invoke();
                }

                if (diff.current.Invoke() == null)
                {
                    if (diff.last != null) diff.onDiff.Invoke();
                }

                if (diff.last == null)
                {
                    if (diff.current.Invoke() != null) diff.onDiff.Invoke();
                }

                diff.last = diff.current.Invoke();
            }
        }

        public static Difference Track(Func<object> trackingValue, Action onDifference)
        {
            Difference newDiff = new()
            {
                last = trackingValue.Invoke(),
                current = trackingValue,
                onDiff = onDifference
            };

            diffs.Add(newDiff);

            return newDiff;
        }
    }

    [RegisterTypeInIl2Cpp]
    public class Trigger : MonoBehaviour
    {
        public Action<Collider, GameObject> OnHit;

        internal void OnTriggerEnter(Collider hit)
        {
            OnHit.Invoke(hit, gameObject);
        }
    }
}
