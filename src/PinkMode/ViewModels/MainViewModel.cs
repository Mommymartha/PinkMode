using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media;
using PinkMode.Helpers;
using PinkMode.Models;
using PinkMode.Services;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;

namespace PinkMode.ViewModels
{
    public class MainViewModel : ObservableObject
    {
        private readonly DirectoryService _directories;
        private readonly ILogger _logger;
        private readonly ConfigService _configService;
        private readonly IRainmeterService _rainmeter;
        private readonly IWallpaperEngineService _wallpaperEngine;
        private readonly ISystemAppearanceService _appearance;
        private readonly IStartupService _startupService;
        private readonly BackupService _backupService;
        private readonly SwitchingEngine _switchingEngine;
        private readonly PinkPrincessStudioService _studioService;
        private readonly MediaBridgeService _mediaBridge;
        private readonly ShortcutIconThemeService _shortcutIconService;
        private readonly System.Windows.Threading.DispatcherTimer _mediaTimer;

        private bool _rainmeterAutoStart;
        private string _newTodoTaskText = string.Empty;
        private string _hwInfoStatusText = "Checking HWiNFO64...";
        private string _hwInfoGuidanceText = string.Empty;
        private bool _hwInfoLive;
        private string _pinkIconsFolderInput = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "OneDrive", "Pictures", "Pink Icons");
        private string _liveMediaStatusText = "No active media session";

        private AppConfig _config;
        private AppState _state;

        private string _activeTab = "Dashboard";
        private bool _isBusy;
        private string _busyMessage = string.Empty;
        private string _toastMessage = string.Empty;
        private bool _toastIsError;
        private bool _hasToast;
        private bool _hasPendingTransaction;
        private string _pendingTransactionText = string.Empty;
        private string _rainmeterStatusTitle = "Checking...";
        private string _rainmeterStatusDetail = string.Empty;
        private bool _isRainmeterRunning;
        private bool _isWallpaperEngineRunning;
        private string _backupStatusTitle = "Ready";
        private string _backupStatusDetail = string.Empty;
        private string _lastSwitchTitle = "No switches yet";
        private string _lastSwitchDetail = "Ready for your first switch";
        private string _snapshotName = string.Empty;
        private string _snapshotNotes = string.Empty;
        private string _logFilter = "All";
        private BackupManifest _selectedBackup;
        private bool _showSwitchPanel;
        private string _switchPanelTitle = string.Empty;
        private string _switchPanelSummary = string.Empty;
        private bool _switchPanelComplete;
        private bool _switchPanelSuccess;
        private string _newIconDirectoryInput = string.Empty;

        public ObservableCollection<SwitchStepResult> CurrentSwitchSteps { get; } = new ObservableCollection<SwitchStepResult>();
        public ObservableCollection<RainmeterSkinInfo> DetectedSkins { get; } = new ObservableCollection<RainmeterSkinInfo>();
        public ObservableCollection<DesktopShortcutItem> DesktopShortcuts { get; } = new ObservableCollection<DesktopShortcutItem>();
        public ObservableCollection<string> CustomIconDirectories { get; } = new ObservableCollection<string>();
        public ObservableCollection<BackupManifest> Backups { get; } = new ObservableCollection<BackupManifest>();
        public ObservableCollection<FeatureLimitationItem> Limitations { get; } = new ObservableCollection<FeatureLimitationItem>();
        public ObservableCollection<LogEntry> FilteredLogs { get; } = new ObservableCollection<LogEntry>();
        public ObservableCollection<AccentPreset> AccentPresets { get; } = new ObservableCollection<AccentPreset>();
        public ObservableCollection<PinkThemePreset> StudioThemes { get; } = new ObservableCollection<PinkThemePreset>();
        public ObservableCollection<StudioWidgetItem> StudioWidgets { get; } = new ObservableCollection<StudioWidgetItem>();
        public ObservableCollection<TodoTaskItem> StudioTasks { get; } = new ObservableCollection<TodoTaskItem>();

        public bool RainmeterAutoStart
        {
            get { return _rainmeterAutoStart; }
            set { SetProperty(ref _rainmeterAutoStart, value); }
        }

        public string NewTodoTaskText
        {
            get { return _newTodoTaskText; }
            set { SetProperty(ref _newTodoTaskText, value); }
        }

        public string HwInfoStatusText
        {
            get { return _hwInfoStatusText; }
            set { SetProperty(ref _hwInfoStatusText, value); }
        }

        public string HwInfoGuidanceText
        {
            get { return _hwInfoGuidanceText; }
            set { SetProperty(ref _hwInfoGuidanceText, value); }
        }

        public bool HwInfoLive
        {
            get { return _hwInfoLive; }
            set { SetProperty(ref _hwInfoLive, value); }
        }

        public string PinkIconsFolderInput
        {
            get { return _pinkIconsFolderInput; }
            set { SetProperty(ref _pinkIconsFolderInput, value); }
        }

        public string LiveMediaStatusText
        {
            get { return _liveMediaStatusText; }
            set { SetProperty(ref _liveMediaStatusText, value); }
        }

        public AppConfig Config
        {
            get { return _config; }
            set { SetProperty(ref _config, value); }
        }

        public AppState State
        {
            get { return _state; }
            set { SetProperty(ref _state, value); }
        }

        public string ActiveTab
        {
            get { return _activeTab; }
            set
            {
                if (SetProperty(ref _activeTab, value))
                {
                    if (value == "Recovery") RefreshBackups();
                    if (value == "Logs") RefreshFilteredLogs();
                }
            }
        }

        public bool IsBusy
        {
            get { return _isBusy; }
            set { SetProperty(ref _isBusy, value); }
        }

        public string BusyMessage
        {
            get { return _busyMessage; }
            set { SetProperty(ref _busyMessage, value); }
        }

        public string ToastMessage
        {
            get { return _toastMessage; }
            set { SetProperty(ref _toastMessage, value); }
        }

        public bool ToastIsError
        {
            get { return _toastIsError; }
            set { SetProperty(ref _toastIsError, value); }
        }

        public bool HasToast
        {
            get { return _hasToast; }
            set { SetProperty(ref _hasToast, value); }
        }

        public bool HasPendingTransaction
        {
            get { return _hasPendingTransaction; }
            set { SetProperty(ref _hasPendingTransaction, value); }
        }

        public string PendingTransactionText
        {
            get { return _pendingTransactionText; }
            set { SetProperty(ref _pendingTransactionText, value); }
        }

        public string ActiveModeDisplay
        {
            get
            {
                switch (_state.CurrentMode)
                {
                    case DesktopMode.Pink: return "PINK MODE";
                    case DesktopMode.Work: return "WORK MODE";
                    case DesktopMode.Original: return "ORIGINAL WINDOWS";
                    default: return "NOT SET YET";
                }
            }
        }

