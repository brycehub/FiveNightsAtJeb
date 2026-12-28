using System;
using UnityEngine;

namespace FiveNightsAtJeb
{
	// Walking around is FreeIva's. Without it the night can still be played from the chair, so nothing outside of this file knows FreeIva.
	public static class Walker
	{
		static bool? has;
		public static bool HasFreeIva
		{
			get
			{
				if (!has.HasValue) { has = false; foreach (AssemblyLoader.LoadedAssembly mod in AssemblyLoader.loadedAssemblies) if (mod.name == "FreeIva") has = true; }
				return has.Value;
			}
		}

		public static bool IsFrozen; // while looking at the cameras or playing at a machine
		static bool isHooked;

		public static bool IsWalking { get { return HasFreeIva && Real.IsWalking; } }
		public static void Hook() { if (HasFreeIva && !isHooked) { isHooked = true; Real.Hook(); } }
		public static void PutAt(Vector3 position, Quaternion rotation) { if (IsWalking) Real.PutAt(position, rotation); }
		public static bool GoOutside(InternalModel cabin) { return HasFreeIva && Real.GoOutside(cabin); }
		public static void Sit() { if (IsWalking) Real.Sit(); }
		public static Collider Body { get { return IsWalking ? Real.Body : null; } }
		// FreeIva's box with the walking keys lies right on top of the camera map
		public static void Help(bool isShown) { if (HasFreeIva) Real.Help(isShown); }

		static class Real
		{
			static FreeIva.KerbalIvaAddon Me { get { return FreeIva.KerbalIvaAddon.Instance; } }
			public static bool IsWalking { get { return Me != null && !Me.buckled && Me.KerbalIva != null; } }
			public static Collider Body { get { return Me.KerbalIva.KerbalCollider; } }

			public static void Hook()
			{
				FreeIva.KerbalIvaAddon.GetInput += delegate(ref FreeIva.KerbalIvaAddon.IVAInput input) { if (IsFrozen) input = new FreeIva.KerbalIvaAddon.IVAInput(); };
			}

			public static void PutAt(Vector3 position, Quaternion rotation)
			{
				FreeIva.KerbalIvaController body = Me.KerbalIva;
				body.transform.position = position;
				body.KerbalRigidbody.position = position;
				body.KerbalRigidbody.velocity = Vector3.zero;
				body.SetCameraOrientation(rotation);
			}

			public static void Sit() { Me.ReturnToSeat(); }

			static System.Reflection.FieldInfo help;
			static bool isLookedFor, isHidden;
			public static void Help(bool isShown)
			{
				if (!isLookedFor) { isLookedFor = true; Type box = typeof(FreeIva.KerbalIvaAddon).Assembly.GetType("FreeIva.GuiTutorial"); help = box == null ? null : box.GetField("Active", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic); }
				if (help == null || help.FieldType != typeof(bool)) return;
				if (!isShown && (bool)help.GetValue(null)) { help.SetValue(null, false); isHidden = true; }
				if (isShown && isHidden) { isHidden = false; help.SetValue(null, IsWalking); }
			}

			public static bool GoOutside(InternalModel cabin)
			{
				FreeIva.InternalModuleFreeIva inside = FreeIva.InternalModuleFreeIva.GetForModel(cabin);
				if (inside == null || !IsWalking) return false;
				foreach (FreeIva.FreeIvaHatch hatch in inside.Hatches) if (hatch.CanEVA) { hatch.GoEVA(); return true; }
				return false;
			}
		}
	}
}
