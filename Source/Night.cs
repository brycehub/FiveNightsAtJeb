using System;
using System.Collections.Generic;
using UnityEngine;

namespace FiveNightsAtJeb
{
	public enum Who { Bon, Chica, Jebby, Crash, Golden }
	public enum Doing { Show, Stand, Walk, Door, Inside, Chase, Run, Bang, Cove, Slump, Gone }

	public class Jeb
	{
		public Who Who;
		public Doing Doing = Doing.Show;
		public Vector2 At;
		public float Yaw, Speed;
		public Stand Spot; // where he is or where he's going
		public List<Vector2> Path;
		public int Next;
		public float Wait; // until he thinks again
		public float Since; // how long he has been doing this
		public float Stun; // Crashbeard, while he's being looked at
		public int Stage; // Crashbeard's curtain: 0 closed, 1 peeking, 2 out, 3 gone
		public int Bangs;
		public float Lost; // since he last saw who he's after
		public Vector2 LastSeen;
		public bool WasWatched; // through a camera, a moment ago
		public string Room;

		public int Side { get { return Who == Who.Chica || Who == Who.Jebby ? 1 : 0; } } // which office door he takes
		public string Name { get { return Names[(int)Who]; } }
		public static readonly string[] Names = { "Bon Jeb", "Chica Jeb", "Jebby Fazkerman", "Captain Crashbeard", "Golden Jeb" };
		public bool IsMoving { get { return Path != null && Next < Path.Count && (Doing == Doing.Walk || Doing == Doing.Chase || Doing == Doing.Run || Doing == Doing.Inside); } }
	}

	// One night shift, without pictures or sound: who goes where, what it costs, and how it ends
	public class Night
	{
		public const int Overtime = 6;
		public static float SecondsPerHour = 60, Drain = 1, Difficulty = 1;

		static readonly int[,] levels = // Bon, Chica, Jebby, Crashbeard; out of 20
		{
			{ 1, 1, 0, 0 }, { 4, 3, 1, 2 }, { 5, 7, 3, 4 }, { 8, 8, 5, 7 }, { 11, 12, 7, 10 }, { 14, 15, 10, 14 }
		};

		public readonly int Number;
		public readonly Floor Floor;
		public readonly Jeb[] Jebs;
		readonly System.Random dice;

		// what the night guard does
		public readonly bool[] IsShut = new bool[2], IsLit = new bool[2];
		public bool IsCameraUp;
		public string Watching; // room on the screen
		public Vector2 Player = new Vector2(0, -4.2f);
		public bool IsInOffice = true;

		public float Time, Power = 100;
		public bool IsDark, IsOver, IsWon;
		public Jeb Killer;
		public readonly bool[] IsJammed = new bool[2];
		public int Cranked;
		public bool IsBatteryUsed;
		public float DarkFor, FaceFrom, MusicFrom, EndFrom; // after the power is gone
		public bool IsFaceThere;

		public Action<string, Jeb> Happened = (what, who) => { };
		public readonly List<string> Log = new List<string>();

		public Night(Floor floor, int number, int seed)
		{
			Floor = floor;
			Number = Mathf.Clamp(number, 1, Overtime);
			dice = new System.Random(seed);
			Jebs = new Jeb[5];
			for (int i = 0; i < 5; ++i)
			{
				Jeb jeb = Jebs[i] = new Jeb { Who = (Who)i, Wait = 4 + 4 * Any() };
				if (i == 4) { jeb.Doing = Doing.Gone; jeb.At = new Vector2(0, -20); continue; }
				Put(jeb, Home(jeb), jeb.Who == Who.Crash ? Doing.Cove : Doing.Show);
			}
			Floor.Shut(0, false);
			Floor.Shut(1, false);
			Write("Night " + Number + ": the guard punched in");
		}

		float Any() { return (float)dice.NextDouble(); }
		public int Hour { get { return Mathf.Min(6, (int)(Time / SecondsPerHour)); } }
		public Jeb this[Who who] { get { return Jebs[(int)who]; } }

