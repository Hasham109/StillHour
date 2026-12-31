using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using StillHour.Windows.Controls;
using StillHour.Windows.Models;
using StillHour.Windows.Native;
using StillHour.Windows.Services;
using StillHour.Windows.ViewModels;
using Microsoft.Win32;

namespace StillHour.Windows;

public partial class MainWindow : Window
{
    private static readonly TimeSpan TransientChromeTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ToastDisplayDuration = TimeSpan.FromSeconds(2.2);
    private static readonly TimeSpan OverlayEnterDuration = TimeSpan.FromMilliseconds(160);
    private static readonly TimeSpan OverlayExitDuration = TimeSpan.FromMilliseconds(105);
    private const double PointerWakeThresholdDip = 4.0;
    private const double WidgetInnerPaddingDip = 10.0;

    public static readonly DependencyProperty SafeInsetProperty =
        DependencyProperty.Register(nameof(SafeInset), typeof(Thickness), typeof(MainWindow), new PropertyMetadata(new Thickness(32)));

    public static readonly DependencyProperty SettingsPanelMarginProperty =
        DependencyProperty.Register(nameof(SettingsPanelMargin), typeof(Thickness), typeof(MainWindow), new PropertyMetadata(new Thickness(32, 32, 32, 84)));

    public static readonly DependencyProperty SettingsPanelMaxWidthProperty =
        DependencyProperty.Register(nameof(SettingsPanelMaxWidth), typeof(double), typeof(MainWindow), new PropertyMetadata(360.0));

    public static readonly DependencyProperty SettingsPanelMaxHeightProperty =
        DependencyProperty.Register(nameof(SettingsPanelMaxHeight), typeof(double), typeof(MainWindow), new PropertyMetadata(560.0));

    private readonly MainViewModel _viewModel;
    private readonly DispatcherTimer _chromeHideTimer;
    private readonly DispatcherTimer _toastHideTimer;

    private HwndSource? _hwndSource;
    private FocusTimerWindow? _focusTimerWindow;
    private Point? _lastPointerPosition;
    private Rect? _savedNormalBounds;
    private WindowState _savedNormalWindowState = WindowState.Normal;
    private ResponsiveLayoutMetrics _currentMetrics;

    private bool _isPointerOverChrome;
    private bool _isChromeVisible;
    private bool _isApplyingWindowMode;

    // Active drag/resize tracking
    private Point _dragStartCenterDip;
    private double _resizeStartScale = 1.0;
    private double _resizeReferenceSizeDip = 180.0;

    public MainWindow()
    {
        InitializeComponent();

        _viewModel = MainViewModel.CreateDefault(Dispatcher);
        DataContext = _viewModel;

        _chromeHideTimer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher)
        {
            Interval = TransientChromeTimeout
        };
        _chromeHideTimer.Tick += OnChromeHideTimerTick;

