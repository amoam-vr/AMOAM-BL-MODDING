using MelonLoader;
using UnityEngine;
using Il2CppSLZ.Marrow;
using MelonLoader.Logging;

namespace AMachineOnAMission.Utility
{
    internal static class Debug
    { 
        public static void Log(object msg)
        {
            MelonLogger.Msg(ColorARGB.OrangeRed, msg.ToString());
        }
    }

    internal static class Rig
    {
        private static Transform? root = null;
        private static RigManager? rigManager = null;
        private static Player_Health? health = null;
        private static PhysicsRig? physicsRig = null;

        public static Transform? Root
        { 
            get
            {
                if (root == null)
                {
                    GameObject r = GameObject.Find("/RigManager(bonelab) [0]");

                    if (r != null) root = r.transform;
                }

                return root;
            }
        }

        public static RigManager? RigManager
        {
            get
            {
                if (rigManager == null) rigManager = Root.GetComponent<RigManager>();

                return rigManager;
            }
        }

        public static Player_Health? Health
        {
            get
            {
                if (health == null) health = Root.GetComponent<Player_Health>();

                return health;
            }
        }

        public static PhysicsRig? PhysicsRig
        {
            get
            {
                if (physicsRig == null) physicsRig = Root.Find("PhysicsRig").GetComponent<PhysicsRig>();

                return physicsRig;
            }
        }

        public static string Avatar
        {
            get
            {
                string name = "";

                if (RigManager.avatar != null) name = RigManager.avatar.gameObject.name;
                
                return name;
            }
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
                object? current = null;

                try
                {
                    current = diff.current.Invoke();
                }
                catch (Exception e)
                {
                    MelonLogger.Warning("DIFFERENCE HAS CLOSED: " + e.ToString());

                    diff.Close();

                    continue;
                }

                if (current != null && diff.last != null && !diff.last.Equals(current)) diff.onDiff.Invoke();

                if ((current == null && diff.last != null) || (diff.last == null && current != null)) diff.onDiff.Invoke();

                diff.last = current;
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
    public class HitCollector : MonoBehaviour
    {
        public Action<Collision, GameObject> OnHit;
        
        internal void OnCollisionEnter(Collision hit)
        {
            OnHit.Invoke(hit, gameObject);
        }
    }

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
}
