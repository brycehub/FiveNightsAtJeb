using System;
using UnityEngine;

[assembly: KSPAssembly("FiveNightsAtJeb", 0, 1, 1)]

namespace FiveNightsAtJeb
{
	[KSPAddon(KSPAddon.Startup.MainMenu, true)]
	public class Boot : MonoBehaviour
	{
		public const string Version = "0.1.1", Folder = "FiveNightsAtJeb/";

		void Start()
		{
			Settings.Load();
			Log(Version + " ready");
		}

		public static void Log(string text) { Debug.Log("[FiveNightsAtJeb] " + text); }

		// Something going wrong in one spot shouldn't stop the night, and shouldn't fill the log either
		static int complaints;
		public static void Complain(string where, Exception error) { if (++complaints <= 20) Debug.LogError("[FiveNightsAtJeb] " + where + ": " + error); }
	}

	public static class Settings
	{
		public static float SecondsPerHour = 60, Drain = 1, Difficulty = 1, Volume = 1, CameraRate = 20;
		public static bool Flashes = true, Pay = true, OtherLights = false;
		public static KeyCode CameraKey = KeyCode.Q, UseKey = KeyCode.E, LampKey = KeyCode.L;

		public static void Load()
		{
			ConfigNode file = ConfigNode.Load(KSPUtil.ApplicationRootPath + "GameData/" + Boot.Folder + "Settings.cfg");
			ConfigNode node = file == null ? null : file.GetNode("FiveNightsAtJeb");
			if (node == null) return;
			node.TryGetValue("secondsPerHour", ref SecondsPerHour);
			node.TryGetValue("electricChargeUse", ref Drain);
			node.TryGetValue("difficulty", ref Difficulty);
			node.TryGetValue("volume", ref Volume);
			node.TryGetValue("cameraPicturesPerSecond", ref CameraRate);
			node.TryGetValue("flashes", ref Flashes);
			node.TryGetValue("pay", ref Pay);
			node.TryGetValue("otherLights", ref OtherLights);
			node.TryGetEnum("cameraKey", ref CameraKey, KeyCode.Q);
			node.TryGetEnum("useKey", ref UseKey, KeyCode.E);
			node.TryGetEnum("lampKey", ref LampKey, KeyCode.L);
			Night.SecondsPerHour = Mathf.Clamp(SecondsPerHour, 5, 3600);
			Night.Drain = Mathf.Clamp(Drain, 0, 10);
			Night.Difficulty = Mathf.Clamp(Difficulty, 0, 5);
			CameraRate = Mathf.Clamp(CameraRate, 2, 60);
		}
	}
}
