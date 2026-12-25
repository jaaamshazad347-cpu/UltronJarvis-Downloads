using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Speech.Recognition;
using System.Speech.Synthesis;

namespace UltronJarvis;

public partial class Form1 : Form
{
        private const int HotkeyId = 0x4A52;
        private const uint ModAlt = 0x0001;
        private const uint ModControl = 0x0002;
        private const uint KeyJ = 0x4A;
        private volatile bool _automationStopped;

        private readonly CancellationTokenSource _stopAutomation = new();
        private readonly NotifyIcon _tray;
        private SpeechSynthesizer? _synthesizer;
        private SpeechRecognitionEngine? _recognizer;
        private bool _isListening;
        private volatile bool _isSpeaking;
        private Button? _listenButton;
        private nint _targetWindow;
        private readonly RichTextBox _log = new() { Dock = DockStyle.Fill, ReadOnly = true, BackColor = Color.FromArgb(12, 16, 26), ForeColor = Color.Gainsboro, BorderStyle = BorderStyle.None };
        private readonly TextBox _command = new() { Dock = DockStyle.Fill };

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(nint hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(nint hWnd, int id);

        [StructLayout(LayoutKind.Sequential)]
        private struct MouseInput
        {
            public int X;
            public int Y;
            public uint MouseData;
            public uint Flags;
            public uint Time;
            public nint ExtraInfo;
        }

        [StructLayout(LayoutKind.Explicit, Size = 40)]
        private struct Input
        {
            [FieldOffset(0)]
            public uint Type;

            [FieldOffset(8)]
            public MouseInput Mouse;

            [FieldOffset(8)]
            public KeyboardInput Keyboard;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KeyboardInput
        {
            public ushort VirtualKey;
            public ushort ScanCode;
            public uint Flags;
            public uint Time;
            public nint ExtraInfo;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint count, Input[] inputs, int size);

        [DllImport("user32.dll")]
        private static extern bool SetCursorPos(int x, int y);

        [DllImport("user32.dll")]
        private static extern nint GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(nint hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(nint hWnd);

    public Form1()
    {
        InitializeComponent();
            BuildInterface();

            _tray = new NotifyIcon
            {
                Icon = SystemIcons.Application,
                Text = "Ultron Jarvis",
                Visible = true,
                ContextMenuStrip = BuildTrayMenu()
            };
            _tray.DoubleClick += (_, _) => ShowMainWindow();
            Deactivate += (_, _) =>
            {
                var foreground = GetForegroundWindow();
                if (foreground != IntPtr.Zero && foreground != Handle)
                    _targetWindow = foreground;
            };

            Load += (_, _) =>
            {
                InitializeVoice();
                RegisterHotKey(Handle, HotkeyId, ModControl | ModAlt, KeyJ);
            };
            FormClosing += (_, e) =>
            {
                if (e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    Hide();
                }
                else
                {
                    UnregisterHotKey(Handle, HotkeyId);
                }
            };
        }

        protected override void WndProc(ref Message message)
        {
            const int wmHotkey = 0x0312;
            if (message.Msg == wmHotkey && message.WParam.ToInt32() == HotkeyId)
            {
                ShowMainWindow();
            }
            base.WndProc(ref message);
        }

        private ContextMenuStrip BuildTrayMenu()
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("Open Ultron", null, (_, _) => ShowMainWindow());
            menu.Items.Add("Listen", null, (sender, _) => StartListening(sender, EventArgs.Empty));
            menu.Items.Add("Exit", null, (_, _) =>
            {
                _tray.Visible = false;
                _stopAutomation.Cancel();
                _recognizer?.Dispose();
                _synthesizer?.Dispose();
                Application.Exit();
            });
            return menu;
        }

        private void BuildInterface()
        {
            Text = "ULTRON JARVIS";
            Size = new Size(1020, 700);
            MinimumSize = new Size(780, 540);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(12, 16, 26);
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 10);

            var header = new Panel { Dock = DockStyle.Top, Height = 76, BackColor = Color.FromArgb(20, 28, 43), Padding = new Padding(18, 12, 18, 8) };
            var title = new Label { Text = "ULTRON // JARVIS", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(50, 180, 255), Font = new Font("Segoe UI Semibold", 18), TextAlign = ContentAlignment.MiddleLeft };
            var status = new Label { Text = "● LOCAL MODE", Dock = DockStyle.Right, Width = 170, ForeColor = Color.FromArgb(80, 240, 160), TextAlign = ContentAlignment.MiddleRight };
            header.Controls.Add(title);
            header.Controls.Add(status);

            var inputPanel = new Panel { Dock = DockStyle.Bottom, Height = 66, BackColor = Color.FromArgb(20, 28, 43), Padding = new Padding(14) };
            _command.BackColor = Color.FromArgb(30, 40, 58);
            _command.ForeColor = Color.White;
            _command.BorderStyle = BorderStyle.FixedSingle;
            var send = new Button { Text = "SEND", Dock = DockStyle.Right, Width = 96, BackColor = Color.FromArgb(40, 120, 255), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            send.FlatAppearance.BorderSize = 0;
            send.Click += (_, _) => ExecuteCommand(_command.Text);
            _command.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    ExecuteCommand(_command.Text);
                }
            };
            inputPanel.Controls.Add(_command);
            inputPanel.Controls.Add(send);

            var helpPanel = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Color.FromArgb(17, 22, 34), Padding = new Padding(14, 8, 14, 8) };
            helpPanel.Controls.Add(new Label
            {
                Text = "Say: open notepad  •  click 400 300  •  type hello  •  press enter  •  take screenshot",
                Dock = DockStyle.Fill,
                ForeColor = Color.Gainsboro,
                TextAlign = ContentAlignment.MiddleLeft
            });

