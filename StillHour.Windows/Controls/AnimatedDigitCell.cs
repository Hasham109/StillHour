using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using StillHour.Windows.Models;

namespace StillHour.Windows.Controls;

/// <summary>
/// Single character cell supporting Mechanical Split-Flap, Smooth Roller, Calm Crossfade,
/// and Still rendering, with zero horizontal layout shift and reduced-motion awareness.
/// </summary>
internal sealed class AnimatedDigitCell : Grid
{
    private static readonly Brush FlapCardBackground = CreateFrozenBrush(0xFF, 0x0C, 0x0C, 0x0C);
    private static readonly Brush FlapCardBorder = CreateFrozenBrush(0xFF, 0x22, 0x22, 0x22);
    private static readonly Brush FlapHingeBrush = CreateFrozenBrush(0xFF, 0x00, 0x00, 0x00);
    private static readonly Brush FlapShadowBrush = CreateFrozenBrush(0xFF, 0x00, 0x00, 0x00);

    private readonly bool _isColon;

    // Shared flat / roller / fade text elements
    private readonly TextBlock _primaryText;
    private readonly TextBlock _outgoingText;
    private readonly TranslateTransform _primaryTranslate = new();
    private readonly TranslateTransform _outgoingTranslate = new();

    // Split-flap card layers
    private readonly Border _flapShell;
    private readonly Grid _topBackHalf;
    private readonly Grid _bottomBackHalf;
    private readonly Grid _topFrontFlap;
    private readonly Grid _bottomFrontFlap;
    private readonly TextBlock _topBackText;
    private readonly TextBlock _bottomBackText;
    private readonly TextBlock _topFrontText;
    private readonly TextBlock _bottomFrontText;
    private readonly Border _topFrontShadow;
    private readonly Border _bottomFrontShadow;
    private readonly ScaleTransform _topFrontScale = new(1.0, 1.0);
    private readonly ScaleTransform _bottomFrontScale = new(1.0, 1.0);
    private readonly Border _hingeLine;

    private Storyboard? _colonStoryboard;
    private Storyboard? _activeTransition;
    private string _currentChar = string.Empty;

    public AnimatedDigitCell(bool isColon)
    {
        _isColon = isColon;
        ClipToBounds = true;
        SnapsToDevicePixels = true;
        UseLayoutRounding = true;

        // 1. Flat / Roller / Fade layers
        _outgoingText = CreateGlyphTextBlock();
        _outgoingText.Visibility = Visibility.Collapsed;
        _outgoingText.RenderTransform = _outgoingTranslate;

        _primaryText = CreateGlyphTextBlock();
        _primaryText.RenderTransform = _primaryTranslate;

        // 2. Split-Flap layers (only visible in SplitFlap mode for digit cells)
        _flapShell = new Border
        {
            Background = FlapCardBackground,
            BorderBrush = FlapCardBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            ClipToBounds = true,
            Visibility = Visibility.Collapsed
        };

        var flapStack = new Grid();

        _topBackText = CreateGlyphTextBlock();
        _bottomBackText = CreateGlyphTextBlock();
        _topFrontText = CreateGlyphTextBlock();
        _bottomFrontText = CreateGlyphTextBlock();

        _topFrontShadow = new Border { Background = FlapShadowBrush, Opacity = 0, IsHitTestVisible = false };
        _bottomFrontShadow = new Border { Background = FlapShadowBrush, Opacity = 0, IsHitTestVisible = false };

        _topBackHalf = new Grid { ClipToBounds = true };
        _topBackHalf.Children.Add(_topBackText);

        _bottomBackHalf = new Grid { ClipToBounds = true };
        _bottomBackHalf.Children.Add(_bottomBackText);

        _topFrontFlap = new Grid
        {
            ClipToBounds = true,
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = _topFrontScale,
            Visibility = Visibility.Collapsed
        };
        _topFrontFlap.Children.Add(_topFrontText);
        _topFrontFlap.Children.Add(_topFrontShadow);

        _bottomFrontFlap = new Grid
        {
            ClipToBounds = true,
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = _bottomFrontScale,
            Visibility = Visibility.Collapsed
        };
        _bottomFrontFlap.Children.Add(_bottomFrontText);
        _bottomFrontFlap.Children.Add(_bottomFrontShadow);

        _hingeLine = new Border
        {
            Height = 2,
            VerticalAlignment = VerticalAlignment.Center,
            Background = FlapHingeBrush,
            IsHitTestVisible = false
        };

        flapStack.Children.Add(_bottomBackHalf);
        flapStack.Children.Add(_topBackHalf);
        flapStack.Children.Add(_topFrontFlap);
        flapStack.Children.Add(_bottomFrontFlap);
        flapStack.Children.Add(_hingeLine);
        _flapShell.Child = flapStack;

        Children.Add(_flapShell);
        Children.Add(_outgoingText);
        Children.Add(_primaryText);

        SizeChanged += OnCellSizeChanged;
        Unloaded += (_, _) => StopAllAnimations();
    }

