using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using SandstormModLauncher.Core;
using SandstormModLauncher.Game;
using SandstormModLauncher.Models;
using SandstormModLauncher.Services;
using static SandstormModLauncher.Core.Loc;

namespace SandstormModLauncher.ViewModels
{
    public sealed partial class MainViewModel
    {
        public ObservableCollection<string> ExtraModFolders { get; } = new ObservableCollection<string>();
        public ICommand SetupF10Command { get; private set; }
        public ICommand ChangeGameDirCommand { get; private set; }
        public ICommand ResetGameDirCommand { get; private set; }
        public ICommand AddModFolderCommand { get; private set; }
        public ICommand RemoveModFolderCommand { get; private set; }
        public ICommand OpenPathCommand { get; private set; }
        public ICommand CreateShortcutCommand { get; private set; }
        public ICommand ClearCacheCommand { get; private set; }
        public ICommand RemoveIniRulesCommand { get; private set; }
        public ICommand RefreshConsoleKeyCommand { get; private set; }
        public ICommand CheckRconCommand { get; private set; }
        public ICommand AddCustomMapCommand { get; private set; }
        public ICommand EditCustomMapCommand { get; private set; }
        public ICommand SaveCustomMapCommand { get; private set; }
        public ICommand DeleteCustomMapCommand { get; private set; }
        public ICommand CancelCustomMapCommand { get; private set; }
        public ICommand ToggleServerOnlyCommand { get; private set; }
        public ICommand ToggleServerSecretsCommand { get; private set; }

        private string consoleKeyStatus = "", consoleKeysText = "";
        private bool consoleKeyOk = true;

        private void InitSettingsCommands()
        {
            SetupF10Command = new RelayCommand(SetupF10);
            ToggleServerOnlyCommand = new RelayCommand(() => ServerOnly = !ServerOnly);
            ToggleServerSecretsCommand = new RelayCommand(() => ServerSecretsHidden = !ServerSecretsHidden);
            ChangeGameDirCommand = new AsyncCommand(ChangeGameDir);
            ResetGameDirCommand = new AsyncCommand(async () => { State.Settings.GameDirOverride = ""; await ReloadEverything(T("Looking for the game...")); }, () => !string.IsNullOrEmpty(State.Settings.GameDirOverride));
            AddModFolderCommand = new AsyncCommand(AddModFolder);
            RemoveModFolderCommand = new AsyncCommand(async p =>
            {
                if (!(p is string f)) return;
                State.Settings.ExtraModFolders.RemoveAll(x => x.Equals(f, StringComparison.OrdinalIgnoreCase));
                ExtraModFolders.Remove(f);
                SaveSettingsSoon();
                await RescanMods(false);
            });
            OpenPathCommand = new RelayCommand(p => OpenKnownPath(p as string));
            CreateShortcutCommand = new RelayCommand(CreateShortcut);
            ClearCacheCommand = new AsyncCommand(ClearCache);
            RemoveIniRulesCommand = new AsyncCommand(RemoveIniRules);
            RefreshConsoleKeyCommand = new RelayCommand(() => { RefreshConsoleKeyStatus(); RefreshKeyBackups(); });
            CheckRconCommand = new AsyncCommand(() => RefreshRconStatus(true));
            RestoreKeyBindingsCommand = new AsyncCommand(RestoreKeyBindings, () => SelectedKeyBackup != null);
            DismissKeyWarningCommand = new RelayCommand(() => { KeyBindings.ClearWarning(); KeyBindingsWarning = null; });
            SaveReportCommand = new AsyncCommand(SaveReport);
            InitShareCommands();
            SetUiScaleCommand = new RelayCommand(p => { if (double.TryParse(p as string, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double s)) UiScale = s; });
            AddCustomMapCommand = new RelayCommand(() => OpenMapEditor(null));
            EditCustomMapCommand = new RelayCommand(p => OpenMapEditor((p as MapItem)?.Custom));
            SaveCustomMapCommand = new RelayCommand(SaveCustomMap, () => !string.IsNullOrWhiteSpace(editMapLevel) && !string.IsNullOrWhiteSpace(editMapScenario));
            DeleteCustomMapCommand = new AsyncCommand(p => DeleteCustomMap((p as MapItem)?.Custom ?? editingMap));
            CancelCustomMapCommand = new RelayCommand(() => MapEditorOpen = false);
            HelpCommand = new AsyncCommand(() => ShowMessage("How it works",
                T("1. PLAY > Map: pick a map and scenario, day or night. The right column (Your match) always shows the whole setup; click a line to change it.\n\n") +
                T("2. PLAY > Squad: presets and the values for your teammates, the enemies and the AI difficulty. A squad preset only changes the bot values.\n\n") +
                T("3. PLAY > Rules: every other match setting of that mode (changed values turn gold), with presets: Styles, the Official rulesets and the official Playlists. A preset takes the previous one's rules and mutators back out before it puts in its own; what you changed by hand stays.\n\n") +
                T("4. PLAY > Mods: tick the mutators you want, in load order. Installed mods lists the mods on your PC. PLAY > Advanced shows exactly what will be sent to the game.\n\n") +
                T("5. The Setup bar at the top keeps your match: Save keeps everything (map, scenario, bots, rules, mutators, Advanced) as a saved setup, and picking a saved setup loads it back.\n\n") +
                T("6. Press the big button (or F5). \"Launch match\" writes your rules to Game.ini, starts the game if needed, waits for the main menu and loads the match through the game's own remote console (RCON, on this PC only); no keys are pressed. The arrow next to it switches to \"Start the server\": the same match on your dedicated server. The Server page installs the server for you and sets it up as one of the official kinds of server.\n\n") +
                T("7. LIVE works during a match: restart rounds, change rules, cheat buttons (clock, bots, god mode) and any console command, all over RCON.\n\n") +
                T("Something wrong? Settings > Something went wrong? You see the whole report first; Send delivers it, or save it on this PC.")));
        }

