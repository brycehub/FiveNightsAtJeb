using System;
using System.Collections.Generic;
using UnityEngine;

namespace FiveNightsAtJeb
{
	// Three machines that really work. Drawn dot by dot, 96 by 120
	public class Machine
	{
		public const int W = 96, H = 120;
		public readonly string Game;
		readonly Texture2D screen;
		readonly Color32[] dots = new Color32[W * H];
		readonly Material material;
		readonly Texture before;
		readonly Vector2 beforeScale, beforeOffset;
		readonly Action<string> sound;
		float next, time;
		public int Score, Best;
		bool isOver;
		float x, y, vx, vy, turn, fuel, wait;
		int level, lives, held;
		readonly List<Vector3> bits = new List<Vector3>(), more = new List<Vector3>();
		readonly System.Random dice = new System.Random();

		public Machine(string game, MeshFilter mesh, Material material, Action<string> sound)
		{
			Game = game; this.material = material; this.sound = sound;
			screen = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
			before = material.mainTexture; beforeScale = material.mainTextureScale; beforeOffset = material.mainTextureOffset;
			// the glass shows a corner of the big picture sheet; stretch ours over just that corner
			Vector2 low = Vector2.one, high = Vector2.zero;
			foreach (Vector2 uv in mesh.sharedMesh.uv) { low = Vector2.Min(low, uv); high = Vector2.Max(high, uv); }
			material.mainTexture = screen;
			material.mainTextureScale = new Vector2(1 / (high.x - low.x), 1 / (high.y - low.y));
			material.mainTextureOffset = new Vector2(-low.x / (high.x - low.x), -low.y / (high.y - low.y));
			Restart();
		}

		public void Leave() { material.mainTexture = before; material.mainTextureScale = beforeScale; material.mainTextureOffset = beforeOffset; UnityEngine.Object.Destroy(screen); }

		float Any(float a, float b) { return a + (b - a) * (float)dice.NextDouble(); }
		void Dot(float px, float py, Color32 c) { int i = Mathf.RoundToInt(px), j = Mathf.RoundToInt(py); if (i >= 0 && j >= 0 && i < W && j < H) dots[j * W + i] = c; }
		void Line(float x0, float y0, float x1, float y1, Color32 c) { int n = (int)Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) + 1; for (int i = 0; i <= n; ++i) Dot(Mathf.Lerp(x0, x1, (float)i / n), Mathf.Lerp(y0, y1, (float)i / n), c); }
		void Block(float px, float py, int w, int h, Color32 c) { for (int j = 0; j < h; ++j) for (int i = 0; i < w; ++i) Dot(px + i, py + j, c); }
		void Ball(float px, float py, float r, Color32 c) { for (int j = -(int)r; j <= r; ++j) for (int i = -(int)r; i <= r; ++i) if (i * i + j * j <= r * r) Dot(px + i, py + j, c); }

		static readonly string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789:!-. ";
		static readonly string[] shapes = { "757", "", "" };
		static readonly int[] font = { 0x2BED, 0x6BAE, 0x3923, 0x6B6E, 0x79A7, 0x79A4, 0x396B, 0x5BED, 0x7497, 0x126A, 0x5BAD, 0x4927, 0x5FED, 0x6B6D, 0x2B6A, 0x6BA4, 0x2B73, 0x6BAD, 0x388E, 0x7492, 0x5B6F, 0x5B6A, 0x5BFD, 0x5AAD, 0x5A92, 0x72A7, 0x7B6F, 0x2C97, 0x62A7, 0x628E, 0x5BC9, 0x798E, 0x39EF, 0x7252, 0x7BEF, 0x7BCE, 0x0410, 0x2482, 0x01C0, 0x0002, 0 };
		void Write(string text, int px, int py, Color32 c) { foreach (char letter in text) { int k = letters.IndexOf(letter); int bits_ = k < 0 ? 0 : font[k]; for (int b = 0; b < 15; ++b) if ((bits_ >> (14 - b) & 1) == 1) Dot(px + b % 3, py - b / 3, c); px += 4; } }
		void Middle(string text, int py, Color32 c) { Write(text, (W - text.Length * 4 + 1) / 2, py, c); }

