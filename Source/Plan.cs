using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace FiveNightsAtJeb
{
	public class Eye // a security camera
	{
		public string Id, Label, Room;
		public Vector3 At, Look;
		public float Swing;
	}

	// What the building is made of, as written down when it was modelled: Data/building.txt and the light in Data/*.bin
	public class Plan
	{
		static Plan instance;
		public static Plan Get { get { return instance ?? (instance = new Plan()); } }

		public readonly List<ConfigNode> Things = new List<ConfigNode>();
		public readonly List<Eye> Eyes = new List<Eye>();
		public readonly List<Vector3> Seats = new List<Vector3>();
		public float Range = 2.5f;
		int size = 2048;
		ConfigNode file;

		static string Folder { get { return KSPUtil.ApplicationRootPath + "GameData/" + Boot.Folder + "Data/"; } }

		public static float[] Numbers(string text)
		{
			string[] words = text.Split(',');
			float[] numbers = new float[words.Length];
			for (int i = 0; i < words.Length; ++i) numbers[i] = float.Parse(words[i], NumberStyles.Float, CultureInfo.InvariantCulture);
			return numbers;
		}
		public static Vector3 Point(string text) { float[] n = Numbers(text); return new Vector3(n[0], n[1], n[2]); }
		static Color Colour(string text) { float[] n = Numbers(text); return new Color(n[0], n[1], n[2]); }

		Plan()
		{
			file = ConfigNode.Load(Folder + "building.txt");
			if (file == null) throw new Exception("Data/building.txt is missing");
			foreach (ConfigNode node in file.GetNodes("THING")) Things.Add(node);
			foreach (ConfigNode node in file.GetNodes("CAMERA")) Eyes.Add(new Eye { Id = node.GetValue("id"), Label = node.GetValue("label"), Room = node.GetValue("room"), At = Point(node.GetValue("at")), Look = Point(node.GetValue("look")), Swing = Numbers(node.GetValue("swing"))[0] });
			foreach (string seat in file.GetNode("SEATS").GetValues("seat")) Seats.Add(Point(seat));
			Range = Numbers(file.GetNode("LIGHT").GetValue("range"))[0];
			size = (int)Numbers(file.GetNode("LIGHT").GetValue("size"))[0];
			ReadAir();
		}

		public Floor NewFloor()
		{
			Floor floor = new Floor();
			foreach (ConfigNode node in file.GetNodes("ROOM"))
			{
				float[] box = Numbers(node.GetValue("box"));
				floor.Rooms.Add(new Room { Name = node.GetValue("name"), Label = node.GetValue("label"), X0 = box[0], X1 = box[1], Z0 = box[2], Z1 = box[3], High = Numbers(node.GetValue("high"))[0], Floor = Numbers(node.GetValue("floor"))[0],
					Day = Colour(node.GetValue("day")), Night = Colour(node.GetValue("night")), Accent = Colour(node.GetValue("accent")) });
			}
			foreach (ConfigNode node in file.GetNodes("STAND"))
			{
				float[] at = Numbers(node.GetValue("at"));
				Stand stand = new Stand { Room = node.GetValue("room"), For = node.GetValue("for"), Pose = node.GetValue("pose"), At = new Vector2(at[0], at[1]), Yaw = Numbers(node.GetValue("yaw"))[0] + 180 }; // furniture looks the other way than people
				if (stand.Pose == "stare" || stand.Pose == "loom" || stand.Pose == "corner")
					foreach (Eye eye in Eyes) if (eye.Room == stand.Room && (stand.Pose != "corner" || eye.Id.EndsWith("B"))) { stand.Yaw = Mathf.Atan2(eye.At.x - at[0], eye.At.z - at[1]) * Mathf.Rad2Deg; if (stand.Pose != "corner") break; } // straight into the camera
				floor.Stands.Add(stand);
			}
			foreach (ConfigNode node in file.GetNodes("OPENING"))
			{
				float[] at = Numbers(node.GetValue("at"));
				floor.Gaps.Add(new Floor.Gap { At = new Vector2(at[0], at[1]), AlongX = bool.Parse(node.GetValue("alongX")), Wide = Numbers(node.GetValue("wide"))[0], IsWindow = bool.Parse(node.GetValue("window")) });
			}
			ConfigNode map = file.GetNode("FLOOR");
			floor.Step = Numbers(map.GetValue("step"))[0];
			floor.Wide = (int)Numbers(map.GetValue("wide"))[0];
			floor.Deep = (int)Numbers(map.GetValue("deep"))[0];
			float[] corner = Numbers(map.GetValue("corner"));
			floor.Corner = new Vector2(corner[0], corner[1]);
			floor.Rows = map.GetValues("row");
			return floor;
		}

		Texture2D light;

		// Two shades of light per spot: the lamps, and what glows at night
		public Texture2D Light
		{
			get
			{
				if (light != null) return light;
				byte[] bytes = new byte[size * size * 2];
				using (FileStream stream = File.OpenRead(Folder + "light.bin"))
				using (GZipStream unpacked = new GZipStream(stream, CompressionMode.Decompress))
					for (int at = 0, got; at < bytes.Length && (got = unpacked.Read(bytes, at, bytes.Length - at)) > 0;) at += got;
				if (SystemInfo.SupportsTextureFormat(TextureFormat.RG16))
				{
					light = new Texture2D(size, size, TextureFormat.RG16, true, true);
					light.SetPixelData(bytes, 0);
				}
				else
				{
					Color32[] pixels = new Color32[size * size];
					for (int i = 0; i < pixels.Length; ++i) pixels[i] = new Color32(bytes[2 * i], bytes[2 * i + 1], 0, 255);
					light = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
					light.SetPixels32(pixels);
				}
				light.name = "FiveNightsAtJeb light";
				light.wrapMode = TextureWrapMode.Clamp;
				light.filterMode = FilterMode.Trilinear;
				light.anisoLevel = 4;
				light.Apply(true, true);
				return light;
			}
		}

		// ---- the light in the open, for bodies and loose things: strength and direction, per shade
		int nx, nz, nh;
		float step, west, south;
		float[] heights, air;

		void ReadAir()
		{
			using (BinaryReader reader = new BinaryReader(File.OpenRead(Folder + "air.bin")))
			{
				nx = reader.ReadInt32(); nz = reader.ReadInt32(); nh = reader.ReadInt32();
				step = reader.ReadSingle(); west = reader.ReadSingle(); south = reader.ReadSingle();
				heights = new float[nh];
				for (int i = 0; i < nh; ++i) heights[i] = reader.ReadSingle();
				air = new float[nx * nz * nh * 8];
				for (int i = 0; i < air.Length; ++i) air[i] = reader.ReadSingle();
			}
		}

		readonly float[] mixed = new float[8];

		// eight numbers for a spot in the building; the same array every time
		public float[] Air(Vector3 at)
		{
			float x = Mathf.Clamp((at.x - west) / step, 0, nx - 1.001f), z = Mathf.Clamp((at.z - south) / step, 0, nz - 1.001f), h = Mathf.Clamp01((at.y - heights[0]) / (heights[1] - heights[0]));
			int i = (int)x, j = (int)z;
			float fx = x - i, fz = z - j;
			for (int k = 0; k < 8; ++k) mixed[k] = 0;
			for (int c = 0; c < 8; ++c)
			{
				float part = ((c & 1) == 0 ? 1 - fx : fx) * ((c & 2) == 0 ? 1 - fz : fz) * ((c & 4) == 0 ? 1 - h : h);
				if (part <= 0) continue;
				int from = (((j + (c >> 1 & 1)) * nx + i + (c & 1)) * nh + (c >> 2)) * 8;
				for (int k = 0; k < 8; ++k) mixed[k] += air[from + k] * part;
			}
			return mixed;
		}
	}
}
