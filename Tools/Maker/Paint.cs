using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

// Every repeating surface is painted by a formula. SizeOf is how many metres one repeat covers.
public class Pixels
{
	public int W, H; public byte[] D; // RGB
	public Pixels(int w, int h) { W = w; H = h; D = new byte[w * h * 3]; }
	public static Pixels Load(string path)
	{
		using (BinaryReader b = new BinaryReader(File.OpenRead(path)))
		{
			Func<string> word = () => { string s = ""; char c; while (char.IsWhiteSpace(c = (char)b.ReadByte())) { } do s += c; while (!char.IsWhiteSpace(c = (char)b.ReadByte())); return s; };
			word(); int w = int.Parse(word()), h = int.Parse(word()); word(); Pixels p = new Pixels(w, h); p.D = b.ReadBytes(w * h * 3); return p;
		}
	}
	public void Save(string path) { using (FileStream f = File.Create(path)) { byte[] head = System.Text.Encoding.ASCII.GetBytes("P6\n" + W + " " + H + "\n255\n"); f.Write(head, 0, head.Length); f.Write(D, 0, D.Length); } }
	public void Set(int x, int y, Rgb c) { int i = (y * W + x) * 3; D[i] = B(c.R); D[i + 1] = B(c.G); D[i + 2] = B(c.B); }
	static byte B(double v) { return (byte)Math.Max(0, Math.Min(255, v * 255 + 0.5)); }
	public Rgb At(double u, double v) // u to the right, v up, both repeat
	{
		double x = (u - Math.Floor(u)) * W - 0.5, y = (1 - (v - Math.Floor(v))) * H - 0.5; int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y); double fx = x - x0, fy = y - y0;
		double r = 0, g = 0, b = 0;
		for (int i = 0; i < 4; ++i) { int px = ((x0 + (i & 1)) % W + W) % W, py = ((y0 + (i >> 1)) % H + H) % H, k = (py * W + px) * 3; double w = ((i & 1) == 0 ? 1 - fx : fx) * (i < 2 ? 1 - fy : fy); r += D[k] * w; g += D[k + 1] * w; b += D[k + 2] * w; }
		return new Rgb(r / 255, g / 255, b / 255);
	}
}

public static class Noise
{
	static uint Mix(uint h) { h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; return h ^ (h >> 16); }
	public static double Dot(int x, int y, int seed) { return Mix((uint)x * 374761393u + (uint)y * 668265263u + (uint)seed * 2654435761u) / 4294967295.0; }
	public static double At(double x, double y, int period, int seed) // smooth, repeats every "period"
	{
		int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y); double fx = x - xi, fy = y - yi; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
		Func<int, int, double> d = (a, b) => Dot(((a % period) + period) % period, ((b % period) + period) % period, seed);
		return (d(xi, yi) * (1 - fx) + d(xi + 1, yi) * fx) * (1 - fy) + (d(xi, yi + 1) * (1 - fx) + d(xi + 1, yi + 1) * fx) * fy;
	}
	public static double Cloud(double u, double v, int start, int octaves, int seed) { double s = 0, a = 0.5, t = 0; for (int i = 0; i < octaves; ++i) { int p = start << i; s += a * At(u * p, v * p, p, seed + i); t += a; a *= 0.55; } return s / t; }
}

public static class Paint
{
	public class Kind { public double Size; public Func<double, double, Rgb> At; public double Bright; public Pixels Picture; public double Shine; }
	public static readonly Dictionary<string, Kind> All = new Dictionary<string, Kind>();
	static Rgb C(string h) { return Rgb.Hex(h); }
	static Rgb Mul(Rgb a, double k) { return new Rgb(a.R * k, a.G * k, a.B * k); }
	static Rgb Mix(Rgb a, Rgb b, double t) { t = t < 0 ? 0 : t > 1 ? 1 : t; return new Rgb(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t); }
	static double Step(double a, double b, double v) { v = (v - a) / (b - a); v = v < 0 ? 0 : v > 1 ? 1 : v; return v * v * (3 - 2 * v); }
	static double Fr(double v) { return v - Math.Floor(v); }
	static void Add(string name, double size, double shine, Func<double, double, Rgb> at) { All[name] = new Kind { Size = size, At = at, Shine = shine }; }
	public static double SizeOf(string look) { return All[look].Size; }
	public static double BrightnessOf(string look) { return All[look].Bright; }
	static Rgb Grime(Rgb c, double u, double v, int seed, double amount) { double g = Noise.Cloud(u, v, 3, 5, seed), f = Noise.Cloud(u, v, 24, 3, seed + 40); return Mul(c, 1 - amount * Step(0.42, 0.75, g) - amount * 0.5 * (f - 0.5)); }

