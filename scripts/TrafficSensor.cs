using System.Collections.Generic;

// Virtual sensor covering the whole approach lane, up to the stop line.
public class TrafficSensor
{
	public Approach Approach { get; }
	public int QueueCount;       // waiting vehicles
	public float QueueLength;    // meters from stop line to rear of last waiting car
	public float MaxWait;        // longest wait among waiting vehicles (s)
	public float AvgWait;        // average wait among waiting vehicles (s)
	public int Approaching;      // all vehicles before the stop line (moving or waiting)
	public int Arriving;                    // moving vehicles within 25 m of the stop line
	private const float ArrivingRange = 25f;

	public TrafficSensor(Approach a) { Approach = a; }

	public void Update(List<Vehicle> lane)
	{
		QueueCount = 0; Approaching = 0; Arriving = 0;
		QueueLength = 0f; MaxWait = 0f;
		float waitSum = 0f;

		foreach (var v in lane)
		{
			float front = v.S + Vehicle.Length / 2f;
			if (front > ApproachInfo.StopS) continue;   // already crossed the line
			Approaching++;
			if (!v.IsWaiting)
			{
				if (ApproachInfo.StopS - front <= ArrivingRange) Arriving++;
				continue;
			}

			QueueCount++;
			waitSum += v.WaitTime;
			if (v.WaitTime > MaxWait) MaxWait = v.WaitTime;
			float rear = ApproachInfo.StopS - (v.S - Vehicle.Length / 2f);
			if (rear > QueueLength) QueueLength = rear;
		}
		AvgWait = QueueCount > 0 ? waitSum / QueueCount : 0f;
	}
}
