using System.Collections.ObjectModel;
using System.Media;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using StillHour.Windows.Models;
using StillHour.Windows.Services;

namespace StillHour.Windows.ViewModels;

public sealed class MainViewModel : ObservableObject, IDisposable
{
    private readonly SettingsService _settingsService;
    private readonly ClockService _clockService;
    private readonly BatteryStatusService _batteryStatusService;
    private readonly DisplayMonitorService _displayMonitorService;
    private readonly KeepAwakeService _keepAwakeService;
    private readonly TimerService _timerService;
    private readonly AppSettings _settings;

    private ClockSnapshot _clock;
    private BatteryStatus _batteryStatus;
    private TimerSnapshot _timerSnapshot;
    private MonitorInfo? _selectedMonitor;
    private CanvasElementId _selectedElement = CanvasElementId.Time;

    private bool _isFullScreen;
    private bool _isSettingsOpen;
    private bool _isTimerPanelOpen;
    private bool _isEditMode;
    private bool _isInitializing;
    private bool _disposed;

    // Responsive + scaled layout display metrics exposed on DataContext for reliable binding across UserControls & Freezables
    private double _effectiveTimeFontSize = 148.0;
    private double _effectivePeriodFontSize = 54.0;
    private double _effectiveDateFontSize = 28.0;
    private double _effectiveBatteryScale = 1.0;
    private double _effectiveTimerFontSize = 48.0;
    private double _effectiveTimerCaptionFontSize = 14.0;
    private double _dateMaxWidth = 900.0;
    private bool _showTimerInlineActions;

    public event EventHandler? FullScreenToggleRequested;
    public event EventHandler? AlwaysOnTopChanged;
    public event EventHandler<MonitorInfo>? MonitorSelectionChanged;
    public event EventHandler? ClockFormatChanged;
    public event EventHandler? LayoutChanged;
    public event EventHandler? FocusTimerWindowRequested;
    public event EventHandler? CloseAppRequested;

