using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

// Real light and shadow for everything that stays in its place, worked out once and kept in a picture.
// Two layers: 0 is the ceiling lamps, 1 is what still glows at night (signs, screens, windows).
public static class Bake
{
	public const int Size = 2048; public const double Range = 2.5; // brightest value the picture can hold
	public class Lamp { public V3 At, Out, U, V; public double Power; public int Layer; public bool IsBulb; }
	public static readonly List<Lamp> Lamps = new List<Lamp>();
	public static void Panel(V3 at, V3 facing, V3 halfU, V3 halfV, double power, int layer) { Place h = Make.Here; Lamps.Add(new Lamp { At = h.Point(at), Out = (h.R * facing).Unit, U = h.R * halfU, V = h.R * halfV, Power = power, Layer = layer }); }
	public static void Bulb(double x, double y, double z, double radius, double power, int layer) { Lamps.Add(new Lamp { At = Make.Here.Point(new V3(x, y, z)), U = new V3(radius, 0, 0), V = new V3(0, 0, radius), Power = power, Layer = layer, IsBulb = true }); }

	public static float[][] Direct = new float[2][], Bounced = new float[2][]; static byte[] isUsed; static List<KeyValuePair<Node, Surf>> lit; public static Tracer Solid; public static double Texels = 52; public static int Threads = 4, Rays = 48;
	static IEnumerable<KeyValuePair<Node, Surf>> All(Node n) { foreach (Surf s in n.Surfs) yield return new KeyValuePair<Node, Surf>(n, s); foreach (Node k in n.Kids) foreach (KeyValuePair<Node, Surf> s in All(k)) yield return s; }
	public static bool IsGlow(Surf s) { return s.Look.StartsWith("glow") || s.Look == "glass" || s.Look == "ghost"; }

	// a place in the picture for every surface
	static bool Fit(double texels)
	{
		foreach (KeyValuePair<Node, Surf> p in lit) { Surf s = p.Value; s.PW = Math.Max(2, Math.Min(Size - 2, (int)Math.Ceiling(s.W * texels * s.Dens) + 1)); s.PH = Math.Max(2, Math.Min(Size - 2, (int)Math.Ceiling(s.H * texels * s.Dens) + 1)); }
		int x = 0, y = 0, row = 0; foreach (Surf s in lit.Select(p => p.Value).OrderByDescending(s => s.PH).ThenByDescending(s => s.PW)) { if (x + s.PW + 1 > Size) { x = 0; y += row + 1; row = 0; } if (y + s.PH + 1 > Size) return false; s.X = x; s.Y = y; x += s.PW + 1; row = Math.Max(row, s.PH); }
		return true;
	}
	static void Each(int n, Action<int, Random> what) // on several threads, politely
	{
		int next = -1; Thread[] t = new Thread[Threads]; for (int i = 0; i < Threads; ++i) { int seed = i; t[i] = new Thread(() => { Random r = new Random(1000 + seed); int k; while ((k = Interlocked.Increment(ref next)) < n) what(k, r); }, 4 << 20) { Priority = ThreadPriority.Lowest }; t[i].Start(); } foreach (Thread q in t) q.Join();
	}

	public static void Share(int n, Action<int, Random> what) { Each(n, what); }
	class Spot { public int Texel; public V3 P, N; }
	static Spot[][] spots; // per surface

