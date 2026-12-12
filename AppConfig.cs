using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace TaskbarTimer
{
    public enum TimerMode
    {
        CountUp = 0,
        CountDown = 1,
        WorkDay = 2
    }

    public enum DisplayStyle
    {
        Full = 0,
        Compact = 1
    }

    public class TimerItem
    {
        public bool Enabled = true;
        public string Name = "计时";
        public TimerMode Mode = TimerMode.WorkDay;
        public DisplayStyle Style = DisplayStyle.Full;
        public string AnchorOrTarget = DateTime.Today.ToString("yyyy-MM-dd");
        public string WorkStart = "09:00";
        public string WorkEnd = "18:00";

        public DateTime GetDate()
        {
            DateTime dt;
            if (DateTime.TryParse(AnchorOrTarget, out dt)) return dt.Date;
            return DateTime.Today;
        }

        public TimeSpan GetWorkStart()
        {
            TimeSpan ts;
            if (TimeSpan.TryParse(WorkStart, out ts)) return ts;
            return new TimeSpan(9, 0, 0);
        }

        public TimeSpan GetWorkEnd()
        {
            TimeSpan ts;
            if (TimeSpan.TryParse(WorkEnd, out ts)) return ts;
            return new TimeSpan(18, 0, 0);
        }

        public TimerItem Clone()
        {
            TimerItem t = new TimerItem();
            t.Enabled = Enabled;
            t.Name = Name;
            t.Mode = Mode;
            t.Style = Style;
            t.AnchorOrTarget = AnchorOrTarget;
            t.WorkStart = WorkStart;
            t.WorkEnd = WorkEnd;
            return t;
        }
    }

    public class AppConfig
    {
        // Legacy single-timer fields (kept for migration)
        public TimerMode Mode = TimerMode.WorkDay;
        public DisplayStyle Style = DisplayStyle.Full;
        public string CountUpAnchor = DateTime.Today.ToString("yyyy-MM-dd");
        public string CountDownTarget = DateTime.Today.AddDays(30).ToString("yyyy-MM-dd");
        public string WorkStart = "09:00";
        public string WorkEnd = "18:00";

        public TimerItem[] Items;

        public int PosX = -1;
        public int PosY = -1;
        public int FontSize = 9;
        public bool BoldFont = true;
        public double Opacity = 0.95;
        public string ForeColor = "#F2F2F2";
        public bool TopMost = true;
        public bool LockPosition = false;
        public bool AutoStart = false;
        public bool ShowSeconds = true;
        public bool TextOutline = true;
        public bool AlignRight = true;

        private static string ConfigDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "TaskbarTimer");
            }
        }

        private static string ConfigPath
        {
            get { return Path.Combine(ConfigDir, "config.xml"); }
        }

        public static AppConfig Load()
        {
            AppConfig cfg = null;
            try
            {
                if (File.Exists(ConfigPath))
                {
                    using (FileStream fs = File.OpenRead(ConfigPath))
                    {
                        XmlSerializer xs = new XmlSerializer(typeof(AppConfig));
                        cfg = (AppConfig)xs.Deserialize(fs);
                    }
                }
            }
            catch
            {
            }
            if (cfg == null) cfg = new AppConfig();
            bool legacy = cfg.Items == null || cfg.Items.Length == 0;
            cfg.EnsureItems();
            if (legacy)
            {
                // Old single-timer config: shrink + bold defaults for the new look
                if (cfg.FontSize >= 11) cfg.FontSize = 9;
                cfg.BoldFont = true;
                if (cfg.Opacity < 0.9) cfg.Opacity = 0.95;
            }
            return cfg;
        }

        public void EnsureItems()
        {
            if (Items != null && Items.Length > 0) return;

            List<TimerItem> list = new List<TimerItem>();
            TimerItem work = new TimerItem();
            work.Enabled = true;
            work.Name = "下班";
            work.Mode = TimerMode.WorkDay;
            work.Style = Style;
            work.WorkStart = WorkStart;
            work.WorkEnd = WorkEnd;
            list.Add(work);

            // If user previously used other modes, keep a second migrated line
            if (Mode == TimerMode.CountDown)
            {
                TimerItem down = new TimerItem();
                down.Enabled = true;
                down.Name = "倒计时";
                down.Mode = TimerMode.CountDown;
                down.Style = Style;
                down.AnchorOrTarget = CountDownTarget;
                list.Add(down);
            }
            else if (Mode == TimerMode.CountUp)
            {
                TimerItem up = new TimerItem();
                up.Enabled = true;
                up.Name = "正计时";
                up.Mode = TimerMode.CountUp;
                up.Style = Style;
                up.AnchorOrTarget = CountUpAnchor;
                list.Add(up);
            }

            Items = list.ToArray();
        }

        public List<TimerItem> GetEnabledItems()
        {
            EnsureItems();
            List<TimerItem> list = new List<TimerItem>();
            for (int i = 0; i < Items.Length; i++)
            {
                if (Items[i] != null && Items[i].Enabled)
                    list.Add(Items[i]);
            }
            return list;
        }

        public void Save()
        {
            try
            {
                if (!Directory.Exists(ConfigDir))
                    Directory.CreateDirectory(ConfigDir);

                using (FileStream fs = File.Create(ConfigPath))
                {
                    XmlSerializer xs = new XmlSerializer(typeof(AppConfig));
                    xs.Serialize(fs, this);
                }
            }
            catch
            {
            }
        }

        public Color GetForeColor()
        {
            try { return ColorTranslator.FromHtml(ForeColor); }
            catch { return Color.FromArgb(242, 242, 242); }
        }

        public Font CreateFont()
        {
            FontStyle style = BoldFont ? FontStyle.Bold : FontStyle.Regular;
            try
            {
                return new Font("Segoe UI", (float)FontSize, style);
            }
            catch
            {
                return new Font(SystemFonts.DefaultFont.FontFamily, (float)FontSize, style);
            }
        }

        public AppConfig Clone()
        {
            AppConfig c = new AppConfig();
            c.Mode = Mode;
            c.Style = Style;
            c.CountUpAnchor = CountUpAnchor;
            c.CountDownTarget = CountDownTarget;
            c.WorkStart = WorkStart;
            c.WorkEnd = WorkEnd;
            c.PosX = PosX;
            c.PosY = PosY;
            c.FontSize = FontSize;
            c.BoldFont = BoldFont;
            c.Opacity = Opacity;
            c.ForeColor = ForeColor;
            c.TopMost = TopMost;
            c.LockPosition = LockPosition;
            c.AutoStart = AutoStart;
            c.ShowSeconds = ShowSeconds;
            c.TextOutline = TextOutline;
            c.AlignRight = AlignRight;
            if (Items != null)
            {
                c.Items = new TimerItem[Items.Length];
                for (int i = 0; i < Items.Length; i++)
                    c.Items[i] = Items[i] != null ? Items[i].Clone() : new TimerItem();
            }
            return c;
        }

        public void ApplyAutoStart()
        {
            string keyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
            string exe = Application.ExecutablePath;
            try
            {
                using (Microsoft.Win32.RegistryKey key =
                    Microsoft.Win32.Registry.CurrentUser.OpenSubKey(keyPath, true))
                {
                    if (key == null) return;
                    if (AutoStart)
                        key.SetValue("TaskbarTimer", "\"" + exe + "\"");
                    else if (key.GetValue("TaskbarTimer") != null)
                        key.DeleteValue("TaskbarTimer");
                }
            }
            catch
            {
            }
        }

        public static TimerItem CreateDefault(TimerMode mode)
        {
            TimerItem t = new TimerItem();
            t.Enabled = true;
            t.Mode = mode;
            t.Style = DisplayStyle.Full;
            t.WorkStart = "09:00";
            t.WorkEnd = "18:00";
            t.AnchorOrTarget = DateTime.Today.AddDays(30).ToString("yyyy-MM-dd");
            if (mode == TimerMode.WorkDay) t.Name = "下班";
            else if (mode == TimerMode.CountDown) t.Name = "倒计时";
            else t.Name = "正计时";
            return t;
        }
    }
}