        public ICommand HelpCommand { get; private set; }

        private IntPtr OwnerHandle => Application.Current?.MainWindow == null ? IntPtr.Zero : new WindowInteropHelper(Application.Current.MainWindow).Handle;

        private void RaiseSettings()
        {
            ExtraModFolders.Clear();
            foreach (var f in State.Settings.ExtraModFolders) ExtraModFolders.Add(f);
            RaiseMany(nameof(GameDir), nameof(GameStore), nameof(GameBuild), nameof(GameFound), nameof(GameDirIsManual), nameof(AutoStartGame), nameof(MinimizeOnLaunch),
                      nameof(SoloGameFlag), nameof(ApplyLiveRules), nameof(OwnRules), nameof(InputMethod), nameof(KeyDelayMs), nameof(RestartPolicy), nameof(LaunchArgs), nameof(StartWith), nameof(StartCommand), nameof(StartWithCommand), nameof(StartWithNote),
                      nameof(StartTimeoutSec), nameof(AutoConsoleKey), nameof(DataDir), nameof(ModioRoot), nameof(UiScale), nameof(UiScaleText));
        }

        // ------------------------------------------------------------------ game install

        public string GameDir => State.Install?.GameDir ?? T("Not found");
        public string GameStore => State.Install?.Store ?? "";
        public string GameBuild => string.IsNullOrEmpty(State.Install?.BuildId) ? "" : F("Build {0}", State.Install.BuildId);
        public bool GameFound => State.Install?.IsValid == true;
        public bool GameDirIsManual => !string.IsNullOrEmpty(State.Settings.GameDirOverride);
        public string DataDir => AppPaths.DataDir;
        public string ModioRoot => GameInstall.ModioRoot;

        private bool serverSecretsHidden = true;

        /// <summary>The Steam server token and the game-stats token are account secrets: hidden until shown.</summary>
        public bool ServerSecretsHidden
        {
            get => serverSecretsHidden;
            set
            {
                if (!Set(ref serverSecretsHidden, value)) return;
                RaiseMany(nameof(ServerSecretsText), nameof(ServerGsltDisplay), nameof(ServerGameStatsTokenDisplay));
            }
        }
        public string ServerSecretsText => ServerSecretsHidden ? T("Show tokens") : T("Hide tokens");
        public string ServerGsltDisplay => ServerSecretsHidden && !string.IsNullOrEmpty(State.Settings.ServerGslt) ? "••••••••••" : "";
        public string ServerGameStatsTokenDisplay => ServerSecretsHidden && !string.IsNullOrEmpty(State.Settings.ServerGameStatsToken) ? "••••••••••" : "";

        /// <summary>This PC only runs the dedicated server: the game is not looked for at startup, and the big button starts the server.</summary>
        public bool ServerOnly
        {
            get => State.Settings.ServerOnly;
            set
            {
                if (State.Settings.ServerOnly == value) return;
                State.Settings.ServerOnly = value;
                SaveSettingsSoon();
                RaiseMany(nameof(ServerOnly), nameof(ServerOnlyText), nameof(ServerOnlyTip));
                if (value) PlayTarget = "Server"; else PlayTarget = "Local";
            }
        }

        /// <summary>What a click does: "Server only" while the game is used, "Full use" while only the server is.</summary>
        public string ServerOnlyText => ServerOnly ? T("Full use") : T("Server only");
        public string ServerOnlyTip => ServerOnly
            ? T("Dedicated server only is on: no game folder is asked for. Click to use the game again.")
            : T("Dedicated server only: no game folder is asked for, and the big button starts the server. Click to turn it on.");

