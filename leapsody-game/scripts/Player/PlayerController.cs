using Godot;

namespace Leapsody.Player;

public partial class PlayerController : CharacterBody3D
{
    [Export] public Node3D Visual;

    [ExportGroup("Course")]
    [Export] public float RunSpeed = 8f;
    [Export] public float GroundAcceleration = 45f;
    [Export] public float GroundDeceleration = 55f;
    [Export] public float AirAcceleration = 20f;
    [Export] public float TurnSpeed = 14f;

    [ExportGroup("Saut")]
    [Export] public float JumpHeight = 2.4f;
    [Export] public float TimeToApex = 0.38f;
    [Export] public float FallGravityMultiplier = 1.8f;
    [Export] public float JumpCutGravityMultiplier = 2.8f;
    [Export] public float MaxFallSpeed = 30f;
    [Export] public float CoyoteTime = 0.10f;
    [Export] public float JumpBufferTime = 0.12f;

    [ExportGroup("Monde")]
    [Export] public float KillHeight = -30f;

    private Vector3 _spawnPosition;
    private float _coyoteTimer;
    private float _jumpBufferTimer;
    private bool _isJumping;

    private float Gravity => 2f * JumpHeight / (TimeToApex * TimeToApex);
    private float JumpVelocity => Gravity * TimeToApex;

    public override void _Ready()
    {
        _spawnPosition = GlobalPosition;
    }

    public override void _PhysicsProcess(double delta)
    {
        var dt = (float)delta;
        var moveDirection = ReadMoveDirection();

        UpdateTimers(dt);
        ApplyHorizontalMovement(moveDirection, dt);
        TryJump();
        ApplyGravity(dt);
        MoveAndSlide();
        FaceMovement(dt);

        if (GlobalPosition.Y < KillHeight)
            Respawn();
    }

    private Vector3 ReadMoveDirection()
    {
        var input = Input.GetVector("move_left", "move_right", "move_forward", "move_back");
        var camera = GetViewport().GetCamera3D();
        if (camera == null)
            return new Vector3(input.X, 0f, input.Y);

        var forward = -camera.GlobalBasis.Z;
        forward.Y = 0f;
        forward = forward.Normalized();
        var right = forward.Cross(Vector3.Up);
        return right * input.X - forward * input.Y;
    }

    private void UpdateTimers(float dt)
    {
        if (IsOnFloor())
        {
            _coyoteTimer = CoyoteTime;
            if (Velocity.Y <= 0f)
                _isJumping = false;
        }
        else
        {
            _coyoteTimer -= dt;
        }

        _jumpBufferTimer = Input.IsActionJustPressed("jump") ? JumpBufferTime : _jumpBufferTimer - dt;
    }

    private void ApplyHorizontalMovement(Vector3 direction, float dt)
    {
        var horizontal = new Vector3(Velocity.X, 0f, Velocity.Z);
        var target = direction * RunSpeed;
        float rate;
        if (!IsOnFloor())
            rate = AirAcceleration;
        else if (direction.LengthSquared() > 0.001f)
            rate = GroundAcceleration;
        else
            rate = GroundDeceleration;

        horizontal = horizontal.MoveToward(target, rate * dt);
        Velocity = new Vector3(horizontal.X, Velocity.Y, horizontal.Z);
    }

    private void TryJump()
    {
        if (_jumpBufferTimer <= 0f || _coyoteTimer <= 0f)
            return;

        Velocity = new Vector3(Velocity.X, JumpVelocity, Velocity.Z);
        _isJumping = true;
        _jumpBufferTimer = 0f;
        _coyoteTimer = 0f;
    }

    private void ApplyGravity(float dt)
    {
        if (IsOnFloor() && Velocity.Y <= 0f)
            return;

        var multiplier = 1f;
        if (Velocity.Y < 0f)
            multiplier = FallGravityMultiplier;
        else if (_isJumping && !Input.IsActionPressed("jump"))
            multiplier = JumpCutGravityMultiplier;

        var vy = Mathf.Max(Velocity.Y - Gravity * multiplier * dt, -MaxFallSpeed);
        Velocity = new Vector3(Velocity.X, vy, Velocity.Z);
    }

    private void FaceMovement(float dt)
    {
        var horizontal = new Vector3(Velocity.X, 0f, Velocity.Z);
        if (Visual == null || horizontal.LengthSquared() < 0.05f)
            return;

        var targetYaw = Mathf.Atan2(-horizontal.X, -horizontal.Z);
        var rotation = Visual.Rotation;
        rotation.Y = Mathf.LerpAngle(rotation.Y, targetYaw, 1f - Mathf.Exp(-TurnSpeed * dt));
        Visual.Rotation = rotation;
    }

    private void Respawn()
    {
        GlobalPosition = _spawnPosition;
        Velocity = Vector3.Zero;
    }
}