		public static string Clock(float seconds) { int s = (int)seconds; return string.Format("{0:00}:{1:00}:{2:00}", s / 3600, s / 60 % 60, s % 60); }
		public void Write(string text) { Log.Add("[" + Clock(Time) + "]: " + text); }

		int Level(Jeb jeb)
		{
			int level = levels[Number - 1, (int)jeb.Who], hour = Hour;
			if (jeb.Who == Who.Bon) level += (hour >= 2 ? 1 : 0) + (hour >= 3 ? 1 : 0) + (hour >= 4 ? 1 : 0);
			else if (jeb.Who != Who.Jebby || Number > 1) level += (hour >= 3 ? 1 : 0) + (hour >= 4 ? 1 : 0);
			return Mathf.Min(20, Mathf.RoundToInt(level * Difficulty));
		}

		Stand Home(Jeb jeb)
		{
			string who = jeb.Who == Who.Bon ? "bon" : jeb.Who == Who.Chica ? "chica" : jeb.Who == Who.Crash ? "crash" : "jebby";
			foreach (Stand stand in Floor.Stands) if (stand.For == who) return stand;
			return null;
		}

		Stand Find(string room, string kind, Jeb me)
		{
			List<Stand> free = new List<Stand>();
			foreach (Stand stand in Floor.Stands)
			{
				if (stand.Room != room || stand.For != kind) continue;
				bool isTaken = false;
				foreach (Jeb other in Jebs) if (other != me && other.Doing != Doing.Gone && other.Spot != null && (other.Spot == stand || (other.Spot.At - stand.At).sqrMagnitude < 0.2f)) isTaken = true;
				if (!isTaken) free.Add(stand);
			}
			return free.Count == 0 ? null : free[dice.Next(free.Count)];
		}

		void Put(Jeb jeb, Stand stand, Doing doing)
		{
			jeb.Spot = stand; jeb.At = stand.At; jeb.Yaw = stand.Yaw; jeb.Room = stand.Room; jeb.Path = null; Do(jeb, doing);
		}

		void Do(Jeb jeb, Doing doing) { jeb.Doing = doing; jeb.Since = 0; }

		// where they like to go from each room; "door" is the office
		string Onward(Jeb jeb)
		{
			string way;
			switch (jeb.Who)
			{
				case Who.Bon:
					switch (jeb.Room)
					{
						case "stage": way = "dining dining backstage"; break;
						case "dining": way = "west west west backstage lobby arcade supply"; break;
						case "backstage": way = "dining west"; break;
						case "west": way = "door door door supply generator"; break;
						case "supply": case "generator": way = "door west"; break;
						case "arcade": case "lobby": way = "dining west"; break;
						default: way = "dining"; break;
					}
					break;
				case Who.Chica:
					switch (jeb.Room)
					{
						case "stage": way = "dining dining party"; break;
						case "dining": way = "east east east restrooms party kitchen"; break;
						case "restrooms": case "party": way = "dining kitchen east"; break;
						case "kitchen": way = "east east parts"; break;
						case "east": way = "door door door kitchen parts"; break;
						case "parts": way = "door east"; break;
						default: way = "dining"; break;
					}
					break;
				default: // Jebby has one road and never strays from it
					switch (jeb.Room) { case "stage": way = "dining"; break; case "dining": way = "restrooms"; break; case "restrooms": way = "kitchen"; break; case "kitchen": way = "east"; break; case "east": way = "door"; break; default: way = "dining"; break; }
					break;
			}
			string[] choice = way.Split(' ');
			return choice[dice.Next(choice.Length)];
		}

		bool GoTo(Jeb jeb, Stand stand, float speed, Doing doing = Doing.Walk)
		{
			if (stand == null) return false;
			List<Vector2> path = Floor.Path(jeb.At, stand.At, false);
			if (path == null) return false;
			if (IsWatched(jeb)) Happened("glitch", jeb);
			jeb.Path = path; jeb.Next = 0; jeb.Spot = stand; jeb.Speed = speed; Do(jeb, doing);
			return true;
		}

