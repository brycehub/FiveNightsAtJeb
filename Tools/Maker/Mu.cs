using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

// Writes KSP's model files
public class Mu
{
	readonly BinaryWriter b; readonly List<string> materials = new List<string>(), textures = new List<string>(); readonly string folder;
	public int Corners, Triangles;
	Mu(Stream s, string f) { b = new BinaryWriter(s, Encoding.UTF8); folder = f; }
	void V(V3 v) { b.Write((float)v.x); b.Write((float)v.y); b.Write((float)v.z); }
	void Q(Q4 q) { b.Write((float)q.x); b.Write((float)q.y); b.Write((float)q.z); b.Write((float)q.w); }

	// lit: the looks get the cabin shader with a light map; otherwise the ordinary one for loose things and the outside
	public static Mu Save(string path, Node root, bool isBaked)
	{
		using (FileStream f = File.Create(path))
		{
			Mu m = new Mu(f, ""); m.b.Write(76543); m.b.Write(4); m.b.Write(Path.GetFileNameWithoutExtension(path));
			m.Write(root, isBaked, true); return m;
		}
	}
	void Write(Node n, bool isBaked, bool isRoot)
	{
		b.Write(n.Name); V(n.At.P); Q(n.At.R); V(new V3(1, 1, 1)); b.Write(24); b.Write(n.Tag()); b.Write(n.Layer);
		foreach (Block k in n.Blocks.Where(k => k.At.P.Len < 1e-9 && k.At.R.w > 0.999999)) { b.Write(28); b.Write((byte)(k.Kind.StartsWith("trigger") ? 1 : 0)); V(k.Size); V(new V3(0, 0, 0)); }
		List<List<Surf>> parts = Split(n.Surfs);
		if (parts.Count > 0) Mesh(parts[0], n, isBaked);
		for (int i = 1; i < parts.Count; ++i) { b.Write(0); b.Write(n.Name + "+" + i); V(new V3(0, 0, 0)); Q(Q4.One); V(new V3(1, 1, 1)); b.Write(24); b.Write("Untagged"); b.Write(n.Layer); Mesh(parts[i], n, isBaked); b.Write(1); }
		int c = 0;
		foreach (Block k in n.Blocks.Where(k => !(k.At.P.Len < 1e-9 && k.At.R.w > 0.999999))) { b.Write(0); b.Write("solid_" + k.Kind + "_" + c++); V(k.At.P); Q(k.At.R); V(new V3(1, 1, 1)); b.Write(24); b.Write(k.Kind.StartsWith("trigger:") ? k.Kind.Substring(8) : "Untagged"); b.Write(k.Kind.StartsWith("trigger:Airlock") ? 21 : n.Layer); b.Write(28); b.Write((byte)(k.Kind.StartsWith("trigger") ? 1 : 0)); V(k.Size); V(new V3(0, 0, 0)); b.Write(1); }
		foreach (Node kid in n.Kids) { b.Write(0); Write(kid, isBaked, false); b.Write(1); }
		if (!isRoot) return;
		b.Write(10); b.Write(materials.Count); foreach (string m in materials) Material(m);
		b.Write(12); b.Write(textures.Count); foreach (string t in textures) { b.Write(t); b.Write(0); }
	}
	static List<List<Surf>> Split(List<Surf> all)
	{
		// one material for each mesh: that's all KSP's loader can do
		List<List<Surf>> parts = new List<List<Surf>>();
		foreach (IGrouping<string, Surf> look in all.Where(s => s.Verts.Count > 0 && s.Look != "ghost").GroupBy(s => s.Look)) { int count = 1 << 20; foreach (Surf s in look) { if (count + s.Verts.Count > 64000) { parts.Add(new List<Surf>()); count = 0; } parts[parts.Count - 1].Add(s); count += s.Verts.Count; } }
		return parts;
	}
	void Mesh(List<Surf> surfs, Node node, bool isBaked)
	{
		string[] looks = surfs.Select(s => s.Look).Distinct().ToArray(); int n = surfs.Sum(s => s.Verts.Count); Corners += n; Vert[] all = surfs.SelectMany(s => s.Verts).ToArray();
		bool isLit = isBaked && !node.IsLoose;
		b.Write(7); b.Write(13); b.Write(n); b.Write(looks.Length);
		b.Write(14); foreach (Vert v in all) V(v.P);
		b.Write(15); foreach (Vert v in all) { b.Write((float)v.U); b.Write((float)v.V); }
		if (isLit) { b.Write(16); foreach (Surf s in surfs) foreach (Vert v in s.Verts) { b.Write((float)((s.X + 0.5 + (s.W <= 0 ? 0 : v.LX / s.W) * (s.PW - 1)) / Bake.Size)); b.Write((float)((s.Y + 0.5 + (s.H <= 0 ? 0 : v.LY / s.H) * (s.PH - 1)) / Bake.Size)); } }
		b.Write(17); foreach (Vert v in all) V(v.N);
		b.Write(18); foreach (Vert v in all) { V3 t = V3.Cross(v.N, Math.Abs(v.N.y) > 0.9 ? new V3(0, 0, 1) : new V3(0, 1, 0)).Unit; V(t); b.Write(1f); }
		foreach (string look in looks) { int from = 0; List<int> t = new List<int>(); foreach (Surf s in surfs) { if (s.Look == look) foreach (int i in s.Tris) t.Add(from + i); from += s.Verts.Count; } b.Write(19); b.Write(t.Count); foreach (int i in t) b.Write(i); Triangles += t.Count / 3; }
		b.Write(22);
		b.Write(8); b.Write((byte)1); b.Write((byte)1); b.Write(looks.Length); foreach (string look in looks) b.Write(Index(materials, (isLit && !look.StartsWith("glow") && look != "glass" ? "lit|" + node.Room + "|" : "|" + (look.StartsWith("glow") ? node.Room : "") + "|") + look));
	}
	static int Index(List<string> l, string s) { int i = l.IndexOf(s); if (i < 0) { l.Add(s); i = l.Count - 1; } return i; }
	void Texture(string prop, string tex) { b.Write(prop); b.Write(4); b.Write(tex == null ? -1 : Index(textures, tex)); b.Write(1f); b.Write(1f); b.Write(0f); b.Write(0f); }
	void Colour(string prop, double r, double g, double bl, double a = 1) { b.Write(prop); b.Write(0); b.Write((float)r); b.Write((float)g); b.Write((float)bl); b.Write((float)a); }
	void Number(string prop, double v) { b.Write(prop); b.Write(3); b.Write((float)v); }
	// the name tells the mod what it is: lit|room|look, or ||look
	void Material(string m)
	{
		string look = m.Substring(m.LastIndexOf('|') + 1); b.Write(m); double shine = look == "sheet" ? 0.06 : Paint.All.ContainsKey(look) ? Paint.All[look].Shine : 0;
		if (m.StartsWith("lit|")) { b.Write("KSP/InternalSpace"); b.Write(9); Texture("_MainTex", look + ".dds"); Texture("_BumpMap", null); Texture("_LightMap", null); Colour("_SpecColor", shine, shine, shine); Number("_Shininess", 0.3); Colour("_LightColor1", 1, 1, 1); Colour("_LightColor2", 1, 1, 1); Number("_LightAmbient", 0); Number("_Occlusion", 1); }
		else if (look == "glass") { b.Write("KSP/Alpha/Translucent"); b.Write(2); Texture("_MainTex", "glass.dds"); Colour("_Color", 1, 1, 1, 0.25); }
		else if (look.StartsWith("glow:") && look.EndsWith("@")) { b.Write("KSP/Unlit"); b.Write(2); Texture("_MainTex", "sheet.dds"); Colour("_Color", 1, 1, 1); }
		else if (look.StartsWith("glow:")) { b.Write("KSP/UnlitColor"); b.Write(1); Colour("_Color", 1, 1, 1); }
		else { b.Write("KSP/Diffuse"); b.Write(2); Texture("_MainTex", look + ".dds"); Colour("_Color", 1, 1, 1); }
	}
}
public static class NodeWords { public static string Tag(this Node n) { return n.Name == "Airlock" ? "Airlock" : "Untagged"; } }
