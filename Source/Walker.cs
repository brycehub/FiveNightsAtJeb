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

		// FreeBuildIVA's builder is open
		static System.Reflection.FieldInfo builder;
		static bool isBuilderKnown;
		public static bool IsBuilding
		{
			get
			{
				if (!isBuilderKnown)
				{
					isBuilderKnown = true;
					foreach (AssemblyLoader.LoadedAssembly mod in AssemblyLoader.loadedAssemblies)
					{
						if (mod.name != "FreeBuildIVA") continue;
						Type session = mod.assembly.GetType("FreeBuildIVA.Builder.Session") ?? mod.assembly.GetType("FreeBuildIVA.Session");
						builder = session == null ? null : session.GetField("Current", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
					}
				}
				return builder != null && builder.GetValue(null) as UnityEngine.Object != null;
			}
		}

		public static bool IsFrozen; // while looking at the cameras or playing at a machine
		public static bool MayGetUp, IsGettingUp; // but getting up from the chair puts the cameras away
		static bool isHooked;

		// Mono wants to know everything a method mentions before it runs it. So nothing here may mention Real without being kept apart like this, or the mod wouldn't start without FreeIva.
		const System.Runtime.CompilerServices.MethodImplOptions Apart = System.Runtime.CompilerServices.MethodImplOptions.NoInlining;
		[System.Runtime.CompilerServices.MethodImpl(Apart)] static bool RealIsWalking() { return Real.IsWalking; }
		[System.Runtime.CompilerServices.MethodImpl(Apart)] static void RealHook() { Hooked.Hook(); }
		[System.Runtime.CompilerServices.MethodImpl(Apart)] static void RealPutAt(Vector3 position, Quaternion rotation) { Real.PutAt(position, rotation); }
		[System.Runtime.CompilerServices.MethodImpl(Apart)] static bool RealGoOutside(InternalModel cabin) { return Real.GoOutside(cabin); }
		[System.Runtime.CompilerServices.MethodImpl(Apart)] static void RealSit() { Real.Sit(); }
		[System.Runtime.CompilerServices.MethodImpl(Apart)] static Collider RealBody() { return Real.Body; }
		[System.Runtime.CompilerServices.MethodImpl(Apart)] static void RealHelp(bool isShown) { Real.Help(isShown); }

		public static bool IsWalking { get { return HasFreeIva && RealIsWalking(); } }
		public static void Hook() { if (HasFreeIva && !isHooked) { isHooked = true; RealHook(); } }
		public static void PutAt(Vector3 position, Quaternion rotation) { if (IsWalking) RealPutAt(position, rotation); }
		public static bool GoOutside(InternalModel cabin) { return HasFreeIva && RealGoOutside(cabin); }
		public static void Sit() { if (IsWalking) RealSit(); }
		public static Collider Body { get { return IsWalking ? RealBody() : null; } }
		// FreeIva's box with the walking keys lies right on top of the camera map
		public static void Help(bool isShown) { if (HasFreeIva) RealHelp(isShown); }

		static class Hooked // the compiler keeps a field of a FreeIva type in here
		{
			public static void Hook()
			{
				FreeIva.KerbalIvaAddon.GetInput += delegate(ref FreeIva.KerbalIvaAddon.IVAInput input) { if (!IsFrozen) return; bool isUp = MayGetUp && input.Unbuckle; input = new FreeIva.KerbalIvaAddon.IVAInput(); if (isUp) input.Unbuckle = IsGettingUp = true; };
			}
		}

		static class Real
		{
			static FreeIva.KerbalIvaAddon Me { get { return FreeIva.KerbalIvaAddon.Instance; } }
			public static bool IsWalking { get { return Me != null && !Me.buckled && Me.KerbalIva != null; } }
			public static Collider Body { get { return Me.KerbalIva.KerbalCollider; } }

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
