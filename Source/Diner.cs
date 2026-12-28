using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FiveNightsAtJeb
{
	// Sits in the cabin's config and wakes the building up when its inside is made
	public class InternalJebsDiner : InternalModule
	{
		Diner diner;

		public override void OnAwake()
		{
			if (!HighLogic.LoadedSceneIsFlight || diner != null || part == null || internalModel == null) return;
			try { diner = Diner.Open(internalModel, part); }
			catch (Exception error) { Boot.Complain("opening the diner", error); }
		}

		void OnDestroy() { if (diner != null) Destroy(diner.gameObject); }
	}

	// The building while somebody's in it: day, night, the five Jebs, and what the night guard does
	[DefaultExecutionOrder(9000)]
	public class Diner : MonoBehaviour
	{
		public static Diner Current;
		public InternalModel Cabin;
		public Part Part;
		public ModuleJebsDiner Book; // remembers which night it is
		public Floor Floor;
		public Lights Lights;
		public Things Things;
		public Sounds Sounds;
		public Watch Watch;
		public Screens Screens;
		public Night Night;
		public readonly Puppet[] Jebs = new Puppet[5];
		public Material Bright;
		Transform root;
		SunBlock sun;
		Light lamp;
		Light panelLamp;
		bool isReady, wasInside, isFailed;

		public bool IsNight { get { return Night != null; } }
		public bool IsPowerOut { get { return Night != null && Night.IsDark; } }
		public float Power { get { return Night == null ? 100 : Night.Power; } }
		public double ClockHours { get { return Night != null ? Night.Time / Night.SecondsPerHour : DateTime.Now.TimeOfDay.TotalHours; } }
		public Vector3 Down { get; private set; }
		public Vector3 Eye { get; private set; } // of the player, in the building
		public Vector3 Local(Vector3 world) { return root.InverseTransformPoint(world); }
		public Transform Root { get { return root; } }

		public static Diner Open(InternalModel cabin, Part part)
		{
			Transform root = cabin.FindModelTransform("diner");
			if (root == null) throw new Exception("the cabin has no diner in it");
			GameObject holder = new GameObject("FiveNightsAtJeb");
			holder.transform.SetParent(cabin.transform.parent, false);
			holder.transform.position = root.position; holder.transform.rotation = root.rotation;
			Diner diner = holder.AddComponent<Diner>();
			diner.Cabin = cabin; diner.Part = part; diner.root = root; diner.Book = part.FindModuleImplementing<ModuleJebsDiner>();
			diner.Down = -root.up;
			foreach (AssemblyLoader.LoadedAssembly mod in AssemblyLoader.loadedAssemblies) if (mod.name == "FreeCrewIVA") { diner.KeepOffTheTable(); break; }
			return diner;
		}

		// FreeCrewIVA lets people out of their chairs at the nearest free spot, and at the birthday table that's on the table. This tells it there's no room. Nothing bumps into it: FreeIva keeps the two layers apart.
		public const string NoStand = "nobody stands here";
		void KeepOffTheTable()
		{
			GameObject box = new GameObject(NoStand) { layer = 20 };
			box.transform.SetParent(transform, false);
			box.transform.localPosition = new Vector3(4.85f, 0.5f, 1.7f);
			box.AddComponent<BoxCollider>().size = new Vector3(0.86f, 0.3f, 0.86f);
		}

		// Only once somebody goes in: until then the building costs nothing
		void Prepare()
		{
			isReady = true;
			float began = Time.realtimeSinceStartup;
			transform.position = root.position; transform.rotation = root.rotation;
			Floor = Plan.Get.NewFloor();
			Lights = new Lights(Floor);
			Lights.Take(root);
			Bright = new Material(Shader.Find("KSP/UnlitColor")); Bright.SetColor("_Color", Color.white);
			Sounds = new Sounds(Floor);
			Things = new Things(this, root, transform);
			Watch = new Watch(this, root);
			Screens = new Screens(this, Floor, Watch.Picture);
			Screens.Chosen = which => { if (which != Watch.Current) { Watch.Current = which; Watch.Lost = Mathf.Max(Watch.Lost, 0.12f); Sounds.Play("blip", null, 0.4f); } };
			foreach (Material screen in Lights.GlowMaterials("monitor")) { screen.shader = Shader.Find("KSP/Unlit"); screen.mainTexture = Watch.Picture; screen.SetColor("_Color", Color.white); }
			for (int i = 0; i < 5; ++i)
			{
				try { Jebs[i] = Puppet.Make((Who)i, transform); if (Jebs[i] != null) foreach (Renderer skin in Jebs[i].Skins) Lights.Simplify(skin); }
				catch (Exception error) { Boot.Complain("making " + (Who)i, error); }
			}
			GameObject holder = new GameObject("lamp");
			holder.transform.SetParent(transform, false);
			lamp = holder.AddComponent<Light>();
			lamp.type = LightType.Spot; lamp.range = 7; lamp.spotAngle = 62; lamp.intensity = 1.15f; lamp.color = new Color(1, 0.96f, 0.86f); lamp.cullingMask = 1 << 16 | 1 << 20; lamp.shadows = LightShadows.Soft; lamp.shadowStrength = 0.9f; lamp.shadowNearPlane = 0.1f; lamp.shadowBias = 0.02f; lamp.enabled = false;
			sun = new SunBlock { IsInside = camera => Watch.Is(camera) || (wasInside && InternalCamera.Instance != null && camera.gameObject == InternalCamera.Instance.gameObject) };
			sun.Mine.Add(lamp);
			// the real instruments on the wall don't know our painted light
			GameObject over = new GameObject("panel lamp");
			over.transform.SetParent(transform, false); over.transform.localPosition = new Vector3(0.62f, 1.12f, -3.55f);
			panelLamp = over.AddComponent<Light>();
			panelLamp.type = LightType.Point; panelLamp.range = 1.1f; panelLamp.color = new Color(1, 0.95f, 0.85f); panelLamp.cullingMask = 1 << 20; panelLamp.shadows = LightShadows.None;
			sun.Mine.Add(panelLamp);
			Walker.Hook();
			Things.Shutters(false);
			OtherPosters(false);
			DayJebs();
			Boot.Log("the diner is open (" + (Time.realtimeSinceStartup - began).ToString("0.00") + " s, " + Things.All.Count + " things)");
		}

		void OnDestroy()
		{
			if (Current == this) Current = null;
			if (!isReady) return;
			if (sun != null) sun.Dispose(); // first of all: it listens to every camera
			if (Things == null || Screens == null) return; // it never got ready
			try { Leave(); }
			catch (Exception error) { Boot.Complain("leaving the diner", error); }
			foreach (Machine machine in machines.Values) machine.Leave();
			foreach (Puppet puppet in Jebs) if (puppet != null) puppet.Destroy();
			if (gene != null) Destroy(gene);
			if (genePicture != null) { genePicture.Release(); Destroy(genePicture); }
			Watch.Destroy(); Screens.Destroy(); Sounds.Destroy(); Lights.Destroy();
			Destroy(Bright);
		}

		bool IsInside()
		{
			if (Cabin == null || root == null || Part == null || Part.vessel != FlightGlobals.ActiveVessel || CameraManager.Instance == null || CameraManager.Instance.currentCameraMode != CameraManager.CameraMode.IVA || InternalCamera.Instance == null) return false;
			Vector3 at = root.InverseTransformPoint(InternalCamera.Instance.transform.position);
			return Mathf.Abs(at.x) < 6.4f && Mathf.Abs(at.z) < 5.9f && at.y > -0.6f && at.y < 2.2f;
		}

		void Update()
		{
			if (isFailed) return;
			bool isInside = IsInside();
			if (isInside && !isReady)
			{
				try { Prepare(); }
				catch (Exception error) { isFailed = true; Boot.Complain("getting the diner ready", error); return; }
			}
			if (!isReady) return;
			if (isInside) Eye = Local(InternalCamera.Instance.transform.position); // Enter wants to know which seat it is
			if (isInside != wasInside) { wasInside = isInside; if (isInside) Enter(); else Leave(); }
			if (!isInside) { Sounds.Tick(Eye, Vector3.right, Time.unscaledDeltaTime); Screens.Tick(0, Night, Watch, false, false, false); return; }
			float dt = Time.deltaTime;
			Transform eye = InternalCamera.Instance.transform;
			Eye = Local(eye.position);
			Gravity();
			Sounds.IsMuted = FlightDriver.Pause;
			if (dt > 0)
			{
				Hands(eye);
				Shift(dt);
				Story(dt);
				Act(dt);
				Shine(dt);
				Things.Tick(dt);
				Things.CloseDoors();
				Phone(dt);
				Play(dt);
			}
			bool isCameraUp = Screens.IsUp;
			float rate = isCameraUp ? Settings.CameraRate : Floor.RoomAt(new Vector2(Eye.x, Eye.z)) == Floor["office"] && !IsPowerOut ? 6 : 0;
			Watch.Tick(dt, rate);
			if (!isCameraUp && !IsPowerOut && Time.unscaledTime > nextIdle) { nextIdle = Time.unscaledTime + 7; Watch.Current = (Watch.Current + 1) % Plan.Get.Eyes.Count; } // the monitor on the desk goes round
			Screens.Tick(Time.unscaledDeltaTime, Night, Watch, true, !FlightDriver.Pause, ending != null);
			Walker.Help(Night == null && !Screens.IsUp);
			guests.Tick(Part, root, Lights);
			Lights.Keep(false);
			Sounds.Speaker = isCameraUp ? Watch.Room : null;
			Sounds.Tick(Eye, root.InverseTransformDirection(eye.right), Time.unscaledDeltaTime);
		}
		float nextIdle;
		readonly Guests guests = new Guests();

		void LateUpdate()
		{
			if (!isReady || !wasInside || isFailed) return;
			float dt = Time.deltaTime;
			for (int i = 0; i < 5; ++i) if (Jebs[i] != null && Jebs[i].Object.activeSelf) Jebs[i].Pose(dt);
			Things.Late(dt, InternalCamera.Instance.transform);
			if (lamp.enabled) { Transform eye = InternalCamera.Instance.transform; lamp.transform.position = eye.position - eye.up * 0.06f + eye.right * 0.05f; lamp.transform.rotation = Quaternion.Slerp(lamp.transform.rotation, eye.rotation, 1 - Mathf.Exp(-dt * 14)); }
		}

		void FixedUpdate() { if (isReady && wasInside) Things.FixedTick(pull); }

		Vector3 pull;
		void Gravity()
		{
			Vessel ship = Part.vessel;
			Vector3 felt = ship.LandedOrSplashed ? (Vector3)ship.graviticAcceleration : (Vector3)(-ship.perturbation);
			pull = root.TransformDirection(Part.transform.InverseTransformDirection(felt));
			if (ship.LandedOrSplashed && pull.sqrMagnitude > 0.01f) Down = pull.normalized;
			else Down = -root.up;
		}

		void Enter()
		{
			Current = this;
			Sounds.IsMuted = false;
			panelLamp.enabled = true;
			Lights.Keep(true);
			if (neck == 0) { neck = InternalCamera.Instance.maxRot; InternalCamera.Instance.maxRot = Mathf.Max(neck, 165); } // the same buttons are a little behind it, and the time clock is right behind it
			Part.SetHighlight(false, true); // the mouse may still have been on the building
			if (IsNight) return;
			bool isInChair = !Walker.IsWalking && Floor["office"].Has(new Vector2(Eye.x, Eye.z), 0.1f);
			string hello = NextNight > 1 ? "Welcome back." : "Jeb's Family Diner.", where = isInChair ? " To start the night, clock in on the cameras [" + Settings.CameraKey + "], or at the time clock behind you." : NextNight > 1 ? " The time clock is in the security office." : " The night shift starts at the time clock in the security office.";
			bool isStuck = Missing != null && !wasTold;
			wasTold = true;
			Say(hello + where + (isStuck ? "\n" + Missing : ""), isStuck ? 12 : 7);
		}

		// Why nobody can get up in here, or null. FreeIva.cfg makes FreeIva know this building, and that only counts with ModuleManager
		string Missing
		{
			get
			{
				if (Part.Modules.Contains("ModuleFreeIva")) return null;
				return Walker.HasFreeIva ? "Getting up and walking around needs ModuleManager, next to FreeIva." : "Getting up and walking around needs the mods FreeIva and ModuleManager.";
			}
		}
		static bool wasTold;
		public int NextNight { get { return Book == null ? 1 : Book.Night; } }

		// Out of the cabin: everything waits
		void Leave()
		{
			if (Current == this) Current = null;
			LowerCameras();
			StopPlaying();
			KspButtons(true);
			Walker.Help(true);
			Walker.IsFrozen = false;
			InputLockManager.RemoveControlLock(locked);
			if (Screens != null) { Screens.Read(null, null); Screens.Hint(""); Screens.Tick(0, Night, Watch, false, false, false); }
			if (Sounds != null) Sounds.Quiet();
			if (lamp != null) lamp.enabled = false;
			if (panelLamp != null) panelLamp.enabled = false;
			guests.Leave();
			if (neck != 0 && InternalCamera.Instance != null) InternalCamera.Instance.maxRot = neck;
			neck = 0;
		}

		public void Say(string text, float seconds = 4) { Screens.Say(text, seconds); }

		// ---- hands
		const string locked = "FiveNightsAtJeb";
		Thing target;
		RaycastHit at;
		float reach { get { return Walker.IsWalking ? 1.35f : 1.9f; } } // from the chair to the buttons at the doors
		float neck;

		Ray Aim(Transform eye)
		{
			Camera camera = eye.GetComponent<Camera>();
			if (camera == null || Cursor.lockState == CursorLockMode.Locked || !Cursor.visible) return new Ray(eye.position, eye.forward);
			return camera.ScreenPointToRay(Input.mousePosition);
		}

		static bool IsOverUi { get { return Cursor.lockState != CursorLockMode.Locked && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(); } }

		void Hands(Transform eye)
		{
			target = null;
			if (ending != null) { Screens.Hint(""); return; }
			if (Walker.IsBuilding) { LowerCameras(); Screens.Hint(""); return; } // those clicks and keys are for the builder
			if (Input.GetKeyDown(KeyCode.Y) && !IsTyping && Missing != null) Say(Missing); // FreeIva's key for it
			if (Walker.IsGettingUp) { Walker.IsGettingUp = false; LowerCameras(); }
			if (Input.GetKeyDown(Settings.CameraKey) && !IsTyping) { if (Screens.IsUp) LowerCameras(); else if (IsAtDesk) RaiseCameras(); }
			if (Screens.IsUp)
			{
				Screens.Hint("");
				if (!IsAtDesk || IsPowerOut) LowerCameras();
				int step = Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) ? 1 : Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) ? -1 : 0;
				if (step != 0) { int count = Plan.Get.Eyes.Count; Screens.Chosen((Watch.Current + step + count) % count); }
				return;
			}
			if (Screens.IsReading) { Screens.Hint(""); if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(Settings.UseKey)) { Screens.Read(null, null); Sounds.Play("paper", null, 0.3f); } return; }
			if (playing != null) { Screens.Hint(""); if (Input.GetKeyDown(Settings.UseKey) || Input.GetMouseButtonDown(0)) StopPlaying(); return; }
			if (Input.GetKeyDown(Settings.LampKey) && !IsTyping) { lamp.enabled = !lamp.enabled; Sounds.Play("switch", null, 0.4f); }
			Ray ray = Aim(eye);
			target = Things.Under(ray, reach, out at);
			bool isBlocked = IsOverUi;
			Screens.Hint(isBlocked ? "" : Things.Held != null ? Things.Held.Label : target == null ? "" : target.Label);
			if (target != null && !isBlocked && Things.Held == null) Outline(target);
			bool isClick = Input.GetMouseButtonDown(0) && !isBlocked, isUse = Input.GetKeyDown(Settings.UseKey) && !IsTyping;
			if (!isClick && !isUse) return;
			try
			{
				if (Things.Held != null) { if (target != null && target.Kind != "loose" && target.Kind != "poster") Things.Use(target); else if (isUse) Things.PutOrThrow(at.collider != null, at, ray); else Things.UseHeld(at.collider != null, at, ray); }
				else if (target != null) Things.Use(target);
				else Boop(ray);
			}
			catch (Exception error) { Boot.Complain("using " + (target == null ? "nothing" : target.Kind), error); }
		}

		static bool IsTyping { get { return EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null && EventSystem.current.currentSelectedGameObject.GetComponent<TMPro.TMP_InputField>() != null; } }

		// A little brighter, so you know what you're about to use
		Material outline;
		void Outline(Thing thing)
		{
			if (outline == null) { outline = new Material(Shader.Find("KSP/Particles/Additive") ?? Shader.Find("KSP/UnlitColor")); outline.SetColor("_TintColor", new Color(0.10f, 0.16f, 0.08f, 0.12f)); outline.mainTexture = Texture2D.whiteTexture; }
			foreach (MeshFilter mesh in thing.Meshes) if (mesh != null && mesh.sharedMesh != null && mesh.gameObject.activeInHierarchy) for (int i = 0; i < mesh.sharedMesh.subMeshCount; ++i) Graphics.DrawMesh(mesh.sharedMesh, mesh.transform.localToWorldMatrix, outline, 16, InternalCamera.Instance.GetComponent<Camera>(), i, null, false, false, false);
		}

		// Jeb's nose, if he holds still for it. Otherwise whatever is there gets a knock
		void Boop(Ray ray)
		{
			for (int i = 0; i < 5; ++i)
			{
				Puppet puppet = Jebs[i];
				if (puppet == null || !puppet.Object.activeSelf) continue;
				Vector3 way = puppet.HeadAt - ray.origin;
				float along = Vector3.Dot(way, ray.direction);
				if (along < 0 || along > 1.5f || (way - ray.direction * along).magnitude > 0.2f || (at.collider != null && at.distance < along - 0.15f)) continue;
				Sounds.Play("honk", Local(puppet.HeadAt), 0.8f, 0.85f + 0.1f * i);
				booped = i; boopedAt = Time.time;
				if (IsNight && Night.Jebs[i].Doing != Doing.Chase) { Night.Player = new Vector2(Eye.x, Eye.z); Night.Kill(Night.Jebs[i]); }
				else if (!IsNight) Say(new[] { "Bon Jeb", "Chica Jeb", "Jebby Fazkerman", "Captain Crashbeard", "Golden Jeb" }[i] + " honks.", 2);
				return;
			}
			Things.Knock(at);
		}
		int booped = -1;
		float boopedAt = -9;

		// ---- cameras
		bool IsAtDesk { get { return Floor["office"].Has(new Vector2(Eye.x, Eye.z), 0.1f) && !IsPowerOut; } }
		bool wasMouseGrabbed;

		public void RaiseCameras()
		{
			if (Screens.IsUp || ending != null) return;
			Screens.IsUp = true;
			wasMouseGrabbed = CameraMouseLook.MouseLocked;
			CameraMouseLook.SetMouseLook(false);
			InputLockManager.SetControlLock(ControlTypes.CAMERACONTROLS | ControlTypes.THROTTLE | ControlTypes.PITCH | ControlTypes.YAW | ControlTypes.ROLL | ControlTypes.STAGING, locked);
			Walker.IsFrozen = Walker.MayGetUp = true;
			Things.Drop();
			Sounds.Play("camup", null, 0.5f);
			if (Night != null) Night.IsCameraUp = true;
		}

		public void LowerCameras()
		{
			if (Screens == null || !Screens.IsUp) return;
			Screens.IsUp = false;
			InputLockManager.RemoveControlLock(locked);
			Walker.IsFrozen = Walker.MayGetUp = false;
			if (wasMouseGrabbed && CameraManager.Instance != null && CameraManager.Instance.currentCameraMode == CameraManager.CameraMode.IVA) CameraMouseLook.SetMouseLook(true);
			Sounds.Play("camdown", null, 0.5f);
			if (Night == null) return;
			Night.IsCameraUp = false;
			Night.CameraDown();
		}

		// ---- things that belong to the job
		public void Use(Thing thing)
		{
			Vector3 there = Local(thing.Node.position);
			switch (thing.Kind)
			{
				case "monitor": RaiseCameras(); return;
				case "timeclock":
					if (Night == null) StartNight(NextNight);
					else { Sounds.Play("jammed", there, 0.5f); Say("Your shift ends at 6 AM."); }
					return;
				case "doorbutton": case "lightbutton": SideButton(thing.Kind == "doorbutton", thing.Get("side") == "west" ? 0 : 1, there); return;
				case "abort": Abort(); return;
				case "stage":
					Sounds.Play("stage", there, 0.9f);
					if (Night == null) { Effects.Confetti(transform, transform.InverseTransformPoint(thing.Node.position), transform.InverseTransformDirection(Down)); return; }
					Say("Stage 1: both doors"); // everything at once, as it should be
					for (int side = 0; side < 2; ++side) if (!Night.IsShut[side]) SideButton(true, side, new Vector3(side == 0 ? -1.4f : 1.4f, 0.5f, -4.8f));
					return;
				case "crank":
					thing.Node.localRotation = thing.Node.localRotation * Quaternion.AngleAxis(-120, Vector3.forward);
					Sounds.Play("crank", there, 0.9f);
					if (Night == null) return;
					if (!Night.Crank()) Say("The generator is too hot to go on.");
					return;
				case "battery":
					if (Night == null) { Sounds.Play("plastic", there); Say("A spare Z-100 battery, for bad nights."); return; }
					if (Night.Battery()) { Sounds.Play("powerup", there, 0.7f); Say("+8% Electric Charge"); thing.Node.gameObject.SetActive(false); }
					return;
				case "phone": if (words != null) HangUp(); else Sounds.Play("pickup", there, 0.5f); return;
				case "jukebox": NextRecord(there); return;
				case "button": showUntil = showUntil > Time.time ? 0 : Time.time + 45; song = song % 3 + 1; Sounds.Play("switch", there, 0.7f); if (Night != null) { showUntil = 0; Sounds.Play("jammed", there, 0.5f); } return;
				case "arcade": StartPlaying(thing); return;
				case "read": Screens.Read(thing.Label, string.Join("\n", thing.More.GetValues("line"))); Sounds.Play("paper", there, 0.5f); return;
				case "gauge": Say("Electric Charge: " + Mathf.CeilToInt(Power) + "%", 2); Sounds.Play("glass", there, 0.4f); return;
				case "exit":
					if (Night != null) { Sounds.Play("jammed", there, 0.6f); Say("Locked until 6 AM. There's always ABORT."); return; }
					Sounds.Play("door", there, 0.7f);
					if (!Walker.GoOutside(Cabin)) Say(Walker.HasFreeIva ? "Get up first." : "Use the kerbal's portrait to go outside.");
					return;
				default: Sounds.Play("wood", there, 0.4f); return;
			}
		}

		void SideButton(bool isDoor, int side, Vector3 there)
		{
			if (Night == null)
			{
				if (isDoor) { dayShut[side] = !dayShut[side]; Sounds.Play(dayShut[side] ? "doorclose" : "dooropen", DoorAt(side), 0.8f); }
				else { dayLit[side] = !dayLit[side]; Sounds.Play("switch", there, 0.6f); }
				return;
			}
			if (Night.IsJammed[side] || Night.IsDark) { Sounds.Play("jammed", there, 0.7f); return; }
			if (isDoor) { Night.IsShut[side] = !Night.IsShut[side]; Sounds.Play(Night.IsShut[side] ? "doorclose" : "dooropen", DoorAt(side), 0.95f); }
			else { Night.IsLit[side] = !Night.IsLit[side]; if (Night.IsLit[side]) Night.IsLit[1 - side] = false; Sounds.Play("switch", there, 0.6f); if (Night.IsLit[side]) Startle(side); }
		}

		static Vector3 DoorAt(int side) { return new Vector3(side == 0 ? -1.5f : 1.5f, 0.5f, Floor.DoorZ); }
		readonly bool[] dayShut = new bool[2], dayLit = new bool[2];

		void Startle(int side) { foreach (Jeb jeb in Night.Jebs) if (jeb.Doing == Doing.Door && jeb.Side == side && !Night.IsShut[side]) { Sounds.Play("heart", null, 1, 1.3f); return; } }

		// ---- the shift
		// from the cameras: the same as the time clock
		public void ClockIn()
		{
			LowerCameras();
			if (Night == null && ending == null) StartNight(NextNight);
		}

		public void StartNight(int number)
		{
			StopPlaying();
			showUntil = 0;
			CloseTheHouse();
			Night = new Night(Floor, number, Environment.TickCount) { Happened = Happened };
			Night.Player = new Vector2(Eye.x, Eye.z);
			dark = 1.25f; darkTitle = "12:00 AM"; darkLine = number > 5 ? "Overtime" : "Night " + number;
			Sounds.Play("breaker", null, 0.8f);
			callIn = 4;
			Lights.Day = 0;
			Boot.Log("night " + number + " begins");
		}

		void CloseTheHouse()
		{
			Things.Drop();
			foreach (Thing thing in Things.All) if (thing.Kind == "door") Things.Open(thing, 0); else if (thing.Kind == "curtain" && thing.Get("which") == "stage") Things.Open(thing, 0); else if (thing.Kind == "breaker") thing.IsOn = false;
			foreach (RoomLight light in Lights.All) light.IsOn = true;
			Things.Shutters(true);
			dayShut[0] = dayShut[1] = dayLit[0] = dayLit[1] = false;
		}

		void Shift(float dt)
		{
			if (Night == null || ending != null) return;
			Night.Player = new Vector2(Eye.x, Eye.z);
			Night.IsInOffice = Floor["office"].Has(Night.Player, 0.05f);
			Night.IsCameraUp = Screens.IsUp;
			Night.Watching = Watch.Room;
			for (float left = Mathf.Min(dt, 0.5f); left > 0 && !Night.IsOver; left -= 0.05f) Night.Tick(Mathf.Min(left, 0.05f));
		}

		void Happened(string what, Jeb jeb)
		{
			Vector3 there = jeb == null ? Eye : new Vector3(jeb.At.x, 0.5f, jeb.At.y);
			switch (what)
			{
				case "glitch": if (Screens.IsUp) { Watch.Lost = Mathf.Max(Watch.Lost, UnityEngine.Random.Range(0.9f, 2.4f)); Sounds.Play("lost", null, 0.5f); } break;
				case "laugh": Sounds.Play("laugh" + UnityEngine.Random.Range(1, 4), there, 1.3f); break;
				case "knock": Sounds.Play("bang", there, 0.55f, 1.15f); break;
				case "atdoor": Sounds.Play("servo" + UnityEngine.Random.Range(1, 4), there, 0.4f); break;
				case "bang": for (int i = 0; i < 3; ++i) Later(i * 0.42f, () => { Sounds.Play("bang", DoorAt(0), 1); shaken = 0.4f; }); break;
				case "run": Sounds.Play("run", there, 1.5f); break;
				case "curtain": Sounds.Play("cloth", new Vector3(-3.6f, 0.6f, 2.65f), 0.8f); break;
				case "inside": Sounds.Play("servo2", there, 0.35f); break;
				case "saw": Sounds.Play("servo1", there, 1); Sounds.Play("itsme", there, 1); Say("RUN", 2); break;
				case "golden": Sounds.Play("itsme", null, 0.8f); OtherPosters(true); break;
				case "goldengone": OtherPosters(false); Watch.Lost = Mathf.Max(Watch.Lost, 0.5f); break;
				case "dark": Sounds.Play("powerdown", null, 1); LowerCameras(); break;
				case "light": Sounds.Play("powerup", null, 0.9f); break;
				case "facegone": Sounds.Stop("musicbox"); break;
				case "killed": Die(jeb); break;
				case "won": Survive(); break;
			}
		}

		// two posters have something behind them
		void OtherPosters(bool isOther) { foreach (Thing thing in Things.All) if (thing.Kind == "poster" && thing.Get("swap") != null) { Transform other = thing.Part("other"); if (other != null) other.gameObject.SetActive(isOther); } }

		readonly List<KeyValuePair<float, Action>> later = new List<KeyValuePair<float, Action>>();
		void Later(float seconds, Action what) { later.Add(new KeyValuePair<float, Action>(Time.time + seconds, what)); }
		float shaken;

		// ---- how it ends
		class Ending { public Jeb Killer; public float Time; public int Step; public bool IsAborted; }
		Ending ending;
		float dark;
		string darkTitle = "", darkLine = "";

		void Die(Jeb jeb)
		{
			LowerCameras(); StopPlaying(); HangUp(); Screens.Read(null, null);
			ending = new Ending { Killer = jeb };
			Walker.IsFrozen = true;
			Things.Drop();
			Sounds.Quiet();
			Sounds.Play("scream" + UnityEngine.Random.Range(1, 4), null, 1.4f);
			Boot.Log("the guard met " + jeb.Name + " at " + Night.Clock(Night.Time));
		}

		void Survive()
		{
			LowerCameras(); StopPlaying(); HangUp();
			ending = new Ending();
			Sounds.Quiet();
			Later(0.6f, () => Sounds.Play("sixam", null, 0.9f)); Later(5.2f, () => Sounds.Play("cheer", null, 0.9f));
			Boot.Log("night " + Night.Number + " survived with " + Night.Power.ToString("0") + "% left");
		}

		void Story(float dt)
		{
			for (int i = later.Count - 1; i >= 0; --i) if (Time.time >= later[i].Key) { Action what = later[i].Value; later.RemoveAt(i); what(); }
			if (dark > 0) dark = Mathf.Max(0, dark - dt * 0.42f);
			KspButtons(ending == null || ending.Killer == null || ending.Step > 1);
			if (ending == null) { Screens.Fade(Mathf.Clamp01(dark), darkTitle, darkLine); Screens.Static(0); return; }
			ending.Time += dt;
			float t = ending.Time;
			if (ending.Killer != null)
			{
				Screens.Fade(0);
				Screens.Static(t < 1.55f ? 0 : 1);
				if (t > 1.55f && ending.Step == 0) { ending.Step = 1; Sounds.Play("static", null, 0.8f); }
				if (t > 2.9f && ending.Step == 1) { ending.Step = 2; Sounds.Quiet(); Results(false); }
				if (ending.Step == 2) { Screens.Static(0); Screens.Fade(1); Screens.LetDialogsIn(true); }
				return;
			}
			// 5 AM turns into 6 AM
			Screens.Fade(Mathf.Clamp01(t * 1.5f), t > 8.6f ? "" : t < 2.2f ? "5:59 AM" : "6:00 AM", t < 5 || t > 8.6f ? "" : "Shift over");
			if (t > 8.6f && ending.Step == 0) { ending.Step = 1; Screens.LetDialogsIn(true); Results(true); }
		}

		// nothing in front of his face
		bool areButtonsHidden;
		void KspButtons(bool areShown)
		{
			KSP.UI.UIMasterController all = KSP.UI.UIMasterController.Instance;
			if (all == null || areShown != areButtonsHidden) return;
			if (areShown) { areButtonsHidden = false; all.ShowUI(); }
			else if (all.IsUIShowing) { areButtonsHidden = true; all.HideUI(); }
		}

		// KSP's own way of telling you how it went
		void Results(bool isWon)
		{
			Night over = Night;
			if (KSP.UI.UIMasterController.Instance != null && !KSP.UI.UIMasterController.Instance.IsUIShowing) KSP.UI.UIMasterController.Instance.ShowUI(); // or there'd be nothing to click on
			int number = over.Number;
			string outcome, title;
			if (isWon)
			{
				title = number > 5 ? "Overtime survived!" : number == 5 ? "Five nights survived!" : "Night " + number + " survived!";
				outcome = "The night guard was recovered at 100% of the original value.";
				if (Book != null) Book.Survived(number);
				Pay(number);
				if (number == 5) outcome += "\n\nThat's all five nights. Wernher von Kerman would like his notes back, and Mortimer has signed your paycheck: 120 funds.";
				else outcome += "\n\nPay: 120 funds.";
			}
			else { title = "Catastrophic Failure!"; outcome = "The night guard was destroyed by " + (over.Killer == null ? "the building" : over.Killer.Name) + "."; }
			List<string> log = over.Log.Count > 14 ? over.Log.GetRange(over.Log.Count - 14, 14) : over.Log;
			string text = outcome + "\n\n<b>Flight Log</b>\n" + string.Join("\n", log.ToArray());
			CameraMouseLook.SetMouseLook(false);
			List<DialogGUIBase> buttons = new List<DialogGUIBase>();
			buttons.Add(new DialogGUIFlexibleSpace());
			int next = isWon ? Mathf.Min(number + 1, Night.Overtime) : number;
			buttons.Add(new DialogGUIButton(isWon ? (next > 5 ? "Work overtime" : "Next: night " + next) : "Revert to Launch (12 AM)", () => After(isWon, next), 250, 32, true));
			buttons.Add(new DialogGUIButton(isWon ? "Enjoy the day" : "Revert to Assembly (daytime)", () => After(isWon, 0), 250, 32, true));
			PopupDialog.SpawnPopupDialog(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new MultiOptionDialog("FiveNightsAtJebResults", text, "Flight Results: " + title, HighLogic.UISkin, 540, buttons.ToArray()), false, HighLogic.UISkin);
			Screens.Hint("");
		}

		void After(bool isWon, int next)
		{
			EndNight();
			if (next > 0) StartNight(next);
			else dark = 1;
		}

		void EndNight()
		{
			Night = null; ending = null;
			KspButtons(true);
			Screens.LetDialogsIn(false);
			Walker.IsFrozen = false;
			later.Clear();
			Sounds.Quiet();
			Lights.Day = 1;
			foreach (RoomLight light in Lights.All) { light.Lamps = light.Accent = light.Flicker = 1; }
			foreach (string glow in darkened) Lights.Glow(glow, Lights.UsualGlow(glow));
			darkened.Clear();
			darkTitle = darkLine = "";
			Things.TidyUp();
			Things.Shutters(false);
			OtherPosters(false);
			DayJebs();
			// back in the office, whatever happened
			if (Walker.IsWalking) Walker.PutAt(root.TransformPoint(new Vector3(0.3f, 0.45f, -4.75f)), Quaternion.LookRotation(root.forward, root.up));
			Floor.Shut(0, false); Floor.Shut(1, false);
		}

		static void Pay(int number)
		{
			if (!Settings.Pay || HighLogic.CurrentGame == null) return;
			if (Funding.Instance != null) Funding.Instance.AddFunds(120, TransactionReasons.Contracts);
			if (ResearchAndDevelopment.Instance != null) ResearchAndDevelopment.Instance.AddScience(number, TransactionReasons.Contracts);
		}

		void Abort()
		{
			Sounds.Play("alarm", null, 0.9f); Sounds.Play("engine", null, 0.8f);
			if (Night != null) { Night.Write("The guard aborted"); Boot.Log("the guard aborted night " + Night.Number); EndNight(); Say("Abort! The shift doesn't count.", 5); }
			shaken = 1.5f;
			if (Walker.IsWalking) Later(1.2f, () => { if (Walker.GoOutside(Cabin)) StartCoroutine(Launch()); });
			else Say("Abort! (You're still strapped in.)", 4);
		}

		// The seat goes up. There is no seat
		System.Collections.IEnumerator Launch()
		{
			for (float until = Time.time + 6; Time.time < until;)
			{
				yield return new WaitForFixedUpdate();
				Vessel guard = FlightGlobals.ActiveVessel;
				if (guard == null || !guard.isEVA || guard.packed || guard.rootPart == null || guard.rootPart.rb == null || guard.evaController == null || !guard.evaController.Ready) continue;
				guard.rootPart.rb.velocity += (Vector3)guard.upAxis * 6 - Part.transform.right * 3;
				yield break;
			}
		}

		// ---- the Jebs, as you see them
		void DayJebs()
		{
			string[] homes = { "bon", "chica", "jebby", "crash" };
			for (int i = 0; i < 5; ++i)
			{
				Puppet puppet = Jebs[i];
				if (puppet == null) continue;
				puppet.Show(i < 4);
				if (i > 3) continue;
				foreach (Stand stand in Floor.Stands) if (stand.For == homes[i]) Put(puppet, stand.At, stand.Yaw);
				puppet.EyeGlow = 0; puppet.Jaw = puppet.Tilt = puppet.Lean = puppet.Shake = puppet.Nod = 0; puppet.IsSitting = false; puppet.Target = null; puppet.Reach[0] = puppet.Reach[1] = null; puppet.Stiff = 12;
				puppet.Play("idle", 0.6f);
			}
		}

		void Put(Puppet puppet, Vector2 at, float yaw)
		{
			puppet.Root.localPosition = new Vector3(at.x, Floor.Height(at), at.y);
			puppet.Root.localRotation = Quaternion.Euler(0, yaw, 0);
		}

		readonly float[] walked = new float[5];
		readonly Vector2[] wasAt = new Vector2[5];
		readonly float[] blink = new float[5];
		float curtain;

		void Act(float dt)
		{
			float cove = Night == null ? (peekUntil > Time.time ? 0.75f : 0) : new[] { 0, 0.3f, 0.62f, 1 }[Mathf.Clamp(Night[Who.Crash].Stage, 0, 3)];
			if (Mathf.Abs(cove - curtain) > 0.01f) { curtain = cove; foreach (Thing thing in Things.All) if (thing.Kind == "curtain" && thing.Get("which").StartsWith("cove")) { thing.Speed = 0.9f; Things.Open(thing, cove); } }
			bool isShow = Night == null && showUntil > Time.time;
			if (isShow) Sounds.Loop("song", "song" + song, new Vector3(0, 0.8f, 4.5f), 1);
			for (int i = 0; i < 5; ++i)
			{
				Puppet puppet = Jebs[i];
				if (puppet == null) continue;
				if (Night == null) { if (i < 4) Perform(puppet, i, isShow); }
				else Haunt(puppet, Night.Jebs[i], i, dt);
				if (!puppet.Object.activeSelf) continue;
				float extra = 1;
				Color own = Color.black;
				if (ending != null && ending.Killer != null && ending.Killer.Who == (Who)i) { float flash = Settings.Flashes ? (Time.time * 17 % 1 < 0.55f ? 1 : 0.35f) : 0.8f; own = new Color(0.78f, 0.80f, 0.86f) * flash; }
				else if (Night != null && Night.IsDark && i == (int)Who.Jebby && Night.IsFaceThere) own = new Color(0.55f, 0.52f, 0.5f) * (0.15f + 0.85f * Mathf.PerlinNoise(Time.time * 5, 0));
				else if (Night != null && i == (int)Who.Golden) own = new Color(0.16f, 0.14f, 0.07f);
				puppet.Light(Lights, root, extra, own);
			}
			if (shaken > 0) shaken = Mathf.Max(0, shaken - dt);
		}

		// by day they're on stage, and nice
		void Perform(Puppet puppet, int i, bool isShow)
		{
			Vector3 eye = InternalCamera.Instance.transform.position;
			bool isNear = (puppet.HeadAt - eye).magnitude < 3.2f;
			puppet.Target = isNear ? eye : (Vector3?)null;
			puppet.Jaw = 0; puppet.Tilt = 0;
			if (booped == i && Time.time - boopedAt < 0.7f) { puppet.Nod = 14 * Mathf.Sin((Time.time - boopedAt) * 9); return; }
			puppet.Nod = 0;
			if (!isShow || i == (int)Who.Crash) { puppet.Reach[0] = puppet.Reach[1] = null; puppet.Play("idle", 0.6f); return; }
			float beat = Time.time * 5.2f;
			puppet.Play(new[] { "idle_b", "idle_d", "idle_a" }[i], 1);
			puppet.Tilt = Mathf.Sin(beat) * 9; puppet.Lean = 4 + 4 * Mathf.Sin(beat * 2);
			Transform body = puppet.Root;
			if (i == (int)Who.Bon) puppet.Reach[1] = body.TransformPoint(new Vector3(0.05f, 0.25f + 0.04f * Mathf.Sin(beat * 4), 0.24f));
			if (i == (int)Who.Jebby) { puppet.Reach[1] = body.TransformPoint(new Vector3(0.07f, 0.40f, 0.20f)); puppet.Jaw = 0.25f + 0.3f * Mathf.PerlinNoise(beat, 0); puppet.Reach[0] = body.TransformPoint(new Vector3(-0.28f, 0.34f + 0.05f * Mathf.Sin(beat), 0.12f)); }
			if (i == (int)Who.Chica) { puppet.Reach[1] = body.TransformPoint(new Vector3(0.24f, 0.36f + 0.07f * Mathf.Sin(beat * 2), 0.14f)); puppet.Jaw = 0.18f * Mathf.PerlinNoise(beat * 1.3f, 4); }
		}

		void Haunt(Puppet puppet, Jeb jeb, int i, float dt)
		{
			bool isHere = jeb.Doing != Doing.Gone && !(jeb.Who == Who.Crash && jeb.Doing == Doing.Cove && jeb.Stage >= 3);
			if (Night.IsDark && jeb.Who == Who.Jebby) isHere = Night.IsFaceThere;
			if (ending != null) isHere = ending.Killer == jeb;
			puppet.Show(isHere);
			if (!isHere) return;
			Transform eye = InternalCamera.Instance.transform;
			puppet.Reach[0] = puppet.Reach[1] = null; puppet.Shake = 0; puppet.Nod = 0; puppet.Lean = 0; puppet.IsSitting = false;
			if (ending != null) { Pounce(puppet, eye); return; }
			Put(puppet, jeb.At, jeb.Yaw);
			// eyes: dead black with a point of light, unless he's still on stage
			if (Time.time > blink[i]) blink[i] = Time.time + UnityEngine.Random.Range(2f, 7f);
			puppet.EyeGlow = jeb.Doing == Doing.Show && Night.Hour < 1 ? 0 : blink[i] - Time.time < 0.12f ? 0.1f : 1;
			Vector3 watcher = Screens.IsUp && Watch.Room == jeb.Room ? root.TransformPoint(Watch.Eye.At) : eye.position;
			bool isMoving = jeb.IsMoving;
			float step = (jeb.At - wasAt[i]).magnitude;
			wasAt[i] = jeb.At;
			if (step > 0.0001f && step < 0.6f)
			{
				walked[i] += step;
				Things.MakeWay(new Vector3(jeb.At.x, Floor.Height(jeb.At) + 0.2f, jeb.At.y), dt);
				float stride = jeb.Speed > 1 ? 0.42f : 0.24f;
				if (walked[i] > stride) { walked[i] -= stride; Sounds.Play("step" + UnityEngine.Random.Range(1, 5), new Vector3(jeb.At.x, 0.05f, jeb.At.y), jeb.Speed > 1 ? 0.7f : 0.75f, UnityEngine.Random.Range(0.94f, 1.06f)); }
			}
			puppet.Tilt = Mathf.MoveTowards(puppet.Tilt, 0, dt * 60); puppet.Jaw = Mathf.MoveTowards(puppet.Jaw, 0, dt * 2);
			puppet.Target = null;
			bool isInHall = jeb.Room == "west" || jeb.Room == "east";
			if (isMoving && jeb.Doing != Doing.Bang)
			{
				puppet.Stiff = jeb.Speed > 1 ? 16 : 9;
				if (jeb.Speed > 1) { puppet.Play("wkC_run", 1.25f); puppet.Lean = 16; puppet.Jaw = 0.8f; puppet.Reach[1] = puppet.Root.TransformPoint(new Vector3(0.14f, 0.5f, 0.34f)); }
				else { puppet.Play("wkC_forward", jeb.Speed / 0.62f); if (isInHall && (eye.position - puppet.HeadAt).magnitude < 2.6f) puppet.Target = watcher; if (jeb.Doing == Doing.Chase) { puppet.Target = eye.position; puppet.Jaw = 0.55f; puppet.Lean = 10; puppet.Reach[0] = puppet.Root.TransformPoint(new Vector3(-0.16f, 0.42f, 0.36f)); puppet.Reach[1] = puppet.Root.TransformPoint(new Vector3(0.16f, 0.42f, 0.36f)); } }
				return;
			}
			puppet.Stiff = 5;
			puppet.Play("idle", 0.35f);
			string pose = jeb.Doing == Doing.Cove ? "cove" : jeb.Spot == null ? "stand" : jeb.Spot.Pose;
			float slow = Mathf.PerlinNoise(Time.time * 0.15f, i * 5);
			switch (jeb.Doing)
			{
				case Doing.Slump: puppet.IsSitting = true; puppet.Nod = 24; puppet.Tilt = 16; puppet.EyeGlow = 0.8f; puppet.Jaw = 0.5f; puppet.Root.localPosition += Vector3.down * 0.02f; return;
				case Doing.Bang: { float t = Mathf.Sin(jeb.Since * 15); puppet.Jaw = 1; puppet.Lean = 10 + 8 * t; puppet.Reach[1] = puppet.Root.TransformPoint(new Vector3(0.1f, 0.46f, 0.26f + 0.12f * t)); puppet.Target = eye.position; return; }
				case Doing.Inside: puppet.Target = eye.position; puppet.Jaw = 0.6f; puppet.Tilt = 14; puppet.Lean = 12; return;
				case Doing.Show: puppet.Target = Screens.IsUp && Watch.Room == "stage" && slow > 0.55f ? watcher : (Vector3?)null; return;
			}
			switch (pose)
			{
				case "door": case "window":
					puppet.Target = eye.position; puppet.Tilt = 17 * (i % 2 == 0 ? 1 : -1); puppet.Lean = 13; puppet.Jaw = 0.3f + 0.2f * slow;
					Sounds.Loop("breath" + i, "breath", new Vector3(jeb.At.x, 0.6f, jeb.At.y), 0.55f);
					break;
				case "stare": puppet.Target = watcher; puppet.Jaw = 0.2f * slow; break;
				case "loom": puppet.Target = watcher; puppet.Lean = 20; puppet.Tilt = 20 * Mathf.Sign(slow - 0.5f); puppet.Jaw = 0.55f; break;
				case "corner": puppet.Target = watcher; puppet.Lean = 16; puppet.Jaw = 0.9f * slow; if (UnityEngine.Random.value < 0.03f) puppet.Shake = 12; break;
				case "cove": puppet.Target = watcher; puppet.Lean = 6 + 7 * jeb.Stage; puppet.Tilt = jeb.Stage * 9; puppet.Jaw = 0.3f * jeb.Stage; break;
				default: if (isInHall) puppet.Target = watcher; else puppet.Nod = 12; puppet.Tilt = 8; break;
			}
		}

		// right into your face
		void Pounce(Puppet puppet, Transform eye)
		{
			float t = ending.Time, near = Mathf.Lerp(0.95f, 0.36f, Mathf.SmoothStep(0, 1, t / 0.16f)) + 0.03f * Mathf.Sin(t * 61);
			Vector3 up = -Down, ahead = Vector3.ProjectOnPlane(eye.forward, up);
			ahead = ahead.sqrMagnitude < 0.01f ? eye.up : ahead.normalized;
			Vector3 face = eye.position + eye.forward * near + eye.right * (0.02f * Mathf.Sin(t * 47)) + eye.up * (0.02f * Mathf.Sin(t * 53));
			puppet.Root.rotation = Quaternion.LookRotation(-ahead, up) * Quaternion.Euler(0, 0, 7 * Mathf.Sin(t * 38));
			puppet.Root.position = face - puppet.Root.up * (0.53f * Puppet.Size) - puppet.Root.forward * (0.06f * Puppet.Size);
			puppet.Stiff = 0; puppet.Play("idle", 1, 0); puppet.IsSitting = false;
			puppet.EyeGlow = 1; puppet.Jaw = 0.75f + 0.25f * Mathf.Sin(t * 44); puppet.Shake = 7; puppet.Target = null;
			puppet.Reach[0] = eye.position - eye.right * 0.16f + eye.forward * 0.1f - eye.up * 0.05f; puppet.Reach[1] = eye.position + eye.right * 0.16f + eye.forward * 0.1f - eye.up * 0.05f;
		}

		float peekUntil, showUntil;
		int song;
		public void PeekIntoCove() { peekUntil = peekUntil > Time.time ? 0 : Time.time + 20; }

		// ---- light and noise
		readonly HashSet<string> darkened = new HashSet<string>();
		static readonly string[] mains = { "marquee", "juke", "vend", "neon", "foot", "beacon", "lantern", "heater", "till", "micro", "battery", "hood", "timeclock", "mission", "monitor2", "stage", "exit", "desklamp", "spot1", "spot2", "spot3", "radio", "monitor", "screen_lander", "screen_dodge", "screen_whack" };

		void Shine(float dt)
		{
			bool isNight = Night != null, isOut = IsPowerOut;
			Lights.Day = Mathf.MoveTowards(Lights.Day, isNight ? 0 : 1, dt * 1.5f);
			foreach (RoomLight light in Lights.All)
			{
				string name = light.Room.Name;
				light.Lamps = isOut ? 0 : 1; light.Accent = isOut ? 0 : 1;
				if (!isNight) { light.Flicker = 1; if (name == "west" || name == "east") light.Accent = dayLit[name == "west" ? 0 : 1] ? 2 : 0; continue; }
				if (name == "west" || name == "east")
				{
					int side = name == "west" ? 0 : 1;
					bool isLit = Night.IsLit[side] && !isOut;
					float buzz = Mathf.PerlinNoise(Time.time * 11, side * 9) > 0.27f ? 1 : 0.25f;
					light.Accent = isLit ? 1.05f * buzz : 0;
					Lights.Glow("door_" + name, isLit ? new Color(1, 0.97f, 0.85f) * (0.3f + 0.7f * buzz) : new Color(0.05f, 0.05f, 0.06f));
					if (isLit) Sounds.Loop("buzz" + side, "buzz", new Vector3(side == 0 ? -2 : 2, 1.1f, -4.15f), 0.5f);
				}
				// lamps that have seen better days
				if (name == "restrooms" || name == "arcade" || name == "generator") light.Flicker = Mathf.PerlinNoise(Time.time * 7, name.Length) > 0.24f ? 1 : 0.35f;
				if (name == "office") light.Flicker = Night.Usage > 4 && Mathf.PerlinNoise(Time.time * 14, 1) < 0.3f ? 0.6f : 1;
			}
			if (!isNight) { if (dayLit[0] || dayLit[1]) for (int side = 0; side < 2; ++side) if (dayLit[side]) Sounds.Loop("buzz" + side, "buzz", new Vector3(side == 0 ? -2 : 2, 1.1f, -4.15f), 0.5f); }
			for (int side = 0; side < 2; ++side)
			{
				string name = side == 0 ? "west" : "east";
				bool isShut = isNight ? Night.IsShut[side] : dayShut[side], isLit = isNight ? Night.IsLit[side] : dayLit[side], isJammed = isNight && Night.IsJammed[side];
				Lights.Glow("bdoor_" + name, isOut || isJammed ? new Color(0.15f, 0.12f, 0.12f) : isShut ? new Color(0.35f, 1, 0.4f) : Color.white);
				Lights.Glow("blight_" + name, isOut || isJammed ? new Color(0.15f, 0.15f, 0.15f) : isLit ? Color.white : new Color(0.45f, 0.45f, 0.42f));
				if (!isNight) Lights.Glow("door_" + name, isLit ? new Color(1, 0.97f, 0.85f) : new Color(0.1f, 0.1f, 0.11f));
				Thing door = shields[side] ?? (shields[side] = Things.First("shield", "side", name));
				if (door == null) continue;
				door.Speed = isShut ? 6 : 3;
				if (door.Want != (isShut ? 0 : 1)) Things.Open(door, isShut ? 0 : 1);
			}
			foreach (string glow in mains)
			{
				if (isOut && darkened.Add(glow)) Lights.Glow(glow, new Color(0.02f, 0.02f, 0.025f));
				else if (!isOut && darkened.Remove(glow)) Lights.Glow(glow, glow == "monitor" ? Color.white : Lights.UsualGlow(glow));
			}
			bool isShow = !isNight && showUntil > Time.time;
			if (!isOut)
			{
				float beat = Time.time * 2.6f;
				for (int i = 1; i <= 3; ++i) { Color usual = Lights.UsualGlow("spot" + i); Lights.Glow("spot" + i, isShow ? usual * (Mathf.Sin(beat * Mathf.PI + i * 2.1f) > 0 ? 1.2f : 0.2f) : isNight ? usual * 0.12f : usual * 0.8f); }
				if (isShow) { Lights["stage"].Accent = 1.6f + Mathf.Sin(beat * Mathf.PI * 2); Lights["dining"].Lamps = 0.55f; }
			}
			// what the place sounds like
			if (isNight && ending == null)
			{
				if (!isOut) Sounds.Loop("hum", "hum", null, 0.10f);
				Sounds.Loop("dark", "dark", null, isOut ? 0.6f : 0.35f);
				if (Screens.IsUp) Sounds.Loop("static", "static", null, Watch.Lost > 0 ? 0.35f : 0.05f);
				if (isOut && Night.DarkFor > Night.MusicFrom && Night.IsFaceThere) Sounds.Loop("musicbox", "musicbox", new Vector3(-1.9f, 0.6f, Floor.DoorZ), 1.6f);
				float fear = 0;
				foreach (Jeb jeb in Night.Jebs) { if (jeb.Doing == Doing.Inside) fear = 1; if (jeb.Doing == Doing.Chase) fear = Mathf.Max(fear, Mathf.Clamp01(1.3f - (jeb.At - Night.Player).magnitude / 4)); }
				if (fear > 0.05f) Sounds.Loop("heart", "heart", null, fear, 1 + 0.4f * fear);
				if (Time.time > creakAt) { creakAt = Time.time + UnityEngine.Random.Range(14f, 40f); Room room = Floor.Rooms[UnityEngine.Random.Range(0, Floor.Rooms.Count)]; Sounds.Play(new[] { "creak", "chain", "pan", "servo3", "barrel", "lid", "box" }[UnityEngine.Random.Range(0, 7)], new Vector3(room.Middle.x, 0.5f, room.Middle.y), 0.6f, UnityEngine.Random.Range(0.8f, 1)); }
			}
			else if (ending == null) Sounds.Loop("hum", "hum", null, 0.05f);
			if (record >= 0) Record();
			Lights.Tick(dt);
			panelLamp.intensity = Night != null && Night.IsDark ? 0 : Mathf.Lerp(1.2f, 2.2f, Lights.Day);
			transform.localScale = Vector3.one;
			if (shaken > 0) InternalCamera.Instance.transform.localPosition += UnityEngine.Random.insideUnitSphere * 0.012f * Mathf.Clamp01(shaken);
		}
		readonly Thing[] shields = new Thing[2];
		float creakAt;

		// ---- the jukebox plays what the player's own KSP has on record
		int record = -1;
		AudioSource player;
		void NextRecord(Vector3 there)
		{
			Sounds.Play("coin", there, 0.6f);
			List<AudioClip> all = Records();
			record = record + 1 >= all.Count ? -1 : record + 1;
			if (player != null) player.Stop();
			if (record < 0 || all.Count == 0) { record = -1; Say("Off", 1.5f); return; }
			if (player == null) { player = gameObject.AddComponent<AudioSource>(); player.spatialBlend = 0; player.loop = true; }
			player.clip = all[record]; player.Play();
			Say(all[record].name.Replace('_', ' '), 3);
		}

		static List<AudioClip> Records()
		{
			List<AudioClip> all = new List<AudioClip>();
			MusicLogic music = MusicLogic.fetch;
			if (music == null) return all;
			if (music.menuTheme != null) all.Add(music.menuTheme);
			foreach (List<AudioClip> list in new[] { music.constructionPlaylist, music.spacePlaylist }) if (list != null) foreach (AudioClip clip in list) if (clip != null && !all.Contains(clip)) all.Add(clip);
			return all;
		}

		void Record()
		{
			if (player == null) return;
			float far = (Eye - new Vector3(-1.08f, 0.4f, -0.2f)).magnitude;
			player.volume = IsPowerOut || Night != null || !wasInside ? 0 : Settings.Volume * GameSettings.MUSIC_VOLUME * Mathf.Clamp01(1.3f / (1 + far * far / 7));
			if (Night != null) { player.Stop(); record = -1; }
		}

		// ---- Gene calls every night
		static readonly string[][] calls =
		{
			new[] { "Hello, hello? This is Gene Kerman, flight director. Welcome to the night shift at Jeb's Family Diner!", "The show robots are left in free roam mode at night. If they hold still too long, their servos lock up. Perfectly nominal.", "They might mistake you for a Jeb without his suit on. They would try to, ah, put you in one. That's a one-way trip.", "Two doors, two lights, one set of cameras, one battery. Check the lights, close a door when you have to, and don't waste Electric Charge.", "Six hours. You'll be fine. Mission Control out." },
			new[] { "Night two, and still nominal! Bon Jeb likes the left door, Chica Jeb likes the right one.", "Look into Crash Cove from time to time. The Captain gets restless when nobody watches him. If the curtain is open and he's gone: left door, now.", "Low on charge? There's a crank in the generator room and a spare battery in the supply closet. You'd have to leave the office, though.", "Oh, and if they see you out there: don't walk. Run." },
			new[] { "You've made it further than most. Jebby himself gets going tonight. He only moves in the dark, and he laughs when he does.", "Right door. He doesn't move while you have him on camera. Wernher says that's impossible. Wernher also quit on Friday." },
			new[] { "Hey. If you hear this, chances are you've had a bad night four. I know I have.", "I put more struts on my door. They're banging on it now.", "If the poster in the west hall ever changes, put the camera up. Do NOT look at what's in the room with you. Do n" },
			new[] { ".beJ ma I .beJ ma I", "beJ lla era eW .ytrap eht ot emoC" },
			new[] { "Overtime. Mortimer approved double pay, which is still 120 funds. No, there's no life insurance. Good luck, Commander." }
		};

		float callIn = -1, callTime;
		string[] words;
		int line;
		GameObject gene;
		KerbalInstructor teacher;
		RenderTexture genePicture;

		void Phone(float dt)
		{
			if (Night == null || ending != null) { if (words != null) HangUp(); callIn = -1; Screens.Call(null, null, 0); return; }
			Vector3 there = new Vector3(0.68f, 0.35f, -3.4f);
			if (callIn >= 0)
			{
				callIn -= dt;
				if (callIn < 3) { Sounds.Loop("ring", "ring", there, 1.2f); Lights.Glow("phone", Time.time % 0.5f < 0.25f ? new Color(1, 0.15f, 0.1f) : new Color(0.2f, 0.02f, 0.02f)); }
				if (callIn < 0) PickUp(there);
				return;
			}
			if (words == null) return;
			if (IsPowerOut) { HangUp(); return; }
			callTime += dt;
			string now = words[line];
			int shown = Mathf.Min(now.Length, (int)(callTime * 26));
			if (callTime > now.Length / 26f + 2.6f) { callTime = 0; if (++line >= words.Length) { HangUp(); return; } if (teacher != null) Nod(); return; }
			bool isStrange = Night.Number == 5;
			Screens.Call(genePicture, now.Substring(0, shown), (isStrange ? 0.75f : 0.10f) + 0.08f * UnityEngine.Random.value);
		}

		void PickUp(Vector3 there)
		{
			callIn = -1;
			words = calls[Mathf.Clamp(Night.Number, 1, 6) - 1]; line = 0; callTime = 0;
			Sounds.Stop("ring"); Sounds.Play("pickup", there, 0.7f); Sounds.Play("gene" + Night.Number, null, 0.55f);
			Lights.Glow("phone", new Color(0.2f, 0.02f, 0.02f));
			if (gene != null) { gene.SetActive(true); return; }
			try
			{
				GameObject prefab = AssetBase.GetPrefab("Instructor_Gene");
				if (prefab == null) return;
				gene = Instantiate(prefab);
				gene.transform.position = new Vector3(0, -400, 0);
				teacher = gene.GetComponent<KerbalInstructor>();
				genePicture = new RenderTexture(192, 192, 24);
				genePicture.Create();
				teacher.SetupCamera(genePicture);
			}
			catch (Exception error) { Boot.Complain("calling Gene", error); }
		}

		void Nod()
		{
			try { teacher.PlayEmote(new[] { teacher.anim_true_nodA, teacher.anim_idle_wonder, teacher.anim_true_thumbUp, teacher.anim_false_disappointed }[(line + Night.Number) % 4]); }
			catch (Exception error) { Boot.Complain("Gene's face", error); teacher = null; }
		}

		void HangUp()
		{
			if (words == null) return;
			words = null;
			Screens.Call(null, null, 0);
			Sounds.Play("pickup", new Vector3(0.68f, 0.35f, -3.4f), 0.5f);
			if (gene != null) gene.SetActive(false);
		}

		// ---- playing at a machine
		readonly Dictionary<string, Machine> machines = new Dictionary<string, Machine>();
		Machine playing;

		void StartPlaying(Thing thing)
		{
			string game = thing.Get("game");
			Machine machine;
			if (IsPowerOut) return;
			if (!machines.TryGetValue(game, out machine))
			{
				Transform glass = thing.Part("screen");
				if (glass == null) return;
				MeshRenderer renderer = glass.GetComponent<MeshRenderer>();
				Vector3 there = Local(thing.Node.position);
				machines[game] = machine = new Machine(game, glass.GetComponent<MeshFilter>(), renderer.sharedMaterial, sound => Sounds.Play(sound, there, 0.7f));
			}
			playing = machine;
			Walker.IsFrozen = true;
			Things.Drop();
			InputLockManager.SetControlLock(ControlTypes.THROTTLE | ControlTypes.PITCH | ControlTypes.YAW | ControlTypes.ROLL | ControlTypes.STAGING | ControlTypes.GROUPS_ALL, locked);
			Say(game == "lander" ? "A and D turn, W or Space burns. Land on green." : game == "dodge" ? "W A S D to dodge" : "W A S D to aim, Space to hit", 5);
		}

		void StopPlaying() { if (playing == null) return; playing = null; Walker.IsFrozen = false; InputLockManager.RemoveControlLock(locked); }

		void Play(float dt)
		{
			foreach (Machine machine in machines.Values)
			{
				bool isMine = machine == playing;
				if (!isMine) continue;
				float ax = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0), ay = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0);
				machine.Tick(dt, ax, ay, Input.GetKey(KeyCode.Space));
			}
		}

		// ---- the inside at night costs no time warp: ending the night when somebody warps away would be unfair
		public string State { get { return !isReady ? "closed" : Night == null ? "day" : "night " + Night.Number + " " + Night.Clock(Night.Time) + " " + Night.Power.ToString("0") + "% " + string.Join(" ", Night.Jebs.Select(j => j.Who + ":" + j.Doing + "@" + j.Room).ToArray()); } }
	}

	// On the part: which night comes next, kept with the ship
	public class ModuleJebsDiner : PartModule
	{
		[KSPField(isPersistant = true, guiActive = true, guiActiveEditor = false, guiName = "Next night")]
		public int Night = 1;
		[KSPField(isPersistant = true, guiActive = true, guiActiveEditor = false, guiName = "Nights survived")]
		public int Nights = 0;

		public void Survived(int number) { ++Nights; Night = Mathf.Clamp(Mathf.Max(Night, number + 1), 1, FiveNightsAtJeb.Night.Overtime); }

		public override void OnStart(StartState state)
		{
			// the sign and the lamps at the door glow
			foreach (MeshRenderer renderer in part.GetComponentsInChildren<MeshRenderer>(true))
				foreach (Material material in renderer.materials)
					if (material.name.Contains("glow:porch")) material.SetColor("_Color", new Color(1, 0.9f, 0.65f));
		}

		[KSPEvent(guiActive = true, guiName = "Start again at night 1", guiActiveUnfocused = false)]
		public void StartAgain() { Night = 1; ScreenMessages.PostScreenMessage("Back to night 1", 3, ScreenMessageStyle.UPPER_CENTER); }

		[KSPEvent(guiActive = true, guiName = "Go inside")]
		public void GoInside()
		{
			if (part.protoModuleCrew.Count == 0) { ScreenMessages.PostScreenMessage("Nobody's in there. Walk in through the front door.", 4, ScreenMessageStyle.UPPER_CENTER); return; }
			Kerbal guard = part.protoModuleCrew[0].KerbalRef;
			if (guard != null) CameraManager.Instance.SetCameraIVA(guard, true);
		}

		public override string GetInfo() { return "Five nights. Two doors. One battery.\n\nWalk in through the front door, or launch with somebody aboard and press C. Getting up and walking around inside needs the mods FreeIva and ModuleManager."; }
	}
}
