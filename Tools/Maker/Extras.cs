using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

// What the five Jebs wear. Built around the game's own kerbal as it sits in its model: y up, z forward, feet at 0.
// The mod hangs each piece on the bone it's named after.
public static partial class Building
{
	public static Node Jebs; static Node who;
	static void On(string bone, Action what) { Node n = who.Add(bone, Place.Origin); Make.Now = n; Make.Here = new Place(new V3(0, 0, 0), Q4.Yaw(180)); what(); } // so x is to the left as you look at him, -z comes towards you
	static void Who(string name, Action what) { who = Jebs.Add(name, Place.Origin); what(); }
	const string Brown = "paint:#6d4a26", Fur = "paint:#8a6434", BonBlue = "paint:#7470b8", Inner = "paint:#c3b3de", ChicaY = "paint:#dcc232", Beak = "paint:#ef932a", CrashR = "paint:#a8432a", Gold = "metal:#c99a34", GoldDark = "metal:#7d5c1c";

	static void Joints(string metal) // they're machines: steel at the neck and wrists, a key in the back
	{
		On("bn_neck01", () => { Make.Lathe(new V3(0, 0.352, 0.05), Q4.One, 20, metal, new[] { 0.078, 0, 0.09, 0.008, 0.078, 0.016, 0.06, 0.02 }); for (int i = 0; i < 6; ++i) { double a = i * 1.047; Make.Rod(0.05 * Math.Sin(a), 0.33, 0.05 + 0.05 * Math.Cos(a), 0.045 * Math.Sin(a), 0.4, 0.05 + 0.045 * Math.Cos(a), 0.006, Dark, 6, false); } });
		On("bn_spD01", () => { Make.Rod(0, 0.27, 0.2, 0, 0.27, 0.26, 0.012, Brass, 10); foreach (int s in new[] { -1, 1 }) { Make.Lathe(new V3(s * 0.034, 0.27, 0.27), Q4.Axis(new V3(1, 0, 0), 90), 14, Brass, new[] { 0.017, -0.004, 0.034, -0.004, 0.034, -0.004, 0.034, 0.004, 0.034, 0.004, 0.017, 0.004, 0.017, 0.004, 0.017, -0.004 }); } });
	}
	static void TopHat(string black, string band, double tilt) { Make.Tilt(0.012, 0.775, 0.055, Q4.Euler(6, 0, tilt), () => { Make.Lathe(new V3(0, 0, 0), Q4.One, 26, black, new[] { 0, 0, 0.105, 0, 0.11, 0.005, 0.105, 0.01, 0.066, 0.012, 0.066, 0.012, 0.07, 0.115, 0.07, 0.115, 0.066, 0.12, 0, 0.12 }); Make.Lathe(new V3(0, 0, 0), Q4.One, 26, band, new[] { 0.0675, 0.013, 0.0685, 0.036 }); }); }
	static void BowTie(string c) { Make.Tilt(0, 0.33, -0.095, Q4.Axis(new V3(1, 0, 0), 18), () => { foreach (int s in new[] { -1, 1 }) Make.Cut(0, 0.018, c, c, 0, 0.008, s * 0.055, 0.03, s * 0.06, 0, s * 0.055, -0.03, 0, -0.008); Make.Ball(0, 0, -0.004, 0.013, 0.014, 0.014, c, 10, 8); }); }
	static void Ear(double x, double z, double r, string outer, string inner, int s) { Make.Tilt(x, 0.79, z, Q4.Euler(0, 0, -s * 26), () => { Make.Rod(0, -0.03, 0, 0, 0.02, 0, 0.012, Steel, 8, false); Make.Ball(0, 0.045, 0, r, r, r * 0.45, outer, 14, 10); Make.Ball(0, 0.045, -r * 0.2, r * 0.62, r * 0.62, r * 0.36, inner, 12, 8); }); }

