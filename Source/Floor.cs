using System;
using System.Collections.Generic;
using UnityEngine;

namespace FiveNightsAtJeb
{
	public class Room
	{
		public string Name, Label;
		public float X0, X1, Z0, Z1, High, Floor;
		public Color Day, Night, Accent;
		public bool Has(Vector2 at, float slack = 0.06f) { return at.x > X0 - slack && at.x < X1 + slack && at.y > Z0 - slack && at.y < Z1 + slack; }
		public Vector2 Middle { get { return new Vector2((X0 + X1) / 2, (Z0 + Z1) / 2); } }
	}

	public class Stand // a spot where somebody can wait
	{
		public string Room, For, Pose;
		public Vector2 At;
		public float Yaw;
	}

	// The floor plan: which spots can be walked on, how high they are, and the way from one to another.
	// Places are x (east) and y (north) in the building's own metres.
	public class Floor
	{
		public float Step;
		public int Wide, Deep;
		public Vector2 Corner;
		public string[] Rows;
		public readonly List<Room> Rooms = new List<Room>();
		public readonly List<Stand> Stands = new List<Stand>();
		readonly bool[] shut = new bool[2]; // the office doors: left, right

		public const float DoorX = 1.5f, DoorZ = -4.32f;

		public Room this[string name] { get { foreach (Room room in Rooms) if (room.Name == name) return room; return null; } }

		public Room RoomAt(Vector2 at)
		{
			Room best = null;
			float least = 0.4f;
			foreach (Room room in Rooms)
			{
				if (room.Has(at, 0)) return room;
				float dx = Mathf.Max(0, Mathf.Max(room.X0 - at.x, at.x - room.X1)), dz = Mathf.Max(0, Mathf.Max(room.Z0 - at.y, at.y - room.Z1));
				if (dx + dz < least) { least = dx + dz; best = room; }
			}
			return best;
		}

		public void Shut(int side, bool isShut) { shut[side] = isShut; }

		int Cell(Vector2 at)
		{
			int i = Mathf.FloorToInt((at.x - Corner.x) / Step), j = Mathf.FloorToInt((at.y - Corner.y) / Step);
			return i < 0 || j < 0 || i >= Wide || j >= Deep ? -1 : j * Wide + i;
		}

		Vector2 Spot(int cell) { return Corner + new Vector2((cell % Wide + 0.5f) * Step, (cell / Wide + 0.5f) * Step); }
		char Mark(int cell) { return Rows[cell / Wide][cell % Wide]; }

		public float Height(Vector2 at)
		{
			int cell = Cell(at);
			if (cell >= 0 && Mark(cell) != '#') return (Mark(cell) - 'a') * 0.01f;
			Room room = RoomAt(at);
			return room == null ? 0 : room.Floor;
		}

		static bool IsDoorway(Vector2 at, int side) { return Mathf.Abs(at.x - (side == 0 ? -DoorX : DoorX)) < 0.13f && Mathf.Abs(at.y - DoorZ) < 0.42f; }

		bool IsFree(int cell, bool mayEnterOffice)
		{
			if (cell < 0 || Mark(cell) == '#') return false;
			Vector2 at = Spot(cell);
			for (int side = 0; side < 2; ++side) if ((shut[side] || !mayEnterOffice) && IsDoorway(at, side)) return false;
			return true;
		}

		int Nearest(int cell, bool mayEnterOffice)
		{
			if (cell < 0) return -1;
			if (IsFree(cell, mayEnterOffice)) return cell;
			int x = cell % Wide, z = cell / Wide;
			for (int ring = 1; ring < 9; ++ring)
				for (int j = -ring; j <= ring; ++j)
					for (int i = -ring; i <= ring; ++i)
					{
						if (Mathf.Max(Mathf.Abs(i), Mathf.Abs(j)) != ring || x + i < 0 || z + j < 0 || x + i >= Wide || z + j >= Deep) continue;
						int near = (z + j) * Wide + x + i;
						if (IsFree(near, mayEnterOffice)) return near;
					}
			return -1;
		}

		float[] cost;
		int[] from;
		readonly List<int> heap = new List<int>();
		float[] rank;

		void Push(int cell)
		{
			heap.Add(cell);
			int i = heap.Count - 1;
			while (i > 0 && rank[heap[(i - 1) / 2]] > rank[heap[i]]) { int up = (i - 1) / 2, t = heap[up]; heap[up] = heap[i]; heap[i] = t; i = up; }
		}

		int Pop()
		{
			int top = heap[0], last = heap.Count - 1;
			heap[0] = heap[last];
			heap.RemoveAt(last);
			for (int i = 0; ;)
			{
				int low = i, l = 2 * i + 1, r = l + 1;
				if (l < heap.Count && rank[heap[l]] < rank[heap[low]]) low = l;
				if (r < heap.Count && rank[heap[r]] < rank[heap[low]]) low = r;
				if (low == i) break;
				int t = heap[low]; heap[low] = heap[i]; heap[i] = t; i = low;
			}
			return top;
		}

