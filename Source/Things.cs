using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

namespace FiveNightsAtJeb
{
	// One thing in the building that does something when you click it
	public class Thing
	{
		public Transform Node;
		public string Kind, Label, Room, Sound;
		public ConfigNode More;
		public Vector3 Home;
		public Quaternion HomeTurn;
		public Vector3 Turn, Move; // how far it opens
		public float At, Want, Speed = 2.6f; // 0 closed, 1 open
		public float Wobble, Swing, Spin;
		public bool IsOn;
		public int Count;
		public float Until; // something that ends by itself
		public MeshFilter[] Meshes;
		public Transform Knob;
		public float Push;

		// loose things
		public Rigidbody Body;
		public Collider[] Solids;
		public Renderer[] Skins;
		public MaterialPropertyBlock Air;
		public Vector3 LitAt = Vector3.one * 1e6f;
		public int LitFor = -1;
		public bool IsCopy;
		public int Bites;

		public string Get(string name) { return More == null ? null : More.GetValue(name); }
		public float Number(string name, float usual) { string text = Get(name); return text == null ? usual : Plan.Numbers(text)[0]; }
		public Vector3 Point(string name) { string text = Get(name); return text == null ? Vector3.zero : Plan.Point(text); }
		public Transform Part(string name) { foreach (Transform child in Node) if (child.name == name) return child; return null; }
	}

	public class Things
	{
		readonly Diner diner;
		readonly Transform root, yard; // the building, and where things that move about belong
		public readonly List<Thing> All = new List<Thing>();
		readonly Dictionary<Collider, Thing> byCollider = new Dictionary<Collider, Thing>();
		readonly List<Thing> loose = new List<Thing>(), moving = new List<Thing>();
		public Thing Held;
		Vector3 heldAt;
		static readonly HashSet<string> airy = new HashSet<string> { "balloon", "poster", "read", "switch", "eye", "clock", "pinata", "curtain", "glow", "breaker", "doorbutton", "lightbutton", "gauge", "burner", "flush", "tap", "valve", "poke", "spin" }; // you can walk through where these are

		public Things(Diner diner, Transform root, Transform yard)
		{
			this.diner = diner; this.root = root; this.yard = yard;
			Dictionary<string, Transform> nodes = new Dictionary<string, Transform>();
			foreach (Transform node in root.GetComponentsInChildren<Transform>(true)) nodes[node.name] = node;
			foreach (ConfigNode node in Plan.Get.Things)
			{
				Transform at;
				if (!nodes.TryGetValue(node.GetValue("node"), out at)) { Boot.Log("the model has no " + node.GetValue("node")); continue; }
				Add(at, node);
			}
		}

		Thing Add(Transform at, ConfigNode node)
		{
			Thing thing = new Thing { Node = at, Kind = node.GetValue("kind"), Label = node.GetValue("label"), Room = node.GetValue("room"), More = node, Sound = node.GetValue("sound"), Home = at.localPosition, HomeTurn = at.localRotation };
			thing.Turn = thing.Point("turn"); thing.Move = thing.Point("move");
			thing.Meshes = at.GetComponentsInChildren<MeshFilter>(true);
			thing.Solids = at.GetComponentsInChildren<Collider>(true);
			thing.Knob = thing.Part("knob");
			foreach (Collider solid in thing.Solids) { byCollider[solid] = thing; if (thing.Kind == "loose") continue; if (airy.Contains(thing.Kind) && !(thing.Kind == "poke" && solid is BoxCollider && ((BoxCollider)solid).size.y > 0.3f)) solid.isTrigger = true; }
			if (thing.Get("ajar") != null) thing.At = thing.Want = thing.Number("ajar", 0);
			All.Add(thing);
			switch (thing.Kind)
			{
				case "loose": Loosen(thing); break;
				case "ksppart": Real(thing); break;
				case "spin": if (thing.Get("toggle") != null) thing.IsOn = thing.Get("on") == null; break;
				case "glow": case "glowlamp": thing.IsOn = thing.Get("music") == null; break;
				case "fan": thing.IsOn = true; break;
			}
			if (thing.At > 0) Place(thing);
			return thing;
		}

		void Real(Thing thing)
		{
			List<Renderer> skins = new List<Renderer>();
			AvailablePart part;
			GameObject copy = Effects.Part(thing.Get("part"), thing.Number("size", 0.3f), thing.Node, skins, out part);
			if (copy == null) { thing.Label = "Dust"; return; }
			thing.Label = KSP.Localization.Localizer.Format(part.title);
			foreach (Renderer skin in skins) diner.Lights.Simplify(skin);
			thing.Skins = skins.ToArray();
			thing.Air = new MaterialPropertyBlock();
			loose.Add(thing); // lit like something loose
		}

