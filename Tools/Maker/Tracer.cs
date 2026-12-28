using System;
using System.Collections.Generic;

// Finds what a ray hits
public class Tracer
{
	public struct Hit { public int Tri; public double T, U, V; }
	public Surf[] Of; public int[] A, B, C; public Node[] In; // per triangle
	readonly float[] t; // corner, edge, edge
	int[] order; float[] lo, hi; int[] left, count; int nodes;

	public Tracer(IEnumerable<KeyValuePair<Node, Surf>> all)
	{
		List<Surf> of = new List<Surf>(); List<Node> at = new List<Node>(); List<int> a = new List<int>(), b = new List<int>(), c = new List<int>(); List<float> f = new List<float>(); Dictionary<Node, Place> world = new Dictionary<Node, Place>();
		foreach (KeyValuePair<Node, Surf> s in all)
		{
			Place w; if (!world.TryGetValue(s.Key, out w)) world[s.Key] = w = s.Key.World;
			for (int i = 0; i < s.Value.Tris.Count; i += 3)
			{
				int x = s.Value.Tris[i], y = s.Value.Tris[i + 1], z = s.Value.Tris[i + 2]; V3 p = w.Point(s.Value.Verts[x].P), q = w.Point(s.Value.Verts[y].P) - p, r = w.Point(s.Value.Verts[z].P) - p;
				if (V3.Cross(q, r).Len < 1e-10) continue; of.Add(s.Value); at.Add(s.Key); a.Add(x); b.Add(y); c.Add(z);
				foreach (V3 v in new[] { p, q, r }) { f.Add((float)v.x); f.Add((float)v.y); f.Add((float)v.z); }
			}
		}
		Of = of.ToArray(); In = at.ToArray(); A = a.ToArray(); B = b.ToArray(); C = c.ToArray(); t = f.ToArray(); Build();
	}
	public int Count { get { return Of.Length; } }

	void Build()
	{
		int n = Of.Length; order = new int[n]; for (int i = 0; i < n; ++i) order[i] = i; lo = new float[6 * n + 6]; hi = new float[6 * n + 6]; left = new int[2 * n + 2]; count = new int[2 * n + 2];
		float[] mid = new float[3 * n], tl = new float[3 * n], th = new float[3 * n];
		for (int i = 0; i < n; ++i) for (int k = 0; k < 3; ++k) { float p = t[9 * i + k], q = p + t[9 * i + 3 + k], r = p + t[9 * i + 6 + k]; tl[3 * i + k] = Math.Min(p, Math.Min(q, r)); th[3 * i + k] = Math.Max(p, Math.Max(q, r)); mid[3 * i + k] = (tl[3 * i + k] + th[3 * i + k]) / 2; }
		nodes = 1; Stack<int[]> todo = new Stack<int[]>(); todo.Push(new[] { 0, 0, n });
		while (todo.Count > 0)
		{
			int[] j = todo.Pop(); int me = j[0], from = j[1], to = j[2]; float[] cl = { 1e9f, 1e9f, 1e9f }, ch = { -1e9f, -1e9f, -1e9f };
			for (int k = 0; k < 3; ++k) { float l = 1e9f, h = -1e9f; for (int i = from; i < to; ++i) { int q = 3 * order[i] + k; l = Math.Min(l, tl[q]); h = Math.Max(h, th[q]); cl[k] = Math.Min(cl[k], mid[q]); ch[k] = Math.Max(ch[k], mid[q]); } lo[3 * me + k] = l; hi[3 * me + k] = h; }
			if (to - from <= 4) { left[me] = from; count[me] = to - from; continue; }
			// the best of 12 places to cut, by surface
			int bestK = -1, bestB = 0; double best = 1e30; const int bins = 12;
			for (int k = 0; k < 3; ++k)
			{
				float w = ch[k] - cl[k]; if (w < 1e-6f) continue; int[] bc = new int[bins]; float[] bl = new float[3 * bins], bh = new float[3 * bins]; for (int i = 0; i < 3 * bins; ++i) { bl[i] = 1e9f; bh[i] = -1e9f; }
				for (int i = from; i < to; ++i) { int q = order[i], x = Math.Min(bins - 1, (int)((mid[3 * q + k] - cl[k]) / w * bins)); ++bc[x]; for (int d = 0; d < 3; ++d) { bl[3 * x + d] = Math.Min(bl[3 * x + d], tl[3 * q + d]); bh[3 * x + d] = Math.Max(bh[3 * x + d], th[3 * q + d]); } }
				for (int cut = 1; cut < bins; ++cut) { double cost = 0; for (int side = 0; side < 2; ++side) { int m = 0; float[] l = { 1e9f, 1e9f, 1e9f }, h = { -1e9f, -1e9f, -1e9f }; for (int x = side == 0 ? 0 : cut; x < (side == 0 ? cut : bins); ++x) { m += bc[x]; for (int d = 0; d < 3; ++d) { l[d] = Math.Min(l[d], bl[3 * x + d]); h[d] = Math.Max(h[d], bh[3 * x + d]); } } if (m == 0) { cost = 1e30; break; } double ex = h[0] - l[0], ey = h[1] - l[1], ez = h[2] - l[2]; cost += m * (ex * ey + ey * ez + ez * ex); } if (cost < best) { best = cost; bestK = k; bestB = cut; } }
			}
			int half;
			if (bestK < 0) half = (from + to) / 2;
			else { float w = ch[bestK] - cl[bestK]; int i = from, e = to - 1; while (i <= e) { if (Math.Min(bins - 1, (int)((mid[3 * order[i] + bestK] - cl[bestK]) / w * bins)) < bestB) ++i; else { int s = order[i]; order[i] = order[e]; order[e--] = s; } } half = i; if (half == from || half == to) half = (from + to) / 2; }
			left[me] = nodes; count[me] = 0; int one = nodes; nodes += 2; todo.Push(new[] { one, from, half }); todo.Push(new[] { one + 1, half, to });
		}
		// triangles in the order of the tree
		float[] sorted = new float[t.Length]; for (int i = 0; i < n; ++i) Array.Copy(t, 9 * order[i], sorted, 9 * i, 9); Array.Copy(sorted, t, t.Length);
		Of = Pick(Of); In = Pick(In); A = Pick(A); B = Pick(B); C = Pick(C);
	}
	T[] Pick<T>(T[] from) { T[] r = new T[from.Length]; for (int i = 0; i < r.Length; ++i) r[i] = from[order[i]]; return r; }

