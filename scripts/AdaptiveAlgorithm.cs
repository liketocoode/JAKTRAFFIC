// Decides when the active green ends AND which approach goes next. Reads virtual sensors only.
public class AdaptiveAlgorithm
{
	public float MinGreen = 8f;          // seconds
	public float MaxGreen = 35f;
	public float WaitWeight = 0.2f;      // 1 s of waiting counts as 0.2 cars
	public float PressureRatio = 3f;     // best waiting approach must be this many times more urgent
	public float StarvationWait = 60f;   // seconds a car may wait on a red approach

	public string LastReason = "-";
	private int _nMax, _nStarve, _nGap, _nPressure;

	public float Score(TrafficSensor s) => s.QueueCount + WaitWeight * s.MaxWait;

	// Demand of one approach: waiting cars + cars about to arrive + weighted longest wait
	private float Demand(TrafficSensor s) => s.QueueCount + s.Arriving + WaitWeight * s.MaxWait;

	// sensors order: 0 = North, 1 = South, 2 = East, 3 = West
	public bool ShouldSwitch(float greenTime, TrafficSensor[] sensors, int active, out int next)
	{
		next = active;
		if (greenTime < MinGreen) return false;

		int best = -1; float bestDemand = -1f;
		int starved = -1; float starvedWait = 0f;
		for (int i = 0; i < 4; i++)
		{
			if (i == active) continue;
			TrafficSensor s = sensors[i];
			if (s.QueueCount == 0) continue;               // only approaches with waiting cars
			float d = Demand(s);
			if (d > bestDemand) { bestDemand = d; best = i; }
			if (s.MaxWait >= StarvationWait && s.MaxWait > starvedWait) { starvedWait = s.MaxWait; starved = i; }
		}
		if (best < 0) return false;                        // nobody waiting anywhere: stay green

		TrafficSensor cur = sensors[active];

		if (starved >= 0) { next = starved; return Switch("starvation"); }
		if (greenTime >= MaxGreen) { next = best; return Switch("max green"); }
		if (cur.QueueCount == 0 && cur.Arriving == 0) { next = best; return Switch("gap-out"); }
		if (bestDemand >= PressureRatio * (Demand(cur) + 1f)) { next = best; return Switch("pressure"); }

		return false;
	}

	public string ReasonSummary() =>
		$"maxgreen={_nMax} starvation={_nStarve} gapout={_nGap} pressure={_nPressure}";

	public void ResetCounts()
	{
		_nMax = 0; _nStarve = 0; _nGap = 0; _nPressure = 0;
		LastReason = "-";
	}

	private bool Switch(string reason)
	{
		LastReason = reason;
		switch (reason)
		{
			case "max green": _nMax++; break;
			case "starvation": _nStarve++; break;
			case "gap-out": _nGap++; break;
			case "pressure": _nPressure++; break;
		}
		return true;
	}
}
