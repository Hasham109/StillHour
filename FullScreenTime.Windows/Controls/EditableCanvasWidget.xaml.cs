using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using FullScreenTime.Windows.Models;

namespace FullScreenTime.Windows.Controls;

public sealed class WidgetDragEventArgs(CanvasElementId elementId, double totalDeltaX, double totalDeltaY) : EventArgs
{
    public CanvasElementId ElementId { get; } = elementId;
    public double TotalDeltaX { get; } = totalDeltaX;
    public double TotalDeltaY { get; } = totalDeltaY;
}

public sealed class WidgetResizeEventArgs(
    CanvasElementId elementId,
    double totalDeltaX,
    double totalDeltaY,
    double horizontalSign,
    double verticalSign) : EventArgs
{
    public CanvasElementId ElementId { get; } = elementId;
    public double TotalDeltaX { get; } = totalDeltaX;
    public double TotalDeltaY { get; } = totalDeltaY;
    public double HorizontalSign { get; } = horizontalSign;
    public double VerticalSign { get; } = verticalSign;
}

[ContentProperty(nameof(WidgetContent))]
public partial class EditableCanvasWidget : UserControl
{
    public static readonly DependencyProperty ElementIdProperty =
        DependencyProperty.Register(nameof(ElementId), typeof(CanvasElementId), typeof(EditableCanvasWidget), new PropertyMetadata(CanvasElementId.Time));

    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(EditableCanvasWidget), new PropertyMetadata(string.Empty, OnDescriptorChanged));

    public static readonly DependencyProperty IsEditModeProperty =
        DependencyProperty.Register(nameof(IsEditMode), typeof(bool), typeof(EditableCanvasWidget), new PropertyMetadata(false, OnEditModeChanged));

    public static readonly DependencyProperty IsSelectedProperty =
        DependencyProperty.Register(nameof(IsSelected), typeof(bool), typeof(EditableCanvasWidget), new PropertyMetadata(false));

    public static readonly DependencyProperty ScalePercentTextProperty =
        DependencyProperty.Register(nameof(ScalePercentText), typeof(string), typeof(EditableCanvasWidget), new PropertyMetadata("100%", OnDescriptorChanged));

    public static readonly DependencyProperty WidgetContentProperty =
        DependencyProperty.Register(nameof(WidgetContent), typeof(object), typeof(EditableCanvasWidget), new PropertyMetadata(null));

    private static readonly DependencyPropertyKey IsContentInteractivePropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsContentInteractive), typeof(bool), typeof(EditableCanvasWidget), new PropertyMetadata(true));

    public static readonly DependencyProperty IsContentInteractiveProperty = IsContentInteractivePropertyKey.DependencyProperty;

    private bool _isDragging;
    private bool _isResizing;
    private Point _pointerOriginInCanvas;
    private double _resizeSignX;
    private double _resizeSignY;

    public event EventHandler<CanvasElementId>? WidgetSelected;
    public event EventHandler<CanvasElementId>? DragStarted;
    public event EventHandler<WidgetDragEventArgs>? DragMoved;
    public event EventHandler<CanvasElementId>? DragCompleted;
    public event EventHandler<CanvasElementId>? ResizeStarted;
    public event EventHandler<WidgetResizeEventArgs>? ResizeMoved;
    public event EventHandler<CanvasElementId>? ResizeCompleted;

    public EditableCanvasWidget()
    {
        InitializeComponent();
        GotKeyboardFocus += OnWidgetGotKeyboardFocus;
    }

    public CanvasElementId ElementId
    {
        get => (CanvasElementId)GetValue(ElementIdProperty);
        set => SetValue(ElementIdProperty, value);
    }

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public bool IsEditMode
    {
        get => (bool)GetValue(IsEditModeProperty);
        set => SetValue(IsEditModeProperty, value);
    }

    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    public string ScalePercentText
    {
        get => (string)GetValue(ScalePercentTextProperty);
        set => SetValue(ScalePercentTextProperty, value);
    }

    public object? WidgetContent
    {
        get => GetValue(WidgetContentProperty);
        set => SetValue(WidgetContentProperty, value);
    }

    public bool IsContentInteractive
    {
        get => (bool)GetValue(IsContentInteractiveProperty);
        private set => SetValue(IsContentInteractivePropertyKey, value);
    }

    private static void OnEditModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is EditableCanvasWidget widget)
        {
            widget.IsContentInteractive = !(bool)e.NewValue;
            widget.UpdateAccessibleName();
        }
    }

    private static void OnDescriptorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is EditableCanvasWidget widget)
        {
            widget.UpdateAccessibleName();
        }
    }

    private void UpdateAccessibleName()
    {
        if (IsEditMode)
        {
            AutomationProperties.SetName(this, $"{Label} layout widget, {ScalePercentText} scale. Drag or use arrow keys to move, plus or minus to resize.");
        }
        else
        {
            AutomationProperties.SetName(this, string.Empty);
        }
    }

    private void OnWidgetGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (IsEditMode)
        {
            WidgetSelected?.Invoke(this, ElementId);
        }
    }

    private IInputElement GetCoordinateReference()
    {
        if (VisualTreeHelper.GetParent(this) is IInputElement parent)
        {
            return parent;
        }

        return Window.GetWindow(this) ?? (IInputElement)this;
    }

    private void OnDragSurfaceMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!IsEditMode)
        {
            return;
        }

        Focus();
        WidgetSelected?.Invoke(this, ElementId);

        _isDragging = true;
        _pointerOriginInCanvas = e.GetPosition(GetCoordinateReference());
        SelectionFrame.CaptureMouse();
        DragStarted?.Invoke(this, ElementId);
        e.Handled = true;
    }

    private void OnDragSurfaceMouseMove(object sender, MouseEventArgs e)
    {
        if (!_isDragging)
        {
            return;
        }

        Point current = e.GetPosition(GetCoordinateReference());
        DragMoved?.Invoke(this, new WidgetDragEventArgs(
            ElementId,
            current.X - _pointerOriginInCanvas.X,
            current.Y - _pointerOriginInCanvas.Y));
        e.Handled = true;
    }

    private void OnDragSurfaceMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDragging)
        {
            return;
        }

        _isDragging = false;
        if (SelectionFrame.IsMouseCaptured)
        {
            SelectionFrame.ReleaseMouseCapture();
        }

        DragCompleted?.Invoke(this, ElementId);
        e.Handled = true;
    }

    private void OnDragSurfaceLostMouseCapture(object sender, MouseEventArgs e)
    {
        if (_isDragging)
        {
            _isDragging = false;
            DragCompleted?.Invoke(this, ElementId);
        }
    }

    private void OnResizeHandleMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (!IsEditMode || sender is not FrameworkElement handle)
        {
            return;
        }

        ParseSigns(handle.Tag as string, out _resizeSignX, out _resizeSignY);
        Focus();
        WidgetSelected?.Invoke(this, ElementId);

        _isResizing = true;
        _pointerOriginInCanvas = e.GetPosition(GetCoordinateReference());
        handle.CaptureMouse();
        ResizeStarted?.Invoke(this, ElementId);
        e.Handled = true;
    }

    private void OnResizeHandleMouseMove(object sender, MouseEventArgs e)
    {
        if (!_isResizing)
        {
            return;
        }

        Point current = e.GetPosition(GetCoordinateReference());
        ResizeMoved?.Invoke(this, new WidgetResizeEventArgs(
            ElementId,
            current.X - _pointerOriginInCanvas.X,
            current.Y - _pointerOriginInCanvas.Y,
            _resizeSignX,
            _resizeSignY));
        e.Handled = true;
    }

    private void OnResizeHandleMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isResizing)
        {
            return;
        }

        _isResizing = false;
        if (sender is UIElement handle && handle.IsMouseCaptured)
        {
            handle.ReleaseMouseCapture();
        }

        ResizeCompleted?.Invoke(this, ElementId);
        e.Handled = true;
    }

    private void OnResizeHandleLostCapture(object sender, MouseEventArgs e)
    {
        if (_isResizing)
        {
            _isResizing = false;
            ResizeCompleted?.Invoke(this, ElementId);
        }
    }

    private static void ParseSigns(string? tag, out double sx, out double sy)
    {
        sx = 1;
        sy = 1;
        if (string.IsNullOrWhiteSpace(tag))
        {
            return;
        }

        string[] parts = tag.Split(',');
        if (parts.Length == 2)
        {
            double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out sx);
            double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out sy);
        }
    }
}
