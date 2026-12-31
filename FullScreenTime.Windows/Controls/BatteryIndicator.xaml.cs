using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using FullScreenTime.Windows.Models;

namespace FullScreenTime.Windows.Controls;

public partial class BatteryIndicator : UserControl
{
    public static readonly DependencyProperty StatusProperty =
        DependencyProperty.Register(
            nameof(Status),
            typeof(BatteryStatus),
            typeof(BatteryIndicator),
            new PropertyMetadata(BatteryStatus.CreateUnavailable(), OnStatusChanged));

    public BatteryIndicator()
    {
        InitializeComponent();
        AutomationProperties.SetName(this, Status.AccessibleDescription);
    }

    public BatteryStatus Status
    {
        get => (BatteryStatus)GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    private static void OnStatusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is BatteryIndicator indicator && e.NewValue is BatteryStatus status)
        {
            AutomationProperties.SetName(indicator, status.AccessibleDescription);
        }
    }
}
