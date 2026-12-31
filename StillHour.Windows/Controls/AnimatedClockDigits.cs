using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using StillHour.Windows.Models;

namespace StillHour.Windows.Controls;

/// <summary>
/// Displays a multi-character clock or timer string as individual animated digit cells
/// (Split-Flap, Roller Slide, Calm Crossfade, or Still) with zero horizontal jitter.
/// </summary>
public sealed class AnimatedClockDigits : StackPanel
{
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
            nameof(Text),
            typeof(string),
            typeof(AnimatedClockDigits),
            new PropertyMetadata(string.Empty, OnTextChanged));

    public static readonly DependencyProperty ClockFontFamilyProperty =
        DependencyProperty.Register(
            nameof(ClockFontFamily),
            typeof(FontFamily),
            typeof(AnimatedClockDigits),
            new PropertyMetadata(new FontFamily("Segoe UI Variable Display, Segoe UI"), OnStylePropertyChanged));

    public static readonly DependencyProperty FontSizeProperty =
        DependencyProperty.Register(
            nameof(FontSize),
            typeof(double),
            typeof(AnimatedClockDigits),
            new PropertyMetadata(148.0, OnStylePropertyChanged));

    public static readonly DependencyProperty FontWeightProperty =
        DependencyProperty.Register(
            nameof(FontWeight),
            typeof(FontWeight),
            typeof(AnimatedClockDigits),
            new PropertyMetadata(FontWeights.SemiBold, OnStylePropertyChanged));

    public static readonly DependencyProperty ForegroundProperty =
        DependencyProperty.Register(
            nameof(Foreground),
            typeof(Brush),
            typeof(AnimatedClockDigits),
            new PropertyMetadata(Brushes.White, OnStylePropertyChanged));

    public static readonly DependencyProperty MotionStyleProperty =
        DependencyProperty.Register(
            nameof(MotionStyle),
            typeof(ClockMotionStyle),
            typeof(AnimatedClockDigits),
            new PropertyMetadata(ClockMotionStyle.SplitFlap, OnStylePropertyChanged));

    private string _lastShapeSignature = string.Empty;

    public AnimatedClockDigits()
    {
        Orientation = Orientation.Horizontal;
        VerticalAlignment = VerticalAlignment.Center;
        HorizontalAlignment = HorizontalAlignment.Center;
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public FontFamily ClockFontFamily
    {
        get => (FontFamily)GetValue(ClockFontFamilyProperty);
        set => SetValue(ClockFontFamilyProperty, value);
    }

    public double FontSize
    {
        get => (double)GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    public FontWeight FontWeight
    {
        get => (FontWeight)GetValue(FontWeightProperty);
        set => SetValue(FontWeightProperty, value);
    }

    public Brush Foreground
    {
        get => (Brush)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public ClockMotionStyle MotionStyle
    {
        get => (ClockMotionStyle)GetValue(MotionStyleProperty);
        set => SetValue(MotionStyleProperty, value);
    }

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is AnimatedClockDigits panel)
        {
            panel.SyncCells(animateChanges: true);
        }
    }

    private static void OnStylePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is AnimatedClockDigits panel)
        {
            panel.ApplyStylesToCells();
        }
    }

    private void SyncCells(bool animateChanges)
    {
        string text = Text ?? string.Empty;
        string signature = BuildShapeSignature(text);

        if (!string.Equals(signature, _lastShapeSignature, StringComparison.Ordinal))
        {
            _lastShapeSignature = signature;
            Children.Clear();

            foreach (char ch in text)
            {
                var cell = new AnimatedDigitCell(isColon: ch == ':');
                Children.Add(cell);
            }

            ApplyStylesToCells();
            animateChanges = false;
        }

        for (int i = 0; i < text.Length && i < Children.Count; i++)
        {
            if (Children[i] is AnimatedDigitCell cell)
            {
                cell.SetCharacter(text[i].ToString(), MotionStyle, animateChanges);
            }
        }
    }

    private void ApplyStylesToCells()
    {
        FontFamily family = ClockFontFamily ?? new FontFamily("Segoe UI Variable Display, Segoe UI");
        Brush brush = Foreground ?? Brushes.White;

        foreach (UIElement child in Children)
        {
            if (child is AnimatedDigitCell cell)
            {
                cell.ApplyStyle(family, FontSize, FontWeight, brush, MotionStyle);
            }
        }
    }

    private static string BuildShapeSignature(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        Span<char> chars = stackalloc char[text.Length];
        for (int i = 0; i < text.Length; i++)
        {
            chars[i] = text[i] == ':' ? ':' : 'D';
        }

        return new string(chars);
    }
}