        private async Task ChangeGameDir()
        {
            string dir = FolderPicker.Pick(OwnerHandle, T("Pick the Insurgency: Sandstorm folder (it contains \"Insurgency\" and \"Insurgency.exe\")"), State.Install?.GameDir);
            if (dir == null) return;
            if (!GameInstall.IsGameDir(dir))
            {
                string parent = Directory.GetParent(dir)?.FullName;
                if (parent != null && GameInstall.IsGameDir(parent)) dir = parent;
                else { await ShowMessage("That is not the game folder", "Pick the folder that contains the \"Insurgency\" folder, usually ...\\steamapps\\common\\sandstorm."); return; }
            }
            State.Settings.GameDirOverride = dir;
            await ReloadEverything(T("Reading the game..."));
        }

        private async Task ReloadEverything(string message)
        {
            Loading = true;
            LoadingText = message;
            try
            {
                State.Install = GameInstall.Detect(State.Settings.GameDirOverride);
                await Task.Run(() =>
                {
                    State.Official = GameCatalog.Load(State.Install, AppPaths.CacheDir, t => ui.BeginInvoke(new Action(() => LoadingText = t)));
                    LoadCommands();
                    State.Mods = ModScanner.Scan(State.Install, State.Settings.ExtraModFolders, AppPaths.CacheDir, t => ui.BeginInvoke(new Action(() => LoadingText = t)));
                    State.Rebuild();
                });
                BuildMods();
                RefreshCatalogUi();
                RefreshConsoleKeyStatus();
                SaveSettingsSoon();
            }
            catch (Exception ex) { AppLog.Error("Reload failed", ex); }
            finally
            {
                Loading = false;
                RaiseSettings();
                UpdatePlan();
            }
            ShowToast(State.Install.IsValid ? F("Found {0} mutators and {1} maps", State.AllMutators.Count, State.Maps.Count) : T("The game was not found"));
        }

        private async Task ClearCache()
        {
            try
            {
                foreach (var f in new[] { "official.json", "mods.json" })
                {
                    string p = Path.Combine(AppPaths.CacheDir, f);
                    if (File.Exists(p)) File.Delete(p);
                }
            }
            catch (Exception ex) { AppLog.Warn("Cache clear: " + ex.Message); }
            await ReloadEverything(T("Rebuilding the catalog from the game files..."));
        }

        // ------------------------------------------------------------------ mod folders

        private async Task AddModFolder()
        {
            string dir = FolderPicker.Pick(OwnerHandle, T("Pick a folder with extra mod .pak files"), GameInstall.ModioRoot);
            if (dir == null) return;
            if (State.Settings.ExtraModFolders.Contains(dir, StringComparer.OrdinalIgnoreCase)) return;
            State.Settings.ExtraModFolders.Add(dir);
            ExtraModFolders.Add(dir);
            SaveSettingsSoon();
            await RescanMods(false);
        }

        // ------------------------------------------------------------------ launch behaviour

        private void SetSetting(Action apply, bool replan = false, [System.Runtime.CompilerServices.CallerMemberName] string name = null)
        {
            apply();
            Raise(name);
            SaveSettingsSoon();
            if (replan) UpdatePlan(); else UpdateLaunchButton();
        }

        // ------------------------------------------------------------------ interface size

        public static readonly double[] UiScales = { 0.9, 1.0, 1.1, 1.25, 1.4, 1.5 };
        private static double ClampScale(double s) => double.IsNaN(s) || s <= 0 ? 1.0 : Math.Max(UiScales[0], Math.Min(UiScales[UiScales.Length - 1], s));

        /// <summary>Size of the whole interface. 1 = 100%.</summary>
        public double UiScale
        {
            get => ClampScale(State.Settings.UiScale);
            set
            {
                double s = ClampScale(Math.Round(value, 2));
                if (Math.Abs(s - UiScale) < 0.001) return;
                SetSetting(() => State.Settings.UiScale = s);
                ApplyUiScale(s);
                Raise(nameof(UiScaleText));
            }
        }
        public string UiScaleText => (int)Math.Round(UiScale * 100) + "%";
        public ICommand SetUiScaleCommand { get; private set; }

        /// <summary>One step bigger (+1), smaller (-1) or back to 100% (0).</summary>
        public void StepUiScale(int direction)
        {
            if (direction == 0) { UiScale = 1.0; }
            else if (direction > 0) UiScale = UiScales.FirstOrDefault(v => v > UiScale + 0.001) is double up && up > 0 ? up : UiScale;
            else UiScale = UiScales.LastOrDefault(v => v < UiScale - 0.001) is double down && down > 0 ? down : UiScale;
            ShowToast(F("Text size {0}", UiScaleText));
        }

