using Godot;

public partial class TestPanel : CanvasLayer
{
	private static readonly Color CBg = new Color("#0d1117");
	private static readonly Color CCard = new Color("#21262d");
	private static readonly Color CLine = new Color("#30363d");
	private static readonly Color CText = new Color("#e6edf3");
	private static readonly Color CMuted = new Color("#8b949e");
	private static readonly Color CAccent = new Color("#1f6feb");
	private static readonly Color CBar = new Color("#58a6ff");

	public System.Action OpenResults;     // set by Main

	private ScenarioRunner _run;
	private SimulationManager _sim;
	private Control _panel;
	private float _scale = 1f;
	private double _accum;

	private readonly Button[] _scn = new Button[3];
	private readonly Button[] _seedBtns = new Button[3];
	private Button _b5, _b10, _bLoadMed, _bLoadHigh, _bRun, _bAll, _bReset, _bResults;
	private Label _s1, _s2;
	private ProgressBar _prog;

	public void Init(ScenarioRunner run, SimulationManager sim)
	{
		_run = run; _sim = sim;
		Layer = 11;
		GetViewport().SizeChanged += OnResized;
		Build();
		Refresh();
	}

	public override void _ExitTree()
	{
		if (GetViewport() != null) GetViewport().SizeChanged -= OnResized;
	}

	public override void _Process(double delta)
	{
		_accum += delta;
		if (_accum < 0.1) return;
		_accum = 0;
		Refresh();
	}

	private int S(float v) => Mathf.RoundToInt(v * _scale);

	private void ComputeScale()
	{
		Vector2 vp = GetViewport().GetVisibleRect().Size;
		_scale = Mathf.Clamp((vp.Y > vp.X ? vp.X : vp.Y) / 720f, 0.6f, 2.5f);
	}

	private void OnResized()
	{
		float old = _scale;
		ComputeScale();
		if (Mathf.Abs(old - _scale) > 0.01f) { Build(); Refresh(); }
	}

	private void Build()
	{
		ComputeScale();
		_panel?.QueueFree();

		var panel = new PanelContainer { Position = new Vector2(S(12), S(12)) };
		var sb = new StyleBoxFlat { BgColor = new Color(CBg, 0.92f), BorderColor = CLine };
		sb.SetBorderWidthAll(1);
		sb.SetCornerRadiusAll(S(6));
		sb.SetContentMarginAll(S(12));
		panel.AddThemeStyleboxOverride("panel", sb);

		var v = new VBoxContainer { CustomMinimumSize = new Vector2(S(276), 0) };
		v.AddThemeConstantOverride("separation", S(8));
		panel.AddChild(v);

		v.AddChild(Lbl("UJI SKENARIO", 11, CMuted));

		var r1 = Row();
		for (int i = 0; i < 3; i++)
		{
			int idx = i;
			_scn[i] = Btn(ScenarioRunner.Scenarios[i].Name, () => _run.Select(idx), true);
			r1.AddChild(_scn[i]);
		}
		v.AddChild(r1);

		v.AddChild(Lbl("Beban lalu lintas", 11, CMuted));
		var rLoad = Row();
		_bLoadMed = Btn($"Sedang ({ScenarioRunner.LoadMedium * 60f:F0}/mnt)", () => _run.SetLoad(ScenarioRunner.LoadMedium), true);
		_bLoadHigh = Btn($"Padat ({ScenarioRunner.LoadHigh * 60f:F0}/mnt)", () => _run.SetLoad(ScenarioRunner.LoadHigh), true);
		rLoad.AddChild(_bLoadMed);
		rLoad.AddChild(_bLoadHigh);
		v.AddChild(rLoad);

		v.AddChild(Lbl("Durasi per uji", 11, CMuted));
		var r2 = Row();
		_b5 = Btn("5 menit", () => _run.Duration = 300f, true);
		_b10 = Btn("10 menit", () => _run.Duration = 600f, true);
		r2.AddChild(_b5);
		r2.AddChild(_b10);
		v.AddChild(r2);

		v.AddChild(Lbl("Seed acak (12345 = dipakai menyetel)", 11, CMuted));
		var rSeed = Row();
		for (int i = 0; i < 3; i++)
		{
			int seed = ScenarioRunner.SeedOptions[i];
			_seedBtns[i] = Btn(seed.ToString(), () => _run.SetSeed(seed), true);
			rSeed.AddChild(_seedBtns[i]);
		}
		v.AddChild(rSeed);

		var r3 = Row();
		_bRun = Btn("Jalankan 2 uji", () => _run.StartSelected(), false);
		_bAll = Btn("Semua (6 uji)", () => _run.StartAll(), false);
		r3.AddChild(_bRun);
		r3.AddChild(_bAll);
		v.AddChild(r3);

		_bReset = Btn("Reset / Hentikan", () => _run.ResetFree(), false);
		v.AddChild(_bReset);

		_bResults = Btn("Hasil & grafik [R]", () => OpenResults?.Invoke(), false);
		v.AddChild(_bResults);

		_prog = new ProgressBar
		{
			MinValue = 0, MaxValue = 100, ShowPercentage = false,
			CustomMinimumSize = new Vector2(0, S(8))
		};
		_prog.AddThemeStyleboxOverride("background", Flat(CCard));
		_prog.AddThemeStyleboxOverride("fill", Flat(CBar));
		v.AddChild(_prog);

		_s1 = Lbl("", 13, CText);
		_s2 = Lbl("", 12, CMuted);
		v.AddChild(_s1);
		v.AddChild(_s2);

		AddChild(panel);
		_panel = panel;
	}

