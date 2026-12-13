using Godot;

public partial class CameraRig : Node3D
{
	private Camera3D _camera;
	private float _yaw = 0f;
	private float _pitch = -50f;
	private float _distance = 60f;
	private int _preset;
	
	public Vector2 ViewInsetPx;   // pixels covered by the dashboard (set by DashboardController)

	public override void _Ready()
	{
		_camera = GetNode<Camera3D>("Camera3D");
		Apply();
	}
	
	private static readonly (float yaw, float pitch, float dist)[] Presets =
	{
		(0f, -50f, 60f),      // overview (default)
		(0f, -85f, 75f),      // top-down
		(35f, -30f, 45f),     // low angle
		(-135f, -35f, 40f)    // other side
	};

	public void CycleView()
	{
		_preset = (_preset + 1) % Presets.Length;
		var p = Presets[_preset];
		_yaw = p.yaw; _pitch = p.pitch; _distance = p.dist;
		Apply();
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (e is InputEventMouseMotion m && Input.IsMouseButtonPressed(MouseButton.Right))
		{
			_yaw -= m.Relative.X * 0.3f;
			_pitch = Mathf.Clamp(_pitch - m.Relative.Y * 0.3f, -85f, -10f);
			Apply();
		}
		else if (e is InputEventMouseButton b && b.Pressed)
		{
			if (b.ButtonIndex == MouseButton.WheelUp)
				_distance = Mathf.Max(15f, _distance - 3f);
			else if (b.ButtonIndex == MouseButton.WheelDown)
				_distance = Mathf.Min(120f, _distance + 3f);
			Apply();
		}
	}

	public void Apply()
	{
		RotationDegrees = new Vector3(_pitch, _yaw, 0);

		// Shift the camera sideways so the intersection stays centered in the free screen area
		float shiftX = 0f, shiftY = 0f;
		float viewH = GetViewport().GetVisibleRect().Size.Y;
		if (viewH > 0f)
		{
			float worldPerPx = 2f * _distance * Mathf.Tan(Mathf.DegToRad(_camera.Fov) / 2f) / viewH;
			shiftX = ViewInsetPx.X * 0.5f * worldPerPx;
			shiftY = -ViewInsetPx.Y * 0.5f * worldPerPx;
		}
		_camera.Position = new Vector3(shiftX, shiftY, _distance);
	}
}
