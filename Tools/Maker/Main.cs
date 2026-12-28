using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

public static class Maker
{
	static Rgb Of(string hex, double k) { Rgb c = Rgb.Hex(hex); return new Rgb(c.R * k, c.G * k, c.B * k); }
	static Rgb Day(string room, int layer) { Room r = Building.R(room); return layer == 0 ? r.Day : new Rgb(r.Accent.R * 0.4, r.Accent.G * 0.4, r.Accent.B * 0.4); }
	static Rgb Night(string room, int layer) { Room r = Building.R(room); return layer == 0 ? r.Night : r.Accent; }
	static Rgb Glow(string g, bool isDay)
	{
		if (g.StartsWith("lamp_")) return isDay || g == "lamp_office" ? new Rgb(1, 0.96, 0.85) : new Rgb(0.1, 0.12, 0.17);
		switch (g) { case "exit": case "marquee": case "juke": case "vend": case "timeclock": return new Rgb(1, 1, 1); case "monitor": return new Rgb(0.2, 0.3, 0.35); case "neon": return Of("#ff5ad6", 1); case "foot": case "flame": case "lantern": return Of("#ffd08a", 1); case "beacon": case "rec": return Of("#ff3018", 1); case "spot1": return Of("#ff6a6a", isDay ? 1 : 0.2); case "spot2": return Of("#fff0b0", isDay ? 1 : 0.2); case "spot3": return Of("#7aa8ff", isDay ? 1 : 0.2); case "door_west": case "door_east": return new Rgb(1, 0.97, 0.85); case "oven": case "heater": return Of("#ff9a3a", 0.9); case "off": return new Rgb(0.05, 0.05, 0.05); case "till": case "micro": case "battery": return Of("#5dff8a", 0.8); case "hood": case "fridge": return new Rgb(0.9, 0.95, 1); case "lens": case "microdoor": return new Rgb(0.03, 0.04, 0.05); }
		return new Rgb(0.8, 0.8, 0.8);
	}

	// the costumes on a kerbal, to look at
	static int Fitting(string pictures, string shots)
	{
		Paint.Begin(); Sheet.Begin(pictures); Building.Plan(); Building.Costumes(); Node all = new Node { Name = "row" }; string[] who = { "jebby", "bon", "chica", "crash", "golden" }, skin = { "paint:#7f9a42", "paint:#8f8cc9", "paint:#dcc63a", "paint:#b8522f", "metal:#c99a34" }, suit = { "paint:#c4702a", "paint:#5e5a9c", "paint:#c9a820", "paint:#7a2f1c", "metal:#a37a28" };
		for (int i = 0; i < 5; ++i) { Node k = all.Add(who[i], new Place(new V3((i - 2) * 0.62, 0, 0), Q4.One)); foreach (Node n in Building.Jebs.Kids) if (n.Name == who[i]) foreach (Node b in n.Kids) { b.Up = k; k.Kids.Add(b); } Building.Dummy(k, pictures + "/kerbal.txt", skin[i], suit[i]); }
		Node floor = all.Add("floor", Place.Origin); Make.Now = floor; Make.Here = Place.Origin; Make.Face(new V3(-3, 0, -2), new V3(1, 0, 0), new V3(0, 0, 1), 6, 4, "wood"); Building.Rooms.Clear(); Building.Rooms.Add(new Room { Name = "x", Day = new Rgb(1, 1, 1) }); Bake.Texels = 60; Bake.Lamps.Clear(); Bake.Lamps.Add(new Bake.Lamp { At = new V3(-1.2, 2.4, 2.2), U = new V3(0.5, 0, 0), V = new V3(0, 0, 0.5), Power = 5.5, IsBulb = true }); Bake.Lamps.Add(new Bake.Lamp { At = new V3(2.4, 1.2, 1.6), U = new V3(0.5, 0, 0), V = new V3(0, 0.5, 0), Power = 1.6, IsBulb = true });
		Bake.IsStudio = true; Bake.Run(all); Bake.Save(shots + "/x.bin"); Bake.Colour c = (r, l) => l == 0 ? new Rgb(1, 1, 1) : new Rgb(0, 0, 0); Func<string, Rgb> g = x => new Rgb(1, 1, 1); Bake.Photo(shots + "/jebs_front.ppm", all, new V3(0, 0.75, 2.9), new V3(0, 0.5, 0), 24, 1500, 560, c, g); Bake.Photo(shots + "/jebs_side.ppm", all, new V3(-2.6, 1.0, 2.6), new V3(-0.1, 0.45, 0), 24, 1500, 560, c, g); Bake.Photo(shots + "/jebs_back.ppm", all, new V3(1.2, 0.9, -2.9), new V3(0, 0.45, 0), 24, 1500, 560, c, g); return 0;
	}

