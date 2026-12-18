using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Moon_s_PowerTools
{
    public partial class Menu : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(
            IntPtr hwnd,
            int attr,
            ref int attrValue,
            int attrSize
        );

        private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;

        private const int DWMSBT_AUTO = 0;
        private const int DWMSBT_NONE = 1;
        private const int DWMSBT_MAINWINDOW = 2;
        private const int DWMSBT_TRANSIENTWINDOW = 3;
        private const int DWMSBT_TABBEDWINDOW = 4;

        ConfigIniManager config;
        Random rng = new Random();

        // Enabled PowerTools
        public static bool isImgClipboardToimgFilePowerToolEnabled;
        public static bool isHotkeyPlusEnabled;
        public static bool isProgramAttenuationEnabled;

        private void EnableAcrylic()
        {
            int backdropType = DWMSBT_TRANSIENTWINDOW;

            DwmSetWindowAttribute(
                this.Handle,
                DWMWA_SYSTEMBACKDROP_TYPE,
                ref backdropType,
                sizeof(int)
            );
        }

        public Menu()
        {
            InitializeComponent();

            string iniPath = Path.Combine(
                Application.StartupPath,
                "config.ini"
            );

            config = new ConfigIniManager(iniPath);

            // read config and check those
            isImgClipboardToimgFilePowerToolEnabled = config.ReadBool("PowerTools", "isImgClipboardToimgFilePowerToolEnabled");
            isHotkeyPlusEnabled = config.ReadBool("PowerTools", "isHotkeyPlusEnabled");
            isProgramAttenuationEnabled = config.ReadBool("PowerTools", "isProgramAttenuationEnabled");

            // then apply to checkboxes
            imgClipboardToimgFilePowerToolCheckBox.Checked = isImgClipboardToimgFilePowerToolEnabled;
            hotkeyPlusCheckBox.Checked = isHotkeyPlusEnabled;
            programAttenuationCheckBox.Checked = isProgramAttenuationEnabled;
            startWithWindowsToolStripMenuItem.Checked = StartupRegistration.IsEnabled();
        }

        private void Menu_Load(object sender, EventArgs e)
        {
            EnableAcrylic();
            List<string> randomsplashtext = new List<string>();

            randomsplashtext.Add("You can thank me later.");
            randomsplashtext.Add("There's no way it's all made in C#...");
            randomsplashtext.Add("look up driving povs on youtube is my recommendation.");
            randomsplashtext.Add("I made this on christmas.");
            randomsplashtext.Add("We will never add light theme, unless you mod it in.");
            randomsplashtext.Add("I will never sell your data.");
            randomsplashtext.Add("Open-source!");
            randomsplashtext.Add("Bonk!");
            randomsplashtext.Add("Funny you say I became a developer.");
            randomsplashtext.Add("If you use this and you are my friend... <3");
            randomsplashtext.Add("https://x.com/MoonStudioAnim/status/2114038257151328641");
            randomsplashtext.Add("Created by: Moon Studio Animation, as you can see.");
            randomsplashtext.Add("Sorry MacOS!");
            randomsplashtext.Add("Sorry Linux! (unless you use wine)");
            randomsplashtext.Add("I do not care.");
            randomsplashtext.Add("Hello! You silly person!");
            randomsplashtext.Add("Hello! You silly people!");

            randomSplashText.Text = randomsplashtext[rng.Next(0, randomsplashtext.Count)];
        }

        private void relaunchToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Application.Restart();
        }

        private void exitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void requiredRelaunchButton_Click(object sender, EventArgs e)
        {
            Application.Restart();
        }

        private void imgClipboardToimgFilePowerToolCheckBox_Click(object sender, EventArgs e)
        {
            isImgClipboardToimgFilePowerToolEnabled = imgClipboardToimgFilePowerToolCheckBox.Checked;
            config.Write("PowerTools", "isImgClipboardToimgFilePowerToolEnabled", imgClipboardToimgFilePowerToolCheckBox.Checked.ToString());
            requiredRelaunchPanel.Visible = true;
        }

        private void imgClipboardToimgFilePowerToolInformationButton_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Image Clipboard to File automaticlly converts any Image in the Clipboard to an actual Image File. It will be in a form of a pop-up asking for confirmation.", "About Image Clipboard to File");
        }

        private void hotkeyPlusCheckBox_Click(object sender, EventArgs e)
        {
            isHotkeyPlusEnabled = hotkeyPlusCheckBox.Checked;
            config.Write("PowerTools", "isHotkeyPlusEnabled", isHotkeyPlusEnabled.ToString());
            Program.RestartHotkeyService();
            requiredRelaunchPanel.Visible = true;
        }

        private void hotkeyPlusInformationButton_Click(object sender, EventArgs e)
        {
            if (Program.hotkeyService == null) Program.hotkeyService = new HotkeyService(config, isHotkeyPlusEnabled);
            using (HotkeyPlus window = new HotkeyPlus(Program.hotkeyService)) window.ShowDialog(this);
        }

        private void programAttenuationCheckBox_Click(object sender, EventArgs e)
        {
            isProgramAttenuationEnabled = programAttenuationCheckBox.Checked;
            config.Write("PowerTools", "isProgramAttenuationEnabled", isProgramAttenuationEnabled.ToString());
            Program.RestartProgramAttenuationService();
            requiredRelaunchPanel.Visible = true;
        }

        private void programAttenuationInformationButton_Click(object sender, EventArgs e)
        {
            if (Program.programAttenuationService == null) Program.programAttenuationService = new ProgramAttenuationService(config);
            using (ProgramAttenuationForm window = new ProgramAttenuationForm(Program.programAttenuationService)) window.ShowDialog(this);
        }

        private void startWithWindowsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            StartupRegistration.SetEnabled(startWithWindowsToolStripMenuItem.Checked);
        }
    }
}
