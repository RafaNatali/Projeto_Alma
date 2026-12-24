#!/bin/bash
# uso: r.sh script.py Nome1 Nome2...   (modela, exporta, confere e renderiza)
B="/c/Program Files/Blender Foundation/Blender 4.4/blender.exe"; D="$(cd "$(dirname "$0")" && pwd -W)"
S="${SAIDA_RENDER:-$D/../../Temp/renders}"; s=$1; shift
"$B" -b --factory-startup -P "$D/$s" 2>&1 | grep -vE "^(Blender|FBX|Info|$)|quit|export (start|fin)" 
"$B" -b --factory-startup -P "$D/renderizar.py" -- "$S" "$@" 2>&1 | grep -E "^(==|  )|Error|error|File"
