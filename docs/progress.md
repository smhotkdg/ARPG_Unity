# 진행 상황 (U2~U4 통합 — claude-code-prompt-unity-U2-U4.md)

> 맥락이 압축되거나 세션이 다시 시작되면 이 파일부터 읽고 이어서 진행한다.

## 지금 버전: u0.19.1 완료 (2026-12-14) — 지시서 claude-code-prompt-unity-u0.19.0-visual-cleanup.md 진행 중 (u0.19.1·u0.19.2 남음)

### u0.19.0~u0.19.2 진행
- [x] u0.19.0 스타일 규칙·검은 띠·종이 바깥·카메라·벽·바닥·플레이어 강조 (보고서 docs/reports/u0.19.0.md)
- [x] u0.19.1 이펙트 잉크 규율·피해 숫자 합치기·라벨 종이 꼬리표·이름 위치 (보고서 docs/reports/u0.19.1.md)
- [ ] u0.19.2 종이 UI 전체 교체. `docs/art/gpt-ui-kit.md`와 `ArtSource/cartoon/ui/`가 아직 없어 코드로 그린다
- 메모:
  - 전후 사진은 플레이 중 Visual Scenes Before → 변경 → After로 찍는다.
  - "before"는 바꾸기 전 코드로 찍어야 해서, 런타임 변경을 잠시 빼 두고 찍었다.

## 이전: u0.18.1 완료 (2026-12-14) — 지시서 claude-code-prompt-unity-u0.18.1-fx-relics.md 끝

### u0.18.1 진행
- [x] 이펙트 시트 9장과 uniques_c를 적용했다(보고서 docs/reports/u0.18.1.md, 성능 docs/reports/perf/u0.18.1-fx.md).
- `weapons_relic2.png`가 없어 blocked #19로 남겼다. 들어오면 Process Cartoon Sources → RelicArtTests만 돌리면 된다.
- 다음 후보:
  - 예비 칸 34개를 저주·룬·빛 계열 스킬 연출에 쓰기
  - 메뚜기 크기 확인
  - 번개 저항 결정
  - 작살 묶음 +39% 조정
- 메모:
  - 배치 테스트는 에디터가 열려 있으면 못 돈다.
  - 에디터가 테스트 중 꺼졌다 켜져도 같은 job을 이어서 끝낸다(get_test_job으로 확인).
  - simcheck.dll 실행은 "액세스 거부"(원인 미확인)라 봇 확인은 에디터 봇 세트로 했다.

## 이전: u0.18.0 완료 (2026-12-10) — 지시서 claude-code-prompt-unity-u0.17.1-u0.18.0.md 끝

### u0.17.1~u0.18.0 진행
- [x] u0.17.1 다시 플레이 버그 (보고서 docs/reports/u0.17.1.md). 원인 = Domain Reload 끔 + 캐시가 사라진 스프라이트 반환.
- [x] u0.17.2 아이템창 아이콘·새 손 그림 (보고서 docs/reports/u0.17.2.md, 상태 docs/art/icon-status.md)
- [x] u0.18.0 바람 계열·상호작용 19·스킬 19+지속 4·유물 14·조합 14·잉크 이펙트 (보고서 docs/reports/u0.18.0.md, 밸런스 docs/reports/bot/u0.18-interact.md, 성능 docs/reports/perf/u0.18-interact.md)
- u0.18.0: 실험실 = 콘솔 `lab <A> <B>` · `interact <id|all>`. 스크린샷 = 플레이 → `Tools/Capture/Interactions (u0.18.0)`(53장, 약 3분).
- 다음 후보: 이펙트 시트 9장·유물 시트 2장 들어오면 layout.json fx 분류·애니메이션 칸, 메뚜기 크기, 번개 저항 결정, 작살 묶음 +39% 조정, 봇이 스킬 겹쳐 쓰기.
- 규칙: 새 정적 캐시는 [ResetOnPlay]/[KeepOnPlay] (StaticStateAuditTests). ArtSource 원본은 이제 커밋한다.
- 아이콘 시트 미리보기를 이어 붙일 때 시트끼리 옆에 붙이면 칸을 잘못 읽는다(u0.17.2에서 유니크 a·b를 헷갈림) — 시트마다 따로 본다.
- 플레이 후 TMP 동적 글꼴 3개가 바뀌면 커밋 전에 git checkout으로 되돌린다.

## 이전: u0.17.0 완료 (2026-12-10) — 지시서 claude-code-prompt-unity-u0.16.1-u0.17.0-final.md 끝

