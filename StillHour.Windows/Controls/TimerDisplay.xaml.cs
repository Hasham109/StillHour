using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using StillHour.Windows.Models;

namespace StillHour.Windows.Controls;

public partial class TimerDisplay : UserControl
{
    public static readonly DependencyProperty SnapshotProperty =
        DependencyProperty.Register(
            nameof(Snapshot),
            typeof(TimerSnapshot),
            typeof(TimerDisplay),
            new PropertyMetadata(null, OnSnapshotChanged));

    public static readonly DependencyProperty DigitFontSizeProperty =
        DependencyProperty.Register(
            nameof(DigitFontSize),
            typeof(double),
            typeof(TimerDisplay),
            new PropertyMetadata(48.0, OnDigitFontSizeChanged));

    public static readonly DependencyProperty RailWidthProperty =
        DependencyProperty.Register(nameof(RailWidth), typeof(double), typeof(TimerDisplay), new PropertyMetadata(168.0));

    public static readonly DependencyProperty RailProgressWidthProperty =
        DependencyProperty.Register(nameof(RailProgressWidth), typeof(double), typeof(TimerDisplay), new PropertyMetadata(0.0));

    public static readonly DependencyProperty CaptionFontSizeProperty =
        DependencyProperty.Register(nameof(CaptionFontSize), typeof(double), typeof(TimerDisplay), new PropertyMetadata(14.0));

    public static readonly DependencyProperty ClockFontFamilyProperty =
        DependencyProperty.Register(
            nameof(ClockFontFamily),
            typeof(FontFamily),
            typeof(TimerDisplay),
            new PropertyMetadata(new FontFamily("Segoe UI Variable Display, Segoe UI Variable, Segoe UI")));

    public static readonly DependencyProperty IsSevenSegmentProperty =
        DependencyProperty.Register(nameof(IsSevenSegment), typeof(bool), typeof(TimerDisplay), new PropertyMetadata(false));

    public static readonly DependencyProperty SevenSegmentHeightProperty =
        DependencyProperty.Register(nameof(SevenSegmentHeight), typeof(double), typeof(TimerDisplay), new PropertyMetadata(38.0));

    public static readonly DependencyProperty SevenSegmentSlantDegreesProperty =
        DependencyProperty.Register(nameof(SevenSegmentSlantDegrees), typeof(double), typeof(TimerDisplay), new PropertyMetadata(0.0));

    public static readonly DependencyProperty SegmentWeightProperty =
        DependencyProperty.Register(nameof(SegmentWeight), typeof(FontWeight), typeof(TimerDisplay), new PropertyMetadata(FontWeights.SemiBold));

    public static readonly DependencyProperty ShowInlineActionsProperty =
        DependencyProperty.Register(nameof(ShowInlineActions), typeof(bool), typeof(TimerDisplay), new PropertyMetadata(false));

    public static readonly DependencyProperty ToggleStartPauseCommandProperty =
        DependencyProperty.Register(nameof(ToggleStartPauseCommand), typeof(ICommand), typeof(TimerDisplay), new PropertyMetadata(null));

    public static readonly DependencyProperty ResetCommandProperty =
        DependencyProperty.Register(nameof(ResetCommand), typeof(ICommand), typeof(TimerDisplay), new PropertyMetadata(null));

    public static readonly DependencyProperty AddOneMinuteCommandProperty =
        DependencyProperty.Register(nameof(AddOneMinuteCommand), typeof(ICommand), typeof(TimerDisplay), new PropertyMetadata(null));

    public TimerDisplay()
    {
        InitializeComponent();
    }

    public TimerSnapshot? Snapshot
    {
        get => (TimerSnapshot?)GetValue(SnapshotProperty);
        set => SetValue(SnapshotProperty, value);
    }

    public double DigitFontSize
    {
        get => (double)GetValue(DigitFontSizeProperty);
        set => SetValue(DigitFontSizeProperty, value);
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

    public double CaptionFontSize
    {
        get => (double)GetValue(CaptionFontSizeProperty);
        set => SetValue(CaptionFontSizeProperty, value);
    }

    public FontFamily ClockFontFamily
    {
        get => (FontFamily)GetValue(ClockFontFamilyProperty);
        set => SetValue(ClockFontFamilyProperty, value);
    }

    public bool IsSevenSegment
    {
        get => (bool)GetValue(IsSevenSegmentProperty);
        set => SetValue(IsSevenSegmentProperty, value);
    }

    public double SevenSegmentHeight
    {
        get => (double)GetValue(SevenSegmentHeightProperty);
        set => SetValue(SevenSegmentHeightProperty, value);
    }

    public double SevenSegmentSlantDegrees
    {
        get => (double)GetValue(SevenSegmentSlantDegreesProperty);
        set => SetValue(SevenSegmentSlantDegreesProperty, value);
    }

    public FontWeight SegmentWeight
    {
        get => (FontWeight)GetValue(SegmentWeightProperty);
        set => SetValue(SegmentWeightProperty, value);
    }

    public bool ShowInlineActions
    {
        get => (bool)GetValue(ShowInlineActionsProperty);
        set => SetValue(ShowInlineActionsProperty, value);
    }

    public ICommand? ToggleStartPauseCommand
    {
        get => (ICommand?)GetValue(ToggleStartPauseCommandProperty);
        set => SetValue(ToggleStartPauseCommandProperty, value);
    }

    public ICommand? ResetCommand
    {
        get => (ICommand?)GetValue(ResetCommandProperty);
        set => SetValue(ResetCommandProperty, value);
    }

    public ICommand? AddOneMinuteCommand
    {
        get => (ICommand?)GetValue(AddOneMinuteCommandProperty);
        set => SetValue(AddOneMinuteCommandProperty, value);
    }

    private static void OnSnapshotChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TimerDisplay display && e.NewValue is TimerSnapshot snapshot)
        {
            AutomationProperties.SetName(display, snapshot.AccessibleDescription);
            display.UpdateRailWidths();
        }
    }

    private static void OnDigitFontSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TimerDisplay display)
        {
            display.UpdateRailWidths();
        }
    }

    private void UpdateRailWidths()
    {
        double rail = Math.Round(Math.Clamp(DigitFontSize * 3.1, 88.0, 320.0));
        RailWidth = rail;

        double ratio = Snapshot is not null ? Math.Clamp(Snapshot.ProgressRatio, 0.0, 1.0) : 0.0;
        RailProgressWidth = ratio <= 0.0 ? 0.0 : Math.Max(1.5, Math.Round(rail * ratio, 1));
    }
}
