using System;
using System.Collections.Generic;

// Draws shapes into whatever node is current, at whatever place is current
public static class Make
{
	public static Node Root, Now;
	static readonly Stack<Place> places = new Stack<Place>();
	public static Place Here = Place.Origin;
	public static string Room = "";
	public static double Dens = 1;

	public static void Push(double x, double y, double z, double yaw = 0) { Push(new Place(new V3(x, y, z), Q4.Yaw(yaw))); }
	public static void Push(Place p) { places.Push(Here); Here = Here * p; }
	public static void Pop() { Here = places.Pop(); }
	public static void At(double x, double y, double z, double yaw, Action what) { Push(x, y, z, yaw); what(); Pop(); }
	public static void Tilt(double x, double y, double z, Q4 r, Action what) { Push(new Place(new V3(x, y, z), r)); what(); Pop(); }

	// ---- looks: a texture that repeats, a picture from the sheet, or a plain colour ("paint:#rrggbb", "metal:#rrggbb")
	static void Look(string look, double w, double h, double u, double v, out string tex, out double tu, out double tv)
	{
		if (look.StartsWith("pic:")) { Sheet.Pic p = Sheet.Find(look.Substring(4)); tex = "sheet"; tu = p.X + 0.5 + (p.W - 1) * u; tv = p.Y + p.H - 0.5 - (p.H - 1) * v; tu /= Sheet.Size; tv = 1 - tv / Sheet.Size; return; }
		if (look.StartsWith("paint:") || look.StartsWith("metal:"))
		{
			Sheet.Pic p = Sheet.Swatch(look); tex = "sheet"; double fit = 170 / Math.Max(1, Math.Max(w, h) * 170 / (p.W - 10));
			tu = (p.X + 5 + Math.Min(p.W - 10, u * w * fit)) / Sheet.Size; tv = 1 - (p.Y + 5 + Math.Min(p.H - 10, v * h * fit)) / Sheet.Size; return;
		}
		if (look.StartsWith("glow:") || look == "glass" || look == "ghost")
		{
			tex = look; int at = look.IndexOf('@'); tu = u; tv = v;
			if (at > 0) { Sheet.Pic p = Sheet.Find(look.Substring(at + 1)); tex = look.Substring(0, at) + "@"; tu = (p.X + 0.5 + (p.W - 1) * u) / Sheet.Size; tv = 1 - (p.Y + p.H - 0.5 - (p.H - 1) * v) / Sheet.Size; }
			return;
		}
		double s = Paint.SizeOf(look); tex = look; tu = u * w / s; tv = v * h / s;
	}
	static double Brightness(string look)
	{
		if (look.StartsWith("paint:") || look.StartsWith("metal:")) return Rgb.Hex(look.Substring(6)).Lum;
		if (look.StartsWith("pic:")) return 0.25;
		if (look.StartsWith("glow:") || look == "glass" || look == "ghost") return 0;
		return Paint.BrightnessOf(look);
	}
	static Surf New(string look, double w, double h) { string tex; double a, b; Look(look, w, h, 0, 0, out tex, out a, out b); Surf s = new Surf { Look = tex, W = w, H = h, Dens = Dens, Bright = Brightness(look) }; Now.Surfs.Add(s); return s; }
	static int V(Surf s, string look, V3 p, V3 n, double u, double v, double lx, double ly) // u and v from 0 to 1
	{
		string tex; double tu, tv; Look(look, s.W, s.H, u, v, out tex, out tu, out tv);
		Place at = Now.World.Back * Here; // the current place, in the node's own space
		s.Verts.Add(new Vert { P = at.Point(p), N = (at.R * n).Unit, U = tu, V = tv, LX = lx, LY = ly }); return s.Verts.Count - 1;
	}