        _toastHideTimer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher)
        {
            Interval = ToastDisplayDuration
        };
        _toastHideTimer.Tick += OnToastHideTimerTick;

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _viewModel.FullScreenToggleRequested += OnFullScreenToggleRequested;
        _viewModel.AlwaysOnTopChanged += OnAlwaysOnTopChanged;
        _viewModel.MonitorSelectionChanged += OnMonitorSelectionChanged;
        _viewModel.ClockFormatChanged += OnClockFormatChanged;
        _viewModel.LayoutChanged += OnLayoutChanged;
        _viewModel.FocusTimerWindowRequested += OnFocusTimerWindowRequested;
        _viewModel.CloseAppRequested += OnCloseAppRequested;

        PreviewKeyDown += OnWindowPreviewKeyDown;
        PreviewMouseMove += OnWindowPreviewMouseMove;
        SizeChanged += OnWindowSizeChanged;
        StateChanged += OnWindowStateChanged;
        Loaded += OnWindowLoaded;
    }

    public Thickness SafeInset
    {
        get => (Thickness)GetValue(SafeInsetProperty);
        set => SetValue(SafeInsetProperty, value);
    }

    public Thickness SettingsPanelMargin
    {
        get => (Thickness)GetValue(SettingsPanelMarginProperty);
        set => SetValue(SettingsPanelMarginProperty, value);
    }

    public double SettingsPanelMaxWidth
    {
        get => (double)GetValue(SettingsPanelMaxWidthProperty);
        set => SetValue(SettingsPanelMaxWidthProperty, value);
    }

    public double SettingsPanelMaxHeight
    {
        get => (double)GetValue(SettingsPanelMaxHeightProperty);
        set => SetValue(SettingsPanelMaxHeightProperty, value);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        _hwndSource = PresentationSource.FromVisual(this) as HwndSource;
        if (_hwndSource is not null)
        {
            _hwndSource.AddHook(WndProc);
            TryEnableDarkTitleBar(_hwndSource.Handle);
        }

        SystemEvents.PowerModeChanged += OnSystemPowerModeChanged;
        SystemEvents.TimeChanged += OnSystemTimeChanged;
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

        ApplyWindowMode(_viewModel.IsFullScreen, _viewModel.SelectedMonitor);
    }

    private void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        _viewModel.Start();
        UpdateResponsiveLayout();
        PositionWidgets();
        _lastPointerPosition = Mouse.GetPosition(this);

        // Briefly reveal the quiet bottom chrome on launch so shortcuts are discoverable.
        ShowTransientChrome();
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            if (_viewModel.IsFullScreen)
            {
                ApplyFullScreenPlacement(_viewModel.SelectedMonitor);
            }

            UpdateResponsiveLayout();
            PositionWidgets();
        });
    }

    protected override void OnClosed(EventArgs e)
    {
        _chromeHideTimer.Stop();
        _chromeHideTimer.Tick -= OnChromeHideTimerTick;
        _toastHideTimer.Stop();
        _toastHideTimer.Tick -= OnToastHideTimerTick;

        SystemEvents.PowerModeChanged -= OnSystemPowerModeChanged;
        SystemEvents.TimeChanged -= OnSystemTimeChanged;
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;

        if (_hwndSource is not null)
        {
            _hwndSource.RemoveHook(WndProc);
            _hwndSource = null;
        }

        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _viewModel.FullScreenToggleRequested -= OnFullScreenToggleRequested;
        _viewModel.AlwaysOnTopChanged -= OnAlwaysOnTopChanged;
        _viewModel.MonitorSelectionChanged -= OnMonitorSelectionChanged;
        _viewModel.ClockFormatChanged -= OnClockFormatChanged;
        _viewModel.LayoutChanged -= OnLayoutChanged;
        _viewModel.FocusTimerWindowRequested -= OnFocusTimerWindowRequested;
        _viewModel.CloseAppRequested -= OnCloseAppRequested;

        if (_focusTimerWindow is not null)
        {
            _focusTimerWindow.Close();
            _focusTimerWindow = null;
        }

        _viewModel.Dispose();
        base.OnClosed(e);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        switch (msg)
        {
            case NativePowerMethods.WmPowerBroadcast:
                int powerEvent = wParam.ToInt32();
                if (powerEvent == NativePowerMethods.PbtApmPowerStatusChange)
                {
                    Dispatcher.BeginInvoke(DispatcherPriority.Normal, () => _viewModel.RefreshBatteryNow());
                }
                else if (powerEvent is NativePowerMethods.PbtApmResumeSuspend or NativePowerMethods.PbtApmResumeAutomatic)
                {
                    Dispatcher.BeginInvoke(DispatcherPriority.Normal, () => _viewModel.HandleSystemResume());
                }
                break;

            case NativePowerMethods.WmTimeChange:
                Dispatcher.BeginInvoke(DispatcherPriority.Normal, () => _viewModel.HandleSystemTimeChanged());
                break;

            case NativePowerMethods.WmDisplayChange:
                Dispatcher.BeginInvoke(DispatcherPriority.Background, HandleDisplayConfigurationChanged);
                break;
        }

        return IntPtr.Zero;
    }

    private void OnSystemPowerModeChanged(object? sender, PowerModeChangedEventArgs e)
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Normal, () =>
        {
            if (e.Mode == PowerModes.Resume)
            {
                _viewModel.HandleSystemResume();
            }
            else if (e.Mode == PowerModes.StatusChange)
            {
                _viewModel.RefreshBatteryNow();
            }
        });
    }

    private void OnSystemTimeChanged(object? sender, EventArgs e)
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Normal, () => _viewModel.HandleSystemTimeChanged());
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Background, HandleDisplayConfigurationChanged);
    }

    private void HandleDisplayConfigurationChanged()
    {
        _viewModel.RefreshMonitors();
        if (_viewModel.IsFullScreen)
        {
            ApplyFullScreenPlacement(_viewModel.SelectedMonitor);
        }

        UpdateResponsiveLayout();
        PositionWidgets();
    }

    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        // Never intercept standard Windows system shortcuts (Alt+F4, Alt+Tab, Win, Ctrl+Shift+Esc).
        if ((Keyboard.Modifiers & (ModifierKeys.Alt | ModifierKeys.Control | ModifierKeys.Windows)) != ModifierKeys.None)
        {
            return;
        }

        if (e.Key == Key.F11)
        {
            ToggleFullScreen();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape)
        {
            if (_viewModel.IsEditMode)
            {
                _viewModel.IsEditMode = false;
                e.Handled = true;
                return;
            }

            if (_viewModel.IsTimerPanelOpen)
            {
                _viewModel.IsTimerPanelOpen = false;
                e.Handled = true;
                return;
            }

            if (_viewModel.IsSettingsOpen)
            {
                _viewModel.IsSettingsOpen = false;
                e.Handled = true;
                return;
            }

            if (_viewModel.IsFullScreen)
            {
                ApplyWindowMode(enterFullScreen: false, _viewModel.SelectedMonitor);
                e.Handled = true;
                return;
            }

            return;
        }

        // Edit layout keyboard nudging & resizing
        if (_viewModel.IsEditMode && HandleEditModeKeyboardInput(e))
        {
            return;
        }

        if (Keyboard.Modifiers == ModifierKeys.None && !IsKeyboardFocusInInteractiveInput(Keyboard.FocusedElement))
        {
            if (e.Key == Key.S)
            {
                _viewModel.ToggleSettingsCommand.Execute(null);
                e.Handled = true;
            }
            else if (e.Key == Key.T)
            {
                _viewModel.ToggleTimerPanelCommand.Execute(null);
                e.Handled = true;
            }
            else if (e.Key == Key.E)
            {
                _viewModel.ToggleEditModeCommand.Execute(null);
                e.Handled = true;
            }
            else if (e.Key == Key.F)
            {
                _viewModel.CycleClockFontCommand.Execute(null);
                ShowFeedbackToast($"Font: {_viewModel.SelectedClockFontOption.DisplayName}");
                e.Handled = true;
            }
            else if (e.Key == Key.M)
            {
                _viewModel.CycleClockMotionCommand.Execute(null);
                ShowFeedbackToast($"Animation: {_viewModel.SelectedClockMotionOption.DisplayName}");
                e.Handled = true;
            }
        }
    }

    private bool HandleEditModeKeyboardInput(KeyEventArgs e)
    {
        if (IsKeyboardFocusInInteractiveInput(Keyboard.FocusedElement))
        {
            return false;
        }

        double step = (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? 2.0 : 12.0;

        switch (e.Key)
        {
            case Key.Left:
                NudgeSelectedElement(-step, 0);
                e.Handled = true;
                return true;

            case Key.Right:
                NudgeSelectedElement(step, 0);
                e.Handled = true;
                return true;

            case Key.Up:
                NudgeSelectedElement(0, -step);
                e.Handled = true;
                return true;

            case Key.Down:
                NudgeSelectedElement(0, step);
                e.Handled = true;
                return true;

            case Key.OemPlus:
            case Key.Add:
                _viewModel.AdjustSelectedElementScale(0.10);
                e.Handled = true;
                return true;

            case Key.OemMinus:
            case Key.Subtract:
                _viewModel.AdjustSelectedElementScale(-0.10);
                e.Handled = true;
                return true;

            case Key.D0:
            case Key.NumPad0:
                _viewModel.SetElementScale(_viewModel.SelectedElement, 1.0, persist: true);
                e.Handled = true;
                return true;

            default:
                return false;
        }
    }

    private void NudgeSelectedElement(double dx, double dy)
    {
        SnapshotCurrentCentersIfNeeded();
        EditableCanvasWidget widget = GetWidget(_viewModel.SelectedElement);
        double cw = GetCanvasWidth();
        double ch = GetCanvasHeight();
        double safeMargin = Math.Max(8.0, _currentMetrics.SafeInset.Left - WidgetInnerPaddingDip);

        double currentCenterX = GetSafeCanvasCoord(Canvas.GetLeft(widget), cw / 2.0) + (widget.ActualWidth / 2.0);
        double currentCenterY = GetSafeCanvasCoord(Canvas.GetTop(widget), ch / 2.0) + (widget.ActualHeight / 2.0);

        DragSnapResult snapped = CanvasLayoutMath.ComputeDraggedCenter(
            cw,
            ch,
            widget.ActualWidth,
            widget.ActualHeight,
            safeMargin,
            currentCenterX + dx,
            currentCenterY + dy,
            snapToGuides: false);

        _viewModel.SetElementCenter(_viewModel.SelectedElement, snapped.NormalizedCenterX, snapped.NormalizedCenterY, persist: true);
        PositionWidgets();
    }

    private static bool IsKeyboardFocusInInteractiveInput(IInputElement? focused)
    {
        if (focused is not DependencyObject dep)
        {
            return false;
        }

        for (DependencyObject? current = dep; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (current is TextBoxBase or PasswordBox or ComboBox or ComboBoxItem or Selector or Slider)
            {
                return true;
            }
        }

        return false;
    }

    private void OnWindowPreviewMouseMove(object sender, MouseEventArgs e)
    {
        Point current = e.GetPosition(this);
        if (!_lastPointerPosition.HasValue)
        {
            _lastPointerPosition = current;
            return;
        }

        Vector delta = current - _lastPointerPosition.Value;
        if (Math.Abs(delta.X) < PointerWakeThresholdDip && Math.Abs(delta.Y) < PointerWakeThresholdDip)
        {
            return;
        }

        _lastPointerPosition = current;
        if (!_viewModel.IsEditMode)
        {
            ShowTransientChrome();
        }
    }

    private void OnTimeFormatGroupPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Right && !_viewModel.Use24HourFormat)
        {
            _viewModel.Use24HourFormat = true;
            Format24HourOption.Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Left && _viewModel.Use24HourFormat)
        {
            _viewModel.Use24HourFormat = false;
            Format12HourOption.Focus();
            e.Handled = true;
        }
    }

    private void OnChromeGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        ShowTransientChrome();
    }

    private void OnChromeLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        ScheduleChromeAutoHide();
    }

    private void OnChromeMouseEnter(object sender, MouseEventArgs e)
    {
        _isPointerOverChrome = true;
        ShowTransientChrome();
    }

    private void OnChromeMouseLeave(object sender, MouseEventArgs e)
    {
        _isPointerOverChrome = false;
        ScheduleChromeAutoHide();
    }

    private void OnSettingsBackdropMouseDown(object sender, MouseButtonEventArgs e)
    {
        _viewModel.IsSettingsOpen = false;
        e.Handled = true;
    }

    private void OnTimerBackdropMouseDown(object sender, MouseButtonEventArgs e)
    {
        _viewModel.IsTimerPanelOpen = false;
        e.Handled = true;
    }

    private void OnTimerModeOptionClick(object sender, RoutedEventArgs e)
    {
        OpenOrFocusTimerWindow();
    }

    private void OnFocusTimerWindowRequested(object? sender, EventArgs e)
    {
        OpenOrFocusTimerWindow();
    }

    private void OpenOrFocusTimerWindow()
    {
        if (_focusTimerWindow is not null)
        {
            if (_focusTimerWindow.WindowState == WindowState.Minimized)
            {
                _focusTimerWindow.WindowState = WindowState.Normal;
            }

            _focusTimerWindow.Activate();
            return;
        }

        _viewModel.IsTimerPanelOpen = false;
        _focusTimerWindow = new FocusTimerWindow(_viewModel, _viewModel.IsFullScreen);
        _focusTimerWindow.Closed += (_, _) => _focusTimerWindow = null;
        _focusTimerWindow.Show();
        _focusTimerWindow.Activate();
    }

    private void OnCanvasMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!_viewModel.IsSettingsOpen && !_viewModel.IsTimerPanelOpen && !_viewModel.IsEditMode && TransientChromeBar.IsKeyboardFocusWithin)
        {
            Focus();
            ScheduleChromeAutoHide();
        }
    }

    // =========================================================================
    // Interactive Canvas Drag & Corner Resize Handlers
    // =========================================================================
    private void OnWidgetSelected(object? sender, CanvasElementId elementId)
    {
        _viewModel.SelectedElement = elementId;
    }

    private void OnWidgetDragStarted(object? sender, CanvasElementId elementId)
    {
        SnapshotCurrentCentersIfNeeded();
        EditableCanvasWidget widget = GetWidget(elementId);
        double cw = GetCanvasWidth();
        double ch = GetCanvasHeight();
        double left = GetSafeCanvasCoord(Canvas.GetLeft(widget), (cw - widget.ActualWidth) / 2.0);
        double top = GetSafeCanvasCoord(Canvas.GetTop(widget), (ch - widget.ActualHeight) / 2.0);
        _dragStartCenterDip = new Point(left + (widget.ActualWidth / 2.0), top + (widget.ActualHeight / 2.0));
    }

    private void OnWidgetDragMoved(object? sender, WidgetDragEventArgs e)
    {
        EditableCanvasWidget widget = GetWidget(e.ElementId);
        double cw = GetCanvasWidth();
        double ch = GetCanvasHeight();
        double safeMargin = Math.Max(8.0, _currentMetrics.SafeInset.Left - WidgetInnerPaddingDip);

        DragSnapResult result = CanvasLayoutMath.ComputeDraggedCenter(
            cw,
            ch,
            widget.ActualWidth,
            widget.ActualHeight,
            safeMargin,
            _dragStartCenterDip.X + e.TotalDeltaX,
            _dragStartCenterDip.Y + e.TotalDeltaY,
            _viewModel.SnapToGuides);

        _viewModel.SetElementCenter(e.ElementId, result.NormalizedCenterX, result.NormalizedCenterY, persist: false);
        UpdateAlignmentGuides(result.SnappedToVerticalCenterGuide, result.SnappedToHorizontalCenterGuide, cw, ch);
        PositionWidgets();
    }

    private void OnWidgetDragCompleted(object? sender, CanvasElementId elementId)
    {
        HideAlignmentGuides();
        _viewModel.SaveLayoutNow();
    }

    private void OnWidgetResizeStarted(object? sender, CanvasElementId elementId)
    {
        EditableCanvasWidget widget = GetWidget(elementId);
        _resizeStartScale = _viewModel.Layout.GetElement(elementId).Scale;
        _resizeReferenceSizeDip = Math.Max(110.0, Math.Max(widget.ActualWidth, widget.ActualHeight));
    }

    private void OnWidgetResizeMoved(object? sender, WidgetResizeEventArgs e)
    {
        double nextScale = CanvasLayoutMath.ComputeResizedScale(
            _resizeStartScale,
            e.TotalDeltaX,
            e.TotalDeltaY,
            e.HorizontalSign,
            e.VerticalSign,
            _resizeReferenceSizeDip);

        _viewModel.SetElementScale(e.ElementId, nextScale, persist: false);
    }

    private void OnWidgetResizeCompleted(object? sender, CanvasElementId elementId)
    {
        _viewModel.SaveLayoutNow();
    }

    private void UpdateAlignmentGuides(bool showVerticalCenter, bool showHorizontalCenter, double cw, double ch)
    {
        if (showVerticalCenter)
        {
            VerticalCenterGuide.X1 = cw / 2.0;
            VerticalCenterGuide.X2 = cw / 2.0;
            VerticalCenterGuide.Y1 = 0;
            VerticalCenterGuide.Y2 = ch;
            VerticalCenterGuide.Visibility = Visibility.Visible;
        }
        else
        {
            VerticalCenterGuide.Visibility = Visibility.Collapsed;
        }

        if (showHorizontalCenter)
        {
            HorizontalCenterGuide.X1 = 0;
            HorizontalCenterGuide.X2 = cw;
            HorizontalCenterGuide.Y1 = ch / 2.0;
            HorizontalCenterGuide.Y2 = ch / 2.0;
            HorizontalCenterGuide.Visibility = Visibility.Visible;
        }
        else
        {
            HorizontalCenterGuide.Visibility = Visibility.Collapsed;
        }
    }

    private void HideAlignmentGuides()
    {
        VerticalCenterGuide.Visibility = Visibility.Collapsed;
        HorizontalCenterGuide.Visibility = Visibility.Collapsed;
    }

    private EditableCanvasWidget GetWidget(CanvasElementId id) => id switch
    {
        CanvasElementId.Time => TimeWidget,
        CanvasElementId.Date => DateWidget,
        CanvasElementId.Battery => BatteryWidget,
        CanvasElementId.Timer => TimerWidget,
        _ => TimeWidget
    };

    private void SnapshotCurrentCentersIfNeeded()
    {
        if (_viewModel.UseCustomLayout)
        {
            return;
        }

        double cw = GetCanvasWidth();
        double ch = GetCanvasHeight();

        (double cx, double cy) CaptureCenter(EditableCanvasWidget widget, double fallbackX, double fallbackY)
        {
            if (widget.Visibility != Visibility.Visible || widget.ActualWidth <= 1 || widget.ActualHeight <= 1)
            {
                return (fallbackX, fallbackY);
            }

            double left = Canvas.GetLeft(widget);
            double top = Canvas.GetTop(widget);
            if (double.IsNaN(left) || double.IsNaN(top))
            {
                return (fallbackX, fallbackY);
            }

            return (Math.Clamp((left + widget.ActualWidth / 2.0) / cw, 0.0, 1.0),
                    Math.Clamp((top + widget.ActualHeight / 2.0) / ch, 0.0, 1.0));
        }

        _viewModel.EnsureCustomLayoutInitialized(
            CaptureCenter(TimeWidget, 0.50, 0.45),
            CaptureCenter(DateWidget, 0.50, 0.62),
            CaptureCenter(BatteryWidget, 0.92, 0.06),
            CaptureCenter(TimerWidget, 0.50, 0.78));
    }

    // =========================================================================
    // ViewModel Event Handlers & Layout Updates
    // =========================================================================
    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.IsSettingsOpen))
        {
            UpdateOverlayVisibility(SettingsOverlayRoot, SettingsPanelTransform, SettingsButton, _viewModel.IsSettingsOpen, FocusSettingsInitialControl);
            UpdateTimerInlineActionsState();
        }
        else if (e.PropertyName == nameof(MainViewModel.IsTimerPanelOpen))
        {
            UpdateOverlayVisibility(TimerOverlayRoot, TimerPanelTransform, TimerButton, _viewModel.IsTimerPanelOpen, FocusTimerInitialControl);
            UpdateTimerInlineActionsState();
        }
        else if (e.PropertyName == nameof(MainViewModel.IsEditMode))
        {
            HandleEditModeToggled(_viewModel.IsEditMode);
        }
    }

    private void HandleEditModeToggled(bool entering)
    {
        if (entering)
        {
            _chromeHideTimer.Stop();
            HideAlignmentGuides();
            UpdateTimerInlineActionsState();

            Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
            {
                if (_viewModel.IsEditMode)
                {
                    GetWidget(_viewModel.SelectedElement).Focus();
                }
            });
        }
        else
        {
            HideAlignmentGuides();
            _viewModel.SaveLayoutNow();
            Focus();
            UpdateTimerInlineActionsState();
            ShowTransientChrome();
        }
    }

    private void OnFullScreenToggleRequested(object? sender, EventArgs e)
    {
        ToggleFullScreen();
    }

    private void OnAlwaysOnTopChanged(object? sender, EventArgs e)
    {
        Topmost = _viewModel.AlwaysOnTop;
        if (_viewModel.IsFullScreen)
        {
            ApplyFullScreenPlacement(_viewModel.SelectedMonitor);
        }
    }

    private void OnMonitorSelectionChanged(object? sender, MonitorInfo monitor)
    {
        if (_viewModel.IsFullScreen)
        {
            ApplyFullScreenPlacement(monitor);
        }
        else
        {
            CenterNormalWindowOnMonitor(monitor);
        }
    }

    private void OnClockFormatChanged(object? sender, EventArgs e)
    {
        UpdateResponsiveLayout();
        PositionWidgets();
    }

    private void OnLayoutChanged(object? sender, EventArgs e)
    {
        UpdateResponsiveLayout();
        PositionWidgets();
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, PositionWidgets);
    }

    private void OnCloseAppRequested(object? sender, EventArgs e)
    {
        Close();
    }

    private void OnWindowSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (WindowState == WindowState.Minimized || e.NewSize.Width < 120 || e.NewSize.Height < 120)
        {
            return;
        }

        UpdateResponsiveLayout();
        PositionWidgets();
    }

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized)
        {
            return;
        }

        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            if (WindowState != WindowState.Minimized)
            {
                UpdateResponsiveLayout();
                PositionWidgets();
            }
        });
    }

    private void OnWidgetCanvasSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (WindowState == WindowState.Minimized || e.NewSize.Width < 120 || e.NewSize.Height < 120)
        {
            return;
        }

        UpdateResponsiveLayout();
        PositionWidgets();
    }

    private void OnAnyWidgetSizeChanged(object sender, SizeChangedEventArgs e)
    {
        PositionWidgets();
    }

    // =========================================================================
    // Native Window Mode & Responsive Layout Engine
    // =========================================================================
    private void ToggleFullScreen()
    {
        ApplyWindowMode(!_viewModel.IsFullScreen, _viewModel.SelectedMonitor);
        if (!_viewModel.IsEditMode)
        {
            ShowTransientChrome();
        }
    }

    private void ApplyWindowMode(bool enterFullScreen, MonitorInfo? targetMonitor)
    {
        if (_isApplyingWindowMode)
        {
            return;
        }

        _isApplyingWindowMode = true;
        try
        {
            if (enterFullScreen)
            {
                if (!_viewModel.IsFullScreen && IsLoaded)
                {
                    _savedNormalWindowState = WindowState;
                    _savedNormalBounds = WindowState == WindowState.Normal
                        ? new Rect(Left, Top, Width, Height)
                        : RestoreBounds;
                }

                WindowState = WindowState.Normal;
                ResizeMode = ResizeMode.NoResize;
                WindowStyle = WindowStyle.None;
                Topmost = _viewModel.AlwaysOnTop;

                ApplyFullScreenPlacement(targetMonitor);
                _viewModel.IsFullScreen = true;
            }
            else
            {
                WindowStyle = WindowStyle.SingleBorderWindow;
                ResizeMode = ResizeMode.CanResize;
                Topmost = _viewModel.AlwaysOnTop;

                if (_savedNormalBounds.HasValue && _savedNormalBounds.Value.Width >= MinWidth && _savedNormalBounds.Value.Height >= MinHeight)
                {
                    Rect bounds = _savedNormalBounds.Value;
                    Left = bounds.Left;
                    Top = bounds.Top;
                    Width = bounds.Width;
                    Height = bounds.Height;
                    WindowState = _savedNormalWindowState == WindowState.Maximized
                        ? WindowState.Maximized
                        : WindowState.Normal;
                }
                else
                {
                    WindowState = WindowState.Normal;
                    CenterNormalWindowOnMonitor(targetMonitor);
                }

                if (_hwndSource is not null)
                {
                    TryEnableDarkTitleBar(_hwndSource.Handle);
                }

                _viewModel.IsFullScreen = false;
            }
        }
        catch
        {
            WindowStyle = enterFullScreen ? WindowStyle.None : WindowStyle.SingleBorderWindow;
            ResizeMode = enterFullScreen ? ResizeMode.NoResize : ResizeMode.CanResize;
            WindowState = enterFullScreen ? WindowState.Maximized : WindowState.Normal;
            _viewModel.IsFullScreen = enterFullScreen;
        }
        finally
        {
            _isApplyingWindowMode = false;
            UpdateResponsiveLayout();
            PositionWidgets();
        }
    }

    private void ApplyFullScreenPlacement(MonitorInfo? targetMonitor)
    {
        try
        {
            MonitorInfo? monitor = targetMonitor ?? DisplayMonitorService.ResolveMonitor(_viewModel.Monitors, null);
            if (_hwndSource is not null && monitor is not null && monitor.PixelWidth > 0 && monitor.PixelHeight > 0)
            {
                IntPtr zOrder = _viewModel.AlwaysOnTop
                    ? NativeDisplayMethods.HwndTopMost
                    : NativeDisplayMethods.HwndNoTopMost;

                uint flags = NativeDisplayMethods.SwpFrameChanged
                             | NativeDisplayMethods.SwpShowWindow
                             | NativeDisplayMethods.SwpNoOwnerZOrder;

                bool positioned = NativeDisplayMethods.SetWindowPos(
                    _hwndSource.Handle,
                    zOrder,
                    monitor.PixelLeft,
                    monitor.PixelTop,
                    monitor.PixelWidth,
                    monitor.PixelHeight,
                    flags);

                if (positioned)
                {
                    return;
                }
            }

            WindowState = WindowState.Maximized;
        }
        catch
        {
            WindowState = WindowState.Maximized;
        }
    }

    private void CenterNormalWindowOnMonitor(MonitorInfo? targetMonitor)
    {
        try
        {
            MonitorInfo? monitor = targetMonitor ?? DisplayMonitorService.ResolveMonitor(_viewModel.Monitors, null);
            if (monitor is null || monitor.WorkPixelWidth <= 0 || monitor.WorkPixelHeight <= 0)
            {
                Left = 100;
                Top = 80;
                Width = 1024;
                Height = 640;
                return;
            }

            DpiScale dpi = VisualTreeHelper.GetDpi(this);
            double scaleX = dpi.DpiScaleX > 0 ? dpi.DpiScaleX : 1.0;
            double scaleY = dpi.DpiScaleY > 0 ? dpi.DpiScaleY : 1.0;

            double workLeftDip = monitor.WorkPixelLeft / scaleX;
            double workTopDip = monitor.WorkPixelTop / scaleY;
            double workWidthDip = monitor.WorkPixelWidth / scaleX;
            double workHeightDip = monitor.WorkPixelHeight / scaleY;

            double targetWidth = Math.Clamp(workWidthDip * 0.78, MinWidth, 1080.0);
            double targetHeight = Math.Clamp(workHeightDip * 0.78, MinHeight, 680.0);

            Width = targetWidth;
            Height = targetHeight;
            Left = workLeftDip + Math.Max(0, (workWidthDip - targetWidth) / 2.0);
            Top = workTopDip + Math.Max(0, (workHeightDip - targetHeight) / 2.0);
        }
        catch
        {
            Width = 1024;
            Height = 640;
        }
    }

    private void UpdateResponsiveLayout()
    {
        if (WindowState == WindowState.Minimized)
        {
            return;
        }

        double width = GetCanvasWidth();
        double height = GetCanvasHeight();
        if (width <= 1 || height <= 1)
        {
            return;
        }

        EffectiveElementSizes effective = ResponsiveLayoutCalculator.CalculateEffectiveSizes(
            width,
            height,
            _viewModel.Use24HourFormat,
            _viewModel.ShowSeconds,
            _viewModel.Layout);

        _currentMetrics = effective.BaseMetrics;

        _viewModel.EffectiveTimeFontSize = effective.TimeFontSize;
        _viewModel.EffectivePeriodFontSize = effective.PeriodFontSize;
        _viewModel.EffectiveDateFontSize = effective.DateFontSize;
        _viewModel.EffectiveBatteryScale = effective.BatteryScale;
        _viewModel.EffectiveTimerFontSize = effective.TimerFontSize;
        _viewModel.EffectiveTimerCaptionFontSize = effective.TimerCaptionFontSize;

        SafeInset = _currentMetrics.SafeInset;
        _viewModel.DateMaxWidth = effective.DateMaxWidth;

        double edge = _currentMetrics.SafeInset.Left;
        double bottomOffset = height <= 760.0 ? edge : edge + _currentMetrics.ChromeRowMinHeight + 8.0;

        SettingsPanelMargin = new Thickness(edge, edge, edge, bottomOffset);
        SettingsPanelMaxWidth = Math.Max(280.0, width - (edge * 2.0));
        SettingsPanelMaxHeight = Math.Max(220.0, height - edge - bottomOffset);
    }

    private void PositionWidgets()
    {
        if (WindowState == WindowState.Minimized)
        {
            return;
        }

        double cw = GetCanvasWidth();
        double ch = GetCanvasHeight();
        if (cw <= 1 || ch <= 1)
        {
            return;
        }

        double inset = _currentMetrics.SafeInset.Left;
        double safeMargin = Math.Max(8.0, inset - WidgetInnerPaddingDip);

        if (!_viewModel.UseCustomLayout)
        {
            // Default calm desk-clock composition (ui-ux-pro-max hierarchy):
            // Centered Time + Date, with Battery anchored directly below Date aligned to Date's left edge.
            double tw = GetMeasuredWidth(TimeWidget);
            double th = GetMeasuredHeight(TimeWidget);

            bool hasDate = DateWidget.Visibility == Visibility.Visible;
            double dw = hasDate ? GetMeasuredWidth(DateWidget) : 0;
            double dh = hasDate ? GetMeasuredHeight(DateWidget) : 0;

            bool hasBattery = BatteryWidget.Visibility == Visibility.Visible;
            double bw = hasBattery ? GetMeasuredWidth(BatteryWidget) : 0;
            double bh = hasBattery ? GetMeasuredHeight(BatteryWidget) : 0;

            bool hasTimer = TimerWidget.Visibility == Visibility.Visible;
            double mrw = hasTimer ? GetMeasuredWidth(TimerWidget) : 0;
            double mrh = hasTimer ? GetMeasuredHeight(TimerWidget) : 0;

            // 4-DIP spacing scale: tight lockup between Time -> Date -> left-aligned Battery.
            double timeDateStep = _currentMetrics.TimeDateGap - (WidgetInnerPaddingDip * 1.4);
            double dateBatteryStep = -4.0; // Compensates for 10-DIP inner widget padding on both widgets (~16 DIP visual gap)
            double timerStep = 14.0;

            double groupHeight = th
                + (hasDate ? timeDateStep + dh : 0)
                + (hasBattery ? dateBatteryStep + bh : 0)
                + (hasTimer ? timerStep + mrh : 0);

            double minTop = inset + _currentMetrics.ChromeRowMinHeight - WidgetInnerPaddingDip;
            double maxTop = Math.Max(minTop, ch - inset - _currentMetrics.ChromeRowMinHeight - groupHeight + WidgetInnerPaddingDip);
            double startTop = Math.Clamp(((ch - groupHeight) / 2.0) - _currentMetrics.ClockVerticalOffset, minTop, maxTop);

            double timeLeft = Math.Round((cw - tw) / 2.0);
            Canvas.SetLeft(TimeWidget, timeLeft);
            Canvas.SetTop(TimeWidget, Math.Round(startTop));

            double dateLeft = hasDate ? Math.Round((cw - dw) / 2.0) : timeLeft;
            double cursorY = startTop + th;
            if (hasDate)
            {
                cursorY += timeDateStep;
                Canvas.SetLeft(DateWidget, dateLeft);
                Canvas.SetTop(DateWidget, Math.Round(cursorY));
                cursorY += dh;
            }

            if (hasBattery)
            {
                // Align Battery directly below Date on its left-most edge (or Time's left edge if Date is hidden).
                double batteryLeft = Math.Max(safeMargin, dateLeft);
                cursorY += dateBatteryStep;
                Canvas.SetLeft(BatteryWidget, Math.Round(batteryLeft));
                Canvas.SetTop(BatteryWidget, Math.Round(cursorY));
                cursorY += bh;
            }

            if (hasTimer)
            {
                cursorY += timerStep;
                Canvas.SetLeft(TimerWidget, Math.Round((cw - mrw) / 2.0));
                Canvas.SetTop(TimerWidget, Math.Round(cursorY));
            }
        }
        else
        {
            PlaceCustomWidget(TimeWidget, _viewModel.Layout.Time, cw, ch, safeMargin);
            if (DateWidget.Visibility == Visibility.Visible)
            {
                PlaceCustomWidget(DateWidget, _viewModel.Layout.Date, cw, ch, safeMargin);
            }

            if (BatteryWidget.Visibility == Visibility.Visible)
            {
                PlaceCustomWidget(BatteryWidget, _viewModel.Layout.Battery, cw, ch, safeMargin);
            }

            if (TimerWidget.Visibility == Visibility.Visible)
            {
                PlaceCustomWidget(TimerWidget, _viewModel.Layout.Timer, cw, ch, safeMargin);
            }
        }
    }

    private static void PlaceCustomWidget(
        EditableCanvasWidget widget,
        ElementLayout layout,
        double canvasW,
        double canvasH,
        double safeMargin)
    {
        double w = GetMeasuredWidth(widget);
        double h = GetMeasuredHeight(widget);
        CanvasPlacement pos = CanvasLayoutMath.ComputeClampedPlacement(canvasW, canvasH, w, h, safeMargin, layout);
        Canvas.SetLeft(widget, pos.Left);
        Canvas.SetTop(widget, pos.Top);
    }

    private static double GetMeasuredWidth(FrameworkElement el)
    {
        if (el.IsArrangeValid && el.ActualWidth > 0)
        {
            return el.ActualWidth;
        }

        el.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return el.DesiredSize.Width;
    }

    private static double GetMeasuredHeight(FrameworkElement el)
    {
        if (el.IsArrangeValid && el.ActualHeight > 0)
        {
            return el.ActualHeight;
        }

        el.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return el.DesiredSize.Height;
    }

    private double GetCanvasWidth() => WidgetCanvas.ActualWidth > 0 ? WidgetCanvas.ActualWidth : (ActualWidth > 0 ? ActualWidth : Width);
    private double GetCanvasHeight() => WidgetCanvas.ActualHeight > 0 ? WidgetCanvas.ActualHeight : (ActualHeight > 0 ? ActualHeight : Height);
    private static double GetSafeCanvasCoord(double value, double fallback) => double.IsNaN(value) ? fallback : value;

    // =========================================================================
    // Overlays, Transient Chrome, and Accessibility Focus Management
    // =========================================================================
    private void UpdateOverlayVisibility(
        UIElement overlay,
        TranslateTransform panelTransform,
        UIElement returnFocusTarget,
        bool open,
        Action focusFirstControl)
    {
        if (open)
        {
            ShowTransientChrome();
            _chromeHideTimer.Stop();

            overlay.Visibility = Visibility.Visible;
            AnimateOverlay(overlay, panelTransform, entering: true);

            Dispatcher.BeginInvoke(DispatcherPriority.Input, focusFirstControl);
        }
        else
        {
            bool hadFocus = overlay.IsKeyboardFocusWithin;
            AnimateOverlay(overlay, panelTransform, entering: false, onCompleted: () =>
            {
                bool stillOpen = (overlay == SettingsOverlayRoot && _viewModel.IsSettingsOpen)
                                 || (overlay == TimerOverlayRoot && _viewModel.IsTimerPanelOpen);
                if (!stillOpen)
                {
                    overlay.Visibility = Visibility.Collapsed;
                }
            });

            if (hadFocus)
            {
                // Return focus to the opener button so keyboard users never lose orientation (WCAG/ui-ux-pro-max dialog-focus).
                returnFocusTarget.Focus();
            }

            ScheduleChromeAutoHide();
        }
    }

    private void ShowFeedbackToast(string message)
    {
        _toastHideTimer.Stop();
        FeedbackToastText.Text = message;
        FeedbackToast.Visibility = Visibility.Visible;

        if (!SystemParameters.ClientAreaAnimation)
        {
            FeedbackToast.BeginAnimation(OpacityProperty, null);
            FeedbackToastTransform.BeginAnimation(TranslateTransform.YProperty, null);
            FeedbackToast.Opacity = 1.0;
            FeedbackToastTransform.Y = 0.0;
        }
        else
        {
            FeedbackToastTransform.Y = -8.0;
            FeedbackToastTransform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation
            {
                To = 0.0,
                Duration = new Duration(OverlayEnterDuration),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            });
            FeedbackToast.BeginAnimation(OpacityProperty, new DoubleAnimation
            {
                To = 1.0,
                Duration = new Duration(OverlayEnterDuration),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            });
        }

        _toastHideTimer.Start();
    }

    private void OnToastHideTimerTick(object? sender, EventArgs e)
    {
        _toastHideTimer.Stop();
        if (!SystemParameters.ClientAreaAnimation)
        {
            FeedbackToast.Opacity = 0.0;
            FeedbackToast.Visibility = Visibility.Collapsed;
            return;
        }

        var fade = new DoubleAnimation
        {
            To = 0.0,
            Duration = new Duration(OverlayExitDuration),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
        };
        fade.Completed += (_, _) =>
        {
            if (!_toastHideTimer.IsEnabled)
            {
                FeedbackToast.Visibility = Visibility.Collapsed;
            }
        };
        FeedbackToast.BeginAnimation(OpacityProperty, fade);
    }

    private void FocusSettingsInitialControl()
    {
        if (_viewModel.IsSettingsOpen)
        {
            if (_viewModel.Use24HourFormat)
            {
                Format24HourOption.Focus();
            }
            else
            {
                Format12HourOption.Focus();
            }
        }
    }

    private void FocusTimerInitialControl()
    {
        if (_viewModel.IsTimerPanelOpen)
        {
            TimerStartPauseButton.Focus();
        }
    }

    private void ShowTransientChrome()
    {
        if (!_isChromeVisible)
        {
            _isChromeVisible = true;
            AnimateOpacity(TransientChromeBar, 1.0);
            UpdateTimerInlineActionsState();
        }

        ScheduleChromeAutoHide();
    }

    private void ScheduleChromeAutoHide()
    {
        _chromeHideTimer.Stop();

        if (_viewModel.IsSettingsOpen
            || _viewModel.IsTimerPanelOpen
            || _viewModel.IsEditMode
            || _isPointerOverChrome
            || TransientChromeBar.IsKeyboardFocusWithin)
        {
            return;
        }

        _chromeHideTimer.Start();
    }

    private void OnChromeHideTimerTick(object? sender, EventArgs e)
    {
        _chromeHideTimer.Stop();

        if (_viewModel.IsSettingsOpen
            || _viewModel.IsTimerPanelOpen
            || _viewModel.IsEditMode
            || _isPointerOverChrome
            || TransientChromeBar.IsKeyboardFocusWithin)
        {
            return;
        }

        _isChromeVisible = false;
        AnimateOpacity(TransientChromeBar, 0.0);
        UpdateTimerInlineActionsState();
    }

    private void UpdateTimerInlineActionsState()
    {
        _viewModel.ShowTimerInlineActions = _isChromeVisible
            && !_viewModel.IsEditMode
            && !_viewModel.IsSettingsOpen
            && !_viewModel.IsTimerPanelOpen;
    }

    private static void AnimateOverlay(UIElement overlay, TranslateTransform transform, bool entering, Action? onCompleted = null)
    {
        double targetOpacity = entering ? 1.0 : 0.0;
        double targetY = entering ? 0.0 : 6.0;

        if (!SystemParameters.ClientAreaAnimation)
        {
            overlay.BeginAnimation(OpacityProperty, null);
            transform.BeginAnimation(TranslateTransform.YProperty, null);
            overlay.Opacity = targetOpacity;
            transform.Y = 0.0;
            onCompleted?.Invoke();
            return;
        }

        TimeSpan duration = entering ? OverlayEnterDuration : OverlayExitDuration;
        IEasingFunction ease = entering
            ? new QuadraticEase { EasingMode = EasingMode.EaseOut }
            : new QuadraticEase { EasingMode = EasingMode.EaseIn };

        if (entering)
        {
            transform.Y = 10.0;
        }

        transform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation
        {
            To = targetY,
            Duration = new Duration(duration),
            EasingFunction = ease
        });

        var opacityAnim = new DoubleAnimation
        {
            To = targetOpacity,
            Duration = new Duration(duration),
            EasingFunction = ease
        };
        if (onCompleted is not null)
        {
            opacityAnim.Completed += (_, _) => onCompleted();
        }

        overlay.BeginAnimation(OpacityProperty, opacityAnim);
    }

    private static void AnimateOpacity(UIElement element, double targetOpacity, Action? onCompleted = null)
    {
        if (!SystemParameters.ClientAreaAnimation)
        {
            element.BeginAnimation(OpacityProperty, null);
            element.Opacity = targetOpacity;
            onCompleted?.Invoke();
            return;
        }

        TimeSpan duration = targetOpacity > 0.5 ? OverlayEnterDuration : OverlayExitDuration;
        var animation = new DoubleAnimation
        {
            To = targetOpacity,
            Duration = new Duration(duration),
            EasingFunction = new QuadraticEase { EasingMode = targetOpacity > 0.5 ? EasingMode.EaseOut : EasingMode.EaseIn }
        };

        if (onCompleted is not null)
        {
            animation.Completed += (_, _) => onCompleted();
        }

        element.BeginAnimation(OpacityProperty, animation);
    }

    private static void TryEnableDarkTitleBar(IntPtr hwnd)
    {
        try
        {
            int useDark = 1;
            int hr = NativeDisplayMethods.DwmSetWindowAttribute(
                hwnd,
                NativeDisplayMethods.DwmwaUseImmersiveDarkMode,
                ref useDark,
                Marshal.SizeOf<int>());

            if (hr != 0)
            {
                NativeDisplayMethods.DwmSetWindowAttribute(
                    hwnd,
                    NativeDisplayMethods.DwmwaUseImmersiveDarkModeLegacy,
                    ref useDark,
                    Marshal.SizeOf<int>());
            }
        }
        catch
        {
            // Ignore on Windows builds that do not support dark title bar attribute.
        }
    }
}