		static readonly Color32 white = new Color32(240, 240, 240, 255), grey = new Color32(130, 135, 145, 255), red = new Color32(240, 80, 60, 255), orange = new Color32(255, 170, 60, 255), green = new Color32(90, 230, 120, 255), blue = new Color32(90, 170, 255, 255), purple = new Color32(170, 90, 220, 255), night = new Color32(6, 8, 16, 255);

		void Restart() { Score = 0; level = 1; lives = 3; isOver = false; time = 0; Place(); sound("coin"); }

		void Place()
		{
			bits.Clear(); more.Clear(); wait = 0; vx = vy = turn = 0;
			switch (Game)
			{
				case "lander":
					x = Any(20, 76); y = 104; vx = Any(-7, 7); fuel = Mathf.Max(45, 105 - level * 8);
					float ground = Any(10, 26);
					int pad = 3 + dice.Next(8), wide = level > 4 ? 1 : 2;
					for (int i = 0; i <= 16; ++i) { if (i <= pad || i > pad + wide) ground = Mathf.Clamp(ground + Any(-9, 9), 5, 38); bits.Add(new Vector3(i * 6, ground, i > pad && i <= pad + wide ? 1 : 0)); }
					break;
				case "dodge": x = 48; y = 14; for (int i = 0; i < 24; ++i) more.Add(new Vector3(Any(0, W), Any(0, H), Any(0.3f, 1))); break;
				default: x = 1; y = 1; for (int i = 0; i < 9; ++i) bits.Add(Vector3.zero); break;
			}
		}

		// ax: left and right, ay: down and up, isFiring: held down
		public void Tick(float dt, float ax, float ay, bool isFiring)
		{
			if (Time.unscaledTime < next) return;
			const float step = 1 / 30f;
			next = Time.unscaledTime + step;
			time += step;
			for (int i = 0; i < dots.Length; ++i) dots[i] = night;
			held = isFiring ? held + 1 : 0;
			if (isOver)
			{
				Middle("GAME OVER", 74, red); Middle("SCORE " + Score, 62, white); Middle("BEST " + Best, 53, orange); if (time % 1 < 0.6f) Middle("SPACE", 36, green);
				if (held == 1 && time > 1) Restart();
			}
			else if (Game == "lander") Lander(step, ax, ay > 0.1f || isFiring);
			else if (Game == "dodge") Debris(step, ax, ay);
			else Kraken(step, ax, ay);
			screen.SetPixels32(dots); screen.Apply(false);
		}

		void Lose() { Best = Mathf.Max(Best, Score); isOver = true; time = 0; sound("boom"); }

