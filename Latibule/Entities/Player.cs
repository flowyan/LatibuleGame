using Engine;
using Engine.Core;
using Engine.Core.ComponentSystem;
using Engine.Data;
using Engine.Physics;
using Engine.Utilities;
using JoltPhysicsSharp;
using Latibule.Components;
using Latibule.Core;
using Latibule.Core.Gameplay;
using Latibule.Core.Types;
using Latibule.Data.Sound;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using SDL3;
using MouseButton = Engine.Core.MouseButton;
using Ray = Engine.Physics.Ray;
using NVector3 = System.Numerics.Vector3;
using NQuaternion = System.Numerics.Quaternion;

namespace Latibule.Entities;

public class Player : GameObject
{
    public Vector3 StartingCoords { get; set; }

    public Vector3 RawPosition
    {
        get => Transform.Position;
        set => Transform.Position = value;
    }

    private Vector3 CameraPosition => new(RawPosition.X, EyePosition.Y, RawPosition.Z);
    public Character Body { get; private set; }
    public static Inventory Inventory { get; set; } = new();

    public GameObject? HeldObject { get; set; }
    private bool _wasEDown;

    // Player dimensions
    private const float Width = 0.6f;
    private const float Height = 1.8f;
    private const float HeightSneak = 1.6f; // Height when sneaking
    private const float Depth = 0.6f;

    private const float InteractRange = 4f;

    // Movement properties
    private float _moveSpeed = 6f; // Speed of player movement
    private float _sneakSpeed = 1f; // Speed of player movement when sneaking
    private float _acceleration = 60f; // How fast we accelerate to target speed
    private float _friction = 8f; // Ground friction when no input
    private float _airMultiplier = 0.9f; // Air control multiplier
    public Vector3 CurrentMovementInput { get; private set; } = Vector3.Zero; // Current input direction
    public bool IsGrounded { get; set; }
    public static bool IsSneaking;
    private bool _isMovementPressed;

    // Gravity and jump properties
    private float _gravity = 24f;
    public Vector3 Velocity = Vector3.Zero;
    internal float MaxVelocity = 50f;
    private float _jumpForce = 8f;

    private float _jumpCooldown;
    private float _jumpCooldownTime = 0.4f;

    public Vector3 EyePosition =>
        RawPosition + new Vector3(0, IsSneaking ? Camera.EyeHeightOffsetSneak : Camera.EyeHeightOffset, 0);

    public bool CollisionEnabled { get; set; } = true;
    public bool IsNoclip { get; internal set; }
    public bool RestrictedAction { get; set; } = false;
    public bool LookEnabled { get; set; } = true;
    public bool CanMove { get; set; } = true;

    public Player()
    {
        var direction = Vector3Direction.Forward;
        LatibuleEngine.Camera = new Camera(CameraPosition, direction, EyePosition,
            EngineStates.GameWindow.ClientSize.X / (float)EngineStates.GameWindow.ClientSize.Y);

        var characterSettings = new CharacterSettings
        {
            Shape = new BoxShape(new BoxShapeSettings(
                new Vector3(Width / 2, Height / 2, Depth / 2).ToNumerics(),
                0.05f // the "roundness" of the box shape
            )),
            Layer = JoltPhysics.Layers.Player,
            EnhancedInternalEdgeRemoval = true,
            Mass = 70f,
        };

        var position = RawPosition.ToNumerics();
        var transformRotation = System.Numerics.Quaternion.Identity;
        Body = new Character(characterSettings, in position, in transformRotation, 0, LatibuleEngine.Physics.PhysicsSystem);
        Body.AddToPhysicsSystem();
        LatibuleEngine.Physics.RegisterCharacter(Body);
    }

