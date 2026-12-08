#!/usr/bin/env bash
# 에디터 없이 uGUI(UnityEngine.UI)·TextMeshPro 런타임을 Unity 내장 패키지 소스에서 csc로 컴파일해
# build-runtime.sh 의 참조 DLL로 쓴다 (com.unity.ugui 를 에디터가 아직 받지 않았을 때의 컴파일 검사용).
# 사용: bash tools/simcheck/build-ugui.sh   → tools/simcheck/out/ugui/{Unity.InternalAPIEngineBridge.004,UnityEngine.UI,Unity.TextMeshPro}.dll
set -e
ROOT="$(cd "$(dirname "$0")/../.." && pwd -W)"
UNITY_EXE="$(node -e "console.log(require('$ROOT/tools/unity-path.json').editor)" 2>/dev/null || echo "C:/Program Files/Unity/Hub/Editor/6000.6.12f1/Editor/Unity.exe")"
DATA="$(dirname "$UNITY_EXE")/Data"
D="$DATA/DotNetSdk"
PKG="$DATA/Resources/PackageManager/BuiltInPackages/com.unity.ugui"
OUT="$ROOT/tools/simcheck/out/ugui"; mkdir -p "$OUT"
DEFS="$(grep -E '^-define:' "$ROOT/Library/Bee/artifacts/1900b0aE.dag/Game.Runtime.rsp" | grep -v UNITY_EDITOR | tr '\n' ' ')"
common() {
  echo "-nologo -noconfig -nostdlib+ -target:library -langversion:9 -nullable:disable -unsafe -nowarn:CS0162,CS0168,CS0219,CS0414,CS0649,CS0169,CS8632,CS0067,CS1701,CS0618,CS0612,CS0108,CS0114,CS0109,CS0105,CS0436"
  echo "$DEFS -define:PACKAGE_PHYSICS -define:PACKAGE_PHYSICS2D -define:PACKAGE_TILEMAP -define:PACKAGE_ANIMATION -define:PACKAGE_UITOOLKIT"
  echo "-r:\"$DATA/NetStandard/ref/2.1.0/netstandard.dll\""
  for f in "$DATA"/Managed/UnityEngine/UnityEngine*.dll; do echo "-r:\"$f\""; done
  echo "-r:\"$DATA/Managed/UnityEngine/Unity.Scripting.dll\""
}
build() { # name srcdir extra-refs...
  local name="$1" src="$2"; shift 2
  { common; echo "-out:\"$OUT/$name.dll\""; for r in "$@"; do echo "-r:\"$OUT/$r.dll\""; done
    find "$src" -name "*.cs" | sed 's/.*/"&"/'; } > "$OUT/$name.rsp"
  "$D/dotnet.exe" "$D/sdk/8.0.318/Roslyn/bincore/csc.dll" "@$OUT/$name.rsp" | grep -E "error" | head -20 || true
  [ -f "$OUT/$name.dll" ] && echo "$name ok"
}
build Unity.InternalAPIEngineBridge.004 "$PKG/Runtime/InternalBridge"
build UnityEngine.UI "$PKG/Runtime/UGUI" Unity.InternalAPIEngineBridge.004
build Unity.TextMeshPro "$PKG/Runtime/TMP" UnityEngine.UI Unity.InternalAPIEngineBridge.004
