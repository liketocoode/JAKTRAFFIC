using System.Collections.Generic;
using System.Globalization;
using Godot;

public class Scenario
{
	public string Name;
	public float[] Rates;   // vehicles per minute at full load: North, South, East, West
}

public class RunResult
{
	public int Seed;
	public string Scenario;
	public ControlMode Mode;
	public float Duration;
	public float LoadFactor;            // 2/3 = 40 veh/min total, 1 = 60 veh/min total
	public int Arrived;                 // crossed + still waiting (must match across modes)
	public int Crossed;
	public int Unserved;                // arrived but not yet across the stop line
	public int Conflicts;
	public float AvgWaitAll;            // includes unserved vehicles
	public float AvgWaitCrossed;        // crossed vehicles only
	public float MaxWaitAll;
	public float ThroughputPerHour;
	public float AvgQueue;
	public int GreenPhases;
	public float AvgGreen;
	public int[] CrossedByApproach = new int[4];
}

public partial class ScenarioRunner : Node
{
	public static readonly Scenario[] Scenarios =
	{
		new Scenario { Name = "Seimbang", Rates = new[] { 15f, 15f, 15f, 15f } },
		new Scenario { Name = "NS padat", Rates = new[] { 24f, 24f, 6f, 6f } },
		new Scenario { Name = "EW padat", Rates = new[] { 6f, 6f, 24f, 24f } },
	};

	public static readonly int[] SeedOptions = { 12345, 777, 2026 };   // 12345 was used to tune the algorithm

	public int Seed = 12345;
	public float Duration = 600f;                // simulated seconds per run
	public const float LoadMedium = 0.3f;        // 18 veh/min total ("Sedang")
	public const float LoadHigh = 0.45f;         // 27 veh/min total ("Padat")
	public float LoadFactor = LoadMedium;
	public int SelectedScenario;

	public bool Running { get; private set; }
	public int RunIndex { get; private set; }
	public int RunTotal { get; private set; }
	public int CurrentScenario { get; private set; }
	public ControlMode CurrentMode { get; private set; }

	public readonly List<RunResult> Results = new List<RunResult>();      // latest batch
	public readonly List<RunResult> AllResults = new List<RunResult>();   // whole session (charts + CSV)
	public string CsvPath { get; private set; }
	public event System.Action BatchFinished;

	private readonly Queue<(int scenario, ControlMode mode)> _queue = new Queue<(int scenario, ControlMode mode)>();
	private SimulationManager _sim;
	private TrafficController _ctrl;
	private VehicleManager _veh;
	private string _csvUserPath;

	// Create this node AFTER VehicleManager so it runs last in every tick
	public void Init(SimulationManager sim, TrafficController ctrl, VehicleManager veh)
	{
		_sim = sim; _ctrl = ctrl; _veh = veh;
		_sim.Tick += OnTick;

		string stamp = Time.GetDatetimeStringFromSystem().Replace(":", "").Replace("-", "").Replace("T", "_");
		_csvUserPath = $"user://jaktraffic_results_{stamp}.csv";
		CsvPath = ProjectSettings.GlobalizePath(_csvUserPath);
	}

	public override void _ExitTree()
	{
		if (_sim != null) _sim.Tick -= OnTick;
	}

	// ---------- commands used by the UI ----------

	public void Select(int index)
	{
		if (Running) return;
		SelectedScenario = index;
		ResetFree();
	}

	public void SetLoad(float factor)
	{
		if (Running) return;
		LoadFactor = factor;
		ResetFree();
	}

	public void SetSeed(int seed)
	{
		if (Running) return;
		Seed = seed;
		ResetFree();
	}

	public void ResetFree()   // also cancels a running batch
	{
		Running = false;
		_queue.Clear();
		ResetSimulation(SelectedScenario, _ctrl.Mode);
	}

	public void StartSelected()
	{
		StartBatch(new[]
		{
			(SelectedScenario, ControlMode.FixedTime),
			(SelectedScenario, ControlMode.Adaptive)
		});
	}

	public void StartAll()
	{
		var runs = new List<(int, ControlMode)>();
		for (int i = 0; i < Scenarios.Length; i++)
		{
			runs.Add((i, ControlMode.FixedTime));
			runs.Add((i, ControlMode.Adaptive));
		}
		StartBatch(runs);
	}

	// ---------- internals ----------

	private void StartBatch(IEnumerable<(int, ControlMode)> runs)
	{
		Results.Clear();
		_queue.Clear();
		foreach (var r in runs) _queue.Enqueue((r.Item1, r.Item2));
		RunTotal = _queue.Count;
		RunIndex = 0;
		StartNext();
	}

	private void StartNext()
	{
		var (scenario, mode) = _queue.Dequeue();
		RunIndex++;
		CurrentScenario = scenario;
		CurrentMode = mode;
		ResetSimulation(scenario, mode);
		Running = true;
	}

	private void ResetSimulation(int scenario, ControlMode mode)
	{
		_sim.Reset();
		_sim.Paused = false;
		_ctrl.ResetState();
		_ctrl.Mode = mode;

		float[] rates = (float[])Scenarios[scenario].Rates.Clone();
		for (int i = 0; i < 4; i++) rates[i] *= LoadFactor;
		_veh.ResetState(Seed, rates);
	}

