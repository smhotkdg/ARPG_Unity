# AGENTS.md — AI 작업자 인수인계 문서 (ARPG_Unity)

이 저장소에서 작업하는 AI(Claude, Codex 등)와 사람이 **가장 먼저 읽는 문서**입니다.

- 버전별 변경 내역: [CHANGELOG.md](CHANGELOG.md)
- 두 저장소 배치·도구 실행법: [README.md](README.md)
- core TS ↔ C# 대응표: [docs/core-map.md](docs/core-map.md) · 게임·뷰 계층 대응표: [docs/game-map.md](docs/game-map.md)
- 게임 기획·설계 결정의 원본: 웹 저장소의 `AGENTS.md` (§6 Decision Log), `CHANGELOG.md`

> 마지막 갱신: 2026-12-21 · 현재 버전 **u0.21.0** (웹 기준 v0.19.1) · UI 고치는 법: [docs/ui-guide.md](docs/ui-guide.md) · 게임 고치는 법: [docs/how-to-modify.md](docs/how-to-modify.md) · 진행 상황: [docs/progress.md](docs/progress.md) · 막힌 것: [docs/reports/blocked.md](docs/reports/blocked.md)

---

## 1. 웹 저장소와의 관계

| 항목 | 값 |
|---|---|
| 이 저장소 | https://github.com/smhotkdg/ARPG_Unity (`main`), Unity 6000.6.12f1 (Unity 6), URP 2D |
| 웹 저장소 (비교 기준) | https://github.com/smhotkdg/ARPG — Phaser + TypeScript, **v0.19.1에서 동결** (버그 수정만, 새 기능 없음) |
| 웹 저장소 로컬 경로 | `tools/paths.json`의 `webRepo` (지금 `../ARPG_web`). 모든 도구가 이 값을 쓴다 |
| 데이터 원본 | **u0.12.0부터 Unity** `Assets/_Project/Data/*.json` (웹 v0.19.1에서 가져온 것이 시작점) |
| 그림 원본 | 웹 `assets/sprites/**` → `Assets/_Project/Art/` (동기화본) + Unity 쪽 `Art/Overrides/`(교체 그림)·`Art/Placeholders/`(내보낸 자리 그림)·`Art/Tiles/` |

- **웹 저장소에는 아무것도 쓰지 않는다.** 골든 내보내기(`tools/golden/export.ts`)도 웹 소스를 상대 경로로 import만 한다. 웹 쪽 tsconfig·설정이 필요하면 이쪽 `tools/tsconfig.json`에서 맞춘다.
- **u0.12.0부터 데이터 원본은 Unity다.** 수치는 `Assets/_Project/Data/*.json`을 직접 고친다(고치는 법: docs/how-to-modify.md).
  - `npm run sync`·`Tools/Sync Data & Art`는 Unity 데이터를 덮어쓰므로 경고 뒤에만 돈다(`--overwrite-unity-data`). `Art/Overrides`·`Placeholders`·`Tiles`는 지우지 않는다.
  - 골든·이식 테스트(Game.Core.Tests)는 `Tests/GoldenData/`의 고정 사본을 읽는다. 일부러 규칙을 바꿀 때만 사본을 갱신한다.
  - 데이터를 고친 뒤 확인: `Tools/Data/Check`(파일·위치·값) → EditMode → `Tools/Bot/Run Bot Set`.
- 마지막으로 가져온 웹 커밋은 `Assets/_Project/Data/SOURCE.txt`에 남는다.

## 2. 폴더 규칙

