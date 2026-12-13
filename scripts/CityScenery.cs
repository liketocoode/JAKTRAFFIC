using System.Collections.Generic;
using Godot;

public partial class CityScenery : Node3D
{
	private readonly RandomNumberGenerator _rng = new RandomNumberGenerator();

	private static readonly Color[] BuildingColors =
	{
		new Color("#3d4a5c"), new Color("#4a5568"), new Color("#5b6577"),
		new Color("#46505f"), new Color("#566273"), new Color("#4b5b6b")
	};

	public override void _Ready()
	{
		GD.Print("[CityScenery] building scenery");
		_rng.Seed = 70;   // same city on every run
		AddSidewalks();
		AddBuildings();
		AddTrees();
		AddLamps();
		AddLandmark();
	}

	private void AddSidewalks()
	{
		var mat = new StandardMaterial3D { AlbedoColor = new Color("#2f3640") };
		for (int sx = -1; sx <= 1; sx += 2)
		for (int sz = -1; sz <= 1; sz += 2)
		{
			AddChild(new MeshInstance3D
			{
				Mesh = new BoxMesh { Size = new Vector3(56.5f, 0.3f, 56.5f) },
				Position = new Vector3(sx * 31.75f, 0.05f, sz * 31.75f),
				MaterialOverride = mat
			});
		}
	}

	private void AddBuildings()
	{
		var bodies = new List<Transform3D>();
		var bodyColors = new List<Color>();
		var bands = new List<Transform3D>();
		var bandColors = new List<Color>();
		const float baseY = 0.2f;

		for (int sx = -1; sx <= 1; sx += 2)
		for (int sz = -1; sz <= 1; sz += 2)
		for (int i = 0; i < 3; i++)
		for (int j = 0; j < 3; j++)
		{
			float cx = 17f + i * 16f + _rng.RandfRange(-1.5f, 1.5f);
			float cz = 17f + j * 16f + _rng.RandfRange(-1.5f, 1.5f);
			float w = _rng.RandfRange(8f, 12f);
			float d = _rng.RandfRange(8f, 12f);
			float dist = Mathf.Sqrt(cx * cx + cz * cz);
			float h = (4f + 0.3f * dist) * _rng.RandfRange(0.5f, 1f);   // near buildings stay low

			var pos = new Vector3(sx * cx, baseY + h / 2f, sz * cz);
			bodies.Add(new Transform3D(Basis.Identity.Scaled(new Vector3(w, h, d)), pos));
			bodyColors.Add(BuildingColors[_rng.RandiRange(0, BuildingColors.Length - 1)]);

			for (float y = 2.5f; y < h - 0.8f; y += 3.2f)
			{
				if (_rng.Randf() > 0.75f) continue;
				bands.Add(new Transform3D(
					Basis.Identity.Scaled(new Vector3(w + 0.12f, 0.55f, d + 0.12f)),
					new Vector3(pos.X, baseY + y, pos.Z)));
				bandColors.Add(_rng.Randf() < 0.5f ? new Color("#ffd98a") : new Color("#c9a45c"));
			}
		}

		var unitBox = new BoxMesh { Size = Vector3.One };
		AddMulti(unitBox, new StandardMaterial3D { VertexColorUseAsAlbedo = true }, bodies, bodyColors);
		AddMulti(unitBox, new StandardMaterial3D
		{
			VertexColorUseAsAlbedo = true,
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
		}, bands, bandColors);
	}

