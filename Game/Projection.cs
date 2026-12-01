using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Keen.Game2.Client.GameSystems.CameraSystems;
using Keen.Game2.Client.UI.HUD.Cockpit;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.Library.Mathematics;
using MathVector2 = Keen.VRage.Library.Mathematics.Vector2;
using MathVector3 = Keen.VRage.Library.Mathematics.Vector3;
using MathVector3D = Keen.VRage.Library.Mathematics.Vector3D;

namespace VelocityVector.Game;

/// <summary>
/// World → overlay pixel projection, aligned with stock cockpit gyro reticles when possible.
/// </summary>
internal static class Projection
{
    private const float Far = 10000f;
    private const float BehindEps = 0.05f;

    // --- Cached UI lookup ---
    private static Canvas? _gyroCanvas;

    internal static Canvas? ResolveGyroCanvas(Canvas overlay)
    {
        if (_gyroCanvas != null && _gyroCanvas.GetVisualRoot() != null)
            return _gyroCanvas;

        Visual? root = overlay.GetVisualRoot() as Visual;
        if (root == null)
            return null;

        CockpitGyroScreen? screen = FindDescendant<CockpitGyroScreen>(root);
        _gyroCanvas = screen == null ? null : FindDescendant<Canvas>(screen);
        return _gyroCanvas;
    }

    /// <summary>
    /// Stock projection: WorldToProjected, X *= AspectRatio, hud=(x,-y), PlaceTransform on the
    /// gyro canvas, then map that point into the overlay for alignment with nose/target reticles.
    /// </summary>
    internal static bool TryProject(
        CameraComponent camera, WorldTransform camWt, MathVector3D origin, MathVector3 dir,
        Canvas overlay, Canvas? gyro, double overlayW, double overlayH, double half,
        out double x, out double y)
    {
        x = y = 0;
        if (MathVector3.Dot(dir, camWt.Orientation.GetForward()) <= BehindEps)
            return false;

        MathVector3D farPoint = origin + (MathVector3D)(dir * Far);
        MathVector3 projected = camera.WorldToProjected(in farPoint);
        projected.X *= camera.AspectRatio;
        if (!projected.IsValid())
            return false;

        var hud = new MathVector2(projected.X, 0f - projected.Y);

        if (gyro != null)
        {
            // Hidden gyro canvas can collapse Bounds — fall back to layout Width/Height / 1920×1080.
            double gw = gyro.Bounds.Width > 1 ? gyro.Bounds.Width : gyro.Width;
            double gh = gyro.Bounds.Height > 1 ? gyro.Bounds.Height : gyro.Height;
            if (double.IsNaN(gw) || gw < 1) gw = 1920;
            if (double.IsNaN(gh) || gh < 1) gh = 1080;

            double minHalf = 0.5 * Math.Min(gw, gh);
            double lx = gw * 0.5 + minHalf * hud.X;
            double ly = gh * 0.5 + minHalf * hud.Y;
            Point? inOverlay = gyro.TranslatePoint(new Point(lx, ly), overlay);
            if (inOverlay is Point p)
            {
                x = Math.Round(p.X - half);
                y = Math.Round(p.Y - half);
                return true;
            }
        }

        double minHalfFb = 0.5 * Math.Min(overlayW, overlayH);
        x = Math.Round(overlayW * 0.5 + minHalfFb * hud.X - half);
        y = Math.Round(overlayH * 0.5 + minHalfFb * hud.Y - half);
        return true;
    }

    private static T? FindDescendant<T>(Visual root) where T : Visual
    {
        if (root is T hit)
            return hit;
        foreach (var child in root.GetVisualChildren())
        {
            var found = FindDescendant<T>(child);
            if (found != null)
                return found;
        }
        return null;
    }
}