        public string ActiveModeSubtitle
        {
            get
            {
                switch (_state.CurrentMode)
                {
                    case DesktopMode.Pink: return "Your luxury pink aesthetic is active.";
                    case DesktopMode.Work: return "Clean, discreet professional desktop is active.";
                    case DesktopMode.Original: return "Baseline Windows appearance restored.";
                    default: return "Select Pink Mode or Work Mode to capture a baseline and switch.";
                }
            }
        }

        public bool IsPinkActive { get { return _state.CurrentMode == DesktopMode.Pink; } }
        public bool IsWorkActive { get { return _state.CurrentMode == DesktopMode.Work; } }

        public string RainmeterStatusTitle
        {
            get { return _rainmeterStatusTitle; }
            set { SetProperty(ref _rainmeterStatusTitle, value); }
        }

        public string RainmeterStatusDetail
        {
            get { return _rainmeterStatusDetail; }
            set { SetProperty(ref _rainmeterStatusDetail, value); }
        }

        public bool IsRainmeterRunning
        {
            get { return _isRainmeterRunning; }
            set { SetProperty(ref _isRainmeterRunning, value); }
        }

        public bool IsWallpaperEngineRunning
        {
            get { return _isWallpaperEngineRunning; }
            set { SetProperty(ref _isWallpaperEngineRunning, value); }
        }

        public string BackupStatusTitle
        {
            get { return _backupStatusTitle; }
            set { SetProperty(ref _backupStatusTitle, value); }
        }

        public string BackupStatusDetail
        {
            get { return _backupStatusDetail; }
            set { SetProperty(ref _backupStatusDetail, value); }
        }

        public string LastSwitchTitle
        {
            get { return _lastSwitchTitle; }
            set { SetProperty(ref _lastSwitchTitle, value); }
        }

        public string LastSwitchDetail
        {
            get { return _lastSwitchDetail; }
            set { SetProperty(ref _lastSwitchDetail, value); }
        }

        public string SnapshotName
        {
            get { return _snapshotName; }
            set { SetProperty(ref _snapshotName, value); }
        }

        public string SnapshotNotes
        {
            get { return _snapshotNotes; }
            set { SetProperty(ref _snapshotNotes, value); }
        }

        public string LogFilter
        {
            get { return _logFilter; }
            set
            {
                if (SetProperty(ref _logFilter, value))
                {
                    RefreshFilteredLogs();
                }
            }
        }

        public BackupManifest SelectedBackup
        {
            get { return _selectedBackup; }
            set { SetProperty(ref _selectedBackup, value); }
        }

        public bool ShowSwitchPanel
        {
            get { return _showSwitchPanel; }
            set { SetProperty(ref _showSwitchPanel, value); }
        }

        public string SwitchPanelTitle
        {
            get { return _switchPanelTitle; }
            set { SetProperty(ref _switchPanelTitle, value); }
        }

        public string SwitchPanelSummary
        {
            get { return _switchPanelSummary; }
            set { SetProperty(ref _switchPanelSummary, value); }
        }

        public bool SwitchPanelComplete
        {
            get { return _switchPanelComplete; }
            set { SetProperty(ref _switchPanelComplete, value); }
        }

        public bool SwitchPanelSuccess
        {
            get { return _switchPanelSuccess; }
            set { SetProperty(ref _switchPanelSuccess, value); }
        }

        public string NewIconDirectoryInput
        {
            get { return _newIconDirectoryInput; }
            set { SetProperty(ref _newIconDirectoryInput, value); }
        }

        public string BackupRootPath { get { return _directories.RootDirectory; } }
        public string LogFilePath { get { return _logger.CurrentLogFilePath; } }
        public string AppVersion { get { return "1.0.0"; } }

        public Array RainmeterStrategies { get { return Enum.GetValues(typeof(RainmeterSwitchStrategy)); } }
        public Array StartupRestoreModes { get { return Enum.GetValues(typeof(StartupRestoreMode)); } }

        // Commands
        public ICommand NavigateCommand { get; }
        public ICommand ActivatePinkCommand { get; }
        public ICommand ActivateWorkCommand { get; }
        public ICommand DismissSwitchPanelCommand { get; }
        public ICommand DismissToastCommand { get; }
        public ICommand RefreshAllCommand { get; }
        public ICommand SaveSettingsCommand { get; }
        public ICommand DetectRainmeterCommand { get; }
        public ICommand BrowsePinkWallpaperCommand { get; }
        public ICommand UseDefaultPinkWallpaperCommand { get; }
        public ICommand UseDefaultPinkIconsCommand { get; }
        public ICommand BrowseWorkWallpaperCommand { get; }
        public ICommand GenerateWorkWallpaperCommand { get; }
        public ICommand BrowseRainmeterExeCommand { get; }
        public ICommand BrowseRainmeterIniCommand { get; }
        public ICommand BrowseRainmeterSkinsCommand { get; }
        public ICommand BrowseBackupDirectoryCommand { get; }
        public ICommand AddIconDirectoryCommand { get; }
        public ICommand RemoveIconDirectoryCommand { get; }
        public ICommand BrowseThisPcIconCommand { get; }
        public ICommand BrowseRecycleEmptyIconCommand { get; }
        public ICommand BrowseRecycleFullIconCommand { get; }
        public ICommand RefreshShortcutsCommand { get; }
        public ICommand SelectAccentCommand { get; }
        public ICommand OpenBackupFolderCommand { get; }
        public ICommand OpenLogsFolderCommand { get; }
        public ICommand CreateSnapshotCommand { get; }
        public ICommand ValidateSelectedBackupCommand { get; }
        public ICommand RestoreSelectedBackupCommand { get; }
        public ICommand RestorePreviousCommand { get; }
        public ICommand RestorePinkBackupCommand { get; }
        public ICommand RestoreWorkBackupCommand { get; }
        public ICommand RestoreOriginalCommand { get; }
        public ICommand RollbackPendingCommand { get; }
        public ICommand DismissPendingCommand { get; }
        public ICommand SetLogFilterCommand { get; }
        public ICommand ApplyStudioThemeCommand { get; }
        public ICommand ArrangeStudioWidgetsCommand { get; }
        public ICommand ToggleStudioWidgetCommand { get; }
        public ICommand DisableIllustroCommand { get; }
        public ICommand RollbackCherryLuxuryCommand { get; }
        public ICommand ApplyRainmeterAutoStartCommand { get; }
        public ICommand AddStudioTaskCommand { get; }
        public ICommand DeleteStudioTaskCommand { get; }
        public ICommand ReloadStudioTasksCommand { get; }
        public ICommand ClearCompletedTasksCommand { get; }
        public ICommand SaveStudioTasksCommand { get; }
        public ICommand RefreshHwInfoCommand { get; }
        public ICommand ApplyMatchingShortcutIconsCommand { get; }
        public ICommand RestoreShortcutIconsCommand { get; }

