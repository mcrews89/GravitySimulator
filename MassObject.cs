using System.Globalization;

namespace GravitySim;

public class MassObject
{
    public double Mass;
    public double Radius;
    public double X;
    public double Y;
    public double VelX;
    public double VelY;
    public double AccelX;
    public double AccelY;

    public bool Active = true;

    public MassObject(double mass, double x, double y)
        : this(mass, 5.0, x, y)
    {
    }

    public MassObject(double mass, double radius, double x, double y)
        : this(mass, radius, x, y, 0.0, 0.0)
    {
    }

    public MassObject(double mass, double radius, double x, double y, double velX, double velY)
    {
        Mass = mass;
        Radius = radius;
        X = x;
        Y = y;
        VelX = velX;
        VelY = velY;
    }

    public void ClearAccel()
    {
        AccelX = 0.0;
        AccelY = 0.0;
    }

    public void AddAccelX(double accelX) => AccelX += accelX;

    public void AddAccelY(double accelY) => AccelY += accelY;

    public void Move()
    {
        VelX += AccelX;
        VelY += AccelY;
        X += VelX;
        Y += VelY;
    }

    public void Aggregate(MassObject other)
    {
        double momentumX = Mass * VelX + other.Mass * other.VelX;
        double momentumY = Mass * VelY + other.Mass * other.VelY;
        Mass += other.Mass;
        VelX = momentumX / Mass;
        VelY = momentumY / Mass;
        other.Active = false;
        other.Mass = 0.0;

        Radius = 3.0 + Mass / 5.0;
    }

    public override string ToString()
    {
        var c = CultureInfo.InvariantCulture;
        return string.Join(",",
            Mass.ToString("F6", c), Radius.ToString("F6", c), X.ToString("F6", c),
            Y.ToString("F6", c), VelX.ToString("F6", c), VelY.ToString("F6", c));
    }

    public static MassObject FromString(string input)
    {
        try
        {
            var c = CultureInfo.InvariantCulture;
            string[] t = input.Split(',');
            return new MassObject(
                double.Parse(t[0], c), double.Parse(t[1], c), double.Parse(t[2], c),
                double.Parse(t[3], c), double.Parse(t[4], c), double.Parse(t[5], c));
        }
        catch (Exception e)
        {
            throw new FormatException(e.Message, e);
        }
    }
}
