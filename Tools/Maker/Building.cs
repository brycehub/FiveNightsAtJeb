using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

public class Room
{
	public string Name, Label, Floor, Low, Up, Ceil = "ceil", Trim = "darkwood"; public double X0, X1, Z0, Z1, H, LowH = 0.42, FloorY;
	public Rgb Day = new Rgb(1.02, 0.94, 0.8), Night = new Rgb(0.13, 0.16, 0.25), Accent = new Rgb(1, 1, 1);
	public double CX { get { return (X0 + X1) / 2; } } public double CZ { get { return (Z0 + Z1) / 2; } }
}
public class Opening { public bool AlongX; public double Line, Mid, Wide, Low, High; public string Frame; public bool IsWindow; }
public class Item { public Node Node; public string Kind, Label; public List<string> More = new List<string>(); }
public class Eye { public string Id, Label, Room; public V3 At, Look; public double Swing; }
public class Stand { public string Room, For; public double X, Z, Yaw; public string Pose; }

// Walls, floors, doorways. What stands inside is in Furniture.cs
public static partial class Building
{
	public static readonly List<Room> Rooms = new List<Room>(); public static readonly List<Opening> Openings = new List<Opening>(); public static readonly List<Item> Items = new List<Item>(); public static readonly List<Eye> Eyes = new List<Eye>(); public static readonly List<Stand> Stands = new List<Stand>();
	public static Node Root; static readonly Dictionary<string, Node> shells = new Dictionary<string, Node>();
	public const double HalfWall = 0.05, West = -6, East = 6, South = -5.5, North = 5.5;
	public static Room R(string n) { return Rooms.First(r => r.Name == n); }
	static void Add(string name, string label, double x0, double x1, double z0, double z1, double h, string floor, string low, string up, string accent, string trim = "darkwood", string ceil = "ceil") { Rooms.Add(new Room { Name = name, Label = label, X0 = x0 + HalfWall, X1 = x1 - HalfWall, Z0 = z0 + HalfWall, Z1 = z1 - HalfWall, H = h, Floor = floor, Low = low, Up = up, Accent = Rgb.Hex(accent), Trim = trim, Ceil = ceil }); }
	static void Gap(bool alongX, double line, double mid, double wide, double low, double high, string frame = "darkwood", bool isWindow = false) { Openings.Add(new Opening { AlongX = alongX, Line = line, Mid = mid, Wide = wide, Low = low, High = high, Frame = frame, IsWindow = isWindow }); }

