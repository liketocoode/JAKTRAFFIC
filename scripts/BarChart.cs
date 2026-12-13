using Godot;

public partial class BarChart : Control
{
	public string Title = "";
	public string[] GroupNames = new string[0];
	public float[] ValuesA = new float[0];   // NaN = no data
	public float[] ValuesB = new float[0];
	public string NameA = "Waktu Tetap";
	public string NameB = "Adaptif";
	public string NumberFormat = "F1";
	public float UiScale = 1f;

	private static readonly Color ColA = new Color("#8b949e");
	private static readonly Color ColB = new Color("#3fb950");
	private static readonly Color ColText = new Color("#e6edf3");
	private static readonly Color ColMuted = new Color("#8b949e");
	private static readonly Color ColLine = new Color("#30363d");

	public override void _Draw()
	{
		Font font = ThemeDB.FallbackFont;
		float k = UiScale;
		int fs = Mathf.RoundToInt(12 * k);
		int fsTitle = Mathf.RoundToInt(14 * k);

		float left = 12 * k, right = 12 * k, top = 54 * k, bottom = 28 * k;
		float plotW = Size.X - left - right;
		float plotH = Size.Y - top - bottom;
		if (plotW <= 10f || plotH <= 10f) return;
		float baseY = top + plotH;

		// Title + legend
		DrawString(font, new Vector2(left, 18 * k), Title, HorizontalAlignment.Left, -1, fsTitle, ColText);
		float ly = 40 * k;
		DrawRect(new Rect2(left, ly - 9 * k, 10 * k, 10 * k), ColA);
		DrawString(font, new Vector2(left + 14 * k, ly), NameA, HorizontalAlignment.Left, -1, fs, ColMuted);
		float widthA = font.GetStringSize(NameA, HorizontalAlignment.Left, -1, fs).X;
		float x2 = left + 14 * k + widthA + 16 * k;
		DrawRect(new Rect2(x2, ly - 9 * k, 10 * k, 10 * k), ColB);
		DrawString(font, new Vector2(x2 + 14 * k, ly), NameB, HorizontalAlignment.Left, -1, fs, ColMuted);

		// Scale
		float max = 0f;
		foreach (float v in ValuesA) if (!float.IsNaN(v) && v > max) max = v;
		foreach (float v in ValuesB) if (!float.IsNaN(v) && v > max) max = v;
		if (max <= 0f) max = 1f;
		max *= 1.18f;

		DrawLine(new Vector2(left, baseY), new Vector2(left + plotW, baseY), ColLine, 1f);

		int n = GroupNames.Length;
		if (n == 0) return;
		float gw = plotW / n;
		float bw = gw * 0.30f;
		for (int g = 0; g < n; g++)
		{
			float gx = left + g * gw;
			DrawBar(font, fs, gx + gw * 0.17f, bw, baseY, plotH, max, ValuesA, g, ColA);
			DrawBar(font, fs, gx + gw * 0.17f + bw + gw * 0.05f, bw, baseY, plotH, max, ValuesB, g, ColB);
			DrawString(font, new Vector2(gx, baseY + 18 * k), GroupNames[g], HorizontalAlignment.Center, gw, fs, ColText);
		}
	}

	private void DrawBar(Font font, int fs, float x, float w, float baseY, float plotH, float max,
						 float[] vals, int i, Color col)
	{
		if (i >= vals.Length) return;
		float v = vals[i];
		float h = 0f;
		string label = "-";
		if (!float.IsNaN(v))
		{
			h = v / max * plotH;
			DrawRect(new Rect2(x, baseY - h, w, h), col);
			label = v.ToString(NumberFormat);
		}
		float cx = x + w / 2f;
		DrawString(font, new Vector2(cx - 40 * UiScale, baseY - h - 4 * UiScale), label,
				   HorizontalAlignment.Center, 80 * UiScale, fs, ColText);
	}
}
