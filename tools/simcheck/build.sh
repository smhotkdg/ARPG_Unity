#!/usr/bin/env bash
# Unity 없이 Core + Sim (+ 헤드리스 러너)을 Unity 내장 .NET SDK로 컴파일한다. 빠른 반복·봇 실행용.
# 사용: bash tools/simcheck/build.sh [추가 .cs ...]   → tools/simcheck/out/simcheck.dll
set -e
ROOT="$(cd "$(dirname "$0")/../.." && pwd -W)"
UNITY_EXE="$(node -e "console.log(require('$ROOT/tools/unity-path.json').editor)" 2>/dev/null || echo "C:/Program Files/Unity/Hub/Editor/6000.6.12f1/Editor/Unity.exe")"
D="$(dirname "$UNITY_EXE")/Data/DotNetSdk"
REF="$D/packs/Microsoft.NETCore.App.Ref/8.0.21/ref/net8.0"
NJ="$(ls -d "$ROOT"/Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime/Newtonsoft.Json.dll | head -1)"
OUT="$ROOT/tools/simcheck/out"; mkdir -p "$OUT"
cp "$NJ" "$OUT/"
RSP="$OUT/build.rsp"
{
  echo "-nologo -noconfig -nostdlib+ -target:exe -langversion:9 -nullable:disable -optimize+ -nowarn:CS0162,CS0168,CS0219,CS0414,CS0649,CS0169,CS8632"
  echo "-out:\"$OUT/simcheck.dll\""
  for f in "$REF"/*.dll; do echo "-r:\"$f\""; done
  echo "-r:\"$NJ\""
  find "$ROOT/Assets/_Project/Scripts/Core" "$ROOT/Assets/_Project/Scripts/Sim" "$ROOT/Assets/_Project/Scripts/Art" -name "*.cs" | sed 's/.*/"&"/'
  find "$ROOT/tools/simcheck" -maxdepth 1 -name "*.cs" | sed 's/.*/"&"/'
  for a in "$@"; do echo "\"$a\""; done
} > "$RSP"
"$D/dotnet.exe" "$D/sdk/8.0.318/Roslyn/bincore/csc.dll" "@$RSP"
cat > "$OUT/simcheck.runtimeconfig.json" <<J
{ "runtimeOptions": { "tfm": "net8.0", "framework": { "name": "Microsoft.NETCore.App", "version": "8.0.0" } } }
J
echo "built $OUT/simcheck.dll"