	public static void Plan()
	{
		Add("stage", "Show Stage", -2.4, 2.4, 3.7, 5.5, 1.75, "wood", "velvet", "velvet", "#9a70ff"); R("stage").FloorY = 0.22;
		Add("dining", "Dining Area", -3.6, 3.6, -0.3, 3.7, 1.75, "check", "wood", "paper", "#ff8a4a");
		Add("backstage", "Backstage", -6, -2.4, 3.7, 5.5, 1.3, "concrete", "plaster", "plaster", "#ff4a38", "steel");
		Add("restrooms", "Restrooms", 2.4, 6, 3.7, 5.5, 1.3, "btile", "wtile", "wtile", "#9affc0", "steel");
		Add("cove", "Crash Cove", -6, -3.6, 1.6, 3.7, 1.35, "wood", "darkwood", "darkwood", "#a860ff");
		Add("lobby", "Entrance", -6, -3.6, -0.3, 1.6, 1.35, "check", "wood", "paper", "#6f9cff");
		Add("party", "Party Room", 3.6, 6, -0.3, 3.7, 1.4, "carpet", "wood", "paper", "#6f9cff");
		Add("arcade", "Arcade", -1.5, 1.5, -3.1, -0.3, 1.35, "carpet", "darkwood", "plaster", "#ff5ad6");
		Add("office", "Security Office", -1.5, 1.5, -5.5, -3.1, 1.22, "check", "steel", "plaster", "#8fc4ff", "steel");
		Add("west", "West Hall", -2.5, -1.5, -5.5, -0.3, 1.22, "check", "wood", "paper2", "#fff0cc");
		Add("east", "East Hall", 1.5, 2.5, -5.5, -0.3, 1.22, "check", "wood", "paper2", "#fff0cc");
		Add("supply", "Supply Closet", -6, -2.5, -2.6, -0.3, 1.28, "concrete", "plaster", "plaster", "#ffb060", "steel");
		Add("generator", "Generator Room", -6, -2.5, -5.5, -2.6, 1.32, "concrete", "brick", "brick", "#ff3a24", "steel", "steel");
		Add("kitchen", "Kitchen", 2.5, 6, -2.9, -0.3, 1.32, "rtile", "wtile", "wtile", "#bfe0ff", "steel");
		Add("parts", "Parts & Service", 2.5, 6, -5.5, -2.9, 1.32, "concrete", "plaster", "plaster", "#74ff9a", "steel");
		R("office").Day = new Rgb(1.0, 0.9, 0.72); R("office").Night = new Rgb(0.42, 0.37, 0.28);

		Gap(true, 3.7, 0, 4.5, 0.22, 1.42, "darkwood"); // the stage opens to the dining area
		Gap(true, 3.7, -3.0, 0.64, 0, 1.06); Gap(false, -2.4, 4.6, 0.62, 0.22, 1.2, "steel"); Gap(true, 3.7, 3.0, 0.64, 0, 1.06);
		Gap(false, -3.6, 2.65, 1.5, 0, 1.15); Gap(false, -3.6, 0.65, 1.2, 0, 1.12); Gap(false, 3.6, 1.7, 1.7, 0, 1.15);
		Gap(true, -0.3, 0, 1.4, 0, 1.12); Gap(true, -0.3, -2, 0.82, 0, 1.08); Gap(true, -0.3, 2, 0.82, 0, 1.08);
		Gap(true, -0.3, 3.05, 0.64, 0, 1.06, "steel"); Gap(true, -0.3, 4.85, 1.3, 0.42, 0.95, "steel", true); // kitchen door, and the hatch for the food
		Gap(false, -2.5, -1.45, 0.64, 0, 1.06, "steel"); Gap(false, -2.5, -3.4, 0.64, 0, 1.06, "steel"); Gap(false, 2.5, -1.6, 0.64, 0, 1.06, "steel"); Gap(false, 2.5, -3.5, 0.64, 0, 1.06, "steel");
		foreach (int s in new[] { -1, 1 }) { Gap(false, s * 1.5, -4.32, 0.68, 0, 1.04, "steel"); Gap(false, s * 1.5, -3.6, 0.5, 0.40, 0.84, "steel", true); } // the office: doors and windows
		Gap(false, -6, 0.65, 0.8, 0, 1.16, "darkwood"); // the way in
		foreach (double z in new[] { -0.02, 1.32 }) Gap(false, -6, z, 0.34, 0.45, 1.0, "darkwood", true); foreach (double z in new[] { 0.6, 1.7, 2.8 }) Gap(false, 6, z, 0.62, 0.45, 1.05, "darkwood", true); Gap(false, 6, -1.5, 0.5, 0.62, 1.02, "steel", true);
	}
	static bool Touches(Opening o, bool alongX, double line, double a, double b) { return o.AlongX == alongX && Math.Abs(o.Line - line) < 0.07 && o.Mid > a - 0.01 && o.Mid < b + 0.01; }