```
Assets/_Project/
  Scripts/Core/      엔진 비의존 순수 C# (asmdef Game.Core, noEngineReferences: true) ← 웹 src/core 이식
  Scripts/Sim/       엔진 비의존 게임 로직 (asmdef Game.Sim) ← 웹 src/game 이식. 연출·소리는 SimFx 이벤트
  Scripts/Art/       엔진 비의존 코드 그림(textures.ts)·ZzFX·PNG/WAV 굽기 (asmdef Game.Art)
  Scripts/Runtime/   Unity 의존 게임 코드 (U2부터): GameRunner·MapView·ActorView·HandRigView·FxView·CameraRig·InputBridge
  Scripts/Runtime/Debug/  디버그: DebugHud(호스트) · DevConsole(` 콘솔) · PerfMeter — 패널은 UI/Prefabs/Screens/DebugPanel (F1)
  Scripts/Runtime/UI/     uGUI 화면 C# (u0.10~): Core/(UiRoot·UiScreens·ViewBase·UiPool…) · Widgets/·Views/(View = 참조+Set+이벤트) · Presenters/(순수 C#, 값 계산·Sim 연결)
  UI/Prefabs/Widgets/  공용 위젯 프리팹(버튼·칸·줄·카드…) + 변형     UI/Prefabs/Screens/  화면 프리팹 ← 모양의 원본 (에디터에서 직접 고친다)
  UI/UiScreens.asset   화면 ID → 프리팹 + 캔버스 층     UI/UiColors.asset  데이터 색(희귀도·원소)·커서만     UI/Samples/*.asset  미리보기 샘플
  Resources/UiRoot.prefab  캔버스 6층 + EventSystem (씬에는 이것만)
  Fonts/             글꼴(OFL) · Fonts/TMP/ TMP 동적 SDF(Noto Sans KR·Galmuri + OS 대체)
  Resources/Shaders/ SpriteFlash (흰색 채우기)    Resources/WorldConfig.asset  월드 설정 묶음 (프리팹 등록표·Feel·타일·재질)
  World/Prefabs/     월드 프리팹 (Player·Monster·Boss·Loot·Fx_*…) ← 모양의 원본    World/WorldPrefabs.asset  종류 ID → 프리팹 (+ 몬스터·이펙트별 변형)
  Settings/Feel/     FeelSettings(흔들림·히트스톱·숫자·카메라)·AudioMix·HandRigFeel — 손맛 값은 여기 (코드 상수 없음)
  Art/Overrides/     교체 그림 <키>.png (ArtLib 1순위)   Art/Placeholders/  Tools/Art/Export Placeholders 결과   Art/Tiles/  타일·TileSet·Palette
  Scripts/EditorBootstrap/  필수 패키지 지킴이 (Game.PackageGuard, 참조 없음 — manifest에서 빠진 ugui 등을 되살림)
  Scripts/Editor/    에디터 도구 (Game.Editor): 동기화 메뉴, PixelArtImporter, 프로젝트 설정
  Data/              웹 src/data/*.json 동기화본 (직접 수정 금지)
  Art/               웹 assets/sprites 동기화본 (직접 수정 금지, 임포트 설정은 코드)
  Settings/          URP 에셋, PixelArtImport.json(PPU·필터 — 값은 이 파일 하나에)
  Tests/EditMode/    NUnit (asmdef Game.Core.Tests)
  Tests/PlayMode/    입력 테스트 (asmdef Game.PlayMode.Tests, InputTestFixture — 실제 Game 씬, 메모리 세이브)
  Tests/Golden/      TS가 만든 기준 결과 JSON (npm run golden 으로만 갱신)
  Scenes/            Game.unity (게임) · UI_Gallery.unity (UI 미리보기, Tools/UI/Gallery Scene)
  Generated/         코드가 만든 에셋(Textures/*.png, Audio/*.wav — Tools/Bake Generated 또는 simcheck bake, UI/*.png — Tools/UI/Setup)
tools/               sync.mjs · golden/export.ts · unity-test.mjs · paths.json · unity-path.json
docs/                core-map.md (TS ↔ C# 대응표)
```

- **Core는 UnityEngine을 참조하지 않는다** (asmdef `noEngineReferences: true`, 참조는 Newtonsoft.Json뿐). 시간·저장소·로그가 필요하면 인터페이스로 주입한다 (`JsClock`, `ISaveStore`).
- **씬·프리팹은 가능한 한 코드로 생성한다.** 자동 생성물은 `Generated/` 폴더에 둔다.
- **사용자가 에디터에서 직접 고친 파일은 `git diff`로 확인한 뒤 덮어쓰지 않는다.** 생성 코드는 "없으면 만들기"가 기본이다 (예: `CreateBootScene`은 이미 있으면 그대로 둔다).

## 2-1. UI 규칙 (u0.11.0~)

- **프리팹이 원본이다.** 위치·크기·색·장식은 `UI/Prefabs/`에서 고친다. 화면을 코드로 만드는 생성기는 없다(u0.11.0에서 지움). 1회용 도구 `Editor/UiSetup.cs`(TMP 글꼴·기본 스프라이트)만 남았다.
- **View / Presenter 분리**: View(`Views/`·`Widgets/`, MonoBehaviour)는 `[SerializeField]` 참조 + `Set…` 함수 + 이벤트만, 300줄 이하. `transform.Find`·`GameObject.Find`·`new GameObject`·`AddComponent`·Sim 접근 금지. 반복 요소는 템플릿 + `UiPool`. Presenter(`Presenters/`, 순수 C#)는 `UnityEngine.UI`·TMP를 쓰지 않는다.
- 참조가 비면 그 기능만 끄고 경고 한 번(`ViewBase.Has`). 없어도 되는 참조는 `[Optional]`. Inspector의 **Auto Bind**는 이름이 같은 자식을 연결한다.
- 상태 모양은 `UiStateSwitch`(상태별 자식 켜기) + `UiStateLook`(색·투명도). 호버·비활성 모양은 `UiHoverLook`.
- 화면 갈아끼우기 = 새 프리팹에 같은 View를 붙이고 `UiScreens.asset`의 칸만 바꾼다(코드 수정 없음).
- 이름 PascalCase, 계층 깊이 6 이하(중첩 프리팹 안쪽은 따로 셈), 장식 글자는 Raycast Target 끔, 레거시 Text 금지, 투명 글자 금지.
- 확인: `Tools/UI/Validate`(0건이어야 함) · EditMode `UiPrefabTests` · `Scenes/UI_Gallery.unity` · `Tools/UI/Capture Gallery`(세 해상도 PNG).

## 2-2. 월드 규칙 (u0.12.0~)

- 월드 오브젝트는 **프리팹 + 등록표**로 만든다: `WorldConfig.I.Prefabs.Spawn(종류)`·`Monster(id, 기본)`·`FxFor(그림 키)`, 자주 생기는 것은 `FxPool`(PoolItem). `new GameObject`·`AddComponent`는 타일맵 채우기 말고는 쓰지 않는다.
- 프리팹 부품은 `World/Parts/*Parts`(ViewBase: [SerializeField] 참조 + Set). 그림 칸이 비면 코드 그림(ArtLib)을 넣는다.
- 그림 찾는 순서: `Art/Overrides/<키>.png` → `Generated/Textures` → 코드 그림. 피벗은 같은 이름 .json → Placeholders .json → 코드 정의.
- 손맛 값은 `Tune.Feel/Audio/Rig`에서 읽는다. Sim 규칙 값(데미지·확률)은 JSON에. `World.HitstopScale`은 Runtime이 넣고 봇은 1.
- 데이터 다시 읽기(`DataReload`, F5·Tools/Data/Reload)는 정적 초기화를 다시 돌린다. **다시 읽는 형식의 참조 정적 필드는 readonly 금지**(Mono JIT 상수 접기 → 옛 개체 참조 → 에디터 멈춤). 진행 중 상태는 `[KeepOnReload]`. 테스트가 확인한다.
- 확인: `Tools/World/Gallery Scene`(모든 프리팹 + 공격·피격·사망 버튼) · `Tools/Bot/Run Bot Set`(기준과 같아야 함).
- **플레이 정적 상태 (u0.17.1~)**: Domain Reload가 꺼져 있다. Unity 오브젝트·이벤트·진행 카운터를 담는 정적 필드는 `[ResetOnPlay]`(되돌림) 또는 `[KeepOnPlay("이유")]`. 캐시 조회는 `UnityCache.CacheGet`. `StaticStateAuditTests`가 확인한다.

## 2-3. 도구 (u0.13.0~)

- **디버그**: F1 패널, ` 콘솔(`help`). 에디터·개발 빌드만(`DataTools.Allowed`). 콘솔을 여는 동안 게임 입력은 꺼진다.
- **손 리그**: `Tools/Art/Hand Rig Editor` → 저장 = `Data/Overrides/handAnims.json`(원본과 다른 부분만).
- **성능**: `Tools/Perf/Start Recording` → `Tools/Perf/Game GC by Section`(게임 쪽만), 콘솔 `perf <초>`(프레임 전체). 새 매 프레임 코드는 할당하지 않게 쓴다(LINQ·new 목록·문자열 보간 피하기).
- **빌드**: `Tools/Build/Windows (IL2CPP x64)`(모듈 없으면 Mono로) → `ARPG.exe -smoke -batchmode -nographics` → `smoke.json` ok. 빌드는 `Game.unity`를 쓰고 Player Settings(화면 크기 등)는 바꾸지 않는다.
- **패키지**: pull은 에디터를 닫고. 필수 패키지 목록은 `Scripts/EditorBootstrap/RequiredPackages.cs`(asmdef `Game.PackageGuard`, 참조 없음 — 다른 코드가 컴파일 실패해도 돈다). 필수 패키지를 manifest에 추가·변경하면 이 목록도 같이 고친다.
- **런타임 코드에 에디터 전용 API**(`UnityEditor.*`, `alphaIsTransparency` 등)는 `#if UNITY_EDITOR`로 감싼다. `bash tools/simcheck/build-runtime.sh`가 빌드 조건으로 검사한다.

## 2-4. 그림 스타일 (u0.14.0~)

- 기본 = **Cartoon(흑백 잉크 낙서풍)**. 월드 그림은 흑·백·회색만, 색은 이펙트(원소)·피해 숫자·피 얼룩·아이템 등급·유물 포인트에만.
- 찾는 순서: `Art/Overrides` → `Art/Cartoon/**/<키>.png`(Process Cartoon Sources 결과) → 구운 그림 → 코드 그림. 카툰 그림이 없으면 EPX×2 + 잉크 필터(`InkArt`).
- 카툰 그림 크기는 같은 키의 도트 그림 크기에 맞춘다(월드 단위 불변). 원본 시트는 `ArtSource/cartoon/`(Assets 밖), 칸 규칙 `layout.json`.
- 스타일 전환 `GameRunner.SetArtStyle` = 화면만 다시 만든다(Sim 그대로). 새 화면 코드는 `ArtLib.IsCartoon`으로 갈래를 나눈다.
- 잉크 이펙트(u0.15.0~): 값은 `fx.json ink`(`InkRules`), 연출은 `FxView.Ink`(`InkFx`). 가산 블렌드는 심연·폭주 단계만. 적 경고는 항상 내 이펙트 위. 이펙트 설정은 `Settings.Extra`(`FxPrefs`).
- 아이템 아이콘(u0.17.2~): `Runtime/UI/Presenters/CartoonIcons`(찾는 순서·합성), 키 규칙은 `layout.json` 분류 `icons`. 상태 표 `Tools/Art/Item Icon Status` → `docs/art/icon-status.md`.

## 2-5. 연쇄 (u0.16.0~)

- 엔진 `Sim/Cascade/CascadeEngine`(`World.Cascade`), 값 `Data/cascade.json`(한도·상태·변형·반응·드랍), 조합 `Data/combos.json`, 판정·데이터 `Core/CascadeData`.
- 스킬은 `element`·`mods` 칸만 붙이면 연쇄한다(`CastGeneric.OnHit`). 유물은 `uniques.json`의 `relic: true` + `mechanics`. 일반 유니크 풀에서 빠진다.
- 무작위는 전역 rng만. 새 한도는 cascade.json `limits`에. 조합·반응 테스트는 데이터에서 자동으로 늘어난다(`CascadeTests`).
- 밸런스 확인: `Tools/Bot/Cascade Balance`(켬/끔 처치 속도 +40% 이하) → `Tools/Bot/Run Bot Set`. 규칙을 바꿨으면 이유를 적고 `Save As Baseline`.

## 2-6. 무기 형태 (u0.17.0~)

- 형태 원본 `Data/weaponForms.json` → `Tools/Data/Build Weapon Bases`가 `items.json` 무기 바탕을 다시 만든다. 원본 19개 id·수치는 바꾸지 않는다. 손으로 고친 바탕은 `"locked": true`.
- 규칙은 `Core/WeaponForms`(단계·드랍·주력·손), 도감 `Core/WeaponCodex`. 고정 특성은 연쇄 엔진 항목 `implicit:<바탕>`(바쁠 때 양보).
- 형태 차이는 `balance`(고정 특성의 "형태 보정 피해")로 맞춘다. 바탕 DPS는 같은 계열·단계 ±10%(`WeaponFormTests`).
- 쥐는 점 = 형태 시트의 마젠타 점 → `weaponAnchors.json` `cartoon.grips`(`locked` 유지). 확인: `Tools/Capture/Rig Sheets/Weapons (u0.17.0)`.
- 밸런스 확인: `Tools/Bot/Weapon Form Balance`(시험장 처치 시간, 단계 사다리, 연쇄 예산) → `Tools/Bot/Run Bot Set`.

## 2-7. 스킬 오브젝트 상호작용 (u0.18.0~)

- 엔진 `Sim/Interact/InteractEngine`(`World.Interact`), 규칙·상한 `Data/interactions.json`, 태그 `Core/InteractData`. 그리기 `Runtime/Fx/SkillObjectView`, 그림 `Art/InkFxArt`(`ifx_*`, Overrides 우선), 셰이더 `Game/InkTint`.
- 새 규칙 = JSON 한 줄 + `Rules.cs` `case` + `Demo.cs` `case`(테스트가 자동으로 는다). 조합으로 보이려면 combos.json `requires.interactions`.
- 상호작용 한 번 = 연쇄 깊이 +1, 무작위는 전역 rng만, 상한은 오래된 것부터 밀어낸다. 공유 버퍼를 겹쳐 쓰지 않는다(접촉은 다시 불린다).
- 확인: `InteractionTests`·`NewSkillTests`·`RelicMechanicsTests` → 콘솔 `lab`·`interact` → `Tools/Bot/Interaction Balance`(+40% 이하) → `Tools/Perf/Interaction Stress` → `Tools/Bot/Run Bot Set`.

## 2-8. 이펙트 시트 (u0.18.1~)

- 원본은 `ArtSource/cartoon/fx/<시트>.png`, 칸 이름표는 `layout.json` 분류 `fx`(격자, `pivots`로 칸별 피벗).
  - 결과: `Art/Cartoon/fx/fx_<시트>_<칸>.png`. 애니메이션 칸은 `_0`부터 빈 번호 없이 이어진다.
- 런타임에서 찾는 곳은 `Runtime/Fx/FxSheets` 한 곳(`Get`·`Loop`·`Once`·`Fit`). 값은 `fx.json ink.sheets`.
  - 시트가 없거나 효과 품질이 낮음이면 반드시 이전 코드 연출로 돌아가게 쓴다.
- 새 연출에 Sim 이벤트가 필요하면 `SimFx`에 화면 전용 이벤트를 더한다(`Strike`·`SkyDrop`·`Blast`처럼). 무작위·피해·순서는 건드리지 않는다.
- 확인 순서:
  1. `FxSheetTests`
  2. `Tools/Art/Fx Sheet Browser`
  3. `Tools/Capture/Fx Sheets (u0.18.1)`
  4. `Tools/Perf/Fx Sheet Stress`(코드 대비 +10% 이하)
  5. `Tools/Bot/Run Bot Set`

## 2-9. 화면 스타일 규칙 (u0.19.0~)

- 모든 화면 작업은 `docs/art/style-guide.md`를 따른다. 코드 값은 `Runtime/InkStyle.cs`이고, 둘을 같이 고친다.
  - 색: 종이 `#F4F1EA` · 바깥 `#E4DFD4` · 잉크 `#1E1B18`. 강조색은 원소·머플러·위험에만 쓴다.
  - 층: 바깥 < 바닥 번짐 < 바닥 < 바닥 장식 < 발밑 원 < 벽·개체(깊이) < 내 이펙트 < 적 경고 < 월드 글자 < 화면 덮개.