	public static int Main(string[] a)
	{
		if (a.Contains("jebs")) return Fitting(a[0], a[1]);
		if (a.Contains("outside")) { Paint.Begin(); Sheet.Begin(a[0]); Building.Plan(); Bake.Texels = 8; Bake.IsStudio = true; Node o = Building.Outside_(), f = o.Add("floor", Place.Origin); Make.Now = f; Make.Here = Place.Origin; Make.Face(new V3(-20, -0.05, -20), new V3(1, 0, 0), new V3(0, 0, 1), 40, 40, "concrete"); f.IsLoose = false; Building.Rooms.Clear(); Building.Rooms.Add(new Room { Name = "x" }); Bake.Lamps.Clear(); Bake.Lamps.Add(new Bake.Lamp { At = new V3(-20, 30, 20), U = new V3(1, 0, 0), V = new V3(0, 0, 1), Power = 1400, IsBulb = true }); Bake.Run(o); Bake.Save(a[1] + "/x.bin"); Bake.Colour c = (r, l) => l == 0 ? new Rgb(0.8, 0.8, 0.8) : new Rgb(0, 0, 0); Func<string, Rgb> g = x => new Rgb(1, 1, 1); Bake.Photo(a[1] + "/outside1.ppm", o, new V3(-15, 3.2, 6), new V3(0, 1.1, 0.3), 44, 1100, 560, c, g); Bake.Photo(a[1] + "/outside2.ppm", o, new V3(-10, 1.0, 1.5), new V3(-6, 1.3, 0.5), 50, 1100, 560, c, g); Bake.Photo(a[1] + "/outside3.ppm", o, new V3(14, 6, -9), new V3(0, 0.9, 0), 44, 1100, 560, c, g); return 0; }
		string pictures = a[0], outDir = a[1], shots = a.Length > 2 ? a[2] : null; bool isQuick = a.Contains("quick"); DateTime began = DateTime.Now;
		Paint.Begin(); Sheet.Begin(pictures); Building.Plan(); Make.Root = Building.Root = new Node { Name = "diner" }; Building.Shells(); Building.Fill();
		Console.WriteLine(Building.Items.Count + " things to use, " + Building.Items.Count(i => i.Kind == "loose") + " of them loose; " + Sheet.Swatches + " colours; " + (DateTime.Now - began).TotalSeconds.ToString("0.0") + " s");
		foreach (IGrouping<string, Item> g in Building.Items.GroupBy(i => i.Kind).OrderByDescending(g => g.Count())) Console.Write(g.Key + " " + g.Count() + "  "); Console.WriteLine();
		Nav.Run(Building.Root, Building.Items); bool[] reach = Nav.Reach(Nav.Cell(-2.0, -4.3)); foreach (Stand s in Building.Stands) if (s.For != "gold" && !reach[Math.Max(0, Nav.Cell(s.X, s.Z))]) Console.WriteLine("NOT REACHED: " + s.Room + " " + s.For + " " + s.X + "," + s.Z);
		File.WriteAllText(outDir + "/nav.txt", Nav.Show(Building.Stands.Select(s => Nav.Cell(s.X, s.Z))));
		if (isQuick) { Bake.Texels = 26; Bake.Rays = 16; }
		int t = Array.IndexOf(a, "threads"); if (t > 0) Bake.Threads = int.Parse(a[t + 1]);
		Bake.Run(Building.Root); Directory.CreateDirectory(outDir + "/Data"); Bake.Save(outDir + "/Data/light.bin"); Console.WriteLine("baked, " + (DateTime.Now - began).TotalSeconds.ToString("0") + " s");
		if (shots != null && shots != "none")
		{
			Func<string, Rgb> day = g => Glow(g, true), night = g => Glow(g, false); List<string> want = a.SkipWhile(x => x != "views").Skip(1).ToList();
			Action<string, V3, V3, double, bool> shot = (n, e, l, f, isDay) => { if (want.Count == 0 || want.Any(w => n.StartsWith(w))) Bake.Photo(shots + "/" + n + (isDay ? "" : "_night") + ".ppm", Building.Root, e, l, f, 640, 400, isDay ? (Bake.Colour)Day : Night, isDay ? day : night); };
			if (want.Count == 0 || want.Contains("top")) Bake.Photo(shots + "/top.ppm", Building.Root, new V3(0, 15.5, -2.5), new V3(0, 0, -0.1), 42, 1400, 1250, Day, day);
			foreach (Eye e in Building.Eyes) { V3 at = e.At + (e.Look - e.At).Unit * 0.06; shot("cam" + e.Id, at, e.Look, 74, true); shot("cam" + e.Id, at, e.Look, 74, false); }
			shot("desk", new V3(0, 0.62, -4.25), new V3(0, 0.45, -3.1), 70, true); shot("desk", new V3(0, 0.62, -4.25), new V3(0, 0.45, -3.1), 70, false); shot("leftdoor", new V3(0.3, 0.6, -4.3), new V3(-1.5, 0.5, -4.1), 70, false); shot("back", new V3(0, 0.6, -3.9), new V3(0.3, 0.5, -5.5), 70, true); shot("walkin", new V3(-5.5, 0.55, 0.65), new V3(-3, 0.5, 0.9), 70, true); shot("walkdining", new V3(0, 0.55, -0.1), new V3(0, 0.6, 4), 70, true); shot("walkcove", new V3(-2.9, 0.5, 2.5), new V3(-5, 0.4, 2.6), 70, true); shot("walkkitchen", new V3(2.9, 0.5, -0.6), new V3(5, 0.4, -2), 70, true); shot("walkprizes", new V3(0, 0.5, -1.6), new V3(0, 0.5, -3.1), 70, true); shot("walkheads", new V3(-4.6, 0.5, 4.6), new V3(-5.3, 0.55, 5.45), 60, true);
			Console.WriteLine("pictures, " + (DateTime.Now - began).TotalSeconds.ToString("0") + " s");
		}
		if (!a.Contains("nomodel")) { Output.All(outDir); Console.WriteLine("models, " + (DateTime.Now - began).TotalSeconds.ToString("0") + " s"); }
		return 0;
	}
}