        public MainViewModel(bool isStartupLaunch = false)
        {
            string defaultRoot = AppConfig.DefaultBackupRoot();
            _directories = new DirectoryService(defaultRoot);
            _logger = new LoggerService(_directories.LogsDirectory);
            _configService = new ConfigService(_directories, _logger);
            _config = _configService.LoadConfig();

            // Extract bundled default Pink Mode wallpaper & 16 coordinated pink icons (never overwrites user files!)
            try
            {
                if (DefaultAssetsExtractor.ApplyDefaultPinkSettingsIfUnset(_config, _directories))
                {
                    _configService.SaveConfig(_config);
                }
                string defaultsIconsDir = Path.Combine(_directories.IconsDirectory, "Defaults");
                if (string.IsNullOrWhiteSpace(_pinkIconsFolderInput) || !Directory.Exists(_pinkIconsFolderInput))
                {
                    _pinkIconsFolderInput = defaultsIconsDir;
                }
            }
            catch (Exception ex)
            {
                _logger.Warn("Defaults", "Could not extract bundled default assets: " + ex.Message);
            }

            // Support custom backup root if saved in config
            if (!string.IsNullOrWhiteSpace(_config.BackupRootDirectory) &&
                !string.Equals(Path.GetFullPath(_config.BackupRootDirectory), Path.GetFullPath(defaultRoot), StringComparison.OrdinalIgnoreCase) &&
                PathValidator.IsSafeUserDataRoot(_config.BackupRootDirectory))
            {
                _directories.UpdateRoot(_config.BackupRootDirectory);
                _configService = new ConfigService(_directories, _logger);
            }

            _state = _configService.LoadState();
            _rainmeter = new RainmeterService(_logger);
            _wallpaperEngine = new WallpaperEngineService(_logger);
            _appearance = new SystemAppearanceService(_logger, _rainmeter);
            _startupService = new StartupService(_logger);
            _backupService = new BackupService(_directories, _appearance, _logger);
            _switchingEngine = new SwitchingEngine(_directories, _configService, _backupService, _appearance, _rainmeter, _wallpaperEngine, _logger);
            _studioService = new PinkPrincessStudioService(_logger, _rainmeter);
            _mediaBridge = new MediaBridgeService(_logger);
            _shortcutIconService = new ShortcutIconThemeService(_directories, _logger, _appearance);

            foreach (var t in PinkPrincessStudioService.GetThemes()) StudioThemes.Add(t);
            foreach (var w in PinkPrincessStudioService.GetDefaultWidgets()) StudioWidgets.Add(w);
            foreach (var task in _studioService.LoadTasks(_config)) StudioTasks.Add(task);
            _rainmeterAutoStart = _studioService.IsRainmeterAutoStartEnabled();
            RefreshHwInfoStatus();

            // Lightweight background SMTC sync for real Spotify/Chrome/VLC track info & album art (every 2.5s while app is open)
            _mediaTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(2500)
            };
            _mediaTimer.Tick += async (s, e) =>
            {
                try
                {
                    var snap = await Task.Run(() => _mediaBridge.QueryAndSync(_config));
                    LiveMediaStatusText = snap.HasSession
                        ? string.Format("{0} — {1} ({2})", snap.Title, snap.Artist, snap.IsPlaying ? "Playing" : "Paused")
                        : "No active media session";
                }
                catch { }
            };
            _mediaTimer.Start();

            // Sync startup checkbox with actual registry state
            _config.LaunchWithWindows = _startupService.IsEnabled();

            // Remember selected mode ONLY for the current Windows boot session.
            // After every reboot, default back to Normal (Work) Mode without showing Rainmeter widgets.
            _switchingEngine.ResetSessionModeIfRebooted(_state, WindowsInterop.GetCurrentBootUtc());

            // Prepare curated accent presets
            AccentPresets.Add(new AccentPreset { Name = "Luxury Rose", Hex = "#FF4D94", SoftHex = "#FF8AC2", GlowHex = "#66FF4D94" });
            AccentPresets.Add(new AccentPreset { Name = "Hot Cherry", Hex = "#F43F7A", SoftHex = "#FB7FA8", GlowHex = "#66F43F7A" });
            AccentPresets.Add(new AccentPreset { Name = "Blush Pearl", Hex = "#F284B6", SoftHex = "#F8BBD6", GlowHex = "#66F284B6" });
            AccentPresets.Add(new AccentPreset { Name = "Royal Wine", Hex = "#D9468F", SoftHex = "#F08AB9", GlowHex = "#66D9468F" });
            AccentPresets.Add(new AccentPreset { Name = "Rose Gold", Hex = "#E87A90", SoftHex = "#F5B0BD", GlowHex = "#66E87A90" });
            AccentPresets.Add(new AccentPreset { Name = "Soft Orchid", Hex = "#D966D9", SoftHex = "#EA9EEA", GlowHex = "#66D966D9" });

            foreach (var item in LimitationsCatalog.GetAll())
            {
                Limitations.Add(item);
            }

            foreach (string dir in _config.CustomIconDirectories)
            {
                CustomIconDirectories.Add(dir);
            }

            _logger.Entries.CollectionChanged += (s, e) => RefreshFilteredLogs();