	// any: stop at the first thing in the way
	public unsafe bool Cast(V3 o, V3 d, double near, double far, bool any, ref Hit hit)
	{
		float ox = (float)o.x, oy = (float)o.y, oz = (float)o.z, dx = (float)d.x, dy = (float)d.y, dz = (float)d.z, ix = 1 / (Math.Abs(dx) < 1e-9f ? 1e-9f : dx), iy = 1 / (Math.Abs(dy) < 1e-9f ? 1e-9f : dy), iz = 1 / (Math.Abs(dz) < 1e-9f ? 1e-9f : dz), best = (float)far, start = (float)near; int found = -1; float fu = 0, fv = 0;
		int* stack = stackalloc int[96]; int top = 0; stack[top++] = 0;
		fixed (float* L = lo, H = hi, T = t) fixed (int* left = this.left, count = this.count)
			while (top > 0)
			{
				int n = stack[--top]; float* l = L + 3 * n, h = H + 3 * n;
				float x0 = (l[0] - ox) * ix, x1 = (h[0] - ox) * ix, y0 = (l[1] - oy) * iy, y1 = (h[1] - oy) * iy, z0 = (l[2] - oz) * iz, z1 = (h[2] - oz) * iz, s;
				if (x0 > x1) { s = x0; x0 = x1; x1 = s; } if (y0 > y1) { s = y0; y0 = y1; y1 = s; } if (z0 > z1) { s = z0; z0 = z1; z1 = s; }
				float a = x0 > y0 ? x0 : y0; if (z0 > a) a = z0; float b = x1 < y1 ? x1 : y1; if (z1 < b) b = z1; if (a > b || b < start || a > best) continue;
				int c = count[n], f = left[n];
				if (c == 0) { stack[top++] = f; stack[top++] = f + 1; continue; }
				for (int i = f; i < f + c; ++i)
				{
					float* q = T + 9 * i; float ax = q[3], ay = q[4], az = q[5], bx = q[6], by = q[7], bz = q[8], px = dy * bz - dz * by, py = dz * bx - dx * bz, pz = dx * by - dy * bx, det = ax * px + ay * py + az * pz; if (det > -1e-12f && det < 1e-12f) continue;
					float inv = 1 / det, tx = ox - q[0], ty = oy - q[1], tz = oz - q[2], u = (tx * px + ty * py + tz * pz) * inv; if (u < 0 || u > 1) continue; float qx = ty * az - tz * ay, qy = tz * ax - tx * az, qz = tx * ay - ty * ax, v = (dx * qx + dy * qy + dz * qz) * inv; if (v < 0 || u + v > 1) continue;
					float e = (bx * qx + by * qy + bz * qz) * inv; if (e <= start || e >= best) continue; best = e; found = i; fu = u; fv = v; if (any) return true;
				}
			}
		if (found < 0) return false; hit.Tri = found; hit.T = best; hit.U = fu; hit.V = fv; return true;
	}
	public V3 Normal(int i) { V3 q = new V3(t[9 * i + 3], t[9 * i + 4], t[9 * i + 5]), r = new V3(t[9 * i + 6], t[9 * i + 7], t[9 * i + 8]); return V3.Cross(q, r).Unit; } // the side that's drawn
}
