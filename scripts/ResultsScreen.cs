using System.Collections.Generic;
using Godot;

public partial class ResultsScreen : CanvasLayer
{
	private static readonly Color CBg = new Color("#0d1117");
	private static readonly Color CCard = new Color("#21262d");
	private static readonly Color CLine = new Color("#30363d");
	private static readonly Color CText = new Color("#e6edf3");
	private static readonly Color CMuted = new Color("#8b949e");
	private static readonly Color CAccent = new Color("#1f6feb");

	private ScenarioRunner _run;
	private Control _root;
	private float _scale = 1f;
	private bool _portrait;
	private float _load = ScenarioRunner.LoadHigh;           // 1 = 60 veh/min, 2/3 = 40 veh/min

	private BarChart _chartWait, _chartThru;
	private Label _info, _gains;
	private Button _btnMed, _btnHigh;

	public void Init(ScenarioRunner run)
	{
		_run = run;
		Layer = 20;
		Visible = false;
		GetViewport().SizeChanged += OnResized;
		_run.BatchFinished += Open;
		Build();
	}

	public override void _ExitTree()
	{
		if (GetViewport() != null) GetViewport().SizeChanged -= OnResized;
		if (_run != null) _run.BatchFinished -= Open;
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (e is not InputEventKey k || !k.Pressed || k.Echo) return;
		if (k.Keycode == Key.R) { if (Visible) Close(); else Open(); }
		else if (k.Keycode == Key.Escape && Visible) Close();
	}

	public void Open() { Visible = true; UpdateView(); }
	public void Close() { Visible = false; }

	// ---------- layout ----------

	private int S(float v) => Mathf.RoundToInt(v * _scale);

	private void ComputeLayout()
	{
		Vector2 vp = GetViewport().GetVisibleRect().Size;
		_portrait = vp.Y > vp.X;
		_scale = Mathf.Clamp((_portrait ? vp.X : vp.Y) / 720f, 0.6f, 2.5f);
	}

	private void OnResized()
	{
		bool oldP = _portrait;
		float oldS = _scale;
		ComputeLayout();
		if (oldP != _portrait || Mathf.Abs(oldS - _scale) > 0.01f) { Build(); UpdateView(); }
	}

	private void Build()
	{
		ComputeLayout();
		_root?.QueueFree();

		var panel = new PanelContainer();
		panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		var sb = new StyleBoxFlat { BgColor = CBg };
		sb.SetContentMarginAll(S(22));
		panel.AddThemeStyleboxOverride("panel", sb);

		var v = new VBoxContainer();
		v.AddThemeConstantOverride("separation", S(10));
		panel.AddChild(v);

		// Title row
		var top = new HBoxContainer();
		var title = Lbl("HASIL PERBANDINGAN · Waktu Tetap vs Adaptif", 20, CText);
		title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		top.AddChild(title);
		var close = Btn("Tutup [R]", Close, false);
		close.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
		close.CustomMinimumSize = new Vector2(S(110), S(30));
		top.AddChild(close);
		v.AddChild(top);

		v.AddChild(Lbl("Data dari simulasi (bukan sistem kendali nyata) · rata-rata semua seed yang sudah diuji", 11, CMuted));

		// Load selector + folder button
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", S(6));
		row.AddChild(Lbl("Beban:", 12, CMuted));
		_btnMed = Btn($"{ScenarioRunner.LoadMedium * 60f:F0} kend/menit", () => { _load = ScenarioRunner.LoadMedium; UpdateView(); }, true);
		_btnHigh = Btn($"{ScenarioRunner.LoadHigh * 60f:F0} kend/menit", () => { _load = ScenarioRunner.LoadHigh; UpdateView(); }, true);
		var folder = Btn("Buka folder CSV", () => OS.ShellOpen(ProjectSettings.GlobalizePath("user://")), false);
		row.AddChild(_btnMed);
		row.AddChild(_btnHigh);
		row.AddChild(folder);
		v.AddChild(row);

		_info = Lbl("", 11, CMuted);
		_info.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		v.AddChild(_info);

		// Charts
		var grid = new GridContainer { Columns = _portrait ? 1 : 2 };
		grid.AddThemeConstantOverride("h_separation", S(16));
		grid.AddThemeConstantOverride("v_separation", S(10));
		_chartWait = MakeChart("Rata-rata waktu tunggu (detik) · lebih rendah lebih baik", "F1");
		_chartThru = MakeChart("Throughput (kendaraan/jam) · lebih tinggi lebih baik", "F0");
		grid.AddChild(_chartWait);
		grid.AddChild(_chartThru);
		v.AddChild(grid);

		_gains = Lbl("", 13, CText);
		_gains.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		v.AddChild(_gains);

		var foot = Lbl(
			"Metode: waktu tunggu mencakup semua kendaraan yang tiba, termasuk yang belum melewati garis henti. " +
			"Pembanding: waktu tetap 20 dtk hijau / 3 kuning / 2 semua merah. " +
			"Parameter adaptif disetel memakai seed 12345; seed lain adalah data uji yang tidak dipakai menyetel.",
			10, CMuted);
		foot.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		v.AddChild(foot);

		AddChild(panel);
		_root = panel;
	}