            // Wire commands
            NavigateCommand = new RelayCommand(p => { if (p != null) ActiveTab = p.ToString(); });
            ActivatePinkCommand = new AsyncRelayCommand(() => ExecuteSwitchAsync(DesktopMode.Pink), () => !IsBusy);
            ActivateWorkCommand = new AsyncRelayCommand(() => ExecuteSwitchAsync(DesktopMode.Work), () => !IsBusy);
            DismissSwitchPanelCommand = new RelayCommand(() => ShowSwitchPanel = false);
            DismissToastCommand = new RelayCommand(() => HasToast = false);
            RefreshAllCommand = new RelayCommand(RefreshStatus);
            SaveSettingsCommand = new RelayCommand(SaveSettings);
            DetectRainmeterCommand = new RelayCommand(() => DetectRainmeter(true));
            BrowsePinkWallpaperCommand = new RelayCommand(() => BrowseWallpaper(true));
            UseDefaultPinkWallpaperCommand = new RelayCommand(() =>
            {
                try
                {
                    string path = DefaultAssetsExtractor.EnsureDefaultPinkWallpaper(_directories.WallpapersDirectory, overwrite: false);
                    if (File.Exists(path))
                    {
                        _config.PinkWallpaperPath = path;
                        OnPropertyChanged(nameof(Config));
                        _configService.SaveConfig(_config);
                        ShowToast("Set Pink Mode wallpaper to the bundled luxury default.", false);
                    }
                }
                catch (Exception ex)
                {
                    ShowToast("Could not set default Pink wallpaper: " + ex.Message, true);
                }
            });
            UseDefaultPinkIconsCommand = new RelayCommand(() =>
            {
                try
                {
                    string defaultsDir = DefaultAssetsExtractor.EnsureDefaultPinkIcons(_directories.IconsDirectory, overwrite: false);
                    _config.PinkThisPcIconPath = Path.Combine(defaultsDir, "This_PC.ico");
                    _config.PinkRecycleBinEmptyIconPath = Path.Combine(defaultsDir, "Recycle_Bin_Empty.ico");
                    _config.PinkRecycleBinFullIconPath = Path.Combine(defaultsDir, "Recycle_Bin_Full.ico");
                    _config.ApplyCustomSystemIcons = true;
                    PinkIconsFolderInput = defaultsDir;
                    if (!CustomIconDirectories.Contains(defaultsDir, StringComparer.OrdinalIgnoreCase))
                    {
                        CustomIconDirectories.Add(defaultsDir);
                    }
                    SyncUiSelectionsIntoConfig();
                    OnPropertyChanged(nameof(Config));
                    _configService.SaveConfig(_config);
                    ShowToast("Loaded bundled pink icon pack (Work/Normal Mode restores original Windows icons automatically).", false);
                }
                catch (Exception ex)
                {
                    ShowToast("Could not load default pink icons: " + ex.Message, true);
                }
            });
            BrowseWorkWallpaperCommand = new RelayCommand(() => BrowseWallpaper(false));
            GenerateWorkWallpaperCommand = new RelayCommand(GenerateNeutralWallpaper);
            BrowseRainmeterExeCommand = new RelayCommand(BrowseRainmeterExe);
            BrowseRainmeterIniCommand = new RelayCommand(BrowseRainmeterIni);
            BrowseRainmeterSkinsCommand = new RelayCommand(BrowseRainmeterSkins);
            BrowseBackupDirectoryCommand = new RelayCommand(BrowseBackupDirectory);
            AddIconDirectoryCommand = new RelayCommand(AddIconDirectory);
            RemoveIconDirectoryCommand = new RelayCommand(p => RemoveIconDirectory(p as string));
            BrowseThisPcIconCommand = new RelayCommand(() => BrowseSystemIcon("ThisPC"));
            BrowseRecycleEmptyIconCommand = new RelayCommand(() => BrowseSystemIcon("RecycleEmpty"));
            BrowseRecycleFullIconCommand = new RelayCommand(() => BrowseSystemIcon("RecycleFull"));
            RefreshShortcutsCommand = new RelayCommand(RefreshDesktopShortcuts);
            SelectAccentCommand = new RelayCommand(p => ApplyAccentPreset(p as AccentPreset));
            OpenBackupFolderCommand = new RelayCommand(() => _directories.OpenInExplorer(_directories.BackupsDirectory));
            OpenLogsFolderCommand = new RelayCommand(() => _directories.OpenInExplorer(_directories.LogsDirectory));
            CreateSnapshotCommand = new AsyncRelayCommand(CreateNamedSnapshotAsync, () => !IsBusy);
            ValidateSelectedBackupCommand = new RelayCommand(ValidateSelectedBackup, () => SelectedBackup != null);
            RestoreSelectedBackupCommand = new AsyncRelayCommand(() => RestoreBackupWithConfirmAsync(SelectedBackup, null, "Restore selected snapshot?"), () => !IsBusy && SelectedBackup != null);
            RestorePreviousCommand = new AsyncRelayCommand(() => RestoreByCategoryAsync(BackupCategory.AutoPreSwitch, "Restore previous appearance?"), () => !IsBusy);
            RestorePinkBackupCommand = new AsyncRelayCommand(() => RestoreByCategoryAsync(BackupCategory.PinkMode, "Restore Pink Mode from the latest Pink Mode backup?"), () => !IsBusy);
            RestoreWorkBackupCommand = new AsyncRelayCommand(() => RestoreByCategoryAsync(BackupCategory.WorkMode, "Restore Work Mode from the latest Work Mode backup?"), () => !IsBusy);
            RestoreOriginalCommand = new AsyncRelayCommand(() => RestoreByCategoryAsync(BackupCategory.Original, "Restore original Windows appearance captured before PinkMode made any changes?"), () => !IsBusy);
            RollbackPendingCommand = new AsyncRelayCommand(RollbackPendingAsync, () => !IsBusy);
            DismissPendingCommand = new RelayCommand(() => { _switchingEngine.ClearPendingTransaction(); HasPendingTransaction = false; });
            SetLogFilterCommand = new RelayCommand(p => { if (p != null) LogFilter = p.ToString(); });