- 카메라 줌은 `FeelSettings.FreeZoom` × 휠 배율(`WheelZoomMin~Max`, 세이브 `Extra.wheelZoom`)이다. 기본 줌의 플레이어 키 6.5~7.5%(u0.19.2, 전에는 9~10%)는 `VisualRuleTests`가 확인한다.
- UI는 다크 그런지(u0.19.2): 판넬·글자 색은 `InkStyle.Dark*`, 실행 중 색은 `InkStyle.ForUi`로 고른다(종이 색을 직접 쓰지 않는다). 9칸 그림 판넬·버튼은 `UiSkin`(그림 키 `ui_*` → 다크면 `ui_dark_*`).
- 전후 비교는 플레이 중 `Tools/Capture/Visual Scenes - Before` → 코드 변경 → `- After`(고정 시드 190190)로 찍는다.

## 2-10. 이펙트 규율 (u0.19.1~)

- 값은 `fx.json` `ink.splat`·`ink.size`·`ink.bigFx`·`ink.cascadeTiers`에 있다.
  - 큰 이펙트는 `FxView.AddBig`(예산 12)로 등록한다.
  - 크기는 `FxView.CapPx`(화면 35%)로 자른다.
- 새 줄 이펙트는 `InkRules.LineFor`에 규칙을 더한다. 외곽선 > 몸통 ≥ 심지이고, `InkDisciplineTests`가 확인한다.
- 피해 숫자 쌓기는 `Fx/NumberStacks`, 합치기 창은 `combat.json` `damageNumbers.mergeWindow`다.
- 이 테스트 어셈블리는 GoldenData 사본을 읽는다. 화면 값 테스트는 `Db.DataDir`를 실제 `Data/`로 바꾼다(FxSheetTests·InkDisciplineTests).