    public MainViewModel(
        SettingsService settingsService,
        ClockService clockService,
        BatteryStatusService batteryStatusService,
        DisplayMonitorService displayMonitorService,
        KeepAwakeService keepAwakeService,
        TimerService? timerService = null)
    {
        _settingsService = settingsService;
        _clockService = clockService;
        _batteryStatusService = batteryStatusService;
        _displayMonitorService = displayMonitorService;
        _keepAwakeService = keepAwakeService;

        _isInitializing = true;
        _settings = _settingsService.Load();
        _settings.Sanitize();

        _timerService = timerService ?? new TimerService(
            dispatcher: null,
            initialDuration: TimeSpan.FromSeconds(_settings.LastTimerDurationSeconds));

        _isFullScreen = _settings.StartInFullScreen;
        _clock = _clockService.CurrentSnapshot;
        _batteryStatus = _batteryStatusService.CurrentStatus;
        _timerSnapshot = _timerService.CurrentSnapshot;

        Monitors = new ObservableCollection<MonitorInfo>();
        RefreshMonitors();

        _clockService.TimeUpdated += OnClockUpdated;
        _batteryStatusService.StatusChanged += OnBatteryStatusChanged;
        _timerService.TimerUpdated += OnTimerUpdated;
        _timerService.CountdownCompleted += OnTimerCountdownCompleted;

        // Core overlay & window commands
        ToggleSettingsCommand = new RelayCommand(() =>
        {
            bool next = !IsSettingsOpen;
            if (next)
            {
                IsTimerPanelOpen = false;
                IsEditMode = false;
            }

            IsSettingsOpen = next;
        });
        CloseSettingsCommand = new RelayCommand(() => IsSettingsOpen = false);

        ToggleTimerPanelCommand = new RelayCommand(() =>
        {
            bool next = !IsTimerPanelOpen;
            if (next)
            {
                IsSettingsOpen = false;
                IsEditMode = false;
            }

            IsTimerPanelOpen = next;
        });
        CloseTimerPanelCommand = new RelayCommand(() => IsTimerPanelOpen = false);

        EnterEditModeCommand = new RelayCommand(() =>
        {
            IsSettingsOpen = false;
            IsTimerPanelOpen = false;
            IsEditMode = true;
        });
        ToggleEditModeCommand = new RelayCommand(() =>
        {
            bool next = !IsEditMode;
            if (next)
            {
                IsSettingsOpen = false;
                IsTimerPanelOpen = false;
            }

            IsEditMode = next;
        });
        ExitEditModeCommand = new RelayCommand(() => IsEditMode = false);

        ToggleFullScreenCommand = new RelayCommand(() => FullScreenToggleRequested?.Invoke(this, EventArgs.Empty));
        OpenFocusTimerWindowCommand = new RelayCommand(() => FocusTimerWindowRequested?.Invoke(this, EventArgs.Empty));
        CloseAppCommand = new RelayCommand(() => CloseAppRequested?.Invoke(this, EventArgs.Empty));

        // Timer commands
        TimerToggleStartPauseCommand = new RelayCommand(ExecuteTimerToggleStartPause);
        TimerResetCommand = new RelayCommand(() => _timerService.Reset());
        TimerAddOneMinuteCommand = new RelayCommand(() => _timerService.AddTime(TimeSpan.FromMinutes(1)));
        ApplyTimerPresetCommand = new RelayCommand<int>(ApplyTimerPresetMinutes);
        AdjustTimerHoursCommand = new RelayCommand<int>(delta => AdjustConfiguredDuration(TimeSpan.FromHours(delta)));
        AdjustTimerMinutesCommand = new RelayCommand<int>(delta => AdjustConfiguredDuration(TimeSpan.FromMinutes(delta)));
        AdjustTimerSecondsCommand = new RelayCommand<int>(delta => AdjustConfiguredDuration(TimeSpan.FromSeconds(delta)));

        // Layout editor commands
        ResetLayoutCommand = new RelayCommand(ResetLayoutToDefaults);
        IncreaseSelectedScaleCommand = new RelayCommand(() => AdjustSelectedElementScale(0.10));
        DecreaseSelectedScaleCommand = new RelayCommand(() => AdjustSelectedElementScale(-0.10));
        ResetSelectedScaleCommand = new RelayCommand(() => SetElementScale(SelectedElement, 1.0, persist: true));
        CycleClockFontCommand = new RelayCommand(CycleClockFont);
        CycleClockMotionCommand = new RelayCommand(CycleClockMotion);

        _clockService.Configure(_settings.Use24HourFormat, _settings.ShowSeconds);
        _clock = _clockService.CurrentSnapshot;

        if (_settings.KeepScreenAwake)
        {
            _keepAwakeService.SetEnabled(true);
        }

        _isInitializing = false;
    }

    public static MainViewModel CreateDefault(Dispatcher dispatcher)
    {
        var settingsService = new SettingsService();
        var previewSettings = settingsService.Load();
        return new MainViewModel(
            settingsService,
            new ClockService(dispatcher),
            new BatteryStatusService(dispatcher: dispatcher),
            new DisplayMonitorService(),
            new KeepAwakeService(),
            new TimerService(dispatcher, initialDuration: TimeSpan.FromSeconds(previewSettings.LastTimerDurationSeconds)));
    }

    // Commands
    public ICommand ToggleSettingsCommand { get; }
    public ICommand CloseSettingsCommand { get; }
    public ICommand ToggleTimerPanelCommand { get; }
    public ICommand CloseTimerPanelCommand { get; }
    public ICommand EnterEditModeCommand { get; }
    public ICommand ToggleEditModeCommand { get; }
    public ICommand ExitEditModeCommand { get; }
    public ICommand ToggleFullScreenCommand { get; }
    public ICommand OpenFocusTimerWindowCommand { get; }
    public ICommand CloseAppCommand { get; }

    public ICommand TimerToggleStartPauseCommand { get; }
    public ICommand TimerResetCommand { get; }
    public ICommand TimerAddOneMinuteCommand { get; }
    public ICommand ApplyTimerPresetCommand { get; }
    public ICommand AdjustTimerHoursCommand { get; }
    public ICommand AdjustTimerMinutesCommand { get; }
    public ICommand AdjustTimerSecondsCommand { get; }

    public ICommand ResetLayoutCommand { get; }
    public ICommand IncreaseSelectedScaleCommand { get; }
    public ICommand DecreaseSelectedScaleCommand { get; }
    public ICommand ResetSelectedScaleCommand { get; }
    public ICommand CycleClockFontCommand { get; }
    public ICommand CycleClockMotionCommand { get; }