### u0.16.1~u0.17.0 진행
- [x] u0.16.1 손 쥐기·체력바 높이·번짐 (보고서 docs/reports/u0.16.1.md)
- [x] u0.16.2 몸통 프레임 자동·기준점·표정·머플러 (보고서 docs/reports/u0.16.2.md)
- [x] u0.17.0 무기 100종 (보고서 docs/reports/u0.17.0.md, 밸런스 docs/reports/bot/u0.17-weapons.md)
- u0.17.0: 형태 원본 = Data/weaponForms.json → Tools/Data/Build Weapon Bases. 형태 보정 = Tools/Bot/Weapon Form Calibrate(한 걸음씩, 80초). 긴 봇 작업은 에디터 포커스가 없으면 update가 안 돌아 execute_code로 private Tick을 리플렉션 반복 호출(110초씩).
- 커밋에서 뺀 사용자 파일: ArtSource/cartoon/weapons/*.png(형태 시트 25)·icons/*.png, weapons_relic.png와 relic_*·hand_* 결과.
- 다음 후보: 형태 편차 ±15%(시드 8+ 측정, 주력 가중치), 식칼 단계 사다리, 봇이 무기 바꿔 들기, arc_gun 두 번째 쥐는 점.
- 새 그림: player/idle_·walk_·attack_<dir>.png (3×3, 9칸), body_<dir>.png도 3×3, faces.png(3×3), frames/<clip>/NN.png(512² 이미 자른 것, 발 (256,448)), animations.json(클립·fps·hit 프레임), equipment/(fist·grip·open·point·pickaxe).
- u0.16.2: 카툰 몸통 = body_index.json 세트(clips 1순위), 기준점 = 키 .json anchors (덮어쓰기 Data/Overrides/bodyAnchors.json), 표정 = playerFaces.json. 사용자 미커밋 weapons_relic.png(13:38)는 커밋에서 뺌.
- 확인 그림: Tools/Capture/Rig Sheets/* (플레이 없이), 전후 비교는 런타임 파일을 잠시 되돌려 같은 도구로 찍음.

## 이전: u0.16.0 완료 (2026-12-09) — 지시서 u0.14.0~u0.16.0 끝 (claude-code-prompt-unity-u0.14.0-u0.16.0.md)

### u0.14.0~u0.16.0 진행 (흑백 잉크 낙서풍 · 잉크 이펙트 · 연쇄 반응)
- MCP 서버(HTTP)가 안 붙으면: 에디터 안 브리지 TCP 127.0.0.1:6400에 직접 (8바이트 길이 + JSON {type, params}). 명령: refresh_unity, read_console, run_tests/get_test_job, execute_menu_item, manage_editor play/stop, manage_scene screenshot/load.
- 에디터 포커스가 없으면 플레이 프레임이 거의 안 돈다 → `Tools/Capture/*`는 QueuePlayerLoopUpdate로 돌린다.
- [x] u0.14.0 카툰 파이프라인 (보고서 docs/reports/u0.14.0.md)
- [x] u0.15.0 잉크 이펙트 (보고서 docs/reports/u0.15.0.md)
- [x] u0.16.0 연쇄 엔진·체인 스킬·유물·반지·조합 (보고서 docs/reports/u0.16.0.md, 밸런스 docs/reports/bot/u0.16-balance.md, 성능 docs/reports/perf/u0.16-cascade.md)
- 테스트: 헤드리스 DLL은 이 PC에서 액세스 거부 → 에디터 브리지 `run_tests`(EditMode 2,820 · PlayMode 8).
- 조합 캡처: 플레이 → `Tools/Capture/Combo Step`을 부를 때마다 다음 조합. 로그 "조합 데모"가 뜨면 1.3초 뒤(우로보로스 2.6초) 게임 뷰 스크린샷.
- 다음 후보: 유물 그림 17장, 봇이 유물 줍기·장착, 연쇄 이펙트 그리기 포함 성능(`perf`), 조합 배너 빈도 조정.


### u0.13.0 요약 (보고서 docs/reports/u0.13.0.md)
- 디버그 패널(uGUI)·콘솔(`), Hand Rig Editor, ADD 블렌드(기본 켬)·줌 펀치(기본 끔), PlayMode 입력 테스트 6개, 성능 도구·할당 줄이기, Mono 빌드·smoke ok
- 다음 후보: 전투 중 GC 0 B(Pose·Vec·JsDict·HandAnims.Anim 캐시), 입력 테스트 6종 추가(라벨 줍기·가방 끌기·출구 확인·연속 줍기·호버·휠), IL2CPP 모듈 설치 후 빌드, 웹 봇 비교(../ARPG_web 필요)
- 검증 순서: 컴파일 → EditMode(2740) → PlayMode(6) → Tools/UI/Validate → Tools/Bot/Run Bot Set → (빌드) Tools/Build → ARPG.exe -smoke

### u0.10/u0.11 계획 (2026-12-08)
- MCP 붙음(ARPG_Unity@bbd6333a, stdio). com.unity.ugui 2.6.0 추가함. 활성 씬 = Game.unity(사용자).
- 규칙(u0.11 우선): 프리팹 = 모양 원본, View(MonoBehaviour: [SerializeField] 참조 + Set/이벤트) / Presenter(순수 C#), 이름 찾기 없음, 실행 중 테마 없음.
- 프리팹은 1회용 에디터 생성기(Editor/UiPrefabGen*.cs, 웹 USS 값 ×1.5)로 굳힘 → u0.10.0 커밋 → u0.11.0에서 생성기 삭제 + 검사기·갤러리·샘플·Auto Bind·문서.
- 폴더: UI/Widgets, UI/Screens, UI/UiScreens.asset, UI/UiColors.asset, Scripts/Runtime/UI/{Core,Widgets,Views,Presenters}
- 캔버스: 1920×1080 Match 0.5, 층 Hud/Panel/Modal/Tooltip/Notify/Tutorial, EventSystem+InputSystemUIInputModule
- 동적 내용(시설 탭·설정·도감·결과 등) = DocView(블록 목록: Text/Kv/ItemRow/Card/OptionRow/Bar/CellGrid/TableRow) + 위젯 템플릿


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

## u0.6.0 (U3b) 완료 — 컴파일만 확인
- Art Ctx2D·Icons, Sim ItemActions(EquipRules·소켓·주변·바닥 장착), Runtime ItemIcons·ItemTooltip·ItemBoard·InventoryPanel·Menus·IdentifyView·BulkCleanupView

## u0.7.0 (U3c) 완료 — 컴파일만 확인
- TownView·HideoutPanels·PauseMenu·CodexPanel·SkillInfoPanel·Tutorials(+잭팟)·웹 세이브 가져오기·결과 → 감정 → 베이스캠프

## u0.8.0 (U4a) 완료 — 컴파일만 확인
- docs/parity.md (64항목: ✅51 · 🟡9 · ⛔4), 클릭 대상·연속 줍기·커서·표적 링·출구 라벨·사거리 링·베이스캠프 배경
- FxPool, World 매 프레임 LINQ 제거, 라벨 서명 해시
- Editor/BuildScript(IL2CPP x64→Mono 대체), Runtime/SmokeTest(-smoke·-botcompare), Platform 스텁

## u0.9.0 (U4b) 완료 — 컴파일만 확인
- rng 32비트·유물 훅 삭제·describeRange 부호·설정 null 병합·pullPlan 모르는 종류 → Unity 기준 골든(stats.labels) + UnityBasisTests 7개

## u0.10.0 완료 (2026-12-08) — MCP로 실행 확인
- uGUI + TMP 전환, 화면 20개 프리팹, UiRoot 캔버스 6층, TMP 글꼴, 월드 글자 TMP, UI Toolkit 삭제. EditMode 2,734 통과. 보고서 docs/reports/u0.10.0.md

## u0.11.0 완료 (2026-12-08)
- 생성기 삭제(프리팹이 원본), Tools/UI/Validate 0건, UiPrefabTests, UI_Gallery 씬, UI/Samples 10개, Preview Sample 되돌림, Hierarchy 참조 표시, docs/ui-guide.md. EditMode 2,735 통과. 보고서 docs/reports/u0.11.0.md

## u0.12.0 완료 (2026-12-08)
- 월드 프리팹 35종 + 이펙트 변형 6 (World/Prefabs, WorldPrefabs.asset, Resources/WorldConfig.asset), 생성기 삭제
- Feel 에셋 3개, ArtLib Overrides 순서 + Export Placeholders(98개), Tile 16 + TileSet + Palette, 데이터 원본 Unity(sync 경고, GoldenData, Reload F5, DataCheck)
- World_Gallery 씬, Sim partial 분할, §0 UI(디버그 버튼 오른쪽 아래, 창고 10×8, 제목 「저주받은 원정대」+띠)
- DataReload를 readonly 정적 필드 대신 [KeepOnReload]로 (Mono 상수 접기로 에디터가 멈추던 것)
- EditMode 2,740 통과 · Validate 0 · 봇 5×3 기준과 같음. 보고서 docs/reports/u0.12.0.md

## u0.13.0 계획
- §1 DebugPanel(uGUI) + ` 콘솔(자동완성·기록) · §2 Hand Rig Editor 창 · §3 ADD 블렌드·줌 펀치(Feel 토글) · §4 PlayMode 입력 테스트 · §5 성능(40마리) · §6 빌드·봇 비교

## 다음 할 일
- 사용자 확인: u0.10.0·u0.11.0 보고서 1장 체크리스트 (호버·휠·키 설정·튜토리얼, Hierarchy 굵은 표시, Preview Sample 되돌림)
- 사용자 확인 대기: FINAL.md "사용자가 할 일" (에디터 Test Runner·플레이·빌드·봇 비교)
