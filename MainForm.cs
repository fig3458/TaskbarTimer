using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TaskbarTimer
{
    public class MainForm : Form
    {
        private static readonly Color KeyColor = Color.FromArgb(255, 1, 2, 3);

        private AppConfig _cfg;
        private string _text = "";
        private Font _font;
        private Timer _timer;
        private NotifyIcon _tray;
        private ContextMenuStrip _menu;
        private Point _dragOffset;
        private bool _dragging;
        private bool _exiting;
        private bool _settingsOpen;
        private Icon _appIcon;

        private const int WM_WINDOWPOSCHANGING = 0x0046;
        private const int SWP_HIDEWINDOW = 0x0080;
        private const int SWP_SHOWWINDOW = 0x0040;
        private const int HWND_TOPMOST = -1;
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;

        [StructLayout(LayoutKind.Sequential)]
        private struct WINDOWPOS
        {
            public IntPtr hwnd;
            public IntPtr hwndInsertAfter;
            public int x;
            public int y;
            public int cx;
            public int cy;
            public uint flags;
        }

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter,
            int X, int Y, int cx, int cy, uint uFlags);

        public MainForm()
        {
            _cfg = AppConfig.Load();
            _font = _cfg.CreateFont();
            BuildUi();
            BuildMenu();
            BuildTray();
            ApplyConfig(false);
            PositionDefault();
            StartTimer();
        }

        private void BuildUi()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(120, 18);
            MinimumSize = new Size(40, 14);
            DoubleBuffered = true;
            BackColor = KeyColor;
            TransparencyKey = KeyColor;

            MouseDown += OnMouseDown;
            MouseMove += OnMouseMove;
            MouseUp += OnMouseUp;
            Paint += OnPaint;
        }

        private void BuildMenu()
        {
            _menu = new ContextMenuStrip();
            _menu.Opening += OnMenuOpening;

            ToolStripMenuItem miSeconds = new ToolStripMenuItem("显示秒");
            miSeconds.Name = "seconds";
            miSeconds.Click += delegate
            {
                _cfg.ShowSeconds = !_cfg.ShowSeconds;
                Persist();
            };

            ToolStripMenuItem miBold = new ToolStripMenuItem("加粗");
            miBold.Name = "bold";
            miBold.Click += delegate
            {
                _cfg.BoldFont = !_cfg.BoldFont;
                Persist();
            };

            ToolStripMenuItem miOutline = new ToolStripMenuItem("描边（无底色时更清晰）");
            miOutline.Name = "outline";
            miOutline.Click += delegate
            {
                _cfg.TextOutline = !_cfg.TextOutline;
                Persist();
            };

            ToolStripMenuItem miLock = new ToolStripMenuItem("锁定位置");
            miLock.Name = "lock";
            miLock.Click += delegate
            {
                _cfg.LockPosition = !_cfg.LockPosition;
                Persist();
            };

            ToolStripMenuItem miTop = new ToolStripMenuItem("置顶");
            miTop.Name = "top";
            miTop.Click += delegate
            {
                _cfg.TopMost = !_cfg.TopMost;
                TopMost = _cfg.TopMost;
                Persist();
            };

            ToolStripMenuItem miShow = new ToolStripMenuItem("显示悬浮窗");
            miShow.Click += delegate { ForceShow(); };

            ToolStripMenuItem miSettings = new ToolStripMenuItem("设置...");
            miSettings.Click += delegate { OpenSettings(); };

            ToolStripMenuItem miExit = new ToolStripMenuItem("退出");
            miExit.Click += delegate { ExitApp(); };

            _menu.Items.Add("计时条目"); // placeholder, rebuilt on open
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(miSeconds);
            _menu.Items.Add(miBold);
            _menu.Items.Add(miOutline);
            _menu.Items.Add(miLock);
            _menu.Items.Add(miTop);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(miShow);
            _menu.Items.Add(miSettings);
            _menu.Items.Add(miExit);

            ContextMenuStrip = _menu;
        }

        private void OnMenuOpening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            // Rebuild toggle list for items
            while (_menu.Items.Count > 0 && !(_menu.Items[0] is ToolStripSeparator))
                _menu.Items.RemoveAt(0);

            _cfg.EnsureItems();
            for (int i = _cfg.Items.Length - 1; i >= 0; i--)
            {
                TimerItem item = _cfg.Items[i];
                if (item == null) continue;
                int index = i;
                ToolStripMenuItem mi = new ToolStripMenuItem(item.Name);
                mi.Checked = item.Enabled;
                mi.Click += delegate
                {
                    _cfg.Items[index].Enabled = !_cfg.Items[index].Enabled;
                    Persist();
                };
                _menu.Items.Insert(0, mi);
            }

            if (_cfg.Items.Length == 0)
            {
                ToolStripMenuItem empty = new ToolStripMenuItem("（无条目，去设置添加）");
                empty.Enabled = false;
                _menu.Items.Insert(0, empty);
            }

            foreach (ToolStripItem it in _menu.Items)
            {
                ToolStripMenuItem mi = it as ToolStripMenuItem;
                if (mi == null) continue;
                if (mi.Name == "seconds") mi.Checked = _cfg.ShowSeconds;
                else if (mi.Name == "bold") mi.Checked = _cfg.BoldFont;
                else if (mi.Name == "outline") mi.Checked = _cfg.TextOutline;
                else if (mi.Name == "lock") mi.Checked = _cfg.LockPosition;
                else if (mi.Name == "top") mi.Checked = _cfg.TopMost;
            }
        }

        private void BuildTray()
        {
            _appIcon = LoadAppIcon();
            Icon = _appIcon;
            _tray = new NotifyIcon();
            _tray.Icon = _appIcon;
            _tray.Text = "TaskbarTimer";
            _tray.Visible = true;
            _tray.ContextMenuStrip = _menu;
            _tray.DoubleClick += delegate
            {
                ForceShow();
                OpenSettings();
            };
        }

        private static Icon LoadAppIcon()
        {
            try
            {
                string exe = Application.ExecutablePath;
                Icon extracted = Icon.ExtractAssociatedIcon(exe);
                if (extracted != null) return extracted;
            }
            catch
            {
            }
            return SystemIcons.Application;
        }

        private void StartTimer()
        {
            _timer = new Timer();
            _timer.Interval = 250;
            _timer.Tick += delegate
            {
                KeepAliveAgainstShowDesktop();
                RefreshText();
            };
            _timer.Start();
            RefreshText();
        }

        private void KeepAliveAgainstShowDesktop()
        {
            // While settings is open, never re-assert TopMost — it steals z-order
            // from ComboBox / DateTimePicker drop-downs and collapses them.
            if (_exiting || _settingsOpen) return;

            if (WindowState == FormWindowState.Minimized)
                WindowState = FormWindowState.Normal;

            if (!Visible || !IsHandleCreated)
            {
                Show();
            }

            if (_cfg.TopMost && IsHandleCreated)
            {
                SetWindowPos(Handle, new IntPtr(HWND_TOPMOST), 0, 0, 0, 0,
                    SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
            }
        }

        private void ForceShow()
        {
            Show();
            WindowState = FormWindowState.Normal;
            if (_cfg.TopMost) TopMost = true;
            KeepAliveAgainstShowDesktop();
        }

        private void ApplyConfig(bool keepPos)
        {
            Opacity = Clamp(_cfg.Opacity, 0.4, 1.0);
            TopMost = _cfg.TopMost;
            BackColor = KeyColor;
            TransparencyKey = KeyColor;

            if (_font != null) _font.Dispose();
            _font = _cfg.CreateFont();

            if (!keepPos) PositionDefault();
            RefreshText();
            Invalidate();
        }

        private void PositionDefault()
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            if (_cfg.PosX >= 0 && _cfg.PosY >= 0)
            {
                Location = new Point(_cfg.PosX, _cfg.PosY);
                return;
            }
            int x = wa.Right - Width - 160;
            int y = wa.Bottom - Height - 2;
            if (x < wa.Left) x = wa.Left + 8;
            Location = new Point(x, y);
        }

        private void RefreshText()
        {
            string text = TimerEngine.FormatAll(_cfg, DateTime.Now);
            if (_text != text)
            {
                _text = text;
                FitSize();
                Invalidate();
            }

            string tip = text.Replace('\n', ' ');
            if (tip.Length > 60) tip = tip.Substring(0, 60);
            _tray.Text = tip;
        }

        private void FitSize()
        {
            TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
            if (_cfg.AlignRight) flags |= TextFormatFlags.Right;
            Size textSize = TextRenderer.MeasureText(_text, _font, new Size(1000, 1000), flags);
            int pad = _cfg.TextOutline ? 4 : 2;
            int w = textSize.Width + pad * 2;
            int h = textSize.Height + pad;
            if (w < 36) w = 36;
            if (h < 14) h = 14;
            if (Width != w || Height != h)
                Size = new Size(w, h);
        }

        private void Persist()
        {
            _cfg.PosX = Left;
            _cfg.PosY = Top;
            _cfg.Save();
            ApplyConfig(true);
        }

        private void OpenSettings()
        {
            _settingsOpen = true;
            bool wasTopMost = TopMost;
            // Owned/TopMost windows force dialogs above everything and break dropdowns.
            TopMost = false;
            try
            {
                using (SettingsForm dlg = new SettingsForm(_cfg))
                {
                    dlg.TopMost = false;
                    dlg.ShowInTaskbar = true;
                    // No owner: avoids inheriting TopMost from the floating widget.
                    if (dlg.ShowDialog() == DialogResult.OK)
                    {
                        _cfg = dlg.Result;
                        _cfg.ApplyAutoStart();
                        Persist();
                    }
                }
            }
            finally
            {
                _settingsOpen = false;
                TopMost = wasTopMost && _cfg.TopMost;
                ForceShow();
            }
        }

        private void ExitApp()
        {
            _exiting = true;
            _cfg.PosX = Left;
            _cfg.PosY = Top;
            _cfg.Save();
            _tray.Visible = false;
            Application.Exit();
        }

        private void OnMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && !_cfg.LockPosition)
            {
                _dragging = true;
                _dragOffset = e.Location;
            }
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (!_dragging) return;
            Point screen = PointToScreen(e.Location);
            Location = new Point(screen.X - _dragOffset.X, screen.Y - _dragOffset.Y);
        }

        private void OnMouseUp(object sender, MouseEventArgs e)
        {
            if (!_dragging) return;
            _dragging = false;
            _cfg.PosX = Left;
            _cfg.PosY = Top;
            _cfg.Save();
        }

        private void OnPaint(object sender, PaintEventArgs e)
        {
            e.Graphics.Clear(KeyColor);

            TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix |
                                    TextFormatFlags.TextBoxControl;
            if (_cfg.AlignRight) flags |= TextFormatFlags.Right;

            Rectangle rect = ClientRectangle;
            int inset = _cfg.TextOutline ? 2 : 1;
            rect.Inflate(-inset, -inset / 2);

            if (_cfg.TextOutline)
            {
                Color outline = Color.FromArgb(160, 0, 0, 0);
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        Rectangle r = rect;
                        r.Offset(dx, dy);
                        TextRenderer.DrawText(e.Graphics, _text, _font, r, outline, flags);
                    }
                }
            }

            TextRenderer.DrawText(e.Graphics, _text, _font, rect, _cfg.GetForeColor(), flags);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
                cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (!_exiting && !_settingsOpen && m.Msg == WM_WINDOWPOSCHANGING && m.LParam != IntPtr.Zero)
            {
                WINDOWPOS pos = (WINDOWPOS)Marshal.PtrToStructure(m.LParam, typeof(WINDOWPOS));
                if ((pos.flags & SWP_HIDEWINDOW) != 0)
                {
                    pos.flags = (pos.flags & ~unchecked((uint)SWP_HIDEWINDOW)) | SWP_SHOWWINDOW;
                    Marshal.StructureToPtr(pos, m.LParam, false);
                }
            }
            base.WndProc(ref m);
        }

        protected override void SetVisibleCore(bool value)
        {
            if (!_exiting && !_settingsOpen)
                base.SetVisibleCore(true);
            else
                base.SetVisibleCore(value);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_exiting && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                ForceShow();
                return;
            }
            base.OnFormClosing(e);
        }

        private static double Clamp(double v, double min, double max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }
}
