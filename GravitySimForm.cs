using System.Globalization;

namespace GravitySim;

public class GravitySimForm : Form
{
    private const double ZoomStepFactor = 1.5;
    private const int InitialSimulationStyle = 0;

    private readonly Random rand = new();
    private readonly List<MassSystem> massSystems = new();
    private MassSystem selectedSystem;
    private Color[] colors = Array.Empty<Color>();
    private double zoomFactor = 1.0;
    private bool animationActive;

    private readonly CanvasPanel canvas;
    private readonly ComboBox systemChoice = new();
    private readonly Button startButton = new();
    private readonly Button resetButton = new();
    private readonly TextBox gText = new();
    private readonly TextBox vText = new();
    private readonly Label zoomLabel = new();
    private readonly CheckBox aggregationCb = new();
    private readonly System.Windows.Forms.Timer timer = new();

    public GravitySimForm()
    {
        Text = "Gravity Simulator";
        StartPosition = FormStartPosition.Manual;
        Rectangle area = Screen.PrimaryScreen!.WorkingArea;
        Bounds = area;
        BackColor = Color.Black;

        double aspectRatio = (double)area.Width / area.Height;
        massSystems.Add(new BigBangSystem(30000, aspectRatio));
        massSystems.Add(new NoLargeMasses(5000, aspectRatio));
        massSystems.Add(new OneLargeMass(5000, aspectRatio));
        massSystems.Add(new TwoLargeMasses(5000, aspectRatio));
        selectedSystem = massSystems[InitialSimulationStyle];

        canvas = new CanvasPanel(this) { Dock = DockStyle.Fill, BackColor = Color.Black };
        canvas.MouseClick += Canvas_MouseClick;
        Controls.Add(canvas);
        Controls.Add(SetupInputPanel());

        ResetZoom();
        selectedSystem.InitializeObjects();
        InitColors();
        SetZoomLabel();

        timer.Interval = 16;
        timer.Tick += (_, _) =>
        {
            if (animationActive)
                selectedSystem.Animate();
            canvas.Invalidate();
        };
        timer.Start();
    }

