using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Keen.Game2.Client.GameSystems.CameraSystems;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Data;
using SE2Core;
using AvPath = Avalonia.Controls.Shapes.Path;
using MathVector3 = Keen.VRage.Library.Mathematics.Vector3;
using MathVector3D = Keen.VRage.Library.Mathematics.Vector3D;

namespace VelocityVector.Game;

/// <summary>
/// MainWindow canvas overlay: attach, hide, place glyphs. White = +velocity; gray X = −velocity.
/// </summary>
internal static class Overlay
{
    // Design size at 1080px reference: midpoint of stock nose (4) and target (0.02×1080) diameters.
    private const double GyroDesignMin = 1080.0;
    private const double CircleDiameterDesign = (0.02 * GyroDesignMin + 4.0) * 0.5;
    private const double Stroke = 1.0;
    private const double Arm = 11.0;

    // --- Overlay lifecycle ---
    private static bool _attachPending;
    private static Canvas? _overlay;

    // --- Glyph UI state ---
    // One Path per glyph so Opacity applies to the whole marker (per-primitive opacity stacks).
    // IsVisible + Opacity are both set: IsVisible skips layout work when off; Opacity is the fade.
    // Dropping either reintroduces flicker or stacked-primitive fade bugs.
    private static AvPath? _forwardGlyph;
    private static AvPath? _reverseGlyph;
    private static TranslateTransform? _forwardTx;
    private static TranslateTransform? _reverseTx;
    private static double _circleRadius = CircleDiameterDesign * 0.5;
    private static double _forwardHalf = Arm + CircleDiameterDesign * 0.5;
    private static double _reverseHalf = CircleDiameterDesign * 0.5;

    // --- Once / frame guards ---
    /// <summary>Skip UI posts every walking frame when already hidden.</summary>
    private static bool _markersVisible;

    // Lazy: avoid Avalonia brushes in a static ctor (type load can run off the UI / engine thread).
    private static IBrush? _reverseStroke;
    private static IBrush ReverseStroke =>
        _reverseStroke ??= new SolidColorBrush(Color.FromRgb(178, 178, 178));

    internal static void EnsureAttached()
    {
        if (_overlay != null || _attachPending)
            return;
        _attachPending = true;
        RunOnUi(Attach);
    }

    internal static void Hide()
    {
        if (!_markersVisible)
            return;
        _markersVisible = false;

        RunOnUi(() =>
        {
            if (_forwardGlyph != null)
            {
                _forwardGlyph.IsVisible = false;
                _forwardGlyph.Opacity = 0;
            }
            if (_reverseGlyph != null)
            {
                _reverseGlyph.IsVisible = false;
                _reverseGlyph.Opacity = 0;
            }
        });
    }

    internal static void Place(
        CameraComponent camera, MathVector3D origin, MathVector3 velDir, double opacity)
    {
        var fwdTx = _forwardTx;
        var revTx = _reverseTx;
        var fwdGlyph = _forwardGlyph;
        var revGlyph = _reverseGlyph;
        var overlay = _overlay;
        if (fwdTx == null || revTx == null || fwdGlyph == null || revGlyph == null || overlay == null)
            return;

        MathVector3 reverseDir = -velDir;

        RunOnUi(() =>
        {
            double w = overlay.Bounds.Width;
            double h = overlay.Bounds.Height;
            if (w < 2 || h < 2)
                return;

            Canvas? gyro = Projection.ResolveGyroCanvas(overlay);
            WorldTransform camWt = camera.Data.GetWorldTransform();
            bool showFwd = Projection.TryProject(
                camera, camWt, origin, velDir, overlay, gyro, w, h, _forwardHalf, out double fx, out double fy);
            bool showRev = Projection.TryProject(
                camera, camWt, origin, reverseDir, overlay, gyro, w, h, _reverseHalf, out double rx, out double ry);

            if (showFwd)
            {
                fwdTx.X = fx;
                fwdTx.Y = fy;
            }
            if (showRev)
            {
                revTx.X = rx;
                revTx.Y = ry;
            }

            fwdGlyph.IsVisible = showFwd && opacity > 0;
            fwdGlyph.Opacity = showFwd ? opacity : 0;
            revGlyph.IsVisible = showRev && opacity > 0;
            revGlyph.Opacity = showRev ? opacity : 0;
            _markersVisible = fwdGlyph.IsVisible || revGlyph.IsVisible;
        });
    }

    private static void RunOnUi(Action action)
    {
        if (Dispatcher.UIThread.CheckAccess())
            action();
        else
            Dispatcher.UIThread.Post(action);
    }