		void Loosen(Thing thing)
		{
			Transform node = thing.Node;
			node.SetParent(yard, true);
			thing.Home = node.localPosition; thing.HomeTurn = node.localRotation;
			thing.Skins = node.GetComponentsInChildren<Renderer>(true);
			foreach (Renderer skin in thing.Skins) { skin.lightProbeUsage = LightProbeUsage.CustomProvided; skin.reflectionProbeUsage = ReflectionProbeUsage.Off; }
			thing.Air = new MaterialPropertyBlock();
			float ball = thing.Number("ball", 0);
			if (ball > 0 && thing.Solids.Length > 0)
			{
				foreach (Collider old in thing.Solids) { byCollider.Remove(old); UnityEngine.Object.Destroy(old); }
				SphereCollider round = node.gameObject.AddComponent<SphereCollider>();
				round.radius = ball; round.center = Vector3.up * ball;
				thing.Solids = new Collider[] { round };
				byCollider[round] = thing;
			}
			Rigidbody body = thing.Body = node.gameObject.AddComponent<Rigidbody>();
			body.useGravity = false; body.mass = Mathf.Max(0.02f, thing.Number("mass", 0.2f)); body.drag = 0.15f; body.angularDrag = 0.4f;
			body.collisionDetectionMode = CollisionDetectionMode.Discrete; body.interpolation = RigidbodyInterpolation.Interpolate;
			body.maxAngularVelocity = 20;
			Bump bump = node.gameObject.AddComponent<Bump>();
			bump.Things = this; bump.Thing = thing;
			body.Sleep();
			loose.Add(thing);
		}

		class Bump : MonoBehaviour
		{
			public Things Things;
			public Thing Thing;
			float last;
			void OnCollisionEnter(Collision hit)
			{
				float hard = hit.relativeVelocity.magnitude;
				if (hard < 0.35f || Time.time - last < 0.09f || Time.timeSinceLevelLoad < 3) return;
				last = Time.time;
				Things.Bumped(Thing, hard);
			}
		}

		void Bumped(Thing thing, float hard)
		{
			if (diner == null || diner.Root == null || thing.Node == null) return; // on the way out
			diner.Sounds.Play(thing.Sound ?? "wood", diner.Local(thing.Node.position), Mathf.Clamp01(hard * 0.3f), UnityEngine.Random.Range(0.92f, 1.08f));
			if (thing.Get("breaks") == null || hard < 2.6f || thing == Held) return;
			diner.Sounds.Play("shatter", diner.Local(thing.Node.position), 0.8f);
			Effects.Confetti(yard, yard.InverseTransformPoint(thing.Node.position), yard.InverseTransformDirection(diner.Down), 12);
			Hide(thing);
		}

		public void Hide(Thing thing) { if (Held == thing) Held = null; thing.Node.gameObject.SetActive(false); }

		// Everything back where it was, for a new day
		public void TidyUp()
		{
			Drop();
			for (int i = loose.Count - 1; i >= 0; --i)
			{
				Thing thing = loose[i];
				if (thing.IsCopy) { foreach (Collider solid in thing.Solids) if (solid != null) byCollider.Remove(solid); All.Remove(thing); loose.RemoveAt(i); UnityEngine.Object.Destroy(thing.Node.gameObject); continue; }
				if (thing.Body == null) continue;
				thing.Node.gameObject.SetActive(true);
				thing.Node.localPosition = thing.Home; thing.Node.localRotation = thing.HomeTurn; thing.Node.localScale = Vector3.one;
				thing.Body.velocity = thing.Body.angularVelocity = Vector3.zero;
				thing.Body.Sleep();
				thing.Bites = 0; thing.LitFor = -1;
			}
			foreach (Thing thing in All)
			{
				if (thing.Kind == "balloon" || thing.Kind == "pinata") { thing.Node.gameObject.SetActive(true); thing.Count = 0; }
				if (thing.Kind == "present") { thing.Count = 0; Open(thing, 0); }
				if (thing.Kind == "breaker") thing.IsOn = false;
				if (thing.Kind == "battery") thing.Node.gameObject.SetActive(true);
			}
			foreach (RoomLight light in diner.Lights.All) light.IsOn = true;
		}