	static Func<double, double, Rgb> Tiles(int count, double gap, string grout, Func<int, int, Rgb> colour, int seed, double grime)
	{
		return (u, v) =>
		{
			double a = u * count, b = v * count; int i = (int)Math.Floor(a), j = (int)Math.Floor(b); double x = a - i, y = b - j, edge = Math.Min(Math.Min(x, 1 - x), Math.Min(y, 1 - y));
			Rgb c = Mul(colour(i % count, j % count), 0.93 + 0.1 * Noise.Dot(i, j, seed)); c = Mul(c, 0.94 + 0.1 * Step(gap, gap * 3, edge) + 0.03 * (y - x));
			return Grime(Mix(C(grout), c, Step(gap * 0.7, gap * 1.3, edge)), u, v, seed + 7, grime);
		};
	}
	static Func<double, double, Rgb> Wood(string light, string dark, int planks, int seed, double wear)
	{
		return (u, v) =>
		{
			double b = v * planks; int j = (int)Math.Floor(b); double y = b - j, cut = Noise.Dot(j, 3, seed), x = Fr(u + cut), edge = Math.Min(Math.Min(y, 1 - y) * 0.9, Math.Min(x, 1 - x) * planks * 1.2);
			double grain = Noise.At(u * 6 + 3 * Noise.At(u * 4, v * 8, 4, seed), v * planks * 10, 1 << 20, seed + j) * 0.0 + Noise.Cloud(u, v * 1.0, 4, 2, seed + j * 3), line = Noise.At(u * 8, v * 128, 128, seed + 5) * 0.6 + Noise.At(u * 16, v * 256, 256, seed + 6) * 0.4;
			Rgb c = Mix(C(dark), C(light), 0.25 + 0.45 * line + 0.35 * grain + 0.25 * (Noise.Dot(j, 9, seed) - 0.5));
			return Grime(Mul(c, 0.35 + 0.65 * Step(0.01, 0.05, edge)), u, v, seed + 11, wear);
		};
	}
	static double Rocket(double x, double y) // a small rocket around 0,0, about 1 high; 1 inside
	{
		double w = 0.17 * Math.Sqrt(Math.Max(0, 1 - Math.Pow(Math.Abs(y - 0.02) / 0.5, 2.2))); if (Math.Abs(x) < w && y > -0.36) return 1;
		return y < -0.12 && y > -0.42 && Math.Abs(x) < 0.12 + (-0.12 - y) * 0.75 && Math.Abs(x) > 0.06 ? 1 : 0;
	}
	static double Star(double x, double y, double r) { double a = Math.Atan2(x, y), l = Math.Sqrt(x * x + y * y), k = Math.Abs(Fr(a / (2 * Math.PI / 5)) - 0.5) * 2; return l < r * (0.42 + 0.58 * k) ? 1 : 0; }
	static Func<double, double, Rgb> Wallpaper(string a, string b, string mark, int seed)
	{
		return (u, v) =>
		{
			double s = Fr(u * 6); Rgb c = s < 0.5 ? C(a) : C(b); double line = Math.Min(Math.Abs(s - 0.5), Math.Min(s, 1 - s)); c = Mix(C(mark), c, 0.7 + 0.3 * Step(0.02, 0.05, line));
			int i = (int)Math.Floor(u * 12); double x = Fr(u * 12) - 0.5, y = (Fr(v * 4 + (i / 2 % 3) / 3.0) - 0.5) * 3; // cells of 5 cm, one little rocket or star every 15
			if (i % 2 == 0 && Rocket(x * 1.15, y * 1.15) > 0) c = Mix(c, C(mark), 0.75); if (i % 2 == 1 && Star(x, y, 0.2) > 0) c = Mix(c, C(mark), 0.6);
			return Grime(c, u, v, seed, 0.28);
		};
	}
	static Func<double, double, Rgb> Velvet(string col, string star, int seed)
	{
		return (u, v) => { double w = Noise.At(u * 128, v * 128, 128, seed), k = Noise.Cloud(u, v, 4, 3, seed + 2); Rgb c = Mul(C(col), 0.78 + 0.22 * w + 0.25 * (k - 0.5)); if (star != null) for (int i = 0; i < 7; ++i) { double x = Fr(u - Noise.Dot(i, 1, seed) + 0.5) - 0.5, y = Fr(v - Noise.Dot(i, 2, seed) + 0.5) - 0.5; if (Star(x, y, 0.045 + 0.03 * Noise.Dot(i, 4, seed)) > 0) c = Mul(C(star), 0.85 + 0.15 * w); } return c; };
	}