    private Control SetupInputPanel()
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            BackColor = Color.Black,
            WrapContents = false,
        };

        systemChoice.DropDownStyle = ComboBoxStyle.DropDownList;
        systemChoice.Width = 120;
        foreach (var ms in massSystems)
            systemChoice.Items.Add(ms.Title);
        systemChoice.SelectedIndex = InitialSimulationStyle;
        panel.Controls.Add(systemChoice);

        startButton.Text = "Start";
        panel.Controls.Add(startButton);
        resetButton.Text = "Reset";
        panel.Controls.Add(resetButton);

        panel.Controls.Add(MakeLabel("G:"));
        gText.Width = 70;
        StyleText(gText);
        gText.Text = FormatG(selectedSystem.StrengthOfGravity);
        panel.Controls.Add(gText);

        panel.Controls.Add(MakeLabel("Vel:"));
        vText.Width = 60;
        StyleText(vText);
        vText.Text = FormatV(selectedSystem.InitialVelocity);
        panel.Controls.Add(vText);

        aggregationCb.Text = "Allow Aggregation";
        aggregationCb.ForeColor = Color.White;
        aggregationCb.BackColor = Color.Black;
        aggregationCb.AutoSize = true;
        aggregationCb.Checked = selectedSystem.AllowAggregation;
        panel.Controls.Add(aggregationCb);

        zoomLabel.ForeColor = Color.White;
        zoomLabel.AutoSize = true;
        zoomLabel.Margin = new Padding(3, 6, 3, 0);
        panel.Controls.Add(zoomLabel);

        aggregationCb.CheckedChanged += (_, _) =>
            selectedSystem.AllowAggregation = aggregationCb.Checked;

        startButton.Click += (_, _) =>
        {
            if (startButton.Text == "Start")
                RestartSystem();
            animationActive = !animationActive;
            startButton.Text = animationActive ? "Pause" : "Play";
            systemChoice.Enabled = !animationActive;
            resetButton.Enabled = !animationActive;
        };

        resetButton.Click += (_, _) =>
        {
            startButton.Text = "Start";
            ResetZoom();
            RestartSystem();
        };

        systemChoice.SelectedIndexChanged += (_, _) =>
        {
            startButton.Text = "Start";
            int idx = systemChoice.SelectedIndex;
            if (idx == -1) return;

            selectedSystem = massSystems[idx];
            ResetZoom();
            gText.Text = FormatG(selectedSystem.StrengthOfGravity);
            vText.Text = FormatV(selectedSystem.InitialVelocity);
            RestartSystem();
        };

        return panel;
    }

    private static Label MakeLabel(string text) => new()
    {
        Text = text,
        ForeColor = Color.White,
        AutoSize = true,
        Margin = new Padding(3, 6, 3, 0),
    };

    private static void StyleText(TextBox tb)
    {
        tb.ForeColor = Color.White;
        tb.BackColor = Color.Black;
    }

    private static string FormatG(double g) => g.ToString("F6", CultureInfo.InvariantCulture);
    private static string FormatV(double v) => v.ToString(CultureInfo.InvariantCulture);

    private void RestartSystem()
    {
        SaveSettingsToSystem();
        selectedSystem.InitializeObjects();
        InitColors();
        canvas.Invalidate();
    }

    private void SaveSettingsToSystem()
    {
        SetZoomLabel();
        selectedSystem.SetStrengthOfGravity(gText.Text);
        selectedSystem.SetInitialVelocity(vText.Text);
        selectedSystem.AllowAggregation = aggregationCb.Checked;
    }

    private void ResetZoom()
    {
        zoomFactor = selectedSystem is BigBangSystem ? Math.Pow(ZoomStepFactor, 4.0) : 1.0;
        SetZoomLabel();
    }

    private void SetZoomLabel() =>
        zoomLabel.Text = string.Format(CultureInfo.CurrentCulture, "Zoom: {0:F2}", zoomFactor);

    private void InitColors()
    {
        colors = new Color[selectedSystem.NumObjects];
        colors[0] = Color.Yellow;
        for (int i = 1; i < colors.Length; i++)
            colors[i] = FromHsb((float)rand.NextDouble(), 1.0f, 1.0f);
    }

    // Equivalent of java.awt.Color.getHSBColor with s = b = 1.
    private static Color FromHsb(float hue, float saturation, float brightness)
    {
        float h = (hue - (float)Math.Floor(hue)) * 6.0f;
        float f = h - (float)Math.Floor(h);
        float p = brightness * (1.0f - saturation);
        float q = brightness * (1.0f - saturation * f);
        float t = brightness * (1.0f - saturation * (1.0f - f));
        (float r, float g, float b) = (int)h switch
        {
            0 => (brightness, t, p),
            1 => (q, brightness, p),
            2 => (p, brightness, t),
            3 => (p, q, brightness),
            4 => (t, p, brightness),
            _ => (brightness, p, q),
        };
        return Color.FromArgb((int)(r * 255.0f + 0.5f), (int)(g * 255.0f + 0.5f), (int)(b * 255.0f + 0.5f));
    }

    private void Canvas_MouseClick(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
            zoomFactor *= ZoomStepFactor;
        else
            zoomFactor /= ZoomStepFactor;

        SetZoomLabel();
        canvas.Invalidate();
    }

    private void PaintSystem(Graphics g, int canvasWidth, int canvasHeight)
    {
        MyRectangle startRegion = selectedSystem.StartRegion;
        MassObject[] massObjects = selectedSystem.Objects;

        double scaleX = canvasWidth / startRegion.Width * zoomFactor;
        double scaleY = canvasHeight / startRegion.Height * zoomFactor;
        double xOffset = (1 - zoomFactor) * canvasWidth / 2.0;
        double yOffset = (1 - zoomFactor) * canvasHeight / 2.0;

        using var brush = new SolidBrush(Color.White);
        using var pen = new Pen(Color.White);

        for (int i = 0; i < massObjects.Length && i < colors.Length; i++)
        {
            var mo = massObjects[i];
            if (!mo.Active) continue;

            int x = (int)(scaleX * mo.X + xOffset);
            int y = (int)(scaleY * mo.Y + yOffset);
            int size = (int)mo.Radius;

            if (size > 10)
            {
                pen.Color = colors[i];
                g.DrawEllipse(pen, x, y, size, size);
            }
            else
            {
                brush.Color = colors[i];
                g.FillEllipse(brush, x, y, size, size);
            }
        }
    }

    private sealed class CanvasPanel : Panel
    {
        private readonly GravitySimForm owner;

        public CanvasPanel(GravitySimForm owner)
        {
            this.owner = owner;
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            owner.PaintSystem(e.Graphics, ClientSize.Width, ClientSize.Height);
        }
    }
}
