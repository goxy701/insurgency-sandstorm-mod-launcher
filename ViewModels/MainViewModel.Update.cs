using System;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Input;
using SandstormModLauncher.Core;
using SandstormModLauncher.Services;
using static SandstormModLauncher.Core.Loc;

namespace SandstormModLauncher.ViewModels
{
    public sealed partial class MainViewModel
    {
        private string lastCheckError;
        private bool updateBusy, updateReady;
        private string updateStatus = "", updatePage;
        private Version readyVersion;

        public ICommand CheckUpdatesCommand { get; private set; }
        public ICommand RestartToUpdateCommand { get; private set; }
        public ICommand OpenUpdatePageCommand { get; private set; }
        public ICommand ToggleOfflineCommand { get; private set; }
        internal Func<UpdateInfo> LookupUpdate { private get; set; } = Updater.Check;

        private void InitUpdateCommands()
        {
            CheckUpdatesCommand = new AsyncCommand(() => CheckForUpdates(notify: true), () => !updateBusy && !launchRunning);
            RestartToUpdateCommand = new RelayCommand(() => App.RestartForUpdate(), () => updateReady && !launchRunning);
            OpenUpdatePageCommand = new RelayCommand(() => Open(updatePage), () => updatePage != null);
            ToggleOfflineCommand = new RelayCommand(() => OfflineMode = !OfflineMode);
        }

        /// <summary>
        /// Offline mode: the launcher never reaches the internet on its own. Mods, maps and rules are read from this PC
        /// either way, so nothing else changes; the version button below it still checks for an update when clicked.
        /// </summary>
        public bool OfflineMode
        {
            get => State.Settings.OfflineMode;
            set
            {
                if (State.Settings.OfflineMode == value) return;
                State.Settings.OfflineMode = value;
                SaveSettingsSoon();
                RaiseMany(nameof(OfflineMode), nameof(OfflineTip), nameof(OfflineModeText));
                CommandManager.InvalidateRequerySuggested();
                if (value) UpdateStatus = T("Offline mode. Nothing is sent or downloaded; click the version to check for an update.");
                else ShowLastUpdateCheck();
            }
        }

        public string OfflineTip => OfflineMode
            ? T("Offline mode is on: the launcher only reads this PC. Click to turn it off.")
            : T("Offline mode: turn off everything the launcher would do on the internet (update checks, SteamCMD and mod.io). Click to turn it on.");

        /// <summary>What a click does: "Go offline" while online, "Go online" while offline.</summary>
        public string OfflineModeText => OfflineMode ? T("Go online") : T("Go offline");

        /// <summary>The version button checks on demand, including in offline mode.</summary>
        public string CheckUpdateTip => updateReady ? UpdateReadyTip
            : Updater.CanInstall ? T("Check for a new launcher version now. It is downloaded and installed for the next start.")
            : T("Check for a new launcher version now. This build reports updates but does not install them.");

        /// <summary>A newer version is in place and starts with the next launcher start.</summary>
        public bool UpdateReady
        {
            get => updateReady;
            private set { if (Set(ref updateReady, value)) { RaiseMany(nameof(CheckUpdateTip)); CommandManager.InvalidateRequerySuggested(); } }
        }
        /// <summary>A newer version exists but this exe does not install it (built from source, or the folder is read-only).</summary>
        public bool UpdateDownloadOnly => updatePage != null && !updateReady;
        public string UpdateStatus { get => updateStatus; private set => Set(ref updateStatus, value); }
        public string UpdateReadyTip => readyVersion == null ? "" : F("v{0} is installed and starts the next time you open the launcher. Click to restart now.", readyVersion.ToString(3));
        public string AutoUpdateHint => Updater.CanInstall
            ? T("Checked once when the launcher opens. Click the version at the bottom left to check again at any time.")
            : T("Built from source: a new release is only reported, never installed. Checked once when the launcher opens.");

