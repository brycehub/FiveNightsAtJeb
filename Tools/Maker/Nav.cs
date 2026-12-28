using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

// Where somebody can walk, in steps of 10 cm: '#' is blocked, letters say how high the floor is (a = 0, b = 1 cm, ...)
public static class Nav
{
	public const double Step = 0.1; public static int W, H; public static char[] Map;
	struct Box { public Place Back; public V3 Half; public double Low, High; public string Kind; }
	static readonly HashSet<string> open = new HashSet<string> { "door", "shield", "curtain", "loose", "exit", "balloon", "eye", "pinata", "stall" };
	public static void Run(Node root, List<Item> items)
	{
		List<Box> all = new List<Box>(); Dictionary<Node, Item> of = items.ToDictionary(i => i.Node);
		Action<Node> walk = null; walk = n =>
		{
			Item it; if (of.TryGetValue(n, out it) && (open.Contains(it.Kind) || it.Label == "Stall")) return;
			foreach (Block b in n.Blocks) { Place p = n.World * b.At; double lo = 1e9, hi = -1e9; for (int i = 0; i < 8; ++i) { V3 c = p.Point(new V3((i & 1) == 0 ? -b.Size.x / 2 : b.Size.x / 2, (i & 2) == 0 ? -b.Size.y / 2 : b.Size.y / 2, (i & 4) == 0 ? -b.Size.z / 2 : b.Size.z / 2)); lo = Math.Min(lo, c.y); hi = Math.Max(hi, c.y); } all.Add(new Box { Back = p.Back, Half = b.Size * 0.5, Low = lo, High = hi, Kind = b.Kind }); }
			foreach (Node k in n.Kids) walk(k);
		}; walk(root);
		W = (int)Math.Round((Building.East - Building.West) / Step); H = (int)Math.Round((Building.North - Building.South) / Step); Map = new char[W * H];
		Func<Box, double, double, double, bool> near = (b, x, z, r) => { V3 q = b.Back.Point(new V3(x, (b.Low + b.High) / 2, z)); double dx = Math.Max(0, Math.Abs(q.x) - b.Half.x), dy = Math.Max(0, Math.Abs(q.y) - b.Half.y), dz = Math.Max(0, Math.Abs(q.z) - b.Half.z); return dx * dx + dy * dy + dz * dz <= r * r + 1e-9; };
		for (int j = 0; j < H; ++j) for (int i = 0; i < W; ++i)
		{
			double x = Building.West + (i + 0.5) * Step, z = Building.South + (j + 0.5) * Step; Room room = Building.Rooms.FirstOrDefault(r => x > r.X0 - 0.06 && x < r.X1 + 0.06 && z > r.Z0 - 0.06 && z < r.Z1 + 0.06); if (room == null) { Map[j * W + i] = '#'; continue; }
			double floor = room.FloorY; foreach (Box b in all) if (b.High < 0.25 && b.High > floor && near(b, x, z, 0.0)) floor = Math.Max(floor, b.High);
			bool isBlocked = false; foreach (Box b in all) if (b.High > floor + 0.14 && b.Low < floor + 0.72 && near(b, x, z, 0.145)) { isBlocked = true; break; }
			Map[j * W + i] = isBlocked ? '#' : (char)('a' + Math.Min(25, (int)Math.Round(floor * 100)));
		}
	}
	public static int Cell(double x, double z) { int i = (int)Math.Floor((x - Building.West) / Step), j = (int)Math.Floor((z - Building.South) / Step); return i < 0 || j < 0 || i >= W || j >= H ? -1 : j * W + i; }
	public static bool[] Reach(int from)
	{
		bool[] seen = new bool[W * H]; if (from < 0 || Map[from] == '#') return seen; Queue<int> q = new Queue<int>(); q.Enqueue(from); seen[from] = true;
		while (q.Count > 0) { int c = q.Dequeue(), i = c % W, j = c / W; foreach (int d in new[] { -1, 1, -W, W }) { int n = c + d; if (n < 0 || n >= W * H || (d == -1 && i == 0) || (d == 1 && i == W - 1) || seen[n] || Map[n] == '#' || Math.Abs(Map[n] - Map[c]) > 13) continue; seen[n] = true; q.Enqueue(n); } } return seen;
	}
	public static string Show(IEnumerable<int> marks) { StringBuilder s = new StringBuilder(); HashSet<int> m = new HashSet<int>(marks); bool[] r = Reach(Cell(-2.0, -4.3)); for (int j = H - 1; j >= 0; --j) { for (int i = 0; i < W; ++i) { int c = j * W + i; s.Append(m.Contains(c) ? 'O' : Map[c] == '#' ? '#' : !r[c] ? '?' : Map[c] == 'a' ? '.' : ':'); } s.Append('\n'); } return s.ToString(); }
}
