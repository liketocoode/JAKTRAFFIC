// Collects metrics from the running simulation. Nothing here is estimated or hard-coded.
public class TrafficStatistics
{
	public readonly int[] Crossed = new int[4];      // vehicles that crossed the stop line, per approach
	public readonly float[] WaitSum = new float[4];  // total wait of those vehicles (s)
	public float MaxWait;                            // longest wait of any crossed vehicle (s)

	private double _queueIntegral;   // vehicle-seconds spent in queues
	private double _time;            // simulated seconds sampled

	public void OnCrossed(Approach a, float wait)
	{
		int i = (int)a;
		Crossed[i]++;
		WaitSum[i] += wait;
		if (wait > MaxWait) MaxWait = wait;
	}

	public void Sample(float dt, TrafficSensor[] sensors)
	{
		int q = 0;
		foreach (var s in sensors) q += s.QueueCount;
		_queueIntegral += q * dt;
		_time += dt;
	}

	public int TotalCrossed
	{
		get { int t = 0; foreach (int c in Crossed) t += c; return t; }
	}

	public float AvgWait
	{
		get
		{
			float sum = 0f;
			foreach (float w in WaitSum) sum += w;
			int n = TotalCrossed;
			return n > 0 ? sum / n : 0f;
		}
	}
	
	public void Reset()
	{
		System.Array.Clear(Crossed, 0, 4);
		System.Array.Clear(WaitSum, 0, 4);
		MaxWait = 0f;
		_queueIntegral = 0;
		_time = 0;
	}

	public float TotalWaitSum
	{
		get { float s = 0f; foreach (float w in WaitSum) s += w; return s; }
	}
	
	public float AvgQueue => _time > 0 ? (float)(_queueIntegral / _time) : 0f;          // vehicles
	public float ThroughputPerHour => _time > 0 ? (float)(TotalCrossed / _time * 3600.0) : 0f;
}
