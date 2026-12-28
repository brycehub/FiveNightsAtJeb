using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

// Models, textures and the list of what's where, for the mod to read
public static class Output
{
	static string F(double v) { return Building.F(v); }
	static string V(V3 v) { return F(v.x) + "," + F(v.y) + "," + F(v.z); }
	static string C(Rgb c) { return F(c.R) + "," + F(c.G) + "," + F(c.B); }
	public static void All(string dir)
	{
		StringBuilder t = new StringBuilder(); Action<string, IEnumerable<string>> node = (name, lines) => { t.Append(name + "\n{\n"); foreach (string l in lines) t.Append("\t" + l + "\n"); t.Append("}\n"); };
		foreach (Room r in Building.Rooms) node("ROOM", new[] { "name = " + r.Name, "label = " + r.Label, "box = " + F(r.X0) + "," + F(r.X1) + "," + F(r.Z0) + "," + F(r.Z1), "high = " + F(r.H), "floor = " + F(r.FloorY), "day = " + C(r.Day), "night = " + C(r.Night), "accent = " + C(r.Accent) });
		foreach (Eye e in Building.Eyes) node("CAMERA", new[] { "id = " + e.Id, "label = " + e.Label, "room = " + e.Room, "at = " + V(e.At), "look = " + V(e.Look), "swing = " + F(e.Swing) });
		foreach (Stand s in Building.Stands) node("STAND", new[] { "room = " + s.Room, "for = " + s.For, "at = " + F(s.X) + "," + F(s.Z), "yaw = " + F(s.Yaw), "pose = " + s.Pose });
		foreach (Opening o in Building.Openings) node("OPENING", new[] { "alongX = " + o.AlongX, "at = " + F(o.AlongX ? o.Mid : o.Line) + "," + F(o.AlongX ? o.Line : o.Mid), "wide = " + F(o.Wide), "low = " + F(o.Low), "high = " + F(o.High), "window = " + o.IsWindow });
		foreach (Item i in Building.Items) node("THING", new[] { "node = " + i.Node.Name, "kind = " + i.Kind, "label = " + i.Label, "room = " + i.Node.Room }.Concat(i.More));
		List<string> map = new List<string> { "step = " + F(Nav.Step), "wide = " + Nav.W, "deep = " + Nav.H, "corner = " + F(Building.West) + "," + F(Building.South) }; for (int j = 0; j < Nav.H; ++j) map.Add("row = " + new string(Nav.Map, j * Nav.W, Nav.W)); node("FLOOR", map);
		// light in the open, on a grid
		double step = 0.4; int nx = (int)Math.Round((Building.East - Building.West) / step) + 1, nz = (int)Math.Round((Building.North - Building.South) / step) + 1; double[] heights = { 0.2, 0.75 }; double[][] all = new double[nx * nz * heights.Length][]; Bake.Share(all.Length, (k, rnd) => { int h = k % heights.Length, c = k / heights.Length; V3 p = new V3(Building.West + (c % nx) * step, heights[h], Building.South + c / nx * step); Room r = Building.Rooms.OrderBy(q => Math.Max(0, Math.Max(q.X0 - p.x, p.x - q.X1)) + Math.Max(0, Math.Max(q.Z0 - p.z, p.z - q.Z1))).First(); p = new V3(Make.Clamp(p.x, r.X0 + 0.12, r.X1 - 0.12), Math.Min(r.H - 0.1, p.y + r.FloorY), Make.Clamp(p.z, r.Z0 + 0.12, r.Z1 - 0.12)); all[k] = Bake.Probe(p, rnd, 500); });
		using (BinaryWriter b = new BinaryWriter(File.Create(dir + "/Data/air.bin"))) { b.Write(nx); b.Write(nz); b.Write(heights.Length); b.Write((float)step); b.Write((float)Building.West); b.Write((float)Building.South); foreach (double h in heights) b.Write((float)h); foreach (double[] p in all) foreach (double v in p) b.Write((float)v); }
		node("LIGHT", new[] { "size = " + Bake.Size, "range = " + F(Bake.Range), "texels = " + F(Bake.Texels) }); node("SEATS", Building.Seats.Select((s, i) => "seat = " + V(s.P)));
		File.WriteAllText(dir + "/Data/building.txt", t.ToString());

		// KSP turns cabins around, so the whole building sits in a node that turns it back
		for (int i = 0; i < Building.Seats.Count; ++i) Building.Root.Add("Seat_" + (i + 1), Building.Seats[i]);
		Node cabin = new Node { Name = "cabin" }; Building.Root.At = new Place(new V3(0, 0, 0), new Q4(0, Math.Sqrt(0.5), -Math.Sqrt(0.5), 0)); Building.Root.Up = cabin; cabin.Kids.Add(Building.Root); Node was = Building.Root; Mu m = Mu.Save(dir + "/diner-inside.mu", cabin, true); Console.WriteLine("inside: " + m.Corners + " corners, " + m.Triangles + " triangles"); Building.Root.Up = null; Building.Root.At = Place.Origin;
		Mu shell = Mu.Save(dir + "/diner.mu", Building.Outside_(), false); Console.WriteLine("outside: " + shell.Triangles + " triangles"); Building.Costumes(); Mu clothes = Mu.Save(dir + "/jebs.mu", Building.Jebs, false); Console.WriteLine("costumes: " + clothes.Triangles + " triangles");
		foreach (KeyValuePair<string, Paint.Kind> k in Paint.All) k.Value.Picture.Save(dir + "/" + k.Key + ".ppm"); Sheet.Picture.Save(dir + "/sheet.ppm"); File.WriteAllText(dir + "/props.txt", string.Join("\n", Building.Props.ToArray()) + "\n");
	}
}