    public void ApplyStyle(
        FontFamily fontFamily,
        double fontSize,
        FontWeight fontWeight,
        Brush foreground,
        ClockMotionStyle motionStyle)
    {
        bool useFlapCard = !_isColon && motionStyle == ClockMotionStyle.SplitFlap;
        double cellWidth = _isColon
            ? Math.Round(fontSize * 0.28)
            : Math.Round(fontSize * (useFlapCard ? 0.66 : 0.58));
        double cellHeight = Math.Round(fontSize * (useFlapCard ? 1.18 : 1.14));

        Width = cellWidth;
        Height = cellHeight;

        double flapFontSize = useFlapCard ? Math.Round(fontSize * 0.88, 1) : fontSize;

        ConfigureTextBlock(_primaryText, fontFamily, flapFontSize, fontWeight, foreground);
        ConfigureTextBlock(_outgoingText, fontFamily, flapFontSize, fontWeight, foreground);
        ConfigureTextBlock(_topBackText, fontFamily, flapFontSize, fontWeight, foreground);
        ConfigureTextBlock(_bottomBackText, fontFamily, flapFontSize, fontWeight, foreground);
        ConfigureTextBlock(_topFrontText, fontFamily, flapFontSize, fontWeight, foreground);
        ConfigureTextBlock(_bottomFrontText, fontFamily, flapFontSize, fontWeight, foreground);

        if (useFlapCard)
        {
            _flapShell.Visibility = Visibility.Visible;
            _flapShell.CornerRadius = new CornerRadius(Math.Clamp(Math.Round(fontSize * 0.08), 5, 14));
            _flapShell.Margin = new Thickness(Math.Clamp(Math.Round(fontSize * 0.02), 1, 4), 0, Math.Clamp(Math.Round(fontSize * 0.02), 1, 4), 0);
            _hingeLine.Height = Math.Clamp(Math.Round(fontSize * 0.015), 1.5, 3.0);

            _primaryText.Visibility = Visibility.Collapsed;
            _outgoingText.Visibility = Visibility.Collapsed;
            UpdateHalfClips(cellWidth - (_flapShell.Margin.Left * 2.0) - 2.0, cellHeight - 2.0);
        }
        else
        {
            _flapShell.Visibility = Visibility.Collapsed;
            _primaryText.Visibility = Visibility.Visible;
        }

        UpdateColonPulse(motionStyle);
    }

    public void SetCharacter(string nextChar, ClockMotionStyle motionStyle, bool animate)
    {
        if (string.Equals(_currentChar, nextChar, StringComparison.Ordinal))
        {
            return;
        }

        string previous = _currentChar;
        _currentChar = nextChar;

        if (!animate || string.IsNullOrEmpty(previous) || _isColon || motionStyle == ClockMotionStyle.None || !SystemParameters.ClientAreaAnimation)
        {
            StopTransition();
            SetAllTexts(nextChar);
            _outgoingText.Visibility = Visibility.Collapsed;
            _topFrontFlap.Visibility = Visibility.Collapsed;
            _bottomFrontFlap.Visibility = Visibility.Collapsed;
            _primaryText.Opacity = 1.0;
            _primaryTranslate.Y = 0.0;
            return;
        }

        switch (motionStyle)
        {
            case ClockMotionStyle.SplitFlap:
                RunSplitFlapAnimation(previous, nextChar);
                break;

            case ClockMotionStyle.RollerSlide:
                RunRollerAnimation(previous, nextChar);
                break;

            case ClockMotionStyle.CalmFade:
                RunCalmFadeAnimation(nextChar);
                break;
        }
    }