	private BarChart MakeChart(string title, string format)
	{
		return new BarChart
		{
			Title = title,
			NumberFormat = format,
			UiScale = _scale,
			CustomMinimumSize = new Vector2(_portrait ? 0 : S(420), S(240)),
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
		};
	}

	// ---------- data ----------

	private void UpdateView()
	{
		if (_root == null) return;
		int ns = ScenarioRunner.Scenarios.Length;
		var groups = new string[ns];
		var wA = new float[ns]; var wB = new float[ns];
		var tA = new float[ns]; var tB = new float[ns];
		var seeds = new SortedSet<int>();
		int minN = int.MaxValue;

		for (int s = 0; s < ns; s++)
		{
			groups[s] = ScenarioRunner.Scenarios[s].Name;
			int nA = Aggregate(s, ControlMode.FixedTime, seeds, out wA[s], out tA[s]);
			int nB = Aggregate(s, ControlMode.Adaptive, seeds, out wB[s], out tB[s]);
			minN = Mathf.Min(minN, Mathf.Min(nA, nB));
		}
		if (minN == int.MaxValue) minN = 0;

		_chartWait.GroupNames = groups; _chartWait.ValuesA = wA; _chartWait.ValuesB = wB;
		_chartThru.GroupNames = groups; _chartThru.ValuesA = tA; _chartThru.ValuesB = tB;
		_chartWait.QueueRedraw();
		_chartThru.QueueRedraw();

		_btnMed.SetPressedNoSignal(Mathf.IsEqualApprox(_load, ScenarioRunner.LoadMedium));
		_btnHigh.SetPressedNoSignal(Mathf.IsEqualApprox(_load, ScenarioRunner.LoadHigh));

		string seedText = seeds.Count > 0 ? string.Join(", ", seeds) : "-";
		_info.Text = $"Durasi {(int)_run.Duration} dtk per uji · seed: {seedText} · uji per sel (min): {minN}\n" +
					 $"CSV: {_run.CsvPath}";

		string gains = "Perubahan Adaptif terhadap Waktu Tetap:\n";
		for (int s = 0; s < ns; s++)
		{
			if (float.IsNaN(wA[s]) || float.IsNaN(wB[s]) || wA[s] <= 0f || tA[s] <= 0f)
			{
				gains += $"{groups[s]}: belum ada data lengkap\n";
				continue;
			}
			float dw = (wB[s] - wA[s]) / wA[s] * 100f;
			float dt = (tB[s] - tA[s]) / tA[s] * 100f;
			gains += $"{groups[s]}: waktu tunggu {dw:+0.0;-0.0}% · throughput {dt:+0.0;-0.0}%\n";
		}
		_gains.Text = gains.TrimEnd();
	}

	// Mean over all stored runs matching scenario, mode, load and duration
	private int Aggregate(int scenario, ControlMode mode, SortedSet<int> seeds, out float meanWait, out float meanThru)
	{
		float sumW = 0f, sumT = 0f;
		int n = 0;
		foreach (var r in _run.AllResults)
		{
			if (r.Scenario != ScenarioRunner.Scenarios[scenario].Name) continue;
			if (r.Mode != mode) continue;
			if (!Mathf.IsEqualApprox(r.LoadFactor, _load)) continue;
			if (!Mathf.IsEqualApprox(r.Duration, _run.Duration)) continue;
			sumW += r.AvgWaitAll;
			sumT += r.ThroughputPerHour;
			seeds.Add(r.Seed);
			n++;
		}
		meanWait = n > 0 ? sumW / n : float.NaN;
		meanThru = n > 0 ? sumT / n : float.NaN;
		return n;
	}

	// ---------- small UI helpers ----------

	private Label Lbl(string text, float size, Color color)
	{
		var l = new Label { Text = text };
		l.AddThemeFontSizeOverride("font_size", S(size));
		l.AddThemeColorOverride("font_color", color);
		return l;
	}

	private StyleBoxFlat Flat(Color c, float margin = 0f)
	{
		var s = new StyleBoxFlat { BgColor = c };
		s.SetCornerRadiusAll(S(3));
		s.SetContentMarginAll(S(margin));
		return s;
	}

	private Button Btn(string text, System.Action onPressed, bool toggle)
	{
		var b = new Button
		{
			Text = text,
			ToggleMode = toggle,
			FocusMode = Control.FocusModeEnum.None,
			CustomMinimumSize = new Vector2(0, S(30))
		};
		b.AddThemeFontSizeOverride("font_size", S(12));
		foreach (string c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
			b.AddThemeColorOverride(c, CText);
		b.AddThemeStyleboxOverride("normal", Flat(CCard, 4));
		b.AddThemeStyleboxOverride("hover", Flat(CLine, 4));
		b.AddThemeStyleboxOverride("pressed", Flat(CAccent, 4));
		b.AddThemeStyleboxOverride("hover_pressed", Flat(CAccent, 4));
		b.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
		b.Pressed += () => onPressed();
		return b;
	}
}
