# 막힌 항목 (blocked)

작업 중 막혀서 건너뛴 항목과 재현 방법. 해결되면 줄을 긋고 해결 버전을 적는다.

## ~~1. Unity 에디터 MCP 연결 안 됨 (u0.3.0 작업 중, 2026-12-07)~~ — 해결 u0.10.0
- **해결 (2026-12-08)**: MCP for Unity가 에디터에 붙었다(stdio). u0.10.0~u0.11.0은 MCP로 컴파일·플레이·스크린샷·EditMode 테스트를 돌렸다.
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

## ~~2. TextMeshPro 없음 → 월드 글자는 기본 TextMesh (u0.3.0)~~ — 해결 u0.10.0
- **해결**: `com.unity.ugui` 2.6.0 추가, `WorldText`가 TextMeshPro로 그린다(글꼴 = Fonts/TMP/NotoSansKR SDF, 피해 숫자는 FxPool).
- **증상**: 지시서 결정 "월드 글자 = TextMeshPro". TMP는 Unity 6에서 `com.unity.ugui`에 들어 있는데, 이 프로젝트 매니페스트에 ugui가 없다.
- **에디터 없이 할 수 없는 이유**: 패키지를 매니페스트에 넣어도 에디터가 받아 컴파일하기 전엔 헤드리스로 참조할 DLL이 없다(블록 #1).
- **지금**: `Runtime/WorldText.cs`가 기본 `TextMesh` + 검은 그림자 1벌로 그린다. 피해 숫자·라벨·전리품 이름 전부 이 한 파일을 거친다.
- **풀기**: Package Manager에서 `com.unity.ugui`를 추가한 뒤 WorldText 내부만 TMP로 바꾼다. 부르는 쪽은 고치지 않아도 된다.

## 3. 새로 컴파일한 DLL을 열 수 없음 — AhnLab V3 추정 (u0.3.0~, u0.4.0에서 넓어짐) — 에디터로 우회됨 u0.10.0
- **u0.10.0**: 에디터 Test Runner(MCP)로 EditMode 2,734개를 돌려 모두 통과했다. 헤드리스 `simtests.dll` 실행만 아직 막혀 있다.
- **증상**: `bash tools/simcheck/build-tests.sh`는 컴파일까지 된다. 그런데 만든 `simtests.dll`을 열면 `FileLoadException: 액세스가 거부되었습니다`가 나고, 만든 직후부터 같은 사용자도 그 파일을 읽을 수 없다. 같은 방법으로 만든 `simcheck.dll`은 정상이다.
- **추정**: 보안 소프트웨어(실시간 검사)가 파일을 잡고 있다. 우회는 시도하지 않았다.
- **u0.4.0 추가**: 2026-12-07 18:24 이후로는 `simcheck.dll`도 새로 빌드하면 같은 이유로 열리지 않는다.
  - 파일 ACL에는 사용자 FullControl이 있다. 그래도 읽기가 거부된다.
  - 실행 중인 보안 서비스는 `ASDSvc`(AhnLab V3)다.
  - 180초를 기다려도 풀리지 않았다.
  - 그래서 u0.4.0의 Sim 변경(함정, 파괴 오브젝트, 발굴, 우클릭)은 **컴파일까지만** 확인했다(`build.sh`, `build-runtime.sh`, `build-tests.sh`가 모두 오류 0). 실행 확인(봇, smoke, NUnit)은 하지 못했다.
- **풀기 (사용자)**: V3의 검사 예외에 `ARPG_Unity	ools\simcheck\out` 폴더를 넣는다. 아니면 에디터 Test Runner로 확인한다.
- **대안**: `simcheck.dll smoke`가 SimTests의 핵심(4개 층 세션, 봇 결정성, 색 변환, 파일 세이브·백업)을 NUnit 없이 확인한다. 최종 검증은 에디터 Test Runner(EditMode)로 한다.
- **재현**: `bash tools/simcheck/build-tests.sh` → `dotnet tools/simcheck/out/simtests.dll`

## ~~4. 줌 펀치는 기록만 함 (u0.3.0)~~ — 해결 u0.13.0 (기본 끔)
- u0.13.0: `CameraRig.ZoomPunch`가 실제로 확대한다(Pixel Perfect 켬 = 기준 해상도 줄이기, 끔 = orthographicSize). 확대 순간 도트 폭이 고르지 않아 `FeelSettings.ZoomPunch` 기본은 끔이다. 근거는 u0.13.0.md §3.
- Pixel Perfect Camera를 쓰면 orthographicSize를 마음대로 바꿀 수 없어서, 웹 `zoomPunch`(카메라 줌 1→1.015)를 그대로 옮기지 못했다. 지금은 `CameraRig.ZoomPunch`가 호출 횟수만 센다.
- U4에서 Pixel Perfect의 `refResolution`을 짧게 바꾸는 방식이나 후처리 방식으로 다시 볼 것.

## 5. ZzFX 노이즈 소리 51개는 웹과 비트 단위로 같지 않음 (u0.3.0)
- 노이즈 매개변수가 0인 25개는 웹 zzfxG와 같다(길이, 합, 제곱합, 표본).
- 노이즈가 있는 51개는 `sin(i^5)`처럼 아주 큰 인수에서 V8과 .NET의 sin 결과가 마지막 자리에서 달라지고, 그 차이가 위상에 쌓인다. 길이는 같고, 둘 다 같은 성격의 잡음이다.
- 게임 로직에는 영향이 없다(소리는 화면 쪽). 맞추려면 fdlibm sin을 이식해야 한다(U4 후보).
- **확인**: `node tools/node_modules/tsx/dist/cli.mjs tools/golden/zzfx-check.ts > out.json` → `simcheck.dll zzfx out.json`

## 6. 웹 봇과 ±10% 비교 (u0.4.0) — u0.13.0에도 막힘
- **u0.13.0**: `#3`은 풀렸고 빌드도 돈다(`ARPG.exe -botcompare`). 하지만 이 PC에 `tools/paths.json`의 `../ARPG_web`이 없어 웹 쪽을 돌리지 못했다. 웹 저장소를 그 경로에 다시 받으면 아래 "풀기" 그대로 하면 된다.
- **막힌 이유 1**: 웹 봇(`scripts/bot-combat.mjs`)을 돌리려면 웹 저장소 안에 `npm install`(Playwright, Vite)과 `dist` 빌드가 필요하다. 그러면 웹 저장소에 파일이 생기는데, 이것은 규칙 위반이다(AGENTS §1).
- **막힌 이유 2**: 웹 저장소에 남아 있는 봇 결과(`docs/bot/v015-after.json`, `v016-*.jsonl`)는 v0.15~v0.16 것이고 v0.19.1 결과가 아니다. 버전마다 수치가 크게 다르다(kit 1층 처치: v0.15 평균 114, v0.16 37~94).
- **막힌 이유 3**: Unity 쪽 simcheck도 지금 실행할 수 없다(#3).
- **참고 수치**: u0.3.0 simcheck(함정 없음, kit 1층 시드 1)는 레벨 8, 처치 105, 맵 시간 169초·118초였다. v0.15 웹(함정 있음)은 레벨 9, 처치 114, 맵 108~119초였다.
- **u0.8.0 추가**: 빌드한 실행 파일로도 돌릴 수 있다: `ARPG.exe -botcompare -seeds 3 -batchmode -nographics` → `bot.json` (무기 5 × 층 1~3 × 시드 3).
- **풀기**: 웹 저장소를 **별도 폴더에 복제**(`../ARPG_web_bot`)해서 거기서 `npm ci && npx playwright install chromium && npm run build && node scripts/bot-combat.mjs --weapons kit,cleaver,pickaxe,harpoon,firearm --depths 1,2,3 --seeds 1,2,3` → 결과 JSON을 `simcheck`와 비교한다. #3이 풀린 뒤에 할 것.

## ~~7. 프로파일링·영상 (u0.4.0)~~ — 프로파일링 해결 u0.13.0 (영상은 아직)
- u0.13.0: `Tools/Perf/Start Recording` → `Tools/Perf/Game GC by Section`, 콘솔 `perf <초>`. 결과표는 u0.13.0.md §5. 영상 녹화는 하지 않았다.
- 프로파일링은 에디터 Profiler나 헤드리스 Sim 시간 재기가 필요하다. 둘 다 #1·#3 때문에 할 수 없다.
- `docs/videos/u2b/` 영상은 에디터 Play 화면을 녹화해야 한다(#1). ffmpeg는 준비돼 있다(`-threads 2`).

## ~~8. Windows 빌드·자동 확인을 실제로 돌리지 못함 (u0.8.0)~~ — 해결 u0.13.0 (Mono), IL2CPP는 모듈 없음
- u0.13.0: Mono 빌드 성공, `-smoke` ok. IL2CPP는 "scripting backend (IL2CPP) is not installed" — Unity Hub에서 *Windows Build Support (IL2CPP)* 모듈을 추가해야 한다. 빌드하면서 찾은 버그 2개(CursorArt 에디터 전용 속성, Boot.unity 빌드)를 고쳤다.
- 빌드 스크립트(`Tools/Build/Windows (IL2CPP x64)`, `-executeMethod Game.EditorTools.BuildScript.BuildWindows`)는 컴파일만 확인했다. 에디터가 열려 있어 배치 모드를 띄울 수 없고(AGENTS §5), MCP가 붙지 않아(#1) 메뉴도 부를 수 없었다.
- IL2CPP가 되는지(Windows Build Support (IL2CPP) 모듈 + Visual Studio "C++를 사용한 데스크톱 개발")도 확인하지 못했다. 실패하면 스크립트가 Mono로 다시 빌드하고 이유를 `Build/build-report.txt`에 남긴다.
- **풀기**: 에디터 메뉴 `Tools/Build/Windows (IL2CPP x64)` → `Build/Win64/ARPG.exe -smoke -batchmode -nographics` → `Build/Win64/smoke.json`의 `"ok":true` 확인.

## ~~9. 성능 전후 비교표 (u0.8.0)~~ — 해결 u0.13.0 (0 B 목표는 남음)
- u0.13.0: 게임 쪽 GC 할당 가만히 37.7→21.0 KB/프레임, 전투(40마리 추가) 86→28 KB/프레임. 남은 할당과 다음 순서는 u0.13.0.md §5·§4.
- Profiler 수치가 필요하지만 #1·#3으로 측정하지 못했다. 바꾼 곳과 기대 효과만 보고서에 적었다(u0.8.0.md). 측정은 F1 HUD의 FPS·이펙트 수·풀 재사용 수와 Profiler `GC.Alloc`으로 한다.

## 10. 카툰 그림 원본·프롬프트 문서 없음 (u0.14.0)
- `ArtSource/cartoon/`에 시트가 없고, 지시서가 말한 `docs/art/gpt-cartoon-art-prompts.md`도 저장소에 없다.
- 대신: 파일 이름·칸 규칙을 `ArtSource/cartoon/layout.json`에 적었고, 처리 도구·대체 경로(EPX×2 + 잉크 필터)로 게임은 카툰 스타일로 돈다.
- **풀기 (사용자)**: 시트를 넣고 `Tools/Art/Process Cartoon Sources` → `docs/art/cartoon-status.md` 확인.

## 11. MCP 서버(HTTP 8080) 연결 거부 (u0.14.0)
- Claude Code의 UnityMCP 등록(HTTP)이 ECONNREFUSED. 에디터 쪽 브리지(stdio용 TCP 6400)는 살아 있어 그쪽에 직접 명령을 보내 진행했다(progress.md 메모).

## 12. 유물 그림 `relic_<id>` 없음 (u0.16.0)
- 유물 17개(무기 8 · 반지 9)의 그림 원본이 없다. 지금은 바탕 아이템 그림 + 유물 색 테두리.
- **풀기 (사용자)**: `Art/Overrides/relic_<id>.png`를 넣으면 바로 쓰인다 (id 목록은 docs/reports/u0.16.0.md §1).

## 13. 헤드리스 테스트 DLL 실행 거부 (u0.16.0)
- `tools/simcheck/build-tests.sh`로 만든 `simtests.dll`을 dotnet이 열 때 "액세스가 거부되었습니다" (새로 만든 DLL을 Windows 보안이 막는 것으로 보임). `build-tests.sh`는 EditMode의 Unity 의존 테스트도 함께 컴파일하려다 실패한다.
- 대신 에디터 Test Runner(브리지 `run_tests`)로 돌렸다. 컴파일 검사 `build.sh`·`build-runtime.sh`는 그대로 된다.

## 14. 무기 형태 편차 ±15% 미달 (u0.17.0)
- `Tools/Bot/Weapon Form Balance`: 같은 계열 안 형태 처치 시간 편차가 50칸 중 14칸에서 ±15%를 넘는다(최대 51%). 측정 잡음(시드 4개)이 같은 크기라 형태 보정 숫자만으로는 더 좁힐 수 없었다.
- 지금: 형태 보정(`weaponForms.json balance`, −60%~+100%) + 고정 특성 5개 약화. 연쇄 예산 넘침은 0.
- **풀기**: 시드를 늘린 측정(`SEEDS` 8+), 끝값에 닿은 형태(가드 블레이드·쿠크리·톱날·삼지창)의 주력 가중치·고정 특성 조정. 자세한 표 `docs/reports/bot/u0.17-weapons.md`.

## 15. 이전 지시서의 "u0.17.1 아이템창 아이콘" 절 없음 (u0.17.1)
- 지시서 u0.17.1~u0.18.0이 가리키는 이전 지시서의 아이콘 절이 저장소·바탕화면·다운로드 어디에도 없다.
- 대신: 이 지시서의 u0.17.2 문장과 커밋 메시지(무기 자동·부위별 그림·석판 합성·등급 테두리)를 기준으로 만든다.

## 16. 에디터 재시작 후 플레이(B) 직접 확인 못함 (u0.17.1)
- MCP로 에디터를 다시 띄우면 연결이 끊긴다. 컴파일(도메인 새로 읽기) 직후 플레이는 정상.
- **풀기 (사용자)**: 에디터를 껐다 켜고 플레이 → 원정 → `Tools/Debug/Replay Check`.

## 17. ~~이펙트 시트·칸 순서 문서·유물 시트 없음 (u0.18.0)~~ → u0.18.1에서 풀림 (`weapons_relic2`만 남음 → #19)
- `ArtSource/cartoon/fx/`(시트 9장), `docs/art/gpt-fx-and-relics.md`(칸 순서), `weapons_relic2`(유물 무기 6), `uniques_c`(유물 장비 8)가 저장소·작업 폴더에 없다.
- 대신: 스킬 오브젝트 14종 = `InkFxArt` 코드 그림 + `Game/InkTint` 물들이기, 낙뢰·사슬·조합 배너 = 기존 코드 연출, 유물 아이콘 = 바탕 그림 + 유물 테두리. `layout.json` `fx` 분류는 칸 순서를 몰라 적지 않았다.
- **풀기 (사용자)**: 시트와 문서를 넣으면 `layout.json`에 `fx` 분류 → `Tools/Art/Process Cartoon Sources`. 낱장이면 `Art/Overrides/ifx_<종류>.png`·`relic_<id>.png`.

## 18. 번개 저항 능력치 없음 (u0.18.0)
- 피뢰침 외투의 "번개 저항 +"를 넣을 능력치가 없다(저항은 불·냉기·전체뿐). 지금은 전체 저항 +8.
- **결정 (사용자)**: 번개 저항을 새로 둘지.

## 19. 유물 무기 시트 `weapons_relic2.png` 없음 (u0.18.1)
- 찾은 곳(정확한 파일 이름만): 저장소 루트 · `ArtSource/cartoon/` · `ArtSource/cartoon/weapons/` · `ArtSource/cartoon/icons/` · 사용자 폴더의 Downloads·Desktop·Pictures(하위 폴더 포함). 없음.
- 대신: 유물 무기 6종(`shu_whirl_harpoon`·`set_storm_pick`·`locust_khopesh`·`ra_prism_gun`·`hail_shotgun`·`blood_river_trident`)은 바탕 무기 그림(`wpn_<바탕>`)·쥐는 점 + 유물 테두리. `layout.json`의 `weapons/weapons_relic2` 항목(3×2, 마젠타 쥐는 점, 이름 `relic_<id>`)은 이미 적어 두었다.
- **풀기 (사용자)**: `ArtSource/cartoon/weapons/weapons_relic2.png`(1536×1024, 3×2) 넣기 → `Tools/Art/Process Cartoon Sources` → EditMode `RelicArtTests`. 손에 든 모습 `Tools/Capture/Fx Sheets (u0.18.1)`(hold_*).
