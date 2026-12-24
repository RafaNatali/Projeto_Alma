#!/bin/bash
# Refaz o pátio S01: módulos (FBX e .blend), layout.json e renders de conferência.
# uso: refazer.sh PASTA_DOS_RENDERS      (as texturas têm script próprio: texturas.py)
export PYTHONDONTWRITEBYTECODE=1
B="/c/Program Files/Blender Foundation/Blender 5.0"; D="$(cd "$(dirname "$0")" && pwd -W)"; A="$D/../../../Assets/TesteFPS"
"$B/blender.exe" -b --factory-startup -P "$D/modulos.py" 2>&1 | grep -E "^##|Error"
"$B/5.0/python/bin/python.exe" -I "$D/layout.py" "$A/Modelos/Patio" || exit 1
"$B/blender.exe" -b --factory-startup -P "$D/render_patio.py" -- "$A/Modelos/Patio" "$A/Texturas/Patio" "$1" 2>&1 | grep -E "^@@|AVISO|Error"
