using Godot;

public partial class DashboardController : CanvasLayer
{
	private static readonly Color CBg = new Color("#0d1117");
	private static readonly Color CCard = new Color("#21262d");
	private static readonly Color CLine = new Color("#30363d");
	private static readonly Color CText = new Color("#e6edf3");
	private static readonly Color CMuted = new Color("#8b949e");
	private static readonly Color CAccent = new Color("#1f6feb");
	private static readonly Color CBar = new Color("#58a6ff");
	private static readonly Color CGreen = new Color("#3fb950");
	private static readonly Color CYellow = new Color("#d29922");
	private static readonly Color CRed = new Color("#f85149");

	private SimulationManager _sim;
	private TrafficController _ctrl;
	private VehicleManager _veh;
	private CameraRig _cam;

	private Control _panel;
	private float _scale = 1f;
	private bool _portrait;
	private bool _previewPortrait;
	private double _accum;

	private readonly ColorRect[] _dots = new ColorRect[4];
	private readonly Label[] _states = new Label[4];
	private readonly Label[] _counts = new Label[4];
	private readonly Label[] _queues = new Label[4];
	private readonly ProgressBar[] _bars = new ProgressBar[4];
	private Label _mode, _phase;
	private Label _timeVal, _avgWait, _maxWait, _thru, _avgQ, _crossed, _pending, _conflicts, _reason;
	private Button _btnFixed, _btnAdaptive, _btnPause, _btnX1, _btnX5, _btnX10, _btnX30;
	public ScenarioRunner Runner;
	private bool Locked => Runner != null && Runner.Running;
	public TestPanel Tests;
		
	public void Init(SimulationManager sim, TrafficController ctrl, VehicleManager veh, CameraRig cam)
	{
		_sim = sim; _ctrl = ctrl; _veh = veh; _cam = cam;
		Layer = 10;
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
		if (_accum < 0.1) return;   // refresh at 10 Hz
		_accum = 0;
		Refresh();
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (e is not InputEventKey k || !k.Pressed || k.Echo) return;
		switch (k.Keycode)
		{
			case Key.Space: _sim.Paused = !_sim.Paused; break;
			case Key.M: ToggleMode(); break;
			case Key.Key1: _sim.StepsPerFrame = 1; break;
			case Key.Key2: _sim.StepsPerFrame = 5; break;
			case Key.Key3: _sim.StepsPerFrame = 10; break;
			case Key.Key4: _sim.StepsPerFrame = 30; break;
			case Key.F2:   // preview portrait layout
				_previewPortrait = !_previewPortrait;
				DisplayServer.WindowSetSize(_previewPortrait ? new Vector2I(540, 960) : new Vector2I(1280, 720));
				break;
						case Key.C: _cam.CycleView(); break;
			case Key.H:
				Visible = !Visible;
				if (Tests != null) Tests.Visible = Visible;
				break;
		}
		Refresh();
	}

