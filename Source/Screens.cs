using System;
using System.Collections.Generic;
using KSP.UI.Screens;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace FiveNightsAtJeb
{
	// The security cameras: one real camera that hops from one to the next
	public class Watch
	{
		readonly Diner diner;
		readonly Transform root;
		readonly Camera camera;
		public readonly RenderTexture Picture;
		public int Current;
		float next, pan;
		readonly Dictionary<string, Thing> models = new Dictionary<string, Thing>();
		public float Lost; // seconds without a signal

		public Eye Eye { get { return Plan.Get.Eyes[Current]; } }
		// the room that's in the picture, which isn't always the one the camera hangs in
		public static string Shows(Eye eye) { return eye.Id == "1A" ? "stage" : eye.Id == "1C" ? "cove" : eye.Room; }
		public string Room { get { return Shows(Eye); } }

		public Watch(Diner diner, Transform root)
		{
			this.diner = diner; this.root = root;
			Picture = new RenderTexture(800, 500, 24, RenderTextureFormat.ARGB32) { name = "FiveNightsAtJeb camera", filterMode = FilterMode.Bilinear };
			Picture.Create();
			GameObject holder = new GameObject("FiveNightsAtJeb camera");
			holder.transform.SetParent(root, false);
			camera = holder.AddComponent<Camera>();
			camera.enabled = false;
			camera.targetTexture = Picture;
			camera.cullingMask = 1 << 16 | 1 << 20;
			camera.clearFlags = CameraClearFlags.SolidColor;
			camera.backgroundColor = Color.black;
			camera.nearClipPlane = 0.02f; camera.farClipPlane = 25; camera.fieldOfView = 74;
			camera.depth = -50; camera.allowHDR = false; camera.allowMSAA = false; camera.useOcclusionCulling = false;
			camera.renderingPath = RenderingPath.Forward;
			Camera.onPreCull += Before; Camera.onPostRender += After;
			foreach (Thing thing in diner.Things.All) if (thing.Kind == "eye") models[thing.Get("id")] = thing;
			Current = 0;
		}

		public bool Is(Camera other) { return other == camera; }
		void Before(Camera which) { if (which == camera) diner.Lights.Boost(diner.IsNight ? 2.1f : 1.05f); }
		void After(Camera which) { if (which == camera) diner.Lights.Boost(1); }

		public void Tick(float dt, float picturesPerSecond)
		{
			Lost = Mathf.Max(0, Lost - dt);
			pan += dt;
			foreach (Eye eye in Plan.Get.Eyes)
			{
				Thing model;
				if (!models.TryGetValue(eye.Id, out model)) continue;
				// slowly from side to side, with a rest at the ends
				float swing = Mathf.Clamp(Mathf.Sin(pan * 0.42f + eye.At.x) * 1.5f, -1, 1) * eye.Swing;
				model.Node.localRotation = Quaternion.AngleAxis(swing, Vector3.up) * model.HomeTurn;
			}
			Eye now = Eye;
			Thing mine;
			if (models.TryGetValue(now.Id, out mine))
			{
				camera.transform.position = mine.Node.TransformPoint(new Vector3(0, 0, -0.05f));
				camera.transform.rotation = Quaternion.LookRotation(-mine.Node.forward, mine.Node.up);
			}
			camera.enabled = false;
			if (picturesPerSecond <= 0 || Time.unscaledTime < next) return;
			next = Time.unscaledTime + 1 / picturesPerSecond;
			camera.enabled = true; // for this frame
		}

		public void Destroy()
		{
			Camera.onPreCull -= Before; Camera.onPostRender -= After;
			if (camera != null) UnityEngine.Object.Destroy(camera.gameObject);
			Picture.Release();
			UnityEngine.Object.Destroy(Picture);
		}
	}

	// Everything flat: the camera screen in the style of KerbNet, the clock, and the few words the building says
	public class Screens
	{
		readonly Diner diner;
		readonly GameObject canvas;
		readonly RectTransform tablet, hud, note, call;
		readonly RawImage picture, noise, death, face, callNoise;
		readonly TextMeshProUGUI place, clock, charge, lost, hint, says, hour, night, power, big, small, noteTitle, noteText, callName, callText, mission;
		readonly Image bar, bar2, black;
		readonly Image[] use = new Image[6], use2 = new Image[6], signal = new Image[4];
		readonly Dictionary<string, Image> buttons = new Dictionary<string, Image>();
		static Texture2D snow, lines;
		float up, sayUntil;
		public bool IsUp;
		public Action<int> Chosen = i => { };
		readonly Button clockIn;
		readonly TextMeshProUGUI clockInText;
		static readonly Color green = new Color(0.45f, 1, 0.55f), panel = new Color(0.07f, 0.085f, 0.09f, 0.93f), edge = new Color(0.36f, 0.42f, 0.44f), dim = new Color(0.62f, 0.70f, 0.68f), amber = new Color(1, 0.78f, 0.3f);

		public Screens(Diner diner, Floor floor, Texture view)
		{
			this.diner = diner;
			canvas = new GameObject("FiveNightsAtJeb screens", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)) { layer = 5 };
			Canvas sheet = canvas.GetComponent<Canvas>();
			sheet.renderMode = RenderMode.ScreenSpaceOverlay; sheet.sortingOrder = 20;
			CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
			scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = 1;

			// ---- KerbNet
			tablet = Area(canvas.transform, "tablet"); Stretch(tablet, 0, 0, 0, 0);
			Fill(tablet, "frame", panel, 26, 26, 26, 26, true);
			RectTransform screen = Area(tablet, "screen"); Stretch(screen, 38, 74, 38, 84);
			Fill(screen, "black", Color.black, 0, 0, 0, 0, false);
			picture = Raw(screen, "picture", view); picture.color = new Color(0.86f, 1, 0.88f); picture.uvRect = new Rect(0, 0, 1, 1);
			noise = Raw(screen, "noise", Snow);
			RawImage stripes = Raw(screen, "lines", Lines); stripes.uvRect = new Rect(0, 0, 1, 140); stripes.color = new Color(0, 0, 0, 0.22f);
			lost = Text(screen, "lost", 34, TextAlignmentOptions.Center, green); Stretch(lost.rectTransform, 0, 0, 0, 0);
			Text(tablet, "title", 21, TextAlignmentOptions.Left, dim, "KERBNET").rectTransform.Put(44, -36, 150, 30, 0, 1);
			place = Text(tablet, "place", 24, TextAlignmentOptions.Left, green); place.rectTransform.Put(160, -36, 460, 30, 0, 1);
			clock = Text(tablet, "clock", 24, TextAlignmentOptions.Right, green); clock.rectTransform.Put(-150, -36, 420, 30, 1, 1);
			for (int i = 0; i < 4; ++i) { signal[i] = Block(tablet, "signal" + i, green); signal[i].rectTransform.Put(-132 + i * 14, -61, 10, 8 + i * 6, 1, 1, 0, 0); }
			Text(tablet, "ec", 17, TextAlignmentOptions.Left, dim, "Electric Charge").rectTransform.Put(44, 52, 170, 24, 0, 0);
			Image back = Block(tablet, "bar back", new Color(0.02f, 0.03f, 0.02f)); back.rectTransform.Put(190, 52, 260, 18, 0, 0);
			bar = Block(tablet, "bar", new Color(0.35f, 0.85f, 0.4f)); bar.rectTransform.Put(192, 52, 256, 14, 0, 0);
			charge = Text(tablet, "charge", 18, TextAlignmentOptions.Left, green); charge.rectTransform.Put(462, 52, 90, 24, 0, 0);
			for (int i = 0; i < 6; ++i) { use[i] = Block(tablet, "use" + i, green); use[i].rectTransform.Put(540 + i * 17, 52, 12, 18, 0, 0); }
			mission = Text(tablet, "mission", 17, TextAlignmentOptions.Left, dim); mission.rectTransform.Put(670, 52, 230, 24, 0, 0);
			Button down = Press(tablet, "Close", () => diner.LowerCameras()); ((RectTransform)down.transform).Put(-44, 52, 130, 32, 1, 0, 1, 0.5f);
			clockIn = Press(tablet, "Clock in", () => diner.ClockIn()); ((RectTransform)clockIn.transform).Put(-186, 52, 210, 32, 1, 0, 1, 0.5f); // the time clock is behind the chair, and without FreeIva nobody gets up
			clockInText = clockIn.GetComponentInChildren<TextMeshProUGUI>();

			// the map
			const float metre = 25;
			RectTransform map = Area(screen, "map"); map.Put(-12, 12, 12 * metre + 16, 11 * metre + 16, 1, 0, 1, 0);
			Image ground = map.gameObject.AddComponent<Image>(); ground.color = new Color(0, 0, 0, 0.42f);
			foreach (Room room in floor.Rooms)
			{
				Image box = Block(map, room.Name, new Color(0.75f, 0.9f, 0.8f, 0.85f));
				box.rectTransform.Put(8 + (room.X0 + 6) * metre, 8 + (room.Z0 + 5.5f) * metre, (room.X1 - room.X0) * metre, (room.Z1 - room.Z0) * metre, 0, 0, 0, 0);
				Image hole = Block(box.rectTransform, "in", new Color(0.05f, 0.09f, 0.07f, 1)); Stretch(hole.rectTransform, 1.5f, 1.5f, 1.5f, 1.5f);
			}
			for (int i = 0; i < Plan.Get.Eyes.Count; ++i)
			{
				Eye eye = Plan.Get.Eyes[i];
				Room room = floor[Watch.Shows(eye)];
				Vector2 at = room.Middle;
				if (room.Name == "west" || room.Name == "east") at.y = eye.Id.EndsWith("A") ? -1.7f : -4.6f;
				if (room.Name == "office") at.y = -4.9f;
				int which = i;
				Image button = Block(map, "cam " + eye.Id, edge);
				button.rectTransform.Put(8 + (at.x + 6) * metre, 8 + (at.y + 5.5f) * metre, 34, 21, 0, 0, 0.5f, 0.5f);
				button.raycastTarget = true;
				button.gameObject.AddComponent<Button>().onClick.AddListener(() => Chosen(which));
				TextMeshProUGUI id = Text(button.rectTransform, "id", 15, TextAlignmentOptions.Center, Color.white, eye.Id); Stretch(id.rectTransform, 0, 0, 0, 0);
				buttons[eye.Id] = button;
			}
			TextMeshProUGUI you = Text(map, "you", 13, TextAlignmentOptions.Center, amber, "YOU"); you.rectTransform.Put(8 + 6 * metre, 8 + 1.75f * metre, 40, 16, 0, 0, 0.5f, 0.5f);

			// ---- while looking around
			hud = Area(canvas.transform, "hud"); Stretch(hud, 0, 0, 0, 0);
			hour = Text(hud, "hour", 34, TextAlignmentOptions.Right, Color.white); hour.rectTransform.Put(-62, -30, 260, 40, 1, 1, 1, 0.5f);
			night = Text(hud, "night", 19, TextAlignmentOptions.Right, dim); night.rectTransform.Put(-62, -60, 300, 26, 1, 1, 1, 0.5f);
			Image back2 = Block(hud, "bar back", new Color(0, 0, 0, 0.55f)); back2.rectTransform.Put(206, 26, 206, 18, 0, 0);
			bar2 = Block(hud, "bar", new Color(0.35f, 0.85f, 0.4f)); bar2.rectTransform.Put(208, 26, 202, 14, 0, 0);
			power = Text(hud, "power", 18, TextAlignmentOptions.Left, Color.white); power.rectTransform.Put(206, 52, 330, 24, 0, 0);
			for (int i = 0; i < 6; ++i) { use2[i] = Block(hud, "use" + i, green); use2[i].rectTransform.Put(422 + i * 15, 26, 10, 18, 0, 0); }
			hint = Text(canvas.transform, "hint", 20, TextAlignmentOptions.Center, Color.white); hint.rectTransform.Put(0, 96, 700, 30, 0.5f, 0, 0.5f, 0.5f);
			says = Text(canvas.transform, "says", 23, TextAlignmentOptions.Center, amber); says.rectTransform.Put(0, 150, 900, 64, 0.5f, 0, 0.5f, 0.5f);

			// ---- something to read
			note = Area(canvas.transform, "note"); note.Put(0, 10, 620, 380, 0.5f, 0.5f, 0.5f, 0.5f);
			Fill(note, "paper", new Color(0.95f, 0.92f, 0.83f), 0, 0, 0, 0, true);
			noteTitle = Text(note, "title", 27, TextAlignmentOptions.Left, new Color(0.45f, 0.1f, 0.08f)); Stretch(noteTitle.rectTransform, 34, 24, 34, 310); noteTitle.fontStyle = FontStyles.Bold;
			noteText = Text(note, "text", 21, TextAlignmentOptions.TopLeft, new Color(0.16f, 0.13f, 0.1f)); Stretch(noteText.rectTransform, 34, 78, 34, 24); noteText.enableWordWrapping = true; noteText.lineSpacing = 14;
			note.gameObject.SetActive(false);

			// ---- Gene
			call = Area(canvas.transform, "call"); call.Put(26, -26, 560, 148, 0, 1, 0, 1);
			Fill(call, "back", panel, 0, 0, 0, 0, true);
			RectTransform frame = Area(call, "face"); frame.Put(10, -10, 128, 128, 0, 1, 0, 1);
			Fill(frame, "black", Color.black, 0, 0, 0, 0, false);
			face = Raw(frame, "gene", null); callNoise = Raw(frame, "noise", Snow);
			callName = Text(call, "name", 19, TextAlignmentOptions.Left, green, "Gene Kerman, flight director"); callName.rectTransform.Put(152, -20, 390, 24, 0, 1, 0, 0.5f);
			callText = Text(call, "text", 19, TextAlignmentOptions.TopLeft, Color.white); callText.rectTransform.Put(152, -36, 394, 104, 0, 1, 0, 1); callText.enableWordWrapping = true;
			call.gameObject.SetActive(false);

			// ---- the end
			black = Block(canvas.transform, "fade", new Color(0, 0, 0, 0)); Stretch(black.rectTransform, 0, 0, 0, 0);
			death = Raw(canvas.transform, "static", Snow); death.color = new Color(1, 1, 1, 0);
			big = Text(canvas.transform, "big", 78, TextAlignmentOptions.Center, Color.white); big.rectTransform.Put(0, 24, 900, 110, 0.5f, 0.5f, 0.5f, 0.5f);
			small = Text(canvas.transform, "small", 30, TextAlignmentOptions.Center, dim); small.rectTransform.Put(0, -46, 900, 44, 0.5f, 0.5f, 0.5f, 0.5f);
			tablet.gameObject.SetActive(false);
		}

		// ---- small helpers
		static RectTransform Area(Transform parent, string name) { GameObject holder = new GameObject(name, typeof(RectTransform)) { layer = 5 }; holder.transform.SetParent(parent, false); return (RectTransform)holder.transform; }
		static void Stretch(RectTransform area, float left, float top, float right, float bottom) { area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one; area.offsetMin = new Vector2(left, bottom); area.offsetMax = new Vector2(-right, -top); }
		static Image Block(Transform parent, string name, Color colour) { Image image = Area(parent, name).gameObject.AddComponent<Image>(); image.color = colour; image.raycastTarget = false; return image; }
		static Image Fill(Transform parent, string name, Color colour, float left, float top, float right, float bottom, bool hasEdge)
		{
			Image image = Block(parent, name, hasEdge ? edge : colour); Stretch(image.rectTransform, left, top, right, bottom);
			if (hasEdge) { Image inner = Block(image.rectTransform, "in", new Color(colour.r, colour.g, colour.b, 1)); Stretch(inner.rectTransform, 2, 2, 2, 2); }
			return image;
		}
		static RawImage Raw(Transform parent, string name, Texture texture) { RawImage image = Area(parent, name).gameObject.AddComponent<RawImage>(); image.texture = texture; image.raycastTarget = false; Stretch(image.rectTransform, 0, 0, 0, 0); return image; }
		static TextMeshProUGUI Text(Transform parent, string name, float size, TextAlignmentOptions align, Color colour, string text = "")
		{
			TextMeshProUGUI words = Area(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
			if (UISkinManager.TMPFont != null) words.font = UISkinManager.TMPFont;
			words.fontSize = size; words.alignment = align; words.color = colour; words.text = text; words.raycastTarget = false; words.enableWordWrapping = false; words.richText = true;
			return words;
		}
		static Button Press(Transform parent, string text, UnityAction action)
		{
			Image back = Block(parent, text, edge); back.raycastTarget = true;
			UIStyleState look = UISkinManager.defaultSkin == null ? null : UISkinManager.defaultSkin.button.normal;
			if (look != null && look.background != null) { back.sprite = look.background; back.type = Image.Type.Sliced; back.color = Color.white; }
			TextMeshProUGUI words = Text(back.rectTransform, "text", 18, TextAlignmentOptions.Center, Color.white, text); Stretch(words.rectTransform, 0, 0, 0, 0);
			Button button = back.gameObject.AddComponent<Button>(); button.onClick.AddListener(action); return button;
		}

		static Texture2D Snow
		{
			get
			{
				if (snow != null) return snow;
				snow = new Texture2D(256, 256, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
				Color32[] pixels = new Color32[256 * 256];
				System.Random dice = new System.Random(3);
				for (int i = 0; i < pixels.Length; ++i) { byte v = (byte)(dice.NextDouble() < 0.5 ? dice.Next(90) : 90 + dice.Next(165)); pixels[i] = new Color32(v, v, v, (byte)(120 + dice.Next(135))); }
				snow.SetPixels32(pixels); snow.Apply();
				return snow;
			}
		}
		static Texture2D Lines
		{
			get
			{
				if (lines != null) return lines;
				lines = new Texture2D(1, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
				lines.SetPixels32(new[] { new Color32(0, 0, 0, 255), new Color32(0, 0, 0, 120), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 120) }); lines.Apply();
				return lines;
			}
		}

		// ---- what's shown
		public void Say(string text, float seconds = 4) { if (canvas == null) return; says.text = text; sayUntil = Time.unscaledTime + seconds; }
		public void Hint(string text) { if (canvas == null) return; if (hint.text != text) hint.text = text; }
		public bool IsReading { get { return note.gameObject.activeSelf; } }
		public void Read(string title, string text) { if (canvas == null) return; note.gameObject.SetActive(title != null); if (title == null) return; noteTitle.text = title; noteText.text = text; }
		public void Call(Texture gene, string text, float interference)
		{
			if (canvas == null) return;
			if (call.gameObject.activeSelf != (text != null)) call.gameObject.SetActive(text != null);
			if (text == null) return;
			face.texture = gene; face.color = gene == null ? Color.black : Color.white;
			callNoise.color = new Color(1, 1, 1, interference); callNoise.uvRect = new Rect(UnityEngine.Random.value, UnityEngine.Random.value, 0.5f, 0.5f);
			if (callText.text != text) callText.text = text;
		}
		public void Fade(float darkness, string title = "", string line = "") { if (canvas == null) return; black.color = new Color(0, 0, 0, darkness); black.raycastTarget = darkness > 0.5f; big.text = title; small.text = line; float shown = Mathf.Clamp01(darkness * 1.4f); big.color = new Color(1, 1, 1, shown); small.color = new Color(dim.r, dim.g, dim.b, shown); }
		public void Static(float strength) { if (canvas == null) return; death.color = new Color(1, 1, 1, strength); death.uvRect = new Rect(UnityEngine.Random.value, UnityEngine.Random.value, 3.5f, 2); }

		static string HourName(int hour) { return hour == 0 ? "12 AM" : hour + " AM"; }

		public void Tick(float dt, Night shift, Watch watch, bool isShown, bool isTablet, bool isOver)
		{
			if (canvas == null) return;
			if (canvas.activeSelf != isShown) canvas.SetActive(isShown);
			if (!isShown) return;
			if (Time.unscaledTime > sayUntil && says.text.Length > 0) says.text = "";
			up = Mathf.MoveTowards(up, IsUp && isTablet ? 1 : 0, dt * 6);
			if (tablet.gameObject.activeSelf != up > 0) tablet.gameObject.SetActive(up > 0);
			float slide = 1 - Mathf.SmoothStep(0, 1, up);
			tablet.anchoredPosition = new Vector2(0, -760 * slide);
			bool isNight = shift != null;
			call.anchoredPosition = up > 0.5f ? new Vector2(46, -82) : new Vector2(26, -40); // below what is written at the top
			bool isHud = isNight && up < 0.5f && !isOver;
			if (hud.gameObject.activeSelf != isHud) hud.gameObject.SetActive(isHud);
			float left = isNight ? shift.Power : 100;
			int using_ = isNight ? shift.Usage : 1;
			string percent = Mathf.CeilToInt(left) + "%", time = isNight ? HourName(shift.Hour) : "Day";
			Color level = left > 50 ? new Color(0.35f, 0.85f, 0.4f) : left > 20 ? amber : new Color(1, 0.35f, 0.25f);
			if (up > 0)
			{
				Eye eye = watch.Eye;
				bool isLost = watch.Lost > 0;
				place.text = eye.Id + "   " + eye.Label;
				clock.text = time + (isNight ? "   T+ " + Night.Clock(shift.Time) : "");
				lost.text = isLost ? "NO SIGNAL\n<size=20>Something is blocking the relay</size>" : "";
				noise.uvRect = new Rect(UnityEngine.Random.value, UnityEngine.Random.value, 2.6f, 1.6f);
				noise.color = new Color(1, 1, 1, isLost ? 0.92f : (isNight ? 0.075f : 0.035f) + 0.03f * UnityEngine.Random.value);
				for (int i = 0; i < 4; ++i) signal[i].color = !isLost && i < (isNight ? 3 : 4) ? green : new Color(0.2f, 0.25f, 0.22f);
				foreach (KeyValuePair<string, Image> button in buttons) button.Value.color = button.Key == eye.Id ? (Time.unscaledTime % 1 < 0.6f ? new Color(0.3f, 0.75f, 0.35f) : new Color(0.2f, 0.5f, 0.25f)) : edge;
				bar.rectTransform.sizeDelta = new Vector2(256 * left / 100, 14); bar.color = level; charge.text = percent;
				for (int i = 0; i < 6; ++i) use[i].color = i < using_ ? (i < 2 ? green : i < 4 ? amber : new Color(1, 0.35f, 0.25f)) : new Color(0.12f, 0.15f, 0.13f);
				mission.text = isNight ? (shift.Number > 5 ? "Overtime" : "Night " + shift.Number + " of 5") : "Off duty";
				if (clockIn.gameObject.activeSelf == isNight) clockIn.gameObject.SetActive(!isNight);
				if (!isNight && clockInText != null) clockInText.text = "Clock in: " + (diner.NextNight > 5 ? "overtime" : "night " + diner.NextNight);
			}
			if (!isNight) return;
			hour.text = time; night.text = shift.Number > 5 ? "Overtime" : "Night " + shift.Number;
			power.text = "Electric Charge  " + percent;
			bar2.rectTransform.sizeDelta = new Vector2(202 * left / 100, 14); bar2.color = level;
			for (int i = 0; i < 6; ++i) use2[i].color = i < using_ ? (i < 2 ? green : i < 4 ? amber : new Color(1, 0.35f, 0.25f)) : new Color(0, 0, 0, 0.4f);
		}

		// What's drawn over everything would also cover KSP's windows. While one of those is open the black goes right behind them, still in front of the buttons.
		public void LetDialogsIn(bool isIn)
		{
			if (canvas == null) return;
			Canvas sheet = canvas.GetComponent<Canvas>();
			KSP.UI.UIMasterController all = KSP.UI.UIMasterController.Instance;
			if (isIn == (sheet.renderMode == RenderMode.ScreenSpaceCamera) || isIn && (all == null || all.uiCamera == null)) return;
			if (isIn) { sheet.renderMode = RenderMode.ScreenSpaceCamera; sheet.worldCamera = all.uiCamera; sheet.planeDistance = 440; sheet.sortingLayerName = "ScreenMessages"; sheet.sortingOrder = 20; }
			else { sheet.renderMode = RenderMode.ScreenSpaceOverlay; sheet.worldCamera = null; sheet.sortingLayerName = "Default"; sheet.sortingOrder = 20; }
		}

		public void Destroy() { if (canvas != null) UnityEngine.Object.Destroy(canvas); }
	}

	static class Placing
	{
		// x and y from the anchor (ax, ay), with the pivot (px, py); by default the pivot is in the middle of the anchor's side
		public static void Put(this RectTransform area, float x, float y, float w, float h, float ax, float ay, float px = -1, float py = 0.5f)
		{
			area.anchorMin = area.anchorMax = new Vector2(ax, ay);
			area.pivot = new Vector2(px < 0 ? ax : px, py);
			area.sizeDelta = new Vector2(w, h);
			area.anchoredPosition = new Vector2(x, y);
		}
	}
}
