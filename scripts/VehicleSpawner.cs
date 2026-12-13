using System.Collections.Generic;

public class VehicleSpawner
{
	// Vehicles per minute: North, South, East, West (ScenarioRunner overrides these)
	public float[] VehiclesPerMinute = { 4.5f, 4.5f, 4.5f, 4.5f };
	public float StraightShare = 0.60f;
	public float LeftShare = 0.25f;           // right turn = the remainder (15%)

	public int[] Pending = new int[4];                       // arrived but not yet placed on the road
	public Queue<double>[] ArrivalTimes = new Queue<double>[4];
	public Queue<Route>[] ArrivalRoutes = new Queue<Route>[4];

	private readonly System.Random[] _rng = new System.Random[4];
	private readonly System.Random[] _routeRng = new System.Random[4];
	private readonly double[] _nextArrival = new double[4];

	public VehicleSpawner(int seed) { Reset(seed); }

	public void Reset(int seed)
	{
		for (int i = 0; i < 4; i++)
		{
			_rng[i] = new System.Random(seed + i * 1000);          // arrival times
			_routeRng[i] = new System.Random(seed + i * 1000 + 17); // route choice
			Pending[i] = 0;
			ArrivalTimes[i] = new Queue<double>();
			ArrivalRoutes[i] = new Queue<Route>();
			_nextArrival[i] = NextGap(i);
		}
	}

	public void Update(double simTime)
	{
		for (int i = 0; i < 4; i++)
		{
			while (simTime >= _nextArrival[i])
			{
				ArrivalTimes[i].Enqueue(_nextArrival[i]);
				ArrivalRoutes[i].Enqueue(PickRoute(i));
				Pending[i]++;
				_nextArrival[i] += NextGap(i);
			}
		}
	}

	// Takes the next waiting vehicle for approach i; returns its arrival time and route
	public double TakeArrival(int i, out Route route)
	{
		Pending[i]--;
		route = ArrivalRoutes[i].Dequeue();
		return ArrivalTimes[i].Dequeue();
	}

	private Route PickRoute(int i)
	{
		double x = _routeRng[i].NextDouble();
		if (x < StraightShare) return Route.Straight;
		if (x < StraightShare + LeftShare) return Route.Left;
		return Route.Right;
	}

	// Random gap between arrivals (exponential = realistic random traffic)
	private double NextGap(int i)
	{
		double rate = VehiclesPerMinute[i] / 60.0;
		if (rate <= 0) return double.MaxValue;
		return -System.Math.Log(1.0 - _rng[i].NextDouble()) / rate;
	}
}
