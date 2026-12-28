using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FiveNightsAtJeb
{
	// Puffs of steam, confetti, streams of water, and real parts from the player's own game
	public static class Effects
	{
		static Texture2D dot;
		static Material smoke, glowing, water;

		public static Texture2D Dot
		{
			get
			{
				if (dot != null) return dot;
				dot = new Texture2D(32, 32, TextureFormat.ARGB32, false) { wrapMode = TextureWrapMode.Clamp };
				for (int y = 0; y < 32; ++y) for (int x = 0; x < 32; ++x) dot.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(1, 0, new Vector2(x - 15.5f, y - 15.5f).magnitude / 15.5f)));
				dot.Apply();
				return dot;
			}
		}

		static Material Paint(ref Material material, string shader)
		{
			if (material != null) return material;
			material = new Material(Shader.Find(shader) ?? Shader.Find("KSP/Unlit"));
			material.mainTexture = Dot;
			return material;
		}

		static ParticleSystem Emitter(Transform parent, Vector3 at, Vector3 way, bool isGlowing, float size, float speed, float life, float spread, float gravity, Vector3 down)
		{
			GameObject holder = new GameObject("puff") { layer = 16 };
			holder.transform.SetParent(parent, false);
			holder.transform.localPosition = at;
			if (way.sqrMagnitude > 1e-6f) holder.transform.localRotation = Quaternion.LookRotation(way);
			holder.SetActive(false);
			ParticleSystem system = holder.AddComponent<ParticleSystem>();
			ParticleSystem.MainModule main = system.main;
			main.playOnAwake = false; main.loop = false; main.duration = 1; main.maxParticles = 300;
			main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life); main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed); main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
			main.simulationSpace = ParticleSystemSimulationSpace.Local; main.scalingMode = ParticleSystemScalingMode.Local;
			ParticleSystem.EmissionModule emission = system.emission; emission.enabled = false;
			ParticleSystem.ShapeModule shape = system.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = spread; shape.radius = 0.006f;
			if (gravity > 0) { ParticleSystem.ForceOverLifetimeModule force = system.forceOverLifetime; force.enabled = true; Vector3 pull = holder.transform.InverseTransformDirection(down) * gravity; force.x = pull.x; force.y = pull.y; force.z = pull.z; }
			ParticleSystemRenderer renderer = holder.GetComponent<ParticleSystemRenderer>();
			renderer.sharedMaterial = isGlowing ? Paint(ref glowing, "KSP/Particles/Additive") : Paint(ref smoke, "KSP/Particles/Alpha Blended");
			renderer.shadowCastingMode = ShadowCastingMode.Off;
			holder.SetActive(true);
			return system;
		}

		public static void Steam(Transform parent, Vector3 at, Vector3 way, float strength, Color colour)
		{
			ParticleSystem system = Emitter(parent, at, way, false, 0.12f * strength, 0.9f * strength, 1.1f, 12, 0, Vector3.down);
			ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime; fade.enabled = true;
			fade.color = new ParticleSystem.MinMaxGradient(new Gradient { colorKeys = new[] { new GradientColorKey(Color.white, 0) }, alphaKeys = new[] { new GradientAlphaKey(0.6f, 0), new GradientAlphaKey(0, 1) } });
			ParticleSystem.MainModule main = system.main; main.startColor = colour;
			ParticleSystem.EmissionModule emission = system.emission; emission.enabled = true; emission.rateOverTime = 70;
			system.Play();
			Object.Destroy(system.gameObject, 2.6f);
		}

		public static void Confetti(Transform parent, Vector3 at, Vector3 down, int count = 60)
		{
			ParticleSystem system = Emitter(parent, at, -down, false, 0.016f, 1.7f, 2.4f, 42, 1.6f, down);
			Color[] colours = { new Color(0.9f, 0.25f, 0.2f), new Color(0.25f, 0.5f, 0.95f), new Color(0.98f, 0.8f, 0.2f), new Color(0.4f, 0.8f, 0.3f), new Color(0.7f, 0.4f, 0.9f) };
			for (int i = 0; i < count; ++i) system.Emit(new ParticleSystem.EmitParams { startColor = colours[i % 5] }, 1);
			Object.Destroy(system.gameObject, 3);
		}

		public static void Sparks(Transform parent, Vector3 at, Vector3 down)
		{
			ParticleSystem system = Emitter(parent, at, down, true, 0.012f, 1.3f, 0.5f, 60, 3, down);
			for (int i = 0; i < 26; ++i) system.Emit(new ParticleSystem.EmitParams { startColor = new Color(1, 0.8f, 0.4f) }, 1);
			Object.Destroy(system.gameObject, 1);
		}

		public static LineRenderer Stream(Transform parent, Vector3 from, float length, Color colour, float width)
		{
			GameObject holder = new GameObject("stream") { layer = 16 };
			holder.transform.SetParent(parent, false);
			LineRenderer line = holder.AddComponent<LineRenderer>();
			line.useWorldSpace = false; line.positionCount = 2;
			line.SetPosition(0, from); line.SetPosition(1, from + Vector3.down * length);
			line.startWidth = width; line.endWidth = width * 1.3f;
			line.sharedMaterial = Paint(ref water, "KSP/Particles/Alpha Blended");
			line.startColor = line.endColor = colour;
			line.shadowCastingMode = ShadowCastingMode.Off;
			return line;
		}

		// A part as it looks in the game this mod runs in, whatever mods have made of it; or nothing if there is none of these
		public static GameObject Part(string names, float size, Transform parent, List<Renderer> renderers, out AvailablePart part)
		{
			part = null;
			foreach (string name in names.Split(',')) if ((part = PartLoader.getPartInfoByName(name.Trim())) != null && part.partPrefab != null) break; else part = null;
			if (part == null) return null;
			Transform model = part.partPrefab.transform.Find("model");
			if (model == null) return null;
			GameObject cradle = new GameObject("cradle");
			cradle.SetActive(false);
			GameObject copy = Object.Instantiate(model.gameObject, cradle.transform);
			copy.transform.localPosition = Vector3.zero; copy.transform.localRotation = Quaternion.identity;
			// of a part with several looks, only the one it comes with
			ModulePartVariants looks = part.partPrefab.FindModuleImplementing<ModulePartVariants>();
			if (looks != null && looks.variantList != null && looks.variantList.Count > 0)
			{
				PartVariant look = part.variant ?? looks.variantList[0];
				if (look != null && look.InfoGameObjects != null)
					foreach (PartGameObjectInfo info in look.InfoGameObjects)
						foreach (Transform piece in copy.GetComponentsInChildren<Transform>(true)) if (piece.name == info.Name) piece.gameObject.SetActive(info.Status);
			}
			for (int round = 0; round < 3; ++round)
				foreach (Component thing in copy.GetComponentsInChildren<Component>(true))
					if (thing != null && !(thing is Transform) && !(thing is MeshFilter) && !(thing is MeshRenderer) && !(thing is SkinnedMeshRenderer)) Object.DestroyImmediate(thing);
			Bounds all = new Bounds();
			bool isFirst = true;
			foreach (Renderer renderer in copy.GetComponentsInChildren<Renderer>(true))
			{
				bool isShown = renderer.enabled;
				for (Transform up = renderer.transform; up != null && up != cradle.transform; up = up.parent) isShown &= up.gameObject.activeSelf;
				Mesh mesh = renderer is SkinnedMeshRenderer ? ((SkinnedMeshRenderer)renderer).sharedMesh : renderer.GetComponent<MeshFilter>() == null ? null : renderer.GetComponent<MeshFilter>().sharedMesh;
				if (!isShown || mesh == null) continue;
				renderer.lightProbeUsage = LightProbeUsage.CustomProvided;
				renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
				renderers.Add(renderer);
				for (int i = 0; i < 8; ++i)
				{
					Vector3 corner = copy.transform.InverseTransformPoint(renderer.transform.TransformPoint(mesh.bounds.center + Vector3.Scale(mesh.bounds.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))));
					if (isFirst) { all = new Bounds(corner, Vector3.zero); isFirst = false; } else all.Encapsulate(corner);
				}
			}
			if (isFirst) { Object.Destroy(cradle); return null; }
			float scale = size / Mathf.Max(0.01f, Mathf.Max(all.size.x, Mathf.Max(all.size.y, all.size.z)));
			GameObject stand = new GameObject("KSP part " + part.name);
			stand.transform.SetParent(parent, false);
			copy.transform.SetParent(stand.transform, false);
			copy.transform.localScale = Vector3.one * scale;
			copy.transform.localPosition = -new Vector3(all.center.x, all.min.y, all.center.z) * scale; // stands on its bottom
			copy.SetActive(true);
			foreach (Transform piece in stand.GetComponentsInChildren<Transform>(true)) piece.gameObject.layer = 16;
			Object.Destroy(cradle);
			return stand;
		}
	}
}