	public static void Shells()
	{
		foreach (Room r in Rooms)
		{
			Node n = shells[r.Name] = Root.Add("room_" + r.Name, Place.Origin); n.Room = r.Name; Make.Now = n; Make.Here = Place.Origin; Make.Dens = 1; double f = r.FloorY;
			Make.Face(new V3(r.X0, f, r.Z0), new V3(1, 0, 0), new V3(0, 0, 1), r.X1 - r.X0, r.Z1 - r.Z0, r.Floor, null, r.X0 + 10, r.Z0 + 10);
			Make.Dens = 0.6; Make.Face(new V3(r.X0, r.H, r.Z1), new V3(1, 0, 0), new V3(0, 0, -1), r.X1 - r.X0, r.Z1 - r.Z0, r.Ceil); Make.Dens = 1;
			Make.Solid(r.X0 - 0.05, r.H, r.Z0 - 0.05, r.X1 + 0.05, r.H + 0.1, r.Z1 + 0.05, "plaster");
			string kind = r.Low == "wtile" ? "tile" : r.Low == "steel" ? "metal" : r.Low == "brick" ? "brick" : r.Low == "plaster" ? "plaster" : r.Low == "velvet" ? "cloth" : "wood";
			// seen from inside: north, south, west, east
			Wall(r, kind, true, r.Z1, r.X0, r.X1, new V3(r.X0, 0, r.Z1), new V3(1, 0, 0)); Wall(r, kind, true, r.Z0, r.X0, r.X1, new V3(r.X1, 0, r.Z0), new V3(-1, 0, 0));
			Wall(r, kind, false, r.X0, r.Z0, r.Z1, new V3(r.X0, 0, r.Z0), new V3(0, 0, 1)); Wall(r, kind, false, r.X1, r.Z0, r.Z1, new V3(r.X1, 0, r.Z1), new V3(0, 0, -1));
		}
		Make.Now = shells["dining"]; Make.Here = Place.Origin; Make.Solid(West - 0.1, -0.3, South - 0.1, East + 0.1, 0, North + 0.1, "tile"); // one floor under everything
		foreach (Opening o in Openings) Doorway(o);
	}
	static void Wall(Room r, string kind, bool alongX, double line, double a, double b, V3 corner, V3 right)
	{
		List<Opening> here = Openings.Where(o => Touches(o, alongX, line, a, b)).ToList(); double w = b - a, f = r.FloorY, low = f + r.LowH; bool isBackwards = right.x + right.z < 0; V3 up = new V3(0, 1, 0), into = V3.Cross(up, right);
		Func<Opening, double> mid = o => isBackwards ? b - o.Mid : o.Mid - a; bool isPlain = r.Low == r.Up;
		Func<double, double, List<double[]>> holes = (from, to) => here.Select(o => new[] { mid(o) - o.Wide / 2, o.Low - from, mid(o) + o.Wide / 2, o.High - from }).Where(q => q[3] > 0 && q[1] < to - from).ToList();
		if (isPlain) Make.Face(corner + up * f, right, up, w, r.H - f, r.Low, holes(f, r.H)); else { Make.Face(corner + up * f, right, up, w, r.LowH, r.Low, holes(f, low)); Make.Face(corner + up * low, right, up, w, r.H - low, r.Up, holes(low, r.H)); }
		// skirting board and rail, broken where something opens
		Action<double, double, double> strip = (y, h, thick) =>
		{
			List<double[]> free = new List<double[]> { new[] { 0, w } };
			foreach (Opening o in here) if (o.Low < y + h && o.High > y) { double p = mid(o) - o.Wide / 2 - 0.05, q = mid(o) + o.Wide / 2 + 0.05; free = free.SelectMany(s => new[] { new[] { s[0], Math.Min(s[1], p) }, new[] { Math.Max(s[0], q), s[1] } }).Where(s => s[1] - s[0] > 0.01).ToList(); }
			foreach (double[] s in free) { V3 p = corner + up * y + right * s[0], q = p + right * (s[1] - s[0]) + into * thick; V3 l = V3.Min(p, q), g = V3.Max(p, q); Make.Box(l.x, l.y, l.z, g.x, g.y + h, g.z, r.Trim, alongX ? (into.z < 0 ? "Z" : "z") : (into.x < 0 ? "X" : "x")); }
		};
		if (r.Low != "velvet") { strip(f, 0.06, 0.012); if (!isPlain) strip(low - 0.012, 0.028, 0.016); if (r.Name == "dining" || r.Name == "party" || r.Name == "lobby") strip(r.H - 0.05, 0.05, 0.02); }
		// solid, around the openings
		List<double> xs = new List<double> { 0, w }; foreach (Opening o in here) { xs.Add(Make.Clamp(mid(o) - o.Wide / 2, 0, w)); xs.Add(Make.Clamp(mid(o) + o.Wide / 2, 0, w)); } xs.Sort();
		Action<double, double, double, double> block = (x0, x1, y0, y1) => { if (x1 - x0 < 0.005 || y1 - y0 < 0.02) return; V3 p = corner + right * x0 - into * HalfWall, q = corner + right * x1; V3 l = V3.Min(p, q), g = V3.Max(p, q); Make.Solid(l.x, y0, l.z, g.x, y1, g.z, kind); };
		for (int i = 0; i + 1 < xs.Count; ++i) { double c = (xs[i] + xs[i + 1]) / 2; Opening o = here.FirstOrDefault(q => Math.Abs(mid(q) - c) < q.Wide / 2); if (o == null) block(xs[i], xs[i + 1], 0, r.H); else { block(xs[i], xs[i + 1], 0, o.Low); block(xs[i], xs[i + 1], o.High, r.H); } }
	}
	static void Doorway(Opening o)
	{
		Room a = null, b = null; foreach (Room r in Rooms) { if (o.AlongX ? Touches(o, true, r.Z1, r.X0, r.X1) : Touches(o, false, r.X1, r.Z0, r.Z1)) a = r; if (o.AlongX ? Touches(o, true, r.Z0, r.X0, r.X1) : Touches(o, false, r.X0, r.Z0, r.Z1)) b = r; }
		Room one = a ?? b; Make.Now = shells[one.Name]; Make.Here = Place.Origin; double t = HalfWall, w = o.Wide / 2;
		// in its own space: x along the wall, z through it
		Make.Push(new Place(o.AlongX ? new V3(o.Mid, 0, o.Line) : new V3(o.Line, 0, o.Mid), o.AlongX ? Q4.One : Q4.Yaw(90)));
		V3 X = new V3(1, 0, 0), Y = new V3(0, 1, 0), Z = new V3(0, 0, 1); double h = o.High - o.Low, z0 = -t, z1 = t; string inside = o.Frame;
		if (a == null || b == null) { if (o.AlongX) { if (a == null) z0 = -0.16; else z1 = 0.16; } else { if (a == null) z0 = -0.16; else z1 = 0.16; } }
		Make.Face(new V3(-w, o.Low, z0), Z, Y, z1 - z0, h, inside); Make.Face(new V3(w, o.Low, z1), -Z, Y, z1 - z0, h, inside); Make.Face(new V3(-w, o.High, z1), X, -Z, 2 * w, z1 - z0, inside);
		Make.Face(new V3(-w, o.Low + (o.Low > 0.01 ? 0 : 0.001), z0), X, Z, 2 * w, z1 - z0, o.Low > 0.01 && o.IsWindow ? inside : o.Low > 0.01 ? "wood" : one.Floor);
		for (int s = -1; s <= 1; s += 2)
		{
			if (s < 0 && (a == null) || s > 0 && b == null) continue; Room side = s < 0 ? a : b; Node was = Make.Now; Make.Now = shells[side.Name];
			double p = s < 0 ? -t - 0.014 : t, q = s < 0 ? -t : t + 0.014, e = 0.045, floor = Math.Max(o.Low, side.FloorY); if (!o.IsWindow && o.Low < side.FloorY + 0.01) floor = side.FloorY;
			string but = s < 0 ? "Z" : "z"; Make.Box(-w - e, floor - (o.IsWindow ? e : 0), p, -w, o.High + e, q, o.Frame, but); Make.Box(w, floor - (o.IsWindow ? e : 0), p, w + e, o.High + e, q, o.Frame, but); Make.Box(-w, o.High, p, w, o.High + e, q, o.Frame, but); if (o.IsWindow) Make.Box(-w, o.Low - e, p, w, o.Low, q, o.Frame, but);
			Make.Now = was;
		}
		Make.Pop();
	}