		void Lander(float dt, float ax, bool isBurning)
		{
			for (int i = 0; i < 24; ++i) Dot((i * 37) % W, 45 + (i * 53) % 72, grey);
			for (int i = 0; i + 1 < bits.Count; ++i) { bool isPad = bits[i + 1].z > 0; Line(bits[i].x, bits[i].y, bits[i + 1].x, bits[i + 1].y, isPad ? green : grey); if (!isPad) for (int k = 0; k < 6; ++k) Line(bits[i].x + k, 0, bits[i].x + k, Mathf.Lerp(bits[i].y, bits[i + 1].y, k / 6f) - 1, new Color32(52, 54, 60, 255)); }
			if (wait > 0)
			{
				wait -= dt;
				if (vy < -900) for (int i = 0; i < 40; ++i) Dot(x + Any(-9, 9) * (1.4f - wait), y + Any(-6, 11) * (1.4f - wait), i % 2 == 0 ? orange : red); else { Middle("THE EAGLET", 84, green); Middle("HAS LANDED", 76, green); Ship(); }
				if (wait <= 0) { if (vy < -900) { if (--lives <= 0) { Lose(); return; } } else ++level; Place(); }
			}
			else
			{
				turn = Mathf.Clamp(turn + ax * 130 * dt, -90, 90);
				vy -= 8.5f * dt;
				bool burns = isBurning && fuel > 0;
				if (burns) { fuel -= 16 * dt; vx += Mathf.Sin(turn * Mathf.Deg2Rad) * 25 * dt; vy += Mathf.Cos(turn * Mathf.Deg2Rad) * 25 * dt; float a = turn * Mathf.Deg2Rad; for (int i = 0; i < 5; ++i) Dot(x - Mathf.Sin(a) * (4 + i) + Any(-1, 1), y - Mathf.Cos(a) * (4 + i), i < 2 ? white : orange); }
				x = (x + vx * dt + W) % W; y += vy * dt;
				int at = Mathf.Clamp((int)(x / 6), 0, bits.Count - 2);
				float ground = Mathf.Lerp(bits[at].y, bits[at + 1].y, (x - bits[at].x) / 6);
				if (y < ground + 4)
				{
					y = ground + 4;
					bool isGood = bits[at + 1].z > 0 && vy > -13 && Mathf.Abs(vx) < 7 && Mathf.Abs(turn) < 22;
					if (isGood) { Score += 50 * level + (int)fuel; vy = 0; turn = 0; wait = 1.8f; sound("win"); } else { vy = -999; wait = 1.4f; sound("boom"); }
				}
				Ship();
			}
			Write("S" + Score, 2, H - 3, white); Write("L" + level, 42, H - 3, white); for (int i = 0; i < lives; ++i) Block(80 + i * 5, H - 7, 3, 4, orange); Block(2, H - 13, (int)(fuel * 0.4f), 2, fuel > 25 ? green : red); if (vy < -13 && time % 0.4f < 0.2f && wait <= 0) Middle("TOO FAST", H - 18, red);
		}

		void Ship()
		{
			float a = turn * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
			Action<float, float, float, float, Color32> line = (x0, y0, x1, y1, col) => Line(x + x0 * c + y0 * s, y - x0 * s + y0 * c, x + x1 * c + y1 * s, y - x1 * s + y1 * c, col);
			line(-2, -1, -1, 4, white); line(2, -1, 1, 4, white); line(-1, 4, 1, 4, white); line(-2, -1, 2, -1, white); line(-2, -1, -4, -4, grey); line(2, -1, 4, -4, grey); line(0, 1, 0, 2, blue);
		}

		void Debris(float dt, float ax, float ay)
		{
			for (int i = 0; i < more.Count; ++i) { Vector3 star = more[i]; star.y -= star.z * 40 * dt; if (star.y < 0) { star.y = H; star.x = Any(0, W); } more[i] = star; Dot(star.x, star.y, grey); }
			x = Mathf.Clamp(x + ax * 62 * dt, 4, W - 5); y = Mathf.Clamp(y + ay * 48 * dt, 8, 70);
			wait -= dt; level = 1 + (int)(time / 12);
			if (wait <= 0) { wait = Mathf.Max(0.13f, 0.62f - level * 0.06f); bits.Add(new Vector3(Any(3, W - 3), H + 5, Any(1.6f, 4.6f))); }
			for (int i = bits.Count - 1; i >= 0; --i)
			{
				Vector3 rock = bits[i]; rock.y -= (24 + level * 7 + rock.z * 3) * dt; bits[i] = rock;
				Ball(rock.x, rock.y, rock.z, rock.z > 3 ? new Color32(150, 125, 100, 255) : grey);
				if (rock.y < -6) { bits.RemoveAt(i); Score += 5; continue; }
				if (new Vector2(rock.x - x, rock.y - y).magnitude > rock.z + 2.4f) continue;
				bits.RemoveAt(i);
				for (int k = 0; k < 30; ++k) Dot(x + Any(-9, 9), y + Any(-9, 9), k % 2 == 0 ? orange : red);
				if (--lives <= 0) { Lose(); return; }
				sound("zap");
			}
			turn = 0; Ship(); if (time % 0.1f < 0.06f) { Dot(x, y - 4, orange); Dot(x, y - 5, red); }
			Write("S" + Score, 2, H - 3, white); for (int i = 0; i < lives; ++i) Block(80 + i * 5, H - 7, 3, 4, orange);
		}

