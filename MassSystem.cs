using System.Globalization;
using System.Text;

namespace GravitySim;

public class MassSystem
{
    protected MassObject[] objects = Array.Empty<MassObject>();
    protected double startupAspectRatio;
    protected MyRectangle startRegion;

    protected bool allowAggregation = true;

    protected string title;
    protected int numObjects;
    protected double strengthOfGravity = -0.6;
    protected double initialVelocity = 0.0;
    protected double minDistanceSquared = 5.0;
    protected long startingSeed = 0;

    public MassSystem(string title, int size, double aspectRatio)
    {
        numObjects = size;
        this.title = title;
        startupAspectRatio = aspectRatio;
        startRegion = new MyRectangle(0.0, 0.0, 1000.0 * aspectRatio, 1000.0);
    }

    public virtual void InitializeObjects()
    {
        startingSeed = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        objects = new MassObject[numObjects];
    }

    protected Random CreateRandom() => new Random(unchecked((int)startingSeed));

    public string Title => title;
    public int NumObjects => objects.Length;
    public MyRectangle StartRegion { get => startRegion; set => startRegion = value; }
    public double StrengthOfGravity { get => strengthOfGravity; set => strengthOfGravity = value; }
    public double InitialVelocity { get => initialVelocity; set => initialVelocity = value; }
    public double MinDistance { get => minDistanceSquared; set => minDistanceSquared = value; }
    public bool AllowAggregation { get => allowAggregation; set => allowAggregation = value; }
    public MassObject[] Objects => objects;
    public long StartingSeed { get => startingSeed; set => startingSeed = value; }

