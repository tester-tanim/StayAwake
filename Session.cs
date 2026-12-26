// Stay Awake for Windows - port of https://github.com/MrSIHAB/caffeine
// Original Copyright (c) 2026 Shoaib Hossain (@MrSIHAB), MIT License (see license.txt)
using System;

namespace StayAwake
{
    // Timer and safeguard rules. No Windows calls here, so it can be tested anywhere.
    public class Session
    {
        // Minutes per preset; 0 means infinite.
        public static readonly int[] Presets = { 15, 30, 45, 60, 0 };
        public static readonly int[] Guards = { 0, 10, 15, 20 };

        public bool Active { get; private set; }
        public int Selected { get; private set; }
        DateTime end;
        TimeSpan total;

        public Session(int selected) { Select(selected); }

        public void Select(int minutes)
        {
            Selected = Array.IndexOf(Presets, minutes) >= 0 ? minutes : Presets[0];
        }

        public static int Step(int minutes, int direction)
        {
            int i = Math.Max(0, Array.IndexOf(Presets, minutes)) + direction;
            return Presets[Math.Max(0, Math.Min(Presets.Length - 1, i))];
        }

        public static string Label(int minutes)
        {
            return minutes == 0 ? "\u221E" : minutes == 60 ? "1h" : minutes + "m";
        }

        public bool Infinite { get { return Selected == 0; } }

        public void Start(int minutes, DateTime now)
        {
            Select(minutes);
            total = TimeSpan.FromMinutes(Selected);
            end = now + total;
            Active = true;
        }

        public void Stop() { Active = false; }

        public void Extend(int minutes, DateTime now)
        {
            if (!Active || Infinite) return;
            TimeSpan extra = TimeSpan.FromMinutes(minutes);
            end = (end > now ? end : now) + extra;
            total += extra;
        }

        public TimeSpan Remaining(DateTime now)
        {
            if (!Active || Infinite) return TimeSpan.Zero;
            return end > now ? end - now : TimeSpan.Zero;
        }

        // Returns true when a timed session has just run out.
        public bool Expire(DateTime now)
        {
            if (!Active || Infinite || now < end) return false;
            Active = false;
            return true;
        }

        // 1 = full cup, 0 = empty.
        public float Progress(DateTime now)
        {
            if (!Active) return 0f;
            if (Infinite) return 1f;
            return (float)Math.Max(0, Math.Min(1, Remaining(now).TotalSeconds / total.TotalSeconds));
        }

        public static bool BatteryTooLow(int guard, bool unplugged, int percent)
        {
            return guard > 0 && unplugged && percent >= 0 && percent <= guard;
        }

        public static string Clock(TimeSpan t)
        {
            long s = (long)Math.Ceiling(t.TotalSeconds);
            if (s >= 3600) return string.Format("{0}:{1:00}:{2:00}", s / 3600, s % 3600 / 60, s % 60);
            return string.Format("{0:00}:{1:00}", s / 60, s % 60);
        }
    }
}