	public static void Costumes()
	{
		Jebs = new Node { Name = "jebs", IsLoose = true, Layer = 16 }; Make.Dens = 1;
		Who("jebby", () => { Joints(Steel); On("bn_headPivot_b01", () => { TopHat(Black, Red, -5); foreach (int s in new[] { -1, 1 }) Ear(s * 0.125, 0.06, 0.042, Fur, Cream, s); }); On("bn_spc01", () => { BowTie(Black); for (int i = 0; i < 2; ++i) Make.Ball(0, 0.255 - i * 0.05, -0.115 - i * 0.006, 0.01, 0.01, 0.006, Black, 10, 6); }); Mic(); });
		Who("golden", () => { Joints(GoldDark); On("bn_headPivot_b01", () => { TopHat(GoldDark, Black, -9); foreach (int s in new[] { -1, 1 }) Ear(s * 0.125, 0.06, 0.042, Gold, GoldDark, s); }); On("bn_spc01", () => BowTie(GoldDark)); });
		Who("bon", () =>
		{
			Joints(Steel); On("bn_headPivot_b01", () => { foreach (int s in new[] { -1, 1 }) Make.Tilt(s * 0.062, 0.775, 0.06, Q4.Euler(-6, 0, -s * 9), () => { Make.Rod(0, -0.03, 0, 0, 0.03, 0, 0.012, Steel, 8, false); Make.Ball(0, 0.085, 0, 0.034, 0.072, 0.017, BonBlue, 14, 10); Make.Ball(0, 0.085, -0.008, 0.02, 0.055, 0.013, Inner, 12, 8); Make.Tilt(0, 0.15, 0, Q4.Euler(s > 0 ? 58 : 10, 0, 0), () => { Make.Ball(0, 0.05, 0, 0.03, 0.062, 0.015, BonBlue, 14, 10); Make.Ball(0, 0.05, -0.007, 0.017, 0.046, 0.011, Inner, 12, 8); }); }); });
			On("bn_spc01", () => BowTie(Red)); On("bn_spB01", Guitar);
		});
		Who("chica", () =>
		{
			Joints(Steel); On("bn_headPivot_b01", () => { for (int i = 0; i < 3; ++i) Make.Tilt(0, 0.79, 0.05 + 0.012 * i, Q4.Euler(-20 + 6 * i, 0, (i - 1) * 30), () => Make.Ball(0, 0.04, 0, 0.012, 0.045, 0.02, ChicaY, 10, 8)); });
			On("bn_upperJaw01", () => { Make.Ball(0, 0.487, -0.085, 0.072, 0.019, 0.066, Beak, 18, 10, Q4.Axis(new V3(1, 0, 0), -8)); foreach (int s in new[] { -1, 1 }) Make.Ball(s * 0.018, 0.503, -0.125, 0.005, 0.003, 0.007, Brown, 6, 5); });
			On("bn_lowerJaw01", () => Make.Ball(0, 0.452, -0.078, 0.062, 0.015, 0.056, "paint:#d07a18", 18, 10, Q4.Axis(new V3(1, 0, 0), 12)));
			On("bn_spc01", () => { int nu = 12, nv = 8; Make.Sheet_(nu, nv, 0.2, 0.16, "pic:bib", (u, v) => { double a = (u - 0.5) * 1.75, r = 0.148 + 0.012 * (1 - v) + (v > 0.85 ? -0.025 * (v - 0.85) / 0.15 : 0), y = 0.19 + 0.15 * v + 0.02 * Math.Abs(u - 0.5); return new V3(r * Math.Sin(a), y, 0.045 - r * Math.Cos(a) * 1.08); }, true); });
			On("bn_l_wrist01", () => { V3 h = new V3(0.148, 0.276, -0.023); Make.At(h.x + 0.02, h.y + 0.055, h.z - 0.065, 0, () => { Make.Drum(0, -0.006, 0, 0.055, 0.005, Chrome, 20); Make.Lathe(new V3(0, 0, 0), Q4.One, 14, Pink, new[] { 0, 0, 0.026, 0, 0.038, 0.042 }); Make.Ball(0, 0.054, 0, 0.043, 0.031, 0.043, ChicaY, 14, 8); Make.Rod(0, 0.072, 0, 0, 0.115, 0, 0.005, Red, 6); foreach (int s in new[] { -1, 1 }) { Make.Ball(s * 0.015, 0.06, -0.037, 0.013, 0.013, 0.009, White, 10, 8); Make.Ball(s * 0.015, 0.06, -0.0455, 0.004, 0.004, 0.002, Black, 6, 5); } }); });
		});
		Who("crash", () =>
		{
			Joints("metal:#7a6a58"); On("bn_headPivot_b01", () =>
			{
				Make.Tilt(-0.078, 0.573, -0.098, Q4.Euler(-6, 14, 0), () => { Make.Ball(0, 0, 0, 0.058, 0.06, 0.02, Black, 18, 10); }); // the patch
				Make.Pipe(0.005, Black, 6, -0.12, 0.605, -0.085, -0.155, 0.635, 0.02, -0.13, 0.68, 0.14, 0, 0.71, 0.19, 0.11, 0.72, 0.12, 0.13, 0.70, 0.02, 0.07, 0.69, -0.055, -0.045, 0.62, -0.1);
				Make.Tilt(0, 0.765, 0.05, Q4.Euler(5, 0, 6), () => { string c = P("2c1a14"); Make.Ball(0, 0.035, 0.005, 0.095, 0.075, 0.095, c, 20, 10); double[] ang = { 90, 210, 330 }; Make.Lathe(new V3(0, 0, 0), Q4.One, 30, c, new[] { 0.09, 0.0, 0.15, 0.012, 0.155, 0.02, 0.09, 0.03 }); foreach (double a in ang) Make.Tilt(0, 0.01, 0, Q4.Yaw(a + 30), () => Make.Sheet_(14, 3, 0.26, 0.09, c, (u, v) => { double t = (u - 0.5) * 2; return new V3(t * 0.15, 0.008 + v * 0.085 * (1 - 0.35 * t * t), -0.105 - 0.03 * (1 - t * t) + v * 0.02); }, true)); Make.Tilt(0, 0.05, -0.139, Q4.Euler(-8, 0, 0), () => { Make.Ball(0, 0.008, 0, 0.018, 0.016, 0.006, White, 12, 8); Make.Box(-0.009, -0.013, -0.005, 0.009, -0.002, 0.004, White); foreach (int s in new[] { -1, 1 }) Make.Ball(s * 0.0065, 0.008, -0.006, 0.0045, 0.005, 0.002, Black, 8, 6); }); });
			});
			On("bn_r_wrist01", () => { V3 h = new V3(-0.203, 0.266, -0.038); Make.Tilt(h.x, h.y, h.z, Q4.UpTo(new V3(-0.35, -0.1, -1)), () => { Make.Lathe(new V3(0, 0, 0), Q4.One, 16, "metal:#7a6a58", new[] { 0.03, -0.01, 0.05, 0.02, 0.05, 0.05, 0.05, 0.05, 0, 0.055 }); Make.Pipe(0.0085, Chrome, 8, 0, 0.05, 0, 0, 0.1, 0, 0.012, 0.135, 0, 0.042, 0.155, 0, 0.075, 0.142, 0, 0.088, 0.11, 0, 0.08, 0.085, 0); }); });
			On("bn_spc01", () => { Make.Lathe(new V3(0, 0.33, 0.05), Q4.One, 18, "velvet", new[] { 0.07, 0.03, 0.1, 0.012, 0.105, -0.006, 0.085, -0.02 }); });
		});
	}
	static void Mic() { On("bn_r_wrist01", () => { V3 h = new V3(-0.203, 0.266, -0.038); Make.Tilt(h.x - 0.012, h.y - 0.01, h.z - 0.07, Q4.UpTo(new V3(0.25, 1, -0.35)), () => { Make.Rod(0, -0.04, 0, 0, 0.055, 0, 0.012, Black, 12); Make.Ball(0, 0.075, 0, 0.026, 0.028, 0.026, Chrome, 14, 10); Make.Lathe(new V3(0, 0.055, 0), Q4.One, 14, Dark, new[] { 0.018, 0, 0.024, 0.006, 0.018, 0.012 }); }); }); }
	static void Guitar()
	{
		Make.Tilt(0.0, 0.225, -0.2, Q4.Euler(4, 0, 28), () =>
		{
			double[] body = { -0.05, -0.05, 0.0, -0.062, 0.05, -0.05, 0.085, -0.075, 0.13, -0.06, 0.12, -0.02, 0.14, 0.03, 0.11, 0.07, 0.06, 0.05, 0.03, 0.045, -0.02, 0.055, -0.035, 0.02, -0.06, 0.0 }; double[] flip = new double[body.Length]; for (int i = 0; i < body.Length; i += 2) { flip[i] = -body[i]; flip[i + 1] = body[i + 1]; }
			Make.Cut(0, 0.026, Red, Black, flip); Make.Cut(-0.0135, 0.002, White, null, -0.1, -0.03, -0.02, -0.035, -0.02, 0.03, -0.08, 0.03); foreach (double x in new[] { -0.045, -0.075 }) Make.Box(x - 0.007, -0.018, -0.019, x + 0.007, 0.018, -0.0145, Black, "Z");
			Make.Box(0.0, -0.011, -0.02, 0.27, 0.011, -0.008, P("c99a5a")); for (int i = 0; i < 11; ++i) Make.Box(0.03 + i * 0.021, -0.011, -0.0212, 0.032 + i * 0.021, 0.011, -0.02, Chrome, "Z"); Make.Cut(-0.013, 0.012, Black, Black, 0.265, -0.014, 0.33, -0.022, 0.335, 0.012, 0.27, 0.017); for (int i = 0; i < 4; ++i) Make.Pipe(0.0007, Chrome, 3, -0.09, -0.007 + i * 0.0047, -0.0215, 0.28, -0.007 + i * 0.0047, -0.0215); for (int i = 0; i < 4; ++i) Make.Ball(0.28 + i * 0.014, i % 2 == 0 ? 0.022 : -0.026, -0.013, 0.005, 0.007, 0.005, Chrome, 6, 5);
		});
	}
	// the kerbal himself, for trying the clothes on
	public static void Dummy(Node to, string path, string skin, string suit)
	{
		using (StreamReader r = new StreamReader(path)) while (!r.EndOfStream)
		{
			string[] h = r.ReadLine().Split(' '); int n = int.Parse(h[2]); string look = h[1].StartsWith("eyeball") ? White : h[1].StartsWith("pupil") ? Black : h[1].StartsWith("upTeeth") ? Cream : h[1] == "tongue" ? Red : h[1] == "body01" ? suit : skin; Node k = to.Add("dummy_" + h[1], Place.Origin); Sheet.Pic p = Sheet.Swatch(look); Surf s = new Surf { Look = "sheet", W = 1, H = 1 };
			for (int i = 0; i < n; ++i) { double[] v = Array.ConvertAll(r.ReadLine().Split(' '), q => double.Parse(q, CultureInfo.InvariantCulture)); s.Verts.Add(new Vert { P = new V3(v[0], v[1], v[2]), N = new V3(v[3], v[4], v[5]).Unit, U = (p.X + 24.0) / Sheet.Size, V = 1 - (p.Y + 24.0) / Sheet.Size }); } s.Tris.AddRange(Array.ConvertAll(r.ReadLine().Trim().Split(' '), int.Parse)); if (h[1] != "helmet" && h[1] != "visor") k.Surfs.Add(s);
		}
	}

