using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FiveNightsAtJeb
{
	// A kerbal made of steel and old paint: the game's own body, repainted and dressed up, moved bone by bone
	public class Puppet
	{
		public readonly Who Who;
		public readonly GameObject Object;
		public readonly Transform Root;
		public const float Size = 1.15f;

		readonly Clips clips;
		readonly List<Transform> bones = new List<Transform>();
		readonly string[] names;
		readonly Quaternion[] poseA, poseB, sitting;
		Vector3 sittingHips;
		readonly Transform hips, neck, head, jaw;
		readonly Transform[] arm = new Transform[2], elbow = new Transform[2], wrist = new Transform[2];
		readonly List<Transform> back = new List<Transform>();
		Quaternion closedJaw;
		float jawSign = 1;
		readonly Animator face;
		readonly List<Renderer> renderers = new List<Renderer>();
		readonly MaterialPropertyBlock air = new MaterialPropertyBlock();
		readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>();
		readonly List<KeyValuePair<Renderer, Material>> eyes = new List<KeyValuePair<Renderer, Material>>();
		readonly Material black, shine;
		static readonly int colour = Shader.PropertyToID("_Color"), mainTexture = Shader.PropertyToID("_MainTex");

		class Track { public string Name; public Clip Clip; public float Time, Speed = 1; }
		Track now = new Track(), before = new Track();
		float fade = 1, fadeSpeed = 4;

		// what he should do
		public Vector3? Target; // to look at, world space
		public float Jaw, Tilt, Lean, Nod; // open mouth 0 to 1, head to the side, body forward (degrees)
		public float Stiff = 12; // poses per second: machines don't move smoothly. 0 is smooth
		public bool IsSitting; // limp, on the floor
		public float Shake;
		public readonly Vector3?[] Reach = new Vector3?[2];
		readonly float[] reaching = new float[2];
		public float EyeGlow = 0; // 0: ordinary eyes
		Quaternion glance = Quaternion.identity;
		float interest;

		public static Puppet Make(Who who, Transform parent)
		{
			GameObject prefab = AssetBase.GetPrefab("kerbalMale");
			if (prefab == null) { Boot.Log("the game has no kerbalMale, so there's no " + who); return null; }
			return new Puppet(who, prefab, parent);
		}

		static readonly Color[] skins = { new Color(0.55f, 0.54f, 0.80f), new Color(0.88f, 0.78f, 0.22f), new Color(0.50f, 0.62f, 0.27f), new Color(0.74f, 0.32f, 0.18f), new Color(0.80f, 0.61f, 0.21f) };
		static readonly Color[] suits = { new Color(0.38f, 0.36f, 0.65f), new Color(0.84f, 0.70f, 0.14f), new Color(0.60f, 0.38f, 0.17f), new Color(0.52f, 0.19f, 0.11f), new Color(0.66f, 0.49f, 0.16f) };
		static readonly Dictionary<string, Texture2D> painted = new Dictionary<string, Texture2D>();

		Puppet(Who who, GameObject prefab, Transform parent)
		{
			Who = who;
			// made asleep, so none of the game's scripts on it ever wake up and take it for crew
			GameObject cradle = new GameObject("FiveNightsAtJeb cradle");
			cradle.SetActive(false);
			Object = UnityEngine.Object.Instantiate(prefab, cradle.transform);
			Object.name = "FiveNightsAtJeb " + who;
			Root = Object.transform;
			foreach (Camera camera in Object.GetComponentsInChildren<Camera>(true)) UnityEngine.Object.DestroyImmediate(camera.gameObject);
			for (int round = 0; round < 3; ++round) foreach (MonoBehaviour script in Object.GetComponentsInChildren<MonoBehaviour>(true)) if (script != null) UnityEngine.Object.DestroyImmediate(script);
			foreach (Animation old in Object.GetComponentsInChildren<Animation>(true)) UnityEngine.Object.DestroyImmediate(old);
			foreach (Collider solid in Object.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(solid);
			foreach (AudioSource voice in Object.GetComponentsInChildren<AudioSource>(true)) UnityEngine.Object.DestroyImmediate(voice);

			clips = Clips.For(ProtoCrewMember.Gender.Male);
			List<string> allNames = new List<string>();
			Gather(Root.Find("globalMove01/joints01") ?? Root, allNames);
			names = allNames.ToArray();
			poseA = new Quaternion[bones.Count]; poseB = new Quaternion[bones.Count]; sitting = new Quaternion[bones.Count];
			for (int i = 0; i < bones.Count; ++i)
			{
				Transform bone = bones[i];
				sitting[i] = bone.localRotation;
				if (bone.name == "bn_spA01") { hips = bone; sittingHips = bone.localPosition; }
				if (bone.name == "bn_neck01") neck = bone;
				if (bone.name == "bn_headPivot_a01") head = bone;
				if (bone.name == "bn_spB01" || bone.name == "bn_spc01" || bone.name == "bn_spD01") back.Add(bone);
				for (int side = 0; side < 2; ++side)
				{
					string start = side == 0 ? "bn_l_" : "bn_r_";
					if (bone.name == start + "arm01") arm[side] = bone;
					if (bone.name == start + "elbow_a01") elbow[side] = bone;
					if (bone.name == start + "wrist01") wrist[side] = bone;
				}
			}
			foreach (Transform below in Root.GetComponentsInChildren<Transform>(true)) if (below.name == "bn_lowerJaw01") jaw = below;
			if (jaw != null && head != null)
			{
				closedJaw = jaw.localRotation;
				Transform end = null;
				foreach (Transform below in jaw) if (below.name == "be_lowerJawEnd01") end = below;
				if (end != null) { Vector3 chin = end.position - jaw.position; jawSign = Vector3.Dot(Quaternion.AngleAxis(20, jaw.forward) * chin - chin, Root.up) < 0 ? 1 : -1; }
			}

			black = new Material(Shader.Find("KSP/UnlitColor")); shine = new Material(Shader.Find("KSP/UnlitColor"));
			black.SetColor(colour, new Color(0.012f, 0.012f, 0.012f, 1)); shine.SetColor(colour, Color.white);
			made.Add(black); made.Add(shine);
			foreach (SkinnedMeshRenderer skin in Object.GetComponentsInChildren<SkinnedMeshRenderer>(true))
			{
				string name = skin.name.ToLowerInvariant();
				if (name.Contains("helmet") || name.Contains("visor") || name.Contains("flare") || name.Contains("neckring")) { skin.gameObject.SetActive(false); continue; }
				skin.gameObject.SetActive(true);
				skin.enabled = true;
				skin.updateWhenOffscreen = true;
				Dress(skin, name);
			}
			foreach (MeshRenderer extra in Object.GetComponentsInChildren<MeshRenderer>(true)) extra.gameObject.SetActive(false); // helmet parts of other suits
			Costume();

			face = Object.GetComponentInChildren<Animator>(true);
			if (face != null) { face.cullingMode = AnimatorCullingMode.AlwaysAnimate; face.applyRootMotion = false; }
			SetLayer(Root, 16);
			Root.SetParent(parent, false);
			Root.localScale = Vector3.one * Size;
			UnityEngine.Object.Destroy(cradle);
			Object.SetActive(true);
			Smile(1);
			Play("idle", 0.5f, 0);
		}

		public bool IsUsable { get { return clips.IsUsable && hips != null && neck != null && head != null; } }

		void Gather(Transform from, List<string> all)
		{
			foreach (Transform child in from)
			{
				if (child.name.StartsWith("bn_") && clips.Knows(child.name)) { bones.Add(child); all.Add(child.name); }
				if (child.name != "bn_headPivot_a01") Gather(child, all);
			}
		}

		static void SetLayer(Transform of, int layer) { of.gameObject.layer = layer; foreach (Transform child in of) SetLayer(child, layer); }

		// ---- paint
		void Dress(SkinnedMeshRenderer skin, string name)
		{
			Material material = new Material(skin.sharedMaterial);
			made.Add(material);
			Texture texture = material.HasProperty(mainTexture) ? material.GetTexture(mainTexture) : null;
			if (name.StartsWith("eyeball") || name.StartsWith("pupil")) eyes.Add(new KeyValuePair<Renderer, Material>(skin, material));
			else if (texture != null && (name.StartsWith("head") || name.StartsWith("body")))
			{
				bool isHead = name.StartsWith("head");
				string key = Who + (isHead ? " head " : " suit ") + texture.name;
				Texture2D paint;
				if (!painted.TryGetValue(key, out paint) || paint == null) painted[key] = paint = Repaint(texture, isHead ? skins[(int)Who] : suits[(int)Who], isHead && Who == Who.Jebby ? 0.45f : 0.93f, (int)Who);
				material.SetTexture(mainTexture, paint);
			}
			skin.sharedMaterial = material;
			skin.lightProbeUsage = LightProbeUsage.CustomProvided;
			skin.reflectionProbeUsage = ReflectionProbeUsage.Off;
			skin.shadowCastingMode = ShadowCastingMode.On;
			renderers.Add(skin);
		}

		// Same drawing, other colour, and years of dust
		static Texture2D Repaint(Texture from, Color to, float amount, int seed)
		{
			int width = Mathf.Min(512, from.width), height = Mathf.Min(512, from.height);
			RenderTexture was = RenderTexture.active, small = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
			Graphics.Blit(from, small);
			RenderTexture.active = small;
			Texture2D copy = new Texture2D(width, height, TextureFormat.RGBA32, true);
			copy.ReadPixels(new Rect(0, 0, width, height), 0, 0);
			RenderTexture.active = was;
			RenderTexture.ReleaseTemporary(small);
			Color[] pixels = copy.GetPixels();
			float sum = 0;
			int count = 0;
			for (int i = 0; i < pixels.Length; i += 7) { float bright = pixels[i].grayscale; if (bright > 0.15f) { sum += bright; ++count; } }
			float usual = count == 0 ? 0.5f : sum / count;
			for (int i = 0; i < pixels.Length; ++i)
			{
				Color c = pixels[i];
				float k = Mathf.Min(1.7f, c.grayscale / usual), u = (float)(i % width) / width, v = (float)(i / width) / height;
				Color dyed = to * k;
				float dust = Mathf.PerlinNoise(u * 9 + seed * 3.7f, v * 9) * 0.65f + Mathf.PerlinNoise(u * 41, v * 41 + seed) * 0.35f;
				c = Color.Lerp(c, dyed, amount) * Mathf.Lerp(0.62f, 1.06f, Mathf.SmoothStep(0.2f, 0.62f, dust));
				c.a = 1;
				pixels[i] = c;
			}
			copy.SetPixels(pixels);
			copy.name = "FiveNightsAtJeb paint";
			copy.Apply(true, true);
			return copy;
		}

		void Costume()
		{
			GameObject wardrobe = GameDatabase.Instance.GetModel(Boot.Folder + "Models/jebs");
			if (wardrobe == null) { Boot.Log("the costumes are missing"); return; }
			wardrobe.SetActive(true);
			Transform mine = Find(wardrobe.transform, Who.ToString().ToLowerInvariant());
			if (mine != null)
			{
				List<Transform> pieces = new List<Transform>();
				foreach (Transform piece in mine) pieces.Add(piece);
				foreach (Transform piece in pieces)
				{
					Transform bone = Find(Root, piece.name);
					if (bone == null) continue;
					piece.name = "costume " + piece.name;
					// cut for a kerbal who sits at the origin, which is just how he is right now
					piece.SetParent(Root, false);
					piece.localPosition = Vector3.zero; piece.localRotation = Quaternion.identity; piece.localScale = Vector3.one;
					piece.SetParent(bone, true);
					foreach (MeshRenderer renderer in piece.GetComponentsInChildren<MeshRenderer>(true))
					{
						renderer.lightProbeUsage = LightProbeUsage.CustomProvided;
						renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
						renderers.Add(renderer);
					}
				}
			}
			UnityEngine.Object.Destroy(wardrobe);
		}

		public static Transform Find(Transform from, string name)
		{
			if (from.name == name) return from;
			foreach (Transform child in from) { Transform found = Find(child, name); if (found != null) return found; }
			return null;
		}

		// ---- what the rest of the mod asks for
		public void Play(string name, float speed = 1, float seconds = 0.3f)
		{
			if (now.Name == name) { now.Speed = speed; return; }
			if (!clips.Has(name)) name = "idle";
			before = now;
			now = new Track { Name = name, Clip = clips.Get(name, names), Speed = speed };
			fade = before.Clip == null || seconds <= 0 ? 1 : 0;
			fadeSpeed = 1 / Mathf.Max(0.05f, seconds);
		}

		public string Playing { get { return now.Name; } }

		public void Smile(float amount)
		{
			if (face == null || !face.isActiveAndEnabled) return;
			foreach (AnimatorControllerParameter p in face.parameters)
			{
				if (p.name == "Expression") face.SetFloat(p.name, amount);
				else if (p.name == "Variance" || p.name == "SecondaryVariance") face.SetFloat(p.name, 0);
				else if (p.name == "isIdle") face.SetBool(p.name, false);
				else if (p.name == "hasHelmet") face.SetBool(p.name, false);
			}
		}

		public List<Renderer> Skins { get { return renderers; } }
		public Vector3 HeadAt { get { return head.position + Root.up * 0.2f * Root.lossyScale.y; } }
		public Vector3 HandAt(int side) { return wrist[side].position; }

		public void Light(Lights lights, Transform building, float extra, Color own = new Color())
		{
			lights.Air(building.InverseTransformPoint(Root.position + Root.up * 0.45f), building.rotation, air, extra, own);
			foreach (Renderer renderer in renderers) if (renderer != null) renderer.SetPropertyBlock(air);
			bool isGlowing = EyeGlow > 0.01f;
			if (isGlowing) shine.SetColor(colour, Color.Lerp(new Color(0.15f, 0.15f, 0.15f), Color.white, EyeGlow));
			foreach (KeyValuePair<Renderer, Material> eye in eyes)
			{
				Material wanted = !isGlowing ? eye.Value : eye.Key.name.StartsWith("pupil") ? shine : black;
				if (eye.Key != null && eye.Key.sharedMaterial != wanted) eye.Key.sharedMaterial = wanted;
			}
		}

		public void Show(bool isShown) { if (Object != null && Object.activeSelf != isShown) { Object.SetActive(isShown); if (isShown) Smile(1); } }

		// ---- after the game's animation of the face
		public void Pose(float dt)
		{
			if (!IsUsable) return;
			now.Time += dt * now.Speed; before.Time += dt * before.Speed;
			fade = Mathf.Min(1, fade + dt * fadeSpeed);
			if (IsSitting)
			{
				for (int i = 0; i < bones.Count; ++i) bones[i].localRotation = sitting[i];
				hips.localPosition = sittingHips + Vector3.down * 0.1f;
			}
			else if (now.Clip != null)
			{
				Vector3 hipsNow, hipsThen;
				now.Clip.Pose(Step(now.Time), poseA, out hipsNow);
				if (fade < 1 && before.Clip != null)
				{
					before.Clip.Pose(Step(before.Time), poseB, out hipsThen);
					float part = Mathf.SmoothStep(0, 1, fade);
					for (int i = 0; i < poseA.Length; ++i) poseA[i] = Quaternion.Slerp(poseB[i], poseA[i], part);
					hipsNow = Vector3.Lerp(hipsThen, hipsNow, part);
				}
				for (int i = 0; i < bones.Count; ++i) bones[i].localRotation = poseA[i];
				hips.localPosition = hipsNow;
			}
			Vector3 across = Root.right;
			if (Mathf.Abs(Lean) > 0.1f) { foreach (Transform bone in back) bone.rotation = Quaternion.AngleAxis(Lean / 3, across) * bone.rotation; neck.rotation = Quaternion.AngleAxis(-Lean * 0.55f, across) * neck.rotation; }
			LookThere(dt);
			for (int side = 0; side < 2; ++side)
			{
				reaching[side] = Mathf.MoveTowards(reaching[side], Reach[side].HasValue ? 1 : 0, dt * 5);
				if (reaching[side] > 0.01f && Reach[side].HasValue && arm[side] != null) Bend(side, Vector3.Lerp(wrist[side].position, Reach[side].Value, Mathf.SmoothStep(0, 1, reaching[side])));
			}
			if (Shake > 0) head.rotation = Quaternion.Euler(UnityEngine.Random.insideUnitSphere * Shake) * head.rotation;
			if (jaw != null && Jaw > 0.01f) jaw.localRotation = closedJaw * Quaternion.AngleAxis(jawSign * 46 * Jaw, Vector3.forward);
		}

		// whole poses with a short, hard move in between
		float Step(float time)
		{
			if (Stiff <= 0) return time;
			float t = time * Stiff, whole = Mathf.Floor(t), part = t - whole;
			return (whole + Mathf.SmoothStep(0, 1, Mathf.Clamp01(part * 2.2f))) / Stiff;
		}

		void LookThere(float dt)
		{
			interest = Mathf.MoveTowards(interest, Target.HasValue ? 1 : 0, dt * 3);
			Quaternion wanted = Quaternion.identity;
			if (Target.HasValue)
			{
				Quaternion home = Quaternion.Inverse(Root.rotation);
				Vector3 way = home * (Target.Value - HeadAt), nose = home * head.TransformDirection(clips.Nose);
				float side = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, height = Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg;
				if (Mathf.Abs(side) < 150) wanted = Quaternion.Euler(-Mathf.Clamp(height, -50, 35), Mathf.Clamp(side, -85, 85), 0) * Quaternion.Inverse(Quaternion.LookRotation(nose));
			}
			glance = Stiff > 0 ? Quaternion.RotateTowards(glance, wanted, dt * 240) : Quaternion.Slerp(glance, wanted, 1 - Mathf.Exp(-dt * 9));
			Quaternion turn = Root.rotation * Quaternion.Slerp(Quaternion.identity, glance, interest) * Quaternion.Euler(Nod, 0, Tilt) * Quaternion.Inverse(Root.rotation), part = Quaternion.Slerp(Quaternion.identity, turn, 0.35f);
			neck.rotation = part * neck.rotation;
			head.rotation = turn * Quaternion.Inverse(part) * head.rotation;
		}

		// Puts the wrist there, or as far that way as the arm goes, with the elbow down and out
		void Bend(int side, Vector3 goal)
		{
			Vector3 shoulder = arm[side].position, joint = elbow[side].position, end = wrist[side].position;
			float upper = Vector3.Distance(shoulder, joint), lower = Vector3.Distance(joint, end);
			Vector3 way = goal - shoulder;
			float length = way.magnitude;
			if (length < 1e-4f || upper < 1e-4f || lower < 1e-4f) return;
			way /= length;
			length = Mathf.Clamp(length, Mathf.Abs(upper - lower) + 0.01f, (upper + lower) * 0.9f);
			Vector3 outward = Root.right * (side == 0 ? -1 : 1), sag = Vector3.ProjectOnPlane(-Root.up * 0.75f + outward * 0.65f, way);
			if (sag.sqrMagnitude < 0.01f) sag = Vector3.ProjectOnPlane(outward, way);
			float along = (length * length + upper * upper - lower * lower) / (2 * length), aside = Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
			Vector3 bent = shoulder + way * along + sag.normalized * aside;
			arm[side].rotation = Quaternion.FromToRotation(joint - shoulder, bent - shoulder) * arm[side].rotation;
			elbow[side].rotation = Quaternion.FromToRotation(wrist[side].position - elbow[side].position, shoulder + way * length - elbow[side].position) * elbow[side].rotation;
		}

		public void Destroy()
		{
			foreach (UnityEngine.Object thing in made) if (thing != null) UnityEngine.Object.Destroy(thing);
			if (Object != null) UnityEngine.Object.Destroy(Object);
		}
	}
}
