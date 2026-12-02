using Godot;

namespace Leapsody.Camera;

public partial class CameraRig : Node3D
{
    [Export] public CollisionObject3D Target;
    [Export] public Node3D Facing;
    [Export] public float Distance = 7f;
    [Export] public float Height = 1.4f;
    [Export] public float MouseSensitivity = 0.0025f;
    [Export] public float StickSensitivity = 3f;
    [Export] public float MinPitchDegrees = -65f;
    [Export] public float MaxPitchDegrees = 30f;
    [Export] public float FollowSharpness = 14f;
    [Export] public float RecenterSharpness = 10f;

    private SpringArm3D _arm;
    private float _yaw;
    private float _pitch = Mathf.DegToRad(-18f);
    private bool _recentering;

    public override void _Ready()
    {
        TopLevel = true;
        _arm = GetNode<SpringArm3D>("SpringArm");
        _arm.SpringLength = Distance;
        _arm.AddExcludedObject(Target.GetRid());
        GlobalPosition = FollowPoint();
        Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion motion && Input.MouseMode == Input.MouseModeEnum.Captured)
        {
            Rotate(motion.Relative * MouseSensitivity);
        }
        else if (@event.IsActionPressed("pause"))
        {
            Input.MouseMode = Input.MouseModeEnum.Visible;
        }
        else if (@event is InputEventMouseButton { Pressed: true } && Input.MouseMode == Input.MouseModeEnum.Visible)
        {
            Input.MouseMode = Input.MouseModeEnum.Captured;
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _Process(double delta)
    {
        var dt = (float)delta;
        var stick = Input.GetVector("camera_left", "camera_right", "camera_up", "camera_down");
        Rotate(stick * StickSensitivity * dt);

        if (Input.IsActionJustPressed("camera_recenter"))
            _recentering = true;

        if (_recentering && Facing != null)
        {
            _yaw = Mathf.LerpAngle(_yaw, Facing.GlobalRotation.Y, 1f - Mathf.Exp(-RecenterSharpness * dt));
            if (Mathf.Abs(Mathf.AngleDifference(_yaw, Facing.GlobalRotation.Y)) < 0.01f)
                _recentering = false;
        }

        GlobalPosition = GlobalPosition.Lerp(FollowPoint(), 1f - Mathf.Exp(-FollowSharpness * dt));
        Rotation = new Vector3(_pitch, _yaw, 0f);
    }

    private void Rotate(Vector2 amount)
    {
        if (amount.LengthSquared() > 0f)
            _recentering = false;

        _yaw -= amount.X;
        _pitch = Mathf.Clamp(_pitch - amount.Y, Mathf.DegToRad(MinPitchDegrees), Mathf.DegToRad(MaxPitchDegrees));
    }

    private Vector3 FollowPoint() => Target.GlobalPosition + Vector3.Up * Height;
}
