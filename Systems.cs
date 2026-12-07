namespace GravitySim;

public class BigBangSystem : MassSystem
{
    protected double startRadius = 2.0;
    protected double massIncrement = 0.2;
    protected double minimumMassPerObject = 0.1;
    protected double objectSize = 3.0;

    public BigBangSystem(int numObjects, double aspectRatio)
        : base("Big Bang", numObjects, aspectRatio)
    {
        strengthOfGravity = -10.0 / numObjects; // auto fine tune
        initialVelocity = 1.0;
        allowAggregation = false;
        HasInitialVelocity = true;
    }

    public override void InitializeObjects()
    {
        base.InitializeObjects();
        Random rand = CreateRandom();

        for (int i = 0; i < objects.Length; i++)
        {
            double mass = rand.NextDouble() * massIncrement + minimumMassPerObject;
            double direction = rand.NextDouble() * Math.PI * 2;

            double cos = Math.Cos(direction);
            double sin = Math.Sin(direction);

            double x = cos * startRadius + startRegion.X + startRegion.Width / 2;
            double y = -sin * startRadius + startRegion.Y + startRegion.Height / 2;

            double velX = cos * initialVelocity;
            double velY = -sin * initialVelocity;

            objects[i] = new MassObject(mass, objectSize, x, y, velX, velY);
        }
    }
}

public class NoLargeMasses : MassSystem
{
    public NoLargeMasses(int size, double aspectRatio)
        : base("No Large Mass", size, aspectRatio)
    {
        StrengthOfGravity = -2.0;
    }

    public override void InitializeObjects()
    {
        base.InitializeObjects();
        InitRandomObjects(0);
    }
}

public class OneLargeMass : MassSystem
{
    public OneLargeMass(int size, double aspectRatio)
        : base("One Large Mass", size, aspectRatio)
    {
        StrengthOfGravity = -0.2;
    }

    public override void InitializeObjects()
    {
        base.InitializeObjects();

        double x = startRegion.X + 0.5 * startRegion.Width;
        double y = startRegion.Y + 0.5 * startRegion.Height;
        objects[0] = new MassObject(100.0, 20.0, x, y, 0.0, 0.0);

        InitRandomObjects(1);
    }
}

public class TwoLargeMasses : MassSystem
{
    public TwoLargeMasses(int size, double aspectRatio)
        : base("Two Large Mass", size, aspectRatio)
    {
    }

    public override void InitializeObjects()
    {
        base.InitializeObjects();
        double velocity = 0.05;
        double mass = 100.0;

        double x = startRegion.X + 0.25 * startRegion.Width;
        double y = startRegion.Y + 0.25 * startRegion.Height;
        objects[0] = new MassObject(mass, 20.0, x, y, velocity, 0.0);

        x = startRegion.X + 0.75 * startRegion.Width;
        y = startRegion.Y + 0.75 * startRegion.Height;
        objects[1] = new MassObject(mass, 20.0, x, y, -velocity, 0.0);

        InitRandomObjects(2);
    }
}