		float moved;
		void Kraken(float dt, float ax, float ay)
		{
			moved -= dt;
			if (moved <= 0 && (Mathf.Abs(ax) > 0.3f || Mathf.Abs(ay) > 0.3f)) { x = Mathf.Clamp(x + (Mathf.Abs(ax) > 0.3f ? Mathf.Sign(ax) : 0), 0, 2); y = Mathf.Clamp(y + (Mathf.Abs(ay) > 0.3f ? Mathf.Sign(ay) : 0), 0, 2); moved = 0.17f; }
			wait -= dt; level = 1 + (int)(time / 10);
			if (wait <= 0) { wait = Mathf.Max(0.28f, 1.05f - level * 0.09f); int at = dice.Next(9); if (bits[at].x <= 0) bits[at] = new Vector3(Mathf.Max(0.75f, 2.1f - level * 0.12f), dice.Next(6) == 0 ? 1 : 0, 0); }
			for (int i = 0; i < 9; ++i)
			{
				float cx = 18 + i % 3 * 30, cy = 24 + i / 3 * 28; Vector3 bit = bits[i];
				Ball(cx, cy - 4, 9, new Color32(16, 40, 52, 255));
				bool isAimed = (int)x == i % 3 && (int)y == i / 3;
				if (bit.x > 0)
				{
					bit.x -= dt; bits[i] = bit; bool isJeb = bit.y > 0;
					if (isJeb) { Ball(cx, cy + 3, 7, new Color32(120, 180, 70, 255)); Ball(cx - 3, cy + 5, 2, white); Ball(cx + 3, cy + 5, 2, white); Dot(cx - 3, cy + 5, night); Dot(cx + 3, cy + 5, night); Line(cx - 4, cy, cx + 4, cy, white); }
					else for (int k = 0; k < 14; ++k) { float w = Mathf.Sin(time * 9 + k * 0.5f) * k * 0.25f; Block(cx - 2 + w, cy - 5 + k, k < 9 ? 5 : 3, 1, k % 4 == 0 ? new Color32(220, 150, 250, 255) : purple); }
					if (bit.x <= 0 && !isJeb) { if (--lives <= 0) { Lose(); return; } sound("zap"); }
					if (held == 1 && isAimed) { bits[i] = Vector3.zero; if (isJeb) { if (--lives <= 0) { Lose(); return; } sound("boom"); } else { Score += 10 * level; sound("coin"); } }
				}
				if (isAimed) { Color32 c = held > 0 && held < 5 ? white : orange; Line(cx - 11, cy + 10, cx - 7, cy + 10, c); Line(cx - 11, cy + 10, cx - 11, cy + 6, c); Line(cx + 11, cy + 10, cx + 7, cy + 10, c); Line(cx + 11, cy + 10, cx + 11, cy + 6, c); Line(cx - 11, cy - 12, cx - 7, cy - 12, c); Line(cx + 11, cy - 12, cx + 7, cy - 12, c); }
			}
			Write("S" + Score, 2, H - 3, white); for (int i = 0; i < lives; ++i) Block(80 + i * 5, H - 7, 3, 4, orange); if (time < 4) Middle("HIT THE KRAKEN", H - 12, green); else if (time < 7) Middle("NOT JEB", H - 12, red);
		}
	}
}
