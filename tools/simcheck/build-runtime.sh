#!/usr/bin/env bash
# Unity 에디터 없이 Runtime·Editor 코드를 Unity 관리 DLL을 참조해 csc로 "컴파일 검사"만 한다 (실행은 안 함).
# MCP로 에디터에 붙을 수 없을 때 쓰는 대안. 에디터 컴파일이 최종 기준이다. (u0.13.0: uGUI·TMP·Tilemap 참조 추가)
# 사용: bash tools/simcheck/build-runtime.sh
set -e
ROOT="$(cd "$(dirname "$0")/../.." && pwd -W)"
UNITY_EXE="$(node -e "console.log(require('$ROOT/tools/unity-path.json').editor)" 2>/dev/null || echo "C:/Program Files/Unity/Hub/Editor/6000.6.12f1/Editor/Unity.exe")"
DATA="$(dirname "$UNITY_EXE")/Data"
D="$DATA/DotNetSdk"
SA="$ROOT/Library/ScriptAssemblies"
NJ="$(ls -d "$ROOT"/Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime/Newtonsoft.Json.dll | head -1)"
OUT="$ROOT/tools/simcheck/out"; mkdir -p "$OUT"
common() {
  echo "-nologo -noconfig -nostdlib+ -target:library -langversion:9 -nullable:disable -nowarn:CS0162,CS0168,CS0219,CS0414,CS0649,CS0169,CS8632,CS0067,CS1701"
  echo "-r:\"$DATA/NetStandard/ref/2.1.0/netstandard.dll\""
  for f in "$DATA"/Managed/UnityEngine/UnityEngine*.dll; do echo "-r:\"$f\""; done
  echo "-r:\"$NJ\""
  for n in Unity.InputSystem Unity.RenderPipelines.Universal.Runtime Unity.RenderPipelines.Universal.2D.Runtime Unity.RenderPipelines.Core.Runtime Unity.2D.Tilemap.Extras UnityEngine.UI Unity.TextMeshPro Unity.InputSystem.ForUI; do
    [ -f "$SA/$n.dll" ] && echo "-r:\"$SA/$n.dll\""
  done
}
{
  common
  echo "-out:\"$OUT/GameRuntime.dll\""
  find "$ROOT/Assets/_Project/Scripts/Core" "$ROOT/Assets/_Project/Scripts/Sim" "$ROOT/Assets/_Project/Scripts/Art" "$ROOT/Assets/_Project/Scripts/Runtime" -name "*.cs" | sed 's/.*/"&"/'
} > "$OUT/runtime.rsp"
"$D/dotnet.exe" "$D/sdk/8.0.318/Roslyn/bincore/csc.dll" "@$OUT/runtime.rsp"
echo "runtime ok (빌드와 같은 조건: UNITY_EDITOR 없음)"
# 에디터 코드는 UNITY_EDITOR가 켜진 Runtime을 본다 (ViewBase.AutoBind 등)
{
  common
  echo "-define:UNITY_EDITOR"
  echo "-out:\"$OUT/GameRuntimeEd.dll\""
  for f in "$DATA"/Managed/UnityEngine/UnityEditor*.dll; do echo "-r:\"$f\""; done
  find "$ROOT/Assets/_Project/Scripts/Core" "$ROOT/Assets/_Project/Scripts/Sim" "$ROOT/Assets/_Project/Scripts/Art" "$ROOT/Assets/_Project/Scripts/Runtime" -name "*.cs" | sed 's/.*/"&"/'
} > "$OUT/runtime-ed.rsp"
"$D/dotnet.exe" "$D/sdk/8.0.318/Roslyn/bincore/csc.dll" "@$OUT/runtime-ed.rsp"
{
  common
  echo "-out:\"$OUT/GameEditor.dll\""
  echo "-define:UNITY_EDITOR"
  echo "-r:\"$OUT/GameRuntimeEd.dll\""
  for f in "$DATA"/Managed/UnityEngine/UnityEditor*.dll; do echo "-r:\"$f\""; done
  for f in "$DATA"/NetStandard/compat/2.1.0/shims/netfx/*.dll; do echo "-r:\"$f\""; done
  for n in Unity.2D.Sprite.Editor Unity.RenderPipelines.Universal.Editor Unity.RenderPipelines.Core.Editor Unity.2D.Tilemap.Editor UnityEditor.UI Unity.TextMeshPro.Editor; do [ -f "$SA/$n.dll" ] && echo "-r:\"$SA/$n.dll\""; done
  find "$ROOT/Assets/_Project/Scripts/Editor" -name "*.cs" | sed 's/.*/"&"/'
} > "$OUT/editor.rsp"
"$D/dotnet.exe" "$D/sdk/8.0.318/Roslyn/bincore/csc.dll" "@$OUT/editor.rsp"
echo "editor ok"
