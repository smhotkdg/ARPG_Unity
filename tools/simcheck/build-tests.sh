#!/usr/bin/env bash
# Core·Sim·Art + Tests/EditMode + Tests/Sim 을 NUnit과 함께 컴파일해 헤드리스로 돌린다.
# 사용: bash tools/simcheck/build-tests.sh [이름 필터]
set -e
ROOT="$(cd "$(dirname "$0")/../.." && pwd -W)"
UNITY_EXE="$(node -e "console.log(require('$ROOT/tools/unity-path.json').editor)" 2>/dev/null || echo "C:/Program Files/Unity/Hub/Editor/6000.6.12f1/Editor/Unity.exe")"
D="$(dirname "$UNITY_EXE")/Data/DotNetSdk"
NJ="$(ls -d "$ROOT"/Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime/Newtonsoft.Json.dll | head -1)"
NU="$(ls -d "$ROOT"/Library/PackageCache/com.unity.ext.nunit@*/net472/unity-custom/nunit.framework.dll | head -1)"
OUT="$ROOT/tools/simcheck/out"; mkdir -p "$OUT"
REF="$D/packs/Microsoft.NETCore.App.Ref/8.0.21/ref/net8.0"
{
  echo "-nologo -noconfig -nostdlib+ -target:exe -langversion:9 -nullable:disable -nowarn:CS0162,CS0168,CS0219,CS0414,CS0649,CS0169,CS8632,CS0067,CS1701,CS1702 -define:UNITY_INCLUDE_TESTS"
  for f in "$REF"/*.dll; do echo "-r:\"$f\""; done
  echo "-r:\"$NJ\""; echo "-r:\"$NU\""
  echo "-out:\"$OUT/simtests.dll\""
  find "$ROOT/Assets/_Project/Scripts/Core" "$ROOT/Assets/_Project/Scripts/Sim" "$ROOT/Assets/_Project/Scripts/Art" "$ROOT/Assets/_Project/Tests/EditMode" "$ROOT/Assets/_Project/Tests/Sim" "$ROOT/tools/simcheck/testrunner" -name "*.cs" 2>/dev/null | sed 's/.*/"&"/'
} > "$OUT/simtests.rsp"
"$D/dotnet.exe" "$D/sdk/8.0.318/Roslyn/bincore/csc.dll" "@$OUT/simtests.rsp" | grep -E "error" || true
cp "$NJ" "$NU" "$OUT/"
cat > "$OUT/simtests.runtimeconfig.json" <<'J'
{ "runtimeOptions": { "tfm": "net8.0", "framework": { "name": "Microsoft.NETCore.App", "version": "8.0.0" }, "rollForward": "LatestMajor" } }
J
cd "$ROOT" && "$D/dotnet.exe" "$OUT/simtests.dll" "$@"
