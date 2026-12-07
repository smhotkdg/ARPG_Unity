# 진행 상황 (U2~U4 통합 — claude-code-prompt-unity-U2-U4.md)

> 맥락이 압축되거나 세션이 다시 시작되면 이 파일부터 읽고 이어서 진행한다.

## 지금 버전: u0.5.0 완료 → u0.6.0 (U3b 가방·창고·아이템 UI) 작업 중

## 작업 환경 메모
- Unity 에디터가 열려 있음(PID 7880) → 배치 모드 금지. MCP for Unity(HTTP 127.0.0.1:8080) 서버는 뜨지만 에디터 세션이 안 붙는 때가 있음(instances 0).
- 대안: `bash tools/simcheck/build.sh` → Unity 내장 .NET SDK(csc)로 Core+Sim+tools/simcheck/*.cs 컴파일, `"<Unity>/Data/DotNetSdk/dotnet.exe" tools/simcheck/out/simcheck.dll`로 실행 (헤드리스 Sim·봇 실행용).
- web Math.random → `World.MathRandom`(별도 Rng). 전역 rng(GlobalRng.Instance) 소비 순서는 웹과 같게.
- fx·소리 호출 → `SimFx` 이벤트(Runtime이 그림).

## 끝난 항목
- Sim: Actors.cs, SimFx.cs, RunState.cs(+passives), World.cs (web World.ts 전체 로직)
- Sim: MonsterAI/BossAI, PlayerController, SkillRunner(전체 — 주력+액티브+변형), Procs, AnimRules(AttackFacingLock), Spawner, Loot(LootModel), GameSession(흐름), Departure, CombatBot+BotRunner
- 헤드리스 봇: `bash tools/simcheck/build.sh` → `dotnet tools/simcheck/out/simcheck.dll <weapon> <depth> <seed> [limit]` (한 판 ~1초). 무기 5종 예외 0
- MCP 막힘 → docs/reports/blocked.md #1 (에디터 stdio ↔ Claude HTTP 불일치)

## u0.3.0 (U2a) 완료
- Art(코드 그림·ZzFX·PNG/WAV 굽기), Runtime 전체(GameRunner, MapView, ActorView, HandRigView, FxView, EntityViews, CameraRig, InputBridge, AudioBank, DebugHud), Editor GameSceneSetup(자동 생성)
- 검사 도구: build-runtime.sh(컴파일 검사) · simcheck smoke/preview/atlas/bake/zzfx · build-tests.sh(로드 막힘 — blocked #3)

## u0.4.0 (U2b) 완료 — 컴파일만 확인 (실행 막힘: blocked #3)
- Sim: Hazards(TrapSystem·BreakableSystem), DigSystem, RightClickSystem, GameSession 연결
- Runtime: HazardView·Gfx, 전리품 라벨 배치, 환경음·심장 박동, 우클릭 입력·리그 자세
- 막힘: #3(새 DLL 실행 차단 — V3), #6(봇 비교), #7(프로파일링·영상)

## u0.5.0 (U3a) 완료 — 컴파일만 확인
- UI 기반: UiRoot(PanelSettings 코드 생성), theme.uss, UiAssetsBuilder(Resources/UiAssets.asset 자동), 글꼴
- Sim UiStack · MinimapModel · BuildGateInfo
- HudView · NotifyView · OverlayViews(레벨업·확인창·결과·일시정지) · MinimapView · GameUi(연결)

## 다음 할 일 (U3b, u0.6.0)
1. 아이템 아이콘(web view/icons.ts) → Art/Runtime
2. ItemBoard(격자 가방·창고) · Tooltip(비교) · InventoryPanel(I) · ContextMenu · SocketOverlay · Identify · BulkCleanup
3. 주변 아이템 패널(TAB) · 줍기 피드
4. 결과 화면 '감정하기' 연결