		public bool IsWatched(Jeb jeb) { return IsCameraUp && Watching != null && jeb.Room == Watching; }
		string SideName(int side) { return side == 0 ? "west" : "east"; }
		string DoorName(int side) { return side == 0 ? "left door" : "right door"; }

		public void Tick(float dt)
		{
			if (IsOver) return;
			Time += dt;
			if (Time >= 6 * SecondsPerHour) { IsOver = IsWon = true; Write("6 AM. The guard was recovered in one piece"); Happened("won", null); return; }
			for (int side = 0; side < 2; ++side) Floor.Shut(side, IsShut[side]);
			Use(dt);
			if (IsDark) { Dark(dt); if (IsOver) return; }
			foreach (Jeb jeb in Jebs)
			{
				if (jeb.Doing == Doing.Gone || (IsDark && jeb.Who == Who.Jebby)) continue;
				jeb.Since += dt;
				Room room = Floor.RoomAt(jeb.At);
				if (room != null && room.Name != jeb.Room)
				{
					bool wasWatched = IsWatched(jeb);
					jeb.Room = room.Name;
					if (wasWatched || IsWatched(jeb)) Happened("glitch", jeb);
				}
				Move(jeb, dt);
				if (jeb.Who != Who.Golden && !IsDark) LookAround(jeb, dt);
				if (IsOver) return;
				switch (jeb.Doing)
				{
					case Doing.Cove: Cove(jeb, dt); break;
					case Doing.Inside: Inside(jeb); break;
					case Doing.Chase: Chase(jeb, dt); break;
					case Doing.Run: Run(jeb); break;
					case Doing.Bang: Bang(jeb); break;
					case Doing.Slump: Slump(jeb); break;
					default: Think(jeb, dt); break;
				}
				if (IsOver) return;
			}
		}

		// ---- electric charge
		public int Usage { get { return 1 + (IsShut[0] ? 1 : 0) + (IsShut[1] ? 1 : 0) + (IsLit[0] ? 1 : 0) + (IsLit[1] ? 1 : 0) + (IsCameraUp ? 1 : 0); } }

		void Use(float dt)
		{
			if (IsDark) return;
			Power -= dt * Usage * 0.098f * (60 / SecondsPerHour) * Drain * (1 + 0.03f * (Number - 1));
			if (Power <= 0) GoDark();
		}

		void GoDark()
		{
			Power = 0; IsDark = true; IsFaceThere = false; IsShut[0] = IsShut[1] = IsLit[0] = IsLit[1] = false; DarkFor = 0;
			FaceFrom = 6 + 10 * Any(); MusicFrom = FaceFrom + 1.5f; EndFrom = FaceFrom + 8 + 14 * Any();
			Write("Out of Electric Charge");
			Happened("dark", null);
		}

		void Dark(float dt)
		{
			DarkFor += dt;
			Jeb jebby = this[Who.Jebby];
			if (Power > 3) // somebody turned the crank
			{
				IsDark = IsFaceThere = false;
				Put(jebby, Find("east", "any", jebby) ?? Home(jebby), Doing.Stand);
				Write("Power is back");
				Happened("light", null);
				return;
			}
			if (!IsFaceThere && DarkFor > FaceFrom)
			{
				foreach (Stand stand in Floor.Stands) if (stand.Room == "west" && stand.For == "door") Put(jebby, stand, Doing.Door);
				IsFaceThere = true;
				Happened("face", jebby);
			}
			if (DarkFor > EndFrom + 4) Kill(jebby);
			else if (DarkFor > EndFrom && IsFaceThere) { IsFaceThere = false; Happened("facegone", jebby); FaceFrom = 1e9f; }
		}

		public bool Crank()
		{
			if (Cranked >= 30) return false;
			++Cranked;
			Power = Mathf.Min(100, Power + 1);
			if (Cranked % 10 == 1) Write("The guard turned the crank in the generator room");
			// it's loud
			foreach (Jeb jeb in Jebs) if ((jeb.Who == Who.Bon || jeb.Who == Who.Chica) && (jeb.Doing == Doing.Stand || jeb.Doing == Doing.Walk) && dice.Next(20) < Level(jeb) / 3 && jeb.Spot != null && jeb.Spot.Room != "generator") GoTo(jeb, Find("generator", "any", jeb), 0.55f);
			return true;
		}