        /// <summary>Scales the window content and its pop-ups (tooltips, menus, drop-downs) through one shared transform.</summary>
        public static void ApplyUiScale(double s)
        {
            var t = new System.Windows.Media.ScaleTransform(s, s);
            t.Freeze();
            if (Application.Current != null) Application.Current.Resources["UiScaleTransform"] = t;
        }

        public bool AutoStartGame { get => State.Settings.AutoStartGame; set => SetSetting(() => State.Settings.AutoStartGame = value); }
        public bool MinimizeOnLaunch { get => State.Settings.MinimizeOnLaunch; set => SetSetting(() => State.Settings.MinimizeOnLaunch = value); }
        public bool SoloGameFlag { get => State.Settings.SoloGameFlag; set => SetSetting(() => State.Settings.SoloGameFlag = value, true); }
        public bool ApplyLiveRules { get => State.Settings.ApplyLiveRules; set => SetSetting(() => State.Settings.ApplyLiveRules = value, true); }
        /// <summary>Your game uses the rules in your own Game.ini: Play gives only the map, scenario, lighting and mutators.</summary>
        public bool OwnRules { get => State.Settings.OwnRules; set => SetSetting(() => State.Settings.OwnRules = value, true); }
        public string InputMethod { get => State.Settings.InputMethod ?? "Paste"; set => SetSetting(() => State.Settings.InputMethod = value ?? "Paste"); }
        public int KeyDelayMs { get => State.Settings.KeyDelayMs; set => SetSetting(() => State.Settings.KeyDelayMs = Math.Max(30, Math.Min(250, value))); }
        public string RestartPolicy { get => State.Settings.RestartPolicy ?? "Ask"; set => SetSetting(() => State.Settings.RestartPolicy = value ?? "Ask"); }
        public string LaunchArgs { get => State.Settings.LaunchArgs ?? ""; set => SetSetting(() => State.Settings.LaunchArgs = value ?? ""); }
        /// <summary>How the game is started: Store (Steam or Epic), Exe (the game's own exe) or Command (the player's own).</summary>
        public string StartWith
        {
            get => State.Settings.StartWith == "Exe" || State.Settings.StartWith == "Command" ? State.Settings.StartWith : "Store";
            set { SetSetting(() => State.Settings.StartWith = value ?? "Store"); RaiseMany(nameof(StartWithCommand), nameof(StartWithNote)); }
        }
        public bool StartWithCommand => StartWith == "Command";
        public string StartCommand { get => State.Settings.StartCommand ?? ""; set { SetSetting(() => State.Settings.StartCommand = (value ?? "").Trim()); Raise(nameof(StartWithNote)); } }
        public string StartWithNote =>
            StartWith == "Exe" ? T("Runs the game's own exe, without Steam or Epic starting it. Steam still has to be running for online features.")
            : StartWith == "Command" ? (StartCommand.Length == 0 ? T("Type the command. Until then the game starts through Steam or Epic.")
                                        : F("Runs your command (a program, script or shortcut). The launcher's start options go where you write {0}, else at the end.", "{options}"))
            : T("The usual way: Steam or Epic starts the game.");
        public int StartTimeoutSec { get => State.Settings.StartTimeoutSec; set => SetSetting(() => State.Settings.StartTimeoutSec = Math.Max(60, Math.Min(900, value))); }

        // ------------------------------------------------------------------ game connection (RCON)

        private string rconStatus = T("Checking..."), rconState = "Off";
        public string RconStatus { get => rconStatus; set => Set(ref rconStatus, value); }
        /// <summary>Ready (connected), Bad (the game runs but cannot be reached), Off (the game is not running), Busy (checking).</summary>
        public string RconState { get => rconState; set => Set(ref rconState, value); }
        public string RconAddress => RconSetup.Address + ":" + State.Settings.RconPort;
        public bool AllowConsoleTyping { get => State.Settings.AllowConsoleTyping; set => SetSetting(() => State.Settings.AllowConsoleTyping = value); }

        private bool checkingRcon;