	public static void Begin()
	{
		Add("check", 0.8, 0.10, Tiles(4, 0.012, "#3a3834", (i, j) => (i + j) % 2 == 0 ? C("#d9d4c6") : C("#23211f"), 1, 0.30));
		Add("wtile", 0.8, 0.12, Tiles(8, 0.035, "#8f8c80", (i, j) => j == 5 ? C("#4f8f8a") : C("#dedfd6"), 2, 0.22));
		Add("btile", 0.6, 0.10, Tiles(8, 0.04, "#5c625f", (i, j) => (i * 3 + j * 5) % 7 == 0 ? C("#5d8794") : C("#a9b3ae"), 3, 0.34));
		Add("rtile", 0.8, 0.10, Tiles(6, 0.03, "#4a2a22", (i, j) => C("#8d4a36"), 23, 0.34));
		Add("paper", 0.6, 0, Wallpaper("#c9a878", "#bd976a", "#8c2f27", 4));
		Add("paper2", 0.6, 0, Wallpaper("#8a9a78", "#7f8f6e", "#48553d", 5));
		Add("wood", 0.9, 0.05, Wood("#b5814a", "#6e4522", 6, 6, 0.25));
		Add("darkwood", 0.9, 0.05, Wood("#6d4528", "#351f11", 6, 7, 0.3));
		Add("ceil", 1.2, 0, (u, v) =>
		{
			double a = u * 2, b = v * 2; int i = (int)Math.Floor(a), j = (int)Math.Floor(b); double x = a - i, y = b - j, edge = Math.Min(Math.Min(x, 1 - x), Math.Min(y, 1 - y)); if (edge < 0.022) return Mul(C("#a5a49a"), 0.8 + 0.4 * Step(0, 0.02, edge));
			double hole = Noise.At(u * 110, v * 110, 110, 8), stain = Step(0.62, 0.8, Noise.Cloud(u + 0.3, v, 2, 4, 9)); Rgb c = Mul(C("#c4c1b3"), 0.92 + 0.08 * Noise.Dot(i, j, 3) - (hole > 0.83 ? 0.3 : 0)); return Mix(c, C("#8d7547"), stain * 0.5);
		});
		Add("concrete", 1.6, 0.03, (u, v) => { double n = Noise.Cloud(u, v, 4, 6, 10), f = Noise.At(u * 200, v * 200, 200, 11), crack = Math.Abs(Noise.Cloud(u, v, 3, 5, 12) - 0.5); Rgb c = Mul(C("#8b8984"), 0.68 + 0.42 * n + 0.1 * (f - 0.5)); return Mul(c, 0.55 + 0.45 * Step(0, 0.006, crack)); });
		Add("plaster", 1.2, 0, (u, v) => { double n = Noise.Cloud(u, v, 3, 6, 13), run = Noise.At(u * 40, v * 2, 40, 14); return Mul(C("#b3aa94"), 0.74 + 0.34 * n - 0.16 * Step(0.6, 0.95, run)); });
		Add("carpet", 1.4, 0, (u, v) =>
		{
			Rgb c = C("#241447"); string[] col = { "#ff4fa8", "#37d6d0", "#ffc531", "#7c5cff", "#ff7a30" };
			for (int i = 0; i < 26; ++i)
			{
				double x = Fr(u - Noise.Dot(i, 1, 77) + 0.5) - 0.5, y = Fr(v - Noise.Dot(i, 2, 77) + 0.5) - 0.5, t = Noise.Dot(i, 3, 77) * 6.28, a = x * Math.Cos(t) + y * Math.Sin(t), b = -x * Math.Sin(t) + y * Math.Cos(t), l = Math.Sqrt(x * x + y * y); Rgb k = C(col[i % 5]);
				switch (i % 4)
				{
					case 0: if (Rocket(a * 9, b * 9) > 0) c = k; break;
					case 1: if (l < 0.035 || (Math.Abs(b) < 0.006 + 0.002 && Math.Abs(a) < 0.07 && Math.Abs(a) > 0.03)) c = k; break; // a planet with a ring
					case 2: if (Star(a, b, 0.045) > 0) c = k; break;
					default: if (Math.Abs(b - 0.02 * Math.Sin(a * 60)) < 0.006 && Math.Abs(a) < 0.08) c = k; break;
				}
			}
			return Grime(Mul(c, 0.72 + 0.4 * Noise.At(u * 220, v * 220, 220, 15)), u, v, 16, 0.22);
		});
		Add("velvet", 0.5, 0, Velvet("#9c1a1e", null, 17));
		Add("velvet2", 0.7, 0, Velvet("#4a2478", "#e8c24a", 18));
		Add("brick", 0.8, 0, (u, v) => { double b = v * 10; int j = (int)Math.Floor(b); double a = u * 4 + (j % 2) * 0.5; int i = (int)Math.Floor(a); double x = a - i, y = b - j, edge = Math.Min(Math.Min(x, 1 - x) * 2.4, Math.Min(y, 1 - y)); Rgb c = Mul(Mix(C("#8f3f2e"), C("#a85a3e"), Noise.Dot(i % 4, j, 19)), 0.8 + 0.35 * Noise.Cloud(u, v, 16, 3, 20)); return Grime(Mix(C("#a39a8a"), c, Step(0.05, 0.11, edge)), u, v, 21, 0.2); });
		Add("steel", 0.8, 0.35, (u, v) => { double a = u * 2, b = v * 2, x = Fr(a), y = Fr(b), edge = Math.Min(Math.Min(x, 1 - x), Math.Min(y, 1 - y)), line = Noise.At(u * 3, v * 200, 200, 22), rx = Math.Min(Math.Abs(x - 0.06), Math.Abs(x - 0.94)), ry = Math.Min(Math.Abs(y - 0.06), Math.Abs(y - 0.94)); Rgb c = Mul(C("#7f868a"), 0.8 + 0.14 * line + 0.2 * (Noise.Cloud(u, v, 5, 4, 24) - 0.5)); if (rx * rx + ry * ry < 0.0005) c = Mul(c, 1.25); return Grime(Mul(c, 0.5 + 0.5 * Step(0.004, 0.016, edge)), u, v, 25, 0.35); });
		Add("tar", 1.6, 0, (u, v) => Mul(C("#3c3c3e"), 0.75 + 0.35 * Noise.Cloud(u, v, 6, 5, 26) + 0.2 * (Noise.At(u * 256, v * 256, 256, 27) - 0.5)));
		int n0 = 512;
		foreach (KeyValuePair<string, Kind> k in All)
		{
			Pixels p = k.Value.Picture = new Pixels(n0, n0); double sum = 0;
			for (int y = 0; y < n0; ++y) for (int x = 0; x < n0; ++x)
			{
				Rgb c = new Rgb(0, 0, 0); for (int s = 0; s < 4; ++s) { Rgb d = k.Value.At((x + 0.25 + 0.5 * (s & 1)) / n0, 1 - (y + 0.25 + 0.5 * (s >> 1)) / n0); c.R += d.R / 4; c.G += d.G / 4; c.B += d.B / 4; }
				p.Set(x, y, c); sum += c.Lum;
			}
			k.Value.Bright = sum / (n0 * n0);
		}
	}
}