	// ---- flat: o is the bottom left corner as you see it, u goes right, v goes up
	public static void Face(V3 o, V3 u, V3 v, double w, double h, string look, List<double[]> holes = null, double tu = 0, double tv = 0)
	{
		if (w < 1e-4 || h < 1e-4) return;
		V3 n = V3.Cross(v, u).Unit; Surf s = New(look, w, h);
		bool isTiled = !look.Contains(":") && look != "glass" && look != "ghost"; double size = isTiled ? Paint.SizeOf(look) : 1;
		Action<double, double, double, double> quad = (a0, b0, a1, b1) =>
		{
			int k = s.Verts.Count;
			double[][] c = { new[] { a0, b0 }, new[] { a0, b1 }, new[] { a1, b1 }, new[] { a1, b0 } };
			foreach (double[] q in c) { int i = V(s, look, o + u * q[0] + v * q[1], n, q[0] / w, q[1] / h, q[0], q[1]); if (isTiled) { s.Verts[i].U += tu / size; s.Verts[i].V += tv / size; } }
			s.Tris.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
		};
		if (holes == null || holes.Count == 0) { quad(0, 0, w, h); return; }
		List<double> xs = new List<double> { 0, w }, ys = new List<double> { 0, h };
		foreach (double[] q in holes) { xs.Add(Clamp(q[0], 0, w)); xs.Add(Clamp(q[2], 0, w)); ys.Add(Clamp(q[1], 0, h)); ys.Add(Clamp(q[3], 0, h)); }
		xs.Sort(); ys.Sort();
		for (int i = 0; i + 1 < xs.Count; ++i) for (int j = 0; j + 1 < ys.Count; ++j)
		{
			if (xs[i + 1] - xs[i] < 1e-5 || ys[j + 1] - ys[j] < 1e-5) continue;
			double cx = (xs[i] + xs[i + 1]) / 2, cy = (ys[j] + ys[j + 1]) / 2; bool isOpen = false;
			foreach (double[] q in holes) if (cx > q[0] && cx < q[2] && cy > q[1] && cy < q[3]) isOpen = true;
			if (!isOpen) quad(xs[i], ys[j], xs[i + 1], ys[j + 1]);
		}
	}
	public static double Clamp(double v, double a, double b) { return v < a ? a : v > b ? b : v; }

	// ---- a box from corner to corner; "but" leaves sides out: xXyYzZ (small is the lower side). Edges can be rounded a bit.
	public static void Box(double x0, double y0, double z0, double x1, double y1, double z1, string look, string but = "", double round = 0, string top = null, string front = null, string sides = null)
	{
		V3 X = new V3(1, 0, 0), Y = new V3(0, 1, 0), Z = new V3(0, 0, 1); double b = Math.Min(round, Math.Min(x1 - x0, Math.Min(y1 - y0, z1 - z0)) * 0.45);
		double w = x1 - x0 - 2 * b, h = y1 - y0 - 2 * b, d = z1 - z0 - 2 * b;
		if (!but.Contains("z")) Face(new V3(x0 + b, y0 + b, z0), X, Y, w, h, front ?? look);
		if (!but.Contains("Z")) Face(new V3(x1 - b, y0 + b, z1), -X, Y, w, h, look);
		if (!but.Contains("x")) Face(new V3(x0, y0 + b, z1 - b), -Z, Y, d, h, sides ?? look);
		if (!but.Contains("X")) Face(new V3(x1, y0 + b, z0 + b), Z, Y, d, h, sides ?? look);
		if (!but.Contains("Y")) Face(new V3(x0 + b, y1, z0 + b), X, Z, w, d, top ?? look);
		if (!but.Contains("y")) Face(new V3(x0 + b, y0, z1 - b), X, -Z, w, d, look);
		if (b <= 0) return;
		// the rounding: strips between the sides, whose light comes from a thin patch of their own
		V3 c = new V3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2); V3[] axes = { X, Y, Z }; double[] half = { (x1 - x0) / 2, (y1 - y0) / 2, (z1 - z0) / 2 };
		for (int a = 0; a < 3; ++a) for (int sa = -1; sa <= 1; sa += 2) for (int sb = -1; sb <= 1; sb += 2)
		{
			int i = (a + 1) % 3, j = (a + 2) % 3; double run = 2 * half[a] - 2 * b; if (run < 1e-4) continue;
			V3 ni = axes[i] * sa, nj = axes[j] * sb, along = axes[a];
			V3 pi = c + axes[i] * (sa * half[i]) + axes[j] * (sb * (half[j] - b)), pj = c + axes[i] * (sa * (half[i] - b)) + axes[j] * (sb * half[j]);
			Surf s = New(look, run, b * 1.5);
			int k = V(s, look, pi - along * (run / 2), ni, 0, 0, 0, 0); V(s, look, pj - along * (run / 2), nj, 0, 1, 0, s.H); V(s, look, pj + along * (run / 2), nj, 1, 1, run, s.H); V(s, look, pi + along * (run / 2), ni, 1, 0, run, 0);
			V3 n = V3.Cross(s.Verts[1].P - s.Verts[0].P, s.Verts[2].P - s.Verts[0].P);
			s.Tris.AddRange(V3.Dot(n, s.Verts[0].N + s.Verts[1].N) > 0 ? new[] { k, k + 1, k + 2, k, k + 2, k + 3 } : new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
		}
		for (int sx = -1; sx <= 1; sx += 2) for (int sy = -1; sy <= 1; sy += 2) for (int sz = -1; sz <= 1; sz += 2)
		{
			V3 corner = new V3(c.x + sx * half[0], c.y + sy * half[1], c.z + sz * half[2]); Surf s = New(look, b, b);
			V(s, look, corner - new V3(0, sy * b, sz * b), new V3(sx, 0, 0), 0, 0, 0, 0); V(s, look, corner - new V3(sx * b, 0, sz * b), new V3(0, sy, 0), 1, 0, b, 0); V(s, look, corner - new V3(sx * b, sy * b, 0), new V3(0, 0, sz), 0, 1, 0, b);
			V3 n = V3.Cross(s.Verts[1].P - s.Verts[0].P, s.Verts[2].P - s.Verts[0].P); s.Tris.AddRange(V3.Dot(n, s.Verts[0].N + s.Verts[1].N + s.Verts[2].N) > 0 ? new[] { 0, 1, 2 } : new[] { 0, 2, 1 });
		}
	}
	// the same by its middle bottom and size
	public static void Slab(double x, double y, double z, double w, double h, double d, string look, double round = 0, string but = "", string top = null, string front = null) { Box(x - w / 2, y, z - d / 2, x + w / 2, y + h, z + d / 2, look, but, round, top, front); }

