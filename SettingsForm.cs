using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace TaskbarTimer
{
    public class SettingsForm : Form
    {
        public AppConfig Result;

        private ListBox _list;
        private CheckBox _enabled;
        private TextBox _name;
        private ComboBox _mode;
        private ComboBox _style;
        private DateTimePicker _date;
        private DateTimePicker _workStart;
        private DateTimePicker _workEnd;
        private Label _lblDate;
        private Label _lblStart;
        private Label _lblEnd;
        private NumericUpDown _fontSize;
        private TrackBar _opacity;
        private Label _opacityValue;
        private CheckBox _showSeconds;
        private CheckBox _bold;
        private CheckBox _outline;
        private CheckBox _topMost;
        private CheckBox _lockPos;
        private CheckBox _autoStart;
        private CheckBox _alignRight;
        private TextBox _fore;
        private bool _loading;

        private List<TimerItem> _items;

        public SettingsForm(AppConfig cfg)
        {
            Result = cfg.Clone();
            Result.EnsureItems();
            _items = new List<TimerItem>();
            for (int i = 0; i < Result.Items.Length; i++)
                _items.Add(Result.Items[i].Clone());

            Text = "TaskbarTimer 设置";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(520, 460);
            Font = new Font("Segoe UI", 9f);

            Label tip = new Label();
            tip.Text = "可添加多条计时，勾选启用后会分行显示在悬浮窗上";
            tip.Location = new Point(12, 10);
            tip.AutoSize = true;
            Controls.Add(tip);

            _list = new ListBox();
            _list.Location = new Point(12, 34);
            _list.Size = new Size(180, 220);
            _list.SelectedIndexChanged += delegate { LoadSelected(); };
            Controls.Add(_list);

            Button add = new Button();
            add.Text = "添加";
            add.Location = new Point(12, 262);
            add.Size = new Size(56, 26);
            add.Click += OnAdd;
            Controls.Add(add);

            Button remove = new Button();
            remove.Text = "删除";
            remove.Location = new Point(74, 262);
            remove.Size = new Size(56, 26);
            remove.Click += OnRemove;
            Controls.Add(remove);

            Button up = new Button();
            up.Text = "上移";
            up.Location = new Point(136, 262);
            up.Size = new Size(56, 26);
            up.Click += delegate { MoveItem(-1); };
            Controls.Add(up);

            Panel edit = new Panel();
            edit.Location = new Point(210, 34);
            edit.Size = new Size(296, 254);
            Controls.Add(edit);

            _enabled = new CheckBox();
            _enabled.Text = "启用（显示在悬浮窗）";
            _enabled.Location = new Point(0, 4);
            _enabled.AutoSize = true;
            _enabled.CheckedChanged += delegate { SaveSelected(); RefreshListText(); };
            edit.Controls.Add(_enabled);

            edit.Controls.Add(MakeLabel("名称", 0, 34));
            _name = new TextBox();
            _name.Location = new Point(70, 30);
            _name.Size = new Size(210, 24);
            _name.TextChanged += delegate { SaveSelected(); RefreshListText(); };
            edit.Controls.Add(_name);

            edit.Controls.Add(MakeLabel("类型", 0, 68));
            _mode = new ComboBox();
            _mode.DropDownStyle = ComboBoxStyle.DropDownList;
            _mode.Location = new Point(70, 64);
            _mode.Size = new Size(210, 24);
            _mode.Items.AddRange(new object[] { "上下班倒计时", "正计时（从某日）", "倒计时（到某日）" });
            _mode.SelectedIndexChanged += delegate
            {
                ToggleModeFields();
                SaveSelected();
                RefreshListText();
            };
            edit.Controls.Add(_mode);

            edit.Controls.Add(MakeLabel("样式", 0, 102));
            _style = new ComboBox();
            _style.DropDownStyle = ComboBoxStyle.DropDownList;
            _style.Location = new Point(70, 98);
            _style.Size = new Size(210, 24);
            _style.Items.AddRange(new object[] { "完整", "紧凑" });
            _style.SelectedIndexChanged += delegate { SaveSelected(); };
            edit.Controls.Add(_style);

            _lblDate = MakeLabel("日期", 0, 136);
            edit.Controls.Add(_lblDate);
            _date = new DateTimePicker();
            _date.Format = DateTimePickerFormat.Short;
            _date.Location = new Point(70, 132);
            _date.Size = new Size(210, 24);
            _date.ValueChanged += delegate { SaveSelected(); };
            edit.Controls.Add(_date);

            _lblStart = MakeLabel("上班", 0, 136);
            edit.Controls.Add(_lblStart);
            _workStart = MakeTime(70, 132);
            _workStart.ValueChanged += delegate { SaveSelected(); };
            edit.Controls.Add(_workStart);

            _lblEnd = MakeLabel("下班", 0, 170);
            edit.Controls.Add(_lblEnd);
            _workEnd = MakeTime(70, 166);
            _workEnd.ValueChanged += delegate { SaveSelected(); };
            edit.Controls.Add(_workEnd);

            GroupBox look = new GroupBox();
            look.Text = "外观（全局）";
            look.Location = new Point(12, 300);
            look.Size = new Size(494, 110);
            Controls.Add(look);

            look.Controls.Add(MakeLabel("字号", 12, 24));
            _fontSize = new NumericUpDown();
            _fontSize.Location = new Point(52, 20);
            _fontSize.Size = new Size(56, 24);
            _fontSize.Minimum = 7;
            _fontSize.Maximum = 20;
            look.Controls.Add(_fontSize);

            look.Controls.Add(MakeLabel("透明度", 120, 24));
            _opacity = new TrackBar();
            _opacity.Location = new Point(170, 16);
            _opacity.Size = new Size(160, 40);
            _opacity.Minimum = 40;
            _opacity.Maximum = 100;
            _opacity.TickFrequency = 10;
            _opacity.ValueChanged += delegate
            {
                _opacityValue.Text = _opacity.Value.ToString() + "%";
            };
            look.Controls.Add(_opacity);
            _opacityValue = MakeLabel("95%", 336, 24);
            look.Controls.Add(_opacityValue);

            look.Controls.Add(MakeLabel("文字色", 380, 24));
            _fore = new TextBox();
            _fore.Location = new Point(426, 20);
            _fore.Size = new Size(56, 24);
            look.Controls.Add(_fore);

            _showSeconds = MakeCheck("显示秒", 12, 58);
            _bold = MakeCheck("加粗", 100, 58);
            _outline = MakeCheck("描边", 168, 58);
            _alignRight = MakeCheck("右对齐", 236, 58);
            _topMost = MakeCheck("置顶", 320, 58);
            _lockPos = MakeCheck("锁定位置", 384, 58);
            look.Controls.Add(_showSeconds);
            look.Controls.Add(_bold);
            look.Controls.Add(_outline);
            look.Controls.Add(_alignRight);
            look.Controls.Add(_topMost);
            look.Controls.Add(_lockPos);

            _autoStart = MakeCheck("开机自启", 12, 82);
            look.Controls.Add(_autoStart);

            Button ok = new Button();
            ok.Text = "保存";
            ok.Size = new Size(90, 28);
            ok.Location = new Point(320, 420);
            ok.Click += OnSave;
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "取消";
            cancel.Size = new Size(90, 28);
            cancel.Location = new Point(416, 420);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);
            CancelButton = cancel;

            LoadGlobal();
            RebuildList();
            if (_list.Items.Count > 0) _list.SelectedIndex = 0;
            ToggleModeFields();
        }

        private void LoadGlobal()
        {
            _fontSize.Value = Result.FontSize;
            _opacity.Value = (int)Math.Round(Result.Opacity * 100);
            _opacityValue.Text = _opacity.Value.ToString() + "%";
            _fore.Text = Result.ForeColor;
            _showSeconds.Checked = Result.ShowSeconds;
            _bold.Checked = Result.BoldFont;
            _outline.Checked = Result.TextOutline;
            _alignRight.Checked = Result.AlignRight;
            _topMost.Checked = Result.TopMost;
            _lockPos.Checked = Result.LockPosition;
            _autoStart.Checked = Result.AutoStart;
        }

        private void RebuildList()
        {
            int sel = _list.SelectedIndex;
            _list.Items.Clear();
            for (int i = 0; i < _items.Count; i++)
            {
                TimerItem t = _items[i];
                string mark = t.Enabled ? "● " : "○ ";
                _list.Items.Add(mark + t.Name + "  " + ModeText(t.Mode));
            }
            if (sel >= 0 && sel < _list.Items.Count)
                _list.SelectedIndex = sel;
        }

        private void RefreshListText()
        {
            int sel = _list.SelectedIndex;
            if (sel < 0 || sel >= _items.Count) return;
            TimerItem t = _items[sel];
            string mark = t.Enabled ? "● " : "○ ";
            _list.Items[sel] = mark + t.Name + "  " + ModeText(t.Mode);
        }

        private static string ModeText(TimerMode mode)
        {
            if (mode == TimerMode.CountUp) return "[正计时]";
            if (mode == TimerMode.CountDown) return "[倒计时]";
            return "[上下班]";
        }

        private void LoadSelected()
        {
            int sel = _list.SelectedIndex;
            if (sel < 0 || sel >= _items.Count) return;
            _loading = true;
            TimerItem t = _items[sel];
            _enabled.Checked = t.Enabled;
            _name.Text = t.Name;
            if (t.Mode == TimerMode.CountUp) _mode.SelectedIndex = 1;
            else if (t.Mode == TimerMode.CountDown) _mode.SelectedIndex = 2;
            else _mode.SelectedIndex = 0;
            _style.SelectedIndex = t.Style == DisplayStyle.Compact ? 1 : 0;
            _date.Value = t.GetDate();
            _workStart.Value = DateTime.Today + t.GetWorkStart();
            _workEnd.Value = DateTime.Today + t.GetWorkEnd();
            ToggleModeFields();
            _loading = false;
        }

        private void SaveSelected()
        {
            if (_loading) return;
            int sel = _list.SelectedIndex;
            if (sel < 0 || sel >= _items.Count) return;
            TimerItem t = _items[sel];
            t.Enabled = _enabled.Checked;
            t.Name = _name.Text.Trim();
            if (t.Name.Length == 0) t.Name = "计时";
            if (_mode.SelectedIndex == 1) t.Mode = TimerMode.CountUp;
            else if (_mode.SelectedIndex == 2) t.Mode = TimerMode.CountDown;
            else t.Mode = TimerMode.WorkDay;
            t.Style = _style.SelectedIndex == 1 ? DisplayStyle.Compact : DisplayStyle.Full;
            t.AnchorOrTarget = _date.Value.ToString("yyyy-MM-dd");
            t.WorkStart = _workStart.Value.ToString("HH:mm");
            t.WorkEnd = _workEnd.Value.ToString("HH:mm");
        }

        private void ToggleModeFields()
        {
            bool work = _mode.SelectedIndex == 0;
            _lblDate.Visible = !work;
            _date.Visible = !work;
            _lblStart.Visible = work;
            _workStart.Visible = work;
            _lblEnd.Visible = work;
            _workEnd.Visible = work;
            if (!work)
            {
                _lblDate.Text = _mode.SelectedIndex == 1 ? "起始日" : "目标日";
            }
        }

        private void OnAdd(object sender, EventArgs e)
        {
            SaveSelected();
            TimerItem t = AppConfig.CreateDefault(TimerMode.CountDown);
            t.Name = "新倒计时";
            _items.Add(t);
            RebuildList();
            _list.SelectedIndex = _items.Count - 1;
        }

        private void OnRemove(object sender, EventArgs e)
        {
            int sel = _list.SelectedIndex;
            if (sel < 0) return;
            _items.RemoveAt(sel);
            RebuildList();
            if (_items.Count > 0)
                _list.SelectedIndex = Math.Min(sel, _items.Count - 1);
        }

        private void MoveItem(int delta)
        {
            int sel = _list.SelectedIndex;
            int dst = sel + delta;
            if (sel < 0 || dst < 0 || dst >= _items.Count) return;
            SaveSelected();
            TimerItem tmp = _items[sel];
            _items[sel] = _items[dst];
            _items[dst] = tmp;
            RebuildList();
            _list.SelectedIndex = dst;
        }

        private void OnSave(object sender, EventArgs e)
        {
            SaveSelected();
            Result.Items = _items.ToArray();
            Result.FontSize = (int)_fontSize.Value;
            Result.Opacity = _opacity.Value / 100.0;
            Result.ForeColor = _fore.Text.Trim();
            Result.ShowSeconds = _showSeconds.Checked;
            Result.BoldFont = _bold.Checked;
            Result.TextOutline = _outline.Checked;
            Result.AlignRight = _alignRight.Checked;
            Result.TopMost = _topMost.Checked;
            Result.LockPosition = _lockPos.Checked;
            Result.AutoStart = _autoStart.Checked;
            DialogResult = DialogResult.OK;
            Close();
        }

        private static Label MakeLabel(string text, int x, int y)
        {
            Label l = new Label();
            l.Text = text;
            l.Location = new Point(x, y + 3);
            l.AutoSize = true;
            return l;
        }

        private static CheckBox MakeCheck(string text, int x, int y)
        {
            CheckBox cb = new CheckBox();
            cb.Text = text;
            cb.Location = new Point(x, y);
            cb.AutoSize = true;
            return cb;
        }

        private static DateTimePicker MakeTime(int x, int y)
        {
            DateTimePicker dp = new DateTimePicker();
            dp.Format = DateTimePickerFormat.Custom;
            dp.CustomFormat = "HH:mm";
            dp.ShowUpDown = true;
            dp.Location = new Point(x, y);
            dp.Size = new Size(100, 24);
            return dp;
        }
    }
}