    private static void Attach()
    {
        _attachPending = false;
        if (_overlay != null)
            return;

        try
        {
            var app = Application.Current;
            if (app?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop
                || desktop.MainWindow is not Window window)
                return;

            var overlay = new Canvas
            {
                IsHitTestVisible = false,
                ClipToBounds = true,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
            };

            _forwardTx = new TranslateTransform();
            _reverseTx = new TranslateTransform();
            _forwardGlyph = BuildForwardGlyph();
            _reverseGlyph = BuildReverseGlyph();
            overlay.Children.Add(_forwardGlyph);
            overlay.Children.Add(_reverseGlyph);

            void SyncSize()
            {
                if (overlay.Parent is not Visual parent)
                    return;
                var b = parent.Bounds;
                if (b.Width <= 1 || b.Height <= 1)
                    return;

                overlay.Width = b.Width;
                overlay.Height = b.Height;
                double scale = Math.Min(b.Width, b.Height) / GyroDesignMin;
                double r = CircleDiameterDesign * scale * 0.5;
                if (Math.Abs(r - _circleRadius) > 0.25)
                    RebuildGlyphs(overlay, r);
            }

            if (window.Content is Panel panel)
            {
                panel.Children.Add(overlay);
                panel.SizeChanged += (_, _) => SyncSize();
            }
            else
            {
                var grid = new Grid();
                var old = window.Content as Control;
                window.Content = grid;
                if (old != null)
                    grid.Children.Add(old);
                grid.Children.Add(overlay);
                grid.SizeChanged += (_, _) => SyncSize();
            }

            overlay.AttachedToVisualTree += (_, _) => SyncSize();
            Dispatcher.UIThread.Post(SyncSize, DispatcherPriority.Loaded);

            _overlay = overlay;
            Log.Write("Velocity markers attached to MainWindow overlay.");
        }
        catch (Exception ex)
        {
            Log.Write($"Velocity marker overlay attach failed: {ex.Message}");
        }
    }

    private static void RebuildGlyphs(Canvas overlay, double circleRadius)
    {
        _circleRadius = circleRadius;
        _forwardHalf = Arm + circleRadius;
        _reverseHalf = circleRadius;

        bool fwdVis = _forwardGlyph?.IsVisible ?? false;
        bool revVis = _reverseGlyph?.IsVisible ?? false;
        double fwdOp = _forwardGlyph?.Opacity ?? 0;
        double revOp = _reverseGlyph?.Opacity ?? 0;
        double fx = _forwardTx?.X ?? 0;
        double fy = _forwardTx?.Y ?? 0;
        double rx = _reverseTx?.X ?? 0;
        double ry = _reverseTx?.Y ?? 0;

        if (_forwardGlyph != null)
            overlay.Children.Remove(_forwardGlyph);
        if (_reverseGlyph != null)
            overlay.Children.Remove(_reverseGlyph);

        _forwardTx = new TranslateTransform { X = fx, Y = fy };
        _reverseTx = new TranslateTransform { X = rx, Y = ry };
        _forwardGlyph = BuildForwardGlyph();
        _reverseGlyph = BuildReverseGlyph();
        _forwardGlyph.IsVisible = fwdVis;
        _forwardGlyph.Opacity = fwdOp;
        _reverseGlyph.IsVisible = revVis;
        _reverseGlyph.Opacity = revOp;
        overlay.Children.Add(_forwardGlyph);
        overlay.Children.Add(_reverseGlyph);
    }

    private static AvPath BuildForwardGlyph()
    {
        double size = 2 * (Arm + _circleRadius);
        return new AvPath
        {
            Width = size,
            Height = size,
            Data = BuildForwardGeometry(),
            Stroke = Brushes.White,
            StrokeThickness = Stroke,
            Fill = Brushes.Transparent,
            IsHitTestVisible = false,
            RenderTransform = _forwardTx,
            IsVisible = false,
            Opacity = 0,
        };
    }

    private static AvPath BuildReverseGlyph()
    {
        double size = 2 * _circleRadius;
        return new AvPath
        {
            Width = size,
            Height = size,
            Data = BuildReverseGeometry(),
            Stroke = ReverseStroke,
            StrokeThickness = Stroke,
            Fill = Brushes.Transparent,
            IsHitTestVisible = false,
            RenderTransform = _reverseTx,
            IsVisible = false,
            Opacity = 0,
        };
    }

    private static StreamGeometry BuildForwardGeometry()
    {
        // Center inset by Arm so stem/side arms stay inside the path bounds.
        double r = _circleRadius;
        double c = Arm + r;
        var g = new StreamGeometry();
        using var ctx = g.Open();
        ctx.BeginFigure(new Point(c + r, c), isFilled: false);
        ctx.ArcTo(new Point(c - r, c), new Size(r, r), 0, true, SweepDirection.Clockwise);
        ctx.ArcTo(new Point(c + r, c), new Size(r, r), 0, true, SweepDirection.Clockwise);
        ctx.EndFigure(true);
        ctx.BeginFigure(new Point(c, c - r), isFilled: false);
        ctx.LineTo(new Point(c, c - r - Arm));
        ctx.EndFigure(false);
        ctx.BeginFigure(new Point(c - r - Arm, c), isFilled: false);
        ctx.LineTo(new Point(c - r, c));
        ctx.EndFigure(false);
        ctx.BeginFigure(new Point(c + r, c), isFilled: false);
        ctx.LineTo(new Point(c + r + Arm, c));
        ctx.EndFigure(false);
        return g;
    }

    private static StreamGeometry BuildReverseGeometry()
    {
        double r = _circleRadius;
        double inset = r / Math.Sqrt(2.0);
        var g = new StreamGeometry();
        using var ctx = g.Open();
        ctx.BeginFigure(new Point(2 * r, r), isFilled: false);
        ctx.ArcTo(new Point(0, r), new Size(r, r), 0, true, SweepDirection.Clockwise);
        ctx.ArcTo(new Point(2 * r, r), new Size(r, r), 0, true, SweepDirection.Clockwise);
        ctx.EndFigure(true);
        ctx.BeginFigure(new Point(r - inset, r - inset), isFilled: false);
        ctx.LineTo(new Point(r + inset, r + inset));
        ctx.EndFigure(false);
        ctx.BeginFigure(new Point(r + inset, r - inset), isFilled: false);
        ctx.LineTo(new Point(r - inset, r + inset));
        ctx.EndFigure(false);
        return g;
    }
}