    public override void OnLoad()
    {
        base.OnLoad();

        WithComponents([
            new ViewModelComponent()
        ]);

        // Initialize position and orientation
        StartingCoords = Transform.Position;

        // Initialize the player's bounding box
        SyncCharacterToTransform();

        // Bind inputs
        Input.BindKeyPressed(SDL.Scancode.R, () =>
        {
            Transform.Position = StartingCoords;
            Velocity = Vector3.Zero;

            Body.SetPositionAndRotation(
                StartingCoords.ToNumerics(),
                System.Numerics.Quaternion.Identity
            );

            Body.SetLinearVelocity(System.Numerics.Vector3.Zero);
        });
        Input.BindKeyPressed(SDL.Scancode.V, ToggleNoclip);
        Input.BindKeyPressed(SDL.Scancode.P, () => Punch(LatibuleEngine.Camera.Direction, 15f));

        Input.BindKeyPressed(SDL.Scancode.Alpha1, () => Inventory.SelectedItemIndex = 1);
        Input.BindKeyPressed(SDL.Scancode.Alpha2, () => Inventory.SelectedItemIndex = 2);
        Input.BindKeyPressed(SDL.Scancode.Alpha3, () => Inventory.SelectedItemIndex = 3);
        Input.BindKeyPressed(SDL.Scancode.Alpha4, () => Inventory.SelectedItemIndex = 4);
        Input.BindKeyPressed(SDL.Scancode.Alpha5, () => Inventory.SelectedItemIndex = 5);
        Input.BindKeyPressed(SDL.Scancode.Alpha6, () => Inventory.SelectedItemIndex = 6);
        Input.BindKeyPressed(SDL.Scancode.Alpha7, () => Inventory.SelectedItemIndex = 7);
        Input.BindKeyPressed(SDL.Scancode.Alpha8, () => Inventory.SelectedItemIndex = 8);
        Input.BindKeyPressed(SDL.Scancode.Alpha9, () => Inventory.SelectedItemIndex = 9);
        Input.BindKeyPressed(SDL.Scancode.Alpha0, () => Inventory.SelectedItemIndex = -1);
        
        Input.BindKeyPressed(SDL.Scancode.E, () => Asseteer.PlaySound(Sound.Player.interact, 0.5f));
    }

    public void ToggleNoclip()
    {
        IsNoclip = !IsNoclip;
        Velocity = Vector3.Zero;
    }

    private void SyncCharacterToTransform()
    {
        Body.SetPositionAndRotation(
            Transform.Position.ToNumerics(),
            System.Numerics.Quaternion.Identity
        );

        Body.SetLinearVelocity(Velocity.ToNumerics());
    }

    private void UpdateCamera()
    {
        if (!LookEnabled) return;
        LatibuleEngine.Camera.Position = CameraPosition;
        LatibuleEngine.Camera.Update();
    }

    public override void OnUpdateFrame(FrameEventArgs args)
    {
        if (GameStates.CurrentGui is DevConsoleWindow) return;

        var deltaTime = (float)args.Time;

        if (Input.IsMouseDown(MouseButton.Left) && Controls.Cooldown(200)) LeftClickAction();
        if (Input.IsMouseReleased(MouseButton.Left)) Controls.ResetCooldown();
        if (Input.IsMouseDown(MouseButton.Right) && Controls.Cooldown(200)) RightClickAction();
        if (Input.IsMouseReleased(MouseButton.Right)) Controls.ResetCooldown();
        IsSneaking = Input.IsKeyDown(SDL.Scancode.LShift) || Input.IsKeyDown(SDL.Scancode.LCtrl);

        if (IsNoclip)
        {
            Vector3 flyMove = Vector3.Zero;
            const float flySpeed = 12f;
            var forward = Vector3.Normalize(new Vector3(LatibuleEngine.Camera.Direction.X, 0, LatibuleEngine.Camera.Direction.Z));
            var right = Vector3.Normalize(Vector3.Cross(forward, Vector3Direction.Up));
            if (Input.IsKeyDown(SDL.Scancode.W)) flyMove += forward;
            if (Input.IsKeyDown(SDL.Scancode.S)) flyMove -= forward;
            if (Input.IsKeyDown(SDL.Scancode.D)) flyMove += right;
            if (Input.IsKeyDown(SDL.Scancode.A)) flyMove -= right;
            if (Input.IsKeyDown(SDL.Scancode.Space)) flyMove += Vector3Direction.Up;
            if (IsSneaking) flyMove += Vector3Direction.Down;
            if (flyMove != Vector3.Zero) flyMove = Vector3.Normalize(flyMove);
            RawPosition += flyMove * flySpeed * deltaTime;

            Body.SetPositionAndRotation(
                RawPosition.ToNumerics(),
                System.Numerics.Quaternion.Identity
            );

            Body.SetLinearVelocity(System.Numerics.Vector3.Zero);
            Velocity = Vector3.Zero;

            UpdateCamera();
            return;
        }

        IsGrounded = Body.GroundState == GroundState.OnGround;

        ApplyMovementInput(deltaTime);
        ApplyGravity(deltaTime);
        HandleJumpInput(deltaTime);
        ApplyFriction(deltaTime);
        ClampVelocity();

        Body.SetLinearVelocity(Velocity.ToNumerics());

        RawPosition = Body.GetPosition().ToOpenTK();

        UpdateCamera();

        if (Transform.Position.Y < -100)
        {
            Transform.Position = new Vector3(Transform.Position.X, 100, Transform.Position.Z);

            Body.SetPositionAndRotation(
                Transform.Position.ToNumerics(),
                System.Numerics.Quaternion.Identity
            );

            Body.SetLinearVelocity(System.Numerics.Vector3.Zero);
            Velocity = Vector3.Zero;
        }

        HandlePickupableObjectInteraction();
    }
    
