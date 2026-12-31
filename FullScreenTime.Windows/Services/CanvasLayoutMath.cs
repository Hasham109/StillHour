using FullScreenTime.Windows.Models;

namespace FullScreenTime.Windows.Services;

public readonly record struct CanvasPlacement(double Left, double Top);

public readonly record struct DragSnapResult(
    double NormalizedCenterX,
    double NormalizedCenterY,
    bool SnappedToVerticalCenterGuide,
    bool SnappedToHorizontalCenterGuide);

/// <summary>
/// Pure geometry helpers for clamping, dragging, magnetic guide snapping, and corner-resizing
/// interface widgets across arbitrary window and monitor dimensions.
/// </summary>
public static class CanvasLayoutMath
{
    public const double CenterSnapThresholdDip = 10.0;
    public const double QuarterSnapThresholdDip = 6.0;

    public static CanvasPlacement ComputeClampedPlacement(
        double canvasWidth,
        double canvasHeight,
        double elementWidth,
        double elementHeight,
        double safeMargin,
        ElementLayout layout)
    {
        double cw = Math.Max(1.0, canvasWidth);
        double ch = Math.Max(1.0, canvasHeight);
        double ew = Math.Max(0.0, elementWidth);
        double eh = Math.Max(0.0, elementHeight);
        double margin = Math.Max(0.0, safeMargin);

        double desiredLeft = (layout.CenterX * cw) - (ew / 2.0);
        double desiredTop = (layout.CenterY * ch) - (eh / 2.0);

        double maxLeft = Math.Max(margin, cw - margin - ew);
        double maxTop = Math.Max(margin, ch - margin - eh);
        double minLeft = Math.Min(margin, maxLeft);
        double minTop = Math.Min(margin, maxTop);

        double clampedLeft = Math.Clamp(desiredLeft, minLeft, maxLeft);
        double clampedTop = Math.Clamp(desiredTop, minTop, maxTop);

        return new CanvasPlacement(Math.Round(clampedLeft), Math.Round(clampedTop));
    }

    public static DragSnapResult ComputeDraggedCenter(
        double canvasWidth,
        double canvasHeight,
        double elementWidth,
        double elementHeight,
        double safeMargin,
        double proposedCenterXDip,
        double proposedCenterYDip,
        bool snapToGuides)
    {
        double cw = Math.Max(1.0, canvasWidth);
        double ch = Math.Max(1.0, canvasHeight);
        double halfW = Math.Max(0.0, elementWidth) / 2.0;
        double halfH = Math.Max(0.0, elementHeight) / 2.0;
        double margin = Math.Max(0.0, safeMargin);

        double minCenterX = Math.Min(cw / 2.0, margin + halfW);
        double maxCenterX = Math.Max(cw / 2.0, cw - margin - halfW);
        double minCenterY = Math.Min(ch / 2.0, margin + halfH);
        double maxCenterY = Math.Max(ch / 2.0, ch - margin - halfH);

        double cx = Math.Clamp(proposedCenterXDip, minCenterX, maxCenterX);
        double cy = Math.Clamp(proposedCenterYDip, minCenterY, maxCenterY);

        bool snappedV = false;
        bool snappedH = false;

        if (snapToGuides)
        {
            double midX = cw / 2.0;
            double midY = ch / 2.0;

            if (Math.Abs(cx - midX) <= CenterSnapThresholdDip)
            {
                cx = midX;
                snappedV = true;
            }
            else if (Math.Abs(cx - (cw * 0.25)) <= QuarterSnapThresholdDip)
            {
                cx = cw * 0.25;
            }
            else if (Math.Abs(cx - (cw * 0.75)) <= QuarterSnapThresholdDip)
            {
                cx = cw * 0.75;
            }

            if (Math.Abs(cy - midY) <= CenterSnapThresholdDip)
            {
                cy = midY;
                snappedH = true;
            }
            else if (Math.Abs(cy - (ch * 0.25)) <= QuarterSnapThresholdDip)
            {
                cy = ch * 0.25;
            }
            else if (Math.Abs(cy - (ch * 0.75)) <= QuarterSnapThresholdDip)
            {
                cy = ch * 0.75;
            }

            cx = Math.Clamp(cx, minCenterX, maxCenterX);
            cy = Math.Clamp(cy, minCenterY, maxCenterY);
        }

        return new DragSnapResult(
            NormalizedCenterX: Math.Clamp(cx / cw, 0.0, 1.0),
            NormalizedCenterY: Math.Clamp(cy / ch, 0.0, 1.0),
            SnappedToVerticalCenterGuide: snappedV,
            SnappedToHorizontalCenterGuide: snappedH);
    }

    public static double ComputeResizedScale(
        double startScale,
        double deltaX,
        double deltaY,
        double horizontalSign,
        double verticalSign,
        double referenceSizeDip = 180.0)
    {
        double basis = Math.Max(80.0, referenceSizeDip);
        // Project corner drag outward along the handle diagonal so pulling outward grows and pushing inward shrinks.
        double outwardProjection = ((deltaX * horizontalSign) + (deltaY * verticalSign)) * 0.5;
        double deltaScale = outwardProjection / basis;
        return Math.Round(Math.Clamp(startScale + deltaScale, ElementLayout.MinScale, ElementLayout.MaxScale), 3);
    }
}
