using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using FullScreenTime.Windows.Models;

namespace FullScreenTime.Windows.Controls;

public partial class TimerDisplay : UserControl
{
    public static readonly DependencyProperty SnapshotProperty =
        DependencyProperty.Register(
            nameof(Snapshot),
            typeof(TimerSnapshot),
            typeof(TimerDisplay),
            new PropertyMetadata(null, OnSnapshotChanged));

    public static readonly DependencyProperty DigitFontSizeProperty =
        DependencyProperty.Register(nameof(DigitFontSize), typeof(double), typeof(TimerDisplay), new PropertyMetadata(48.0));

    public static readonly DependencyProperty CaptionFontSizeProperty =
        DependencyProperty.Register(nameof(CaptionFontSize), typeof(double), typeof(TimerDisplay), new PropertyMetadata(14.0));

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

    public double CaptionFontSize
    {
        get => (double)GetValue(CaptionFontSizeProperty);
        set => SetValue(CaptionFontSizeProperty, value);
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
        }
    }
}