    private float holdDistance = 3f;

    private void HandlePickupableObjectInteraction()
    {
        var bodyInterface = LatibuleEngine.Physics.BodyInterface;
        var camera = LatibuleEngine.Camera;

        var isEDown = Input.IsKeyDown(SDL.Scancode.E);
        var justPressed = isEDown && !_wasEDown;
        _wasEDown = isEDown;

        if (!isEDown)
        {
            SetHeldObject(null);
            return;
        }

        if (justPressed)
        {
            var ray = new Ray(camera.Position, camera.Direction);

            if (TryIntersectPhysicsBody(ray, LatibuleEngine.Map.InteractableObjects, out var hitObject, out var hitPoint)
                && Vector3.Distance(camera.Position, hitPoint) <= InteractRange)
            {
                if (hitObject != null) SetHeldObject(hitObject);
            }
        }

        if (HeldObject == null) return;
        var bodyId = HeldObject.PhysicsBodyID;

        if (Input.IsMouseWheelDown()) holdDistance -= 0.1f;
        if (Input.IsMouseWheelUp()) holdDistance += 0.1f;
        
        var target = camera.Position + camera.Direction * holdDistance;
        var offset = target - HeldObject.Transform.Position;

        // stuck behind something: let go
        if (offset.Length > PickupableGameObject.BreakDistance)
        {
            SetHeldObject(null);
            return;
        }

        var velocity = offset * PickupableGameObject.FollowStrength;
        if (velocity.Length > PickupableGameObject.MaxHoldSpeed)
            velocity = velocity.Normalized() * PickupableGameObject.MaxHoldSpeed;

        // turn toward the player
        var toCamera = camera.Position - HeldObject.Transform.Position;
        var yaw = MathF.Atan2(toCamera.X, toCamera.Z) + MathF.PI;
        var targetRotation = NQuaternion.CreateFromAxisAngle(NVector3.UnitY, yaw);
        var delta = targetRotation * NQuaternion.Conjugate(bodyInterface.GetRotation(bodyId.Value));
        if (delta.W < 0) delta = NQuaternion.Negate(delta); // take the short way round

        var axis = new NVector3(delta.X, delta.Y, delta.Z);
        var sinHalf = axis.Length();
        var angularVelocity = sinHalf > 0.0001f
            ? axis / sinHalf * (2f * MathF.Atan2(sinHalf, delta.W) * PickupableGameObject.RotationStrength)
            : NVector3.Zero;

        bodyInterface.ActivateBody(bodyId.Value);
        bodyInterface.SetLinearAndAngularVelocity(bodyId.Value, velocity.ToNumerics(), angularVelocity);
    }

    private void SetHeldObject(GameObject? heldObject)
    {
        holdDistance = 3f;
        if (HeldObject?.PhysicsBodyID is not { } bodyId)
        {
            HeldObject = heldObject;
            return;
        }

        var bodyInterface = LatibuleEngine.Physics.BodyInterface;
        bodyInterface.SetObjectLayer(bodyId, heldObject != null ? JoltPhysics.Layers.Held : JoltPhysics.Layers.Moving);
        bodyInterface.SetGravityFactor(bodyId, heldObject != null ? 0f : 1f);
        bodyInterface.ActivateBody(bodyId);
        HeldObject = heldObject;
    }

