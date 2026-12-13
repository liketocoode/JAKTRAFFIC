using System.Collections.Generic;
using Godot;

public partial class VehicleManager : Node3D
{
	public const int Seed = 12345;
	public const float ConflictDistance = 2.6f;   // cars from different approaches closer than this = conflict

	public VehicleSpawner Spawner = new VehicleSpawner(Seed);
	public readonly List<Vehicle>[] Lanes = new List<Vehicle>[4]; // index 0 = front car
	public readonly TrafficSensor[] Sensors = new TrafficSensor[4];
	public readonly TrafficStatistics Stats = new TrafficStatistics();
	public int ConflictCount;

	private readonly List<Vehicle> _near = new List<Vehicle>();
	private bool _conflictActive;
	private TrafficController _controller;
	private SimulationManager _sim;
	private int _spawnCount;

	public void Init(SimulationManager sim, TrafficController controller)
	{
		_sim = sim;
		_controller = controller;
		for (int i = 0; i < 4; i++)
		{
			Lanes[i] = new List<Vehicle>();
			Sensors[i] = new TrafficSensor((Approach)i);
		}
		_sim.Tick += OnTick;
	}

	public override void _ExitTree() { if (_sim != null) _sim.Tick -= OnTick; }

	private void OnTick(float dt)
	{
		Spawner.Update(_sim.SimTime);

		for (int a = 0; a < 4; a++)
		{
			var lane = Lanes[a];
			TrySpawn(a, lane);

			Vehicle leader = null;
			for (int i = 0; i < lane.Count; i++)
			{
				var v = lane[i];
				v.Step(dt, leader, _controller.MustStop((Approach)a));
				leader = v;

				if (!v.CrossedLine && v.S + Vehicle.Length / 2f > ApproachInfo.StopS)
				{
					v.CrossedLine = true;
					Stats.OnCrossed((Approach)a, v.WaitTime);
				}
			}

			for (int i = lane.Count - 1; i >= 0; i--)
			{
				if (lane[i].S > lane[i].RouteLen)
				{
					lane[i].QueueFree();
					lane.RemoveAt(i);
				}
			}

			Sensors[a].Update(lane);
		}

		Stats.Sample(dt, Sensors);
		CheckConflicts();
	}

	private void TrySpawn(int a, List<Vehicle> lane)
	{
		if (Spawner.Pending[a] <= 0) return;
		// Only spawn if the entry zone is clear
		if (lane.Count > 0 && lane[lane.Count - 1].S < Vehicle.Length + Vehicle.SpawnClearance) return;

		double arrived = Spawner.TakeArrival(a, out Route route);
		var v = new Vehicle();
		AddChild(v);
		v.Init((Approach)a, route, _spawnCount++);
		v.WaitTime = (float)(_sim.SimTime - arrived);   // time already spent waiting to enter
		lane.Add(v);
	}

	// Conflict = two cars from DIFFERENT approaches almost touching near the junction
	private void CheckConflicts()
	{
		_near.Clear();
		for (int a = 0; a < 4; a++)
			foreach (var v in Lanes[a])
				if (v.Position.LengthSquared() < 144f) _near.Add(v);   // within 12 m of the center

		bool conflict = false;
		for (int i = 0; i < _near.Count && !conflict; i++)
			for (int j = i + 1; j < _near.Count; j++)
				if (_near[i].From != _near[j].From &&
					_near[i].Position.DistanceTo(_near[j].Position) < ConflictDistance)
				{
					conflict = true;
					break;
				}

		if (conflict && !_conflictActive) ConflictCount++;
		_conflictActive = conflict;
	}

	// Full reset for a new test run: same seed + same rates = same arrivals
	public void ResetState(int seed, float[] ratesPerMinute)
	{
		for (int a = 0; a < 4; a++)
		{
			foreach (var v in Lanes[a]) v.QueueFree();
			Lanes[a].Clear();
		}
		Spawner.VehiclesPerMinute = (float[])ratesPerMinute.Clone();   // set rates BEFORE Reset
		Spawner.Reset(seed);
		Stats.Reset();
		ConflictCount = 0;
		_conflictActive = false;
		_spawnCount = 0;
		for (int a = 0; a < 4; a++) Sensors[a].Update(Lanes[a]);
	}

	// Vehicles that have arrived but not crossed the stop line yet (on the road or still waiting to enter)
	public void GetUnserved(out float waitSum, out int count, out float maxWait)
	{
		waitSum = 0f; count = 0; maxWait = 0f;
		for (int a = 0; a < 4; a++)
		{
			foreach (var v in Lanes[a])
			{
				if (v.CrossedLine) continue;
				waitSum += v.WaitTime; count++;
				if (v.WaitTime > maxWait) maxWait = v.WaitTime;
			}
			foreach (double arrival in Spawner.ArrivalTimes[a])
			{
				float w = (float)(_sim.SimTime - arrival);
				waitSum += w; count++;
				if (w > maxWait) maxWait = w;
			}
		}
	}
}
