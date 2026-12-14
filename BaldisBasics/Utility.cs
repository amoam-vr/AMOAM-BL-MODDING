using System.Reflection;
using Il2CppSLZ.Marrow;
using MelonLoader;
using UnityEngine;

namespace BaldisBasics
{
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
                    try { schedule[s].action.Invoke(); } catch (Exception e) { MelonLogger.Error("ERROR WHILE EXECUTING SCHEDULE:\n" + e.ToString()); }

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
                originalDelay = time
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
        public bool closeOnError = true;
        public string identifier;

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

                if (current != null && diff.last != null && !diff.last.Equals(current))
                {
                    diff.onDiff.Invoke();
                }

                if (current == null)
                {
                    if (diff.last != null) diff.onDiff.Invoke();
                }

                if (diff.last == null)
                {
                    if (current != null) diff.onDiff.Invoke();
                }

                diff.last = current;
            }
        }

        public static Difference Track(Func<object> trackingValue, Action onDifference, bool closeOnException = true)
        {
            Difference newDiff = new()
            {
                last = trackingValue.Invoke(),
                current = trackingValue,
                onDiff = onDifference,
                closeOnError = closeOnException
            };

            diffs.Add(newDiff);

            return newDiff;
        }
    }

    internal class BundleLoader
    {
        public static AssetBundle LoadBundle(string bundleName)
        {
            Stream? stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(bundleName);

            MemoryStream ms = new();

            stream.CopyTo(ms);

            return AssetBundle.LoadFromMemory(ms.ToArray());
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