## 2-11. 파밍 (u0.21.0~)

- 세트 `Data/sets.json`(조각·보너스·`ancient` 설정) → `Core/Sets`(`Sets`·`Ancient`). 등급 가중치 `depths.json rarity.set`, 옵션 상한 `affixMul`.
- 유니크 굴림·고대의: `Items.RollUnique`·`UniqueEffects`(굴림 없는 옛 아이템은 기준값). 새 장비 필드는 비면 저장하지 않는다.
- 줍기·쏟아짐 값 `controls.json`(`goldPickupRadius`·`autoPickupRadius`·`dropStagger`), 라벨·빛기둥 `labels.json view`(`shownRank`·`beams`).
- 석판 합성 `blacksmith.json runeUpgrade`(`Blacksmith.UpgradeRune`). 고대 주문은 `runewords.json`에 한 줄 — 같은 슬롯·같은 석판 순서는 하나뿐(`LootU021Tests`).
- 골든 고정 데이터에 없는 파일은 `Db.TryRaw`로 읽는다(없으면 기능이 꺼진다).

## 3. Core 이식 원칙 (U1)

- **동작이 TS와 완전히 같아야 한다.** 리팩터링·개선은 이식이 끝난 뒤 따로. TS 쪽 버그·애매한 동작도 그대로 옮기고 CHANGELOG "발견한 것"에 적는다.
- 숫자는 `double`. JS 규칙이 다른 곳은 `Js` 헬퍼를 쓴다 (`Scripts/Core/Js.cs`):
  - `JsMath.Round`(JS `Math.round`, 반올림 .5는 +∞ 쪽) — C# `Math.Round`(은행가 반올림) 금지
  - `JsMath.Hypot`(V8 알고리즘 그대로), `JsMath.Imul`, `>>>`는 `uint` 캐스팅
  - `JsDict<V>`: JS 객체 키 순서(정수 키 먼저 오름차순, 나머지는 넣은 순서, 지우면 순서에서 빠짐). `Object.entries`·`for...in` 순서가 RNG 소비 순서를 정하므로 `Dictionary` 대신 쓴다
  - `JsSort.Sort`: 안정 정렬 (C# `List.Sort`는 불안정 — 금지)
  - `JsFmt.Num`: 숫자 → 문자열 (JS `String(n)`)
- **RNG(mulberry32)는 비트 단위로 같다.** 호출 순서를 바꾸면 골든이 깨진다. (u0.9.0부터 상태를 32비트로 자른다 — 2^53 전까지는 같은 수열)
- JSON은 Newtonsoft로 **필드 이름 그대로** 읽는다(대소문자 무시). 세이브는 형식·버전·마이그레이션을 그대로 유지해 웹 세이브를 그대로 읽는다. 저장 위치만 `ISaveStore`로 추상화.
- 이름은 C# 관례(PascalCase). 파일·클래스 대응은 `docs/core-map.md`.

## 4. 검증

```bash
cd tools && npm install          # 처음 한 번 (tsx)
npm run sync                     # 웹 → Data/Art 동기화 (에디터 메뉴 Tools/Sync Data & Art 와 같음)
npm run golden                   # 웹 core로 골든 JSON 다시 만들기 → Assets/_Project/Tests/Golden/
npm run unity:test               # 배치 모드 EditMode 테스트, 결과 요약 (에디터가 열려 있으면 에디터 Test Runner/MCP 사용)
```

- 골든 비교: C# 테스트가 같은 입력으로 다시 돌려 **완전히 같은지** 본다 (실수 1e-9 이하 허용, `uid`·시각은 비교하지 않음).
- 웹 데이터를 동기화한 뒤에는 반드시 `npm run golden`도 다시 돌린다 (골든은 데이터에 따라 바뀐다).

에디터 없이 하는 검사 (`tools/simcheck`, Unity 내장 .NET SDK):
```bash
bash tools/simcheck/build.sh                 # Core+Sim+Art 컴파일 → out/simcheck.dll
dotnet out/simcheck.dll <무기> <층> <시드> [초]   # 봇 한 판 (JSON). 무기: kit machete cleaver pickaxe harpoon firearm
dotnet out/simcheck.dll smoke                # Sim 핵심 확인 · preview <층> <시드> <png> · atlas <png> · bake <dir> · zzfx <web.json>
bash tools/simcheck/build-runtime.sh         # Runtime·Editor를 Unity DLL에 대고 컴파일 검사만 (실행은 에디터)
```
(`dotnet` = `<Unity>/Editor/Data/DotNetSdk/dotnet.exe`)

## 5. 토큰 절약 규칙 (Unity 작업 전반)

- `.unity`·`.prefab`·`.asset`·`.meta` YAML은 꼭 필요할 때만 읽는다. 씬·프리팹은 코드로 만든다.
- 웹 저장소는 필요한 파일만 골라 읽는다 (전체 탐색 금지).
- Unity 로그는 오류·경고 줄만 걸러 읽는다: `grep -E "error|Error|Exception|warning CS" Logs/*.log`.
- MCP 조회는 필요한 오브젝트·필드만.
- PC 자원: 무거운 명령은 하나씩. Unity 배치 모드는 `-job-worker-count 4`. 에디터가 열려 있으면 배치 모드를 띄우지 말고 MCP로. ffmpeg는 `-threads 2`. 직접 띄운 프로세스는 끝나면 정리한다.

## 6. 버전 규칙

- 버전은 `u0.x.y` (Unity 전환 단계). u0.1.0 = U0 준비, u0.2.0 = U1 core 이식, 이후 U2(월드·전투) · U3(UI) · U4(마무리).
- 커밋 메시지: `u0.x.y: 한 줄 요약` (한국어). `CHANGELOG.md` 맨 위에 항목(요청 배경 / 바뀐 것 / 구현 메모 / 검증)을 추가한다.
- 사용자는 한국어로 소통한다. 보고도 한국어로.

## 7. 설계 결정 (Unity 전환)

| 버전 | 결정 | 이유 |
|---|---|---|
| u0.1.0 | Unity 6000.6.12f1 + URP 2D, 새 저장소 루트에 프로젝트 | 사용자 결정 (지시서) |
| u0.1.0 | 웹 저장소 로컬 사본은 `../ARPG_web`(origin/main v0.19.1 깨끗한 클론) | 로컬 `../ARPG`는 커밋 안 된 작업이 있는 `wip/v0.14.0` 브랜치라 기준으로 쓸 수 없음 |
| u0.1.0 | PPU 64 (웹 타일 폭 64px = 1 유닛) | 웹 월드 좌표가 타일 단위. 캐릭터 배율·Pixel Perfect는 U2 |
| u0.1.0 | Art 슬라이스는 임포트할 때마다 아틀라스 JSON에서 다시 정함, 스프라이트 ID는 이름 해시 | 동기화본이라 손으로 고칠 일이 없고, 다시 임포트해도 참조가 끊기지 않게 |
| u0.2.0 | Core 런타임 모델은 C# 클래스, 세이브 마이그레이션·느슨한 설정(gamble 등)은 `JObject` | 마이그레이션은 형식 그대로 다뤄야 웹 세이브와 1:1 |
| u0.2.0 | 전역 상태(uid 카운터·전역 RNG·`Date.now`)는 `Items.ResetUid`·`GlobalRng`·`JsClock`으로 테스트에서 고정 | 골든 재현 |
| u0.2.0 | 유물 훅(이름·가치·드랍)은 C#에서 기본으로 켠다 (`Items.SetRelicHooks`) | TS는 relic.ts import 부작용으로 켜지고, 게임은 항상 import한다 |
| u0.2.0 | 골든 비교: 숫자 1e-9, `uid` 무시, 한쪽에만 있는 키는 다른 쪽이 빈 값일 때만 같음 | TS `undefined` 필드 생략 ↔ C# 기본값. 실제 적용은 `replace=false`·도박 결과 기본값뿐 |
| u0.2.0 | 웹 테스트 중 `src/ui`(UiStack)·`src/view/animRules` 대상 3개는 `[Ignore]` | U1 범위 밖. U2·U3에서 해당 계층과 함께 이식 |
| u0.3.0 | Pixel Perfect Camera 기준 960×540(보통)·640×360(크게), PPU 64, Upscale Render Texture | 웹 화면(1280×720 / 줌 1.5 ≈ 853×480)과 비슷한 시야, 도트 선명 |
| u0.3.0 | 바닥 = Isometric Tilemap(칸 1×0.5), 벽·장식·액터 = SpriteRenderer + SortingGroup. 그리는 순서는 웹 depthOf × 8 = sortingOrder (URP 2D 정렬 축 Custom (0,1,0)은 같은 순서일 때만) | 웹과 같은 정렬 결과. 좌표 변환은 `Runtime/Coords.cs` 한 곳 |
| u0.3.0 | 웹 칸 (x,y) → 등각 칸 (−y,−x). 남는 오프셋은 칸 (0,0) 중심으로 한 번 맞춘다 | Unity 등각 칸 축과 웹 타일 축의 방향 차이 |
| u0.3.0 | 갱신은 가변 dt, World가 0.05로 자른다 (웹과 같음) | |
| u0.3.0 | 입력 = Input System 액션 맵을 keybinds.json + 사용자 지정에서 실행 중에 만든다 (`InputBridge`) | 키 다시 지정이 데이터 그대로 |
| u0.3.0 | 세이브 = `persistentDataPath/saves/<키>.json`, 원자적 쓰기 + `.bak` 1개 (`Sim/FileSaveStore`). 웹 세이브 가져오기는 개발 메뉴(U3) | 웹과 같은 키·같은 JSON |
| u0.3.0 | 그림: 코드 그림은 Game.Art가 웹과 같은 그리기 명령으로 그려 실행 중 Texture2D로. 도트 그림은 Art/ PNG+JSON을 직접 잘라 Sprite로 (빌드는 StreamingAssets 사본, U4) | 임포트 설정에 기대지 않아 에디터·빌드가 같은 픽셀 |
| u0.3.0 | 좌우 반전: 몸은 SpriteRenderer.flipX 하나, 무기·보조구는 왼쪽 위 피벗 + x배율 −S 하나. 배율 부호와 flipX를 섞지 않는다 | 웹 v0.19.1 이중 반전 버그 재발 방지 |
| u0.3.0 | 흰색 번쩍임 = `Game/SpriteFlash` 셰이더 + MaterialPropertyBlock | SpriteRenderer.color는 곱하기라 흰색 채우기가 안 됨 |
| u0.3.0 | 최적화는 U4까지 하지 않는다 | 지시서 |
| u0.3.0 | view·HandRig는 U2, ui는 U3, 디버그 HUD는 `Runtime/Debug/` | 지시서 |
| u0.3.0 | U3 UI는 UI Toolkit, 월드 글자는 TextMeshPro (지금은 TextMesh — blocked #2) | 지시서 |
| u0.3.0 | 글꼴: Noto Sans KR · Galmuri(OFL)를 `Assets/_Project/Fonts/`에 라이선스와 함께, 못 받으면 시스템 글꼴 + blocked.md | 지시서 |
| u0.3.0 | 손 리그 조정값 덮어쓰기는 `Assets/_Project/Data/Overrides/handAnims.json` | 동기화본(Data/)을 직접 고치지 않으려고 |
| u0.3.0 | 봇은 판마다 `World.MathRandom`(연출용 무작위)도 다시 시드 | 같은 프로세스에서 다시 돌려도 같은 결과 |
| u0.4.0 | 함정·오브젝트·발굴·우클릭 그림은 Runtime이 Sim 상태를 매 프레임 읽어 다시 그린다 (`HazardView` + `Gfx` 즉시 모드 메시) | Sim에 엔진 의존을 넣지 않으려고 |
| u0.4.0 | 환경음은 4초 반복 클립을 미리 계산 (LFO·웅웅 주파수를 4초 주기에 맞춤) | WebAudio 그래프를 그대로 옮기지 않고 이음매 없이 |
| u0.4.0 | 웹 봇은 웹 저장소가 아니라 별도 복제본에서 돌린다 | 웹 저장소에 node_modules·dist를 만들지 않으려고 |
| u0.5.0 | UI 자산은 `Resources/UiAssets.asset` 하나로 찾는다 (에디터 `UiAssetsBuilder`가 `UI/**`를 모아 자동 갱신). PanelSettings는 실행 중 코드로 (기준 1280×720) | 씬에 참조를 걸지 않고, 웹 #ui-root와 같은 좌표 |
| u0.5.0 | 미니맵 로직(밝히기·아이콘)은 Sim `MinimapModel`, 그리기는 텍스처 + Painter2D | 헤드리스 테스트 가능 |
| u0.5.0 | CSS 그라데이션은 단색 섞기, conic(재사용)은 Painter2D 부채꼴, HTML은 리치 텍스트 태그 | USS에 없는 기능 |
| u0.6.0 | 아이템 아이콘은 Game.Art가 web icons.ts와 같은 Canvas2D 명령으로 그린다 (`Ctx2D`). 글자는 UI Label로 겹친다 | 엔진 비의존 + 같은 그림, 글꼴은 엔진에 맡김 |
| u0.6.0 | 장착 규칙은 Sim `EquipRules` (UI ItemBoard와 바닥 장착·테스트가 공유) | 헤드리스 테스트 |
| u0.7.0 | 베이스캠프는 씬 전환 없이 같은 Boot 씬에서 UI 화면으로 (`GameRunner.GoTown` ↔ `Depart`) | 씬을 코드로 하나만 유지, 세션 정리는 TearDown 한 곳 |
| u0.7.0 | 튜토리얼 대상은 웹 CSS 선택자를 UI Toolkit 클래스 조회로 바꿔 찾는다 | tutorials.json을 그대로 쓰려고 |
| u0.7.0 | 웹 세이브 가져오기 = `persistentDataPath/import/v3.json`(localStorage 값 그대로) → 기존 LoadProfile 마이그레이션 | 형식 변환 코드를 따로 두지 않으려고 |
| u0.8.0 | 패리티 기준표는 `docs/parity.md` 하나 (웹 버전별 기능 → Unity 상태·확인 방법·차이) | 다음 작업자가 빠진 기능을 한 곳에서 보도록 |
| u0.8.0 | 연출 풀링은 `FxPool`(스프라이트·월드 글자)만. 자식·부품이 붙은 오브젝트는 풀에 넣지 않고 지운다 | 동작을 바꾸지 않는 범위에서 가장 많이 생기는 것만 |
| u0.8.0 | 빌드 = `Editor/BuildScript` (IL2CPP x64, 실패 시 Mono + 이유 기록), Data·Art는 빌드 때만 StreamingAssets로 복사 후 삭제, 출력 `Build/`(커밋 안 함) | 동기화본을 두 벌 커밋하지 않으려고 |
| u0.8.0 | 빌드 자동 확인 = 실행 인자 `-smoke`(봇 5판 + 원정 5초 + 복귀) · `-botcompare`, 세이브는 메모리 | 실제 세이브를 건드리지 않고 같은 실행 파일로 확인 |
| u0.9.0 | TS 이식 버그 5개는 Unity 쪽에서만 고친다. 바뀐 골든 케이스는 `Tests/Golden/Unity/<module>.unity.json`("Unity 기준", 테스트 이름 `[Unity기준]`), 새 동작은 `UnityBasisTests` | 웹 골든은 계속 `npm run golden`으로 갱신하고, 의도한 차이만 따로 보이게 |
| u0.9.0 | rng 상태는 32비트로 자른다 (2^53 전까지 웹과 비트 단위로 같음) | 세이브에 rng 상태가 없어 호환 영향 없음 |
| u0.8.0 | 플랫폼 기능은 `IPlatformServices`(업적·통계·클라우드) + `NullPlatformServices`. 세이브 폴더 `saves/*.json`이 Steam Auto-Cloud 패턴 하나로 맞는다 | Steamworks 패키지 없이 자리만 |
| u0.10.0 | UI Toolkit → uGUI(Canvas) + TextMeshPro 전환. Canvas Scaler 1920×1080 Match 0.5, 캔버스 6층(HUD·패널·모달·툴팁/끌기·알림·튜토리얼, 정렬 10~60), EventSystem + InputSystemUIInputModule | 사용자 결정: 에디터에서 직접 수정 |
| u0.10.0 | 좌표: 웹 px × 1.5 = 캔버스 단위 (`UiRoot.K`) | 웹 1280×720 ↔ 기준 1920×1080 |
| u0.10.0 | TMP 글꼴 = Noto Sans KR·Galmuri 동적 SDF + OS 대체(Segoe UI Symbol·Historic·Emoji, 맑은 고딕) | 룬·상형 문자·기호 글자가 빠지지 않게 |
| u0.10.0 | 월드 글자 = TextMeshPro(`WorldText`), 피해 숫자는 FxPool | blocked #2 풀림 |
| u0.11.0 | UI = 프리팹이 원본, View/Presenter 분리, 이름 찾기 제거, 실행 중 테마 없음(UiTheme → UiColors: 데이터 색·커서만) | 사용자 결정: 보기 변경 쉽게 |
| u0.11.0 | 프리팹은 1회용 생성기로 굳힌 뒤 생성기 삭제. 앞으로 프리팹만 고친다 | 원본이 두 곳이면 어긋난다 |
| u0.11.0 | 샘플 데이터 = `UI/Samples/*.asset`(UiSample: 문서 줄·개수·비율), 프리팹 편집 중 Preview Sample은 저장 때 되돌린다 | 프리팹에 샘플 값이 남지 않게 |
| u0.12.0 | 데이터 원본 = Unity. sync는 경고 + `--overwrite-unity-data`, 골든은 `Tests/GoldenData/` 고정 사본 | 사용자 결정(지시서): 에디터에서 수치를 고친다 |
| u0.12.0 | 월드 = 프리팹(`World/Prefabs`) + 등록표(`WorldPrefabs.asset`) + 부품 컴포넌트, `Resources/WorldConfig.asset`이 묶음 | UI와 같은 방식: 모양은 에디터, 코드는 값만 |
| u0.12.0 | 손맛 값 = `Settings/Feel/*.asset` (기본값 = 이전 코드 상수). Sim은 `World.HitstopScale` 하나만 받고 봇은 1 | Sim·봇 결과를 바꾸지 않고 손맛만 조정 |
| u0.12.0 | 그림 교체 = `Art/Overrides/<키>.png` 1순위, `Tools/Art/Export Placeholders`로 같은 크기 자리 그림 | 코드 그림 키를 그대로 파일 이름으로 |
| u0.12.0 | 바닥 = Tile 에셋 + `TileSet.asset`(바이옴 → 타일 4장 + 벽), Placeholders 그림을 쓴다 | 팔레트로 칠하거나 그림만 바꿔 끼우기 |
| u0.12.0 | 데이터 다시 읽기 = 정적 초기화 재실행, 대상 형식의 참조 정적 필드는 readonly 아님 + `[KeepOnReload]` | Mono가 readonly 정적 참조를 상수로 접어 재실행 때 에디터가 멈췄다 |
| u0.12.0 | Sim 600줄 넘는 파일은 partial로 나눈다 (World·SkillRunner) | 한 파일을 다 읽지 않고 고치게 |
| u0.12.0 | 봇 결정성 검사는 에디터 안 `Tools/Bot/Run Bot Set`(id 카운터 초기화) | 같은 프로세스에서 다시 돌려도 같은 결과 |
| u0.13.0 | 디버그 HUD = uGUI 프리팹 + View/Presenter, 콘솔은 순수 C# `DevConsole` | UI 규칙(u0.11)과 같게, 명령은 테스트 가능하게 |
| u0.13.0 | ADD 블렌드 = `Game/SpriteAdd` 재질 + `FxBlend`(원래 재질 기억), 기본 켬 | 플레이 중 끄고 켤 수 있게 |
| u0.13.0 | 줌 펀치는 구현하되 기본 끔 | 확대 순간 도트 폭이 고르지 않다(지시서 조건) |
| u0.13.0 | PlayMode 입력 테스트 = InputTestFixture + 실제 Game 씬 + `GameRunner.MemorySaves` | 실제 입력 경로를 그대로, 세이브는 건드리지 않게 |
| u0.13.0 | 성능은 PlayerLoop만 잰다(`Tools/Perf`) | 에디터 자체 할당이 섞이면 판단할 수 없다 |
| u0.13.0 | 빌드는 `Game.unity`, Player Settings는 사용자 값 유지 | 옛 Boot.unity 빌드는 멈췄고, 화면 설정 덮어쓰기는 사용자 편집을 지웠다 |
| u0.16.0 | 연쇄 = 대기열 엔진(프레임당 64, 깊이 8, 자식 4, 같은 대상 0.12초, 프레임 피해 상한), 무작위는 전역 rng | 무한 연쇄·프레임 폭주를 막고 봇·테스트가 결정적이게 |
| u0.16.0 | 유물 = `unique` 등급 + `relic: true`(표시 "유물", 색 키 `relic`) | 세이브·골든 형식을 바꾸지 않고 드랍 경로만 나눈다 |
| u0.16.0 | 반응은 들어오는 원소 상태를 더해 먼저 판정 | 기존 독성 폭발이 독+불을 먼저 지워 역병 불꽃이 막혔다 |
| u0.16.0 | 조합 발견은 `Profile.Combos`, 비어 있으면 저장 안 함 | 웹 세이브와 같은 모양 유지 |
| u0.16.1 | 머리 위 높이 = 보이는 윗변(월드 단위) 고정값, 몸 세로 이동만 따라감 | 카툰 PPU·투명 여백·프레임 교체로 바가 뜨고 튀었다 |
| u0.16.2 | 카툰 몸통 = 한 벌(body_index.json) 같은 배율·같은 발 기준선, 프레임 수 자동, 걷기 = 거리 기반 | 그림마다 칸 수·크기가 달라도 크기가 튀지 않고 발이 미끄러지지 않게 |
| u0.16.2 | 손·얼굴·머플러 위치 = 처리 때 잰 몸 기준점(키마다), 고침은 Overrides/bodyAnchors.json. 표정 = playerFaces.json(연출만) | 그림이 바뀌면 다시 재기만 하면 되고 코드 상수가 없게 |
| u0.16.1 | 카툰 손 = 무기를 들면 주먹을 쥐는 점에, 무기 각도 회전 + 왼쪽 반원 y배율 −1, 늘 무기 위 | 옆에서 본 손 그림이 무기 방향과 따로 놀았다 |
| u0.17.0 | 무기 = 형태(weaponForms.json) × 단계 4, 바탕은 생성기가 만든다. 원본 19개 id·수치 고정 | 세이브·골든 호환을 지키면서 100종 |
| u0.17.0 | 형태 밸런스 = 시험장 처치 시간 + 고정 특성의 보이는 "형태 보정", 바탕 DPS는 계열·단계 규칙 그대로 | 실제 판은 사망 잡음이 커서 비교할 수 없었고, 숨은 수치 조정은 단계 규칙을 깬다 |
| u0.17.0 | 고정 특성 = 연쇄 엔진 항목(새 트리거 nth·crit·block), 엔진이 바쁘면 양보 | 연쇄 예산(대기열·프레임 피해 상한)을 넘지 않게 |
| u0.17.0 | 쥐는 점 = 그림의 마젠타 점(분홍빛 포함), 없으면 손잡이 비율 기본값, locked는 유지 | 그림을 바꿔도 다시 처리만 하면 되게 |
| u0.17.1 | Domain Reload 끔 유지, 정적 상태는 `[ResetOnPlay]`/`[KeepOnPlay]` + 플레이 시작 `PlaySession.ResetAll`, 캐시 조회는 `UnityCache.CacheGet` | 빠른 플레이 진입을 지키면서 사라진 오브젝트를 쥐지 않게. 감사 테스트가 빠진 표시를 잡는다 |
| u0.17.2 | 카툰 아이템 아이콘 = 시트 그림(격자 배정) · 무기는 무기 그림 자동 회전 · 석판은 석판+문양 합성 · 등급 테두리, 도트는 코드 아이콘 그대로 | 그림 그릴 수를 줄이고(무기 113개 자동) 칸 배정이 덩어리 수에 흔들리지 않게 |
| u0.18.0 | 스킬 오브젝트 = Sim `SkillObject` + 태그(오브젝트 13 · 원소 8), 규칙은 JSON(`interactions.json`), 결과는 `Rules.cs` | 규칙·수치는 데이터로, 동작은 테스트 가능한 Sim에 |
| u0.18.0 | 상호작용 = 연쇄 깊이 +1 · 같은 쌍 0.5초 · 프레임 24 · 종류별 상한(오래된 것부터 밀어냄) | 회오리 합체·전도 같은 되먹임이 폭주하지 않게, 연쇄 예산과 같은 틀 |
| u0.18.0 | 이펙트 그림 = 흑백 한 장 + `Game/InkTint`(흰색→원소 색, 검정 유지), 없으면 `InkFxArt` 코드 그림 | 원소마다 그림을 따로 그리지 않고 시트가 없어도 돌아가게 |
| u0.18.0 | 상호작용 실험실 = 게임 안 콘솔 `lab <A> <B>` | 월드 갤러리 씬에는 Sim이 없어 실제 규칙을 일으킬 수 없다 |
| u0.18.0 | 밸런스 비교에서 600초 시간 초과(봇이 길을 못 찾음) 판은 짝째 빼고 보고서에 적는다 | 한 판이 평균을 뒤집어 판정을 흐렸다(+73% → 정상 짝 +27%) |
| u0.18.1 | 이펙트 = 흑백 시트 칸(격자 배정) + `InkTint`, 크기는 코드 그림 월드 폭에 맞추고 낮은 품질·그림 없음은 코드 연출 | 시트를 바꿔도 화면 크기·판정이 흔들리지 않고 그림이 없어도 돈다 |
| u0.18.1 | 낙뢰·떨어지는 것·폭발 연출은 화면 전용 SimFx 이벤트로 | Sim 결과(봇·골든)를 그대로 두고 그림만 바꾸려고 |
| u0.19.0 | 화면 스타일 규칙 한 곳(`style-guide.md` ↔ `InkStyle`), 맵 바깥 = 진한 종이, 벽 = 낮고 이웃 쪽 테 없는 잉크 블록 | 벽·바닥이 캐릭터보다 눈에 띄고 검은 바깥이 종이 느낌을 깼다 |
| u0.19.0 | 카툰 카메라는 매 프레임 화면 칸 전체 + 좁은 화면은 세로를 늘림 | Pixel Perfect를 끈 뒤 잘린 rect가 남아 위아래 검은 띠가 생겼다 |
| u0.19.1 | 큰 이펙트 예산 12 + 화면 35% 상한 + 대상당 숫자 3줄, 반응 이름은 월드에 띄우지 않음 | 연쇄가 커지면 덩어리·숫자가 캐릭터를 덮어 무엇이 일어나는지 읽히지 않았다 |
| u0.19.2 | UI = 다크 그런지(어두운 돌·청동 테·양피지 글자·세리프 제목), 월드는 흑백 잉크 그대로. 프리팹 색은 `Tools/UI/Apply Dark Grunge Look`, 실행 중 색은 `InkStyle.ForUi`·`UiRarity`, 그림은 `ui_dark_*`(`ArtLib.UiKey`) — 없으면 코드 상자 | 사용자 결정: 몬스터·캐릭터 스타일은 좋고 UI는 어두운 ARPG 분위기로. 종이 UI 변환은 되돌릴 수 있게 남김(`Backups/ui-paper-u0.19.2`) |
| u0.19.2 | Canvas Scaler = Expand(기준 1920×1080보다 작아지지 않음), 적 경고 영역 안의 플레이어만 경고 위 층(`InkStyle.PlayerOverWarn`) | Match 0.5는 좁은 화면(1.41:1)에서 캔버스 폭이 1710이 돼 패널이 잘렸다. 경고 빗금이 겹치면 플레이어가 사라졌다 |
| u0.20.0 | 베이스캠프 = 걷는 마을(`Runtime/TownWalk`, 값·자리 `Data/town.json`, 그림 `npc_<id>`·`town_<id>` 없으면 회색 몸 그림) + 제목 화면(`title`, 처음 한 번) + 시설 창 왼쪽·창고 오른쪽. 설계 `docs/design/ux-polish-u0.20.md`, 그림 목록 `docs/reports/ui-audit-u0.19.2/resources-u0.20.md` | 시작 화면이 UI 덩어리였다. 장르 관례(걸어가서 말 걸기 · 출발은 장소 · 왼쪽 상대/오른쪽 나)로 게임처럼. 화면 전용이라 Sim·봇 영향 없음 |
| u0.21.0 | 파밍 = 고전 핵앤슬래시 관례(평소 이름 표시 · 등급별 빛기둥 · 쏟아짐 · 석판 3→1 합성 · 고대 주문 30 · 세트 `set` · 고대의 ×1.3 · 유니크 ±15% · 깊이별 옵션 상한). 새 규칙은 `sets.json`·`depths.json` 새 칸이 있을 때만 켜진다. 설계 `docs/design/loot-u0.21.md` | 사용자 결정: 줍기가 불편하고 룬·룬워드·세트 파밍 경험을 원함. 골든 고정 데이터에는 새 칸이 없어 골든·RNG가 그대로 |