		// A second one of something that's already there
		public Thing Copy(string label, Vector3 at, Vector3 speed, float size = 1)
		{
			int copies = 0;
			Thing from = null;
			foreach (Thing thing in loose) { if (thing.IsCopy) ++copies; if (from == null && thing.Label == label && !thing.IsCopy) from = thing; }
			if (from == null || copies > 40) return null;
			GameObject made = UnityEngine.Object.Instantiate(from.Node.gameObject, yard);
			UnityEngine.Object.DestroyImmediate(made.GetComponent<Bump>());
			UnityEngine.Object.DestroyImmediate(made.GetComponent<Rigidbody>());
			made.SetActive(true);
			made.transform.localPosition = yard.InverseTransformPoint(root.TransformPoint(at)); made.transform.localRotation = UnityEngine.Random.rotation; made.transform.localScale = Vector3.one * size;
			Thing copy = Add(made.transform, from.More);
			copy.IsCopy = true;
			copy.Body.velocity = root.TransformDirection(speed);
			copy.Body.WakeUp();
			return copy;
		}

		// ---- pointing and clicking
		static readonly RaycastHit[] hits = new RaycastHit[24];

		public Thing Under(Ray ray, float reach, out RaycastHit best)
		{
			best = new RaycastHit();
			int count = Physics.RaycastNonAlloc(ray, hits, reach, 1 << 16 | 1 << 20, QueryTriggerInteraction.Collide);
			float least = float.MaxValue;
			Collider me = Walker.Body;
			for (int i = 0; i < count; ++i)
			{
				Collider solid = hits[i].collider;
				Thing thing;
				bool isThing = byCollider.TryGetValue(solid, out thing);
				if (hits[i].distance >= least || solid == me || (solid.isTrigger && !isThing) || (thing != null && thing == Held) || solid.name == Diner.NoStand) continue;
				least = hits[i].distance; best = hits[i];
			}
			if (least == float.MaxValue) return null;
			Thing found;
			return byCollider.TryGetValue(best.collider, out found) ? found : null;
		}

		// Walls, floors, tables: they all answer to a knock
		public void Knock(RaycastHit hit)
		{
			if (hit.collider == null) return;
			string[] words = hit.collider.name.Split('_');
			string kind = words.Length > 1 && words[0] == "solid" ? words[1] : "wood";
			switch (kind) { case "cloth": case "leaves": case "paper": case "loose": case "trigger": kind = "soft"; break; }
			diner.Sounds.Play(kind, diner.Local(hit.point), 0.6f, UnityEngine.Random.Range(0.95f, 1.05f));
		}

		void Say(Thing thing, string sound, float volume = 0.8f, float pitch = 1) { if (sound == "servo") sound = "servo" + UnityEngine.Random.Range(1, 4); if (!string.IsNullOrEmpty(sound)) diner.Sounds.Play(sound, diner.Local(thing.Node.position), volume, pitch); }
		public void Open(Thing thing, float want) { thing.Want = want; if (!moving.Contains(thing)) moving.Add(thing); }

