using Godot;

public enum Approach { North = 0, South = 1, East = 2, West = 3 }   // where the car comes FROM
public enum Route { Straight = 0, Left = 1, Right = 2 }              // left-hand traffic

public static class ApproachInfo
{
	public const float SpawnDist = 60f;                 // spawn point distance from center
	public const float StopDist = 4.5f;                 // stop line distance from center
	public const float LaneOffset = 1.75f;
	public const float StopS = SpawnDist - StopDist;    // stop line, in route distance (55.5)
	public const float ExitS = SpawnDist * 2f;
	public const float ExitRun = 55.5f;                 // straight run after a turn
	public const float LeftRadius = 2.75f;              // short, easy turn
	public const float RightRadius = 6.25f;             // wide turn across the junction

	// Travel direction (left-hand traffic)
	public static Vector3 Dir(Approach a) => a switch
	{
		Approach.North => new Vector3(0, 0, 1),
		Approach.South => new Vector3(0, 0, -1),
		Approach.East => new Vector3(-1, 0, 0),
		_ => new Vector3(1, 0, 0),
	};

	// Driver's left-hand side
	public static Vector3 LeftVec(Approach a)
	{
		Vector3 d = Dir(a);
		return new Vector3(d.Z, 0, -d.X);
	}

	public static Vector3 SpawnPos(Approach a) => Dir(a) * -SpawnDist + LeftVec(a) * LaneOffset;

	public static float ArcLength(Route r) =>
		r == Route.Left ? Mathf.Pi * 0.5f * LeftRadius :
		r == Route.Right ? Mathf.Pi * 0.5f * RightRadius : 0f;

	public static float RouteLength(Route r) =>
		r == Route.Straight ? SpawnDist * 2f : StopS + ArcLength(r) + ExitRun;

	// Position and heading after traveling 's' meters along the route.
	// Local frame: u = forward from junction center, v = to the driver's left.
	public static void Evaluate(Approach a, Route r, float s, out Vector3 pos, out Vector3 heading)
	{
		float u, v, hu, hv;

		if (r == Route.Straight || s <= StopS)
		{
			u = -SpawnDist + s; v = LaneOffset; hu = 1f; hv = 0f;
		}
		else
		{
			float t = s - StopS;
			float arc = ArcLength(r);
			if (r == Route.Left)
			{
				if (t <= arc)
				{
					float phi = t / LeftRadius;
					u = -StopDist + LeftRadius * Mathf.Sin(phi);
					v = LaneOffset + LeftRadius * (1f - Mathf.Cos(phi));
					hu = Mathf.Cos(phi); hv = Mathf.Sin(phi);
				}
				else
				{
					u = -StopDist + LeftRadius;
					v = LaneOffset + LeftRadius + (t - arc);
					hu = 0f; hv = 1f;
				}
			}
			else
			{
				if (t <= arc)
				{
					float phi = t / RightRadius;
					u = -StopDist + RightRadius * Mathf.Sin(phi);
					v = (LaneOffset - RightRadius) + RightRadius * Mathf.Cos(phi);
					hu = Mathf.Cos(phi); hv = -Mathf.Sin(phi);
				}
				else
				{
					u = -StopDist + RightRadius;
					v = (LaneOffset - RightRadius) - (t - arc);
					hu = 0f; hv = -1f;
				}
			}
		}

		Vector3 f = Dir(a), l = LeftVec(a);
		pos = f * u + l * v;
		heading = f * hu + l * hv;
	}
}