		public bool Battery()
		{
			if (IsBatteryUsed) return false;
			IsBatteryUsed = true;
			Power = Mathf.Min(100, Power + 8);
			Write("The guard used the spare battery");
			return true;
		}

		// ---- walking
		void Move(Jeb jeb, float dt)
		{
			if (!jeb.IsMoving) return;
			float left = jeb.Speed * dt;
			while (left > 0 && jeb.Next < jeb.Path.Count)
			{
				Vector2 way = jeb.Path[jeb.Next] - jeb.At;
				float far = way.magnitude;
				if (far > 0.001f) jeb.Yaw = Mathf.MoveTowardsAngle(jeb.Yaw, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, dt * (jeb.Speed > 1 ? 720 : 300));
				if (far <= left) { jeb.At = jeb.Path[jeb.Next++]; left -= far; } else { jeb.At += way / far * left; left = 0; }
			}
			if (jeb.Next < jeb.Path.Count || jeb.Doing != Doing.Walk) return;
			// arrived
			jeb.Path = null;
			Stand spot = jeb.Spot;
			if (spot != null && spot.For == "door") { Do(jeb, Doing.Door); jeb.Wait = Interval(jeb); Write(jeb.Name + " is at the " + DoorName(jeb.Side)); Happened("atdoor", jeb); }
			else { Do(jeb, spot == Home(jeb) ? Doing.Show : Doing.Stand); if (spot != null) jeb.Room = spot.Room; Happened("arrived", jeb); }
		}

		float Interval(Jeb jeb) { return jeb.Who == Who.Jebby ? 3.0f : jeb.Who == Who.Crash ? 5.0f : 4.6f + 0.6f * Any(); }
		bool Dares(Jeb jeb) { return dice.Next(20) + 1 <= Level(jeb); }

		void Think(Jeb jeb, float dt)
		{
			bool isWatched = IsWatched(jeb);
			if (jeb.Spot != null && !jeb.IsMoving) jeb.Yaw = isWatched && !jeb.WasWatched ? jeb.Spot.Yaw : Mathf.MoveTowardsAngle(jeb.Yaw, Facing(jeb), dt * 120);
			jeb.WasWatched = isWatched;
			jeb.Wait -= dt;
			if (jeb.Wait > 0 || jeb.Doing == Doing.Walk || IsDark) return;
			jeb.Wait = Interval(jeb);
			if (jeb.Doing == Doing.Door) { AtDoor(jeb); return; }
			if (!Dares(jeb)) return;
			if (jeb.Who == Who.Jebby)
			{
				if (IsWatched(jeb)) return; // he doesn't move while you look
				if (jeb.Doing == Doing.Show && (this[Who.Bon].Doing == Doing.Show || this[Who.Chica].Doing == Doing.Show)) return; // he goes last
				Happened("laugh", jeb);
			}
			string room = Onward(jeb);
			Stand spot = room == "door" ? Find(SideName(jeb.Side), "door", jeb) : Find(room, "any", jeb);
			if (room == "west" || room == "east")
			{
				if (jeb.Who != Who.Jebby && Any() < 0.5f) spot = Find(room, "window", jeb) ?? spot; // right outside the office, looking in
				spot = spot ?? Find(room, "corner", jeb);
			}
			if (spot != null) GoTo(jeb, spot, jeb.Who == Who.Jebby ? 0.5f : 0.42f + 0.02f * Number);
		}

		// Into the camera when somebody looks through it. In the halls they'd rather look at the guard.
		float Facing(Jeb jeb)
		{
			if (!IsInOffice || IsWatched(jeb) || jeb.Spot.Room != "west" && jeb.Spot.Room != "east") return jeb.Spot.Yaw;
			Vector2 way = Player - jeb.At;
			return Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
		}

