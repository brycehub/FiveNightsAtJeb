#!/bin/bash
# Builds the mod.
#
#   KSP="/path/to/Kerbal Space Program" ./build.sh
#
# Needs Mono's C# compiler (mcs), and a KSP 1.12 with FreeIva installed to build against.
# The finished mod ends up in build/GameData/FiveNightsAtJeb. The models, pictures and sounds in GameData were made with Tools/make-all.sh.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")"

: "${KSP:?Say where KSP is, for example: KSP=\"\$HOME/.local/share/Steam/steamapps/common/Kerbal Space Program\" ./build.sh}"
command -v mcs >/dev/null || { echo "No C# compiler found. Install Mono first (the package is usually called mono-mcs or mono-devel)." >&2; exit 1; }
managed="$KSP/KSP_x64_Data/Managed"
[ -d "$managed" ] || managed="$KSP/KSP_Data/Managed" # Linux version
for needed in "$managed/Assembly-CSharp.dll" "$KSP/GameData/FreeIva/Plugins/FreeIva.dll"; do
	[ -f "$needed" ] || { echo "Not found: $needed" >&2; exit 1; }
done

refs=("-r:$KSP/GameData/FreeIva/Plugins/FreeIva.dll")
for dll in mscorlib System System.Core Assembly-CSharp Assembly-CSharp-firstpass UnityEngine UnityEngine.CoreModule UnityEngine.AnimationModule UnityEngine.AudioModule \
	UnityEngine.PhysicsModule UnityEngine.ParticleSystemModule UnityEngine.UI UnityEngine.UIModule UnityEngine.IMGUIModule UnityEngine.InputLegacyModule UnityEngine.TextRenderingModule; do
	refs+=("-r:$managed/$dll.dll")
done

version="$(sed -n 's/.*const string Version = "\([^"]*\)".*/\1/p' Source/Boot.cs)"
name="${NAME:-FiveNightsAtJeb}" # another name lets a test swap it into a running game
out="${OUT:-build/GameData/FiveNightsAtJeb}"
[ -n "${OUT:-}" ] || rm -rf build
mkdir -p "$out/Plugins"
mcs -target:library -optimize+ -warn:4 -nowarn:0649,0414,0169 -nostdlib -noconfig "${refs[@]}" -out:"$out/Plugins/$name.dll" Source/*.cs
[ -n "${OUT:-}" ] || { cp -r GameData/FiveNightsAtJeb/. "$out/"; for file in README.md LICENSE; do [ -f "$file" ] && cp "$file" "$out/"; done; }
echo "Built FiveNightsAtJeb $version in $out"