    private void RunSplitFlapAnimation(string oldChar, string newChar)
    {
        StopTransition();

        // Back layers show the destination top and old bottom while the front flaps fold over.
        _topBackText.Text = newChar;
        _bottomBackText.Text = oldChar;
        _topFrontText.Text = oldChar;
        _bottomFrontText.Text = newChar;

        _topFrontScale.ScaleY = 1.0;
        _bottomFrontScale.ScaleY = 0.0;
        _topFrontShadow.Opacity = 0.0;
        _bottomFrontShadow.Opacity = 0.42;

        _topFrontFlap.Visibility = Visibility.Visible;
        _bottomFrontFlap.Visibility = Visibility.Collapsed;

        // Top half folds downward from its bottom edge (center of card) -> wait, ScaleY with center (0.5, 0.5) on a half-clipped Grid:
        // Because the Grid is full-height and clipped to top/bottom half, RenderTransformOrigin (0.5, 0.5) IS the exact center hinge line!
        var topFold = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(115))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
        };
        var topShade = new DoubleAnimation(0.0, 0.55, TimeSpan.FromMilliseconds(115))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
        };

        var bottomShow = new ObjectAnimationUsingKeyFrames();
        bottomShow.KeyFrames.Add(new DiscreteObjectKeyFrame(Visibility.Visible, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(115))));
        var topHide = new ObjectAnimationUsingKeyFrames();
        topHide.KeyFrames.Add(new DiscreteObjectKeyFrame(Visibility.Collapsed, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(115))));

        var bottomUnfold = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(130))
        {
            BeginTime = TimeSpan.FromMilliseconds(115),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        var bottomSettleShade = new DoubleAnimation(0.42, 0.0, TimeSpan.FromMilliseconds(130))
        {
            BeginTime = TimeSpan.FromMilliseconds(115),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };

        var sb = new Storyboard();
        Storyboard.SetTarget(topFold, _topFrontFlap);
        Storyboard.SetTargetProperty(topFold, new PropertyPath("RenderTransform.ScaleY"));
        Storyboard.SetTarget(topShade, _topFrontShadow);
        Storyboard.SetTargetProperty(topShade, new PropertyPath(OpacityProperty));
        Storyboard.SetTarget(topHide, _topFrontFlap);
        Storyboard.SetTargetProperty(topHide, new PropertyPath(VisibilityProperty));
        Storyboard.SetTarget(bottomShow, _bottomFrontFlap);
        Storyboard.SetTargetProperty(bottomShow, new PropertyPath(VisibilityProperty));
        Storyboard.SetTarget(bottomUnfold, _bottomFrontFlap);
        Storyboard.SetTargetProperty(bottomUnfold, new PropertyPath("RenderTransform.ScaleY"));
        Storyboard.SetTarget(bottomSettleShade, _bottomFrontShadow);
        Storyboard.SetTargetProperty(bottomSettleShade, new PropertyPath(OpacityProperty));

        sb.Children.Add(topFold);
        sb.Children.Add(topShade);
        sb.Children.Add(topHide);
        sb.Children.Add(bottomShow);
        sb.Children.Add(bottomUnfold);
        sb.Children.Add(bottomSettleShade);

        sb.Completed += (_, _) =>
        {
            _bottomBackText.Text = newChar;
            _topFrontFlap.Visibility = Visibility.Collapsed;
            _bottomFrontFlap.Visibility = Visibility.Collapsed;
        };

        _activeTransition = sb;
        sb.Begin();
    }

    private void RunRollerAnimation(string oldChar, string newChar)
    {
        StopTransition();

        double travel = Math.Max(14.0, Height * 0.34);
        _outgoingText.Text = oldChar;
        _outgoingText.Opacity = 1.0;
        _outgoingText.Visibility = Visibility.Visible;
        _outgoingTranslate.Y = 0.0;

        _primaryText.Text = newChar;
        _primaryText.Opacity = 0.0;
        _primaryTranslate.Y = travel;

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var duration = TimeSpan.FromMilliseconds(200);

        var outMove = new DoubleAnimation(0.0, -travel, duration) { EasingFunction = ease };
        var outFade = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(140)) { EasingFunction = ease };
        var inMove = new DoubleAnimation(travel, 0.0, duration) { EasingFunction = ease };
        var inFade = new DoubleAnimation(0.0, 1.0, duration) { EasingFunction = ease };

        var sb = new Storyboard();
        Storyboard.SetTarget(outMove, _outgoingText);
        Storyboard.SetTargetProperty(outMove, new PropertyPath("RenderTransform.Y"));
        Storyboard.SetTarget(outFade, _outgoingText);
        Storyboard.SetTargetProperty(outFade, new PropertyPath(OpacityProperty));
        Storyboard.SetTarget(inMove, _primaryText);
        Storyboard.SetTargetProperty(inMove, new PropertyPath("RenderTransform.Y"));
        Storyboard.SetTarget(inFade, _primaryText);
        Storyboard.SetTargetProperty(inFade, new PropertyPath(OpacityProperty));

        sb.Children.Add(outMove);
        sb.Children.Add(outFade);
        sb.Children.Add(inMove);
        sb.Children.Add(inFade);

        sb.Completed += (_, _) =>
        {
            _outgoingText.Visibility = Visibility.Collapsed;
            _primaryText.Opacity = 1.0;
            _primaryTranslate.Y = 0.0;
        };

        _activeTransition = sb;
        sb.Begin();
    }

    private void RunCalmFadeAnimation(string newChar)
    {
        StopTransition();
        _outgoingText.Visibility = Visibility.Collapsed;
        _primaryText.Text = newChar;
        _primaryTranslate.Y = 0.0;

        var fade = new DoubleAnimation(0.28, 1.0, TimeSpan.FromMilliseconds(170))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        var sb = new Storyboard();
        Storyboard.SetTarget(fade, _primaryText);
        Storyboard.SetTargetProperty(fade, new PropertyPath(OpacityProperty));
        sb.Children.Add(fade);

        _activeTransition = sb;
        sb.Begin();
    }

    private void UpdateColonPulse(ClockMotionStyle motionStyle)
    {
        if (!_isColon)
        {
            return;
        }

        bool shouldPulse = motionStyle != ClockMotionStyle.None && SystemParameters.ClientAreaAnimation;
        if (!shouldPulse)
        {
            _colonStoryboard?.Stop();
            _colonStoryboard = null;
            _primaryText.BeginAnimation(OpacityProperty, null);
            _primaryText.Opacity = 1.0;
            return;
        }

        if (_colonStoryboard is not null)
        {
            return;
        }

        var pulse = new DoubleAnimation(1.0, 0.34, TimeSpan.FromMilliseconds(1000))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };

        var sb = new Storyboard();
        Storyboard.SetTarget(pulse, _primaryText);
        Storyboard.SetTargetProperty(pulse, new PropertyPath(OpacityProperty));
        sb.Children.Add(pulse);
        _colonStoryboard = sb;
        sb.Begin();
    }

    private void OnCellSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_flapShell.Visibility == Visibility.Visible)
        {
            double innerW = Math.Max(1.0, e.NewSize.Width - (_flapShell.Margin.Left * 2.0) - 2.0);
            double innerH = Math.Max(2.0, e.NewSize.Height - 2.0);
            UpdateHalfClips(innerW, innerH);
        }
    }

    private void UpdateHalfClips(double innerW, double innerH)
    {
        double w = Math.Max(1.0, innerW);
        double h = Math.Max(2.0, innerH);
        double halfH = h / 2.0;

        var topClip = new RectangleGeometry(new Rect(0, 0, w, halfH));
        topClip.Freeze();
        var topClip2 = new RectangleGeometry(new Rect(0, 0, w, halfH));
        topClip2.Freeze();

        var bottomClip = new RectangleGeometry(new Rect(0, halfH, w, halfH));
        bottomClip.Freeze();
        var bottomClip2 = new RectangleGeometry(new Rect(0, halfH, w, halfH));
        bottomClip2.Freeze();

        _topBackHalf.Clip = topClip;
        _topFrontFlap.Clip = topClip2;
        _bottomBackHalf.Clip = bottomClip;
        _bottomFrontFlap.Clip = bottomClip2;
    }

    private void SetAllTexts(string ch)
    {
        _primaryText.Text = ch;
        _outgoingText.Text = ch;
        _topBackText.Text = ch;
        _bottomBackText.Text = ch;
        _topFrontText.Text = ch;
        _bottomFrontText.Text = ch;
    }

    private void StopTransition()
    {
        _activeTransition?.Stop();
        _activeTransition = null;
    }

    private void StopAllAnimations()
    {
        StopTransition();
        _colonStoryboard?.Stop();
        _colonStoryboard = null;
    }

    private static TextBlock CreateGlyphTextBlock() => new()
    {
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        TextAlignment = TextAlignment.Center
    };

    private static void ConfigureTextBlock(
        TextBlock tb,
        FontFamily fontFamily,
        double fontSize,
        FontWeight fontWeight,
        Brush foreground)
    {
        tb.FontFamily = fontFamily;
        tb.FontSize = Math.Max(12.0, fontSize);
        tb.FontWeight = fontWeight;
        tb.Foreground = foreground;
        Typography.SetNumeralAlignment(tb, FontNumeralAlignment.Tabular);
        Typography.SetNumeralStyle(tb, FontNumeralStyle.Lining);
    }

    private static SolidColorBrush CreateFrozenBrush(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }
}
