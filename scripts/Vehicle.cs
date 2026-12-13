using Godot;

public partial class Vehicle : Node3D
{
	public const float Length = 4.0f;
	public const float MaxSpeed = 8.0f;        // m/s (~29 km/h)
	public const float Accel = 2.5f;           // m/s^2
	public const float Brake = 6.0f;           // m/s^2
	public const float MinGap = 2.0f;          // standstill gap to car ahead (m)
	public const float StopMargin = 0.5f;      // stop this far before the line (m)
	public const float SpawnClearance = 3.0f;
	public const float WaitSpeed = 0.5f;       // below this speed = "waiting"
	public const float TurnDecel = 2.5f;       // comfortable braking before a turn
	public const float LeftTurnSpeed = 3.5f;   // m/s
	public const float RightTurnSpeed = 5.0f;  // m/s

	public Approach From;
	public Route Turn;
	public float S;            // car center, distance along its route from spawn (m)
	public float Speed;        // m/s
	public float WaitTime;     // seconds spent waiting before the stop line
	public bool CrossedLine;
	public float RouteLen { get; private set; }
	public bool IsWaiting => Speed < WaitSpeed;

	private int _decision;     // 0 = undecided, 1 = stop at line, 2 = go through

	private static readonly Color[] Palette =
	{
		new Color("#e8b923"), new Color("#58a6ff"), new Color("#3fb950"),
		new Color("#f0883e"), new Color("#8b949e"), new Color("#d2a8ff")
	};
	private static StandardMaterial3D[] _bodyMats;
	private static StandardMaterial3D _cabinMat;
	private static BoxMesh _bodyMesh, _cabinMesh;

	public void Init(Approach from, Route turn, int colorIndex)
	{
		From = from;
		Turn = turn;
		S = 0f;
		Speed = MaxSpeed * 0.5f;
		RouteLen = ApproachInfo.RouteLength(turn);

		Node3D model = CarModels.CreateCar(colorIndex);
		if (model != null)
		{
			AddChild(model);   // your own 3D car
		}
		else
		{
			// Fallback: simple box car
			if (_bodyMesh == null) BuildSharedResources();
			AddChild(new MeshInstance3D
			{
				Mesh = _bodyMesh, Position = new Vector3(0, 0.6f, 0),
				MaterialOverride = _bodyMats[colorIndex % _bodyMats.Length]
			});
			AddChild(new MeshInstance3D
			{
				Mesh = _cabinMesh, Position = new Vector3(0, 1.3f, 0.3f),
				MaterialOverride = _cabinMat
			});
		}
		ApplyPose();
	}

	private static void BuildSharedResources()
	{
		_bodyMesh = new BoxMesh { Size = new Vector3(1.8f, 0.8f, Length) };
		_cabinMesh = new BoxMesh { Size = new Vector3(1.6f, 0.6f, 2.0f) };
		_cabinMat = new StandardMaterial3D { AlbedoColor = new Color("#c9d1d9") };
		_bodyMats = new StandardMaterial3D[Palette.Length];
		for (int i = 0; i < Palette.Length; i++)
			_bodyMats[i] = new StandardMaterial3D { AlbedoColor = Palette[i] };
	}

	// One simulation step. 'leader' = car directly ahead on the same approach (or null).
	public void Step(float dt, Vehicle leader, bool stopBlocked)
	{
		float front = S + Length / 2f;
		float allowed = float.MaxValue;   // free distance we may still travel

		// 1) Car ahead: keep MinGap
		if (leader != null)
			allowed = (leader.S - Length / 2f) - front - MinGap;

		// 2) Signal: decide once per red/yellow, then stick to it
		if (!stopBlocked) _decision = 0;
		else if (_decision == 0 && front <= ApproachInfo.StopS)
		{
			float d = ApproachInfo.StopS - front;
			_decision = (Speed * Speed / (2f * Brake) <= d - StopMargin) ? 1 : 2;
		}
		if (_decision == 1 && front <= ApproachInfo.StopS)
			allowed = Mathf.Min(allowed, ApproachInfo.StopS - front - StopMargin);

		// Fastest speed from which we can still stop within 'allowed'
		float target = MaxSpeed;
		if (allowed < float.MaxValue)
			target = Mathf.Min(MaxSpeed, Mathf.Sqrt(2f * Brake * Mathf.Max(0f, allowed)));

		// 3) Turning: slow down before the arc and stay slow through it
		if (Turn != Route.Straight)
		{
			float turnSpeed = Turn == Route.Left ? LeftTurnSpeed : RightTurnSpeed;
			float arcEnd = ApproachInfo.StopS + ApproachInfo.ArcLength(Turn);
			float cap = MaxSpeed;
			if (S < ApproachInfo.StopS)
				cap = Mathf.Min(MaxSpeed, Mathf.Sqrt(turnSpeed * turnSpeed + 2f * TurnDecel * (ApproachInfo.StopS - S)));
			else if (S < arcEnd)
				cap = turnSpeed;
			target = Mathf.Min(target, cap);
		}

		if (Speed < target) Speed = Mathf.Min(target, Speed + Accel * dt);
		else Speed = Mathf.Max(target, Speed - Brake * dt);

		float newS = S + Speed * dt;

		// Safety net: never overlap the car ahead
		if (leader != null)
		{
			float maxS = leader.S - Length - 0.5f;
			if (newS > maxS)
			{
				newS = Mathf.Max(S, maxS);
				Speed = Mathf.Min(Speed, leader.Speed);
			}
		}

		if (!CrossedLine && IsWaiting) WaitTime += dt;

		S = newS;
		ApplyPose();
	}

	private void ApplyPose()
	{
		ApproachInfo.Evaluate(From, Turn, S, out Vector3 pos, out Vector3 heading);
		Position = pos;
		Rotation = new Vector3(0, Mathf.Atan2(-heading.X, -heading.Z), 0);
	}
}
