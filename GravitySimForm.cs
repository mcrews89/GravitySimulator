using System.Globalization;

namespace GravitySim;

public class GravitySimForm : Form
{
    private const double ZoomStepFactor = 1.5;
    private const int InitialSimulationStyle = 0;

    private readonly Random rand = new();
    private readonly List<MassSystem> massSystems = [];
    private MassSystem selectedSystem;
    private Color[] colors = [];
    private double zoomFactor = 1.0;
    private double panX;
    private double panY;
    private bool animationActive;

    private readonly CanvasPanel canvas;
    private readonly ComboBox systemChoice = new();
    private readonly Button startButton = new();
    private readonly Button resetButton = new();
    private readonly TextBox gText = new();
    private readonly TextBox vText = new();
    private readonly TextBox nText = new();
    private readonly Label vLabel = new();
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
        massSystems.Add(new BigBangSystem(20000, aspectRatio));
        massSystems.Add(new NoLargeMasses(30000, aspectRatio));
        massSystems.Add(new OneLargeMass(20000, aspectRatio));
        massSystems.Add(new TwoLargeMasses(20000, aspectRatio));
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

    private FlowLayoutPanel SetupInputPanel()
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            BackColor = Color.Black,
            WrapContents = false,
        };

        systemChoice.DropDownStyle = ComboBoxStyle.DropDownList;
        systemChoice.Width = 260;
        StyleCombo(systemChoice);
        foreach (var ms in massSystems)
            systemChoice.Items.Add(ms.Title);
        systemChoice.SelectedIndex = InitialSimulationStyle;
        panel.Controls.Add(systemChoice);

        startButton.Text = "Start";
        StyleButton(startButton);
        panel.Controls.Add(startButton);
        resetButton.Text = "Reset";
        StyleButton(resetButton);
        panel.Controls.Add(resetButton);

        panel.Controls.Add(MakeLabel("Num Objects:"));
        nText.Width = 110;
        StyleText(nText);
        nText.Text = selectedSystem.ObjectCount.ToString(CultureInfo.InvariantCulture);
        panel.Controls.Add(nText);

        panel.Controls.Add(MakeLabel("G:"));
        gText.Width = 170;
        StyleText(gText);
        gText.Text = FormatG(selectedSystem.StrengthOfGravity);
        panel.Controls.Add(gText);

        vLabel.Text = "Expansion Rate:";
        StyleLabel(vLabel);
        panel.Controls.Add(vLabel);
        vText.Width = 60;
        StyleText(vText);
        vText.Text = FormatV(selectedSystem.InitialVelocity);
        panel.Controls.Add(vText);
        UpdateVelocityVisibility();

        aggregationCb.Text = "Allow Aggregation";
        aggregationCb.ForeColor = ControlText;
        aggregationCb.BackColor = ControlBack;
        aggregationCb.Font = ControlFont;
        aggregationCb.AutoSize = true;
        aggregationCb.MinimumSize = new Size(0, ControlHeight);
        aggregationCb.Checked = selectedSystem.AllowAggregation;
        panel.Controls.Add(aggregationCb);

        StyleLabel(zoomLabel);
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
            nText.Text = selectedSystem.ObjectCount.ToString(CultureInfo.InvariantCulture);
            aggregationCb.Checked = selectedSystem.AllowAggregation;
            UpdateVelocityVisibility();
            RestartSystem();
        };

        return panel;
    }

    private const int ControlHeight = 40;
    private static readonly Color ControlText = Color.LightBlue;
    private static readonly Color ControlBack = Color.FromArgb(30, 30, 30);
    private static readonly Font ControlFont = new("Segoe UI", 12f, FontStyle.Bold);

    private static Label MakeLabel(string text)
    {
        var l = new Label { Text = text };
        StyleLabel(l);
        return l;
    }

    private static void StyleLabel(Label l)
    {
        l.AutoSize = true;
        l.MinimumSize = new Size(0, ControlHeight);
        l.TextAlign = ContentAlignment.MiddleLeft;
        l.Font = ControlFont;
        l.ForeColor = ControlText;
        l.BackColor = Color.Black;
        l.Margin = new Padding(3);
    }

    private static void StyleCombo(ComboBox c)
    {
        c.FlatStyle = FlatStyle.Flat;
        c.Font = ControlFont;
        c.ForeColor = ControlText;
        c.BackColor = ControlBack;
        c.DrawMode = DrawMode.OwnerDrawFixed;
        c.ItemHeight = ControlHeight - 8;
        c.DrawItem += (s, e) =>
        {
            if (e.Index < 0) return;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            using var back = new SolidBrush(selected ? Color.FromArgb(60, 60, 90) : ControlBack);
            using var fore = new SolidBrush(ControlText);
            e.Graphics.FillRectangle(back, e.Bounds);
            var text = ((ComboBox)s!).Items[e.Index]?.ToString() ?? string.Empty;
            var fmt = new StringFormat { LineAlignment = StringAlignment.Center };
            e.Graphics.DrawString(text, c.Font, fore, e.Bounds, fmt);
        };
    }

    private static void StyleButton(Button b)
    {
        b.AutoSize = false;
        b.Size = new Size(110, ControlHeight);
        b.Font = ControlFont;
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderColor = Color.LightBlue;
        b.BackColor = ControlBack;
        b.ForeColor = ControlText;
        b.UseVisualStyleBackColor = false;
    }

    private static void StyleText(TextBox tb)
    {
        tb.Font = ControlFont;
        tb.ForeColor = ControlText;
        tb.BackColor = ControlBack;
        tb.BorderStyle = BorderStyle.FixedSingle;
        tb.Multiline = true;
        tb.AcceptsReturn = false;
        tb.WordWrap = false;
        tb.Height = ControlHeight;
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

    private void UpdateVelocityVisibility()
    {
        vLabel.Visible = selectedSystem.HasInitialVelocity;
        vText.Visible = selectedSystem.HasInitialVelocity;
    }

    private void SaveSettingsToSystem()
    {
        SetZoomLabel();
        if (int.TryParse(nText.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n > 1)
            selectedSystem.ObjectCount = n;
        selectedSystem.SetStrengthOfGravity(gText.Text);
        selectedSystem.SetInitialVelocity(vText.Text);
        selectedSystem.AllowAggregation = aggregationCb.Checked;
    }

    private void ResetZoom()
    {
        zoomFactor = selectedSystem is BigBangSystem ? Math.Pow(ZoomStepFactor, 4.0) : 1.0;
        panX = 0;
        panY = 0;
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
        double w = canvas.ClientSize.Width;
        double h = canvas.ClientSize.Height;
        double oldZoom = zoomFactor;
        double oldOx = (1 - oldZoom) * w / 2.0 + panX;
        double oldOy = (1 - oldZoom) * h / 2.0 + panY;

        bool zoomIn = e.Button == MouseButtons.Left;
        zoomFactor = zoomIn ? zoomFactor * ZoomStepFactor : zoomFactor / ZoomStepFactor;
        double ratio = zoomFactor / oldZoom;

        // Zoom in: the clicked point moves to the center. Zoom out: the center stays fixed.
        double refX = zoomIn ? e.X : w / 2.0;
        double refY = zoomIn ? e.Y : h / 2.0;
        panX = w / 2.0 - ratio * (refX - oldOx) - (1 - zoomFactor) * w / 2.0;
        panY = h / 2.0 - ratio * (refY - oldOy) - (1 - zoomFactor) * h / 2.0;

        SetZoomLabel();
        canvas.Invalidate();
    }

    private void PaintSystem(Graphics g, int canvasWidth, int canvasHeight)
    {
        MyRectangle startRegion = selectedSystem.StartRegion;
        MassObject[] massObjects = selectedSystem.Objects;

        double scaleX = canvasWidth / startRegion.Width * zoomFactor;
        double scaleY = canvasHeight / startRegion.Height * zoomFactor;
        double xOffset = (1 - zoomFactor) * canvasWidth / 2.0 + panX;
        double yOffset = (1 - zoomFactor) * canvasHeight / 2.0 + panY;

        using var brush = new SolidBrush(Color.White);
        using var pen = new Pen(Color.White);

        for (int i = 0; i < massObjects.Length && i < colors.Length; i++)
        {
            var mo = massObjects[i];
            if (!mo.Active) continue;

            int size = (int)mo.Radius;
            int x = (int)(scaleX * mo.X + xOffset - size / 2.0);
            int y = (int)(scaleY * mo.Y + yOffset - size / 2.0);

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
