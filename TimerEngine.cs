using System;
using System.Collections.Generic;
using System.Text;

namespace TaskbarTimer
{
    public static class TimerEngine
    {
        public static string FormatAll(AppConfig cfg, DateTime now)
        {
            List<TimerItem> items = cfg.GetEnabledItems();
            if (items.Count == 0) return "右键添加计时";

            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < items.Count; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(FormatItem(items[i], cfg.ShowSeconds, now));
            }
            return sb.ToString();
        }

        public static string FormatItem(TimerItem item, bool showSeconds, DateTime now)
        {
            string body;
            switch (item.Mode)
            {
                case TimerMode.CountUp:
                    body = FormatCountUp(item, showSeconds, now);
                    break;
                case TimerMode.CountDown:
                    body = FormatCountDown(item, showSeconds, now);
                    break;
                default:
                    body = FormatWorkDay(item, showSeconds, now);
                    break;
            }

            if (string.IsNullOrEmpty(item.Name))
                return body;
            return item.Name + " " + body;
        }

        private static string FormatCountUp(TimerItem item, bool showSeconds, DateTime now)
        {
            TimeSpan span = now - item.GetDate();
            if (span.TotalSeconds < 0) span = TimeSpan.Zero;

            if (item.Style == DisplayStyle.Compact)
                return "D+" + ((int)span.TotalDays).ToString();

            return FormatSpan(span, showSeconds);
        }

        private static string FormatCountDown(TimerItem item, bool showSeconds, DateTime now)
        {
            DateTime target = item.GetDate().AddDays(1).AddSeconds(-1);
            TimeSpan span = target - now;

            if (span.TotalSeconds <= 0)
            {
                if (item.Style == DisplayStyle.Compact) return "D-0";
                return "已到期";
            }

            if (item.Style == DisplayStyle.Compact)
                return "D-" + Math.Max(0, (int)Math.Ceiling(span.TotalDays)).ToString();

            return FormatSpan(span, showSeconds);
        }

        private static string FormatWorkDay(TimerItem item, bool showSeconds, DateTime now)
        {
            DateTime start = now.Date + item.GetWorkStart();
            DateTime end = now.Date + item.GetWorkEnd();

            if (now < start)
            {
                TimeSpan left = start - now;
                if (item.Style == DisplayStyle.Compact)
                    return CompactHms(left, showSeconds);
                return FormatHms(left, showSeconds);
            }

            if (now < end)
            {
                TimeSpan left = end - now;
                if (item.Style == DisplayStyle.Compact)
                    return CompactHms(left, showSeconds);
                return FormatHms(left, showSeconds);
            }

            TimeSpan over = now - end;
            if (item.Style == DisplayStyle.Compact)
                return "+" + CompactHms(over, showSeconds);

            if (over.TotalMinutes < 1)
                return "好了";

            return "+" + FormatHms(over, showSeconds);
        }

        private static string FormatSpan(TimeSpan span, bool showSeconds)
        {
            int days = (int)span.TotalDays;
            if (days > 0)
            {
                if (showSeconds)
                    return string.Format("{0}天{1:D2}:{2:D2}:{3:D2}", days, span.Hours, span.Minutes, span.Seconds);
                return string.Format("{0}天{1:D2}:{2:D2}", days, span.Hours, span.Minutes);
            }
            return FormatHms(span, showSeconds);
        }

        private static string FormatHms(TimeSpan span, bool showSeconds)
        {
            int hours = (int)span.TotalHours;
            if (showSeconds)
                return string.Format("{0:D2}:{1:D2}:{2:D2}", hours, span.Minutes, span.Seconds);
            return string.Format("{0:D2}:{1:D2}", hours, span.Minutes);
        }

        private static string CompactHms(TimeSpan span, bool showSeconds)
        {
            int hours = (int)span.TotalHours;
            if (showSeconds)
                return string.Format("{0}:{1:D2}:{2:D2}", hours, span.Minutes, span.Seconds);
            return string.Format("{0}:{1:D2}", hours, span.Minutes);
        }
    }
}