        /// <summary>Checks whether the game answers over RCON and says so on the Settings page.</summary>
        public async Task RefreshRconStatus(bool announce = false)
        {
            if (checkingRcon || Rcon == null) return;
            checkingRcon = true;
            try
            {
                Raise(nameof(RconAddress));
                if (!GameProcessRunning)
                {
                    bool set = !AppPaths.TestRun && await Task.Run(() => RconSetup.GameIniHasIt(State.Settings));
                    RconState = "Off";
                    RconStatus = set
                        ? T("The game is not running. It opens its RCON connection when it starts (set up in Game.ini), however you start it.")
                        : T("The game is not running. RCON is set up the next time the launcher starts the game.");
                }
                else
                {
                    RconState = "Busy";
                    RconStatus = T("Checking the connection...");
                    string problem = await Task.Run(() => Rcon.Probe());
                    RconState = problem == null ? "Ready" : "Bad";
                    RconStatus = problem == null
                        ? T("Connected. Maps, rules and console commands (cheats too) go straight to the game; nothing is typed and the game can stay in the background.")
                        : F("The game does not answer on RCON ({0}). It was probably started before the launcher set it up: close it and launch from here once.", problem);
                }
                if (announce) ShowToast(RconState == "Ready" ? "Connected to the game" : RconState == "Bad" ? "The game does not answer on RCON" : "The game is not running");
            }
            finally { checkingRcon = false; }
        }

        // ------------------------------------------------------------------ console key

        public string ConsoleKeyStatus { get => consoleKeyStatus; set => Set(ref consoleKeyStatus, value); }
        public string ConsoleKeysText { get => consoleKeysText; set => Set(ref consoleKeysText, value); }
        public bool ConsoleKeyOk { get => consoleKeyOk; set => Set(ref consoleKeyOk, value); }

        public bool AutoConsoleKey
        {
            get => State.Settings.AutoConsoleKey;
            set { SetSetting(() => State.Settings.AutoConsoleKey = value); RefreshConsoleKeyStatus(); }
        }

        private bool GameProcessRunning => Monitor?.IsRunning == true || System.Diagnostics.Process.GetProcessesByName(GameInstall.ClientProcess).Length > 0;

        private void RefreshConsoleKeyStatus()
        {
            try
            {
                bool running = GameProcessRunning;
                // With the game closed the extra key can be written safely (the game rewrites Input.ini when it exits).
                if (State.Settings.AutoConsoleKey && !running && State.Official != null)
                    ConsoleBridge.EnsureLayoutFreeKey(State.Official, State.Settings, false);
                var keys = ConsoleBridge.ConfiguredKeys(State.Official);
                IntPtr window = Monitor?.Window ?? IntPtr.Zero;
                var input = new GameInput(window);
                string layout = ConsoleBridge.LayoutName(window != IntPtr.Zero ? input.KeyboardLayout : Native.GetKeyboardLayout(0));
                string fn = keys.FirstOrDefault(ConsoleBridge.IsFunctionKey);
                bool pending = fn != null && running && Monitor?.ProcessStartUtc != null && State.Settings.ConsoleKeyAddedUtc > Monitor.ProcessStartUtc.Value;
                bool layoutKey = keys.Any(k => !ConsoleBridge.IsFunctionKey(k) && input.VirtualKeyFor(k) != 0);
                ConsoleKeysText = keys.Count == 0 ? "none" : string.Join(", ", keys.Select(ConsoleBridge.PrettyKey));
                if (fn != null && !pending)
                {
                    ConsoleKeyOk = true;
                    ConsoleKeyStatus = F("Ready. The launcher opens the console with {0}, which works on every keyboard layout.", fn);
                }
                else if (fn != null)
                {
                    ConsoleKeyOk = layoutKey;
                    ConsoleKeyStatus = layoutKey
                        ? F("Ready with ` for now. {0} takes over after the game restarts, so any keyboard layout works.", fn)
                        : F("{0} is set up but only works after the game restarts. Until then switch the keyboard to English (Win+Space), or close the game and launch from here.", fn);
                }
                else if (layoutKey)
                {
                    ConsoleKeyOk = true;
                    ConsoleKeyStatus = F("Ready with ` ({0} keyboard).", layout) + " " + (State.Settings.AutoConsoleKey
                        ? T("F10 is added the next time the game is closed, so other keyboard layouts work too.")
                        : T("Turn on the switch below so other keyboard layouts work too."));
                }
                else
                {
                    ConsoleKeyOk = false;
                    ConsoleKeyStatus = F("The {0} keyboard layout has no ` key, which the game uses for its console.", layout) + " " + (State.Settings.AutoConsoleKey
                        ? T("Close the game and launch from here: the launcher adds F10 first, which works on every layout. Or switch the keyboard to English (Win+Space).")
                        : T("Turn on the switch below, or switch the keyboard to English (Win+Space)."));
                }
            }
            catch (Exception ex)
            {
                ConsoleKeyOk = false;
                ConsoleKeyStatus = F("Could not read Input.ini: {0}", ex.Message);
                AppLog.Warn("Console key status: " + ex.Message);
            }
        }