		public void Use(Thing thing)
		{
			thing.Push = 1;
			switch (thing.Kind)
			{
				case "loose": Grab(thing); return;
				case "door": case "hinge": case "present":
					if (thing.Kind == "door") Away(thing, diner.Eye);
					if (thing.Kind == "present" && thing.Want < 0.5f && thing.Count++ == 0) Surprise(thing);
					Open(thing, thing.Want > 0.5f ? 0 : 1);
					Say(thing, thing.Kind == "present" ? "paper" : thing.Sound, 0.7f, thing.Want > 0.5f ? 1 : 0.9f);
					string glow = thing.Get("glow");
					if (glow == "fridge") diner.Sounds.Play("fridge", diner.Local(thing.Node.position), 0.5f);
					return;
				case "poke":
					thing.Wobble = 1;
					if (thing.Get("swing") != null) thing.Swing = 1;
					Say(thing, thing.Sound, 0.8f, UnityEngine.Random.Range(0.97f, 1.03f));
					if (thing.Sound == "spark") Effects.Sparks(yard, yard.InverseTransformPoint(thing.Node.TransformPoint(new Vector3(0.018f, -0.33f, 0))), yard.InverseTransformDirection(diner.Down));
					if (thing.Label == "Microphone" && !diner.IsNight) diner.Say(new[] { "Is this thing on?", "Ladies and gentlekerbals!", "Main sail... I mean, main act!" }[thing.Count++ % 3]);
					return;
				case "ksppart":
					thing.Wobble = 1;
					Say(thing, thing.Sound == "engine" ? "engine" : thing.Sound == "goo" ? "goo" : thing.Sound, 0.8f);
					if (thing.Sound == "engine") Effects.Steam(yard, yard.InverseTransformPoint(thing.Node.position + thing.Node.up * 0.02f), yard.InverseTransformDirection(diner.Down), 1, new Color(1, 0.7f, 0.35f, 0.7f));
					if (thing.Sound == "goo") diner.Say("The Goo looks back at you.");
					return;
				case "switch":
				{
					RoomLight light = diner.Lights[thing.Get("room")];
					if (light == null) return;
					light.IsOn = !light.IsOn;
					Say(thing, "switch", 0.7f);
					if (thing.Knob != null) thing.Knob.localRotation = Quaternion.Euler(light.IsOn ? 0 : 24, 0, 0);
					return;
				}
				case "breaker":
				{
					thing.IsOn = !thing.IsOn; // on means pulled
					foreach (string room in Halls(thing.Get("room"))) { RoomLight light = diner.Lights[room]; if (light != null) light.IsOn = !thing.IsOn; }
					if (thing.Knob != null) thing.Knob.localRotation = Quaternion.Euler(thing.IsOn ? 55 : 0, 0, 0);
					Say(thing, "breaker");
					return;
				}
				case "glow": case "glowlamp":
				{
					thing.IsOn = !thing.IsOn;
					string name = thing.Get("glow");
					diner.Lights.Glow(name, thing.IsOn || name == "radio" ? diner.Lights.UsualGlow(name) : new Color(0.03f, 0.03f, 0.03f));
					Say(thing, "switch", 0.6f);
					return;
				}
				case "spin":
					if (thing.Get("toggle") != null) { thing.IsOn = !thing.IsOn; Say(thing, "switch", 0.6f); }
					else { thing.Spin = Mathf.Min(thing.Spin + thing.Number("speed", 200), 900); Say(thing, thing.Sound, 0.6f); }
					return;
				case "tap": thing.IsOn = !thing.IsOn; Say(thing, "lid", 0.4f); Water(thing); return;
				case "flush": Say(thing, "flush"); return;
				case "burner":
				{
					thing.IsOn = !thing.IsOn;
					Say(thing, "switch", 0.6f);
					if (thing.Knob == null) thing.Node.localRotation = thing.HomeTurn * Quaternion.Euler(0, 0, thing.IsOn ? -90 : 0);
					Fire(thing);
					return;
				}
				case "valve": thing.Spin = 500; Say(thing, "steam"); Effects.Steam(yard, yard.InverseTransformPoint(thing.Node.position), yard.InverseTransformDirection(thing.Node.up), 1, new Color(0.9f, 0.92f, 0.95f, 0.5f)); return;
				case "spray":
				{
					Say(thing, "spray");
					Vector3 from = thing.Node.TransformPoint(new Vector3(0.045f, 0.12f, -0.03f));
					Effects.Steam(yard, yard.InverseTransformPoint(from), yard.InverseTransformDirection(-thing.Node.forward), 1.6f, new Color(0.95f, 0.97f, 1, 0.75f));
					return;
				}
				case "balloon": Say(thing, "pop", 0.9f); Effects.Confetti(yard, yard.InverseTransformPoint(thing.Node.position), yard.InverseTransformDirection(diner.Down), 14); thing.Node.gameObject.SetActive(false); return;
				case "pinata":
					thing.Swing = 1; thing.Wobble = 1;
					Say(thing, "box");
					if (++thing.Count < 4) return;
					Say(thing, "crack"); Say(thing, "blower", 0.6f);
					Vector3 there = diner.Local(thing.Node.position);
					Effects.Confetti(yard, yard.InverseTransformPoint(thing.Node.position), yard.InverseTransformDirection(diner.Down), 120);
					for (int i = 0; i < 7; ++i) Copy(i % 3 == 0 ? "Jeb plush" : "Snacks", there + UnityEngine.Random.insideUnitSphere * 0.08f, UnityEngine.Random.insideUnitSphere * 1.2f);
					thing.Node.gameObject.SetActive(false);
					return;
				case "cake":
					thing.IsOn = !thing.IsOn; // on means blown out
					for (int i = 0; i < 5; ++i) { Transform flame = thing.Part("flame" + i); if (flame != null) flame.gameObject.SetActive(!thing.IsOn); }
					Say(thing, thing.IsOn ? "blower" : "switch");
					if (thing.IsOn) { diner.Say("You wish for more boosters."); Effects.Confetti(yard, yard.InverseTransformPoint(thing.Node.position + thing.Node.up * 0.2f), yard.InverseTransformDirection(diner.Down)); }
					return;
				case "head": thing.Until = Time.time + 6; Say(thing, "servo"); if (UnityEngine.Random.value < (diner.IsNight ? 0.5f : 0.15f)) Say(thing, "itsme", 0.7f); return;
				case "poster":
					if (thing.Get("creepy") != null) { Say(thing, "paper", 0.5f); if (diner.IsNight) Say(thing, "itsme", 0.6f); return; }
					if ((thing.Get("pic") ?? "").StartsWith("poster_") && !(thing.Get("pic") ?? "").Contains("rules") && !(thing.Get("pic") ?? "").Contains("dres")) Say(thing, "honk", 0.7f); else Say(thing, "paper", 0.5f);
					thing.Wobble = 0.5f;
					return;
				case "mirror": Say(thing, "squeak", 0.3f, 1.5f); if (diner.IsNight && UnityEngine.Random.value < 0.4f) { diner.Say("There's somebody behind you."); Say(thing, "breath", 0.8f); } return;
				case "clock": Say(thing, "glass", 0.5f); return;
				case "shutter": Open(thing, thing.Want > 0.5f ? 0 : 1); Say(thing, "drawer"); return;
				case "curtain":
					if (thing.Get("which") == "stage") foreach (Thing other in All) if (other.Kind == "curtain" && other.Get("which") == "stage") Open(other, other.Want > 0.5f ? 0 : 1);
					if (!diner.IsNight && thing.Get("which").StartsWith("cove")) diner.PeekIntoCove();
					Say(thing, "cloth");
					return;
				case "dispense":
				{
					thing.Wobble = 0.6f;
					Vector3 from = diner.Local(thing.Node.TransformPoint(thing.Point("from"))), way = root.InverseTransformDirection(-thing.Node.forward);
					if (thing.Get("what") == "snack") { Say(thing, "can"); Copy(++thing.Count % 2 == 0 ? "Snacks" : "Can of Rocket Fuel", from, way * 0.5f); }
					else { Say(thing, "coin"); Thing gum = Copy("Ball", from, way * 0.6f, 0.24f); if (gum != null) gum.Label = "Gumball"; }
					return;
				}
				case "fan": thing.IsOn = !thing.IsOn; Say(thing, "switch", 0.6f); return;
				case "microwave":
					if (thing.Until > Time.time) return;
					thing.Until = Time.time + 3; Say(thing, "micro", 0.6f); thing.IsOn = true;
					diner.Lights.Glow("microdoor", new Color(1, 0.75f, 0.35f));
					return;
				case "eye": Say(thing, "servo", 0.6f); return;
				case "shield": Say(thing, "bang", 0.4f); return;
				default: diner.Use(thing); return;
			}
		}