            // Pink Princess Studio commands
            ApplyStudioThemeCommand = new RelayCommand(p =>
            {
                var preset = p as PinkThemePreset;
                if (preset == null) return;
                string msg;
                bool ok = _studioService.ApplyTheme(_config, preset, out msg);
                if (ok)
                {
                    _config.AppAccentHex = preset.AppAccentHex;
                    _config.AppAccentName = preset.DisplayName;
                    ApplyAccentHex(preset.AppAccentHex);
                    _configService.SaveConfig(_config);
                }
                ShowToast(msg, !ok);
            });
            ArrangeStudioWidgetsCommand = new AsyncRelayCommand(async () =>
            {
                IsBusy = true;
                string msg = string.Empty;
                bool ok = await Task.Run(() => _studioService.ActivateAndArrange(_config, StudioWidgets.ToList(), true, out msg));
                IsBusy = false;
                RefreshStatus();
                ShowToast(msg, !ok);
            }, () => !IsBusy);
            ToggleStudioWidgetCommand = new RelayCommand(p =>
            {
                var widget = p as StudioWidgetItem;
                if (widget == null) return;
                string msg;
                bool ok = _studioService.SetWidgetVisibility(_config, widget, out msg);
                ShowToast(msg, !ok);
            });
            DisableIllustroCommand = new RelayCommand(() =>
            {
                string msg;
                bool ok = _studioService.DisableDuplicateIllustro(_config, out msg);
                ShowToast(msg, !ok);
            });
            RollbackCherryLuxuryCommand = new RelayCommand(() =>
            {
                var confirm = MessageBox.Show(
                    "Hide PinkPrincess widgets and reactivate your untouched original CherryLuxury skins?",
                    "Confirm Rollback",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);
                if (confirm != MessageBoxResult.Yes) return;
                string msg;
                bool ok = _studioService.RollbackToCherryLuxury(_config, out msg);
                ShowToast(msg, !ok);
            });
            ApplyRainmeterAutoStartCommand = new RelayCommand(() =>
            {
                string msg;
                bool ok = _studioService.SetRainmeterAutoStart(_config, RainmeterAutoStart, out msg);
                ShowToast(msg, !ok);
            });
            AddStudioTaskCommand = new RelayCommand(() =>
            {
                if (string.IsNullOrWhiteSpace(NewTodoTaskText)) return;
                StudioTasks.Add(new TodoTaskItem { IsDone = false, Text = NewTodoTaskText.Trim() });
                NewTodoTaskText = string.Empty;
                string msg;
                _studioService.SaveTasks(_config, StudioTasks, out msg);
                ShowToast(msg, false);
            });
            ClearCompletedTasksCommand = new RelayCommand(() =>
            {
                for (int i = StudioTasks.Count - 1; i >= 0; i--)
                {
                    if (StudioTasks[i].IsDone) StudioTasks.RemoveAt(i);
                }
                string msg;
                _studioService.SaveTasks(_config, StudioTasks, out msg);
                ShowToast(msg, false);
            });
            SaveStudioTasksCommand = new RelayCommand(() =>
            {
                string msg;
                bool ok = _studioService.SaveTasks(_config, StudioTasks, out msg);
                ShowToast(msg, !ok);
            });
            DeleteStudioTaskCommand = new RelayCommand(p =>
            {
                var item = p as TodoTaskItem;
                if (item == null) return;
                StudioTasks.Remove(item);
                string msg;
                _studioService.SaveTasks(_config, StudioTasks, out msg);
                ShowToast("Removed task and synced to desktop.", false);
            });
            ReloadStudioTasksCommand = new RelayCommand(() =>
            {
                StudioTasks.Clear();
                foreach (var task in _studioService.LoadTasks(_config)) StudioTasks.Add(task);
                ShowToast("Reloaded tasks from desktop tasks.txt.", false);
            });
            RefreshHwInfoCommand = new RelayCommand(() =>
            {
                RefreshHwInfoStatus();
                ShowToast("HWiNFO64: " + HwInfoStatusText, !HwInfoLive);
            });
            ApplyMatchingShortcutIconsCommand = new RelayCommand(() =>
            {
                string msg;
                int applied = _shortcutIconService.ApplyMatchingPinkIcons(PinkIconsFolderInput, out msg);
                ShowToast(msg, applied == 0);
            });
            RestoreShortcutIconsCommand = new RelayCommand(() =>
            {
                string msg;
                int restored = _shortcutIconService.RestoreOriginalIcons(out msg);
                ShowToast(msg, restored == 0);
            });

            // Apply saved UI accent immediately
            ApplyAccentHex(_config.AppAccentHex);

            _logger.Info("App", "PinkMode v" + AppVersion + " started. Storage root: " + _directories.RootDirectory);

            // Check for interrupted previous switch
            CheckPendingTransaction();

            // Load current desktop state, backups, Rainmeter, and shortcuts
            RefreshStatus();
            RefreshBackups();
            RefreshDesktopShortcuts();
            RefreshFilteredLogs();