	// ---- turned on a lathe: pairs of radius and height; a pair given twice makes a sharp edge
	public static void Lathe(V3 o, Q4 turn, int around, string look, double[] rh, V3? scale = null, bool isInside = false, double from = 0, double to = 360)
	{
		int n = rh.Length / 2; V3 k = scale ?? new V3(1, 1, 1); double most = 0; double[] run = new double[n];
		for (int i = 0; i < n; ++i) { most = Math.Max(most, rh[2 * i]); if (i > 0) run[i] = run[i - 1] + Math.Sqrt(Sq(rh[2 * i] - rh[2 * i - 2]) + Sq(rh[2 * i + 1] - rh[2 * i - 1])); }
		double wide = 2 * Math.PI * most * Math.Max(k.x, k.z) * (to - from) / 360, tall = run[n - 1] * Math.Max(k.y, (k.x + k.z) / 2); if (wide < 1e-4 || tall < 1e-5) return;
		double[] nr = new double[2 * n]; // outward direction per row
		for (int i = 0; i < n; ++i)
		{
			double ar = 0, ah = 0;
			for (int side = -1; side <= 0; ++side) { int a = i + side, b = a + 1; if (a < 0 || b >= n) continue; double dr = rh[2 * b] - rh[2 * a], dh = rh[2 * b + 1] - rh[2 * a + 1], l = Math.Sqrt(dr * dr + dh * dh); if (l < 1e-7) continue; ar += dh / l; ah -= dr / l; }
			double q = Math.Sqrt(ar * ar + ah * ah); nr[2 * i] = q < 1e-9 ? 0 : ar / q; nr[2 * i + 1] = q < 1e-9 ? 1 : ah / q;
		}
		Surf s = New(look, wide, tall); double repeat = 1; bool isTiled = !look.Contains(":") && look != "glass"; if (isTiled) repeat = Math.Max(1, Math.Round(wide / Paint.SizeOf(look))) * Paint.SizeOf(look) / wide;
		for (int i = 0; i < n; ++i) for (int j = 0; j <= around; ++j)
		{
			double t = (from + (to - from) * j / around) * Math.PI / 180, cs = Math.Sin(t), sn = -Math.Cos(t); // starts at the front and goes to the right
			V3 p = new V3(cs * rh[2 * i] * k.x, rh[2 * i + 1] * k.y, sn * rh[2 * i] * k.z), m = new V3(cs * nr[2 * i] / k.x, nr[2 * i + 1] / k.y, sn * nr[2 * i] / k.z).Unit;
			double u = (double)j / around, v = run[i] / run[n - 1]; int at = V(s, look, o + turn * p, turn * (isInside ? -m : m), u, v, u * wide, v * tall); if (isTiled) s.Verts[at].U *= repeat;
		}
		for (int i = 0; i + 1 < n; ++i)
		{
			if (run[i + 1] - run[i] < 1e-7) continue;
			for (int j = 0; j < around; ++j)
			{
				int a = i * (around + 1) + j, b = a + 1, c = a + around + 1, d = c + 1; // a b below, c d above
				if (rh[2 * i + 2] > 1e-6) s.Tris.AddRange(isInside ? new[] { a, d, c } : new[] { a, c, d });
				if (rh[2 * i] > 1e-6) s.Tris.AddRange(isInside ? new[] { a, b, d } : new[] { a, d, b });
			}
		}
	}
	static double Sq(double v) { return v * v; }
	public static void Rod(V3 a, V3 b, double r0, double r1, string look, int around = 12, bool caps = true)
	{
		double l = (b - a).Len; Q4 q = Q4.UpTo(b - a);
		Lathe(a, q, around, look, caps ? new[] { 0, 0, r0, 0, r0, 0, r1, l, r1, l, 0, l } : new[] { r0, 0, r1, l });
	}
	public static void Rod(double x0, double y0, double z0, double x1, double y1, double z1, double r, string look, int around = 12, bool caps = true) { Rod(new V3(x0, y0, z0), new V3(x1, y1, z1), r, r, look, around, caps); }
	public static void Drum(double x, double y, double z, double r, double h, string look, int around = 20, string top = null)
	{
		Lathe(new V3(x, y, z), Q4.One, around, look, new[] { r, 0, r, h }); Disc(new V3(x, y + h, z), new V3(0, 1, 0), r, top ?? look, around); Disc(new V3(x, y, z), new V3(0, -1, 0), r, look, around);
	}
	// a round plate; its picture stands upright when you look at it
	public static void Disc(V3 o, V3 n, double r, string look, int around = 24)
	{
		n = n.Unit; V3 up = Math.Abs(n.y) > 0.9 ? new V3(0, 0, n.y > 0 ? 1 : -1) : new V3(0, 1, 0); V3 right = V3.Cross(n, up).Unit * -1; up = V3.Cross(n, right).Unit; // seen from the front
		right = V3.Cross(up, n).Unit; if (V3.Dot(V3.Cross(up, right), n) < 0) right = -right;
		Surf s = New(look, 2 * r, 2 * r); V(s, look, o, n, 0.5, 0.5, r, r);
		for (int i = 0; i <= around; ++i) { double t = 2 * Math.PI * i / around, a = Math.Sin(t), b = Math.Cos(t); V(s, look, o + right * (a * r) + up * (b * r), n, 0.5 + a / 2, 0.5 + b / 2, r + a * r, r + b * r); if (i > 0) s.Tris.AddRange(new[] { 0, i, i + 1 }); }
	}
	public static void Ball(double x, double y, double z, double rx, double ry, double rz, string look, int around = 18, int rows = 10, Q4? turn = null)
	{
		double[] p = new double[2 * rows + 2]; for (int i = 0; i <= rows; ++i) { double t = Math.PI * i / rows; p[2 * i] = Math.Sin(t); p[2 * i + 1] = -Math.Cos(t); }
		p[0] = p[2 * rows] = 0; Lathe(new V3(x, y, z), turn ?? Q4.One, around, look, p, new V3(rx, ry, rz));
	}
	// a doll's head: the picture on the front half, its edge colour behind
	public static void Head(double x, double y, double z, double r, string pic, int around = 20, int rows = 14, double sx = 1, double sy = 1)
	{
		string look = "pic:" + pic; Surf s = New(look, 2 * Math.PI * r, Math.PI * r); int k = around + 1;
		for (int i = 0; i <= rows; ++i) for (int j = 0; j <= around; ++j)
		{
			double t = Math.PI * i / rows, f = 2 * Math.PI * j / around; V3 n = new V3(Math.Sin(t) * Math.Sin(f), -Math.Cos(t), Math.Sin(t) * Math.Cos(f)); // the seam is behind
			double away = Math.Acos(Clamp(-n.z, -1, 1)) / (Math.PI / 2), l = Math.Sqrt(n.x * n.x + n.y * n.y), reach = Math.Min(0.985, away * 0.86); V3 q = new V3(n.x * r * sx, n.y * r * sy, n.z * r);
			V(s, look, new V3(x, y, z) + q, n, 0.5 + 0.5 * (l < 1e-6 ? 0 : n.x / l) * reach, 0.5 + 0.5 * (l < 1e-6 ? 0 : n.y / l) * reach, s.W * j / around, s.H * i / rows);
		}
		for (int i = 0; i < rows; ++i) for (int j = 0; j < around; ++j) { int a = i * k + j, b = a + 1, c = a + k, d = c + 1; if (i < rows - 1) s.Tris.AddRange(new[] { a, d, c }); if (i > 0) s.Tris.AddRange(new[] { a, b, d }); }
		Fix(s);
	}
	static void Fix(Surf s) { for (int i = 0; i < s.Tris.Count; i += 3) { Vert a = s.Verts[s.Tris[i]], b = s.Verts[s.Tris[i + 1]], c = s.Verts[s.Tris[i + 2]]; if (V3.Dot(V3.Cross(b.P - a.P, c.P - a.P), a.N + b.N + c.N) < 0) { int t = s.Tris[i + 1]; s.Tris[i + 1] = s.Tris[i + 2]; s.Tris[i + 2] = t; } } }