		static string[] Halls(string room) { return room == "halls" ? new[] { "west", "east" } : new[] { room }; }

		void Surprise(Thing thing)
		{
			Vector3 at = diner.Local(thing.Node.position + thing.Node.up * 0.02f - thing.Node.forward * 0.1f);
			int which = (int)thing.Number("which", 0);
			Say(thing, "blower", 0.7f);
			Effects.Confetti(yard, yard.InverseTransformPoint(root.TransformPoint(at)), yard.InverseTransformDirection(diner.Down));
			Copy(which == 0 ? "Jeb plush" : which == 1 ? "Helmet" : "Jebby plush", at + Vector3.up * 0.08f, Vector3.up * 1.4f);
		}

		void Water(Thing thing)
		{
			Transform old = thing.Part("stream");
			if (old != null) UnityEngine.Object.Destroy(old.gameObject);
			if (!thing.IsOn) return;
			float[] water = Plan.Numbers(thing.Get("water"));
			Effects.Stream(thing.Node, new Vector3(water[0], water[1], water[2]), water[3], new Color(0.7f, 0.85f, 1, 0.45f), 0.016f);
		}

		void Fire(Thing thing)
		{
			Transform old = thing.Part("stream");
			if (old != null) UnityEngine.Object.Destroy(old.gameObject);
			if (!thing.IsOn) return;
			Vector3 at = thing.Point("fire");
			LineRenderer ring = Effects.Stream(thing.Node, at, 0, new Color(0.35f, 0.55f, 1, 0.9f), 0.02f);
			ring.loop = true; ring.positionCount = 14;
			Quaternion back = Quaternion.Inverse(thing.HomeTurn) * thing.Node.localRotation;
			for (int i = 0; i < 14; ++i) ring.SetPosition(i, Quaternion.Inverse(back) * (at + new Vector3(Mathf.Sin(i * Mathf.PI / 7), 0, Mathf.Cos(i * Mathf.PI / 7)) * 0.042f));
		}

