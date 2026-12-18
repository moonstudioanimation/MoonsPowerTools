using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Moon_s_PowerTools
{
    static class Program
    {
        static ConfigIniManager config;
        static Menu menuWindow;
        static NotifyIcon taskbarIcon;
        internal static HotkeyService hotkeyService;
        internal static ProgramAttenuationService programAttenuationService;
        private const string taskbarIconText = "Interact with Taskbar Icon to open Menu for Moon's PowerTools";
        static Timer clipboardTimer;

        internal static void ShowWelcomeTour()
        {
            if (config.ReadBool("PowerTools", "hasCompletedWelcome"))
                return;

            MessageBox.Show(
                "Welcome to Moon's PowerTools!\n\n" +
                "Collection of utilities, That Windows still hasn't added.\n\n" +
                "Before you start using this Program, Read the following after you press OK.",
                "Moon's PowerTools - Welcome",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );

            MessageBox.Show(
                "Moon's PowerTools runs in the background.\n\n" +
                "Click its notification area icon whenever you want to open the menu.",
                "Moon's PowerTools - Welcome",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );

            MessageBox.Show(
                "That's all!\n\n" +
                "Enjoy using Moon's PowerTools.\n\n" +
                "Report bugs and Send feedback to Moon's PowerTools GitHub.\n\n" +
                "This program is also open-source, You are allowed to inspect, modify and fork this project.",
                "Moon's PowerTools - Welcome",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );

            config.Write("PowerTools", "hasCompletedWelcome", "true");
        }

        internal static void RestartHotkeyService()
        {
            if (hotkeyService != null)
            {
                hotkeyService.Dispose();
                hotkeyService = null;
            }

            if (config.ReadBool("PowerTools", "isHotkeyPlusEnabled"))
                hotkeyService = new HotkeyService(config);
        }

        internal static void ToggleProgramAttenuation()
        {
            if (programAttenuationService == null)
            {
                programAttenuationService =
                    new ProgramAttenuationService(config);
            }

            programAttenuationService.SetEnabled(
                !programAttenuationService.IsEnabled);
        }

        // Image Clipboard to File Components
        [DllImport("user32.dll")]
        private static extern uint GetClipboardSequenceNumber();

        private static uint lastClipboardSequenceNumber;
        private static bool hasCheckedClipboard = false;

        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string iniPath = Path.Combine(
                Application.StartupPath,
                "config.ini"
            );

            config = new ConfigIniManager(iniPath);

            ShowWelcomeTour();

            RestartProgramAttenuationService();

            menuWindow = new Menu();

            if (config.ReadBool("PowerTools", "isHotkeyPlusEnabled"))
                hotkeyService = new HotkeyService(config);


            taskbarIcon = new NotifyIcon()
            {
                Text = taskbarIconText,
                Icon = Properties.Resources.menu,
                Visible = true
            };

            taskbarIcon.MouseClick += taskbarIcon_MouseClick;

            if (config.ReadBool("PowerTools", "isImgClipboardToimgFilePowerToolEnabled") == true)
            {
                clipboardTimer = new System.Windows.Forms.Timer();

                clipboardTimer.Interval = 500;
                clipboardTimer.Tick += ClipboardTimer_Tick;
                clipboardTimer.Enabled = true;

            }

            Application.Run();
        }

        internal static void RestartProgramAttenuationService()
        {
            if (programAttenuationService != null)
            {
                programAttenuationService.Dispose();
                programAttenuationService = null;
            }
            if (config.ReadBool("PowerTools", "isProgramAttenuationEnabled"))
                programAttenuationService = new ProgramAttenuationService(config);
        }

        static void taskbarIcon_MouseClick(object sender, EventArgs e)
        {
            if (menuWindow == null || menuWindow.IsDisposed)
            {
                menuWindow = new Menu();
            }

            if (!menuWindow.Visible)
            {
                menuWindow.Show();
            }

            menuWindow.Activate();
        }

        static void ClipboardTimer_Tick(object sender, EventArgs e)
        {
            uint currentSequenceNumber = GetClipboardSequenceNumber();

            if (hasCheckedClipboard &&
                currentSequenceNumber == lastClipboardSequenceNumber)
            {
                return;
            }

            try
            {
                bool containsImage = Clipboard.ContainsImage();

                lastClipboardSequenceNumber = currentSequenceNumber;
                hasCheckedClipboard = true;

                if (containsImage)
                {
                    Console.WriteLine("New clipboard image detected!");

                    imgClipboardDetection imgClipboardDialog =
                        new imgClipboardDetection();

                    imgClipboardDialog.Show();
                }
            }
            catch (ExternalException ex)
            {
                Console.WriteLine(
                    "Clipboard access error: " + ex.Message
                );
            }
        }
    }
}