            // Auto-switch on Windows startup ONLY if user explicitly enabled it!
            if (isStartupLaunch && _config.StartupRestoreMode != StartupRestoreMode.DoNotAutoSwitch)
            {
                DesktopMode target = DesktopMode.Unknown;
                if (_config.StartupRestoreMode == StartupRestoreMode.LastActiveMode)
                {
                    target = _state.CurrentMode;
                }
                else if (_config.StartupRestoreMode == StartupRestoreMode.PinkMode)
                {
                    target = DesktopMode.Pink;
                }
                else if (_config.StartupRestoreMode == StartupRestoreMode.WorkMode)
                {
                    target = DesktopMode.Work;
                }

                if (target == DesktopMode.Pink || target == DesktopMode.Work)
                {
                    _logger.Info("Startup", "Auto-restoring configured startup mode: " + target);
                    var _ = ExecuteSwitchAsync(target, skipConfirmation: true);
                }
            }
        }

        public void ApplyAccentPreset(AccentPreset preset)
        {
            if (preset == null) return;
            _config.AppAccentHex = preset.Hex;
            _config.AppAccentName = preset.Name;
            ApplyAccentHex(preset.Hex);
            _configService.SaveConfig(_config);
            ShowToast("Accent updated to " + preset.Name + ".", false);
        }

        private void RefreshHwInfoStatus()
        {
            var info = HwInfoDiagnosticService.Inspect();
            HwInfoLive = info.SensorsLive;
            HwInfoStatusText = info.Summary;
            HwInfoGuidanceText = info.Guidance;
        }

        private void ApplyAccentHex(string hex)
        {
            try
            {
                var baseColor = (Color)ColorConverter.ConvertFromString(hex);
                var softColor = Color.FromRgb(
                    (byte)Math.Min(255, baseColor.R + 48),
                    (byte)Math.Min(255, baseColor.G + 48),
                    (byte)Math.Min(255, baseColor.B + 48));
                var deepColor = Color.FromRgb(
                    (byte)Math.Max(0, baseColor.R - 36),
                    (byte)Math.Max(0, baseColor.G - 36),
                    (byte)Math.Max(0, baseColor.B - 36));
                var glowColor = Color.FromArgb(0x66, baseColor.R, baseColor.G, baseColor.B);

                if (Application.Current != null && Application.Current.Resources != null)
                {
                    Application.Current.Resources["AccentPrimaryColor"] = baseColor;
                    Application.Current.Resources["AccentPrimaryBrush"] = new SolidColorBrush(baseColor);
                    Application.Current.Resources["AccentSoftBrush"] = new SolidColorBrush(softColor);
                    Application.Current.Resources["AccentDeepBrush"] = new SolidColorBrush(deepColor);
                    Application.Current.Resources["AccentGlowColor"] = glowColor;
                }
            }
            catch { }
        }

        private void CheckPendingTransaction()
        {
            var pending = _switchingEngine.GetPendingTransaction();
            if (pending != null)
            {
                HasPendingTransaction = true;
                PendingTransactionText = string.Format(
                    "An earlier switch to {0} Mode did not finish cleanly (backup: {1}). You can safely roll back now.",
                    pending.TargetMode, pending.PreSwitchBackupId);
                _logger.Warn("Recovery", PendingTransactionText);
            }
            else
            {
                HasPendingTransaction = false;
            }
        }

        private async Task RollbackPendingAsync()
        {
            var pending = _switchingEngine.GetPendingTransaction();
            if (pending == null)
            {
                HasPendingTransaction = false;
                return;
            }

            var backup = _backupService.FindBackupById(pending.PreSwitchBackupId);
            if (backup == null)
            {
                ShowToast("Rollback snapshot '" + pending.PreSwitchBackupId + "' was not found. Open Backups & Recovery to choose another snapshot.", true);
                ActiveTab = "Recovery";
                return;
            }

            await RestoreBackupWithConfirmAsync(backup, pending.PreviousMode, "Roll back interrupted switch using snapshot '" + backup.BackupId + "'?");
            HasPendingTransaction = false;
        }

        public void RefreshStatus()
        {
            DetectRainmeter(false);

            string weExe;
            IsWallpaperEngineRunning = _wallpaperEngine.IsRunning(out weExe);

            // Backup summary
            int count = _backupService.ListBackups().Count;
            if (_state.OriginalBaselineCreated)
            {
                BackupStatusTitle = count + " Snapshot" + (count == 1 ? "" : "s") + " Safe";
                BackupStatusDetail = string.IsNullOrWhiteSpace(_state.LastBackupUtc)
                    ? "Original baseline protected"
                    : "Last: " + FormatLocalTime(_state.LastBackupUtc);
            }
            else
            {
                BackupStatusTitle = count == 0 ? "Baseline Pending" : count + " Snapshot" + (count == 1 ? "" : "s");
                BackupStatusDetail = "Auto-captured before first switch";
            }

            // Last switch summary
            if (!string.IsNullOrWhiteSpace(_state.LastSuccessfulSwitchUtc))
            {
                LastSwitchTitle = FormatLocalTime(_state.LastSuccessfulSwitchUtc);
                LastSwitchDetail = string.Format("{0} ({1} ms)", _state.LastSwitchDirection, _state.LastSwitchDurationMs);
            }
            else
            {
                LastSwitchTitle = "No switches yet";
                LastSwitchDetail = "Ready for your first switch";
            }

            NotifyModeProperties();
            OnPropertyChanged(nameof(BackupRootPath));
            OnPropertyChanged(nameof(LogFilePath));
        }

        private void DetectRainmeter(bool showNotification)
        {
            var rm = _rainmeter.Detect(_config);
            IsRainmeterRunning = rm.IsRunning;

            if (!rm.IsInstalled)
            {
                RainmeterStatusTitle = "Not Detected";
                RainmeterStatusDetail = "Select Rainmeter.exe in Settings";
            }
            else if (rm.IsRunning)
            {
                RainmeterStatusTitle = "Running";
                RainmeterStatusDetail = rm.ActiveSkins.Count + " active skin(s) • " + rm.DetectionSource;
            }
            else
            {
                RainmeterStatusTitle = "Stopped";
                RainmeterStatusDetail = "Installed • " + rm.ActiveSkins.Count + " saved skin(s)";
            }

            if (string.IsNullOrWhiteSpace(_config.RainmeterExePath) && !string.IsNullOrWhiteSpace(rm.ExePath))
            {
                _config.RainmeterExePath = rm.ExePath;
            }
            if (string.IsNullOrWhiteSpace(_config.RainmeterIniPath) && !string.IsNullOrWhiteSpace(rm.IniPath))
            {
                _config.RainmeterIniPath = rm.IniPath;
            }
            if (string.IsNullOrWhiteSpace(_config.RainmeterSkinsDirectory) && !string.IsNullOrWhiteSpace(rm.SkinsDirectory))
            {
                _config.RainmeterSkinsDirectory = rm.SkinsDirectory;
            }

            // Refresh skin list checkboxes cleanly
            var pinkSet = new HashSet<string>(_config.PinkSkinsToShow ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
            var workSet = new HashSet<string>(_config.WorkSkinsToHide ?? new List<string>(), StringComparer.OrdinalIgnoreCase);

            DetectedSkins.Clear();
            foreach (var skin in rm.InstalledSkins)
            {
                skin.ShowInPink = pinkSet.Count > 0 ? pinkSet.Contains(skin.ConfigName) : skin.IsCurrentlyActive;
                skin.HideInWork = workSet.Count > 0 ? workSet.Contains(skin.ConfigName) : skin.IsCurrentlyActive;
                DetectedSkins.Add(skin);
            }

            // If Skins folder wasn't found, still list active configs parsed from Rainmeter.ini
            if (DetectedSkins.Count == 0 && rm.ActiveSkins.Count > 0)
            {
                foreach (var skin in rm.ActiveSkins)
                {
                    skin.ShowInPink = pinkSet.Count > 0 ? pinkSet.Contains(skin.ConfigName) : true;
                    skin.HideInWork = workSet.Count > 0 ? workSet.Contains(skin.ConfigName) : true;
                    DetectedSkins.Add(skin);
                }
            }

            if (showNotification)
            {
                if (rm.IsInstalled)
                {
                    ShowToast(string.Format("Detected Rainmeter ({0}) with {1} active skin(s).", rm.DetectionSource, rm.ActiveSkins.Count), false);
                }
                else
                {
                    ShowToast("Rainmeter was not automatically found. You can browse to Rainmeter.exe manually.", true);
                }
            }
        }

        private async Task ExecuteSwitchAsync(DesktopMode targetMode, bool skipConfirmation = false)
        {
            if (_config.ConfirmBeforeSwitching && !skipConfirmation)
            {
                var confirm = MessageBox.Show(
                    "Switch desktop appearance to " + targetMode + " Mode?\n\nPinkMode will create a rollback backup before changing any setting.",
                    "Confirm Mode Switch",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);
                if (confirm != MessageBoxResult.Yes) return;
            }

            SyncUiSelectionsIntoConfig();
            _configService.SaveConfig(_config);

            IsBusy = true;
            BusyMessage = targetMode == DesktopMode.Pink ? "Restoring your luxury pink desktop..." : "Switching to clean Work Mode...";
            ShowSwitchPanel = true;
            SwitchPanelComplete = false;
            SwitchPanelSuccess = false;
            SwitchPanelTitle = targetMode == DesktopMode.Pink ? "Activating Pink Mode" : "Activating Work Mode";
            SwitchPanelSummary = "Applying and verifying settings safely...";
            CurrentSwitchSteps.Clear();

            try
            {
                SwitchResult result = await Task.Run(() =>
                {
                    return _switchingEngine.SwitchToMode(targetMode, _config, _state, step =>
                    {
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            if (!CurrentSwitchSteps.Contains(step))
                            {
                                CurrentSwitchSteps.Add(step);
                            }
                        });
                    });
                });

                SwitchPanelComplete = true;
                SwitchPanelSuccess = result.Success;
                SwitchPanelSummary = result.Summary;
                ShowToast(result.Summary, !result.Success);
            }
            catch (Exception ex)
            {
                SwitchPanelComplete = true;
                SwitchPanelSuccess = false;
                SwitchPanelSummary = "Unexpected error: " + ex.Message;
                _logger.Error("Switch", "Unhandled exception during switch: " + ex.Message);
                ShowToast("Switch failed: " + ex.Message, true);
            }
            finally
            {
                IsBusy = false;
                BusyMessage = string.Empty;
                RefreshStatus();
                RefreshBackups();
                RefreshDesktopShortcuts();
                CheckPendingTransaction();
            }
        }

        private async Task CreateNamedSnapshotAsync()
        {
            string name = string.IsNullOrWhiteSpace(SnapshotName)
                ? "Manual_Snapshot"
                : SnapshotName.Trim();
            string notes = SnapshotNotes?.Trim() ?? string.Empty;

            IsBusy = true;
            BusyMessage = "Creating verified backup snapshot...";
            try
            {
                BackupManifest created = await Task.Run(() =>
                    _backupService.CreateBackup(BackupCategory.Snapshot, name, notes, _state.CurrentMode, _config, includeHeavyFolders: true));

                _state.LastBackupId = created.BackupId;
                _state.LastBackupUtc = created.CreatedUtc;
                _configService.SaveState(_state);

                SnapshotName = string.Empty;
                SnapshotNotes = string.Empty;
                RefreshBackups();
                RefreshStatus();
                ShowToast("Created verified snapshot '" + created.Name + "' (" + created.Files.Count + " files).", false);
            }
            catch (Exception ex)
            {
                _logger.Error("Backup", "Snapshot creation failed: " + ex.Message);
                ShowToast("Could not create snapshot: " + ex.Message, true);
            }
            finally
            {
                IsBusy = false;
                BusyMessage = string.Empty;
            }
        }

        private void ValidateSelectedBackup()
        {
            if (SelectedBackup == null) return;
            var res = _backupService.ValidateBackup(SelectedBackup);
            SelectedBackup.IsValid = res.IsValid;
            SelectedBackup.ValidationSummary = res.Summary;
            ShowToast(res.IsValid ? "Backup verified cleanly: " + res.Summary : "Validation failed: " + res.Summary, !res.IsValid);
        }

        private async Task RestoreByCategoryAsync(BackupCategory category, string confirmText)
        {
            var latest = _backupService.GetLatestValidBackup(category);
            if (latest == null)
            {
                ShowToast("No valid " + category + " backup is available yet.", true);
                return;
            }
            await RestoreBackupWithConfirmAsync(latest, category == BackupCategory.Original ? DesktopMode.Original : (DesktopMode?)null, confirmText);
        }

        private async Task RestoreBackupWithConfirmAsync(BackupManifest backup, DesktopMode? modeOverride, string confirmText)
        {
            if (backup == null) return;

            var confirm = MessageBox.Show(
                confirmText + "\n\nBackup: " + backup.Name + "\nCreated: " + FormatLocalTime(backup.CreatedUtc) + "\nStatus: " + backup.ValidationSummary,
                "Confirm Recovery",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            IsBusy = true;
            BusyMessage = "Validating and restoring backup...";
            ShowSwitchPanel = true;
            SwitchPanelComplete = false;
            SwitchPanelSuccess = false;
            SwitchPanelTitle = "Restoring Backup";
            SwitchPanelSummary = backup.Name;
            CurrentSwitchSteps.Clear();

            try
            {
                SwitchResult result = await Task.Run(() =>
                {
                    return _switchingEngine.RestoreFromBackup(backup, _config, _state, modeOverride, step =>
                    {
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            if (!CurrentSwitchSteps.Contains(step))
                            {
                                CurrentSwitchSteps.Add(step);
                            }
                        });
                    });
                });

                SwitchPanelComplete = true;
                SwitchPanelSuccess = result.Success;
                SwitchPanelSummary = result.Summary;
                ShowToast(result.Summary, !result.Success);
            }
            catch (Exception ex)
            {
                SwitchPanelComplete = true;
                SwitchPanelSuccess = false;
                SwitchPanelSummary = "Recovery error: " + ex.Message;
                ShowToast("Recovery failed: " + ex.Message, true);
            }
            finally
            {
                IsBusy = false;
                BusyMessage = string.Empty;
                RefreshStatus();
                RefreshBackups();
                RefreshDesktopShortcuts();
                CheckPendingTransaction();
            }
        }

        public void SaveSettings()
        {
            try
            {
                SyncUiSelectionsIntoConfig();

                // Apply Windows startup registry change safely
                bool currentlyEnabled = _startupService.IsEnabled();
                if (_config.LaunchWithWindows && !currentlyEnabled)
                {
                    var exe = Assembly.GetEntryAssembly()?.Location ?? ProcessPathFallback();
                    string err;
                    if (!_startupService.Enable(exe, out err))
                    {
                        ShowToast(err, true);
                        _config.LaunchWithWindows = false;
                    }
                }
                else if (!_config.LaunchWithWindows && currentlyEnabled)
                {
                    string err;
                    if (!_startupService.Disable(out err))
                    {
                        ShowToast(err, true);
                    }
                }

                // Warn if user configured auto-switch on startup
                if (_config.StartupRestoreMode != StartupRestoreMode.DoNotAutoSwitch && !_config.LaunchWithWindows)
                {
                    _logger.Warn("Startup", "Startup auto-restore mode is selected, while 'Launch with Windows' is disabled.");
                }

                _configService.SaveConfig(_config);
                OnPropertyChanged(nameof(Config));
                RefreshStatus();
                ShowToast("Settings saved safely to config.json.", false);
            }
            catch (Exception ex)
            {
                _logger.Error("Config", "Failed to save settings: " + ex.Message);
                ShowToast("Could not save settings: " + ex.Message, true);
            }
        }

        private void SyncUiSelectionsIntoConfig()
        {
            if (DetectedSkins.Count > 0)
            {
                _config.PinkSkinsToShow = DetectedSkins.Where(s => s.ShowInPink).Select(s => s.ConfigName).ToList();
                _config.WorkSkinsToHide = DetectedSkins.Where(s => s.HideInWork).Select(s => s.ConfigName).ToList();
            }

            if (DesktopShortcuts.Count > 0)
            {
                _config.ShortcutsToHideInWorkMode = DesktopShortcuts.Where(s => s.HideInWorkMode).Select(s => s.FullPath).ToList();
            }

            _config.CustomIconDirectories = CustomIconDirectories.Where(d => !string.IsNullOrWhiteSpace(d)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        private void BrowseWallpaper(bool isPink)
        {
            var dlg = new OpenFileDialog
            {
                Title = isPink ? "Select Pink Mode Wallpaper" : "Select Work Mode Wallpaper",
                Filter = "Image Files (*.jpg;*.jpeg;*.png;*.bmp;*.webp)|*.jpg;*.jpeg;*.png;*.bmp;*.webp|All Files (*.*)|*.*"
            };
            if (dlg.ShowDialog() == true)
            {
                if (isPink) _config.PinkWallpaperPath = dlg.FileName;
                else _config.WorkWallpaperPath = dlg.FileName;
                OnPropertyChanged(nameof(Config));
                _configService.SaveConfig(_config);
                ShowToast((isPink ? "Pink" : "Work") + " Mode wallpaper selected.", false);
            }
        }

        private void GenerateNeutralWallpaper()
        {
            try
            {
                string path = NeutralWallpaperGenerator.EnsureNeutralWallpaper(_directories.WallpapersDirectory, overwrite: true);
                _config.WorkWallpaperPath = path;
                OnPropertyChanged(nameof(Config));
                _configService.SaveConfig(_config);
                ShowToast("Generated clean neutral 1920x1080 Work Mode wallpaper!", false);
            }
            catch (Exception ex)
            {
                ShowToast("Could not generate neutral wallpaper: " + ex.Message, true);
            }
        }

        private void BrowseRainmeterExe()
        {
            var dlg = new OpenFileDialog
            {
                Title = "Locate Rainmeter.exe",
                Filter = "Rainmeter Executable (Rainmeter.exe)|Rainmeter.exe|Executables (*.exe)|*.exe"
            };
            if (dlg.ShowDialog() == true)
            {
                _config.RainmeterExePath = dlg.FileName;
                OnPropertyChanged(nameof(Config));
                DetectRainmeter(false);
            }
        }

        private void BrowseRainmeterIni()
        {
            var dlg = new OpenFileDialog
            {
                Title = "Locate Rainmeter.ini",
                Filter = "INI Files (*.ini)|*.ini|All Files (*.*)|*.*"
            };
            if (dlg.ShowDialog() == true)
            {
                _config.RainmeterIniPath = dlg.FileName;
                OnPropertyChanged(nameof(Config));
                DetectRainmeter(false);
            }
        }

        private void BrowseRainmeterSkins()
        {
            using (var dlg = new FolderBrowserDialog { Description = "Select your Rainmeter Skins folder" })
            {
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    _config.RainmeterSkinsDirectory = dlg.SelectedPath;
                    OnPropertyChanged(nameof(Config));
                    DetectRainmeter(false);
                }
            }
        }

        private void BrowseBackupDirectory()
        {
            using (var dlg = new FolderBrowserDialog { Description = "Select PinkMode backup & configuration root folder" })
            {
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    if (!PathValidator.IsSafeUserDataRoot(dlg.SelectedPath))
                    {
                        ShowToast("Please choose a regular user folder (not a drive root, Windows, or Program Files).", true);
                        return;
                    }

                    var confirm = MessageBox.Show(
                        "Change PinkMode backup folder to:\n" + dlg.SelectedPath + "\n\nExisting backups in the old folder will NOT be deleted.",
                        "Confirm Backup Directory",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);
                    if (confirm != MessageBoxResult.Yes) return;

                    _config.BackupRootDirectory = dlg.SelectedPath;
                    _directories.UpdateRoot(dlg.SelectedPath);
                    _configService.SaveConfig(_config);
                    _configService.SaveState(_state);
                    OnPropertyChanged(nameof(BackupRootPath));
                    RefreshBackups();
                    ShowToast("Backup directory updated. Previous files remain untouched.", false);
                }
            }
        }

        private void AddIconDirectory()
        {
            using (var dlg = new FolderBrowserDialog { Description = "Select a custom icon folder to back up safely" })
            {
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    if (!CustomIconDirectories.Contains(dlg.SelectedPath, StringComparer.OrdinalIgnoreCase))
                    {
                        CustomIconDirectories.Add(dlg.SelectedPath);
                        SyncUiSelectionsIntoConfig();
                        _configService.SaveConfig(_config);
                    }
                }
            }
        }

        private void RemoveIconDirectory(string dir)
        {
            if (string.IsNullOrEmpty(dir)) return;
            CustomIconDirectories.Remove(dir);
            SyncUiSelectionsIntoConfig();
            _configService.SaveConfig(_config);
        }

        private void BrowseSystemIcon(string target)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Select Custom Icon (.ico)",
                Filter = "Icon Files (*.ico)|*.ico"
            };
            if (dlg.ShowDialog() != true) return;

            if (target == "ThisPC") _config.PinkThisPcIconPath = dlg.FileName;
            else if (target == "RecycleEmpty") _config.PinkRecycleBinEmptyIconPath = dlg.FileName;
            else if (target == "RecycleFull") _config.PinkRecycleBinFullIconPath = dlg.FileName;

            OnPropertyChanged(nameof(Config));
            _configService.SaveConfig(_config);
        }

        private void RefreshDesktopShortcuts()
        {
            try
            {
                var selectedSet = new HashSet<string>(_config.ShortcutsToHideInWorkMode ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
                DesktopShortcuts.Clear();
                foreach (var sc in _appearance.GetDesktopShortcuts())
                {
                    sc.HideInWorkMode = selectedSet.Contains(sc.FullPath);
                    DesktopShortcuts.Add(sc);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn("Shortcuts", "Could not list desktop shortcuts: " + ex.Message);
            }
        }

        public void RefreshBackups()
        {
            try
            {
                var list = _backupService.ListBackups();
                string previousId = SelectedBackup?.BackupId;
                Backups.Clear();
                foreach (var b in list)
                {
                    Backups.Add(b);
                }
                SelectedBackup = Backups.FirstOrDefault(b => b.BackupId == previousId) ?? Backups.FirstOrDefault();
            }
            catch (Exception ex)
            {
                _logger.Warn("Backup", "Failed to list backups: " + ex.Message);
            }
        }

        public void RefreshFilteredLogs()
        {
            FilteredLogs.Clear();
            foreach (var entry in _logger.Entries)
            {
                if (_logFilter == "All" || string.Equals(entry.Level.ToString(), _logFilter, StringComparison.OrdinalIgnoreCase))
                {
                    FilteredLogs.Add(entry);
                }
            }
        }

        private void NotifyModeProperties()
        {
            OnPropertyChanged(nameof(ActiveModeDisplay));
            OnPropertyChanged(nameof(ActiveModeSubtitle));
            OnPropertyChanged(nameof(IsPinkActive));
            OnPropertyChanged(nameof(IsWorkActive));
        }

        private void ShowToast(string message, bool isError)
        {
            ToastMessage = message;
            ToastIsError = isError;
            HasToast = true;
        }

        private static string FormatLocalTime(string utcIso)
        {
            DateTime dt;
            if (DateTime.TryParse(utcIso, out dt))
            {
                return dt.ToLocalTime().ToString("MMM d, yyyy  h:mm tt");
            }
            return utcIso;
        }

        private static string ProcessPathFallback()
        {
            return System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName ?? "PinkMode.exe";
        }
    }
}
