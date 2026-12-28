using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FiveNightsAtJeb
{
	// How bright every room is right now
	public class RoomLight
	{
		public Room Room;
		public readonly List<Material> Materials = new List<Material>();
		public bool IsOn = true; // the switch
		public float Lamps = 1, Accent = 1; // steered by the night: 0 is out
		public float Flicker = 1;
		public Color Main, Glow; // the result
		public int Changed;
	}

	// Lamps, signs and screens: the baked light of a room, dimmed and coloured, and things that shine by themselves
	public class Lights
	{
		class Shine { public readonly List<Material> Materials = new List<Material>(); public Color Colour = Color.white; }

		readonly Dictionary<string, RoomLight> rooms = new Dictionary<string, RoomLight>();
		readonly Dictionary<string, Shine> shines = new Dictionary<string, Shine>();
		readonly Dictionary<Material, Material> own = new Dictionary<Material, Material>();
		readonly Floor floor;
		public float Day = 1; // 0 is night
		float boost = 1; // for the security cameras
		static readonly int lightColour1 = Shader.PropertyToID("_LightColor1"), lightColour2 = Shader.PropertyToID("_LightColor2"), colour = Shader.PropertyToID("_Color");
		readonly float full;
		static MaterialPropertyBlock noAir;

		public Lights(Floor floor)
		{
			this.floor = floor;
			foreach (Room room in floor.Rooms) rooms[room.Name] = new RoomLight { Room = room };
			full = Mathf.Pow(Plan.Get.Range, 1 / 2.2f);
		}

		public RoomLight this[string room] { get { RoomLight light; return room != null && rooms.TryGetValue(room, out light) ? light : null; } }
		public IEnumerable<RoomLight> All { get { return rooms.Values; } }

		// Gives everything below here materials of its own, so nothing done to them touches the model the game keeps
		public void Take(Transform root)
		{
			if (noAir == null)
			{
				noAir = new MaterialPropertyBlock();
				noAir.CopySHCoefficientArraysFrom(new[] { new SphericalHarmonicsL2() });
			}
			foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
			{
				Material[] shared = renderer.sharedMaterials;
				bool isBaked = false;
				for (int i = 0; i < shared.Length; ++i) { shared[i] = Own(shared[i]); if (shared[i] != null && shared[i].name.StartsWith("lit|")) isBaked = true; }
				renderer.sharedMaterials = shared;
				if (!isBaked) continue;
				// its light is painted on: the world outside must not add any
				renderer.lightProbeUsage = LightProbeUsage.CustomProvided;
				renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
				renderer.SetPropertyBlock(noAir);
			}
		}

		Material Own(Material from)
		{
			if (from == null) return null;
			Material mine;
			if (own.TryGetValue(from, out mine)) return mine;
			mine = new Material(from) { name = from.name.Replace(" (Instance)", "") };
			own[from] = own[mine] = mine;
			string[] words = mine.name.Split('|');
			if (words.Length < 3) return mine;
			if (words[0] == "lit")
			{
				mine.SetTexture("_LightMap", Plan.Get.Light);
				RoomLight room = this[words[1]];
				if (room != null) { room.Materials.Add(mine); room.Changed = 0; }
			}
			else if (words[2].StartsWith("glow:"))
			{
				string name = words[2].Substring(5).TrimEnd('@');
				Shine shine;
				if (!shines.TryGetValue(name, out shine)) shines[name] = shine = new Shine { Colour = Usual(name) };
				shine.Materials.Add(mine);
				mine.SetColor(colour, shine.Colour);
			}
			return mine;
		}

		static Color Usual(string name)
		{
			switch (name)
			{
				case "exit": case "marquee": case "juke": case "vend": case "timeclock": case "mission": case "stage": case "bdoor_west": case "bdoor_east": case "radio": case "monitor2": return Color.white;
				case "neon": return new Color(1, 0.35f, 0.84f);
				case "foot": case "flame": case "lantern": return new Color(1, 0.82f, 0.54f);
				case "beacon": case "rec": return new Color(1, 0.19f, 0.1f);
				case "spot1": return new Color(1, 0.42f, 0.42f);
				case "spot2": return new Color(1, 0.94f, 0.69f);
				case "spot3": return new Color(0.48f, 0.66f, 1);
				case "oven": case "heater": return new Color(0.9f, 0.55f, 0.2f);
				case "off": case "lens": case "microdoor": return new Color(0.04f, 0.045f, 0.05f);
				case "till": case "micro": case "battery": return new Color(0.29f, 0.8f, 0.43f);
				case "fridge": case "hood": return new Color(0.9f, 0.95f, 1);
				case "desklamp": return new Color(1, 0.9f, 0.6f);
				case "monitor": return new Color(0.1f, 0.13f, 0.15f);
				case "phone": return new Color(0.2f, 0.02f, 0.02f);
				case "door_west": case "door_east": case "blight_west": case "blight_east": return new Color(0.45f, 0.45f, 0.42f);
				default: return name.StartsWith("lamp_") ? new Color(1, 0.96f, 0.85f) : Color.white;
			}
		}

		public Color Glow(string name) { Shine shine; return shines.TryGetValue(name, out shine) ? shine.Colour : Color.black; }
		public Color UsualGlow(string name) { return Usual(name); }

		public void Glow(string name, Color to)
		{
			Shine shine;
			if (!shines.TryGetValue(name, out shine) || shine.Colour == to) return;
			shine.Colour = to;
			foreach (Material material in shine.Materials) material.SetColor(colour, to);
		}

		public List<Material> GlowMaterials(string name) { Shine shine; return shines.TryGetValue(name, out shine) ? shine.Materials : new List<Material>(); }

		// Every frame: what the switches, the hour and the Electric Charge make of it
		public void Tick(float dt)
		{
			foreach (RoomLight light in rooms.Values)
			{
				Room room = light.Room;
				float lamps = (light.IsOn ? 1 : 0.05f) * light.Lamps * light.Flicker;
				Color main = Color.Lerp(room.Night, room.Day, Day) * lamps, glow = room.Accent * (light.Accent * Mathf.Lerp(1, 0.4f, Day));
				if (Same(main, light.Main) && Same(glow, light.Glow)) continue;
				light.Main = main; light.Glow = glow;
				++light.Changed;
				Paint(light, 1);
				Color bulb = new Color(1, 0.96f, 0.85f) * Mathf.Clamp01(lamps * Mathf.Lerp(room.Name == "office" ? 0.95f : 0.12f, 1, Day));
				bulb.a = 1;
				Glow("lamp_" + room.Name, bulb);
			}
		}

		static bool Same(Color a, Color b) { return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.004f; }

		void Paint(RoomLight light, float times)
		{
			Color main = light.Main * (full * times), glow = light.Glow * (full * Mathf.Min(times, 1.5f));
			if (times > 1.01f) main += new Color(0.10f, 0.11f, 0.10f) * full; // cameras see a little in the dark
			main.a = glow.a = 1;
			foreach (Material material in light.Materials) { material.SetColor(lightColour1, main); material.SetColor(lightColour2, glow); }
		}

		// Security cameras show more than eyes do
		public void Boost(float times)
		{
			if (Mathf.Approximately(boost, times)) return;
			boost = times;
			foreach (RoomLight light in rooms.Values) Paint(light, times);
		}

		// The light on something that isn't part of the building
		static readonly SphericalHarmonicsL2[] one = new SphericalHarmonicsL2[1];

		public void Air(Vector3 at, Quaternion building, MaterialPropertyBlock into, float extra = 1, Color own = new Color())
		{
			Room room = floor.RoomAt(new Vector2(at.x, at.z));
			RoomLight light = room == null ? null : this[room.Name];
			SphericalHarmonicsL2 sh = new SphericalHarmonicsL2();
			if (light != null)
			{
				float[] air = Plan.Get.Air(at);
				for (int layer = 0; layer < 2; ++layer)
				{
					Color tint = (layer == 0 ? light.Main : light.Glow) * extra;
					float strength = air[4 * layer];
					if (strength <= 1e-4f) continue;
					float shown = Mathf.Pow(strength, 1 / 2.2f);
					Vector3 way = building * new Vector3(air[4 * layer + 1], air[4 * layer + 2], air[4 * layer + 3]) * (shown / strength * 0.62f);
					way = Vector3.ClampMagnitude(way, shown * 0.95f);
					for (int c = 0; c < 3; ++c)
					{
						float k = tint[c];
						sh[c, 0] += shown * k;
						sh[c, 1] += way.y * k; sh[c, 2] += way.z * k; sh[c, 3] += way.x * k;
					}
				}
			}
			for (int c = 0; c < 3; ++c) sh[c, 0] += own[c];
			one[0] = sh;
			into.CopySHCoefficientArraysFrom(one);
		}

		public void Destroy()
		{
			foreach (Material material in own.Values) if (material != null) UnityEngine.Object.Destroy(material);
			own.Clear();
		}
	}

	// The sun and the ship's lamps shine through walls in cabins. In here they'd light up the night, so they're off while the inside is drawn.
	public class SunBlock : IDisposable
	{
		readonly List<Light> found = new List<Light>(), off = new List<Light>();
		float lookAgain;
		public readonly List<Light> Mine = new List<Light>();
		public Func<Camera, bool> IsInside = camera => false;
		const int Inside = 1 << 16 | 1 << 20;
		Camera at;

		public SunBlock() { Camera.onPreCull += Before; Camera.onPostRender += After; }
		public void Dispose() { Back(); Camera.onPreCull -= Before; Camera.onPostRender -= After; }

		void Before(Camera camera)
		{
			if (Settings.OtherLights || !IsInside(camera)) return;
			Back();
			if (Time.unscaledTime > lookAgain)
			{
				lookAgain = Time.unscaledTime + 1.5f;
				found.Clear();
				foreach (Light light in UnityEngine.Object.FindObjectsOfType<Light>()) if (!Mine.Contains(light) && (light.cullingMask & Inside) != 0) found.Add(light);
			}
			foreach (Light light in found) if (light != null && light.enabled) { light.enabled = false; off.Add(light); }
			at = camera;
		}

		void After(Camera camera) { if (camera == at) Back(); }
		void Back() { foreach (Light light in off) if (light != null) light.enabled = true; off.Clear(); at = null; }
	}
}