	public static void Run(Node root)
	{
		lit = All(root).Where(p => !p.Key.IsLoose && !IsGlow(p.Value) && p.Value.Tris.Count > 0).ToList(); while (!Fit(Texels)) Texels *= 0.985;
		Solid = new Tracer(lit.Concat(All(root).Where(p => p.Value.Look == "ghost"))); Console.WriteLine("light map: " + lit.Count + " patches, " + Texels.ToString("0.0") + " texels per metre, " + Solid.Count + " triangles, " + Lamps.Count + " lamps");
		isUsed = new byte[Size * Size]; for (int l = 0; l < 2; ++l) { Direct[l] = new float[Size * Size]; Bounced[l] = new float[Size * Size]; }
		spots = new Spot[lit.Count][]; Each(lit.Count, (i, r) => spots[i] = Spots(lit[i].Key, lit[i].Value));
		Console.WriteLine(spots.Sum(s => s.Length) + " texels"); DateTime began = DateTime.Now;
		Each(lit.Count, (i, r) => { foreach (Spot s in spots[i]) for (int l = 0; l < 2; ++l) Direct[l][s.Texel] = (float)Lit(s.P, s.N, l, r, 6); });
		Console.WriteLine("direct light: " + (DateTime.Now - began).TotalSeconds.ToString("0") + " s"); began = DateTime.Now;
		for (int pass = 0; pass < 2; ++pass)
		{
			float[][] now = { new float[Size * Size], new float[Size * Size] }; int rays = pass == 0 ? Rays / 2 : Rays;
			Each(lit.Count, (i, r) => Gather(lit[i].Value, spots[i], now, r, rays)); Bounced = now;
		}
		Console.WriteLine("bounced light: " + (DateTime.Now - began).TotalSeconds.ToString("0") + " s");
		foreach (KeyValuePair<Node, Surf> p in lit) Fill(p.Value);
	}
	static Spot[] Spots(Node n, Surf s)
	{
		Place w = n.World; List<Spot> l = new List<Spot>(); double kx = s.W <= 0 ? 0 : (s.PW - 1) / s.W, ky = s.H <= 0 ? 0 : (s.PH - 1) / s.H; bool[] got = new bool[s.PW * s.PH];
		for (int round = 0; round < 2; ++round) for (int i = 0; i < s.Tris.Count; i += 3)
		{
			Vert a = s.Verts[s.Tris[i]], b = s.Verts[s.Tris[i + 1]], c = s.Verts[s.Tris[i + 2]]; double ax = a.LX * kx, ay = a.LY * ky, bx = b.LX * kx - ax, by = b.LY * ky - ay, cx = c.LX * kx - ax, cy = c.LY * ky - ay, det = bx * cy - cx * by; if (Math.Abs(det) < 1e-9) continue; double slack = round == 0 ? 1e-6 : 0.75;
			int x0 = (int)Math.Floor(ax + Math.Min(0, Math.Min(bx, cx)) - 1), x1 = (int)Math.Ceiling(ax + Math.Max(0, Math.Max(bx, cx)) + 1), y0 = (int)Math.Floor(ay + Math.Min(0, Math.Min(by, cy)) - 1), y1 = (int)Math.Ceiling(ay + Math.Max(0, Math.Max(by, cy)) + 1);
			for (int y = Math.Max(0, y0); y <= Math.Min(s.PH - 1, y1); ++y) for (int x = Math.Max(0, x0); x <= Math.Min(s.PW - 1, x1); ++x)
			{
				if (got[y * s.PW + x]) continue; double px = x - ax, py = y - ay, u = (px * cy - cx * py) / det, v = (bx * py - px * by) / det, lu = Math.Sqrt(cx * cx + cy * cy) / Math.Abs(det), lv = Math.Sqrt(bx * bx + by * by) / Math.Abs(det), lw = Math.Sqrt((bx - cx) * (bx - cx) + (by - cy) * (by - cy)) / Math.Abs(det);
				if (u < -slack * lu || v < -slack * lv || u + v > 1 + slack * lw) continue; u = Make.Clamp(u, 0, 1); v = Make.Clamp(v, 0, 1 - u);
				got[y * s.PW + x] = true; V3 p = w.Point(a.P + (b.P - a.P) * u + (c.P - a.P) * v), m = (w.R * (a.N + (b.N - a.N) * u + (c.N - a.N) * v)).Unit; int t = (s.Y + y) * Size + s.X + x; isUsed[t] = 1; l.Add(new Spot { Texel = t, P = p, N = m });
			}
		}
		return l.ToArray();
	}
	const double Off = 0.004; // small enough for corners, big enough to look past a poster's thickness
	public static double Lit(V3 p, V3 n, int layer, Random r, int samples)
	{
		double sum = 0; Tracer.Hit h = new Tracer.Hit(); V3 o = p + n * Off;
		foreach (Lamp l in Lamps)
		{
			if (l.Layer != layer) continue; V3 to = l.At - o; double d2 = V3.Dot(to, to); if (l.Power / Math.Max(d2, 0.02) < 0.004) continue; double part = 0; int k = d2 > 6 ? Math.Max(2, samples / 2) : samples;
			for (int i = 0; i < k; ++i)
			{
				V3 at = l.At + l.U * (2 * r.NextDouble() - 1) + l.V * (2 * r.NextDouble() - 1), way = at - o; double e2 = V3.Dot(way, way), e = Math.Sqrt(e2); way = way * (1 / e); double c = V3.Dot(way, n); if (c <= 0) continue; double b = l.IsBulb ? 1 : -V3.Dot(way, l.Out); if (b <= 0) continue;
				if (!Solid.Cast(o, way, 0, e - 0.012, true, ref h)) part += c * b / Math.Max(e2, 0.004);
			}
			sum += l.Power * part / k;
		}
		return sum;
	}
	static V3 Around(V3 n, Random r) // more often straight up than sideways, as light counts
	{
		double a = 2 * Math.PI * r.NextDouble(), s = Math.Sqrt(r.NextDouble()); V3 t = V3.Cross(n, Math.Abs(n.y) > 0.9 ? new V3(1, 0, 0) : new V3(0, 1, 0)).Unit, b = V3.Cross(n, t); return (t * (s * Math.Cos(a)) + b * (s * Math.Sin(a)) + n * Math.Sqrt(Math.Max(0, 1 - s * s))).Unit;
	}
	// how bright the surface is that a ray hit
	static void Seen(ref Tracer.Hit h, V3 way, out double a, out double b)
	{
		a = b = 0; if (V3.Dot(Solid.Normal(h.Tri), way) > 0) return; Surf s = Solid.Of[h.Tri]; if (s.Look == "ghost") return; Vert p = s.Verts[Solid.A[h.Tri]], q = s.Verts[Solid.B[h.Tri]], r = s.Verts[Solid.C[h.Tri]]; double x = p.LX + (q.LX - p.LX) * h.U + (r.LX - p.LX) * h.V, y = p.LY + (q.LY - p.LY) * h.U + (r.LY - p.LY) * h.V;
		int t = (s.Y + (int)Make.Clamp(s.H <= 0 ? 0 : y / s.H * (s.PH - 1) + 0.5, 0, s.PH - 1)) * Size + s.X + (int)Make.Clamp(s.W <= 0 ? 0 : x / s.W * (s.PW - 1) + 0.5, 0, s.PW - 1); a = Math.Min(4, Direct[0][t] + Bounced[0][t]) * s.Bright; b = Math.Min(4, Direct[1][t] + Bounced[1][t]) * s.Bright;
	}
	static void Gather(Surf s, Spot[] all, float[][] into, Random r, int rays)
	{
		bool isFine = s.PW < 9 || s.PH < 9; Tracer.Hit h = new Tracer.Hit(); double[] a = new double[s.PW * s.PH], b = new double[s.PW * s.PH]; bool[] have = new bool[s.PW * s.PH];
		foreach (Spot p in all)
		{
			int x = p.Texel % Size - s.X, y = p.Texel / Size - s.Y; if (!isFine && ((x & 1) == 1 || (y & 1) == 1)) continue; double sa = 0, sb = 0, qa, qb; V3 o = p.P + p.N * Off;
			for (int i = 0; i < rays; ++i) { V3 d = Around(p.N, r); if (!Solid.Cast(o, d, 0, 30, false, ref h)) continue; Seen(ref h, d, out qa, out qb); sa += qa; sb += qb; }
			int k = y * s.PW + x; a[k] = sa / rays; b[k] = sb / rays; have[k] = true;
		}
		// smooth, from the neighbours that were worked out
		int reach = isFine ? 1 : 3; foreach (Spot p in all)
		{
			int x = p.Texel % Size - s.X, y = p.Texel / Size - s.Y; double w = 0, sa = 0, sb = 0;
			for (int j = -reach; j <= reach; ++j) for (int i = -reach; i <= reach; ++i) { int u = x + i, v = y + j; if (u < 0 || v < 0 || u >= s.PW || v >= s.PH || !have[v * s.PW + u]) continue; double g = Math.Exp(-(i * i + j * j) / (isFine ? 1.0 : 5.0)); w += g; sa += g * a[v * s.PW + u]; sb += g * b[v * s.PW + u]; }
			if (w > 0) { into[0][p.Texel] = (float)(sa / w); into[1][p.Texel] = (float)(sb / w); }
		}
	}
	static void Fill(Surf s) // empty texels take over what's next to them
	{
		for (int round = 0; round < 4; ++round) { List<int> now = new List<int>(); for (int y = 0; y < s.PH; ++y) for (int x = 0; x < s.PW; ++x) { int t = (s.Y + y) * Size + s.X + x; if (isUsed[t] != 0) continue; int n = 0; double[] v = new double[4]; for (int j = -1; j <= 1; ++j) for (int i = -1; i <= 1; ++i) { if (x + i < 0 || y + j < 0 || x + i >= s.PW || y + j >= s.PH) continue; int q = t + j * Size + i; if (isUsed[q] != 1) continue; ++n; for (int l = 0; l < 2; ++l) { v[l] += Direct[l][q]; v[2 + l] += Bounced[l][q]; } } if (n == 0) continue; for (int l = 0; l < 2; ++l) { Direct[l][t] = (float)(v[l] / n); Bounced[l][t] = (float)(v[2 + l] / n); } now.Add(t); } foreach (int t in now) isUsed[t] = 1; if (now.Count == 0) break; }
	}
	static byte Store(double v) { return (byte)Math.Max(0, Math.Min(255, 255 * Math.Pow(Math.Max(0, v) / Range, 1 / 2.2) + 0.5)); }
	public static byte[] Picture; // two bytes per texel
	public static void Save(string path)
	{
		Picture = new byte[Size * Size * 2]; for (int t = 0; t < Size * Size; ++t) for (int l = 0; l < 2; ++l) Picture[2 * t + l] = Store(Direct[l][t] + Bounced[l][t]);
		// one texel around every patch, for smaller versions of the picture
		foreach (KeyValuePair<Node, Surf> p in lit) { Surf s = p.Value; for (int y = 0; y <= s.PH; ++y) for (int x = 0; x <= s.PW; ++x) if (y == s.PH || x == s.PW) { int a = (s.Y + y) * Size + s.X + x, b = (s.Y + Math.Min(y, s.PH - 1)) * Size + s.X + Math.Min(x, s.PW - 1); if (s.X + x >= Size || s.Y + y >= Size) continue; Picture[2 * a] = Picture[2 * b]; Picture[2 * a + 1] = Picture[2 * b + 1]; } }
		using (FileStream f = File.Create(path)) using (System.IO.Compression.GZipStream z = new System.IO.Compression.GZipStream(f, System.IO.Compression.CompressionLevel.Optimal)) z.Write(Picture, 0, Picture.Length);
	}
	public static double Shown(double x, double y, int layer) // as the game reads it: smoothly between texels
	{
		x -= 0.5; y -= 0.5; int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y); double fx = x - x0, fy = y - y0, s = 0; for (int i = 0; i < 4; ++i) { int a = Math.Max(0, Math.Min(Size - 1, x0 + (i & 1))), b = Math.Max(0, Math.Min(Size - 1, y0 + (i >> 1))); s += Picture[2 * (b * Size + a) + layer] / 255.0 * ((i & 1) == 0 ? 1 - fx : fx) * (i < 2 ? 1 - fy : fy); } return s;
	}

	// light in the open, for people and loose things: how much, and from where, per layer
	public static double[] Probe(V3 p, Random r, int rays)
	{
		double[] o = new double[8]; Tracer.Hit h = new Tracer.Hit(); double qa, qb;
		for (int i = 0; i < rays; ++i) { double z = 2 * r.NextDouble() - 1, a = 2 * Math.PI * r.NextDouble(), s = Math.Sqrt(1 - z * z); V3 d = new V3(s * Math.Cos(a), z, s * Math.Sin(a)); if (!Solid.Cast(p, d, 0, 30, false, ref h)) continue; Seen(ref h, d, out qa, out qb); for (int l = 0; l < 2; ++l) { double v = (l == 0 ? qa : qb) / rays; o[4 * l] += v; o[4 * l + 1] += 2 * v * d.x; o[4 * l + 2] += 2 * v * d.y; o[4 * l + 3] += 2 * v * d.z; } }
		foreach (Lamp l in Lamps) for (int k = 0; k < 6; ++k)
		{
			V3 at = l.At + l.U * (2 * r.NextDouble() - 1) + l.V * (2 * r.NextDouble() - 1), way = at - p; double e2 = V3.Dot(way, way), e = Math.Sqrt(e2); if (l.Power / e2 < 0.004) continue; way = way * (1 / e); double b = l.IsBulb ? 1 : -V3.Dot(way, l.Out); if (b <= 0 || Solid.Cast(p, way, 0, e - 0.02, true, ref h)) continue;
			double v = l.Power * b / Math.Max(e2, 0.03) / 6; int c = 4 * l.Layer; o[c] += v * 0.25; o[c + 1] += v * 0.5 * way.x; o[c + 2] += v * 0.5 * way.y; o[c + 3] += v * 0.5 * way.z;
		}
		return o;
	}

	// ---- a picture of the building, the way the game's shader puts it together
	static Tracer whole; public static bool IsStudio; public delegate Rgb Colour(string room, int layer);
	public static void Photo(string path, Node root, V3 eye, V3 look, double fov, int w, int h, Colour colour, Func<string, Rgb> glow)
	{
		if (whole == null) whole = new Tracer(All(root).Where(q => q.Value.Look != "ghost")); V3 fw = (look - eye).Unit, right = V3.Cross(new V3(0, 1, 0), fw).Unit, up = V3.Cross(fw, right); double f = h / 2.0 / Math.Tan(fov * Math.PI / 360); Pixels p = new Pixels(w, h);
		Each(h, (y, rnd) => { for (int x = 0; x < w; ++x) { Rgb c = new Rgb(0, 0, 0); for (int s = 0; s < 4; ++s) { V3 d = (fw * f + right * (x + 0.25 + 0.5 * (s & 1) - w / 2.0) + up * (h / 2.0 - y - 0.25 - 0.5 * (s >> 1))).Unit; Rgb q = Look(eye, d, colour, glow); c.R += Math.Min(1, q.R) / 4; c.G += Math.Min(1, q.G) / 4; c.B += Math.Min(1, q.B) / 4; } p.Set(x, y, c); } }); p.Save(path);
	}
	static readonly Dictionary<Node, double[]> probes = new Dictionary<Node, double[]>();
	static V3 SmoothNormal(Node n, Vert a, Vert b, Vert c, Tracer.Hit h) { return (n.World.R * (a.N + (b.N - a.N) * h.U + (c.N - a.N) * h.V)).Unit; }
	static Rgb Look(V3 o, V3 d, Colour colour, Func<string, Rgb> glow)
	{
		Tracer.Hit h = new Tracer.Hit(); double from = 0.01; Rgb veil = new Rgb(0, 0, 0); double through = 1;
		for (int guard = 0; guard < 12; ++guard)
		{
			if (!whole.Cast(o, d, from, 60, false, ref h)) return new Rgb(veil.R + through * 0.02, veil.G + through * 0.03, veil.B + through * 0.08); V3 n = whole.Normal(h.Tri); from = h.T + 1e-4; if (V3.Dot(n, d) > 0) continue; // backs aren't drawn
			Surf s = whole.Of[h.Tri]; Node node = whole.In[h.Tri]; if (s.Look == "glass") { veil.R += 0.05 * through; veil.G += 0.06 * through; veil.B += 0.07 * through; through *= 0.8; continue; }
			Vert a = s.Verts[whole.A[h.Tri]], b = s.Verts[whole.B[h.Tri]], c = s.Verts[whole.C[h.Tri]]; double tu = a.U + (b.U - a.U) * h.U + (c.U - a.U) * h.V, tv = a.V + (b.V - a.V) * h.U + (c.V - a.V) * h.V; Rgb t;
			if (s.Look.StartsWith("glow")) { t = glow(s.Look.TrimEnd('@').Substring(5)); if (s.Look.EndsWith("@")) { Rgb q = Sheet.Picture.At(tu, tv); t = new Rgb(t.R * q.R, t.G * q.G, t.B * q.B); } }
			else
			{
				t = s.Look == "sheet" ? Sheet.Picture.At(tu, tv) : Paint.All[s.Look].Picture.At(tu, tv); double l0, l1;
				if (IsStudio && node.Name != "floor") { V3 m = SmoothNormal(node, a, b, c, h); double q = 0.30 + 0.62 * Math.Max(0, V3.Dot(m, new V3(-0.45, 0.62, 0.64))) + 0.22 * Math.Max(0, V3.Dot(m, new V3(0.8, 0.1, -0.3))); l0 = Math.Pow(q, 1 / 1.4) / Math.Pow(Range, 1 / 2.2); l1 = 0; }
				else if (node.IsLoose) { double[] pr; lock (probes) if (!probes.TryGetValue(node, out pr)) probes[node] = pr = Probe(node.World.Point(new V3(0, 0.06, 0)), new Random(5), 200); V3 m = n; l0 = Math.Pow(Math.Max(0, pr[0] + pr[1] * m.x + pr[2] * m.y + pr[3] * m.z) / Range, 1 / 2.2); l1 = Math.Pow(Math.Max(0, pr[4] + pr[5] * m.x + pr[6] * m.y + pr[7] * m.z) / Range, 1 / 2.2); }
				else { double lx = a.LX + (b.LX - a.LX) * h.U + (c.LX - a.LX) * h.V, ly = a.LY + (b.LY - a.LY) * h.U + (c.LY - a.LY) * h.V, x = s.X + 0.5 + (s.W <= 0 ? 0 : lx / s.W) * (s.PW - 1), y = s.Y + 0.5 + (s.H <= 0 ? 0 : ly / s.H) * (s.PH - 1); l0 = Shown(x, y, 0); l1 = Shown(x, y, 1); }
				double k = Math.Pow(Range, 1 / 2.2); Rgb c0 = colour(node.Room, 0), c1 = colour(node.Room, 1); t = new Rgb(t.R * k * (l0 * c0.R + l1 * c1.R), t.G * k * (l0 * c0.G + l1 * c1.G), t.B * k * (l0 * c0.B + l1 * c1.B));
			}
			return new Rgb(veil.R + through * t.R, veil.G + through * t.G, veil.B + through * t.B);
		}
		return veil;
	}
}