    public ObservableCollection<MonitorInfo> Monitors { get; }
    public IReadOnlyList<ClockFontOption> ClockFontOptions => ClockFontCatalog.All;
    public IReadOnlyList<ClockMotionOption> ClockMotionOptions => ClockMotionCatalog.All;

    // Clock display
    public string TimeDigits => _clock.TimeDigits;
    public string TimePeriod => _clock.TimePeriod;
    public string FormattedTimePeriod => _clock.HasPeriod ? $" {_clock.TimePeriod}" : string.Empty;
    public bool HasTimePeriod => _clock.HasPeriod;
    public string FullTimeAccessibleName => $"Current time {_clock.FullTimeText}";
    public string DateText => _clock.DateText;

    // Battery display
    public BatteryStatus BatteryStatus
    {
        get => _batteryStatus;
        private set => SetProperty(ref _batteryStatus, value);
    }

    // Timer display & controls
    public TimerSnapshot TimerSnapshot
    {
        get => _timerSnapshot;
        private set
        {
            if (SetProperty(ref _timerSnapshot, value))
            {
                OnPropertyChanged(nameof(IsTimerCountdownMode));
                OnPropertyChanged(nameof(IsTimerStopwatchMode));
                OnPropertyChanged(nameof(IsTimerRunning));
                OnPropertyChanged(nameof(ConfiguredTimerHoursText));
                OnPropertyChanged(nameof(ConfiguredTimerMinutesText));
                OnPropertyChanged(nameof(ConfiguredTimerSecondsText));
            }
        }
    }

    public bool IsTimerRunning => _timerSnapshot.IsRunning;

