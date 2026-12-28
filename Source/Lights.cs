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
				// Deferred hides what's behind a window with a second material. That's right for a view outside, but behind these two somebody may be standing.
				if (IsOfficeGlass(renderer, shared)) shared = new[] { shared[0] };
				renderer.sharedMaterials = shared;
				kept.Add(new KeyValuePair<MeshRenderer, Material[]>(renderer, shared));
				if (!isBaked) continue;
				// its light is painted on: the world outside must not add any
				renderer.lightProbeUsage = LightProbeUsage.CustomProvided;
				renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
				renderer.SetPropertyBlock(noAir);
			}
		}

		static bool IsOfficeGlass(MeshRenderer renderer, Material[] all) { return all.Length > 1 && all[0] != null && renderer.name.StartsWith("room_office") && all[0].name.Contains("|glass"); }

		// Now and then another mod gives the walls copies of their materials, and then the light switches would do nothing. A few are looked at every frame, all of them when somebody comes in.
		readonly List<KeyValuePair<MeshRenderer, Material[]>> kept = new List<KeyValuePair<MeshRenderer, Material[]>>();
		int next;
		public void Keep(bool isAll)
		{
			for (int left = isAll ? kept.Count : Mathf.Min(12, kept.Count); left > 0; --left)
			{
				next = (next + 1) % kept.Count;
				MeshRenderer renderer = kept[next].Key;
				Material[] mine = kept[next].Value;
				if (renderer == null || mine.Length == 0 || renderer.sharedMaterial == mine[0]) continue;
				Material[] now = renderer.sharedMaterials;
				bool isTaken = false;
				for (int i = 0; i < now.Length; ++i)
				{
					if (now[i] == null) continue;
					string name = now[i].name.Replace(" (Instance)", "");
					foreach (Material one in mine) if (one != null && one != now[i] && one.name == name) { now[i] = one; isTaken = true; break; }
				}
				if (!isTaken) continue;
				if (IsOfficeGlass(renderer, now)) now = new[] { now[0] };
				renderer.sharedMaterials = now;
			}
		}

		Material Own(Material from)
		{
			if (from == null) return null;
			Material mine;
			if (own.TryGetValue(from, out mine)) return mine;
			mine = new Material(from) { name = from.name.Replace(" (Instance)", "") };
			own[from] = own[mine] = mine;
			if (mine.name.EndsWith("|glass")) mine.renderQueue = 3100; // after everything, glowing eyes too: whatever is drawn after glass is gone behind it
			Simplify(mine);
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

		// Under the Deferred mod KSP's own shaders no longer know what light a single thing gets, and it'd be black in here. The plain ones, which every kerbal's face has, still do.
		static void Simplify(Material material)
		{
			string name = material.shader.name;
			if (!name.StartsWith("KSP/") && !name.StartsWith("Shaddy/")) return;
			foreach (string other in new[] { "Alpha", "Unlit", "Particles", "InternalSpace", "FX" }) if (name.Contains(other)) return;
			Shader plain = Shader.Find("Legacy Shaders/" + (name.Contains("Bumped") ? "Bumped Specular" : name.Contains("Specular") ? "Specular" : "Diffuse"));
			if (plain != null) material.shader = plain;
		}

		// For things that came from elsewhere: a copy of the material where one is needed, or the same one
		readonly Dictionary<Material, Material> simple = new Dictionary<Material, Material>();
		public Material Simple(Material from)
		{
			if (from == null) return null;
			Material mine;
			if (simple.TryGetValue(from, out mine)) return mine;
			mine = new Material(from) { name = from.name };
			Simplify(mine);
			if (mine.shader == from.shader) { UnityEngine.Object.Destroy(mine); mine = from; }
			return simple[from] = mine;
		}
		public void Simplify(Renderer renderer)
		{
			Material[] all = renderer.sharedMaterials;
			bool isNew = false;
			for (int i = 0; i < all.Length; ++i) { Material plain = Simple(all[i]); if (plain != all[i]) { all[i] = plain; isNew = true; } }
			if (isNew) renderer.sharedMaterials = all;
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
			foreach (KeyValuePair<Material, Material> pair in simple) if (pair.Value != null && pair.Value != pair.Key) UnityEngine.Object.Destroy(pair.Value);
			simple.Clear();
		}
	}

	// The real crew sits in the same painted light. They're only guests here: when nobody looks they get their own looks back.
	public class Guests
	{
		class Skin { public Renderer Renderer; public Material[] Before, Mine; public LightProbeUsage Usage; }
		class Guest { public Kerbal Kerbal; public readonly List<Skin> Skins = new List<Skin>(); public readonly MaterialPropertyBlock Air = new MaterialPropertyBlock(); }
		readonly List<Guest> all = new List<Guest>();
		float lookAgain;

		public void Tick(Part part, Transform building, Lights lights)
		{
			if (Time.unscaledTime > lookAgain)
			{
				lookAgain = Time.unscaledTime + 1;
				foreach (ProtoCrewMember member in part.protoModuleCrew) if (member.KerbalRef != null) Welcome(member.KerbalRef, lights);
			}
			for (int i = all.Count - 1; i >= 0; --i)
			{
				Guest guest = all[i];
				Vector3 at = guest.Kerbal == null ? Vector3.zero : building.InverseTransformPoint(guest.Kerbal.transform.position);
				if (guest.Kerbal == null || guest.Kerbal.InPart != part || Mathf.Abs(at.x) > 6.4f || Mathf.Abs(at.z) > 5.9f || Mathf.Abs(at.y) > 2.5f) { GoodBye(guest); all.RemoveAt(i); continue; }
				lights.Air(at + Vector3.up * 0.45f, building.rotation, guest.Air);
				foreach (Skin skin in guest.Skins) if (skin.Renderer != null) skin.Renderer.SetPropertyBlock(guest.Air);
			}
		}

		void Welcome(Kerbal kerbal, Lights lights)
		{
			Guest guest = all.Find(g => g.Kerbal == kerbal);
			if (guest == null) all.Add(guest = new Guest { Kerbal = kerbal });
			foreach (Renderer renderer in kerbal.GetComponentsInChildren<Renderer>(true))
			{
				if (!(renderer is SkinnedMeshRenderer) && !(renderer is MeshRenderer)) continue;
				Skin skin = guest.Skins.Find(s => s.Renderer == renderer);
				if (skin == null) guest.Skins.Add(skin = new Skin { Renderer = renderer, Usage = renderer.lightProbeUsage });
				Material[] now = renderer.sharedMaterials;
				if (skin.Mine != null && Same(now, skin.Mine)) continue;
				skin.Before = now; // also when another mod has dressed him since
				lights.Simplify(renderer);
				skin.Mine = renderer.sharedMaterials;
				renderer.lightProbeUsage = LightProbeUsage.CustomProvided;
			}
		}

		static bool Same(Material[] a, Material[] b) { if (a.Length != b.Length) return false; for (int i = 0; i < a.Length; ++i) if (a[i] != b[i]) return false; return true; }

		static void GoodBye(Guest guest)
		{
			foreach (Skin skin in guest.Skins)
			{
				if (skin.Renderer == null) continue;
				if (Same(skin.Renderer.sharedMaterials, skin.Mine)) skin.Renderer.sharedMaterials = skin.Before;
				skin.Renderer.lightProbeUsage = skin.Usage;
				skin.Renderer.SetPropertyBlock(null);
			}
		}

		public void Leave() { foreach (Guest guest in all) GoodBye(guest); all.Clear(); lookAgain = 0; }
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
