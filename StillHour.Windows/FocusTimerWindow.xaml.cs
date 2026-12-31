using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using StillHour.Windows.Models;
using StillHour.Windows.Native;
using StillHour.Windows.Services;
using StillHour.Windows.ViewModels;

namespace StillHour.Windows;

public partial class FocusTimerWindow : Window
{
    private static readonly TimeSpan TransientTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan FadeDuration = TimeSpan.FromMilliseconds(150);
    private const double PointerWakeThresholdDip = 4.0;

    public static readonly DependencyProperty DigitFontSizeProperty =
        DependencyProperty.Register(nameof(DigitFontSize), typeof(double), typeof(FocusTimerWindow), new PropertyMetadata(156.0));

    public static readonly DependencyProperty SevenSegmentDigitHeightProperty =
        DependencyProperty.Register(nameof(SevenSegmentDigitHeight), typeof(double), typeof(FocusTimerWindow), new PropertyMetadata(118.0));

    public static readonly DependencyProperty CaptionFontSizeProperty =
        DependencyProperty.Register(nameof(CaptionFontSize), typeof(double), typeof(FocusTimerWindow), new PropertyMetadata(24.0));

    public static readonly DependencyProperty RailWidthProperty =
        DependencyProperty.Register(nameof(RailWidth), typeof(double), typeof(FocusTimerWindow), new PropertyMetadata(320.0));

    public static readonly DependencyProperty RailProgressWidthProperty =
        DependencyProperty.Register(nameof(RailProgressWidth), typeof(double), typeof(FocusTimerWindow), new PropertyMetadata(0.0));

    public static readonly DependencyProperty SafeInsetProperty =
        DependencyProperty.Register(nameof(SafeInset), typeof(Thickness), typeof(FocusTimerWindow), new PropertyMetadata(new Thickness(32)));

    public static readonly DependencyProperty FocusFullScreenButtonLabelProperty =
        DependencyProperty.Register(nameof(FocusFullScreenButtonLabel), typeof(string), typeof(FocusTimerWindow), new PropertyMetadata("Exit full screen"));

    private readonly MainViewModel _viewModel;
    private readonly DispatcherTimer _hideTimer;

    private HwndSource? _hwndSource;
    private Point? _lastPointerPosition;
    private bool _isFullScreen;
    private bool _isPointerOverControls;
    private bool _isControlsVisible;