        private void SetupF10()
        {
            if (GameProcessRunning)
            {
                // Writing now would be lost: the game rewrites Input.ini when it exits.
                if (!State.Settings.AutoConsoleKey) AutoConsoleKey = true;
                ShowToast("F10 is added as soon as the game is closed");
                return;
            }
            string key = ConsoleBridge.EnsureLayoutFreeKey(State.Official, State.Settings, false);
            SaveSettingsSoon();
            ShowToast(key != null ? F("{0} is set up as a console key", key) : T("Could not add a console key. See the launcher log."));
            RefreshConsoleKeyStatus();
        }

        // ------------------------------------------------------------------ key bindings safety copies

        public ObservableCollection<KeyBindingsBackup> KeyBindingBackups { get; } = new ObservableCollection<KeyBindingsBackup>();
        private KeyBindingsBackup selectedKeyBackup;
        private string keyBindingsWarning;
        public KeyBindingsBackup SelectedKeyBackup { get => selectedKeyBackup; set => Set(ref selectedKeyBackup, value); }
        public string KeyBindingsWarning { get => keyBindingsWarning; set => Set(ref keyBindingsWarning, value); }
        public ICommand RestoreKeyBindingsCommand { get; private set; }
        public ICommand DismissKeyWarningCommand { get; private set; }

        private void RefreshKeyBackups()
        {
            var keep = selectedKeyBackup?.Path;
            KeyBindingBackups.Clear();
            foreach (var b in KeyBindings.List()) KeyBindingBackups.Add(b);
            SelectedKeyBackup = KeyBindingBackups.FirstOrDefault(b => b.Path == keep) ?? KeyBindingBackups.FirstOrDefault();
            KeyBindingsWarning = KeyBindings.DropWarning;
        }

        private async Task RestoreKeyBindings()
        {
            var b = SelectedKeyBackup;
            if (b == null) return;
            if (GameProcessRunning) { await ShowMessage("Close the game first", "The game rewrites its key bindings while it runs, so close it and then restore."); return; }
            if (await Ask("Restore key bindings?", F("Put back your game key bindings from {0}? The current ones are copied first, so this can be undone.", b.Label), "Restore") != "Restore") return;
            string error = KeyBindings.Restore(b);
            RefreshKeyBackups();
            if (error != null) await ShowMessage("Could not restore", error);
            else ShowToast("Key bindings restored. They apply the next time the game starts.");
        }

        // ------------------------------------------------------------------ problem reports

        private string reportNote = "";
        public string ReportNote { get => reportNote; set => Set(ref reportNote, value ?? ""); }
        public ICommand SaveReportCommand { get; private set; }

        private async Task SaveReport()
        {
            string note = ReportNote;
            ShowToast("Saving a problem report...");
            string dir = await Task.Run(() => DebugReport.Write("manual", note, State, Monitor));
            if (dir == null) { ShowToast("Could not save the report. See the launcher log."); return; }
            ReportNote = "";
            ShowToast(F("Report saved: {0}", Path.GetFileName(dir)));
        }

        // Report on GitHub: the player sees exactly what would be posted, then the browser opens the issue form
        // with the short report filled in and the full one on the clipboard. Nothing is sent until they press Submit there.
        private bool shareOpen;
        private string shareNote = "", shareShort = "", shareFull = "";
        public bool ShareReportOpen { get => shareOpen; set => Set(ref shareOpen, value); }
        public string ShareReportText { get => shareFull; private set => Set(ref shareFull, value ?? ""); }
        public ICommand PrepareShareCommand { get; private set; }
        public ICommand SendShareCommand { get; private set; }
        public ICommand CancelShareCommand { get; private set; }
        public ICommand ReportLaunchProblemCommand { get; private set; }

        private void InitShareCommands()
        {
            PrepareShareCommand = new AsyncCommand(PrepareShare);
            SendShareCommand = new RelayCommand(SendShare, () => shareOpen);
            SendReportCommand = new AsyncCommand(SendReport, () => shareOpen && !sendingReport && !OfflineMode);
            CancelShareCommand = new RelayCommand(() => ShareReportOpen = false);
            ReportLaunchProblemCommand = new AsyncCommand(async () =>
            {
                ReportNote = F("Launch failed: {0}", LaunchResult ?? "");
                LaunchOverlayOpen = false;
                Page = "Settings";
                await PrepareShare();
            });
        }

        private async Task PrepareShare()
        {
            string note = ReportNote;
            string s = null, f = null;
            await Task.Run(() =>
            {
                DebugReport.Write("github", note, State, Monitor);   // the same moment, kept on this PC as well
                DebugReport.BuildPublic(note, State, Monitor, out s, out f);
            });
            shareNote = note;
            shareShort = s;
            ShareReportText = f;
            ShareReportOpen = true;
        }