	// ---- the outside, with a real door to walk up to
	public static Node Outside_()
	{
		Node o = new Node { Name = "outside", Layer = 0, IsLoose = true }; Make.Now = o; Make.Here = Place.Origin; double x = 6.16, z = 5.66, h = 2.05; V3 Y = new V3(0, 1, 0);
		Func<bool, double, List<double[]>> holes = (alongX, line) => { List<double[]> l = new List<double[]>(); foreach (Opening w in Openings) if (w.AlongX == alongX && Math.Abs(w.Line - line) < 0.01) l.Add(new[] { w.Mid - w.Wide / 2, w.Low, w.Mid + w.Wide / 2, w.High }); return l; };
		Action<V3, V3, double, List<double[]>, string> wall = (corner, right, w, gaps, look) => { List<double[]> low = new List<double[]>(), up = new List<double[]>(); foreach (double[] g in gaps) { low.Add(new[] { g[0], g[1], g[2], g[3] }); up.Add(new[] { g[0], g[1] - 0.4, g[2], g[3] - 0.4 }); } Make.Face(corner, right, Y, w, 0.4, "plaster", low); Make.Face(corner + Y * 0.4, right, Y, w, h - 0.4, look, up); };
		wall(new V3(-x, 0, -z), new V3(1, 0, 0), 2 * x, new List<double[]>(), "brick"); wall(new V3(x, 0, z), new V3(-1, 0, 0), 2 * x, new List<double[]>(), "brick"); // south, north
		List<double[]> we = new List<double[]>(), ea = new List<double[]>(); foreach (double[] g in holes(false, -6)) we.Add(new[] { z - g[2], g[1], z - g[0], g[3] }); foreach (double[] g in holes(false, 6)) ea.Add(new[] { g[0] + z, g[1], g[2] + z, g[3] }); wall(new V3(-x, 0, z), new V3(0, 0, -1), 2 * z, we, "brick"); wall(new V3(x, 0, -z), new V3(0, 0, 1), 2 * z, ea, "brick");
		Make.Box(-x - 0.1, -0.3, -z - 0.1, x + 0.1, 0.0, z + 0.1, "concrete", "y"); Make.Box(-x - 0.06, h - 0.04, -z - 0.06, x + 0.06, h + 0.12, -z + 0.06, "steel"); Make.Box(-x - 0.06, h - 0.04, z - 0.06, x + 0.06, h + 0.12, z + 0.06, "steel"); Make.Box(-x - 0.06, h - 0.04, -z, -x + 0.06, h + 0.12, z, "steel", "zZ"); Make.Box(x - 0.06, h - 0.04, -z, x + 0.06, h + 0.12, z, "steel", "zZ"); Make.Face(new V3(-x, h, -z), new V3(1, 0, 0), new V3(0, 0, 1), 2 * x, 2 * z, "tar");
		Make.Box(-x - 0.012, 0.36, -z - 0.012, x + 0.012, 0.42, -z, Red, "Z"); Make.Box(-x - 0.012, 0.36, z, x + 0.012, 0.42, z + 0.012, Red, "z"); Make.Box(x, 0.36, -z, x + 0.012, 0.42, z, Red, "x"); foreach (double[] s in new[] { new[] { -z, 0.2 }, new[] { 1.1, z } }) Make.Box(-x - 0.012, 0.36, s[0], -x, 0.42, s[1], Red, "X");
		foreach (Opening w in Openings) if (!w.AlongX && Math.Abs(Math.Abs(w.Line) - 6) < 0.01) { int s = Math.Sign(w.Line); if (!w.IsWindow) continue; Make.At(s * x, 0, w.Mid, s > 0 ? 270 : 90, () => { double a = w.Wide / 2; Make.Face(new V3(-a, w.Low, 0.05), new V3(1, 0, 0), Y, w.Wide, w.High - w.Low, "metal:#24333c"); foreach (int q in new[] { -1, 1 }) Make.Box(q * a - 0.03, w.Low - 0.03, -0.025, q * a + 0.03, w.High + 0.03, 0.06, White); Make.Box(-a, w.High - 0.01, -0.025, a, w.High + 0.03, 0.06, White); Make.Box(-a - 0.05, w.Low - 0.04, -0.05, a + 0.05, w.Low, 0.06, White); Make.Box(-0.012, w.Low, -0.005, 0.012, w.High, 0.05, White); }); }
		// the entrance
		Make.At(-x, 0, 0.65, 90, () =>
		{
			Make.Box(-0.394, 0.0, 0.03, 0.394, 1.15, 0.07, Red, "Z"); Make.Box(-0.28, 0.5, 0.02, 0.28, 1.04, 0.03, Brass, "Z"); Make.Face(new V3(-0.26, 0.52, 0.0195), new V3(1, 0, 0), Y, 0.52, 0.5, "metal:#2f4048"); Make.Rod(-0.28, 0.42, -0.02, 0.28, 0.42, -0.02, 0.013, Brass, 10); foreach (int s in new[] { -1, 1 }) { Make.Rod(s * 0.25, 0.42, -0.02, s * 0.25, 0.42, 0.03, 0.007, Brass, 8, false); Make.Box(s * 0.44 - 0.045, 0, -0.03, s * 0.44 + 0.045, 1.22, 0.06, White); } Make.Box(-0.485, 1.16, -0.03, 0.485, 1.25, 0.06, White); Make.Face(new V3(-0.2, 0.88, 0.0185), new V3(1, 0, 0), Y, 0.4, 0.1, "pic:sign_open"); Make.Face(new V3(-0.1, 0.66, 0.0185), new V3(1, 0, 0), Y, 0.2, 0.15, "pic:sign_help");
			Make.Box(-0.9, 1.34, -0.75, 0.9, 1.40, 0, "velvet", "Z"); for (int i = 0; i < 10; ++i) Make.Box(-0.9 + i * 0.18, 1.24, -0.755, -0.72 + i * 0.18, 1.40, -0.745, i % 2 == 0 ? Red : White); foreach (int s in new[] { -1, 1 }) { Make.Rod(s * 0.84, 0, -0.7, s * 0.84, 1.34, -0.7, 0.022, Brass, 12, false); Make.Ball(s * 0.72, 1.1, -0.06, 0.05, 0.05, 0.05, "glow:porch", 12, 8); } Make.Box(-0.8, -0.3, -0.8, 0.8, 0.0, -0.1, "concrete", "Zy"); Make.Tilt(0, 0, -0.8, Q4.Axis(new V3(1, 0, 0), -13.5), () => Make.Box(-0.6, -0.12, -0.6, 0.6, 0.0, 0.03, "concrete", "Zy"));
			// the sign on the roof
			Make.Face(new V3(-2.1, 2.2, -0.16), new V3(1, 0, 0), Y, 4.2, 1.4, "glow:sign@sign_main"); Make.Box(-2.12, 2.18, -0.158, 2.12, 3.62, -0.06, Dark, "z"); foreach (int s in new[] { -1, 1 }) { Make.Rod(s * 1.6, 2.05, 0.0, s * 1.6, 3.3, -0.05, 0.04, Steel, 8); Make.Rod(s * 1.6, 2.05, 0.8, s * 1.6, 3.2, -0.04, 0.03, Steel, 8); }
		});
		// on the roof
		Make.At(2.5, 2.05, -2.5, 20, () => { Make.Box(-0.6, 0, -0.45, 0.6, 0.6, 0.45, Steel, "y", 0.02); Make.Lathe(new V3(0, 0.6, 0), Q4.One, 24, Dark, new[] { 0.34, 0, 0.34, 0.05, 0.3, 0.05, 0.28, 0.02 }); for (int i = 0; i < 8; ++i) Make.Box(-0.5, 0.08 + i * 0.06, -0.455, 0.5, 0.1 + i * 0.06, -0.45, Dark, "Z"); }); Make.Rod(4.6, 2.05, -1.9, 4.6, 2.75, -1.9, 0.09, Steel, 14); Make.Lathe(new V3(4.6, 2.75, -1.9), Q4.One, 14, Steel, new[] { 0.14, 0, 0.14, 0.04, 0.02, 0.14 }); Make.Rod(-4.3, 2.05, -4.0, -4.3, 2.9, -4.0, 0.07, Dark, 12);
		Make.At(-1.5, 2.05, 3.0, 200, () => { Make.Rod(0, 0, 0, 0, 0.6, 0, 0.03, Steel, 8); Make.Tilt(0, 0.7, 0, Q4.Axis(new V3(1, 0, 0), -50), () => { Make.Lathe(new V3(0, 0, 0), Q4.One, 24, White, new[] { 0, 0, 0.25, 0.05, 0.45, 0.17 }); Make.Lathe(new V3(0, 0, 0), Q4.One, 24, White, new[] { 0, 0.01, 0.25, 0.06, 0.45, 0.18 }, null, true); Make.Rod(0, 0, 0, 0, 0.35, 0, 0.012, Steel, 6); Make.Ball(0, 0.36, 0, 0.04, 0.03, 0.04, Dark, 8, 6); }); });
		KspRoof(); for (int i = 0; i < 2; ++i) Make.At(-6.45, 0, i == 0 ? -0.75 : 2.05, 0, () => { Make.Lathe(new V3(0, 0, 0), Q4.One, 16, P("8a4a30"), new[] { 0, 0, 0.14, 0, 0.19, 0.28, 0.17, 0.28, 0.15, 0.22, 0, 0.22 }); for (int k = 0; k < 14; ++k) { int q = k; Make.Tilt(0, 0.2, 0, Q4.Yaw(k * 137.5) * Q4.Axis(new V3(1, 0, 0), -(12 + 5 * (q % 6))), () => Make.Ball(0, 0.18, 0, 0.03, 0.2, 0.012, Green, 8, 6)); } });
		// solid
		// it stands 12 cm above the ground; what you see goes deeper, for slopes
		o.Blocks.Add(new Block { At = new Place(new V3(0, h / 2 - 0.06, 0), Q4.One), Size = new V3(2 * x, h + 0.12, 2 * z), Kind = "brick" }); o.Blocks.Add(new Block { At = new Place(new V3(-x - 0.42, -0.06, 0.65), Q4.One), Size = new V3(0.84, 0.12, 1.6), Kind = "concrete" });
		Q4 slope = Q4.Axis(new V3(0, 0, 1), 13.5); o.Blocks.Add(new Block { At = new Place(new V3(-x - 0.8, 0, 0.65) + slope * new V3(-0.28, -0.02, 0), slope), Size = new V3(0.6, 0.04, 1.2), Kind = "ramp" });
		foreach (double s in new[] { -0.84, 0.84 }) o.Blocks.Add(new Block { At = new Place(new V3(-x - 0.7, 0.67, 0.65 + s), Q4.One), Size = new V3(0.05, 1.34, 0.05), Kind = "metal" });
		Node air = o.Add("Airlock", new Place(new V3(-x - 0.28, 0.55, 0.65), Q4.Yaw(90))); air.Layer = 21; air.Blocks.Add(new Block { At = Place.Origin, Size = new V3(0.9, 1.1, 0.5), Kind = "trigger" }); return o;
	}
	static void KspRoof() { Make.At(3.6, 2.05, 3.4, 0, () => { Make.Lathe(new V3(0, 0, 0), Q4.One, 26, White, new[] { 0.62, 0, 0.62, 0.05, 0.34, 0.95, 0.34, 0.95, 0.3, 1.05, 0, 1.08 }); Make.Lathe(new V3(0, 0, 0), Q4.One, 26, Orange, new[] { 0.605, 0.12, 0.555, 0.28 }); Make.Tilt(0, 0.52, -0.475, Q4.Axis(new V3(1, 0, 0), 17), () => { Make.Rod(0, 0, 0.03, 0, 0, -0.03, 0.15, Dark, 20); Make.Disc(new V3(0, 0, -0.031), new V3(0, 0, -1), 0.125, "pic:face_jeb", 20); }); }); } // a capsule with somebody looking out
}
