using Godot;

public partial class Main : Node3D
{
	public override void _Ready()
	{
		// Dark background + soft ambient light
		var env = new Godot.Environment
		{
			BackgroundMode = Godot.Environment.BGMode.Color,
			BackgroundColor = new Color("#0d1117"),
			AmbientLightSource = Godot.Environment.AmbientSource.Color,
			AmbientLightColor = new Color("#9fb0c3"),
			AmbientLightEnergy = 0.7f
		};
		AddChild(new WorldEnvironment { Environment = env });

		// Sun (shadows off = faster on Intel HD 520)
		AddChild(new DirectionalLight3D
		{
			RotationDegrees = new Vector3(-55, -30, 0),
			ShadowEnabled = false
		});
		
		var sim = new SimulationManager();
		AddChild(sim);

		// Controller must be created BEFORE the vehicle manager (it updates first each tick)
		var controller = new TrafficController();
		AddChild(controller);
		controller.Init(sim);

		var vehicles = new VehicleManager();
		vehicles.Init(sim, controller);
		AddChild(vehicles);
		
		controller.Sensors = vehicles.Sensors;
		controller.Mode = ControlMode.FixedTime; //Press M in game to switch
		var dashboard = new DashboardController();
		AddChild(dashboard);
		dashboard.Init(sim, controller, vehicles, GetNode<CameraRig>("CameraRig"));
		
		// Must be created after VehicleManager so it runs last in each tick
		var runner = new ScenarioRunner();
		AddChild(runner);
		runner.Init(sim, controller, vehicles);
		dashboard.Runner = runner;

		var tests = new TestPanel();
		AddChild(tests);
		tests.Init(runner, sim);
		tests.OpenResults = null;   // replaced below
		var results = new ResultsScreen();
		AddChild(results);
		results.Init(runner);
		tests.OpenResults = results.Open;
	}
}