    // Invalid input leaves the current value unchanged.
    public void SetStrengthOfGravity(string text)
    {
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double v))
            strengthOfGravity = v;
    }

    public void SetInitialVelocity(string text)
    {
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double v))
            initialVelocity = v;
    }

    public void Animate()
    {
        foreach (var o in objects)
            o.ClearAccel();

        if (objects.Length > BruteForceThreshold)
            ComputeAccelBarnesHut();
        else
            ComputeAccelBruteForce();

        foreach (var o in objects)
            o.Move();

        if (autoCenter || autoScale)
            CalcAutoDisplay();
    }

    private const int BruteForceThreshold = 100;
    private const double Theta = 0.7;
    private readonly QuadTree quadTree = new();

    private int[] mergeWith = Array.Empty<int>();

    private void ComputeAccelBarnesHut()
    {
        quadTree.Build(objects);

        if (mergeWith.Length != objects.Length)
            mergeWith = new int[objects.Length];
        Array.Fill(mergeWith, -1);

        double theta2 = Theta * Theta;
        double g = strengthOfGravity;
        double minDist2 = minDistanceSquared;
        bool aggregate = allowAggregation;
        int[] merges = mergeWith;
        var objs = objects;

        Parallel.For(0, objs.Length, i =>
        {
            if (objs[i].Active)
                quadTree.ComputeAccel(i, theta2, g, minDist2, aggregate, merges);
        });

        if (!aggregate) return;
        for (int i = 0; i < objs.Length; i++)
        {
            int j = merges[i];
            if (j < 0 || !objs[i].Active || !objs[j].Active) continue;
            var a = objs[i];
            var b = objs[j];
            double momentumX = a.Mass * a.VelX + b.Mass * b.VelX;
            double momentumY = a.Mass * a.VelY + b.Mass * b.VelY;
            a.Mass += b.Mass;
            a.VelX = momentumX / a.Mass;
            a.VelY = momentumY / a.Mass;
            b.Active = false;
        }
    }

    private void ComputeAccelBruteForce()
    {
        // Force = G * m1 * m2 / d^2
        // Accel1X = G * m2 * deltaX / d^3
        for (int i = 0; i < objects.Length - 1; i++)
        {
            if (!objects[i].Active)
                continue;

            for (int j = i + 1; j < objects.Length; ++j)
            {
                if (!objects[i].Active)
                    break;
                if (!objects[j].Active)
                    continue;

                double deltaX = objects[i].X - objects[j].X;
                double deltaY = objects[i].Y - objects[j].Y;
                double d2 = deltaX * deltaX + deltaY * deltaY;

                if (d2 < minDistanceSquared)
                {
                    d2 = minDistanceSquared;
                    if (allowAggregation)
                    {
                        double momentumX = objects[i].Mass * objects[i].VelX + objects[j].Mass * objects[j].VelX;
                        double momentumY = objects[i].Mass * objects[i].VelY + objects[j].Mass * objects[j].VelY;
                        objects[i].Mass += objects[j].Mass;
                        objects[i].VelX = momentumX / objects[i].Mass;
                        objects[i].VelY = momentumY / objects[i].Mass;
                        objects[j].Active = false;
                    }
                }

                double distance = Math.Sqrt(d2);
                double gf = strengthOfGravity / (d2 * distance);

                objects[i].AddAccelX(deltaX * gf * objects[j].Mass);
                objects[i].AddAccelY(deltaY * gf * objects[j].Mass);

                objects[j].AddAccelX(-deltaX * gf * objects[i].Mass);
                objects[j].AddAccelY(-deltaY * gf * objects[i].Mass);
            }
        }
    }

    protected void InitRandomObjects(int startIndex)
    {
        Random rand = CreateRandom();
        double mass = 0.1;

        for (int i = startIndex; i < objects.Length; i++)
        {
            double x = startRegion.X + rand.NextDouble() * startRegion.Width;
            double y = startRegion.Y + rand.NextDouble() * startRegion.Height;

            var mo = new MassObject(mass, 3.0, x, y);

            if (rand.Next(2) == 0)
            {
                mo.VelX = (0.5 - rand.NextDouble()) / 5.0;
                mo.VelY = 0.0;
            }
            else
            {
                mo.VelX = 0.0;
                mo.VelY = (0.5 - rand.NextDouble()) / 5.0;
            }

            objects[i] = mo;
        }
    }

    public override string ToString()
    {
        var c = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.Append(title).Append('\n');
        sb.Append(startupAspectRatio.ToString("F6", c)).Append('\n');
        sb.Append(strengthOfGravity.ToString("F6", c)).Append('\n');
        sb.Append(objects.Length.ToString(c)).Append('\n');
        foreach (var mo in objects)
            sb.Append(mo.ToString()).Append('\n');
        return sb.ToString();
    }

    public void SnapshotToFile()
    {
        long timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 100;
        string filename = $"GravSim_{timestamp}.csv";
        if (!File.Exists(filename))
            File.WriteAllText(filename, ToString());
    }

    public static MassSystem FromFile(string filename)
    {
        var c = CultureInfo.InvariantCulture;
        string[] lines = File.ReadAllLines(filename);

        string title = lines[0];
        double aspectRatio = double.Parse(lines[1], c);
        double gravity = double.Parse(lines[2], c);
        int count = int.Parse(lines[3], c);

        var system = new MassSystem(title, count, aspectRatio);
        system.StrengthOfGravity = gravity;
        system.objects = new MassObject[count];
        for (int i = 0; i < count; i++)
            system.objects[i] = MassObject.FromString(lines[4 + i]);

        return system;
    }

    // experimental

    private double totalMass;
    private double centerOfMassX;
    private double centerOfMassY;

    private bool autoCenter = false;
    private bool autoScale = false;

    public void CalcAutoDisplay()
    {
        double minDisplayX = objects[0].X;
        double minDisplayY = objects[0].Y;
        double maxDisplayX = minDisplayX;
        double maxDisplayY = minDisplayY;

        centerOfMassX = objects[0].X * objects[0].Mass / totalMass;
        centerOfMassY = objects[0].Y * objects[0].Mass / totalMass;

        for (int i = 1; i < objects.Length; i++)
        {
            double x = objects[i].X;
            double y = objects[i].Y;
            maxDisplayX = Math.Max(x, maxDisplayX);
            maxDisplayY = Math.Max(y, maxDisplayY);
            minDisplayX = Math.Min(x, minDisplayX);
            minDisplayY = Math.Min(y, minDisplayY);

            if (autoCenter)
            {
                centerOfMassX += x * objects[i].Mass / totalMass;
                centerOfMassX += y * objects[i].Mass / totalMass;
            }
        }

        if (autoScale)
        {
            double width = maxDisplayX - minDisplayX;
            double height = maxDisplayY - minDisplayY;

            if (width > height)
            {
                startRegion.X = minDisplayX;
                startRegion.Y = minDisplayY - (width - height) / 2;
                startRegion.Width = width;
                startRegion.Height = width;
            }
            else
            {
                startRegion.X = minDisplayX - (height - width) / 2;
                startRegion.Y = minDisplayY;
                startRegion.Width = height;
                startRegion.Height = height;
            }
        }

        if (autoCenter)
        {
            startRegion.X = centerOfMassX - startRegion.Width / 2;
            startRegion.Y = centerOfMassY - startRegion.Width / 2;
        }
    }

    public bool AutoCenter { get => autoCenter; set => autoCenter = value; }
    public bool AutoScale { get => autoScale; set => autoScale = value; }
    public double CenterOfMassX => centerOfMassX;
    public double CenterOfMassY => centerOfMassY;
}