	private HBoxContainer Row()
	{
		var r = new HBoxContainer();
		r.AddThemeConstantOverride("separation", S(6));
		return r;
	}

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
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
			CustomMinimumSize = new Vector2(0, S(30))
		};
		b.AddThemeFontSizeOverride("font_size", S(12));
		foreach (string c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
			b.AddThemeColorOverride(c, CText);
		b.AddThemeColorOverride("font_disabled_color", CMuted);
		b.AddThemeStyleboxOverride("normal", Flat(CCard, 4));
		b.AddThemeStyleboxOverride("hover", Flat(CLine, 4));
		b.AddThemeStyleboxOverride("pressed", Flat(CAccent, 4));
		b.AddThemeStyleboxOverride("hover_pressed", Flat(CAccent, 4));
		b.AddThemeStyleboxOverride("disabled", Flat(CBg, 4));
		b.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
		b.Pressed += () => { onPressed(); Refresh(); };
		return b;
	}

	private static string ModeName(ControlMode m) => m == ControlMode.Adaptive ? "Adaptif" : "Tetap";

	private void Refresh()
	{
		if (_panel == null) return;
		bool running = _run.Running;

		for (int i = 0; i < 3; i++)
		{
			_scn[i].SetPressedNoSignal(_run.SelectedScenario == i);
			_scn[i].Disabled = running;
			_seedBtns[i].SetPressedNoSignal(_run.Seed == ScenarioRunner.SeedOptions[i]);
			_seedBtns[i].Disabled = running;
		}
		_bLoadMed.SetPressedNoSignal(Mathf.IsEqualApprox(_run.LoadFactor, ScenarioRunner.LoadMedium));
		_bLoadHigh.SetPressedNoSignal(Mathf.IsEqualApprox(_run.LoadFactor, ScenarioRunner.LoadHigh));
		_bLoadMed.Disabled = running;
		_bLoadHigh.Disabled = running;
		_b5.SetPressedNoSignal(_run.Duration == 300f);
		_b10.SetPressedNoSignal(_run.Duration == 600f);
		_b5.Disabled = running;
		_b10.Disabled = running;
		_bRun.Disabled = running;
		_bAll.Disabled = running;

		if (running)
		{
			_s1.Text = $"Uji {_run.RunIndex}/{_run.RunTotal} · {ModeName(_run.CurrentMode)}";
			_s2.Text = $"{ScenarioRunner.Scenarios[_run.CurrentScenario].Name} · seed {_run.Seed} · {(int)_sim.SimTime}/{(int)_run.Duration} dtk";
			_prog.Value = Mathf.Clamp(_sim.SimTime / _run.Duration, 0.0, 1.0) * 100.0;
		}
		else
		{
			_s1.Text = _run.Results.Count > 0 ? "Selesai" : "Mode bebas";
			_s2.Text = $"{ScenarioRunner.Scenarios[_run.SelectedScenario].Name} · seed {_run.Seed} · {(int)_run.Duration} dtk";
			_prog.Value = 0;
		}
	}
}
