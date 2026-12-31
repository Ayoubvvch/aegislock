namespace AegisLock.Core;

public static class ScheduleEvaluator
{
    public static FocusSchedule? GetActiveSchedule(IEnumerable<FocusSchedule> schedules, DateTime localNow)
    {
        int dow = (int)localNow.DayOfWeek; // 0=Sunday..6=Saturday
        int prevDow = (dow + 6) % 7;
        var nowTime = TimeOnly.FromDateTime(localNow);

        foreach (var s in schedules)
        {
            if (!s.Enabled) continue;
            if (!TimeOnly.TryParse(s.Start, out var start)) continue;
            if (!TimeOnly.TryParse(s.End, out var end)) continue;
            if (start == end) continue;

            if (start < end)
            {
                // Same-day window
                if (s.Days.Contains(dow) && nowTime >= start && nowTime < end)
                    return s;
            }
            else
            {
                // Overnight window (e.g. 22:00 -> 06:00)
                if ((s.Days.Contains(dow) && nowTime >= start) || (s.Days.Contains(prevDow) && nowTime < end))
                    return s;
            }
        }
        return null;
    }

    public static int RemainingSecondsInSchedule(FocusSchedule s, DateTime localNow)
    {
        if (!TimeOnly.TryParse(s.End, out var end)) return 0;
        var target = localNow.Date + end.ToTimeSpan();
        if (target <= localNow)
            target = target.AddDays(1);
        return Math.Max(0, (int)(target - localNow).TotalSeconds);
    }
}