// The one sheet with all pictures, and plain colours in the space below them
public static class Sheet
{
	public class Pic { public int X, Y, W, H; }
	public const int Size = 2048, Cell = 48;
	public static Pixels Picture; static readonly Dictionary<string, Pic> pics = new Dictionary<string, Pic>(), swatches = new Dictionary<string, Pic>();
	public static void Begin(string dir) { Picture = Pixels.Load(dir + "/sheet.ppm"); foreach (string l in File.ReadAllLines(dir + "/sheet.txt")) { string[] w = l.Split(' '); pics[w[0]] = new Pic { X = int.Parse(w[1]), Y = int.Parse(w[2]), W = int.Parse(w[3]), H = int.Parse(w[4]) }; } }
	public static Pic Find(string name) { Pic p; if (!pics.TryGetValue(name, out p)) throw new Exception("no picture called " + name); return p; }
	public static int Swatches { get { return swatches.Count; } }
	public static Pic Swatch(string look)
	{
		Pic p; if (swatches.TryGetValue(look, out p)) return p;
		int n = swatches.Count, row = Size / Cell; p = new Pic { X = n % row * Cell, Y = 1808 + n / row * Cell, W = Cell, H = Cell }; if (p.Y + Cell > Size) throw new Exception("too many colours");
		Rgb c = Rgb.Hex(look.Substring(6)); bool isMetal = look.StartsWith("metal:");
		for (int y = 0; y < Cell; ++y) for (int x = 0; x < Cell; ++x) { double g = isMetal ? 0.86 + 0.2 * Noise.At(x * 0.12, y * 1.4, 1000, 31 + n) + 0.12 * (Noise.Cloud(x / 48.0, y / 48.0, 3, 3, n) - 0.5) : 0.94 + 0.08 * Noise.Dot(x, y, 30 + n) + 0.08 * (Noise.Cloud(x / 48.0, y / 48.0, 4, 3, n) - 0.5); Picture.Set(p.X + x, p.Y + y, new Rgb(c.R * g, c.G * g, c.B * g)); }
		swatches[look] = p; return p;
	}
}
