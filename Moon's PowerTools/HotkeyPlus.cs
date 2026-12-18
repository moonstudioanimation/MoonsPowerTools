using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Moon_s_PowerTools
{
    internal class HotkeyAssignment
    {
        public Keys Key;
        public bool Control;
        public bool Alt;
        public bool Shift;
        public bool Windows;
        public string Action;

        public override string ToString()
        {
            List<string> parts = new List<string>();
            if (Control) parts.Add("Ctrl");
            if (Alt) parts.Add("Alt");
            if (Shift) parts.Add("Shift");
            if (Windows) parts.Add("Win");
            parts.Add(Key.ToString());
            return string.Join("+", parts.ToArray());
        }

        public string Serialize()
        {
            return ToString() + "|" + Action;
        }

        public static HotkeyAssignment Parse(string value)
        {
            string[] fields = value.Split(new char[] { '|' }, 2);
            if (fields.Length != 2) return null;
            string[] keys = fields[0].Split('+');
            HotkeyAssignment result = new HotkeyAssignment { Action = fields[1] };
            for (int i = 0; i < keys.Length; i++)
            {
                if (keys[i] == "Ctrl") result.Control = true;
                else if (keys[i] == "Alt") result.Alt = true;
                else if (keys[i] == "Shift") result.Shift = true;
                else if (keys[i] == "Win") result.Windows = true;
                else if (!Enum.TryParse<Keys>(keys[i], true, out result.Key)) return null;
            }
            return result.Key == Keys.None ? null : result;
        }
    }

    internal static class HotkeyActions
    {
        public static readonly string[] Names = new string[]
        {
            "Mute system audio", "Volume up", "Volume down", "Mute microphone",
            "Minimize active window", "Maximize active window", "Toggle always on top",
            "Close active window", "Lock workstation", "Slide to shutdown", "Open Task Manager",
            "Open Windows Settings", "Take a screenshot",
            "Toggle Program Attenuation"
        };

        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr handle);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr handle);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr handle, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr handle, int command);
        [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr handle, uint message, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] private static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
        [DllImport("user32.dll")] private static extern bool LockWorkStation();

        private const uint KEYEVENTF_KEYUP = 2;
        private const uint SWP_NOMOVE = 2;
        private const uint SWP_NOSIZE = 1;
        private const uint SWP_SHOWWINDOW = 64;
        private const int SW_MINIMIZE = 6;
        private const int SW_MAXIMIZE = 3;
        private const int SW_RESTORE = 9;
        private const uint WM_CLOSE = 16;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
        private static bool alwaysOnTop;

        public static void Execute(string action)
        {
            IntPtr active = GetForegroundWindow();
            switch (action)
            {
                case "Mute system audio": Press(0xAD); break;
                case "Volume up": Press(0xAF); break;
                case "Volume down": Press(0xAE); break;
                case "Mute microphone":
                    Press(0xB2); break;
                case "Minimize active window": ShowWindow(active, SW_MINIMIZE); break;
                case "Maximize active window": ShowWindow(active, IsZoomed(active) ? SW_RESTORE : SW_MAXIMIZE); break;
                case "Toggle always on top":
                    alwaysOnTop = !alwaysOnTop;
                    SetWindowPos(active, alwaysOnTop ? HWND_TOPMOST : HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_SHOWWINDOW);
                    break;
                case "Close active window": PostMessage(active, WM_CLOSE, IntPtr.Zero, IntPtr.Zero); break;
                case "Lock workstation": LockWorkStation(); break;
                case "Slide to shutdown": Process.Start("SlideToShutdown.exe"); break;
                case "Open Task Manager": Process.Start("taskmgr.exe"); break;
                case "Open Windows Settings": Process.Start("ms-settings:"); break;
                case "Take a screenshot": Press(0x2C); break;
                case "Toggle Program Attenuation": Program.ToggleProgramAttenuation(); break;
            }
        }

        private static void Press(byte key)
        {
            keybd_event(key, 0, 0, UIntPtr.Zero);
            keybd_event(key, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }
    }

    internal class HotkeyService : NativeWindow, IDisposable
    {
        private const int WM_HOTKEY = 0x0312;
        private const uint MOD_ALT = 1;
        private const uint MOD_CONTROL = 2;
        private const uint MOD_SHIFT = 4;
        private const uint MOD_WIN = 8;
        private const int WM_USER = 0x0400;
        private readonly ConfigIniManager config;
        private bool enabled;
        private readonly List<int> registeredIds = new List<int>();
        private readonly List<HotkeyAssignment> assignments = new List<HotkeyAssignment>();

        [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr handle, int id, uint modifiers, uint key);
        [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr handle, int id);

        public HotkeyService(ConfigIniManager config) : this(config, true)
        {
        }

        public HotkeyService(ConfigIniManager config, bool enabled)
        {
            this.config = config;
            this.enabled = enabled;
            CreateHandle(new CreateParams());
            Reload();
        }

        public void SetEnabled(bool value)
        {
            UnregisterAll();
            enabled = value;
            if (enabled) RegisterAll();
        }

        public List<HotkeyAssignment> GetAssignments()
        {
            return new List<HotkeyAssignment>(assignments);
        }

        public void Save(List<HotkeyAssignment> values)
        {
            UnregisterAll();
            assignments.Clear();
            for (int i = 0; i < values.Count; i++)
            {
                assignments.Add(values[i]);
                config.Write("HotkeyPlus", "Hotkey" + (i + 1), values[i].Serialize());
            }
            for (int i = values.Count + 1; i <= 20; i++) config.Write("HotkeyPlus", "Hotkey" + i, "");
            if (enabled) RegisterAll();
        }

        public void Reload()
        {
            UnregisterAll();
            assignments.Clear();
            for (int i = 1; i <= 20; i++)
            {
                string value = config.Read("HotkeyPlus", "Hotkey" + i);
                if (!string.IsNullOrEmpty(value))
                {
                    HotkeyAssignment assignment = HotkeyAssignment.Parse(value);
                    if (assignment != null) assignments.Add(assignment);
                }
            }
            if (enabled) RegisterAll();
        }

        private void RegisterAll()
        {
            for (int i = 0; i < assignments.Count; i++)
            {
                HotkeyAssignment item = assignments[i];
                uint modifiers = (item.Control ? MOD_CONTROL : 0) | (item.Alt ? MOD_ALT : 0) | (item.Shift ? MOD_SHIFT : 0) | (item.Windows ? MOD_WIN : 0);
                if (RegisterHotKey(Handle, WM_USER + i, modifiers, (uint)item.Key)) registeredIds.Add(WM_USER + i);
            }
        }

        private void UnregisterAll()
        {
            for (int i = 0; i < registeredIds.Count; i++) UnregisterHotKey(Handle, registeredIds[i]);
            registeredIds.Clear();
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == WM_HOTKEY)
            {
                int index = message.WParam.ToInt32() - WM_USER;
                if (index >= 0 && index < assignments.Count) HotkeyActions.Execute(assignments[index].Action);
            }
            base.WndProc(ref message);
        }

        public void Dispose()
        {
            UnregisterAll();
            DestroyHandle();
        }
    }

    internal class HotkeyPlus : Form
    {
        private readonly HotkeyService service;
        private readonly ListBox assignmentList = new ListBox();
        private readonly TextBox keyBox = new TextBox();
        private readonly ComboBox actionBox = new ComboBox();
        private readonly CheckBox controlBox = new CheckBox();
        private readonly CheckBox altBox = new CheckBox();
        private readonly CheckBox shiftBox = new CheckBox();
        private readonly CheckBox windowsBox = new CheckBox();
        private readonly List<HotkeyAssignment> assignments;

        public HotkeyPlus(HotkeyService service)
        {
            this.service = service;
            assignments = service.GetAssignments();
            Text = "Hotkey+";
            Icon = Properties.Resources.hotkeyPlus;
            Size = new Size(620, 430);
            MinimumSize = new Size(560, 360);
            BackColor = Color.Black;
            ForeColor = Color.White;
            BuildUi();
            RefreshList();
        }

        private void BuildUi()
        {
            Label title = new Label { Text = "Hotkey+", Font = new Font(Font, FontStyle.Bold), Location = new Point(16, 14), AutoSize = true };
            Label help = new Label { Text = "Assign a shortcut to a Windows action. Assignments are empty by default.", Location = new Point(16, 45), AutoSize = true };
            assignmentList.Location = new Point(16, 78); assignmentList.Size = new Size(270, 245); assignmentList.BackColor = Color.FromArgb(35, 35, 35); assignmentList.ForeColor = Color.White;
            Button remove = new Button { Text = "Remove selected", Location = new Point(16, 330), Width = 130 };
            remove.Click += delegate { if (assignmentList.SelectedIndex >= 0) { assignments.RemoveAt(assignmentList.SelectedIndex); RefreshList(); } };
            Label shortcutLabel = new Label { Text = "Shortcut", Location = new Point(315, 78), AutoSize = true };
            keyBox.Location = new Point(315, 101); keyBox.Width = 270; keyBox.ReadOnly = true; keyBox.BackColor = Color.White; keyBox.ForeColor = Color.Black; keyBox.Text = "Click here, then press a key";
            keyBox.KeyDown += keyBox_KeyDown;
            controlBox.Text = "Ctrl"; controlBox.Location = new Point(315, 140); controlBox.AutoSize = true;
            altBox.Text = "Alt"; altBox.Location = new Point(390, 140); altBox.AutoSize = true;
            shiftBox.Text = "Shift"; shiftBox.Location = new Point(450, 140); shiftBox.AutoSize = true;
            windowsBox.Text = "Win"; windowsBox.Location = new Point(520, 140); windowsBox.AutoSize = true;
            Label actionLabel = new Label { Text = "Action", Location = new Point(315, 180), AutoSize = true };
            actionBox.Location = new Point(315, 203); actionBox.Width = 270; actionBox.DropDownStyle = ComboBoxStyle.DropDownList; actionBox.Items.AddRange(HotkeyActions.Names); if (actionBox.Items.Count > 0) actionBox.SelectedIndex = 0;
            Button add = new Button { Text = "Add shortcut", Location = new Point(315, 245), Width = 130 };
            add.Click += delegate { AddAssignment(); };
            Button save = new Button { Text = "Save", Location = new Point(455, 330), Width = 130 };
            save.Click += delegate { service.Save(assignments); Close(); };
            Controls.AddRange(new Control[] { title, help, assignmentList, remove, shortcutLabel, keyBox, controlBox, altBox, shiftBox, windowsBox, actionLabel, actionBox, add, save });
        }

        private void keyBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.ControlKey || e.KeyCode == Keys.Menu || e.KeyCode == Keys.ShiftKey || e.KeyCode == Keys.LWin || e.KeyCode == Keys.RWin) return;
            keyBox.Text = e.KeyCode.ToString();
            e.SuppressKeyPress = true;
        }

        private void AddAssignment()
        {
            Keys key;
            if (!Enum.TryParse<Keys>(keyBox.Text, out key) || key == Keys.None || actionBox.SelectedItem == null) return;
            assignments.Add(new HotkeyAssignment { Key = key, Control = controlBox.Checked, Alt = altBox.Checked, Shift = shiftBox.Checked, Windows = windowsBox.Checked, Action = actionBox.SelectedItem.ToString() });
            RefreshList(); keyBox.Text = "Click here, then press a key";
        }

        private void RefreshList()
        {
            assignmentList.Items.Clear();
            for (int i = 0; i < assignments.Count; i++) assignmentList.Items.Add(assignments[i].ToString() + "  ->  " + assignments[i].Action);
        }
    }
}
