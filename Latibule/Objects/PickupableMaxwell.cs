using Engine;
using Engine.Components;
using Engine.Core;
using Engine.Core.ComponentSystem;
using Engine.Core.Types;
using Engine.Data;
using Engine.Data.Shaders;
using Engine.Physics;
using Engine.Utilities;
using JoltPhysicsSharp;
using Latibule.Core.Gameplay;
using Latibule.Data.Model;
using Latibule.Data.Texture;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using SDL3;
using Ray = Engine.Physics.Ray;
using NVector3 = System.Numerics.Vector3;
using NQuaternion = System.Numerics.Quaternion;

namespace Latibule.Objects;

public class PickupableMaxwell : PickupableGameObject, IPrefab
{
    public override void OnLoad()
    {
        base.OnLoad();

        var model = Asseteer.GetModel(Models.Misc.maxwell);

        WithComponents([
            new ShaderComponent(Asseteer.GetShader(EngineShaders.DefaultShader)),
            new TextureComponent(Asseteer.GetTextures([Textures.Models.Maxwell.maxwell, Textures.Models.Maxwell.whiskers])),
            new ModelRendererComponent(model),
        ]);
        
        CreatePhysicsBody(new StaticCompoundShape(PhysSettings.StaticCompoundShape(model, [1])));
    }

    private const float GrabRange = 3f;
    private const float HoldDistance = 2f;
    private const float BreakDistance = 2.5f; // how far it can lag behind the hold point
    private const float FollowStrength = 15f;
    private const float RotationStrength = 10f;
    private const float MaxHoldSpeed = 15f;

    private bool _isHeld;
    private bool _wasEDown;

    public override void OnUpdateFrame(FrameEventArgs args)
    {
        base.OnUpdateFrame(args);
        // if (PhysicsBodyID is not { } bodyId) return;
        //
        // var bodies = LatibuleEngine.Physics.BodyInterface;
        // var camera = LatibuleEngine.Camera;
        //
        // // physics drives the visuals
        // Transform.Position = bodies.GetPosition(bodyId).ToOpenTK();
        // Transform.Rotation = bodies.GetRotation(bodyId).ToOpenTKEulerDegrees();
        //
        // var isEDown = Input.IsKeyDown(SDL.Scancode.E);
        // var justPressed = isEDown && !_wasEDown;
        // _wasEDown = isEDown;
        //
        // if (!isEDown)
        // {
        //     SetHeld(false);
        //     return;
        // }
        //
        // if (justPressed)
        // {
        //     var ray = new Ray(camera.Position, camera.Direction);
        //
        //     if (TryIntersectPhysicsBody(ray, LatibuleEngine.Map.InteractableObjects, out var hitObject, out var hitPoint)
        //         && hitObject == this
        //         && Vector3.Distance(camera.Position, hitPoint) <= GrabRange)
        //         SetHeld(true);
        // }
        //
        // if (!_isHeld) return;
        //
        // var target = camera.Position + camera.Direction * HoldDistance;
        // var offset = target - Transform.Position;
        //
        // // stuck behind something: let go
        // if (offset.Length > BreakDistance)
        // {
        //     SetHeld(false);
        //     return;
        // }
        //
        // var velocity = offset * FollowStrength;
        // if (velocity.Length > MaxHoldSpeed)
        //     velocity = velocity.Normalized() * MaxHoldSpeed;
        //
        // // turn toward the player
        // var toCamera = camera.Position - Transform.Position;
        // var yaw = MathF.Atan2(toCamera.X, toCamera.Z) + MathF.PI;
        // var targetRotation = NQuaternion.CreateFromAxisAngle(NVector3.UnitY, yaw);
        // var delta = targetRotation * NQuaternion.Conjugate(bodies.GetRotation(bodyId));
        // if (delta.W < 0) delta = NQuaternion.Negate(delta); // take the short way round
        //
        // var axis = new NVector3(delta.X, delta.Y, delta.Z);
        // var sinHalf = axis.Length();
        // var angularVelocity = sinHalf > 0.0001f
        //     ? axis / sinHalf * (2f * MathF.Atan2(sinHalf, delta.W) * RotationStrength)
        //     : NVector3.Zero;
        //
        // bodies.ActivateBody(bodyId);
        // bodies.SetLinearAndAngularVelocity(bodyId, velocity.ToNumerics(), angularVelocity);
    }

    private void SetHeld(bool held)
    {
        if (_isHeld == held || PhysicsBodyID is not { } bodyId) return;
        _isHeld = held;

        var bodies = LatibuleEngine.Physics.BodyInterface;
        bodies.SetObjectLayer(bodyId, held ? JoltPhysics.Layers.Held : JoltPhysics.Layers.Moving);
        bodies.SetGravityFactor(bodyId, held ? 0f : 1f);
        bodies.ActivateBody(bodyId);
    }

}