	// ---- things you can use
	static int counter;
	public static Item Use(string kind, string label, double x, double y, double z, double yaw, Action build, params string[] more) { return Use(kind, label, new Place(new V3(x, y, z), Q4.Yaw(yaw)), build, more); }
	public static Item Use(string kind, string label, Place at, Action build, params string[] more)
	{
		Node was = Make.Now; Place world = Make.Here * at; Node n = Root.Add("use_" + ++counter + "_" + kind, world); n.Room = was.Room; n.IsLoose = kind == "loose"; Make.Now = n; Make.Push(at); double dens = Make.Dens; Make.Dens = 1.5; build(); Make.Dens = dens; Make.Pop(); Make.Now = was;
		Item i = new Item { Node = n, Kind = kind, Label = label }; i.More.AddRange(more); Items.Add(i); return i;
	}
	// a part of it that lights up or moves by itself
	public static void Part(string name, double x, double y, double z, Action build) { Node was = Make.Now; Node n = was.Add(name, new Place(new V3(x, y, z), Q4.One)); Make.Now = n; Make.Push(new Place(new V3(x, y, z), Q4.One)); build(); Make.Pop(); Make.Now = was; }
	public static void In(string room, Action what) { Make.Now = shells[room]; Make.Here = Place.Origin; Make.Dens = 1.25; what(); Make.Dens = 1; }
	public static string F(double v) { return v.ToString("0.####", CultureInfo.InvariantCulture); }
	static void Cam(string id, string label, string room, double x, double y, double z, double lx, double ly, double lz, double swing = 14) { Eyes.Add(new Eye { Id = id, Label = label, Room = room, At = new V3(x, y, z), Look = new V3(lx, ly, lz), Swing = swing }); }
	static void Spot(string room, string who, double x, double z, double yaw, string pose) { Stands.Add(new Stand { Room = room, For = who, X = x, Z = z, Yaw = yaw, Pose = pose }); }
}
