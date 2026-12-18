using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace Moon_s_PowerTools
{
    internal class AttenuationRule
    {
        public string TriggerProcess;
        public string TargetProcess;
        public float Volume;
        public float ActivationThreshold;

        public override string ToString()
        {
            return TriggerProcess + " -> " + TargetProcess +
                " (" + ((int)(Volume * 100)) + "%, threshold " +
                ((int)(ActivationThreshold * 100)) + "%)";
        }

        public string Serialize()
        {
            return TriggerProcess + "|" + TargetProcess + "|" +
                Volume.ToString(CultureInfo.InvariantCulture) + "|" +
                ActivationThreshold.ToString(CultureInfo.InvariantCulture);
        }

        public static AttenuationRule Parse(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;

            string[] parts = value.Split('|');

            float volume;
            float threshold = 0.01f;

            if ((parts.Length != 3 && parts.Length != 4) ||
                string.IsNullOrWhiteSpace(parts[0]) ||
                string.IsNullOrWhiteSpace(parts[1]) ||
                !float.TryParse(parts[2], NumberStyles.Float,
                    CultureInfo.InvariantCulture, out volume))
                return null;

            if (parts.Length == 4 &&
                !float.TryParse(parts[3], NumberStyles.Float,
                    CultureInfo.InvariantCulture, out threshold))
                threshold = 0.01f;

            return new AttenuationRule
            {
                TriggerProcess = parts[0].Trim(),
                TargetProcess = parts[1].Trim(),
                Volume = Clamp(volume),
                ActivationThreshold = Clamp(threshold)
            };
        }

        internal static float Clamp(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                return 0f;

            return Math.Max(0f, Math.Min(1f, value));
        }
    }

    internal class AudioInputDevice
    {
        public string Id;
        public string Name;

        public override string ToString()
        {
            return Name;
        }
    }

    internal static class StartupRegistration
    {
        private const string RunKey =
            "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

        private const string ValueName = "MoonsPowerTools";

        public static bool IsEnabled()
        {
            using (RegistryKey key =
                Registry.CurrentUser.OpenSubKey(RunKey))
            {
                return key != null &&
                    key.GetValue(ValueName) != null;
            }
        }

        public static void SetEnabled(bool enabled)
        {
            using (RegistryKey key =
                Registry.CurrentUser.OpenSubKey(RunKey, true) ??
                Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (enabled)
                {
                    key.SetValue(
                        ValueName,
                        "\"" + Application.ExecutablePath + "\"");
                }
                else
                {
                    key.DeleteValue(ValueName, false);
                }
            }
        }
    }

    internal class ProgramAttenuationService : IDisposable
    {
        private readonly ConfigIniManager config;

        private readonly System.Threading.Timer timer;

        private readonly object syncLock = new object();

        private readonly List<AttenuationRule> rules =
            new List<AttenuationRule>();

        private readonly Dictionary<AttenuationRule, DateTime>
            ruleLastTriggered =
                new Dictionary<AttenuationRule, DateTime>();

        private readonly Dictionary<string, SessionState>
            sessionStates =
                new Dictionary<string, SessionState>(
                    StringComparer.OrdinalIgnoreCase);

        private readonly string diagnosticPath;

        private float transitionSeconds;
        private int cooldownSeconds;

        private DateTime lastUpdate = DateTime.UtcNow;
        private DateTime lastDiagnostic = DateTime.MinValue;

        private int isUpdating;

        private volatile bool enabled;
        private volatile bool disposed;

        private class SessionState
        {
            public float OriginalVolume;
            public float LastAppliedVolume;
            public bool IsAttenuated;
        }

        public ProgramAttenuationService(ConfigIniManager config)
        {
            this.config = config;

            string directory = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "MoonsPowerTools");

            try
            {
                Directory.CreateDirectory(directory);
            }
            catch
            {
                directory = Application.StartupPath;
            }

            diagnosticPath = Path.Combine(
                directory,
                "programAttenuation.log");

            Load();

            timer = new System.Threading.Timer(
                Timer_Tick,
                null,
                100,
                100);

            Log(
                "Program Attenuation initialized. " +
                "Enabled=" + enabled +
                ", Rules=" + rules.Count);
        }

        public List<AttenuationRule> Rules
        {
            get
            {
                lock (syncLock)
                {
                    return new List<AttenuationRule>(rules);
                }
            }
        }

        public int CooldownSeconds
        {
            get { return cooldownSeconds; }
        }

        public bool IsEnabled
        {
            get { return enabled; }
        }

        public float TransitionSeconds
        {
            get { return transitionSeconds; }
        }

        public static List<AudioInputDevice> GetInputDevices()
        {
            List<AudioInputDevice> result =
                new List<AudioInputDevice>();

            MMDeviceEnumerator enumerator = null;

            try
            {
                enumerator = new MMDeviceEnumerator();

                MMDeviceCollection devices =
                    enumerator.EnumerateAudioEndPoints(
                        DataFlow.Capture,
                        DeviceState.Active);

                for (int i = 0; i < devices.Count; i++)
                {
                    try
                    {
                        MMDevice device = devices[i];

                        result.Add(new AudioInputDevice
                        {
                            Id = device.ID,
                            Name = device.FriendlyName
                        });
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
            finally
            {
                if (enumerator != null)
                    enumerator.Dispose();
            }

            return result;
        }

        private void Timer_Tick(object state)
        {
            if (disposed)
                return;

            if (Interlocked.Exchange(ref isUpdating, 1) == 1)
                return;

            try
            {
                Update();
            }
            finally
            {
                Interlocked.Exchange(ref isUpdating, 0);
            }
        }

        public void Save(
            List<AttenuationRule> newRules,
            int cooldown,
            float transition)
        {
            lock (syncLock)
            {
                rules.Clear();
                ruleLastTriggered.Clear();

                if (newRules != null)
                    rules.AddRange(newRules);

                cooldownSeconds = Math.Max(0, cooldown);

                transitionSeconds = Math.Max(
                    0.1f,
                    transition);

                config.Write(
                    "ProgramAttenuation",
                    "CooldownSeconds",
                    cooldownSeconds.ToString());

                config.Write(
                    "ProgramAttenuation",
                    "TransitionSeconds",
                    transitionSeconds.ToString(
                        CultureInfo.InvariantCulture));

                for (int i = 0; i < rules.Count; i++)
                {
                    config.Write(
                        "ProgramAttenuation",
                        "Rule" + (i + 1),
                        rules[i].Serialize());
                }

                for (int i = rules.Count + 1; i <= 50; i++)
                {
                    config.Write(
                        "ProgramAttenuation",
                        "Rule" + i,
                        "");
                }
            }
        }

        private void Load()
        {
            lock (syncLock)
            {
                enabled = config.ReadBool(
                    "PowerTools",
                    "isProgramAttenuationEnabled");

                cooldownSeconds = Math.Max(
                    0,
                    config.ReadInt(
                        "ProgramAttenuation",
                        "CooldownSeconds",
                        3));

                float parsedTransition;

                if (!float.TryParse(
                    config.Read(
                        "ProgramAttenuation",
                        "TransitionSeconds",
                        "0.5"),
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out parsedTransition))
                {
                    parsedTransition = 0.5f;
                }

                transitionSeconds = Math.Max(
                    0.1f,
                    parsedTransition);

                for (int i = 1; i <= 50; i++)
                {
                    AttenuationRule rule =
                        AttenuationRule.Parse(
                            config.Read(
                                "ProgramAttenuation",
                                "Rule" + i));

                    if (rule != null)
                        rules.Add(rule);
                }
            }
        }

        public void SetEnabled(bool value)
        {
            enabled = value;

            config.Write(
                "PowerTools",
                "isProgramAttenuationEnabled",
                value.ToString().ToLowerInvariant());

            Log("Enabled: " + enabled);
        }

        private void Update()
        {
            if (disposed)
                return;

            DateTime now = DateTime.UtcNow;

            float deltaTime = Math.Min(
                1f,
                Math.Max(
                    0f,
                    (float)(now - lastUpdate).TotalSeconds));

            lastUpdate = now;

            List<AudioSession> sessions = null;

            MMDeviceEnumerator enumerator = null;

            try
            {
                sessions = AudioSession.GetAllActiveSessions(Log);

                List<AttenuationRule> currentRules;

                lock (syncLock)
                {
                    currentRules =
                        new List<AttenuationRule>(rules);
                }

                bool anyTriggerActive = false;

                /*
                 * PROCESS AND MICROPHONE TRIGGERS
                 */

                if (enabled && currentRules.Count > 0)
                {
                    for (int i = 0; i < currentRules.Count; i++)
                    {
                        AttenuationRule rule = currentRules[i];

                        bool triggered = false;

                        if (IsInputIdentifier(rule.TriggerProcess))
                        {
                            triggered = IsMicrophoneTriggerActive(
                                rule.TriggerProcess,
                                rule.ActivationThreshold);
                        }
                        else
                        {
                            triggered = IsProcessTriggerActive(
                                rule,
                                sessions);
                        }

                        if (triggered)
                        {
                            lock (syncLock)
                            {
                                ruleLastTriggered[rule] = now;
                            }

                            anyTriggerActive = true;
                        }
                    }
                }

                HashSet<string> activeTargetIds =
                    new HashSet<string>(
                        StringComparer.OrdinalIgnoreCase);

                /*
                 * PROCESS TARGETS
                 */

                for (int i = 0; i < sessions.Count; i++)
                {
                    AudioSession session = sessions[i];

                    if (session.ProcessId == 0 ||
                        string.IsNullOrEmpty(session.SessionId))
                        continue;

                    string id = "process:" + session.SessionId;

                    activeTargetIds.Add(id);

                    float multiplier = GetTargetMultiplier(
                        session,
                        null,
                        currentRules,
                        now);

                    ApplyVolume(
                        id,
                        session.Volume,
                        multiplier,
                        deltaTime,
                        delegate (float value)
                        {
                            session.SetVolume(value);
                        });
                }

                /*
                 * MICROPHONE TARGETS
                 */

                enumerator = new MMDeviceEnumerator();

                MMDeviceCollection inputDevices =
                    enumerator.EnumerateAudioEndPoints(
                        DataFlow.Capture,
                        DeviceState.Active);

                for (int i = 0; i < inputDevices.Count; i++)
                {
                    MMDevice device = null;

                    try
                    {
                        device = inputDevices[i];

                        string id = "input:" + device.ID;

                        activeTargetIds.Add(id);

                        float currentVolume =
                            device.AudioEndpointVolume.MasterVolumeLevelScalar;

                        float multiplier = GetTargetMultiplier(
                            null,
                            device.ID,
                            currentRules,
                            now);

                        ApplyVolume(
                            id,
                            currentVolume,
                            multiplier,
                            deltaTime,
                            delegate (float value)
                            {
                                device.AudioEndpointVolume.MasterVolumeLevelScalar =
                                    AttenuationRule.Clamp(value);
                            });
                    }
                    catch (Exception error)
                    {
                        Log(
                            "Input target error: " +
                            error.Message);
                    }
                }

                /*
                 * REMOVE DISCONNECTED TARGETS
                 */

                List<string> removedIds =
                    new List<string>();

                foreach (
                    KeyValuePair<string, SessionState> pair
                    in sessionStates)
                {
                    if (!activeTargetIds.Contains(pair.Key))
                        removedIds.Add(pair.Key);
                }

                for (int i = 0; i < removedIds.Count; i++)
                {
                    sessionStates.Remove(removedIds[i]);
                }

                /*
                 * DIAGNOSTICS
                 */

                List<string> sessionDetails =
                    new List<string>();

                for (int i = 0; i < sessions.Count; i++)
                {
                    AudioSession session = sessions[i];

                    sessionDetails.Add(
                        session.ProcessName +
                        "(peak=" +
                        session.PeakValue.ToString(
                            "F3",
                            CultureInfo.InvariantCulture) +
                        ",vol=" +
                        session.Volume.ToString(
                            "F2",
                            CultureInfo.InvariantCulture) +
                        ")");
                }

                Diagnostic(
                    now,
                    "Enabled=" + enabled +
                    ", rules=" + currentRules.Count +
                    ", trigger=" + anyTriggerActive +
                    ", sessions=[" +
                    string.Join(", ", sessionDetails) +
                    "]");
            }
            catch (Exception error)
            {
                Log("Attenuation error: " + error);
            }
            finally
            {
                if (sessions != null)
                {
                    for (int i = 0; i < sessions.Count; i++)
                    {
                        sessions[i].Dispose();
                    }
                }

                if (enumerator != null)
                    enumerator.Dispose();
            }
        }

        private bool IsProcessTriggerActive(
            AttenuationRule rule,
            List<AudioSession> sessions)
        {
            for (int i = 0; i < sessions.Count; i++)
            {
                AudioSession session = sessions[i];

                if (!Matches(rule.TriggerProcess, session))
                    continue;

                if (session.PeakValue >=
                    rule.ActivationThreshold &&
                    session.PeakValue > 0.0001f)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsMicrophoneTriggerActive(
            string identifier,
            float threshold)
        {
            string deviceId = GetInputDeviceId(identifier);

            MMDeviceEnumerator enumerator = null;

            try
            {
                enumerator = new MMDeviceEnumerator();

                MMDevice device =
                    enumerator.GetDevice(deviceId);

                float peak =
                    device.AudioMeterInformation.MasterPeakValue;

                return peak >= threshold &&
                    peak > 0.0001f;
            }
            catch (Exception error)
            {
                Log(
                    "Microphone trigger error: " +
                    error.Message);

                return false;
            }
            finally
            {
                if (enumerator != null)
                    enumerator.Dispose();
            }
        }

        private float GetTargetMultiplier(
            AudioSession processSession,
            string inputDeviceId,
            List<AttenuationRule> currentRules,
            DateTime now)
        {
            if (!enabled)
                return 1f;

            float multiplier = 1f;

            for (int i = 0; i < currentRules.Count; i++)
            {
                AttenuationRule rule = currentRules[i];

                DateTime triggeredTime;

                bool hasTriggered;

                lock (syncLock)
                {
                    hasTriggered =
                        ruleLastTriggered.TryGetValue(
                            rule,
                            out triggeredTime);
                }

                bool ruleInCooldown =
                    hasTriggered &&
                    (now - triggeredTime).TotalSeconds
                    <= cooldownSeconds;

                if (!ruleInCooldown)
                    continue;

                bool matchesTarget = false;

                if (processSession != null &&
                    !IsInputIdentifier(rule.TargetProcess))
                {
                    matchesTarget = Matches(
                        rule.TargetProcess,
                        processSession);
                }
                else if (inputDeviceId != null &&
                    IsInputIdentifier(rule.TargetProcess))
                {
                    matchesTarget = string.Equals(
                        GetInputDeviceId(rule.TargetProcess),
                        inputDeviceId,
                        StringComparison.OrdinalIgnoreCase);
                }

                if (matchesTarget)
                {
                    multiplier = Math.Min(
                        multiplier,
                        rule.Volume);
                }
            }

            return multiplier;
        }

        private void ApplyVolume(
            string id,
            float currentVolume,
            float multiplier,
            float deltaTime,
            Action<float> setVolume)
        {
            SessionState state;

            if (!sessionStates.TryGetValue(id, out state))
            {
                state = new SessionState
                {
                    OriginalVolume = currentVolume,
                    LastAppliedVolume = currentVolume,
                    IsAttenuated = false
                };

                sessionStates.Add(id, state);
            }
            else if (
                Math.Abs(
                    currentVolume -
                    state.LastAppliedVolume) > 0.04f)
            {
                state.OriginalVolume = currentVolume;
            }

            state.IsAttenuated = multiplier < 0.999f;

            float targetVolume =
                state.OriginalVolume * multiplier;

            float newVolume = Approach(
                currentVolume,
                targetVolume,
                deltaTime);

            if (Math.Abs(newVolume - currentVolume) > 0.002f)
            {
                setVolume(newVolume);

                state.LastAppliedVolume = newVolume;
            }
            else
            {
                state.LastAppliedVolume = currentVolume;
            }
        }

        private float Approach(
            float current,
            float target,
            float deltaTime)
        {
            if (transitionSeconds <= 0f)
                return target;

            float factor = Math.Min(
                1f,
                deltaTime / transitionSeconds);

            float result =
                current + (target - current) * factor;

            if (Math.Abs(result - target) < 0.005f)
                result = target;

            return AttenuationRule.Clamp(result);
        }

        internal static bool IsInputIdentifier(string value)
        {
            return !string.IsNullOrEmpty(value) &&
                value.StartsWith(
                    "input:",
                    StringComparison.OrdinalIgnoreCase);
        }

        internal static string GetInputDeviceId(string identifier)
        {
            if (!IsInputIdentifier(identifier))
                return "";

            return identifier.Substring(6);
        }

        private bool Matches(
            string processName,
            AudioSession session)
        {
            if (string.IsNullOrWhiteSpace(processName))
                return false;

            if (IsInputIdentifier(processName))
                return false;

            string expected = processName.Trim();

            if (expected == "*")
                return true;

            if (expected.StartsWith(
                "pid:",
                StringComparison.OrdinalIgnoreCase))
            {
                int pid;

                return int.TryParse(
                    expected.Substring(4),
                    out pid) &&
                    pid == session.ProcessId;
            }

            string expectedName = RemoveExtension(expected);

            return string.Equals(
                session.ProcessName,
                expectedName,
                StringComparison.OrdinalIgnoreCase)
                ||
                string.Equals(
                    session.ExecutablePath,
                    expected,
                    StringComparison.OrdinalIgnoreCase)
                ||
                (
                    !string.IsNullOrEmpty(session.ExecutablePath) &&
                    session.ExecutablePath.EndsWith(
                        "\\" + expected,
                        StringComparison.OrdinalIgnoreCase)
                );
        }

        private static string RemoveExtension(string value)
        {
            if (value.EndsWith(
                ".exe",
                StringComparison.OrdinalIgnoreCase))
            {
                return value.Substring(
                    0,
                    value.Length - 4);
            }

            return value;
        }

        private void Diagnostic(
            DateTime now,
            string message)
        {
            if ((now - lastDiagnostic).TotalSeconds < 2)
                return;

            lastDiagnostic = now;

            Log(message);
        }

        private void Log(string message)
        {
            try
            {
                File.AppendAllText(
                    diagnosticPath,
                    DateTime.Now.ToString(
                        "yyyy-MM-dd HH:mm:ss.fff") +
                    " " + message +
                    Environment.NewLine);
            }
            catch
            {
            }
        }

        public void Dispose()
        {
            if (disposed)
                return;

            enabled = false;

            timer.Dispose();

            while (Interlocked.Exchange(ref isUpdating, 1) == 1)
                Thread.Sleep(10);

            try
            {
                Update();
            }
            finally
            {
                Interlocked.Exchange(ref isUpdating, 0);
            }

            disposed = true;

            sessionStates.Clear();

            Log("Program Attenuation stopped.");
        }
    }

    internal sealed class AudioSession : IDisposable
    {
        private readonly AudioSessionControl sessionControl;

        public int ProcessId { get; private set; }

        public string ProcessName { get; private set; }

        public string ExecutablePath { get; private set; }

        public string DisplayName { get; private set; }

        public string SessionId { get; private set; }

        public bool IsActive
        {
            get
            {
                try
                {
                    return sessionControl.State ==
                        AudioSessionState.AudioSessionStateActive;
                }
                catch
                {
                    return false;
                }
            }
        }

        public float PeakValue
        {
            get
            {
                try
                {
                    return AttenuationRule.Clamp(
                        sessionControl.AudioMeterInformation.MasterPeakValue);
                }
                catch
                {
                    return 0f;
                }
            }
        }

        public float Volume
        {
            get
            {
                try
                {
                    return AttenuationRule.Clamp(
                        sessionControl.SimpleAudioVolume.Volume);
                }
                catch
                {
                    return 1f;
                }
            }
        }

        private AudioSession(
            AudioSessionControl control,
            int processId,
            string sessionId)
        {
            sessionControl = control;

            ProcessId = processId;

            SessionId = sessionId;

            DisplayName = control.DisplayName ?? "";

            try
            {
                using (Process process =
                    Process.GetProcessById(processId))
                {
                    ProcessName = process.ProcessName;

                    try
                    {
                        ExecutablePath =
                            process.MainModule.FileName;
                    }
                    catch
                    {
                        ExecutablePath = "";
                    }
                }
            }
            catch
            {
                ProcessName = "PID " + processId;

                ExecutablePath = "";
            }
        }

        public void SetVolume(float value)
        {
            try
            {
                sessionControl.SimpleAudioVolume.Volume =
                    AttenuationRule.Clamp(value);
            }
            catch
            {
            }
        }

        public static List<AudioSession> GetAllActiveSessions(
            Action<string> logger)
        {
            List<AudioSession> result =
                new List<AudioSession>();

            HashSet<string> seenIds =
                new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);

            MMDeviceEnumerator enumerator = null;

            try
            {
                enumerator = new MMDeviceEnumerator();

                MMDeviceCollection devices =
                    enumerator.EnumerateAudioEndPoints(
                        DataFlow.Render,
                        DeviceState.Active);

                for (int d = 0; d < devices.Count; d++)
                {
                    try
                    {
                        MMDevice device = devices[d];

                        SessionCollection sessions =
                            device.AudioSessionManager.Sessions;

                        for (int i = 0; i < sessions.Count; i++)
                        {
                            AudioSessionControl control = null;

                            try
                            {
                                control = sessions[i];

                                int pid = unchecked(
                                    (int)control.GetProcessID);

                                if (pid == 0)
                                    continue;

                                string id =
                                    control.GetSessionInstanceIdentifier;

                                if (string.IsNullOrEmpty(id))
                                {
                                    id = "pid_" + pid + "_" + i;
                                }

                                if (seenIds.Contains(id))
                                    continue;

                                seenIds.Add(id);

                                result.Add(
                                    new AudioSession(
                                        control,
                                        pid,
                                        id));

                                control = null;
                            }
                            catch (Exception error)
                            {
                                if (logger != null)
                                {
                                    logger(
                                        "Session error: " +
                                        error.Message);
                                }
                            }
                            finally
                            {
                                if (control != null)
                                    control.Dispose();
                            }
                        }
                    }
                    catch (Exception error)
                    {
                        if (logger != null)
                        {
                            logger(
                                "Device error: " +
                                error.Message);
                        }
                    }
                }
            }
            catch (Exception error)
            {
                if (logger != null)
                {
                    logger(
                        "Audio enumeration error: " +
                        error.Message);
                }
            }
            finally
            {
                if (enumerator != null)
                    enumerator.Dispose();
            }

            return result;
        }

        public void Dispose()
        {
            if (sessionControl != null)
                sessionControl.Dispose();
        }
    }

    internal class ProgramAttenuationForm : Form
    {
        private readonly ProgramAttenuationService service;

        private readonly List<AttenuationRule> rules;

        private readonly ListBox list = new ListBox();

        private readonly TextBox trigger = new TextBox();

        private readonly TextBox target = new TextBox();

        private readonly NumericUpDown percent =
            new NumericUpDown();

        private readonly NumericUpDown threshold =
            new NumericUpDown();

        private readonly TextBox processSearch =
            new TextBox();

        private readonly ListBox processList =
            new ListBox();

        private readonly ListBox inputList =
            new ListBox();

        private readonly NumericUpDown cooldown =
            new NumericUpDown();

        private readonly NumericUpDown transition =
            new NumericUpDown();

        public ProgramAttenuationForm(
            ProgramAttenuationService service)
        {
            this.service = service;

            rules = service.Rules;

            Text = "Program Attenuation";

            Icon = Properties.Resources.programAttenuation;

            Size = new Size(950, 690);

            MinimumSize = new Size(950, 690);

            BackColor = Color.Black;

            ForeColor = Color.White;

            Label info = new Label
            {
                Text = "Control process and microphone volume using audio activity.",
                Location = new Point(15, 15),
                AutoSize = true
            };

            list.Location = new Point(15, 45);

            list.Size = new Size(420, 280);

            list.BackColor = Color.FromArgb(35, 35, 35);

            list.ForeColor = Color.White;

            Label triggerLabel = new Label
            {
                Text = "Trigger",
                Location = new Point(465, 50),
                AutoSize = true
            };

            trigger.Location = new Point(465, 75);

            trigger.Width = 250;

            Label targetLabel = new Label
            {
                Text = "Target",
                Location = new Point(465, 110),
                AutoSize = true
            };

            target.Location = new Point(465, 135);

            target.Width = 250;

            Label volumeLabel = new Label
            {
                Text = "Target volume %",
                Location = new Point(465, 170),
                AutoSize = true
            };

            percent.Location = new Point(465, 195);

            percent.Width = 100;

            percent.Minimum = 0;

            percent.Maximum = 100;

            percent.Value = 25;

            Label thresholdLabel = new Label
            {
                Text = "Activation threshold %",
                Location = new Point(580, 170),
                AutoSize = true
            };

            threshold.Location = new Point(580, 195);

            threshold.Width = 100;

            threshold.Minimum = 0;

            threshold.Maximum = 100;

            threshold.Value = 1;

            Button add = new Button
            {
                Text = "Add rule",
                Location = new Point(465, 235),
                Width = 140
            };

            add.Click += delegate
            {
                AddRule();
            };

            Button remove = new Button
            {
                Text = "Remove selected",
                Location = new Point(15, 335),
                Width = 140
            };

            remove.Click += delegate
            {
                if (list.SelectedIndex >= 0)
                {
                    rules.RemoveAt(list.SelectedIndex);

                    RefreshList();
                }
            };

            Label searchLabel = new Label
            {
                Text = "Running processes",
                Location = new Point(15, 385),
                AutoSize = true
            };

            processSearch.Location = new Point(15, 410);

            processSearch.Width = 200;

            processSearch.TextChanged += delegate
            {
                RefreshProcesses();
            };

            processList.Location = new Point(15, 440);

            processList.Size = new Size(200, 125);

            processList.BackColor = Color.FromArgb(35, 35, 35);

            processList.ForeColor = Color.White;

            Button chooseTrigger = new Button
            {
                Text = "Use as trigger",
                Location = new Point(15, 575),
                Width = 100
            };

            chooseTrigger.Click += delegate
            {
                ChooseProcess(true);
            };

            Button chooseTarget = new Button
            {
                Text = "Use as target",
                Location = new Point(120, 575),
                Width = 100
            };

            chooseTarget.Click += delegate
            {
                ChooseProcess(false);
            };

            Label inputLabel = new Label
            {
                Text = "Microphone / input devices",
                Location = new Point(245, 385),
                AutoSize = true
            };

            inputList.Location = new Point(245, 410);

            inputList.Size = new Size(250, 155);

            inputList.BackColor = Color.FromArgb(35, 35, 35);

            inputList.ForeColor = Color.White;

            Button refreshInputs = new Button
            {
                Text = "Refresh devices",
                Location = new Point(245, 575),
                Width = 115
            };

            refreshInputs.Click += delegate
            {
                RefreshInputDevices();
            };

            Button inputTrigger = new Button
            {
                Text = "Use as trigger",
                Location = new Point(365, 575),
                Width = 115
            };

            inputTrigger.Click += delegate
            {
                ChooseInput(true);
            };

            Button inputTarget = new Button
            {
                Text = "Use as target",
                Location = new Point(245, 605),
                Width = 115
            };

            inputTarget.Click += delegate
            {
                ChooseInput(false);
            };

            Label cooldownLabel = new Label
            {
                Text = "Cooldown after trigger audio (seconds)",
                Location = new Point(530, 385),
                AutoSize = true
            };

            cooldown.Location = new Point(530, 410);

            cooldown.Maximum = 3600;

            cooldown.Value = Math.Min(
                3600,
                service.CooldownSeconds);

            Label transitionLabel = new Label
            {
                Text = "Smooth transition duration (seconds)",
                Location = new Point(530, 455),
                AutoSize = true
            };

            transition.Location = new Point(530, 480);

            transition.DecimalPlaces = 1;

            transition.Increment = 0.1M;

            transition.Minimum = 0.1M;

            transition.Maximum = 30;

            transition.Value = Math.Min(
                30,
                Math.Max(
                    0.1M,
                    (decimal)service.TransitionSeconds));

            Button save = new Button
            {
                Text = "Save",
                Location = new Point(750, 575),
                Width = 140,
                Height = 35
            };

            save.Click += delegate
            {
                service.Save(
                    rules,
                    (int)cooldown.Value,
                    (float)transition.Value);

                Close();
            };

            Controls.AddRange(new Control[]
            {
                info,
                list,
                triggerLabel,
                trigger,
                targetLabel,
                target,
                volumeLabel,
                percent,
                thresholdLabel,
                threshold,
                add,
                remove,
                searchLabel,
                processSearch,
                processList,
                chooseTrigger,
                chooseTarget,
                inputLabel,
                inputList,
                refreshInputs,
                inputTrigger,
                inputTarget,
                cooldownLabel,
                cooldown,
                transitionLabel,
                transition,
                save
            });

            RefreshList();

            RefreshProcesses();

            RefreshInputDevices();
        }

        private void AddRule()
        {
            if (trigger.Text.Contains("(") ||
                target.Text.Contains("("))
                return;

            if (string.IsNullOrWhiteSpace(trigger.Text) ||
                string.IsNullOrWhiteSpace(target.Text))
                return;

            rules.Add(new AttenuationRule
            {
                TriggerProcess = trigger.Text.Trim(),

                TargetProcess = target.Text.Trim(),

                Volume = (float)percent.Value / 100f,

                ActivationThreshold =
                    (float)threshold.Value / 100f
            });

            RefreshList();
        }

        private void RefreshList()
        {
            list.Items.Clear();

            for (int i = 0; i < rules.Count; i++)
            {
                list.Items.Add(rules[i]);
            }
        }

        private void RefreshProcesses()
        {
            string filter = processSearch.Text.Trim();

            processList.Items.Clear();

            Process[] processes = Process.GetProcesses();

            try
            {
                Array.Sort(
                    processes,
                    delegate (Process left, Process right)
                    {
                        return string.Compare(
                            left.ProcessName,
                            right.ProcessName,
                            StringComparison.OrdinalIgnoreCase);
                    });

                HashSet<string> added =
                    new HashSet<string>(
                        StringComparer.OrdinalIgnoreCase);

                for (int i = 0; i < processes.Length; i++)
                {
                    try
                    {
                        string name = processes[i].ProcessName;

                        if (added.Contains(name))
                            continue;

                        if (string.IsNullOrEmpty(filter) ||
                            name.IndexOf(
                                filter,
                                StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            added.Add(name);

                            processList.Items.Add(name);
                        }
                    }
                    catch
                    {
                    }
                }
            }
            finally
            {
                for (int i = 0; i < processes.Length; i++)
                {
                    processes[i].Dispose();
                }
            }
        }

        private void RefreshInputDevices()
        {
            inputList.Items.Clear();

            List<AudioInputDevice> devices =
                ProgramAttenuationService.GetInputDevices();

            for (int i = 0; i < devices.Count; i++)
            {
                inputList.Items.Add(devices[i]);
            }
        }

        private void ChooseProcess(bool useAsTrigger)
        {
            if (processList.SelectedItem == null)
                return;

            if (useAsTrigger)
            {
                trigger.Text =
                    processList.SelectedItem.ToString();
            }
            else
            {
                target.Text =
                    processList.SelectedItem.ToString();
            }
        }

        private void ChooseInput(bool useAsTrigger)
        {
            AudioInputDevice device =
                inputList.SelectedItem as AudioInputDevice;

            if (device == null)
                return;

            string identifier = "input:" + device.Id;

            if (useAsTrigger)
            {
                trigger.Text = identifier;
            }
            else
            {
                target.Text = identifier;
            }
        }
    }
}