            var toolbar = new Panel { Dock = DockStyle.Right, Width = 190, BackColor = Color.FromArgb(17, 22, 34), Padding = new Padding(12) };
            _listenButton = MakeButton("LISTEN", StartListening, 12);
            toolbar.Controls.Add(_listenButton);
            toolbar.Controls.Add(MakeButton("STOP ALL", StopAutomation, 64));
            var startupButton = MakeButton("STARTUP: OFF", ToggleStartup, 116);
            try
            {
                using var runKey = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run");
                startupButton.Text = "STARTUP: " + (runKey?.GetValue("UltronJarvis") is null ? "OFF" : "ON");
            }
            catch (Exception ex)
            {
                AppendLog("Could not read startup setting: " + ex.Message);
            }
            toolbar.Controls.Add(startupButton);
            toolbar.Controls.Add(MakeButton("SYSTEM INFO", ShowSystemInfo, 168));
            toolbar.Controls.Add(MakeButton("RISK MANAGER", ShowRiskManager, 220));

            Controls.Add(_log);
            Controls.Add(toolbar);
            Controls.Add(inputPanel);
            Controls.Add(helpPanel);
            Controls.Add(header);
            AppendLog("Ultron Jarvis initialized.");
            AppendLog("Lightweight mode: no Ollama, model download, or cloud account.");
            AppendLog("Voice listening starts on launch. Close this window to keep it in the tray.");
        }

        private Button MakeButton(string text, EventHandler handler, int top)
        {
            var button = new Button
            {
                Text = text,
                Location = new Point(12, top),
                Size = new Size(166, 42),
                BackColor = Color.FromArgb(30, 40, 58),
                ForeColor = Color.FromArgb(190, 220, 255),
                FlatStyle = FlatStyle.Flat
            };
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = Color.FromArgb(50, 120, 180);
            button.Click += handler;
            return button;
        }

        private void InitializeVoice()
        {
            try
            {
                _synthesizer = new SpeechSynthesizer();
                _synthesizer.SpeakStarted += (_, _) => _isSpeaking = true;
                _synthesizer.SpeakCompleted += (_, _) => _isSpeaking = false;
                _recognizer = new SpeechRecognitionEngine();
                _recognizer.LoadGrammar(new DictationGrammar());
                _recognizer.SetInputToDefaultAudioDevice();
                _recognizer.SpeechRecognized += (_, e) =>
                {
                    if (_isSpeaking) return;
                    var spoken = e.Result.Text;
                    if (!string.IsNullOrWhiteSpace(spoken) && IsHandleCreated)
                        BeginInvoke(() => HandleVoiceCommand(spoken));
                };
                _recognizer.RecognizeAsync(RecognizeMode.Multiple);
                _isListening = true;
                if (_listenButton is not null) _listenButton.Text = "STOP LISTEN";
                AppendLog("Always-on voice recognition is active.");
            }
            catch (Exception ex)
            {
                AppendLog("Voice unavailable: " + ex.Message);
            }
        }

        private void StartListening(object? sender, EventArgs e)
        {
            try
            {
                if (_recognizer is null)
                {
                    AppendLog("Voice recognition is unavailable. Check Windows speech language and microphone.");
                    return;
                }

                if (_isListening)
                {
                    _recognizer.RecognizeAsyncStop();
                    _isListening = false;
                    if (_listenButton is not null) _listenButton.Text = "LISTEN";
                    AppendLog("Voice listening paused.");
                }
                else
                {
                    _recognizer.RecognizeAsync(RecognizeMode.Multiple);
                    _isListening = true;
                    if (_listenButton is not null) _listenButton.Text = "STOP LISTEN";
                    AppendLog("Voice listening resumed.");
                }
            }
            catch (Exception ex)
            {
                AppendLog("Listening failed: " + ex.Message);
            }
        }

        private void HandleVoiceCommand(string spoken)
        {
            AppendLog("Heard: " + spoken);
            if (spoken.Contains("stop listening", StringComparison.OrdinalIgnoreCase))
            {
                StartListening(null, EventArgs.Empty);
                return;
            }

            if (spoken.Contains("stop all", StringComparison.OrdinalIgnoreCase) ||
                spoken.Contains("ultron stop", StringComparison.OrdinalIgnoreCase))
            {
                StopAutomation(null, EventArgs.Empty);
                return;
            }

            ExecuteCommand(spoken);
        }

        private void ExecuteCommand(string? raw)
        {
            var command = (raw ?? "").Trim();
            if (command.Length == 0) return;
            _command.Clear();
            AppendLog("> " + command);

            if (command.StartsWith("open ", StringComparison.OrdinalIgnoreCase) ||
                command.StartsWith("launch ", StringComparison.OrdinalIgnoreCase))
            {
                OpenApplication(command[(command.IndexOf(' ') + 1)..]);
            }
            else if (command.StartsWith("repeat ", StringComparison.OrdinalIgnoreCase))
            {
                StartRepeatClick(command);
            }
            else if (command.StartsWith("click ", StringComparison.OrdinalIgnoreCase))
            {
                MoveAndClick(command);
            }
            else if (command.StartsWith("type ", StringComparison.OrdinalIgnoreCase))
            {
                PrepareDesktopAction();
                SendUnicodeText(command[5..]);
                AppendLog("Typed text into the active app.");
            }
            else if (command.StartsWith("press ", StringComparison.OrdinalIgnoreCase))
            {
                PressKey(command[6..]);
            }
            else if (command.Contains("system info", StringComparison.OrdinalIgnoreCase))
                ShowSystemInfo(null, EventArgs.Empty);
            else if (command.Contains("screenshot", StringComparison.OrdinalIgnoreCase))
                TakeScreenshot();
            else if (command.Equals("help", StringComparison.OrdinalIgnoreCase) ||
                     command.Equals("commands", StringComparison.OrdinalIgnoreCase))
                ShowCommands();
            else
                AppendLog("I only run built-in commands. Say 'help' to see them.");
        }

        private void ShowCommands()
        {
            AppendLog("Commands: open notepad/calculator/explorer/edge/chrome/settings/task manager");
            AppendLog("click <x> <y> | type <text> | press enter/tab/escape/backspace | repeat <count> <x> <y> [delay-ms]");
            AppendLog("take screenshot | system info | stop listening | stop all");
        }

        private void PrepareDesktopAction()
        {
            if (Visible) Hide();
            if (_targetWindow != IntPtr.Zero && IsWindow(_targetWindow))
                SetForegroundWindow(_targetWindow);
        }

        private void PressKey(string name)
        {
            var key = name.Trim().ToLowerInvariant() switch
            {
                "enter" => (ushort)Keys.Enter,
                "tab" => (ushort)Keys.Tab,
                "escape" or "esc" => (ushort)Keys.Escape,
                "backspace" => (ushort)Keys.Back,
                "space" => (ushort)Keys.Space,
                _ => (ushort)0
            };
            if (key == 0)
            {
                AppendLog("Allowed keys: enter, tab, escape, backspace, space.");
                return;
            }

            PrepareDesktopAction();
            var inputs = new[]
            {
                new Input { Type = 1, Keyboard = new KeyboardInput { VirtualKey = key } },
                new Input { Type = 1, Keyboard = new KeyboardInput { VirtualKey = key, Flags = 0x0002 } }
            };
            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>());
            AppendLog("Pressed " + name);
        }

        private void SendUnicodeText(string text)
        {
            var inputs = new List<Input>(text.Length * 2);
            foreach (var character in text)
            {
                inputs.Add(new Input
                {
                    Type = 1,
                    Keyboard = new KeyboardInput { ScanCode = character, Flags = 0x0004 }
                });
                inputs.Add(new Input
                {
                    Type = 1,
                    Keyboard = new KeyboardInput { ScanCode = character, Flags = 0x0004 | 0x0002 }
                });
            }

            if (inputs.Count > 0)
                SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf<Input>());
        }

        private void OpenApplication(string name)
        {
            var app = name.Trim().ToLowerInvariant();
            if (app.StartsWith("the ", StringComparison.Ordinal)) app = app[4..];
            var targets = new Dictionary<string, string>
            {
                ["notepad"] = "notepad.exe",
                ["notes"] = "notepad.exe",
                ["calculator"] = "calc.exe",
                ["calc"] = "calc.exe",
                ["task manager"] = "taskmgr.exe",
                ["explorer"] = "explorer.exe",
                ["chrome"] = "chrome.exe",
                ["edge"] = "msedge.exe",
                ["browser"] = "msedge.exe",
                ["settings"] = "ms-settings:"
            };

            if (!targets.TryGetValue(app, out var target))
            {
                AppendLog("Unknown app: " + name);
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
                Speak("Opening " + name);
                AppendLog("Opened " + name);
            }
            catch (Exception ex)
            {
                AppendLog("Failed to open " + name + ": " + ex.Message);
            }
        }

        private void MoveAndClick(string command)
        {
            var parts = command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 3 || !int.TryParse(parts[1], out var x) || !int.TryParse(parts[2], out var y))
            {
                AppendLog("Usage: click <x> <y>");
                return;
            }

            var bounds = Screen.PrimaryScreen?.Bounds ?? Rectangle.Empty;
            if (!bounds.Contains(x, y))
            {
                AppendLog($"Coordinates must be inside the primary screen (0-{bounds.Width - 1}, 0-{bounds.Height - 1}).");
                return;
            }

            PrepareDesktopAction();
            SetCursorPos(x, y);
            SendClick();
            AppendLog($"Clicked at {x}, {y}");
        }

        private void StartRepeatClick(string command)
        {
            var parts = command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 4 ||
                !int.TryParse(parts[1], out var count) ||
                !int.TryParse(parts[2], out var x) ||
                !int.TryParse(parts[3], out var y))
            {
                AppendLog("Usage: repeat <count> <x> <y> [delay-ms]");
                return;
            }

            var delay = parts.Length >= 5 && int.TryParse(parts[4], out var parsedDelay)
                ? Math.Clamp(parsedDelay, 0, 1000)
                : 0;
            count = Math.Clamp(count, 1, 100000);
            if (MessageBox.Show(
                    $"Send up to {count:N0} clicks at ({x}, {y})? This may activate controls rapidly.",
                    "Confirm click macro",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                AppendLog("Click macro cancelled.");
                return;
            }
            _automationStopped = false;
            PrepareDesktopAction();

            Task.Run(async () =>
            {
                SetCursorPos(x, y);
                AppendLog($"Fast macro started: {count} clicks");
                for (var i = 0; i < count && !_automationStopped && !_stopAutomation.IsCancellationRequested; i++)
                {
                    SendClick();
                    if (delay > 0) await Task.Delay(delay);
                }
                AppendLog(_automationStopped ? "Fast macro stopped." : "Fast macro completed.");
            });
        }

        private void SendClick()
        {
            var down = new Input
            {
                Type = 0,
                Mouse = new MouseInput { Flags = 0x0002 }
            };
            var up = new Input
            {
                Type = 0,
                Mouse = new MouseInput { Flags = 0x0004 }
            };
            SendInput(2, [down, up], Marshal.SizeOf<Input>());
        }

        private void TakeScreenshot()
        {
            try
            {
                var bounds = Screen.PrimaryScreen?.Bounds ?? Rectangle.Empty;
                using var bitmap = new Bitmap(bounds.Width, bounds.Height);
                using var graphics = Graphics.FromImage(bitmap);
                graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
                var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                    "Ultron-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png");
                bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png);
                AppendLog("Screenshot saved: " + path);
            }
            catch (Exception ex)
            {
                AppendLog("Screenshot failed: " + ex.Message);
            }
        }

        private void ShowSystemInfo(object? sender, EventArgs e)
        {
            AppendLog($"OS: {Environment.OSVersion}");
            AppendLog($"CPU cores: {Environment.ProcessorCount}");
            AppendLog($"64-bit: {Environment.Is64BitOperatingSystem}");
            AppendLog($"Memory process: {Environment.WorkingSet / 1024 / 1024} MB");
            Speak("System is online.");
        }

        private void ShowRiskManager(object? sender, EventArgs e)
        {
            using var riskManager = new RiskManagerForm();
            riskManager.ShowDialog(this);
        }

        private void ToggleStartup(object? sender, EventArgs e)
        {
            try
            {
                using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
                if (key == null) throw new InvalidOperationException("Startup registry key unavailable.");
                var enabled = key.GetValue("UltronJarvis") != null;
                if (enabled) key.DeleteValue("UltronJarvis", false);
                else key.SetValue("UltronJarvis", $"\"{Application.ExecutablePath}\"");
                if (sender is Button button) button.Text = "STARTUP: " + (enabled ? "OFF" : "ON");
                AppendLog("Startup is " + (enabled ? "disabled" : "enabled"));
            }
            catch (Exception ex)
            {
                AppendLog("Startup setting failed: " + ex.Message);
            }
        }

        private void StopAutomation(object? sender, EventArgs e)
        {
            _automationStopped = true;
            _synthesizer?.SpeakAsyncCancelAll();
            AppendLog("Automation stop requested.");
        }

        private void Speak(string text)
        {
            try
            {
                _synthesizer?.SpeakAsync(text);
            }
            catch
            {
                // Voice synthesis is optional.
            }
        }

        private void AppendLog(string text)
        {
            if (InvokeRequired)
            {
                BeginInvoke(() => AppendLog(text));
                return;
            }

            _log.AppendText($"[{DateTime.Now:HH:mm:ss}] {text}{Environment.NewLine}");
            _log.SelectionStart = _log.TextLength;
            _log.ScrollToCaret();
        }

        private void ShowMainWindow()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }
    }