		// The way there as corners to walk to, or null when there is none
		public List<Vector2> Path(Vector2 start, Vector2 end, bool mayEnterOffice)
		{
			int a = Nearest(Cell(start), true), b = Nearest(Cell(end), mayEnterOffice), count = Wide * Deep;
			if (a < 0 || b < 0) return null;
			if (cost == null) { cost = new float[count]; from = new int[count]; rank = new float[count]; }
			for (int i = 0; i < count; ++i) cost[i] = float.MaxValue;
			heap.Clear();
			cost[a] = 0; from[a] = -1; rank[a] = 0;
			Push(a);
			bool isFound = false;
			while (heap.Count > 0)
			{
				int cell = Pop();
				if (cell == b) { isFound = true; break; }
				float soFar = cost[cell];
				if (rank[cell] < soFar) continue;
				int x = cell % Wide, z = cell / Wide;
				for (int k = 0; k < 8; ++k)
				{
					int dx = k < 3 ? -1 : k > 4 ? 1 : 0, dz = k == 0 || k == 3 || k == 5 ? -1 : k == 2 || k == 4 || k == 7 ? 1 : 0;
					if (x + dx < 0 || z + dz < 0 || x + dx >= Wide || z + dz >= Deep) continue;
					int next = cell + dz * Wide + dx;
					if (!IsFree(next, mayEnterOffice) || Mathf.Abs(Mark(next) - Mark(cell)) > 13) continue;
					if (dx != 0 && dz != 0 && (!IsFree(cell + dx, mayEnterOffice) || !IsFree(cell + dz * Wide, mayEnterOffice))) continue;
					float now = soFar + (dx != 0 && dz != 0 ? 1.4142f : 1) * Step + (IsTight(next) ? 0.06f : 0);
					if (now >= cost[next]) continue;
					cost[next] = now;
					from[next] = cell;
					rank[next] = now + (Spot(next) - Spot(b)).magnitude;
					Push(next);
				}
			}
			if (!isFound) return null;
			List<int> cells = new List<int>();
			for (int cell = b; cell >= 0; cell = from[cell]) cells.Add(cell);
			cells.Reverse();
			// straight lines where nothing is in the way
			List<Vector2> way = new List<Vector2>();
			for (int i = 0; i < cells.Count - 1;)
			{
				int far = i + 1;
				for (int j = Mathf.Min(cells.Count - 1, i + 40); j > far; --j) if (IsClear(Spot(cells[i]), Spot(cells[j]), mayEnterOffice)) { far = j; break; }
				i = far;
				way.Add(Spot(cells[i]));
			}
			if (way.Count == 0) way.Add(Spot(b));
			if (Cell(end) == b) way[way.Count - 1] = end;
			return way;
		}

		bool IsTight(int cell)
		{
			int x = cell % Wide, z = cell / Wide;
			return x == 0 || z == 0 || x == Wide - 1 || z == Deep - 1 || Mark(cell - 1) == '#' || Mark(cell + 1) == '#' || Mark(cell - Wide) == '#' || Mark(cell + Wide) == '#';
		}

		bool IsClear(Vector2 a, Vector2 b, bool mayEnterOffice)
		{
			int steps = Mathf.CeilToInt((b - a).magnitude / (Step * 0.4f));
			int before = Cell(a);
			for (int i = 1; i <= steps; ++i)
			{
				int cell = Cell(Vector2.Lerp(a, b, (float)i / steps));
				if (!IsFree(cell, mayEnterOffice) || Mathf.Abs(Mark(cell) - Mark(before)) > 13) return false;
				before = cell;
			}
			return true;
		}

		// Can the one see the other? Furniture is too low to hide behind, walls aren't.
		public bool Sees(Vector2 a, Vector2 b)
		{
			Room one = RoomAt(a), other = RoomAt(b);
			if (one == null || other == null) return false;
			if (one == other) return true;
			int steps = Mathf.CeilToInt((b - a).magnitude / 0.05f);
			for (int i = 1; i < steps; ++i)
			{
				Vector2 at = Vector2.Lerp(a, b, (float)i / steps);
				bool isInside = false;
				foreach (Room room in Rooms) if (room.Has(at, 0)) { isInside = true; break; }
				if (isInside) continue;
				if (!IsGap(at)) return false;
			}
			return true;
		}

		public struct Gap { public Vector2 At; public bool AlongX; public float Wide; public bool IsWindow; }
		public readonly List<Gap> Gaps = new List<Gap>();

		bool IsGap(Vector2 at)
		{
			for (int side = 0; side < 2; ++side) if (shut[side] && IsDoorway(at, side)) return false;
			foreach (Gap gap in Gaps)
			{
				float along = gap.AlongX ? at.x - gap.At.x : at.y - gap.At.y, across = gap.AlongX ? at.y - gap.At.y : at.x - gap.At.x;
				if (Mathf.Abs(along) < gap.Wide / 2 && Mathf.Abs(across) < 0.09f) return true;
			}
			return false;
		}
	}
}
