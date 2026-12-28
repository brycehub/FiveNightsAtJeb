using System;
using System.Collections.Generic;
using System.Globalization;

// Points, turns, surfaces: what the building is made of. Axes as in a KSP part: x east, y up, z north, left-handed like Unity.
public struct V3
{
	public double x, y, z;
	public V3(double a, double b, double c) { x = a; y = b; z = c; }
	public static V3 operator +(V3 a, V3 b) { return new V3(a.x + b.x, a.y + b.y, a.z + b.z); }
	public static V3 operator -(V3 a, V3 b) { return new V3(a.x - b.x, a.y - b.y, a.z - b.z); }
	public static V3 operator -(V3 a) { return new V3(-a.x, -a.y, -a.z); }
	public static V3 operator *(V3 a, double k) { return new V3(a.x * k, a.y * k, a.z * k); }
	public static double Dot(V3 a, V3 b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
	public static V3 Cross(V3 a, V3 b) { return new V3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x); }
	public double Len { get { return Math.Sqrt(x * x + y * y + z * z); } }
	public V3 Unit { get { double l = Len; return l < 1e-12 ? new V3(0, 1, 0) : this * (1 / l); } }
	public static V3 Lerp(V3 a, V3 b, double t) { return a + (b - a) * t; }
	public static V3 Min(V3 a, V3 b) { return new V3(Math.Min(a.x, b.x), Math.Min(a.y, b.y), Math.Min(a.z, b.z)); }
	public static V3 Max(V3 a, V3 b) { return new V3(Math.Max(a.x, b.x), Math.Max(a.y, b.y), Math.Max(a.z, b.z)); }
	public override string ToString() { return string.Format(CultureInfo.InvariantCulture, "{0:0.####},{1:0.####},{2:0.####}", x, y, z); }
}

public struct Q4
{
	public double x, y, z, w;
	public Q4(double a, double b, double c, double d) { x = a; y = b; z = c; w = d; }
	public static readonly Q4 One = new Q4(0, 0, 0, 1);
	public static Q4 Axis(V3 axis, double degrees) { double r = degrees * Math.PI / 360, s = Math.Sin(r); axis = axis.Unit; return new Q4(axis.x * s, axis.y * s, axis.z * s, Math.Cos(r)); }
	public static Q4 Yaw(double degrees) { return Axis(new V3(0, 1, 0), degrees); }
	public static Q4 Euler(double ex, double ey, double ez) { return Yaw(ey) * Axis(new V3(1, 0, 0), ex) * Axis(new V3(0, 0, 1), ez); } // Unity's order
	public static Q4 operator *(Q4 a, Q4 b)
	{
		return new Q4(a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y - a.x * b.z + a.y * b.w + a.z * b.x,
			a.w * b.z + a.x * b.y - a.y * b.x + a.z * b.w, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
	}
	public static V3 operator *(Q4 q, V3 v) { V3 u = new V3(q.x, q.y, q.z), t = V3.Cross(u, v) * 2; return v + t * q.w + V3.Cross(u, t); }
	public Q4 Back { get { return new Q4(-x, -y, -z, w); } }
	// turns "up" to the given direction
	public static Q4 UpTo(V3 to)
	{
		to = to.Unit; V3 up = new V3(0, 1, 0); double d = V3.Dot(up, to);
		if (d > 0.999999) return One;
		if (d < -0.999999) return Axis(new V3(1, 0, 0), 180);
		V3 c = V3.Cross(up, to); Q4 q = new Q4(c.x, c.y, c.z, 1 + d); double l = Math.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
		return new Q4(q.x / l, q.y / l, q.z / l, q.w / l);
	}
}

public struct Place
{
	public V3 P; public Q4 R;
	public Place(V3 p, Q4 r) { P = p; R = r; }
	public static readonly Place Origin = new Place(new V3(0, 0, 0), Q4.One);
	public V3 Point(V3 v) { return R * v + P; }
	public static Place operator *(Place a, Place b) { return new Place(a.Point(b.P), a.R * b.R); }
	public Place Back { get { Q4 r = R.Back; return new Place(-(r * P), r); } }
}

public class Vert { public V3 P, N; public double U, V, LX, LY; }

// One piece of surface with its own patch in the light map
public class Surf
{
	public string Look; // texture, or "glow:..." or "glass"
	public List<Vert> Verts = new List<Vert>();
	public List<int> Tris = new List<int>();
	public double W, H; // of the patch, metres
	public double Dens = 1;
	public double Bright = 0.5; // how much light it throws back
	public int X, Y, PW, PH; // where the patch is, texels
	public int Page;
}

public class Block { public Place At; public V3 Size; public string Kind; } // something solid

public class Node
{
	public string Name, Room;
	public Place At = Place.Origin; // in its parent
	public Node Up;
	public List<Node> Kids = new List<Node>();
	public List<Surf> Surfs = new List<Surf>();
	public List<Block> Blocks = new List<Block>();
	public bool IsLoose; // carried around, so it can't have baked light
	public int Layer = 16;
	public Place World { get { return Up == null ? At : Up.World * At; } }
	public Node Add(string name, Place at) { Node n = new Node { Name = name, At = at, Up = this, Room = Room, IsLoose = IsLoose, Layer = Layer }; Kids.Add(n); return n; }
}

public struct Rgb { public double R, G, B; public Rgb(double r, double g, double b) { R = r; G = g; B = b; }
	public static Rgb Hex(string h) { int v = int.Parse(h.TrimStart('#'), NumberStyles.HexNumber); return new Rgb((v >> 16) / 255.0, (v >> 8 & 255) / 255.0, (v & 255) / 255.0); }
	public double Lum { get { return Math.Pow(0.3 * R + 0.59 * G + 0.11 * B, 2.2); } } }