    private static bool TryIntersectPhysicsBody(
        Ray rayInput,
        IEnumerable<GameObject> objects,
        out GameObject? hitObject,
        out Vector3 hitPoint
    )
    {
        hitObject = null;
        hitPoint = Vector3.Zero;

        var physicsSystem = LatibuleEngine.Physics.PhysicsSystem;
        var directionWithLength = Vector3.Normalize(rayInput.Direction) * 1000f;
        var ray = new JoltPhysicsSharp.Ray(rayInput.Position.ToNumerics(), directionWithLength.ToNumerics());

        using var bodyFilter = new IgnoreBodyFilter(LatibuleGame.Player.Body.BodyID);

        var hasHit = physicsSystem.NarrowPhaseQuery.CastRay(
            ray,
            out var hitResult,
            null,
            null,
            bodyFilter
        );

        switch (hasHit)
        {
            case false:
                return false;
            case true:
            {
                var hitFraction = hitResult.Fraction;
                var intersectionPoint = ray.GetPointOnRay(hitFraction);

                hitPoint = intersectionPoint.ToOpenTK();
                break;
            }
        }

        // this is where we get what object has the bodyid we hit
        // (there should be a key value dictionary in the future with bodyid as key and gameobject as value to speed this up)
        foreach (var obj in objects)
        {
            var bodyId = obj.PhysicsBodyID;
            if (bodyId is null)
                continue;

            if (bodyId.Value != hitResult.BodyID) continue;
            hitObject = obj;
            return true;
        }

        return hitObject is not null;
    }

    private void ApplyMovementInput(float deltaTime)
    {
        if (!CanMove)
        {
            // If movement is disabled, reset current movement input
            CurrentMovementInput = Vector3.Zero;
            return;
        }

        // Calculate forward and right vectors for movement
        var forward = Vector3.Normalize(new Vector3(LatibuleEngine.Camera.Direction.X, 0, LatibuleEngine.Camera.Direction.Z));
        var right = Vector3.Normalize(Vector3.Cross(forward, Vector3Direction.Up));

        // Determine if movement SDL.Scancode are pressed
        _isMovementPressed = Input.IsKeyDown(SDL.Scancode.W) ||
                             Input.IsKeyDown(SDL.Scancode.A) ||
                             Input.IsKeyDown(SDL.Scancode.S) ||
                             Input.IsKeyDown(SDL.Scancode.D);

        // Create a movement vector from key inputs
        var analogMove = Vector2.Zero;
        if (Input.IsKeyDown(SDL.Scancode.W)) analogMove.Y += 1;
        if (Input.IsKeyDown(SDL.Scancode.S)) analogMove.Y -= 1;
        if (Input.IsKeyDown(SDL.Scancode.D)) analogMove.X += 1;
        if (Input.IsKeyDown(SDL.Scancode.A)) analogMove.X -= 1;

        // Normalize the input if it's non-zero
        if (analogMove != Vector2.Zero) analogMove = Vector2.Normalize(analogMove);

        // Create target movement direction
        Vector3 inputDirection = Vector3.Zero;
        if (_isMovementPressed)
        {
            inputDirection = right * analogMove.X + forward * analogMove.Y;
            if (inputDirection != Vector3.Zero)
                inputDirection = Vector3.Normalize(inputDirection);
        }

        // Store the current movement input for reference
        CurrentMovementInput = inputDirection;

        // Calculate target velocity based on input
        var targetSpeed = IsSneaking ? _sneakSpeed : _moveSpeed;
        var targetVelocity = inputDirection * targetSpeed;

        // Apply acceleration towards target velocity
        var acceleration = _acceleration;
        if (!IsGrounded)
        {
            // Reduced control in air
            acceleration *= _airMultiplier;
        }

        // Get current horizontal velocity
        var currentHorizontalVelocity = new Vector3(Velocity.X, 0, Velocity.Z);

        // Accelerate towards target
        var velocityDiff = targetVelocity - currentHorizontalVelocity;
        var accelerationAmount = acceleration * deltaTime;

        // Limit acceleration to prevent overshooting
        if (velocityDiff.Length > accelerationAmount)
        {
            velocityDiff = Vector3.Normalize(velocityDiff) * accelerationAmount;
        }

        // Apply acceleration to horizontal velocity
        Velocity.X += velocityDiff.X;
        Velocity.Z += velocityDiff.Z;
    }

