using System.Reflection;
using Keen.Game2.Client.GameSystems.CameraSystems;
using Keen.Game2.Client.GameSystems.PlayerControl.PlayerInput.InputHandlers;
using Keen.Game2.Client.UI.HUD.Movement;
using Keen.Game2.Simulation.WorldObjects.Characters;
using Keen.Game2.Simulation.WorldObjects.CubeBlocks;
using Keen.VRage.Core;
using Keen.VRage.Core.Game.Data;
using Keen.VRage.DCS.Components;
using Keen.VRage.Physics.Data;
using SE2Core;
using MathVector3 = Keen.VRage.Library.Mathematics.Vector3;
using MathVector3D = Keen.VRage.Library.Mathematics.Vector3D;

namespace VelocityVector.Game;

/// <summary>
/// Seat lifecycle + shared Movement HUD tick for cockpit and jetpack velocity markers.
/// Drawing lives in Overlay / Projection.
/// </summary>
internal static class VelocityMarkers
{
    private const float ZeroOpacitySpeed = 1f;
    private const float FullOpacitySpeed = 10f;

    // --- Session (Harmony-facing) ---
    /// <summary>FieldInfo for CockpitInputHandlerComponent._observedBlock.</summary>
    private static FieldInfo? ObservedBlockField;

    /// <summary>Seated cockpit block — projection origin while Movement HUD targets the grid.</summary>
    private static CubeBlockComponent? _cockpitBlock;

    public static void Declare(Feature f)
    {
        ObservedBlockField = f.NeedField(typeof(CockpitInputHandlerComponent), "_observedBlock");

        // Seat lifecycle: remember cockpit block for origin; clear + hide on leave.
        f.Postfix(typeof(CockpitInputHandlerComponent), "Activate", typeof(VelocityMarkers), nameof(ActivatePostfix));
        f.Postfix(typeof(CockpitInputHandlerComponent), "Deactivate", typeof(VelocityMarkers), nameof(DeactivatePostfix));
        // Shared per-frame path for cockpit (grid target) and jetpack (character target).
        f.Postfix(typeof(MovementHUDScreenViewModel), "Update", typeof(VelocityMarkers), nameof(MovementHudUpdatePostfix));
    }

    private static void ActivatePostfix(CockpitInputHandlerComponent __instance)
    {
        _cockpitBlock = ObservedBlockField?.GetValue(__instance) as CubeBlockComponent;
    }

    private static void DeactivatePostfix(CockpitInputHandlerComponent __instance)
    {
        _cockpitBlock = null;
        Overlay.Hide();
    }

    private static void MovementHudUpdatePostfix(MovementHUDScreenViewModel __instance)
    {
        var target = Bind.ReadAs<Entity>(__instance, "TargetEntity|_targetEntity");
        var cameraEntity = Bind.ReadAs<Entity>(__instance, "CameraEntity|<CameraEntity>k__BackingField");
        var camera = cameraEntity?.TryGet<CameraComponent>();
        if (target == null || camera == null)
            return;

        var status = target.TryGet<CharacterStatusProviderComponent>();
        if (status != null)
        {
            // On foot: only while jetpack is enabled.
            if (status.IsJetpackEnabled && target.Data.TryGet(out RigidBodyData charBody))
                UpdateMarkers(camera, target.Data.GetWorldTransform().Position, charBody.LinearVelocity);
            else
                Overlay.Hide();
            return;
        }

        // Cockpit: Movement HUD targets the grid entity. Velocity from grid; origin from seated cockpit block.
        // Grid.Entity (not Grid): TargetEntity is the grid Entity; Grid is CubeGridComponent.
        var cockpit = _cockpitBlock;
        var grid = cockpit?.Grid;
        bool seatedOnHudTarget = grid != null && ReferenceEquals(grid.Entity, target);
        if (cockpit != null && seatedOnHudTarget && target.Data.TryGet(out RigidBodyData gridBody))
            UpdateMarkers(camera, cockpit.Data.GetWorldTransform().Position, gridBody.LinearVelocity);
        else
            Overlay.Hide();
    }

    private static void UpdateMarkers(CameraComponent camera, MathVector3D origin, MathVector3 velocity)
    {
        float speed = MathF.Sqrt(velocity.LengthSquared());
        double opacity = Math.Clamp(
            (speed - ZeroOpacitySpeed) / (FullOpacitySpeed - ZeroOpacitySpeed), 0.0, 1.0);
        if (opacity <= 0)
        {
            Overlay.Hide();
            return;
        }

        MathVector3 velDir = velocity / speed;
        Overlay.EnsureAttached();
        Overlay.Place(camera, origin, velDir, opacity);
    }
}
