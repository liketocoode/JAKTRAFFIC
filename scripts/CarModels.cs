using System.Collections.Generic;
using Godot;

// Loads the car models from res://scenes/cars.tscn and prepares them for the simulation.
public static class CarModels
{
	public const string ScenePath = "res://scenes/cars.tscn";
	public const float TargetLength = 4.0f;     // must match Vehicle.Length
	public const bool FlipFront = false;        // set to true if the cars drive backwards

	// Optional: exact node names of the cars inside cars.tscn. Empty = automatic detection.
	// Example: { "CarRed", "CarBlue", "Truck" }
	public static readonly string[] ModelNames = { };

	private class Entry
	{
		public Node3D Node;
		public Transform3D BaseT;    // original rotation/scale of the model, without its position
		public Transform3D Pivot;    // moves, turns and scales the model to fit the simulation
	}

	private static readonly List<Entry> Entries = new List<Entry>();
	private static bool _loaded;

	public static int Count
	{
		get { Load(); return Entries.Count; }
	}

	// Returns a ready-to-use car (front = -Z, centered, bottom on y = 0), or null if none are available
	public static Node3D CreateCar(int index)
	{
		Load();
		if (Entries.Count == 0) return null;

		Entry e = Entries[((index % Entries.Count) + Entries.Count) % Entries.Count];
		var wrapper = new Node3D();
		var pivot = new Node3D { Transform = e.Pivot };

		var model = (Node3D)e.Node.Duplicate((int)(Node.DuplicateFlags.Groups | Node.DuplicateFlags.UseInstantiation));
		model.Transform = e.BaseT;   // keeps the model's own rotation/scale, drops its position in the lineup

		pivot.AddChild(model);
		wrapper.AddChild(pivot);
		return wrapper;
	}

	private static void Load()
	{
		if (_loaded) return;
		_loaded = true;

		var scene = GD.Load<PackedScene>(ScenePath);
		if (scene == null)
		{
			GD.PushWarning($"[CarModels] Cannot load {ScenePath}. Using box cars.");
			return;
		}

		Node root = scene.Instantiate();   // stays outside the scene tree, used only as a template holder

		// Candidate cars = direct children that contain meshes
		var kids = new List<Node3D>();
		var report = "";
		foreach (Node c in root.GetChildren())
		{
			if (c is not Node3D n || !HasMesh(n)) continue;
			if (ModelNames.Length > 0 && System.Array.IndexOf(ModelNames, n.Name.ToString()) < 0) continue;
			kids.Add(n);
			report += $" {n.Name}";
		}
		GD.Print($"[CarModels] root '{root.Name}' has {kids.Count} mesh children:{report}");

		var chosen = new List<Node3D>();
		if (kids.Count == 1)
		{
			chosen.Add(kids[0]);
		}
		else if (kids.Count > 1 && (ModelNames.Length > 0 || LooksLikeSeparateCars(kids)))
		{
			chosen.AddRange(kids);
			GD.Print("[CarModels] treating each child as a separate car");
		}
		else if (root is Node3D r3 && HasMesh(r3))
		{
			chosen.Add(r3);
			GD.Print("[CarModels] treating the whole scene as ONE car (children look like parts)");
		}

		foreach (Node3D t in chosen)
		{
			var baseT = new Transform3D(t.Transform.Basis, Vector3.Zero);
			Aabb box = default;
			bool has = false;
			Collect(t, baseT, ref box, ref has);
			if (!has) continue;

			Vector3 size = box.Size;
			float len = Mathf.Max(size.X, size.Z);
			if (len < 0.001f) continue;

			float s = TargetLength / len;
			float yaw = size.X > size.Z ? Mathf.Pi / 2f : 0f;   // make the long axis point along Z
			if (FlipFront) yaw += Mathf.Pi;

			var rot = new Basis(Vector3.Up, yaw);
			Basis full = rot.Scaled(new Vector3(s, s, s));
			Vector3 c = box.GetCenter();
			Vector3 anchor = new Vector3(c.X, box.Position.Y, c.Z);   // bottom center of the model

			Entries.Add(new Entry
			{
				Node = t,
				BaseT = baseT,
				Pivot = new Transform3D(full, -(full * anchor))
			});

			int tris = CountTriangles(t);
			GD.Print($"[CarModels] '{t.Name}': size {size.X:F2} x {size.Y:F2} x {size.Z:F2}, " +
					 $"scale {s:F3}, triangles {tris}" + (tris > 5000 ? "  <-- heavy for this laptop" : ""));
		}

		if (Entries.Count == 0) GD.PushWarning("[CarModels] No usable car found in the scene. Using box cars.");
	}

	// True if the candidate children are all roughly car-sized (so they are separate cars, not parts)
	private static bool LooksLikeSeparateCars(List<Node3D> kids)
	{
		var lengths = new List<float>();
		float max = 0f;
		foreach (Node3D k in kids)
		{
			Aabb box = default;
			bool has = false;
			Collect(k, new Transform3D(k.Transform.Basis, Vector3.Zero), ref box, ref has);
			float l = has ? Mathf.Max(box.Size.X, box.Size.Z) : 0f;
			lengths.Add(l);
			if (l > max) max = l;
		}
		foreach (float l in lengths)
			if (l < 0.3f * max) return false;   // something much smaller = a wheel or part
		return true;
	}

	private static bool HasMesh(Node n)
	{
		if (n is MeshInstance3D mi && mi.Mesh != null) return true;
		foreach (Node c in n.GetChildren())
			if (HasMesh(c)) return true;
		return false;
	}

	// Bounding box of all meshes under 'node', expressed in the model's own space
	private static void Collect(Node node, Transform3D xf, ref Aabb box, ref bool has)
	{
		if (node is MeshInstance3D mi && mi.Mesh != null && mi.Visible)
		{
			Aabb a = xf * mi.GetAabb();
			box = has ? box.Merge(a) : a;
			has = true;
		}
		foreach (Node c in node.GetChildren())
		{
			if (c is Node3D n3) Collect(n3, xf * n3.Transform, ref box, ref has);
		}
	}

	private static int CountTriangles(Node node)
	{
		int total = 0;
		if (node is MeshInstance3D mi && mi.Mesh != null) total += mi.Mesh.GetFaces().Length / 3;
		foreach (Node c in node.GetChildren()) total += CountTriangles(c);
		return total;
	}
}
