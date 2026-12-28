#!/bin/bash
# make-sounds.sh out-folder : makes all sounds. Needs mono, espeak-ng (for Gene's voice) and ffmpeg. RUN can be a wrapper that starts the last two.
set -euo pipefail; here="$(cd "$(dirname "$0")" && pwd)"; out="$1"; RUN="${RUN:-}"; t=$(mktemp -d); trap 'rm -rf "$t"' EXIT; mkdir -p "$out"
say() { $RUN espeak-ng ${ESPEAK:-} -v es -s "$3" -p "$4" -w "$t/$1.wav" "$2"; }
say gene1 "hola, soy Gene Kerman, director de vuelo. bienvenido a tu primera noche en el restaurante de Jeb. los robots caminan de noche, es completamente normal. cierra las puertas si los ves, pero cuida la carga eléctrica. mucha suerte" 165 38
say gene2 "buenas noches, soy Gene otra vez. sigues vivo, excelente trabajo. el conejo camina por el pasillo izquierdo y la gallina por el derecho. mira también la cueva del capitán, no le gusta que nadie lo mire" 168 38
say gene3 "tercera noche, nadie había llegado tan lejos. esta noche se mueve Jebby. solo camina en la oscuridad y cuando se ríe está más cerca. en el cuarto del generador hay una manivela, pero hace mucho ruido" 172 40
say gene4 "escucha, si no contesto mañana, dile a Wernher que tenía razón. añadí más soportes a las puertas pero no aguantan. no mires el cartel dorado. están golpeando mi puerta" 180 44
say gene5 "yo soy Jeb. yo soy Jeb. yo soy Jeb. ven a la fiesta. todos somos Jeb" 120 20
say gene6 "tiempo extra. finanzas ofrece el doble. Mortimer dice que no hay seguro. buena suerte, comandante" 170 38
say jeb "soy yo, Jeb" 100 15
[ "$here/Synth.exe" -nt "$here/Synth.cs" ] || mcs -optimize+ -out:"$here/Synth.exe" "$here/Synth.cs"; mkdir "$t/w"; mono "$here/Synth.exe" "$t/w" "$t"
for f in "$t"/w/*.wav; do $RUN ffmpeg -hide_banner -loglevel error -y -i "$f" -c:a libvorbis -q:a 3 -ar 32000 "$out/$(basename "$f" .wav).ogg"; done; ls "$out"/*.ogg | wc -l; du -sh "$out"