        /// <summary>Sends the report the player just read to the developer's report inbox (no account needed). Only on their click.</summary>
        private async Task SendReport()
        {
            if (!shareOpen || sendingReport) return;
            sendingReport = true;
            CommandManager.InvalidateRequerySuggested();
            try
            {
                string note = shareNote, s = shareShort, f = shareFull;
                string id = await Task.Run(() => DebugReport.Send(note, s, f));
                ShareReportOpen = false;
                ReportNote = "";
                ShowToast(F("Report sent (id {0}). Thank you!", id));
            }
            catch (DebugReport.NoInboxException)
            {
                ShowToast("Sending reports directly is not set up yet, so the GitHub form opens instead.");
                SendShare();
            }
            catch (Exception ex)
            {
                AppLog.Warn("Report not sent: " + ex.Message);
                ShowToast(F("The report could not be sent ({0}). It is saved on this PC; you can also post it on GitHub.", ex.Message));
            }
            finally
            {
                sendingReport = false;
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private bool sendingReport;
        public ICommand SendReportCommand { get; private set; }

        private void SendShare()
        {
            try { Clipboard.SetDataObject(shareFull, true); }
            catch (Exception ex)
            {
                AppLog.Warn("Clipboard: " + ex.Message);
                ShowToast(F("Could not copy: {0}", ex.Message));
                return;
            }
            try
            {
                var url = DebugReport.IssueUrl(shareNote, shareShort);
                using (Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })) { }
            }
            catch (Exception ex)
            {
                AppLog.Warn("Could not open GitHub issue form: " + ex.GetType().Name);
                ShowToast(T("Could not open GitHub. The full report is on the clipboard."));
                return;
            }
            AppLog.Info("Problem report opened as a GitHub issue form (" + shareShort.Length + " + " + shareFull.Length + " chars)");
            ShareReportOpen = false;
            ReportNote = "";
            ShowToast("Your browser shows the filled-in form. The full report is on the clipboard: paste it into \"Full report\", then press Submit.");
        }

        // ------------------------------------------------------------------ tools

        private void OpenKnownPath(string what)
        {
            switch (what)
            {
                case "Data": Open(AppPaths.DataDir); break;
                case "Logs": Open(Path.Combine(AppPaths.DataDir, "logs")); break;
                case "Reports": Directory.CreateDirectory(DebugReport.ReportsDir); Open(DebugReport.ReportsDir); break;
                case "Backups": Directory.CreateDirectory(Path.Combine(AppPaths.DataDir, "backups")); Open(Path.Combine(AppPaths.DataDir, "backups")); break;
                case "Config": Open(GameInstall.ConfigDir); break;
                case "GameIni": if (File.Exists(GameInstall.GameIniPath)) Open(GameInstall.GameIniPath); else Open(GameInstall.ConfigDir); break;
                case "InputIni": if (File.Exists(GameInstall.InputIniPath)) Open(GameInstall.InputIniPath); else Open(GameInstall.ConfigDir); break;
                case "GameLogs": Open(Path.GetDirectoryName(GameInstall.LogPath)); break;
                case "Game": Open(State.Install?.GameDir); break;
                case "Modio": Open(GameInstall.ModioRoot); break;
                default: Open(what); break;
            }
        }