	// ---- bent sheets and pipes
	public static void Sheet_(int nu, int nv, double w, double h, string look, Func<double, double, V3> at, bool isBoth = false)
	{
		for (int side = 0; side < (isBoth ? 2 : 1); ++side)
		{
			Surf s = New(look, w, h); double e = 1e-3, sign = side == 0 ? 1 : -1;
			for (int i = 0; i <= nv; ++i) for (int j = 0; j <= nu; ++j)
			{
				double u = (double)j / nu, v = (double)i / nv; V3 p = at(u, v), du = at(u + e, v) - at(u - e, v), dv = at(u, v + e) - at(u, v - e), n = V3.Cross(dv, du).Unit * sign;
				V(s, look, p + n * (isBoth ? 0.001 : 0), n, u, v, u * w, v * h);
			}
			for (int i = 0; i < nv; ++i) for (int j = 0; j < nu; ++j) { int a = i * (nu + 1) + j, b = a + 1, c = a + nu + 1, d = c + 1; s.Tris.AddRange(side == 0 ? new[] { a, c, d, a, d, b } : new[] { a, d, c, a, b, d }); }
		}
	}
	public static void Pipe(double r, string look, int around, params double[] xyz)
	{
		int n = xyz.Length / 3; V3[] p = new V3[n]; for (int i = 0; i < n; ++i) p[i] = new V3(xyz[3 * i], xyz[3 * i + 1], xyz[3 * i + 2]);
		double length = 0; double[] run = new double[n]; for (int i = 1; i < n; ++i) run[i] = length += (p[i] - p[i - 1]).Len;
		Surf s = New(look, length, 2 * Math.PI * r); V3 side = new V3(0, 0, 0);
		for (int i = 0; i < n; ++i)
		{
			V3 way = ((i > 0 ? (p[i] - p[i - 1]).Unit : new V3(0, 0, 0)) + (i < n - 1 ? (p[i + 1] - p[i]).Unit : new V3(0, 0, 0))).Unit;
			if (i == 0) side = V3.Cross(way, Math.Abs(way.y) < 0.9 ? new V3(0, 1, 0) : new V3(1, 0, 0)).Unit; else side = (side - way * V3.Dot(side, way)).Unit;
			V3 up = V3.Cross(way, side);
			for (int j = 0; j <= around; ++j) { double t = 2 * Math.PI * j / around; V3 m = side * Math.Cos(t) + up * Math.Sin(t); V(s, look, p[i] + m * r, m, run[i] / length, (double)j / around, run[i], (double)j / around * s.H); }
		}
		for (int i = 0; i + 1 < n; ++i) for (int j = 0; j < around; ++j) { int a = i * (around + 1) + j, b = a + 1, c = a + around + 1, d = c + 1; s.Tris.AddRange(new[] { a, c, d, a, d, b }); }
		Fix(s);
	}
	// a flat shape with thickness, drawn as you see it from the front (-z); corners go around either way
	public static void Cut(double z, double thick, string look, string edge, params double[] xy)
	{
		int n = xy.Length / 2; double area = 0, x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9;
		for (int i = 0; i < n; ++i) { int j = (i + 1) % n; area += xy[2 * i] * xy[2 * j + 1] - xy[2 * j] * xy[2 * i + 1]; x0 = Math.Min(x0, xy[2 * i]); x1 = Math.Max(x1, xy[2 * i]); y0 = Math.Min(y0, xy[2 * i + 1]); y1 = Math.Max(y1, xy[2 * i + 1]); }
		if (area < 0) { double[] r = new double[2 * n]; for (int i = 0; i < n; ++i) { r[2 * i] = xy[2 * (n - 1 - i)]; r[2 * i + 1] = xy[2 * (n - 1 - i) + 1]; } xy = r; }
		List<int> left = new List<int>(), tris = new List<int>(); for (int i = 0; i < n; ++i) left.Add(i);
		for (int guard = 0; left.Count > 2 && guard < 2000; ++guard)
		{
			int m = left.Count, i = guard % m, a = left[(i + m - 1) % m], b = left[i], c = left[(i + 1) % m];
			Func<int, int, int, double> turn = (p, q, r) => (xy[2 * q] - xy[2 * p]) * (xy[2 * r + 1] - xy[2 * p + 1]) - (xy[2 * r] - xy[2 * p]) * (xy[2 * q + 1] - xy[2 * p + 1]);
			if (turn(a, b, c) <= 1e-12) { if (Math.Abs(turn(a, b, c)) < 1e-12) left.RemoveAt(i); continue; }
			bool isClear = true; foreach (int d in left) if (d != a && d != b && d != c && turn(a, b, d) >= 0 && turn(b, c, d) >= 0 && turn(c, a, d) >= 0) isClear = false;
			if (isClear) { tris.AddRange(new[] { a, b, c }); left.RemoveAt(i); }
		}
		for (int side = 0; side < 2; ++side)
		{
			Surf s = New(look, x1 - x0, y1 - y0); double at = z + (side == 0 ? -thick / 2 : thick / 2);
			for (int i = 0; i < n; ++i) V(s, look, new V3(xy[2 * i], xy[2 * i + 1], at), new V3(0, 0, side == 0 ? -1 : 1), (xy[2 * i] - x0) / s.W, (xy[2 * i + 1] - y0) / s.H, xy[2 * i] - x0, xy[2 * i + 1] - y0);
			s.Tris.AddRange(tris); Fix(s);
		}
		if (edge == null) return;
		for (int i = 0; i < n; ++i) { int j = (i + 1) % n; V3 a = new V3(xy[2 * i], xy[2 * i + 1], z - thick / 2), b = new V3(xy[2 * j], xy[2 * j + 1], z - thick / 2); double l = (b - a).Len; if (l > 1e-5) Face(a, (b - a).Unit, new V3(0, 0, 1), l, thick, edge); }
	}

	// ---- solid boxes for walking into and clicking on
	public static void Solid(double x0, double y0, double z0, double x1, double y1, double z1, string kind = "wood")
	{
		Place at = Now.World.Back * Here; Now.Blocks.Add(new Block { At = new Place(at.Point(new V3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)), at.R), Size = new V3(x1 - x0, y1 - y0, z1 - z0), Kind = kind });
	}
}