		// a door between rooms opens away from whoever opens it
		public void Away(Thing door, Vector3 from)
		{
			if (door.At > 0.05f) return;
			float turn = Mathf.Abs(door.Point("turn").y);
			Vector3 side = Quaternion.Inverse(door.HomeTurn) * (from - door.Home);
			float edge = 0;
			foreach (Collider solid in door.Solids) edge = solid.transform.localPosition.x + (solid is BoxCollider ? ((BoxCollider)solid).center.x : 0);
			door.Turn = new Vector3(0, edge * side.z > 0 ? turn : -turn, 0);
		}

		// ---- carrying
		void Grab(Thing thing)
		{
			Drop();
			Held = thing;
			thing.Body.isKinematic = true;
			foreach (Collider solid in thing.Solids) solid.enabled = false;
			heldAt = thing.Node.position;
			string toy = thing.Get("toy");
			diner.Sounds.Play(toy != null ? "squeak" : thing.Sound ?? "paper", null, 0.35f);
		}

		public void UseHeld(bool isTargeted, RaycastHit hit, Ray ray)
		{
			Thing thing = Held;
			string food = thing.Get("food");
			if (food != null)
			{
				diner.Sounds.Play(food == "drink" ? "drink" : "eat", null, 0.7f);
				thing.Node.localScale *= food == "drink" ? 1 : 0.8f;
				if (++thing.Bites >= 3)
				{
					Drop();
					if (food == "drink") { thing.Node.localScale = Vector3.one; if (thing.Bites == 3) diner.Sounds.Play("can", null, 0.3f); }
					else Hide(thing);
				}
				return;
			}
			PutOrThrow(isTargeted, hit, ray);
		}

		public void PutOrThrow(bool isTargeted, RaycastHit hit, Ray ray)
		{
			Thing thing = Held;
			if (thing == null) return;
			Vector3 up = -diner.Down;
			if (isTargeted && hit.distance < 1.0f && Vector3.Dot(hit.normal, up) > 0.8f) // onto a table or the floor
			{
				Drop();
				thing.Node.position = hit.point + up * 0.004f;
				thing.Node.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(ray.direction, up).normalized, up);
				thing.Body.position = thing.Node.position; thing.Body.rotation = thing.Node.rotation;
				thing.Body.velocity = thing.Body.angularVelocity = Vector3.zero;
				diner.Sounds.Play(thing.Sound ?? "wood", diner.Local(hit.point), 0.4f);
				return;
			}
			Drop();
			thing.Body.velocity = (ray.direction + up * 0.12f) * 3.4f;
			thing.Body.angularVelocity = UnityEngine.Random.insideUnitSphere * 6;
			diner.Sounds.Play("cloth", null, 0.25f, 1.6f);
		}

		public void Drop()
		{
			if (Held == null) return;
			Thing thing = Held;
			Held = null;
			if (thing.Node == null) return;
			foreach (Collider solid in thing.Solids) solid.enabled = true;
			thing.Body.isKinematic = false;
			thing.Body.position = thing.Node.position;
			thing.Body.velocity = Vector3.zero;
			thing.Body.WakeUp();
		}

		// ---- time passing
		public void FixedTick(Vector3 pull)
		{
			foreach (Thing thing in loose)
			{
				if (thing.Body == null || thing.Body.isKinematic || thing.Body.IsSleeping() || !thing.Node.gameObject.activeSelf) continue;
				thing.Body.AddForce(pull, ForceMode.Acceleration);
				if (diner.Local(thing.Node.position).y < -1) { thing.Node.localPosition = thing.Home; thing.Body.position = thing.Node.position; thing.Body.velocity = Vector3.zero; } // through the floor
			}
		}

		void Place(Thing thing)
		{
			float at = Mathf.SmoothStep(0, 1, thing.At);
			if (thing.Kind == "curtain")
			{
				float narrow = thing.Get("which") == "stage" ? Mathf.Lerp(1, thing.Number("wide", 5), at) : Mathf.Lerp(1, 0.22f, at);
				thing.Node.localScale = new Vector3(narrow, 1, 1);
				return;
			}
			if (thing.Kind == "shutter")
			{
				Transform blind = thing.Part("blind");
				if (blind != null) blind.localScale = new Vector3(1, Mathf.Lerp(1, 0.06f, at), 1);
				return;
			}
			if (thing.Kind == "shield") { thing.Node.localPosition = thing.Home + Vector3.up * (thing.Number("rise", 1) * at); return; }
			thing.Node.localRotation = thing.HomeTurn * Quaternion.Euler(thing.Turn * at);
			thing.Node.localPosition = thing.Home + thing.HomeTurn * (thing.Move * at);
		}