	private void OnTick(float dt)
	{
		if (!Running || _sim.SimTime < Duration) return;

		Capture();
		if (_queue.Count > 0)
		{
			StartNext();
		}
		else
		{
			Running = false;
			_sim.Paused = true;   // freeze the final state so it can be inspected
			GD.Print("[JAKTRAFFIC] Batch complete.");
			BatchFinished?.Invoke();
		}
	}

	private void Capture()
	{
		var st = _veh.Stats;
		_veh.GetUnserved(out float unservedWait, out int unserved, out float unservedMax);
		int arrived = st.TotalCrossed + unserved;

		var r = new RunResult
		{
			Seed = Seed,
			Scenario = Scenarios[CurrentScenario].Name,
			Mode = CurrentMode,
			Duration = Duration,
			LoadFactor = LoadFactor,
			Arrived = arrived,
			Crossed = st.TotalCrossed,
			Unserved = unserved,
			Conflicts = _veh.ConflictCount,
			AvgWaitAll = arrived > 0 ? (st.TotalWaitSum + unservedWait) / arrived : 0f,
			AvgWaitCrossed = st.AvgWait,
			MaxWaitAll = Mathf.Max(st.MaxWait, unservedMax),
			ThroughputPerHour = st.ThroughputPerHour,
			AvgQueue = st.AvgQueue,
			GreenPhases = _ctrl.GreenPhases,
			AvgGreen = _ctrl.AvgGreen
		};
		for (int i = 0; i < 4; i++) r.CrossedByApproach[i] = st.Crossed[i];

		Results.Add(r);
		// Re-running the same experiment replaces the old row instead of duplicating it
		AllResults.RemoveAll(o => o.Seed == r.Seed && o.Scenario == r.Scenario && o.Mode == r.Mode
								  && Mathf.IsEqualApprox(o.LoadFactor, r.LoadFactor)
								  && Mathf.IsEqualApprox(o.Duration, r.Duration));
		AllResults.Add(r);
		ExportCsv();

		GD.Print(
			$"[RESULT] seed={r.Seed} | {r.Scenario} | {r.Mode} | load={r.LoadFactor * 60f:F0}/min | " +
			$"arrived={r.Arrived} crossed={r.Crossed} unserved={r.Unserved} " +
			$"avgWaitAll={r.AvgWaitAll:F2}s avgWaitCrossed={r.AvgWaitCrossed:F2}s " +
			$"maxWaitAll={r.MaxWaitAll:F1}s throughput={r.ThroughputPerHour:F0}/h " +
			$"avgQueue={r.AvgQueue:F2} conflicts={r.Conflicts} " +
			$"greens={r.GreenPhases} avgGreen={r.AvgGreen:F1}s " +
			$"crossedNSEW={r.CrossedByApproach[0]}/{r.CrossedByApproach[1]}/{r.CrossedByApproach[2]}/{r.CrossedByApproach[3]}");
		GD.Print($"[REASONS] {_ctrl.Adaptive.ReasonSummary()}");
	}

	// ---------- CSV (invariant culture: '.' decimals, ',' separators) ----------

	private static string F(float v, string fmt) => v.ToString(fmt, CultureInfo.InvariantCulture);

	public void ExportCsv()
	{
		using var f = FileAccess.Open(_csvUserPath, FileAccess.ModeFlags.Write);
		if (f == null)
		{
			GD.PushError("Cannot write CSV: " + _csvUserPath);
			return;
		}
		f.StoreLine("seed,scenario,load_veh_per_min,mode,duration_s,arrived,crossed,unserved," +
					"avg_wait_all_s,avg_wait_crossed_s,max_wait_all_s,throughput_per_h,avg_queue_veh," +
					"conflicts,green_phases,avg_green_s,crossed_N,crossed_S,crossed_E,crossed_W");
		foreach (var r in AllResults)
		{
			f.StoreLine(string.Join(",", new[]
			{
				r.Seed.ToString(CultureInfo.InvariantCulture), r.Scenario, F(r.LoadFactor * 60f, "F0"), r.Mode.ToString(),
				F(r.Duration, "F0"), r.Arrived.ToString(CultureInfo.InvariantCulture),
				r.Crossed.ToString(CultureInfo.InvariantCulture), r.Unserved.ToString(CultureInfo.InvariantCulture),
				F(r.AvgWaitAll, "F2"), F(r.AvgWaitCrossed, "F2"), F(r.MaxWaitAll, "F1"),
				F(r.ThroughputPerHour, "F0"), F(r.AvgQueue, "F2"),
				r.Conflicts.ToString(CultureInfo.InvariantCulture),
				r.GreenPhases.ToString(CultureInfo.InvariantCulture), F(r.AvgGreen, "F1"),
				r.CrossedByApproach[0].ToString(CultureInfo.InvariantCulture),
				r.CrossedByApproach[1].ToString(CultureInfo.InvariantCulture),
				r.CrossedByApproach[2].ToString(CultureInfo.InvariantCulture),
				r.CrossedByApproach[3].ToString(CultureInfo.InvariantCulture)
			}));
		}
	}
}