	private void ToggleMode()
	{
		if (Locked) return;
		_ctrl.Mode = _ctrl.Mode == ControlMode.FixedTime ? ControlMode.Adaptive : ControlMode.FixedTime;
	}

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
		bool oldPortrait = _portrait;
		float oldScale = _scale;
		ComputeLayout();
		if (oldPortrait != _portrait || Mathf.Abs(oldScale - _scale) > 0.01f)
		{
			Build();
			Refresh();
		}
	}

	// ---------- building the UI ----------

	private void Build()
	{
		ComputeLayout();
		_panel?.QueueFree();

		var panel = new PanelContainer();
		var sb = new StyleBoxFlat { BgColor = new Color(CBg, 0.96f), BorderColor = CLine };
		if (_portrait) sb.BorderWidthTop = 1; else sb.BorderWidthLeft = 1;
		sb.SetContentMarginAll(S(14));
		panel.AddThemeStyleboxOverride("panel", sb);

		if (_portrait)   // dock at bottom, height = content height
		{
			panel.AnchorLeft = 0; panel.AnchorRight = 1; panel.AnchorTop = 1; panel.AnchorBottom = 1;
			panel.OffsetLeft = 0; panel.OffsetRight = 0; panel.OffsetBottom = 0; panel.OffsetTop = -1;
			panel.GrowVertical = Control.GrowDirection.Begin;
		}
		else             // dock at right, fixed width
		{
			panel.AnchorLeft = 1; panel.AnchorRight = 1; panel.AnchorTop = 0; panel.AnchorBottom = 1;
			panel.OffsetLeft = -S(340); panel.OffsetRight = 0; panel.OffsetTop = 0; panel.OffsetBottom = 0;
			panel.GrowHorizontal = Control.GrowDirection.Begin;
		}

		var v = new VBoxContainer();
		v.AddThemeConstantOverride("separation", S(8));
		panel.AddChild(v);

		// Header
		v.AddChild(Lbl("JAKTRAFFIC", 22, CText));
		v.AddChild(Lbl("Hanya Simulasi", 11, CMuted));

		// Signals & queues
		v.AddChild(Lbl("SINYAL & ANTREAN", 11, CMuted));
		_mode = Lbl("", 13, CText);
		_phase = Lbl("", 13, CText);
		v.AddChild(_mode);
		v.AddChild(_phase);

		string[] names = { "Utara", "Selatan", "Timur", "Barat" };
		var approaches = new GridContainer { Columns = _portrait ? 2 : 1 };
		approaches.AddThemeConstantOverride("h_separation", S(14));
		approaches.AddThemeConstantOverride("v_separation", S(8));
		for (int i = 0; i < 4; i++) approaches.AddChild(BuildApproach(i, names[i]));
		v.AddChild(approaches);

		// Metrics
		v.AddChild(Lbl("METRIK", 11, CMuted));
		var m = new GridContainer { Columns = _portrait ? 4 : 2 };
		m.AddThemeConstantOverride("h_separation", S(10));
		m.AddThemeConstantOverride("v_separation", S(3));
		_timeVal = Metric(m, "Waktu simulasi");
		_avgWait = Metric(m, "Rata-rata tunggu");
		_maxWait = Metric(m, "Tunggu terlama");
		_thru = Metric(m, "Throughput");
		_avgQ = Metric(m, "Rata-rata antrean");
		_crossed = Metric(m, "Kendaraan lewat");
		_pending = Metric(m, "Belum masuk jalan");
		_conflicts = Metric(m, "Konflik");
		_reason = Metric(m, "Alasan ganti fase");
		v.AddChild(m);

		// Controls
		v.AddChild(Lbl("KONTROL", 11, CMuted));
		var row1 = new HBoxContainer();
		row1.AddThemeConstantOverride("separation", S(6));
		_btnFixed = Btn("Waktu Tetap", () => { if (!Locked) _ctrl.Mode = ControlMode.FixedTime; });
		_btnAdaptive = Btn("Adaptif", () => { if (!Locked) _ctrl.Mode = ControlMode.Adaptive; });
		row1.AddChild(_btnFixed);
		row1.AddChild(_btnAdaptive);
		v.AddChild(row1);

		var row2 = new HBoxContainer();
		row2.AddThemeConstantOverride("separation", S(6));
		_btnPause = Btn("Jeda", () => _sim.Paused = !_sim.Paused);
		_btnX1 = Btn("1×", () => _sim.StepsPerFrame = 1);
		_btnX5 = Btn("5×", () => _sim.StepsPerFrame = 5);
		_btnX10 = Btn("10×", () => _sim.StepsPerFrame = 10);
		_btnX30 = Btn("30×", () => _sim.StepsPerFrame = 30);
		row2.AddChild(_btnPause);
		row2.AddChild(_btnX1);
		row2.AddChild(_btnX5);
		row2.AddChild(_btnX10);
		row2.AddChild(_btnX30);
		v.AddChild(row2);

		AddChild(panel);
		_panel = panel;
	}

	private Control BuildApproach(int i, string name)
	{
		var box = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		box.AddThemeConstantOverride("separation", S(3));

		var row1 = new HBoxContainer();
		row1.AddThemeConstantOverride("separation", S(6));
		_dots[i] = new ColorRect
		{
			CustomMinimumSize = new Vector2(S(12), S(12)),
			SizeFlagsVertical = Control.SizeFlags.ShrinkCenter
		};
		row1.AddChild(_dots[i]);
		row1.AddChild(Lbl(name, 14, CText));
		_states[i] = Lbl("", 12, CMuted);
		row1.AddChild(_states[i]);
		_counts[i] = Lbl("", 11, CMuted, HorizontalAlignment.Right);
		_counts[i].SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		row1.AddChild(_counts[i]);
		box.AddChild(row1);

		var row2 = new HBoxContainer();
		row2.AddThemeConstantOverride("separation", S(6));
		_bars[i] = new ProgressBar
		{
			MinValue = 0,
			MaxValue = ApproachInfo.StopS,
			ShowPercentage = false,
			CustomMinimumSize = new Vector2(0, S(8)),
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
			SizeFlagsVertical = Control.SizeFlags.ShrinkCenter
		};
		_bars[i].AddThemeStyleboxOverride("background", Flat(CCard));
		_bars[i].AddThemeStyleboxOverride("fill", Flat(CBar));
		row2.AddChild(_bars[i]);
		_queues[i] = Lbl("", 11, CMuted, HorizontalAlignment.Right);
		_queues[i].CustomMinimumSize = new Vector2(S(100), 0);
		row2.AddChild(_queues[i]);
		box.AddChild(row2);
		return box;
	}

	private Label Metric(GridContainer g, string name)
	{
		var n = Lbl(name, 12, CMuted);
		n.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		g.AddChild(n);
		var val = Lbl("-", 13, CText, HorizontalAlignment.Right);
		g.AddChild(val);
		return val;
	}

	private Label Lbl(string text, float size, Color color, HorizontalAlignment align = HorizontalAlignment.Left)
	{
		var l = new Label { Text = text, HorizontalAlignment = align };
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

	private Button Btn(string text, System.Action onPressed)
	{
		var b = new Button
		{
			Text = text,
			ToggleMode = true,
			FocusMode = Control.FocusModeEnum.None,
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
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
		b.Pressed += () => { onPressed(); Refresh(); };
		return b;
	}

	// ---------- live update ----------

	private void Refresh()
	{
		if (_panel == null) return;
		var stats = _veh.Stats;

		for (int i = 0; i < 4; i++)
		{
			SignalState st = _ctrl.GetState((Approach)i);
			Color c = st == SignalState.Green ? CGreen : st == SignalState.Yellow ? CYellow : CRed;
			_dots[i].Color = c;
			_states[i].Text = st == SignalState.Green ? "HIJAU" : st == SignalState.Yellow ? "KUNING" : "MERAH";
			_states[i].AddThemeColorOverride("font_color", c);

			var s = _veh.Sensors[i];
			_counts[i].Text = $"jalan {_veh.Lanes[i].Count} · lewat {stats.Crossed[i]}";
			_bars[i].Value = s.QueueLength;
			_queues[i].Text = $"antre {s.QueueCount} ({s.QueueLength:F0} m)";
		}

		bool adaptive = _ctrl.Mode == ControlMode.Adaptive;
		_mode.Text = "Mode: " + (adaptive ? "Adaptif" : "Waktu Tetap");
		_phase.Text = $"Fase: {_ctrl.StageName} ({_ctrl.TimeInStage:F1} dtk)";

		double t = _sim.SimTime;
		_timeVal.Text = $"{(int)(t / 60):00}:{(int)(t % 60):00}";
		_avgWait.Text = $"{stats.AvgWait:F1} dtk";
		_maxWait.Text = $"{stats.MaxWait:F1} dtk";
		_thru.Text = $"{stats.ThroughputPerHour:F0} /jam";
		_avgQ.Text = $"{stats.AvgQueue:F1} kend.";
		_crossed.Text = $"{stats.TotalCrossed}";
		int pending = 0;
		foreach (int p in _veh.Spawner.Pending) pending += p;
		_pending.Text = $"{pending}";
		_conflicts.Text = $"{_veh.ConflictCount}";
		_conflicts.AddThemeColorOverride("font_color", _veh.ConflictCount > 0 ? CRed : CText);
		_reason.Text = adaptive ? ReasonText(_ctrl.Adaptive.LastReason) : "-";

		_btnFixed.SetPressedNoSignal(!adaptive);
		_btnAdaptive.SetPressedNoSignal(adaptive);
		_btnPause.SetPressedNoSignal(_sim.Paused);
		_btnPause.Text = _sim.Paused ? "Lanjut" : "Jeda";
		_btnX1.SetPressedNoSignal(_sim.StepsPerFrame == 1);
		_btnX5.SetPressedNoSignal(_sim.StepsPerFrame == 5);
		_btnX10.SetPressedNoSignal(_sim.StepsPerFrame == 10);
		_btnX30.SetPressedNoSignal(_sim.StepsPerFrame == 30);

		// Keep the 3D view centered in the free area
		Vector2 inset = !Visible ? Vector2.Zero
			: (_portrait ? new Vector2(0, _panel.Size.Y) : new Vector2(_panel.Size.X, 0));
		if (inset.DistanceTo(_cam.ViewInsetPx) > 1f)
		{
			_cam.ViewInsetPx = inset;
			_cam.Apply();
		}
	}

	private static string ReasonText(string r) => r switch
	{
		"pressure" => "tekanan antrean",
		"max green" => "hijau maksimum",
		"starvation" => "cegah tunggu lama",
		"gap-out" => "antrean habis",
		_ => "-"
	};
}
