using Godot;

public enum ControlMode { FixedTime, Adaptive }

public partial class TrafficController : Node3D
{
	public enum Phase { Green, Yellow, AllRed }

	public float GreenTime = 15f;   // seconds (fixed-time mode)
	public float YellowTime = 3f;
	public float AllRedTime = 2f;

	public ControlMode Mode = ControlMode.FixedTime;
	public AdaptiveAlgorithm Adaptive = new AdaptiveAlgorithm();
	public TrafficSensor[] Sensors;      // assigned by Main

	public int Active { get; private set; }                 // approach that has / just had green
	public Phase Sub { get; private set; } = Phase.Green;
	public float TimeInStage { get; private set; }

	public int GreenPhases;
	public float GreenTimeSum;
	public float AvgGreen => GreenPhases > 0 ? GreenTimeSum / GreenPhases : 0f;

	private static readonly string[] Names = { "Utara", "Selatan", "Timur", "Barat" };
	private static readonly int[] Cycle = { 0, 2, 1, 3 };   // fixed order: North, East, South, West

	private readonly TrafficLight[] _lights = new TrafficLight[4];
	private SimulationManager _sim;
	private int _next;

	public string StageName =>
		Sub == Phase.AllRed ? "Semua MERAH" : $"{Names[Active]} {(Sub == Phase.Green ? "HIJAU" : "KUNING")}";

	public void Init(SimulationManager sim)
	{
		_sim = sim;
		for (int i = 0; i < 4; i++)
		{
			_lights[i] = new TrafficLight();
			AddChild(_lights[i]);
			_lights[i].Init((Approach)i);
		}
		Refresh();
		_sim.Tick += OnTick;
	}

	public override void _ExitTree() { if (_sim != null) _sim.Tick -= OnTick; }

	public void ResetState()
	{
		Active = 0;
		Sub = Phase.Green;
		TimeInStage = 0f;
		_next = 0;
		GreenPhases = 0;
		GreenTimeSum = 0f;
		Adaptive.ResetCounts();
		Refresh();
	}

	private void OnTick(float dt)
	{
		TimeInStage += dt;
		switch (Sub)
		{
			case Phase.Green:
			{
				bool end;
				if (Mode == ControlMode.Adaptive && Sensors != null)
				{
					end = Adaptive.ShouldSwitch(TimeInStage, Sensors, Active, out _next);
				}
				else
				{
					end = TimeInStage >= GreenTime;
					_next = NextInCycle(Active);
				}
				if (end)
				{
					GreenPhases++;
					GreenTimeSum += TimeInStage;
					TimeInStage = 0f;
					Sub = Phase.Yellow;
					Refresh();
				}
				break;
			}
			case Phase.Yellow:
				if (TimeInStage >= YellowTime)
				{
					TimeInStage -= YellowTime;
					Sub = Phase.AllRed;
					Refresh();
				}
				break;
			default:   // all red
				if (TimeInStage >= AllRedTime)
				{
					TimeInStage -= AllRedTime;
					Active = _next;
					Sub = Phase.Green;
					Refresh();
				}
				break;
		}
	}

	private static int NextInCycle(int a)
	{
		for (int i = 0; i < 4; i++)
			if (Cycle[i] == a) return Cycle[(i + 1) % 4];
		return 0;
	}

	public SignalState GetState(Approach a)
	{
		if (Sub == Phase.AllRed || (int)a != Active) return SignalState.Red;
		return Sub == Phase.Green ? SignalState.Green : SignalState.Yellow;
	}

	// Cars must stop on yellow and red (unless too close to stop safely)
	public bool MustStop(Approach a) => GetState(a) != SignalState.Green;

	private void Refresh()
	{
		for (int i = 0; i < 4; i++) _lights[i].SetState(GetState((Approach)i));
	}
}