        /// <summary>
        /// Called when the window is up, every start (not for command-line tools or test runs): tidies up what an earlier
        /// update left behind and looks for a release once. Nothing is asked again while the launcher stays open, and
        /// offline mode skips this check entirely.
        /// </summary>
        public void StartUpdateChecks()
        {
            if (AppPaths.TestRun) return;
            Updater.CleanUp();
            ShowLastUpdateCheck();
            if (!OfflineMode) _ = CheckForUpdates();
        }

        private void ShowLastUpdateCheck()
        {
            var last = State.Settings.LastUpdateCheckUtc;
            if (last != default) UpdateStatus = F("Last checked {0}.", last.ToLocalTime().ToString("d MMM, HH:mm", CultureInfo.InvariantCulture));
        }

        private async Task CheckForUpdates(bool notify = false)
        {
            if (updateBusy || launchRunning) return;
            updateBusy = true;
            CommandManager.InvalidateRequerySuggested();
            UpdateStatus = T("Checking for updates...");
            if (notify) ShowToast(UpdateStatus);
            try
            {
                var info = await Task.Run(LookupUpdate);
                State.Settings.LastUpdateCheckUtc = DateTime.UtcNow;
                SaveSettingsSoon();
                if (lastCheckError != null) { AppLog.Info("Update check works again"); lastCheckError = null; }
                var have = readyVersion ?? Updater.Current;
                // A release rebuilt under the same version number: compare the exe checksum (only the small sums file).
                bool rebuilt = false;
                if (info.Version == have && readyVersion == null && Updater.CanInstall)
                {
                    rebuilt = await Task.Run(() => Updater.IsRebuilt(info));
                    if (rebuilt) AppLog.Info("Update: " + info.Tag + " was rebuilt; installing the new build");
                }
                if (info.Version <= have && !rebuilt)
                {
                    updatePage = null;
                    Raise(nameof(UpdateDownloadOnly));
                    string installed = "v" + have.ToString(3);
                    UpdateStatus = updateReady
                        ? F("{0} is installed and starts the next time you open the launcher.", installed)
                        : F("Up to date (v{0}). Checked {1}.", have.ToString(3), DateTime.Now.ToString("HH:mm", CultureInfo.InvariantCulture));
                    if (notify) ShowToast(UpdateStatus);
                    return;
                }
                string v = "v" + info.Version.ToString(3);
                string available = F("{0} is available.", v);
                ShowToast(available);
                if (!Updater.CanInstall || string.Equals(info.Tag, State.Settings.SkippedUpdateTag, StringComparison.OrdinalIgnoreCase))
                {
                    SetDownloadOnly(info, available);
                    return;
                }
                var result = await Task.Run(() => Updater.Install(info));
                if (result.Ok)
                {
                    readyVersion = info.Version;
                    updatePage = null;
                    UpdateReady = true;
                    RaiseMany(nameof(UpdateReadyTip), nameof(UpdateDownloadOnly));
                    UpdateStatus = F("{0} is installed and starts the next time you open the launcher.", v);
                    ShowToast(F("Launcher updated to {0}. It is used from the next start.", v));
                    return;
                }
                if (result.SkipRelease) { State.Settings.SkippedUpdateTag = info.Tag; SaveSettingsSoon(); }
                SetDownloadOnly(info, F("{0} is available but could not be installed here ({1}).", v, result.Error));
                ShowToast(available);
            }
            catch (Exception ex)
            {
                // Offline or GitHub unreachable: logged once, then quiet until it works again.
                if (ex.Message != lastCheckError) AppLog.Warn("Update check failed: " + ex.Message);
                lastCheckError = ex.Message;
                UpdateStatus = F("Could not check for updates: {0}", ex.Message);
                if (notify) ShowToast(UpdateStatus);
            }
            finally
            {
                updateBusy = false;
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void SetDownloadOnly(UpdateInfo info, string status)
        {
            updatePage = info.PageUrl ?? "https://github.com/" + Updater.Repo + "/releases/latest";
            UpdateStatus = status;
            Raise(nameof(UpdateDownloadOnly));
        }
    }
}