    public bool IsTimerCountdownMode
    {
        get => _timerSnapshot.IsCountdown;
        set
        {
            if (value)
            {
                if (!_timerSnapshot.IsCountdown)
                {
                    _timerService.SetMode(TimerMode.Countdown);
                }

                FocusTimerWindowRequested?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public bool IsTimerStopwatchMode
    {
        get => _timerSnapshot.IsStopwatch;
        set
        {
            if (value)
            {
                if (!_timerSnapshot.IsStopwatch)
                {
                    _timerService.SetMode(TimerMode.Stopwatch);
                }

                FocusTimerWindowRequested?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public string ConfiguredTimerHoursText => $"{(int)_timerSnapshot.ConfiguredDuration.TotalHours:00}";
    public string ConfiguredTimerMinutesText => $"{_timerSnapshot.ConfiguredDuration.Minutes:00}";
    public string ConfiguredTimerSecondsText => $"{_timerSnapshot.ConfiguredDuration.Seconds:00}";

    public bool TimerSoundEnabled
    {
        get => _settings.TimerSoundEnabled;
        set
        {
            if (_settings.TimerSoundEnabled == value)
            {
                return;
            }

            _settings.TimerSoundEnabled = value;
            OnPropertyChanged();
            PersistSettings();
        }
    }

    // Clock & window settings
    public bool Use24HourFormat
    {
        get => _settings.Use24HourFormat;
        set
        {
            if (_settings.Use24HourFormat == value)
            {
                return;
            }

            _settings.Use24HourFormat = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Use12HourFormat));
            _clockService.Configure(_settings.Use24HourFormat, _settings.ShowSeconds);
            PersistSettings();
            ClockFormatChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public bool Use12HourFormat
    {
        get => !_settings.Use24HourFormat;
        set
        {
            if (value)
            {
                Use24HourFormat = false;
            }
        }
    }

    public bool ShowSeconds
    {
        get => _settings.ShowSeconds;
        set
        {
            if (_settings.ShowSeconds == value)
            {
                return;
            }

            _settings.ShowSeconds = value;
            OnPropertyChanged();
            _clockService.Configure(_settings.Use24HourFormat, _settings.ShowSeconds);
            PersistSettings();
            ClockFormatChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public bool StartInFullScreen
    {
        get => _settings.StartInFullScreen;
        set
        {
            if (_settings.StartInFullScreen == value)
            {
                return;
            }

            _settings.StartInFullScreen = value;
            OnPropertyChanged();
            PersistSettings();
        }
    }

    public bool AlwaysOnTop
    {
        get => _settings.AlwaysOnTop;
        set
        {
            if (_settings.AlwaysOnTop == value)
            {
                return;
            }

            _settings.AlwaysOnTop = value;
            OnPropertyChanged();
            PersistSettings();
            AlwaysOnTopChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public bool KeepScreenAwake
    {
        get => _settings.KeepScreenAwake;
        set
        {
            if (_settings.KeepScreenAwake == value)
            {
                return;
            }

            bool applied = _keepAwakeService.SetEnabled(value);
            if (!applied && value)
            {
                OnPropertyChanged();
                return;
            }

            _settings.KeepScreenAwake = value;
            OnPropertyChanged();
            PersistSettings();
        }
    }

    public MonitorInfo? SelectedMonitor
    {
        get => _selectedMonitor;
        set
        {
            if (Equals(_selectedMonitor, value))
            {
                return;
            }

            _selectedMonitor = value;
            OnPropertyChanged();

            if (!_isInitializing && value is not null)
            {
                _settings.PreferredMonitorDeviceName = value.DeviceName;
                PersistSettings();
                MonitorSelectionChanged?.Invoke(this, value);
            }
        }
    }

    public bool HasMultipleMonitors => Monitors.Count > 1;

    // Interface layout & customization properties
    public InterfaceLayoutSettings Layout => _settings.Layout;

    public bool UseCustomLayout => _settings.Layout.UseCustomLayout;

    public bool HasAnyLayoutCustomization =>
        _settings.Layout.UseCustomLayout
        || Math.Abs(_settings.Layout.Time.Scale - 1.0) > 0.01
        || Math.Abs(_settings.Layout.Date.Scale - 1.0) > 0.01
        || Math.Abs(_settings.Layout.Battery.Scale - 1.0) > 0.01
        || Math.Abs(_settings.Layout.Timer.Scale - 1.0) > 0.01;

    public bool SnapToGuides
    {
        get => _settings.Layout.SnapToGuides;
        set
        {
            if (_settings.Layout.SnapToGuides == value)
            {
                return;
            }

            _settings.Layout.SnapToGuides = value;
            OnPropertyChanged();
            PersistSettings();
        }
    }

    public bool ShowDate
    {
        get => _settings.Layout.ShowDate;
        set
        {
            if (_settings.Layout.ShowDate == value)
            {
                return;
            }

            _settings.Layout.ShowDate = value;
            OnPropertyChanged();
            if (!value && SelectedElement == CanvasElementId.Date)
            {
                SelectedElement = CanvasElementId.Time;
            }

            PersistSettings();
            LayoutChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public bool ShowBattery
    {
        get => _settings.Layout.ShowBattery;
        set
        {
            if (_settings.Layout.ShowBattery == value)
            {
                return;
            }

            _settings.Layout.ShowBattery = value;
            OnPropertyChanged();
            if (!value && SelectedElement == CanvasElementId.Battery)
            {
                SelectedElement = CanvasElementId.Time;
            }

            PersistSettings();
            LayoutChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public bool ShowTimer
    {
        get => _settings.Layout.ShowTimer;
        set
        {
            if (_settings.Layout.ShowTimer == value)
            {
                return;
            }

            _settings.Layout.ShowTimer = value;
            OnPropertyChanged();
            if (!value && SelectedElement == CanvasElementId.Timer)
            {
                SelectedElement = CanvasElementId.Time;
            }

            PersistSettings();
            LayoutChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public double DisplayBrightness
    {
        get => _settings.Layout.DisplayBrightness;
        set
        {
            double clamped = Math.Round(
                Math.Clamp(value, InterfaceLayoutSettings.MinBrightness, InterfaceLayoutSettings.MaxBrightness),
                2);

            if (Math.Abs(_settings.Layout.DisplayBrightness - clamped) < 0.005)
            {
                return;
            }

            _settings.Layout.DisplayBrightness = clamped;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DisplayBrightnessText));
            PersistSettings();
        }
    }

    public string DisplayBrightnessText => $"{Math.Round(_settings.Layout.DisplayBrightness * 100):0}%";

    public FontWeight TimeFontWeightValue => _settings.Layout.TimeFontWeight switch
    {
        "Light" => FontWeights.Light,
        "Normal" => FontWeights.Normal,
        "Medium" => FontWeights.Medium,
        _ => FontWeights.SemiBold
    };

    public bool IsTimeWeightLight
    {
        get => string.Equals(_settings.Layout.TimeFontWeight, "Light", StringComparison.OrdinalIgnoreCase);
        set { if (value) SetTimeFontWeight("Light"); }
    }

    public bool IsTimeWeightRegular
    {
        get => string.Equals(_settings.Layout.TimeFontWeight, "Normal", StringComparison.OrdinalIgnoreCase);
        set { if (value) SetTimeFontWeight("Normal"); }
    }

    public bool IsTimeWeightSemiBold
    {
        get => string.Equals(_settings.Layout.TimeFontWeight, "SemiBold", StringComparison.OrdinalIgnoreCase)
               || string.Equals(_settings.Layout.TimeFontWeight, "Medium", StringComparison.OrdinalIgnoreCase);
        set { if (value) SetTimeFontWeight("SemiBold"); }
    }

    public ClockFontStyle ClockFontStyleValue => ClockFontCatalog.ParseOrDefault(_settings.Layout.ClockFont);

    public ClockFontOption SelectedClockFontOption
    {
        get => ClockFontCatalog.GetOption(ClockFontStyleValue);
        set
        {
            if (value is null)
            {
                return;
            }

            SetClockFontStyle(value.Style);
        }
    }

    public FontFamily ClockFontFamily => new(SelectedClockFontOption.FontFamilyName);

    public bool IsSevenSegmentFont => SelectedClockFontOption.IsSevenSegment;

    public double SevenSegmentSlantDegrees => SelectedClockFontOption.SlantDegrees;

    public double EffectiveSevenSegmentTimeHeight => Math.Round(_effectiveTimeFontSize * 0.76, 1);

    public double EffectiveSevenSegmentTimerHeight => Math.Round(_effectiveTimerFontSize * 0.76, 1);

    public ClockMotionStyle ClockMotionStyleValue => ClockMotionCatalog.ParseOrDefault(_settings.Layout.ClockMotion);

    public ClockMotionOption SelectedClockMotionOption
    {
        get => ClockMotionCatalog.GetOption(ClockMotionStyleValue);
        set
        {
            if (value is null)
            {
                return;
            }

            SetClockMotionStyle(value.Style);
        }
    }

    public bool IsClockColonAnimated => ClockMotionStyleValue != ClockMotionStyle.None;

    public CanvasElementId SelectedElement
    {
        get => _selectedElement;
        set
        {
            if (SetProperty(ref _selectedElement, value))
            {
                NotifySelectionProperties();
            }
        }
    }

    public bool IsTimeSelected => SelectedElement == CanvasElementId.Time;
    public bool IsDateSelected => SelectedElement == CanvasElementId.Date;
    public bool IsBatterySelected => SelectedElement == CanvasElementId.Battery;
    public bool IsTimerSelected => SelectedElement == CanvasElementId.Timer;

    public string SelectedElementLabel => SelectedElement switch
    {
        CanvasElementId.Time => "Time",
        CanvasElementId.Date => "Date",
        CanvasElementId.Battery => "Battery",
        CanvasElementId.Timer => "Timer",
        _ => "Time"
    };

    public string SelectedElementScaleText => FormatScalePercent(_settings.Layout.GetElement(SelectedElement).Scale);
    public string TimeScaleText => FormatScalePercent(_settings.Layout.Time.Scale);
    public string DateScaleText => FormatScalePercent(_settings.Layout.Date.Scale);
    public string BatteryScaleText => FormatScalePercent(_settings.Layout.Battery.Scale);
    public string TimerScaleText => FormatScalePercent(_settings.Layout.Timer.Scale);

    public double EffectiveTimeFontSize
    {
        get => _effectiveTimeFontSize;
        set
        {
            if (SetProperty(ref _effectiveTimeFontSize, value))
            {
                OnPropertyChanged(nameof(EffectiveSevenSegmentTimeHeight));
            }
        }
    }

    public double EffectivePeriodFontSize
    {
        get => _effectivePeriodFontSize;
        set => SetProperty(ref _effectivePeriodFontSize, value);
    }

    public double EffectiveDateFontSize
    {
        get => _effectiveDateFontSize;
        set => SetProperty(ref _effectiveDateFontSize, value);
    }

    public double EffectiveBatteryScale
    {
        get => _effectiveBatteryScale;
        set => SetProperty(ref _effectiveBatteryScale, value);
    }

    public double EffectiveTimerFontSize
    {
        get => _effectiveTimerFontSize;
        set
        {
            if (SetProperty(ref _effectiveTimerFontSize, value))
            {
                OnPropertyChanged(nameof(EffectiveSevenSegmentTimerHeight));
            }
        }
    }

    public double EffectiveTimerCaptionFontSize
    {
        get => _effectiveTimerCaptionFontSize;
        set => SetProperty(ref _effectiveTimerCaptionFontSize, value);
    }

    public double DateMaxWidth
    {
        get => _dateMaxWidth;
        set => SetProperty(ref _dateMaxWidth, value);
    }

    public bool ShowTimerInlineActions
    {
        get => _showTimerInlineActions;
        set => SetProperty(ref _showTimerInlineActions, value);
    }

    // Mode & overlay state
    public bool IsFullScreen
    {
        get => _isFullScreen;
        set
        {
            if (SetProperty(ref _isFullScreen, value))
            {
                OnPropertyChanged(nameof(FullScreenActionLabel));
                OnPropertyChanged(nameof(FullScreenHintText));
            }
        }
    }

    public string FullScreenActionLabel => IsFullScreen ? "Exit full screen" : "Enter full screen";

    public string FullScreenHintText => IsFullScreen
        ? "F11 Full screen  ·  Esc Exit  ·  T Timer  ·  F Font  ·  E Edit"
        : "F11 Full screen  ·  S Settings  ·  T Timer  ·  F Font  ·  E Edit";

    public bool IsSettingsOpen
    {
        get => _isSettingsOpen;
        set => SetProperty(ref _isSettingsOpen, value);
    }

    public bool IsTimerPanelOpen
    {
        get => _isTimerPanelOpen;
        set => SetProperty(ref _isTimerPanelOpen, value);
    }

    public bool IsEditMode
    {
        get => _isEditMode;
        set => SetProperty(ref _isEditMode, value);
    }

    public void Start()
    {
        _clockService.Start();
        _batteryStatusService.Start();
        BatteryStatus = _batteryStatusService.CurrentStatus;
    }

    public void RefreshBatteryNow() => _batteryStatusService.RefreshNow();

    public void HandleSystemResume()
    {
        _clockService.RefreshNow();
        _batteryStatusService.RefreshNow();
        _timerService.RefreshNow();

        if (_settings.KeepScreenAwake)
        {
            _keepAwakeService.SetEnabled(false);
            _keepAwakeService.SetEnabled(true);
        }
    }

    public void HandleSystemTimeChanged() => _clockService.RefreshNow();

    public void RefreshMonitors()
    {
        var discovered = _displayMonitorService.GetMonitors();

        bool wasInitializing = _isInitializing;
        _isInitializing = true;

        Monitors.Clear();
        foreach (var monitor in discovered)
        {
            Monitors.Add(monitor);
        }

        SelectedMonitor = DisplayMonitorService.ResolveMonitor(discovered, _settings.PreferredMonitorDeviceName);
        OnPropertyChanged(nameof(HasMultipleMonitors));

        _isInitializing = wasInitializing;
    }

    /// <summary>
    /// Captures the current rendered centers of all elements before switching to custom layout mode,
    /// guaranteeing zero layout jump on the first drag or resize.
    /// </summary>
    public void EnsureCustomLayoutInitialized(
        (double cx, double cy) timeCenter,
        (double cx, double cy) dateCenter,
        (double cx, double cy) batteryCenter,
        (double cx, double cy) timerCenter)
    {
        if (_settings.Layout.UseCustomLayout)
        {
            return;
        }

        _settings.Layout.Time.CenterX = Math.Clamp(timeCenter.cx, 0.0, 1.0);
        _settings.Layout.Time.CenterY = Math.Clamp(timeCenter.cy, 0.0, 1.0);
        _settings.Layout.Date.CenterX = Math.Clamp(dateCenter.cx, 0.0, 1.0);
        _settings.Layout.Date.CenterY = Math.Clamp(dateCenter.cy, 0.0, 1.0);
        _settings.Layout.Battery.CenterX = Math.Clamp(batteryCenter.cx, 0.0, 1.0);
        _settings.Layout.Battery.CenterY = Math.Clamp(batteryCenter.cy, 0.0, 1.0);
        _settings.Layout.Timer.CenterX = Math.Clamp(timerCenter.cx, 0.0, 1.0);
        _settings.Layout.Timer.CenterY = Math.Clamp(timerCenter.cy, 0.0, 1.0);
        _settings.Layout.UseCustomLayout = true;
        OnPropertyChanged(nameof(UseCustomLayout));
        OnPropertyChanged(nameof(HasAnyLayoutCustomization));
    }

    public void SetElementCenter(CanvasElementId id, double normalizedX, double normalizedY, bool persist)
    {
        ElementLayout element = _settings.Layout.GetElement(id);
        element.CenterX = Math.Clamp(normalizedX, 0.0, 1.0);
        element.CenterY = Math.Clamp(normalizedY, 0.0, 1.0);
        _settings.Layout.UseCustomLayout = true;
        OnPropertyChanged(nameof(UseCustomLayout));
        OnPropertyChanged(nameof(HasAnyLayoutCustomization));

        if (persist)
        {
            PersistSettings();
        }
    }

    public void SetElementScale(CanvasElementId id, double scale, bool persist)
    {
        ElementLayout element = _settings.Layout.GetElement(id);
        double clamped = Math.Round(Math.Clamp(scale, ElementLayout.MinScale, ElementLayout.MaxScale), 3);
        if (Math.Abs(element.Scale - clamped) < 0.001)
        {
            if (persist)
            {
                PersistSettings();
            }

            return;
        }

        element.Scale = clamped;
        OnPropertyChanged(nameof(HasAnyLayoutCustomization));
        NotifyScaleProperties();
        LayoutChanged?.Invoke(this, EventArgs.Empty);

        if (persist)
        {
            PersistSettings();
        }
    }

    public void AdjustSelectedElementScale(double delta)
    {
        double current = _settings.Layout.GetElement(SelectedElement).Scale;
        SetElementScale(SelectedElement, current + delta, persist: true);
    }

    public void SaveLayoutNow()
    {
        PersistSettings();
    }

    public void ResetLayoutToDefaults()
    {
        _settings.Layout.ResetPositionsAndScales();
        _settings.Layout.ShowDate = true;
        _settings.Layout.ShowBattery = true;
        _settings.Layout.DisplayBrightness = 1.0;
        _settings.Layout.TimeFontWeight = "SemiBold";
        _settings.Layout.ClockFont = nameof(ClockFontStyle.ModernSans);
        _settings.Layout.ClockMotion = nameof(ClockMotionStyle.SplitFlap);

        OnPropertyChanged(nameof(UseCustomLayout));
        OnPropertyChanged(nameof(HasAnyLayoutCustomization));
        OnPropertyChanged(nameof(ShowDate));
        OnPropertyChanged(nameof(ShowBattery));
        OnPropertyChanged(nameof(DisplayBrightness));
        OnPropertyChanged(nameof(DisplayBrightnessText));
        NotifyFontWeightProperties();
        NotifyClockFontProperties();
        NotifyClockMotionProperties();
        NotifyScaleProperties();
        PersistSettings();
        LayoutChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetClockMotionStyle(ClockMotionStyle style)
    {
        string nextName = style.ToString();
        if (string.Equals(_settings.Layout.ClockMotion, nextName, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _settings.Layout.ClockMotion = nextName;
        NotifyClockMotionProperties();
        PersistSettings();
        LayoutChanged?.Invoke(this, EventArgs.Empty);
    }

    public void CycleClockMotion()
    {
        SetClockMotionStyle(ClockMotionCatalog.GetNext(ClockMotionStyleValue));
    }

    public void SetClockFontStyle(ClockFontStyle style)
    {
        string nextName = style.ToString();
        if (string.Equals(_settings.Layout.ClockFont, nextName, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _settings.Layout.ClockFont = nextName;
        NotifyClockFontProperties();
        PersistSettings();
        LayoutChanged?.Invoke(this, EventArgs.Empty);
    }

    public void CycleClockFont()
    {
        SetClockFontStyle(ClockFontCatalog.GetNext(ClockFontStyleValue));
    }

    private void ExecuteTimerToggleStartPause()
    {
        if (!ShowTimer)
        {
            ShowTimer = true;
        }

        _timerService.ToggleStartPause();
    }

    private void ApplyTimerPresetMinutes(int minutes)
    {
        if (minutes <= 0)
        {
            return;
        }

        TimeSpan duration = TimeSpan.FromMinutes(minutes);
        _timerService.SetDuration(duration);
        _settings.LastTimerDurationSeconds = (int)duration.TotalSeconds;
        if (!ShowTimer)
        {
            ShowTimer = true;
        }
        else
        {
            PersistSettings();
        }
    }

    private void AdjustConfiguredDuration(TimeSpan delta)
    {
        TimeSpan next = TimerService.ClampDuration(_timerSnapshot.ConfiguredDuration + delta);
        _timerService.SetDuration(next);
        _settings.LastTimerDurationSeconds = (int)next.TotalSeconds;
        PersistSettings();
    }

    private void SetTimeFontWeight(string weight)
    {
        if (string.Equals(_settings.Layout.TimeFontWeight, weight, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _settings.Layout.TimeFontWeight = weight;
        NotifyFontWeightProperties();
        PersistSettings();
        LayoutChanged?.Invoke(this, EventArgs.Empty);
    }

    private void NotifyFontWeightProperties()
    {
        OnPropertyChanged(nameof(TimeFontWeightValue));
        OnPropertyChanged(nameof(IsTimeWeightLight));
        OnPropertyChanged(nameof(IsTimeWeightRegular));
        OnPropertyChanged(nameof(IsTimeWeightSemiBold));
    }

    private void NotifyClockFontProperties()
    {
        OnPropertyChanged(nameof(ClockFontStyleValue));
        OnPropertyChanged(nameof(SelectedClockFontOption));
        OnPropertyChanged(nameof(ClockFontFamily));
        OnPropertyChanged(nameof(IsSevenSegmentFont));
        OnPropertyChanged(nameof(SevenSegmentSlantDegrees));
    }

    private void NotifyClockMotionProperties()
    {
        OnPropertyChanged(nameof(ClockMotionStyleValue));
        OnPropertyChanged(nameof(SelectedClockMotionOption));
        OnPropertyChanged(nameof(IsClockColonAnimated));
    }

    private void NotifySelectionProperties()
    {
        OnPropertyChanged(nameof(IsTimeSelected));
        OnPropertyChanged(nameof(IsDateSelected));
        OnPropertyChanged(nameof(IsBatterySelected));
        OnPropertyChanged(nameof(IsTimerSelected));
        OnPropertyChanged(nameof(SelectedElementLabel));
        OnPropertyChanged(nameof(SelectedElementScaleText));
    }

    private void NotifyScaleProperties()
    {
        OnPropertyChanged(nameof(SelectedElementScaleText));
        OnPropertyChanged(nameof(TimeScaleText));
        OnPropertyChanged(nameof(DateScaleText));
        OnPropertyChanged(nameof(BatteryScaleText));
        OnPropertyChanged(nameof(TimerScaleText));
    }

    private static string FormatScalePercent(double scale) => $"{Math.Round(scale * 100):0}%";

    private void OnClockUpdated(object? sender, ClockSnapshot snapshot)
    {
        _clock = snapshot;
        OnPropertyChanged(nameof(TimeDigits));
        OnPropertyChanged(nameof(TimePeriod));
        OnPropertyChanged(nameof(FormattedTimePeriod));
        OnPropertyChanged(nameof(HasTimePeriod));
        OnPropertyChanged(nameof(FullTimeAccessibleName));
        OnPropertyChanged(nameof(DateText));
    }

    private void OnBatteryStatusChanged(object? sender, BatteryStatus status)
    {
        BatteryStatus = status;
    }

    private void OnTimerUpdated(object? sender, TimerSnapshot snapshot)
    {
        TimerSnapshot = snapshot;
    }

    private void OnTimerCountdownCompleted(object? sender, EventArgs e)
    {
        if (_settings.TimerSoundEnabled)
        {
            try
            {
                SystemSounds.Exclamation.Play();
            }
            catch
            {
                // Never crash if audio device is unavailable.
            }
        }
    }

    private void PersistSettings()
    {
        if (!_isInitializing)
        {
            _settingsService.Save(_settings);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _clockService.TimeUpdated -= OnClockUpdated;
        _batteryStatusService.StatusChanged -= OnBatteryStatusChanged;
        _timerService.TimerUpdated -= OnTimerUpdated;
        _timerService.CountdownCompleted -= OnTimerCountdownCompleted;

        _clockService.Dispose();
        _batteryStatusService.Dispose();
        _timerService.Dispose();
        _keepAwakeService.Dispose();
    }
}