    public FocusTimerWindow(MainViewModel viewModel, bool startFullScreen)
    {
        InitializeComponent();

        _viewModel = viewModel;
        _isFullScreen = startFullScreen;
        DataContext = _viewModel;

        _hideTimer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher)
        {
            Interval = TransientTimeout
        };
        _hideTimer.Tick += OnHideTimerTick;

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        PreviewKeyDown += OnWindowPreviewKeyDown;
        PreviewMouseMove += OnWindowPreviewMouseMove;
        SizeChanged += OnWindowSizeChanged;
        StateChanged += OnWindowStateChanged;
        Loaded += OnWindowLoaded;
    }

    public double DigitFontSize
    {
        get => (double)GetValue(DigitFontSizeProperty);
        set => SetValue(DigitFontSizeProperty, value);
    }

    public double SevenSegmentDigitHeight
    {
        get => (double)GetValue(SevenSegmentDigitHeightProperty);
        set => SetValue(SevenSegmentDigitHeightProperty, value);
    }

    public double CaptionFontSize
    {
        get => (double)GetValue(CaptionFontSizeProperty);
        set => SetValue(CaptionFontSizeProperty, value);
    }

    public double RailWidth
    {
        get => (double)GetValue(RailWidthProperty);
        set => SetValue(RailWidthProperty, value);
    }

    public double RailProgressWidth
    {
        get => (double)GetValue(RailProgressWidthProperty);
        set => SetValue(RailProgressWidthProperty, value);
    }

    public Thickness SafeInset
    {
        get => (Thickness)GetValue(SafeInsetProperty);
        set => SetValue(SafeInsetProperty, value);
    }

    public string FocusFullScreenButtonLabel
    {
        get => (string)GetValue(FocusFullScreenButtonLabelProperty);
        set => SetValue(FocusFullScreenButtonLabelProperty, value);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _hwndSource = PresentationSource.FromVisual(this) as HwndSource;
        if (_hwndSource is not null)
        {
            TryEnableDarkTitleBar(_hwndSource.Handle);
        }

        ApplyWindowMode(_isFullScreen);
    }

    private void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        UpdateLayoutMetrics();
        _lastPointerPosition = Mouse.GetPosition(this);
        ShowTransientControls();
    }

    protected override void OnClosed(EventArgs e)
    {
        _hideTimer.Stop();
        _hideTimer.Tick -= OnHideTimerTick;
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        base.OnClosed(e);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.TimerSnapshot))
        {
            UpdateProgressRail();
        }
        else if (e.PropertyName is nameof(MainViewModel.AlwaysOnTop))
        {
            Topmost = _viewModel.AlwaysOnTop;
        }
    }

    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if ((Keyboard.Modifiers & (ModifierKeys.Alt | ModifierKeys.Control | ModifierKeys.Windows)) != ModifierKeys.None)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.F11:
                ApplyWindowMode(!_isFullScreen);
                ShowTransientControls();
                e.Handled = true;
                break;

            case Key.Escape:
                if (_isFullScreen)
                {
                    ApplyWindowMode(enterFullScreen: false);
                    ShowTransientControls();
                }
                else
                {
                    Close();
                }
                e.Handled = true;
                break;

            case Key.Space:
                if (Keyboard.FocusedElement is not System.Windows.Controls.Primitives.ButtonBase)
                {
                    _viewModel.TimerToggleStartPauseCommand.Execute(null);
                    e.Handled = true;
                }
                break;

            case Key.R:
                _viewModel.TimerResetCommand.Execute(null);
                e.Handled = true;
                break;
        }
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
        ShowTransientControls();
    }

    private void OnWindowSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (WindowState == WindowState.Minimized || e.NewSize.Width < 120 || e.NewSize.Height < 120)
        {
            return;
        }

        UpdateLayoutMetrics();
    }

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized)
        {
            return;
        }

        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, UpdateLayoutMetrics);
    }

    private void OnToggleFullScreenClick(object sender, RoutedEventArgs e)
    {
        ApplyWindowMode(!_isFullScreen);
        ShowTransientControls();
    }

    private void OnBackToClockClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void OnControlsMouseEnter(object sender, MouseEventArgs e)
    {
        _isPointerOverControls = true;
        ShowTransientControls();
    }

    private void OnControlsMouseLeave(object sender, MouseEventArgs e)
    {
        _isPointerOverControls = false;
        ScheduleHide();
    }

    private void OnControlsGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        ShowTransientControls();
    }

    private void OnControlsLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        ScheduleHide();
    }

    private void UpdateLayoutMetrics()
    {
        if (WindowState == WindowState.Minimized)
        {
            return;
        }

        double w = ActualWidth > 0 ? ActualWidth : Width;
        double h = ActualHeight > 0 ? ActualHeight : Height;
        if (w <= 1 || h <= 1)
        {
            return;
        }

        double inset = (w < 680 || h < 440) ? 16.0 : (w < 1024 || h < 620) ? 24.0 : 32.0;
        SafeInset = new Thickness(inset);

        double usableW = Math.Max(220.0, w - (inset * 2.0) - 32.0);
        double usableH = Math.Max(140.0, h - (inset * 2.0) - 96.0);

        // Fit up to 8 characters (HH:MM:SS) cleanly without clipping.
        double digitSize = Math.Clamp(Math.Min(usableW / 5.2, usableH * 0.42), 42.0, 220.0);
        DigitFontSize = Math.Round(digitSize, 1);
        SevenSegmentDigitHeight = Math.Round(digitSize * 0.78, 1);
        CaptionFontSize = Math.Round(Math.Clamp(digitSize * 0.17, 14.0, 32.0), 1);
        RailWidth = Math.Round(Math.Clamp(digitSize * 2.8, 140.0, 480.0));
        UpdateProgressRail();
    }

    private void UpdateProgressRail()
    {
        double ratio = Math.Clamp(_viewModel.TimerSnapshot.ProgressRatio, 0.0, 1.0);
        RailProgressWidth = ratio <= 0.0 ? 0.0 : Math.Max(2.0, Math.Round(RailWidth * ratio, 1));
    }

    private void ApplyWindowMode(bool enterFullScreen)
    {
        _isFullScreen = enterFullScreen;
        FocusFullScreenButtonLabel = enterFullScreen ? "Exit full screen" : "Full screen";
        Topmost = _viewModel.AlwaysOnTop;

        if (enterFullScreen)
        {
            WindowState = WindowState.Normal;
            ResizeMode = ResizeMode.NoResize;
            WindowStyle = WindowStyle.None;

            MonitorInfo? monitor = _viewModel.SelectedMonitor ?? DisplayMonitorService.ResolveMonitor(_viewModel.Monitors, null);
            if (_hwndSource is not null && monitor is not null && monitor.PixelWidth > 0 && monitor.PixelHeight > 0)
            {
                IntPtr zOrder = _viewModel.AlwaysOnTop ? NativeDisplayMethods.HwndTopMost : NativeDisplayMethods.HwndNoTopMost;
                uint flags = NativeDisplayMethods.SwpFrameChanged | NativeDisplayMethods.SwpShowWindow | NativeDisplayMethods.SwpNoOwnerZOrder;
                NativeDisplayMethods.SetWindowPos(_hwndSource.Handle, zOrder, monitor.PixelLeft, monitor.PixelTop, monitor.PixelWidth, monitor.PixelHeight, flags);
            }
            else
            {
                WindowState = WindowState.Maximized;
            }
        }
        else
        {
            WindowStyle = WindowStyle.SingleBorderWindow;
            ResizeMode = ResizeMode.CanResize;
            WindowState = WindowState.Normal;

            MonitorInfo? monitor = _viewModel.SelectedMonitor ?? DisplayMonitorService.ResolveMonitor(_viewModel.Monitors, null);
            if (monitor is not null && monitor.WorkPixelWidth > 0 && monitor.WorkPixelHeight > 0)
            {
                DpiScale dpi = VisualTreeHelper.GetDpi(this);
                double scaleX = dpi.DpiScaleX > 0 ? dpi.DpiScaleX : 1.0;
                double scaleY = dpi.DpiScaleY > 0 ? dpi.DpiScaleY : 1.0;

                double ww = monitor.WorkPixelWidth / scaleX;
                double wh = monitor.WorkPixelHeight / scaleY;
                Width = Math.Clamp(ww * 0.78, MinWidth, 1080.0);
                Height = Math.Clamp(wh * 0.78, MinHeight, 680.0);
                Left = (monitor.WorkPixelLeft / scaleX) + Math.Max(0, (ww - Width) / 2.0);
                Top = (monitor.WorkPixelTop / scaleY) + Math.Max(0, (wh - Height) / 2.0);
            }

            if (_hwndSource is not null)
            {
                TryEnableDarkTitleBar(_hwndSource.Handle);
            }
        }

        UpdateLayoutMetrics();
    }

    private void ShowTransientControls()
    {
        if (!_isControlsVisible)
        {
            _isControlsVisible = true;
            AnimateControlsOpacity(1.0);
        }

        ScheduleHide();
    }

    private void ScheduleHide()
    {
        _hideTimer.Stop();
        if (_isPointerOverControls || TransientControlsBar.IsKeyboardFocusWithin)
        {
            return;
        }

        _hideTimer.Start();
    }

    private void OnHideTimerTick(object? sender, EventArgs e)
    {
        _hideTimer.Stop();
        if (_isPointerOverControls || TransientControlsBar.IsKeyboardFocusWithin)
        {
            return;
        }

        _isControlsVisible = false;
        AnimateControlsOpacity(0.0);
    }

    private void AnimateControlsOpacity(double target)
    {
        if (!SystemParameters.ClientAreaAnimation)
        {
            TransientControlsBar.BeginAnimation(OpacityProperty, null);
            TransientControlsBar.Opacity = target;
            return;
        }

        TransientControlsBar.BeginAnimation(OpacityProperty, new DoubleAnimation
        {
            To = target,
            Duration = new Duration(FadeDuration),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        });
    }

    private static void TryEnableDarkTitleBar(IntPtr hwnd)
    {
        try
        {
            int useDark = 1;
            int hr = NativeDisplayMethods.DwmSetWindowAttribute(hwnd, NativeDisplayMethods.DwmwaUseImmersiveDarkMode, ref useDark, Marshal.SizeOf<int>());
            if (hr != 0)
            {
                NativeDisplayMethods.DwmSetWindowAttribute(hwnd, NativeDisplayMethods.DwmwaUseImmersiveDarkModeLegacy, ref useDark, Marshal.SizeOf<int>());
            }
        }
        catch
        {
            // Ignore on older Windows builds.
        }
    }
}
