namespace GravitySim;

// Barnes-Hut quadtree, rebuilt every simulation step. Node storage is pooled to avoid allocations.
public sealed class QuadTree
{
    private const int MaxDepth = 40;

    private double[] cx = new double[1024];
    private double[] cy = new double[1024];
    private double[] half = new double[1024];
    private double[] mass = new double[1024];
    private double[] mx = new double[1024];
    private double[] my = new double[1024];
    private int[] body = new int[1024];
    private int[] children = new int[1024 * 4];
    private int nodeCount;
    private MassObject[] objects = Array.Empty<MassObject>();
    private int[] stack = new int[256];

    public void Build(MassObject[] objs)
    {
        objects = objs;
        nodeCount = 0;

        double minX = double.MaxValue, minY = double.MaxValue;
        double maxX = double.MinValue, maxY = double.MinValue;
        bool any = false;
        foreach (var o in objs)
        {
            if (!o.Active) continue;
            any = true;
            if (o.X < minX) minX = o.X;
            if (o.X > maxX) maxX = o.X;
            if (o.Y < minY) minY = o.Y;
            if (o.Y > maxY) maxY = o.Y;
        }
        if (!any) return;

        double h = Math.Max(Math.Max(maxX - minX, maxY - minY) / 2.0, 1e-6) * 1.0001;
        NewNode((minX + maxX) / 2.0, (minY + maxY) / 2.0, h);

        for (int i = 0; i < objs.Length; i++)
            if (objs[i].Active)
                Insert(0, i, 0);
    }

    private int NewNode(double x, double y, double h)
    {
        if (nodeCount == cx.Length)
        {
            int n = nodeCount * 2;
            Array.Resize(ref cx, n);
            Array.Resize(ref cy, n);
            Array.Resize(ref half, n);
            Array.Resize(ref mass, n);
            Array.Resize(ref mx, n);
            Array.Resize(ref my, n);
            Array.Resize(ref body, n);
            Array.Resize(ref children, n * 4);
        }
        int id = nodeCount++;
        cx[id] = x;
        cy[id] = y;
        half[id] = h;
        mass[id] = 0;
        mx[id] = 0;
        my[id] = 0;
        body[id] = -1;
        int c = id * 4;
        children[c] = children[c + 1] = children[c + 2] = children[c + 3] = -1;
        return id;
    }

    private void AddMass(int node, MassObject o)
    {
        mass[node] += o.Mass;
        mx[node] += o.Mass * o.X;
        my[node] += o.Mass * o.Y;
    }

    private void Insert(int node, int idx, int depth)
    {
        var o = objects[idx];

        if (mass[node] == 0 && body[node] == -1 && !HasChildren(node))
        {
            body[node] = idx;
            AddMass(node, o);
            return;
        }

        if (body[node] >= 0)
        {
            if (depth >= MaxDepth)
            {
                // Coincident bodies: lump into a single pseudo-body leaf.
                body[node] = -2;
                AddMass(node, o);
                return;
            }
            int existing = body[node];
            body[node] = -1;
            PushDown(node, existing, depth);
        }
        else if (body[node] == -2)
        {
            AddMass(node, o);
            return;
        }

        AddMass(node, o);
        PushDown(node, idx, depth, addMass: false);
    }

    private bool HasChildren(int node)
    {
        int c = node * 4;
        return children[c] >= 0 || children[c + 1] >= 0 || children[c + 2] >= 0 || children[c + 3] >= 0;
    }

    // Moves a body into the proper child of node. Existing-body push-down keeps node mass untouched
    // (it was already accumulated), so only the child receives mass via Insert.
    private void PushDown(int node, int idx, int depth, bool addMass = true)
    {
        var o = objects[idx];
        int q = (o.X >= cx[node] ? 1 : 0) | (o.Y >= cy[node] ? 2 : 0);
        int slot = node * 4 + q;
        int child = children[slot];
        if (child < 0)
        {
            double h = half[node] / 2.0;
            child = NewNode(cx[node] + (q & 1) * h * 2 - h, cy[node] + ((q >> 1) & 1) * h * 2 - h, h);
            children[slot] = child;
        }
        Insert(child, idx, depth + 1);
    }

    public void ComputeAccel(int i, double theta2, double g, double minDist2, bool aggregate)
    {
        if (nodeCount == 0) return;
        var oi = objects[i];
        double ax = 0, ay = 0;

        int sp = 0;
        stack[sp++] = 0;
        while (sp > 0)
        {
            int n = stack[--sp];
            if (mass[n] == 0) continue;

            int b = body[n];
            double dx, dy, m;
            if (b >= 0)
            {
                if (b == i) continue;
                var oj = objects[b];
                if (!oj.Active) continue;
                dx = oi.X - oj.X;
                dy = oi.Y - oj.Y;
                m = oj.Mass;
                double d2leaf = dx * dx + dy * dy;
                if (d2leaf < minDist2 && aggregate)
                {
                    double momX = oi.Mass * oi.VelX + oj.Mass * oj.VelX;
                    double momY = oi.Mass * oi.VelY + oj.Mass * oj.VelY;
                    oi.Mass += oj.Mass;
                    oi.VelX = momX / oi.Mass;
                    oi.VelY = momY / oi.Mass;
                    oj.Active = false;
                    continue;
                }
            }
            else
            {
                double comX = mx[n] / mass[n];
                double comY = my[n] / mass[n];
                dx = oi.X - comX;
                dy = oi.Y - comY;
                m = mass[n];
                double d2n = dx * dx + dy * dy;
                double s = half[n] * 2.0;
                if (b == -1 && s * s >= theta2 * d2n)
                {
                    int c = n * 4;
                    if (sp + 4 > stack.Length) Array.Resize(ref stack, stack.Length * 2);
                    for (int k = 0; k < 4; k++)
                        if (children[c + k] >= 0)
                            stack[sp++] = children[c + k];
                    continue;
                }
            }

            double d2 = dx * dx + dy * dy;
            if (d2 < minDist2) d2 = minDist2;
            double gf = g / (d2 * Math.Sqrt(d2));
            ax += dx * gf * m;
            ay += dy * gf * m;
        }

        oi.AccelX += ax;
        oi.AccelY += ay;
    }
}