	private void AddTrees()
	{
		var trunks = new List<Transform3D>();
		var crowns = new List<Transform3D>();
		foreach (float d0 in new[] { 12f, 22f, 32f, 42f, 52f })
		{
			foreach (Vector3 p in RoadSidePositions(d0 + _rng.RandfRange(-1.5f, 1.5f), 6.0f))
			{
				trunks.Add(new Transform3D(Basis.Identity, new Vector3(p.X, 1.0f, p.Z)));
				crowns.Add(new Transform3D(Basis.Identity, new Vector3(p.X, 2.8f, p.Z)));
			}
		}
		AddMulti(new CylinderMesh { TopRadius = 0.15f, BottomRadius = 0.2f, Height = 1.6f, RadialSegments = 6 },
				 new StandardMaterial3D { AlbedoColor = new Color("#5c4033") }, trunks, null);
		AddMulti(new SphereMesh { Radius = 1.4f, Height = 2.8f, RadialSegments = 6, Rings = 3 },
				 new StandardMaterial3D { AlbedoColor = new Color("#2d6a4f") }, crowns, null);
	}

	private void AddLamps()
	{
		var poles = new List<Transform3D>();
		var heads = new List<Transform3D>();
		foreach (float d in new[] { 16f, 32f, 48f })
		{
			foreach (Vector3 p in RoadSidePositions(d, 4.8f))
				poles.Add(new Transform3D(Basis.Identity, new Vector3(p.X, 3.7f, p.Z)));
			foreach (Vector3 p in RoadSidePositions(d, 4.2f))
				heads.Add(new Transform3D(Basis.Identity, new Vector3(p.X, 7.1f, p.Z)));
		}
		AddMulti(new CylinderMesh { TopRadius = 0.08f, BottomRadius = 0.1f, Height = 7f, RadialSegments = 6 },
				 new StandardMaterial3D { AlbedoColor = new Color("#6e7681") }, poles, null);
		AddMulti(new BoxMesh { Size = new Vector3(0.7f, 0.2f, 0.7f) },
				 new StandardMaterial3D
				 {
					 AlbedoColor = new Color("#fff1c2"),
					 ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
				 }, heads, null);
	}

	// Simple Monas-style landmark far from the junction
	private void AddLandmark()
	{
		var stone = new StandardMaterial3D { AlbedoColor = new Color("#aab4c0") };
		var flame = new StandardMaterial3D
		{
			AlbedoColor = new Color("#ffc94d"),
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
		};
		AddPart(new BoxMesh { Size = new Vector3(18f, 3f, 18f) }, new Vector3(-80f, 1.5f, -80f), stone);
		AddPart(new BoxMesh { Size = new Vector3(11f, 3f, 11f) }, new Vector3(-80f, 4.5f, -80f), stone);
		AddPart(new CylinderMesh { TopRadius = 1.0f, BottomRadius = 2.2f, Height = 40f, RadialSegments = 8 },
				new Vector3(-80f, 26f, -80f), stone);
		AddPart(new SphereMesh { Radius = 2.4f, Height = 4.8f, RadialSegments = 8, Rings = 4 },
				new Vector3(-80f, 47.5f, -80f), flame);
	}

	private void AddPart(Mesh mesh, Vector3 pos, Material mat)
	{
		AddChild(new MeshInstance3D { Mesh = mesh, Position = pos, MaterialOverride = mat });
	}

	private static IEnumerable<Vector3> RoadSidePositions(float along, float lateral)
	{
		for (int sd = -1; sd <= 1; sd += 2)
		for (int sl = -1; sl <= 1; sl += 2)
		{
			yield return new Vector3(sl * lateral, 0, sd * along);   // along the N-S road
			yield return new Vector3(sd * along, 0, sl * lateral);   // along the E-W road
		}
	}

	private void AddMulti(Mesh mesh, Material mat, List<Transform3D> xf, List<Color> colors)
	{
		if (xf.Count == 0) return;
		var mm = new MultiMesh
		{
			TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
			UseColors = colors != null,
			Mesh = mesh,
			InstanceCount = xf.Count
		};
		for (int i = 0; i < xf.Count; i++)
		{
			mm.SetInstanceTransform(i, xf[i]);
			if (colors != null) mm.SetInstanceColor(i, colors[i]);
		}
		AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = mat });
	}
}