		float Courtesy { get { return Mathf.Lerp(9, 4.2f, (Number - 1) / 5f); } } // how long they stand in an open door before they come in

		void AtDoor(Jeb jeb)
		{
			int side = jeb.Side;
			if (IsShut[side])
			{
				if (jeb.Since < 5 || Any() > 0.42f) { if (Any() < 0.35f) Happened("knock", jeb); return; }
				Write(jeb.Name + " gave up on the " + DoorName(side));
				Happened("left", jeb);
				string back = jeb.Who == Who.Jebby ? "kitchen" : Any() < 0.5f ? "dining" : jeb.Who == Who.Bon ? "supply" : "party";
				GoTo(jeb, Find(back, "any", jeb) ?? Find("dining", "any", jeb), 0.5f);
				return;
			}
			if (jeb.Since < Courtesy || !(Dares(jeb) || Any() < 0.35f)) return;
			if (jeb.Who == Who.Jebby && !IsCameraUp && IsInOffice && Any() < 0.6f) return; // he likes it better when you don't see him
			IsJammed[side] = true;
			IsLit[side] = false;
			jeb.Path = Floor.Path(jeb.At, new Vector2(side == 0 ? -0.75f : 0.75f, -5.0f), true);
			jeb.Next = 0; jeb.Speed = 0.6f;
			Do(jeb, Doing.Inside);
			Write(jeb.Name + " came in through the " + DoorName(side));
			Happened("inside", jeb);
		}

		void Inside(Jeb jeb)
		{
			if (!IsInOffice) { IsJammed[jeb.Side] = false; Do(jeb, Doing.Chase); jeb.Lost = 0; return; }
			if (!IsCameraUp && jeb.Since > 1.3f || jeb.Since > 11) Kill(jeb);
		}

		public void Kill(Jeb jeb)
		{
			if (IsOver) return;
			IsOver = true; Killer = jeb;
			Write(jeb.Name + " collided with the night guard");
			Happened("killed", jeb);
		}

		// ---- when the guard leaves the office
		void LookAround(Jeb jeb, float dt)
		{
			if (jeb.Doing == Doing.Chase || jeb.Doing == Doing.Inside || jeb.Doing == Doing.Run || jeb.Doing == Doing.Bang || jeb.Doing == Doing.Cove) return;
			if (IsInOffice || Level(jeb) == 0) return;
			float far = (Player - jeb.At).magnitude;
			if (far > (jeb.Doing == Doing.Show ? 2.2f : 3.6f) || !Floor.Sees(jeb.At, Player)) return;
			if (jeb.Doing == Doing.Show && jeb.Since < 5) return;
			jeb.Lost = 0; jeb.Path = null; jeb.LastSeen = Player; jeb.Wait = 0;
			Do(jeb, Doing.Chase);
			Write(jeb.Name + " saw the guard outside the office");
			Happened("saw", jeb);
		}

		void Chase(Jeb jeb, float dt)
		{
			if (jeb.Since < 0.9f) { Vector2 way = Player - jeb.At; jeb.Yaw = Mathf.MoveTowardsAngle(jeb.Yaw, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, dt * 400); jeb.Path = null; return; } // turns around first: a moment to run
			bool sees = Floor.Sees(jeb.At, Player);
			if (sees) { jeb.LastSeen = Player; jeb.Lost = 0; } else jeb.Lost += dt;
			if ((Player - jeb.At).magnitude < 0.46f && sees) { Kill(jeb); return; }
			jeb.Speed = 0.66f + 0.035f * Number;
			jeb.Wait -= dt;
			if (jeb.Wait <= 0)
			{
				jeb.Wait = 0.3f;
				List<Vector2> path = Floor.Path(jeb.At, jeb.Lost > 2 ? jeb.LastSeen : Player, true);
				if (path != null) { jeb.Path = path; jeb.Next = 0; }
				else jeb.Lost += 2;
			}
			if (jeb.Lost < 6) return;
			Write(jeb.Name + " lost sight of the guard");
			Stand spot = Find(jeb.Room == "office" ? SideName(jeb.Side) : jeb.Room, "any", jeb) ?? Find("dining", "any", jeb);
			if (spot == null || !GoTo(jeb, spot, 0.45f)) Put(jeb, Home(jeb), jeb.Who == Who.Crash ? Doing.Cove : Doing.Show);
			jeb.Wait = 3;
		}

