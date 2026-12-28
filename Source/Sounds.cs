using System.Collections.Generic;
using UnityEngine;

namespace FiveNightsAtJeb
{
	// The game listens at the outside camera, so in here it's worked out by hand what comes from where and through how many walls
	public class Sounds
	{
		class Voice { public AudioSource Source; public AudioLowPassFilter Wall; public Vector3? At; public float Volume; public string Loop; public float Wanted, Asked; public bool IsLoud; }

		readonly GameObject holder;
		readonly List<Voice> voices = new List<Voice>();
		readonly Floor floor;
		static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
		Vector3 ear, right;
		public string Speaker; // the room that's heard through the cameras
		public bool IsMuted;

		public Sounds(Floor floor) { this.floor = floor; holder = new GameObject("FiveNightsAtJeb sounds"); }

		public static AudioClip Clip(string name)
		{
			AudioClip clip;
			if (clips.TryGetValue(name, out clip) && clip != null) return clip;
			clip = GameDatabase.Instance.GetAudioClip(Boot.Folder + "Sounds/" + name);
			if (clip == null) Boot.Log("no sound called " + name);
			return clips[name] = clip;
		}

		Voice Free()
		{
			foreach (Voice voice in voices) if (voice.Loop == null && !voice.Source.isPlaying) return voice;
			if (voices.Count >= 40) return null;
			GameObject spot = new GameObject("voice");
			spot.transform.SetParent(holder.transform, false);
			Voice made = new Voice { Source = spot.AddComponent<AudioSource>(), Wall = spot.AddComponent<AudioLowPassFilter>() };
			made.Source.playOnAwake = false; made.Source.spatialBlend = 0; made.Source.dopplerLevel = 0; made.Source.ignoreListenerVolume = false;
			voices.Add(made);
			return made;
		}

		// at: where in the building, or nowhere for what's inside your own head
		public void Play(string name, Vector3? at = null, float volume = 1, float pitch = 1)
		{
			if (IsMuted || holder == null) return;
			if (name == "servo") name += Random.Range(1, 4);
			AudioClip clip = Clip(name);
			Voice voice = clip == null ? null : Free();
			if (voice == null) return;
			voice.At = at; voice.Volume = volume; voice.Wanted = 1;
			voice.Source.clip = clip; voice.Source.loop = false; voice.Source.pitch = pitch; voice.Source.time = 0;
			Place(voice);
			voice.Source.Play();
		}

		// Ask again every frame; it fades away once nobody asks any more
		public void Loop(string key, string name, Vector3? at, float volume, float pitch = 1)
		{
			if (holder == null) return;
			Voice voice = null;
			foreach (Voice other in voices) if (other.Loop == key) voice = other;
			AudioClip clip = Clip(name);
			if (clip == null) return;
			if (voice == null)
			{
				if (IsMuted || volume <= 0) return;
				voice = Free();
				if (voice == null) return;
				voice.Loop = key; voice.Wanted = 0; voice.Source.clip = null;
			}
			voice.At = at; voice.Volume = volume; voice.Asked = Time.unscaledTime;
			voice.Source.pitch = pitch;
			if (voice.Source.clip == clip) return;
			voice.Source.clip = clip; voice.Source.loop = true;
			Place(voice);
			voice.Source.Play();
		}

		public void Stop(string key) { if (holder == null) return; foreach (Voice voice in voices) if (voice.Loop == key) { voice.Source.Stop(); voice.Loop = null; } }

		void Place(Voice voice)
		{
			float volume = voice.Volume * voice.Wanted * Settings.Volume * GameSettings.SHIP_VOLUME, pan = 0, cut = 22000;
			if (voice.At.HasValue)
			{
				Vector3 way = voice.At.Value - ear;
				float far = way.magnitude;
				Vector2 here = new Vector2(ear.x, ear.z), there = new Vector2(voice.At.Value.x, voice.At.Value.z);
				bool isClear = far < 0.5f || floor.Sees(here, there);
				float heard = 1 / (1 + far * far / (isClear ? 4 : 2.2f)) * (isClear ? 1 : 0.6f);
				if (Speaker != null) { Room room = floor.RoomAt(there); if (room != null && room.Name == Speaker) { heard = Mathf.Max(heard, 0.4f); isClear = true; } }
				volume *= heard;
				pan = far < 0.05f ? 0 : Mathf.Clamp(Vector3.Dot(way / far, right), -1, 1) * 0.75f * Mathf.Clamp01(far * 1.5f);
				if (!isClear) cut = Mathf.Lerp(1500, 600, far / 9);
			}
			voice.Source.volume = Mathf.Clamp01(volume);
			voice.Source.panStereo = pan;
			voice.Wall.cutoffFrequency = Mathf.Lerp(voice.Wall.cutoffFrequency, cut, voice.Source.isPlaying ? 0.25f : 1);
		}

		public void Tick(Vector3 ear, Vector3 right, float dt)
		{
			if (holder == null) return;
			this.ear = ear; this.right = right;
			foreach (Voice voice in voices)
			{
				if (voice.Loop != null)
				{
					bool isAsked = Time.unscaledTime - voice.Asked < 0.25f && !IsMuted;
					voice.Wanted = Mathf.MoveTowards(voice.Wanted, isAsked ? 1 : 0, dt * 4);
					if (!isAsked && voice.Wanted <= 0) { voice.Source.Stop(); voice.Loop = null; continue; }
				}
				else if (!voice.Source.isPlaying) continue;
				Place(voice);
			}
		}

		public void Quiet() { if (holder == null) return; foreach (Voice voice in voices) { voice.Source.Stop(); voice.Loop = null; } }
		public void Destroy() { if (holder != null) Object.Destroy(holder); }
	}
}
