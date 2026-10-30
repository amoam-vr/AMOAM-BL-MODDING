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
