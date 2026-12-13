using Godot;

public partial class IntersectionBuilder : Node3D
{
	private const float RoadWidth = 7f;   // 2 lanes x 3.5 m
	private const float RoadLength = 120f;
	private const float StopDist = 4.5f;  // stop line distance from center

	public override void _Ready()
	{
		var asphalt = new Color("#2b3038");
		var white = new Color("#e6edf3");

		AddBox(new Vector3(300, 0.1f, 300), new Vector3(0, -0.15f, 0), new Color("#161b22")); // ground
		AddBox(new Vector3(RoadWidth, 0.1f, RoadLength), new Vector3(0, -0.05f, 0), asphalt);  // N-S road
		AddBox(new Vector3(RoadLength, 0.1f, RoadWidth), new Vector3(0, -0.05f, 0), asphalt);  // E-W road

		// Dashed center lines
		for (float d = 5f; d < 58f; d += 4f)
		{
			AddBox(new Vector3(0.15f, 0.02f, 2f), new Vector3(0, 0.01f, -d), white); // north
			AddBox(new Vector3(0.15f, 0.02f, 2f), new Vector3(0, 0.01f, d), white);  // south
			AddBox(new Vector3(2f, 0.02f, 0.15f), new Vector3(d, 0.01f, 0), white);  // east
			AddBox(new Vector3(2f, 0.02f, 0.15f), new Vector3(-d, 0.01f, 0), white); // west
		}

		// Stop lines (one per incoming lane)
		AddBox(new Vector3(3.2f, 0.02f, 0.4f), new Vector3(1.75f, 0.01f, -StopDist), white);  // from north
		AddBox(new Vector3(3.2f, 0.02f, 0.4f), new Vector3(-1.75f, 0.01f, StopDist), white);  // from south
		AddBox(new Vector3(0.4f, 0.02f, 3.2f), new Vector3(StopDist, 0.01f, 1.75f), white);   // from east
		AddBox(new Vector3(0.4f, 0.02f, 3.2f), new Vector3(-StopDist, 0.01f, -1.75f), white); // from west
		AddChild(new CityScenery());
	}

	private void AddBox(Vector3 size, Vector3 position, Color color)
	{
		AddChild(new MeshInstance3D
		{
			Mesh = new BoxMesh { Size = size },
			Position = position,
			MaterialOverride = new StandardMaterial3D { AlbedoColor = color }
		});
	}
}
