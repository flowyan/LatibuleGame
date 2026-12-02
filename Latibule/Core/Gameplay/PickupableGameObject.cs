using Assimp;
using Engine;
using Engine.Core;
using Engine.Core.ComponentSystem;
using Engine.Data;
using Engine.Physics;
using Engine.Utilities;
using JoltPhysicsSharp;
using Latibule.Data.Sound;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using SDL3;
using Ray = Engine.Physics.Ray;

namespace Latibule.Core.Gameplay;

public class PickupableGameObject : GameObject
{
    public float Mass { get; set; } = 70f;
    public float Friction { get; set; } = 20f;
    public float LinearDamping { get; set; } = 0.5f;
    public float AngularDamping { get; set; } = 0.5f;

    internal const float BreakDistance = 3.5f; // how far it can lag behind the hold point
    internal const float FollowStrength = 15f;
    internal const float RotationStrength = 10f;
    internal const float MaxHoldSpeed = 15f;

    private bool _wasEDown;

    public override void OnLoad()
    {
        base.OnLoad();
        
        LatibuleEngine.Map.InteractableObjects.Add(this);
    }

    protected void CreatePhysicsBody(StaticCompoundShape shape)
    {
        using BodyCreationSettings creationSettings = new(
            shape,
            Transform.Position.ToNumerics(),
            Transform.Rotation.ToQuaternion(),
            MotionType.Dynamic,
            JoltPhysics.Layers.Moving
        );
        var massProperties = creationSettings.MassPropertiesOverride;
        massProperties.Mass = Mass;
        creationSettings.MassPropertiesOverride = massProperties;
        creationSettings.Friction = Friction;
        // creationSettings.LinearDamping = LinearDamping;
        // creationSettings.AngularDamping = AngularDamping;
        creationSettings.MotionQuality = MotionQuality.LinearCast;
        PhysicsBodyID = LatibuleEngine.Physics.BodyInterface.CreateAndAddBody(creationSettings, Activation.DontActivate);
    }

    public override void OnUpdateFrame(FrameEventArgs args)
    {
        base.OnUpdateFrame(args);
        if (PhysicsBodyID is not { } bodyId) return;

        var bodyInterface = LatibuleEngine.Physics.BodyInterface;
        // var isActive = bodyInterface.IsActive(bodyId);
        // if (!isActive) return;

        // physics drives the visuals
        Transform.Position = bodyInterface.GetPosition(bodyId).ToOpenTK();
        Transform.Rotation = bodyInterface.GetRotation(bodyId).ToOpenTKEulerDegrees();
    }
    
}