		public void Tick(float dt)
		{
			for (int i = moving.Count - 1; i >= 0; --i)
			{
				Thing thing = moving[i];
				thing.At = Mathf.MoveTowards(thing.At, thing.Want, dt * thing.Speed);
				Place(thing);
				if (thing.At == thing.Want) moving.RemoveAt(i);
			}
			foreach (Thing thing in All)
			{
				if (thing.Push > 0 && thing.Knob != null && thing.Kind != "switch" && thing.Kind != "breaker") { thing.Push = Mathf.Max(0, thing.Push - dt * 5); thing.Knob.localPosition = KnobHome(thing) + Vector3.forward * (0.008f * Mathf.Sin(Mathf.PI * thing.Push)); }
				if (thing.Wobble > 0 || thing.Swing > 0)
				{
					thing.Wobble = Mathf.Max(0, thing.Wobble - dt * 2.2f); thing.Swing = Mathf.Max(0, thing.Swing - dt * 0.35f);
					float t = Time.time;
					Quaternion shake = thing.Swing > 0 ? Quaternion.Euler(Mathf.Sin(t * 7) * 16 * thing.Swing, 0, Mathf.Sin(t * 5.6f + 1) * 9 * thing.Swing) : Quaternion.Euler(Mathf.Sin(t * 43) * 2.2f * thing.Wobble, 0, Mathf.Sin(t * 37) * 2.2f * thing.Wobble);
					if (thing.Kind != "loose") thing.Node.localRotation = thing.HomeTurn * shake;
				}
				switch (thing.Kind)
				{
					case "spin":
					{
						float speed = thing.Get("toggle") != null ? (thing.IsOn || (thing.Get("on") == "night" && diner.IsNight) ? thing.Number("speed", 100) : 0) : thing.Spin;
						if (speed <= 0.5f) break;
						thing.Node.localRotation = thing.Node.localRotation * Quaternion.AngleAxis(speed * dt, thing.Point("axis"));
						thing.Spin *= Mathf.Exp(-dt * 0.8f);
						break;
					}
					case "valve": if (thing.Spin > 1) { thing.Node.localRotation = thing.Node.localRotation * Quaternion.AngleAxis(thing.Spin * dt, Vector3.up); thing.Spin *= Mathf.Exp(-dt * 2); } break;
					case "fan":
					{
						bool runs = thing.IsOn && !diner.IsPowerOut;
						thing.Spin = Mathf.MoveTowards(thing.Spin, runs ? 1100 : 0, dt * 700);
						Transform blades = thing.Part("blades");
						if (blades != null && thing.Spin > 1) blades.Rotate(0, 0, thing.Spin * dt, Space.Self);
						if (thing.Spin > 100) diner.Sounds.Loop("fan", "fan", diner.Local(thing.Node.position), 0.35f * thing.Spin / 1100, 0.6f + 0.4f * thing.Spin / 1100);
						break;
					}
					case "tap": if (thing.IsOn) diner.Sounds.Loop("tap" + thing.Node.name, "water", diner.Local(thing.Node.position), 0.6f); break;
					case "burner": if (thing.IsOn) diner.Sounds.Loop("fire" + thing.Node.name, "fire", diner.Local(thing.Node.position), 0.35f); break;
					case "glow": if (thing.IsOn && thing.Get("music") != null && !diner.IsPowerOut) diner.Sounds.Loop("radio", "radio", diner.Local(thing.Node.position), 0.7f); break;
					case "head":
					{
						bool isAwake = thing.Until > Time.time;
						if (!isAwake && !thing.IsOn) break;
						thing.IsOn = isAwake;
						Transform one = thing.Part("glow-1"), two = thing.Part("glow1");
						foreach (Transform lamp in new[] { one, two }) if (lamp != null) { MeshRenderer bulb = lamp.GetComponent<MeshRenderer>(); if (bulb != null) bulb.sharedMaterial = isAwake ? diner.Bright : diner.Lights.GlowMaterials("off")[0]; }
						Vector3 way = Quaternion.Inverse(thing.HomeTurn) * (diner.Eye - thing.Home);
						Quaternion there = isAwake ? Quaternion.Euler(0, Mathf.Clamp(Mathf.Atan2(-way.x, -way.z) * Mathf.Rad2Deg, -75, 75), 0) : Quaternion.identity;
						thing.Node.localRotation = Quaternion.RotateTowards(thing.Node.localRotation, thing.HomeTurn * there, dt * 160);
						break;
					}
					case "microwave": if (thing.IsOn && Time.time > thing.Until) { thing.IsOn = false; Say(thing, "ding"); diner.Lights.Glow("microdoor", diner.Lights.UsualGlow("microdoor")); } break;
					case "clock":
					{
						double hours = diner.ClockHours;
						Transform hour = thing.Part("hour"), minute = thing.Part("minute");
						if (hour != null) hour.localRotation = Quaternion.Euler(0, 0, -(float)(hours % 12 * 30));
						if (minute != null) minute.localRotation = Quaternion.Euler(0, 0, -(float)(hours % 1 * 360));
						break;
					}
					case "gauge": { Transform needle = thing.Part("needle"); if (needle != null) needle.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(118, -118, diner.Power / 100)); break; }
				}
			}
		}

		readonly Dictionary<Thing, Vector3> knobs = new Dictionary<Thing, Vector3>();
		Vector3 KnobHome(Thing thing) { Vector3 home; if (!knobs.TryGetValue(thing, out home)) knobs[thing] = home = thing.Knob.localPosition; return home; }

		// After the camera has moved
		public void Late(float dt, Transform eye)
		{
			if (Held != null)
			{
				if (Held.Node == null) Held = null;
				else
				{
					Bounds size = new Bounds(Held.Node.position, Vector3.zero);
					foreach (Renderer skin in Held.Skins) size.Encapsulate(skin.bounds);
					float big = Mathf.Clamp(size.extents.magnitude, 0.03f, 0.3f);
					Vector3 want = eye.position + eye.forward * (0.26f + big) + eye.right * (0.10f + big * 0.35f) - eye.up * (0.10f + big * 0.6f);
					heldAt = Vector3.Lerp(heldAt, want, 1 - Mathf.Exp(-dt * 16));
					Held.Node.position = heldAt;
					Held.Node.rotation = Quaternion.Slerp(Held.Node.rotation, Quaternion.LookRotation(Vector3.ProjectOnPlane(eye.forward, -diner.Down).normalized, -diner.Down), 1 - Mathf.Exp(-dt * 10));
				}
			}
			// what moved, or stands in a room whose light changed, gets new light
			foreach (Thing thing in loose)
			{
				if (thing.Skins == null || !thing.Node.gameObject.activeSelf) continue;
				Vector3 at = diner.Local(thing.Node.position) + Vector3.up * 0.08f;
				Room room = diner.Floor.RoomAt(new Vector2(at.x, at.z));
				int changed = room == null ? 0 : diner.Lights[room.Name].Changed;
				if (changed == thing.LitFor && (at - thing.LitAt).sqrMagnitude < 0.0025f) continue;
				thing.LitFor = changed; thing.LitAt = at;
				diner.Lights.Air(at, root.rotation, thing.Air);
				foreach (Renderer skin in thing.Skins) if (skin != null) skin.SetPropertyBlock(thing.Air);
			}
		}

		// Somebody big walks by
		public void MakeWay(Vector3 at, float dt)
		{
			foreach (Thing thing in All)
			{
				if (thing.Kind == "door")
				{
					float far = new Vector2(thing.Home.x - at.x, thing.Home.z - at.z).magnitude;
					if (far < 0.85f && thing.Want < 0.5f) { Away(thing, at); Open(thing, 1); Say(thing, "door", 0.7f); thing.Until = Time.time + 2.5f; }
					else if (far < 0.85f) thing.Until = Mathf.Max(thing.Until, Time.time + 1.2f);
				}
				else if (thing.Body != null && thing != Held && thing.Node.gameObject.activeSelf)
				{
					Vector3 way = diner.Local(thing.Node.position) - at;
					if (Mathf.Abs(way.y) > 0.5f) continue;
					way.y = 0;
					if (way.sqrMagnitude > 0.09f) continue;
					thing.Body.WakeUp();
					thing.Body.velocity = root.TransformDirection(way.normalized * 0.9f + Vector3.up * 0.25f);
				}
			}
		}

		public void CloseDoors() { foreach (Thing thing in All) if (thing.Kind == "door" && thing.Until > 0 && Time.time > thing.Until) { thing.Until = 0; Open(thing, 0); Say(thing, "door", 0.5f, 0.9f); } }
		public Thing First(string kind, string key = null, string value = null) { foreach (Thing thing in All) if (thing.Kind == kind && (key == null || thing.Get(key) == value)) return thing; return null; }
		public void Shutters(bool isDown) { foreach (Thing thing in All) if (thing.Kind == "shutter") Open(thing, isDown ? 0 : 1); }
	}
}
