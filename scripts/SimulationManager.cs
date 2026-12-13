using Godot;

public partial class SimulationManager : Node
{
	public const float Dt = 1f / 60f;
	public double SimTime { get; private set; }
	public int StepsPerFrame = 1;   // later: >1 = fast-forward for tests
	public bool Paused;
	public event System.Action<float> Tick;

	public override void _PhysicsProcess(double delta)
	{
		if (Paused) return;
		for (int i = 0; i < StepsPerFrame; i++)
		{
			SimTime += Dt;
			Tick?.Invoke(Dt);
		}
	}
	
	public void Reset() { SimTime = 0; }
}