        private void CreateShortcut()
        {
            try
            {
                string exe = Assembly.GetExecutingAssembly().Location;
                string link = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Sandstorm Local, Server & Mod Manager.lnk");
                var shellType = Type.GetTypeFromProgID("WScript.Shell");
                object shell = Activator.CreateInstance(shellType);
                object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { link });
                var t = shortcut.GetType();
                t.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { exe });
                t.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { Path.GetDirectoryName(exe) });
                t.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { exe + ",0" });
                t.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { T("Launcher for Insurgency: Sandstorm") });
                t.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
                ShowToast("Desktop shortcut created");
            }
            catch (Exception ex) { ShowToast(F("Could not create the shortcut: {0}", ex.Message)); }
        }

        private async Task RemoveIniRules()
        {
            if (GameProcessRunning) { await ShowMessage("Close the game first", "The game rewrites Game.ini while it runs, so close it and then remove the rules."); return; }
            if (await Ask("Remove launcher rules?", State.Settings.OwnRules
                    ? "Your game uses the rules in your Game.ini, so this removes your own rules too: every match rule in Game.ini, the ones you wrote yourself included. Other lines are kept, and a backup is made first. The game uses its default rules from the next start."
                    : "Remove every match rule from Game.ini? Other lines are kept, and a backup is made first. The game uses its default rules from the next start.", "Remove") != "Remove") return;
            try
            {
                string path = GameInstall.GameIniPath;
                string text = UeIni.ReadText(path);
                var earlier = new HashSet<string>(State.Settings.ManagedIniKeys ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
                string stripped = UeIni.MergeSections(text, new List<UeIni.Section>(), (s, k) => LaunchPlanner.IsManagedIniKey(State.Rules, s, k) || earlier.Contains(s + "\n" + k));
                if (stripped.Replace("\r\n", "\n").Trim() == text.Replace("\r\n", "\n").Trim()) { ShowToast("Game.ini has no launcher rules"); return; }
                State.Settings.ManagedIniKeys = new List<string>();
                ConsoleBridge.BackupFile(path);
                UeIni.WriteText(path, stripped);
                State.Settings.LastWrittenRulesHash = LaunchPlanner.RestartKeyFor(new Profile(), State.Rules);
                State.Settings.LastRulesWriteUtc = DateTime.UtcNow;
                SaveSettingsSoon();
                UpdatePlan();   // with your own Game.ini rules the plan reads the file (bots and AI teammates)
                ShowToast("Launcher rules removed from Game.ini");
            }
            catch (Exception ex) { await ShowMessage("Could not update Game.ini", ex.Message); }
        }

        // ------------------------------------------------------------------ custom map entries

        private CustomMapEntry editingMap;
        private bool mapEditorOpen;
        private string editMapLabel = "", editMapLevel = "", editMapScenario = "", editMapMode = "";
        public bool MapEditorOpen { get => mapEditorOpen; set => Set(ref mapEditorOpen, value); }
        public bool MapEditorIsNew => editingMap == null;
        public string EditMapLabel { get => editMapLabel; set => Set(ref editMapLabel, value ?? ""); }
        public string EditMapLevel { get => editMapLevel; set => Set(ref editMapLevel, value ?? ""); }
        public string EditMapScenario { get => editMapScenario; set => Set(ref editMapScenario, value ?? ""); }
        public string EditMapMode { get => editMapMode; set => Set(ref editMapMode, value ?? ""); }
        public List<string> EditMapModeChoices => new[] { "" }.Concat(State.Rules?.Modes.Select(m => m.Cls) ?? Enumerable.Empty<string>()).ToList();

        private void OpenMapEditor(CustomMapEntry entry)
        {
            editingMap = entry;
            EditMapLabel = entry?.Label ?? "";
            EditMapLevel = entry?.Level ?? "";
            EditMapScenario = entry?.Scenario ?? "";
            EditMapMode = entry?.GameModeClass ?? "";
            RaiseMany(nameof(MapEditorIsNew), nameof(EditMapModeChoices));
            MapEditorOpen = true;
        }

        private void SaveCustomMap()
        {
            string level = editMapLevel.Trim(), scenario = editMapScenario.Trim();
            if (level.Length == 0 || scenario.Length == 0) return;
            if (!GameCatalog.SafeId(level) || !GameCatalog.SafeId(scenario))
            {
                ShowToast("The level and scenario can only have letters, digits and _ - . /");
                return;
            }
            var entry = editingMap ?? new CustomMapEntry();
            entry.Label = string.IsNullOrWhiteSpace(editMapLabel) ? level.Substring(level.LastIndexOf('/') + 1) : editMapLabel.Trim();
            entry.Level = level;
            entry.Scenario = scenario;
            entry.GameModeClass = string.IsNullOrWhiteSpace(editMapMode) ? GuessModeClass(scenario) : editMapMode.Trim();
            if (editingMap == null) State.Settings.CustomMaps.Add(entry);
            SaveSettingsSoon();
            MapEditorOpen = false;
            RefreshCatalogUi();
            var tile = Maps.FirstOrDefault(m => m.Custom?.Id == entry.Id);
            if (tile != null) SelectedMap = tile;
            ShowToast(F("Custom map \"{0}\" saved", entry.Label));
        }

        private string GuessModeClass(string scenario)
        {
            string s = scenario.ToLowerInvariant();
            foreach (var m in State.Rules.Modes.OrderByDescending(m => m.Alias.Length))
                if (!string.IsNullOrEmpty(m.Alias) && s.Contains("_" + m.Alias.ToLowerInvariant())) return m.Cls;
            if (s.Contains("checkpoint")) return "INSCheckpointGameMode";
            if (s.Contains("push")) return "INSPushGameMode";
            if (s.Contains("firefight")) return "INSFirefightGameMode";
            if (s.Contains("skirmish")) return "INSSkirmishGameMode";
            return "";
        }

        private async Task DeleteCustomMap(CustomMapEntry entry)
        {
            if (entry == null) return;
            if (await Ask("Delete custom map", F("Delete the custom map entry \"{0}\"?", entry.Label), "Delete") != "Delete") return;
            State.Settings.CustomMaps.Remove(entry);
            if (Profile.CustomMapId == entry.Id) Profile.CustomMapId = null;
            SaveSettingsSoon();
            MapEditorOpen = false;
            RefreshCatalogUi();
        }
    }
}
