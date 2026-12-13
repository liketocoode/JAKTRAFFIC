using Godot;

public enum SignalState { Red, Yellow, Green }

public partial class TrafficLight : Node3D
{
	private static readonly Color RedC = new Color("#f85149");
	private static readonly Color YellowC = new Color("#d29922");
	private static readonly Color GreenC = new Color("#3fb950");

	private StandardMaterial3D _red, _yellow, _green, _bar;
	private SignalState? _last;

	public void Init(Approach a)
	{
		Vector3 dir = ApproachInfo.Dir(a);
		Vector3 left = new Vector3(dir.Z, 0, -dir.X);   // driver's left = kerb side
		Vector3 lane = ApproachInfo.SpawnPos(a);

		// Pole stands on the kerb, just before the stop line
		Vector3 pole = lane + dir * (ApproachInfo.StopS - 1.5f) + left * (ApproachInfo.LaneOffset + 2.7f);

		AddMesh(new CylinderMesh { TopRadius = 0.1f, BottomRadius = 0.1f, Height = 4f, RadialSegments = 8 },
				pole + new Vector3(0, 2f, 0), new Color("#6e7681"));

		// Head faces the approaching driver (opposite to travel direction)
		var head = new Node3D
		{
			Position = pole + new Vector3(0, 3.6f, 0),
			Rotation = new Vector3(0, Mathf.Atan2(-dir.X, -dir.Z), 0)
		};
		AddChild(head);
		head.AddChild(new MeshInstance3D
		{
			Mesh = new BoxMesh { Size = new Vector3(0.6f, 1.6f, 0.4f) },
			MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#21262d") }
		});

		_red = AddLamp(head, 0.5f);
		_yellow = AddLamp(head, 0f);
		_green = AddLamp(head, -0.5f);

		// Colored bar over the white stop line
		_bar = new StandardMaterial3D();
		bool alongZ = Mathf.Abs(dir.Z) > 0.5f;
		AddChild(new MeshInstance3D
		{
			Mesh = new BoxMesh { Size = alongZ ? new Vector3(3.2f, 0.02f, 0.4f) : new Vector3(0.4f, 0.02f, 3.2f) },
			Position = lane + dir * ApproachInfo.StopS + new Vector3(0, 0.025f, 0),
			MaterialOverride = _bar
		});

		SetState(SignalState.Red);
	}

	public void SetState(SignalState s)
	{
		if (_last == s) return;
		_last = s;
		Paint(_red, RedC, s == SignalState.Red);
		Paint(_yellow, YellowC, s == SignalState.Yellow);
		Paint(_green, GreenC, s == SignalState.Green);
		_bar.AlbedoColor = s == SignalState.Green ? GreenC : s == SignalState.Yellow ? YellowC : RedC;
	}

	private static void Paint(StandardMaterial3D m, Color c, bool on)
	{
		m.AlbedoColor = on ? c : c.Darkened(0.8f);
		m.EmissionEnabled = on;
		m.Emission = c;
		m.EmissionEnergyMultiplier = 1.5f;
	}

	private StandardMaterial3D AddLamp(Node3D head, float y)
	{
		var mat = new StandardMaterial3D();
		head.AddChild(new MeshInstance3D
		{
			Mesh = new SphereMesh { Radius = 0.18f, Height = 0.36f, RadialSegments = 8, Rings = 4 },
			Position = new Vector3(0, y, 0.22f),
			MaterialOverride = mat
		});
		return mat;
	}

	private void AddMesh(Mesh mesh, Vector3 pos, Color color)
	{
		AddChild(new MeshInstance3D
		{
			Mesh = mesh, Position = pos,
			MaterialOverride = new StandardMaterial3D { AlbedoColor = color }
		});
	}
}