		// ---- Captain Crashbeard
		void Cove(Jeb jeb, float dt)
		{
			jeb.At = Home(jeb).At + (jeb.Stage == 0 ? Vector2.zero : jeb.Stage == 1 ? new Vector2(0.45f, 0.1f) : new Vector2(0.72f, -0.05f));
			jeb.Yaw = Home(jeb).Yaw;
			jeb.Room = "cove";
			if (jeb.Stage >= 3)
			{
				if (jeb.Since > 18 || (IsCameraUp && Watching == "west" && jeb.Since > 1.5f)) StartRun(jeb);
				return;
			}
			if (IsCameraUp) jeb.Stun = Mathf.Max(jeb.Stun, Watching == "cove" ? 7 + 9 * Any() : 1.2f);
			jeb.Stun -= dt;
			if (jeb.Stun > 0 || IsDark) return;
			jeb.Wait -= dt;
			if (jeb.Wait > 0) return;
			jeb.Wait = Interval(jeb);
			if (!Dares(jeb)) return;
			++jeb.Stage;
			jeb.Since = 0;
			Happened("curtain", jeb);
			if (jeb.Stage == 3) Write("Crash Cove is empty");
		}

		void StartRun(Jeb jeb)
		{
			jeb.At = new Vector2(-3.35f, 2.6f);
			List<Vector2> path = null;
			foreach (Stand stand in Floor.Stands) if (stand.Room == "west" && stand.For == "door") path = Floor.Path(jeb.At, stand.At, false);
			jeb.Path = path; jeb.Next = 0; jeb.Speed = 2.3f;
			Do(jeb, Doing.Run);
			Write("Captain Crashbeard started his landing burn");
			Happened("run", jeb);
		}

		void Run(Jeb jeb)
		{
			if (!IsInOffice && (Player - jeb.At).magnitude < 0.5f && Floor.Sees(jeb.At, Player)) { Kill(jeb); return; }
			if (jeb.Path != null && jeb.Next < jeb.Path.Count) return;
			if (!IsShut[0] && IsInOffice) { Kill(jeb); return; }
			Do(jeb, Doing.Bang);
			jeb.Yaw = 90;
			if (!IsShut[0]) return;
			float cost = Mathf.Min(1 + 3 * jeb.Bangs, 10);
			++jeb.Bangs;
			Power -= cost;
			Write("Captain Crashbeard hit the left door, " + cost.ToString("0") + "% Electric Charge lost");
			Happened("bang", jeb);
		}

		void Bang(Jeb jeb)
		{
			if (jeb.Since < 2.2f) return;
			jeb.Stage = Any() < 0.5f ? 0 : 1;
			jeb.Wait = 8; jeb.Path = null;
			Put(jeb, Home(jeb), Doing.Cove);
			Happened("curtain", jeb);
		}

		// ---- nobody ever built him
		public void CameraDown()
		{
			Jeb golden = this[Who.Golden];
			if (IsOver || IsDark || !IsInOffice || Number < 2 || golden.Doing != Doing.Gone || Any() > 0.004f + 0.002f * Number) return;
			foreach (Stand stand in Floor.Stands) if (stand.For == "gold") Put(golden, stand, Doing.Slump);
			Write("Golden Jeb? There is no Golden Jeb");
			Happened("golden", golden);
		}

		void Slump(Jeb jeb)
		{
			if (IsCameraUp || !IsInOffice) { jeb.Doing = Doing.Gone; jeb.At = new Vector2(0, -20); jeb.Room = null; Happened("goldengone", jeb); return; }
			if (jeb.Since > 5.5f) Kill(jeb);
		}
	}
}
