# 막힌 항목 (blocked)

작업 중 막혀서 건너뛴 항목과 재현 방법. 해결되면 줄을 긋고 해결 버전을 적는다.

## 1. Unity 에디터 MCP 연결 안 됨 (u0.3.0 작업 중, 2026-12-07)
- 증상: `mcpforunity://instances` → `instance_count: 0`. 에디터(PID 7880)는 열려 있음.
- 원인 (Logs/Editor.log): `MCP-FOR-UNITY: Transport mismatch: Claude Code is registered with HTTP but current setting is stdio. Click Configure to re-register.`
  → 에디터 쪽 MCP 설정이 stdio, Claude Code 쪽 등록은 HTTP라 세션이 HTTP 서버에 붙지 않는다.
- 해결 방법 (사용자): Unity 메뉴 Window → MCP for Unity → Transport를 HTTP로 바꾸거나 Configure 다시 누르기.
- 영향: 에디터 컴파일 확인·씬 생성 실행·플레이 모드·스크린샷·EditMode 테스트 실행을 이 세션에서 못 함.
  에디터가 열려 있어 배치 모드도 금지(규칙). 사용자 에디터를 대신 닫지 않음(저장 안 된 작업 가능성).
- 대안으로 한 것:
  - `tools/simcheck/build.sh`: Core+Sim을 Unity 내장 .NET SDK(csc)로 헤드리스 컴파일·실행 (봇·Sim 검증).
  - `tools/simcheck/build-runtime.sh`: Runtime·Editor 코드를 Unity 관리 DLL을 참조해 csc로 컴파일 검사만.
  - 씬·에셋 생성은 에디터 메뉴(`Tools/Setup/...`)로 만들고, 다음 에디터 포커스 때 자동으로 한 번 실행되게(`[InitializeOnLoad]`, 이미 있으면 건너뜀).
- 재현: 에디터를 stdio 설정으로 둔 채 Claude Code(HTTP 등록)에서 `mcpforunity://instances` 읽기.

## 2. TextMeshPro 없음 → 월드 글자는 기본 TextMesh (u0.3.0)
- **증상**: 지시서 결정 "월드 글자 = TextMeshPro". TMP는 Unity 6에서 `com.unity.ugui`에 들어 있는데, 이 프로젝트 매니페스트에 ugui가 없다.
- **에디터 없이 할 수 없는 이유**: 패키지를 매니페스트에 넣어도 에디터가 받아 컴파일하기 전엔 헤드리스로 참조할 DLL이 없다(블록 #1).
- **지금**: `Runtime/WorldText.cs`가 기본 `TextMesh` + 검은 그림자 1벌로 그린다. 피해 숫자·라벨·전리품 이름 전부 이 한 파일을 거친다.
- **풀기**: Package Manager에서 `com.unity.ugui`를 추가한 뒤 WorldText 내부만 TMP로 바꾼다. 부르는 쪽은 고치지 않아도 된다.

## 3. 헤드리스 NUnit 테스트 DLL 로드 거부 (u0.3.0)
- **증상**: `bash tools/simcheck/build-tests.sh`는 컴파일까지 된다. 그런데 만든 `simtests.dll`을 열면 `FileLoadException: 액세스가 거부되었습니다`가 나고, 만든 직후부터 같은 사용자도 그 파일을 읽을 수 없다. 같은 방법으로 만든 `simcheck.dll`은 정상이다.
- **추정**: 보안 소프트웨어(실시간 검사)가 파일을 잡고 있다. 우회는 시도하지 않았다.
- **대안**: `simcheck.dll smoke`가 SimTests의 핵심(4개 층 세션, 봇 결정성, 색 변환, 파일 세이브·백업)을 NUnit 없이 확인한다. 최종 검증은 에디터 Test Runner(EditMode)로 한다.
- **재현**: `bash tools/simcheck/build-tests.sh` → `dotnet tools/simcheck/out/simtests.dll`

## 4. 줌 펀치는 기록만 함 (u0.3.0)
- Pixel Perfect Camera를 쓰면 orthographicSize를 마음대로 바꿀 수 없어서, 웹 `zoomPunch`(카메라 줌 1→1.015)를 그대로 옮기지 못했다. 지금은 `CameraRig.ZoomPunch`가 호출 횟수만 센다.
- U4에서 Pixel Perfect의 `refResolution`을 짧게 바꾸는 방식이나 후처리 방식으로 다시 볼 것.

## 5. ZzFX 노이즈 소리 51개는 웹과 비트 단위로 같지 않음 (u0.3.0)
- 노이즈 매개변수가 0인 25개는 웹 zzfxG와 같다(길이, 합, 제곱합, 표본).
- 노이즈가 있는 51개는 `sin(i^5)`처럼 아주 큰 인수에서 V8과 .NET의 sin 결과가 마지막 자리에서 달라지고, 그 차이가 위상에 쌓인다. 길이는 같고, 둘 다 같은 성격의 잡음이다.
- 게임 로직에는 영향이 없다(소리는 화면 쪽). 맞추려면 fdlibm sin을 이식해야 한다(U4 후보).
- **확인**: `node tools/node_modules/tsx/dist/cli.mjs tools/golden/zzfx-check.ts > out.json` → `simcheck.dll zzfx out.json`