    private void ApplyFriction(float deltaTime)
    {
        if (!IsGrounded || _isMovementPressed) return;

        // Apply ground friction when grounded and no input
        var horizontalVelocity = new Vector3(Velocity.X, 0, Velocity.Z);
        var speed = horizontalVelocity.Length;

        if (speed > 0.001f)
        {
            var frictionAmount = _friction * deltaTime;
            var newSpeed = MathF.Max(0, speed - frictionAmount);
            var frictionFactor = newSpeed / speed;

            Velocity.X *= frictionFactor;
            Velocity.Z *= frictionFactor;
        }
        else
        {
            // Stop completely if velocity is very small
            Velocity.X = 0;
            Velocity.Z = 0;
        }
    }

    private void ClampVelocity()
    {
        if (Velocity.Length >= MaxVelocity || Velocity.LengthSquared <= -MaxVelocity) Velocity = Vector3.Normalize(Velocity) * MaxVelocity;
    }

    private void ApplyGravity(float deltaTime)
    {
        if (!CollisionEnabled) return;

        // Apply gravity to velocity if not grounded
        if (!IsGrounded)
        {
            Velocity.Y -= _gravity * deltaTime;
        }
        else if (Velocity.Y < 0)
        {
            // Zero out downward velocity when grounded
            Velocity.Y = 0;
        }
    }

    private void HandleJumpInput(float deltaTime)
    {
        // Decrease jump cooldown if it's active
        if (_jumpCooldown > 0)
        {
            _jumpCooldown -= 1 * deltaTime;
        }

        // Handle jumping - allow jumping when grounded and cooldown is complete
        if (Input.IsKeyDown(SDL.Scancode.Space) && IsGrounded && _jumpCooldown <= 0)
        {
            Velocity.Y = _jumpForce;
            _jumpCooldown = _jumpCooldownTime;
        }
    }

    // Punches the player in a direction
    public void Punch(Vector3 direction, float strength)
    {
        // Apply a force in the specified direction
        if (IsNoclip || RestrictedAction) return;
        if (direction == Vector3.Zero) return;
        var normalizedDirection = Vector3.Normalize(direction);
        // Apply the punch force to the player's velocity
        Velocity += normalizedDirection * strength;
    }

    // private void CheckGrounded()
    // {
    //     const float groundCheckDistance = 0.15f;
    //     const float inwardOffset = 0.01f;
    //
    //     var allCorners = BoundingBox.GetCorners();
    //     var bottomCorners = new Vector3[4];
    //     bottomCorners[0] = allCorners[2];
    //     bottomCorners[1] = allCorners[3];
    //     bottomCorners[2] = allCorners[6];
    //     bottomCorners[3] = allCorners[7];
    //
    //     var center = BoundingBox.Center;
    //
    //     // Move corners slightly inward on X and Z
    //     for (var i = 0; i < bottomCorners.Length; i++)
    //     {
    //         var corner = bottomCorners[i];
    //
    //         var dirX = MathF.Sign(center.X - corner.X);
    //         var dirZ = MathF.Sign(center.Z - corner.Z);
    //
    //         corner.X += dirX * inwardOffset;
    //         corner.Z += dirZ * inwardOffset;
    //
    //         bottomCorners[i] = corner;
    //     }
    //
    //     var boxes = LatibuleEngine.Map.GetBoundingBoxes();
    //
    //     foreach (var box in boxes)
    //     {
    //         foreach (var corner in bottomCorners)
    //         {
    //             var rayStart = corner + new Vector3(0, 0.14f, 0);
    //             var rayEnd = rayStart - new Vector3(0, groundCheckDistance, 0);
    //
    //             if (!AabbHelper.RayIntersectsAabb(rayStart, rayEnd, box, out var hitPoint, out _))
    //                 continue;
    //
    //             IsGrounded = true;
    //
    //             var distanceToGround = rayStart.Y - hitPoint.Y;
    //             if (distanceToGround >= 0.0001f)
    //                 return;
    //
    //             RawPosition = RawPosition with { Y = hitPoint.Y + 0.0001f };
    //             UpdateBoundingBox();
    //             return;
    //         }
    //     }
    // }

    private static void LeftClickAction() => Inventory.SelectedItem()?.Use();
    private static void RightClickAction() => Inventory.SelectedItem()?.SecondaryUse();
}