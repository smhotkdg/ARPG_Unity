# 변경 이력 (CHANGELOG)

Unity 전환 저장소의 버전별 변경 내역입니다. 버전은 `u0.x.y`(Unity 전환 단계)를 씁니다.
각 버전에는 **요청 배경**, **바뀐 것**, **구현 메모**(판단한 것), **검증**을 적습니다. 규칙은 [AGENTS.md](AGENTS.md).

---

## [u0.2.0] — 2026-12-07 — core C# 이식 (U1)

### 요청 배경
- 웹 `src/core/*.ts`(v0.19.1, `604f0cb`) 전체와 `src/view/handAnims.ts`의 순수 부분을 C#으로 옮기고, 웹과 같은 결과를 내는지 골든 데이터로 확인한다.

### 바뀐 것
- **Core C#** (`Assets/_Project/Scripts/Core/`, asmdef `Game.Core`, 엔진 참조 없음): 웹 core 35개 모듈 + handAnims → C# 35개 파일, 약 5,400줄. 대응표는 [docs/core-map.md](docs/core-map.md).
  - `Js.cs`: JS 동작 흉내 — `Math.round`(0.5 올림), int32/uint32 연산·`Math.imul`, 안정 정렬(`JsSort`), `toFixed`(`JsFmt`), `Date.now`(`JsClock`), 범위 밖 배열 접근(`JsList.At`).
  - RNG(mulberry32)는 비트 단위로 같다. 숫자는 전부 `double`.
  - JSON은 Newtonsoft, 세이브 위치는 `ISaveStore`(`MemorySaveStore` 포함). 세이브 형식·버전·마이그레이션은 웹과 같다.
- **골든 데이터:** `tools/golden/export.ts`(`npm run golden`)가 웹 core를 import만 해서 고정 시드·고정 입력으로 돌린 결과를 `Assets/_Project/Tests/Golden/<모듈>.json` 18개로 저장 (총 **2,409건**: rng 9 · iso 49 · items 1302 · stats 159 · skills 80 · runewords 11 · inventory 20 · mapgen 51 · pathfinding 10 · labels 121 · progression 300 · gamble 12 · relic 60 · economy 10 · dig 173 · save 20 · handAnims 15 · misc 7).
- **골든 비교 테스트:** `Tests/EditMode/Golden/` — 같은 시나리오를 C#으로 돌려 JSON 단위로 비교 (`Golden.<모듈>.<건>` 2,409개 + 건 목록 일치 1개).
- **웹 테스트 이식:** `tests/*.test.ts` 26개 → `Tests/EditMode/Ported/` NUnit 289개 (통과 286, 범위 밖이라 건너뜀 3).
- **문서:** `docs/core-map.md`, AGENTS.md 현재 버전·결정 기록.

### 구현 메모 (판단한 것)
- **골든 비교 규칙:** 숫자는 절대 1e-9 또는 상대 1e-12 안이면 같다(큰 수의 골드·시각 때문). `uid` 키는 무시. 한쪽에만 있는 키는 다른 쪽이 빈 값(null·false·0·""·[]·{})일 때만 같다고 본다 — TS는 `undefined` 필드를 JSON에서 빼고, C#은 기본값이 있는 필드를 쓰기 때문. 실제로 이 규칙이 쓰인 곳은 진행 선택지의 `replace=false`(753건)와 도박 결과 기본값(`jackpot/items/runes/gold/crystals`, 각 11건)뿐이라 다른 차이를 가리지 않는다.
- **유물 훅은 C#에서 기본으로 켠다.** TS는 `relic.ts`를 import해야 items.ts의 유물 이름·가치·드랍 훅이 켜지는데, 게임 본편은 항상 import한다. 골든 내보내기도 relic.ts를 import한 상태로 뽑았다. 끄려면 `Items.SetRelicHooks(false)`.
- **전역 상태 고정:** 골든 내보내기는 `Date.now = 1.7e12`, 시나리오마다 전역 rng를 `1.7e12`로 다시 시드, uid 카운터 초기화. C#은 `G.Prepare()`가 같은 일을 한다.
- **이름 충돌로 바꾼 이름:** `gamble→DoGamble`, `salvage→DoSalvage`, `needleZone→NeedleZoneFor`, `inv.items()→AllItems()` 등 (core-map.md).
- **웹 테스트 중 3개는 건너뜀(Ignore):** `controls.test.ts`의 UiStack(ESC) 1개 — `src/ui`; `v018.test.ts`의 공격 중 방향 고정·우클릭 자세 표 2개 — `src/view/animRules`. 둘 다 U1 범위(core + handAnims 순수 부분) 밖이라 U2·U3에서 해당 계층과 함께 옮긴다.
- **`synthesize(p, id, { chance: () => false })` 테스트:** C# `Rng`는 상속 스텁을 두지 않아, 첫 값이 0.99 이상인 시드를 찾아 같은 효과를 냈다.
- **economy-exploit 표**는 `TestContext`로 출력한다 (웹은 `console.table`). 값은 웹과 같다(최대 25%/50%/28%/49% 등, 이득 순환 없음).
- **커밋은 지시서의 묶음 1~6 순서로 나눴지만,** 작업 중에는 묶음마다 커밋하지 못하고 마지막에 한꺼번에 검증했다. 묶음 커밋은 파일을 묶은 것이고, 중간 커밋 하나만 받으면 컴파일되지 않을 수 있다(서로 참조). 검증은 마지막 커밋 기준.

### 검증
- 골든 비교 2,409건 전부 통과 (C# ↔ TS 결과 동일).
- 이식한 웹 테스트 286개 통과, 0 실패, 3 건너뜀.
- Unity 배치 모드 EditMode(`npm run unity:test`, `-job-worker-count 4`): 전체 2,699 · 통과 2,696 · 실패 0 · 건너뜀 3 (87초).
- `Game.Core.asmdef`의 `noEngineReferences: true` 유지, Core에서 `UnityEngine` 사용 없음.

---

## [u0.1.0] — 2026-12-07 — Unity 프로젝트 준비 (U0)

### 요청 배경
- 웹 프로토타입(v0.19.1)을 Unity로 전환. 이번 단계는 프로젝트 준비(U0)까지.

### 바뀐 것
- **Unity 프로젝트** (저장소 루트, 6000.6.12f1): Universal RP 17.6, 2D Sprite·Tilemap(+Extras, 아이소메트릭 타일 규칙), Input System 1.20, Test Framework 1.8, Newtonsoft JSON 3.2.
- **URP 2D:** `Settings/URP-2D.asset` + `URP-2D-Renderer.asset`(2D 렌더러)을 그래픽·품질 설정 전체에 지정. 에디터 기본 모드 2D. 메뉴 `Tools/Setup/Project`(배치 모드 `-executeMethod Game.EditorTools.ProjectTools.SetupProject`).
- **폴더 구조:** `Assets/_Project/{Scripts/Core,Runtime,Editor, Data, Art, Settings, Tests/EditMode, Tests/Golden, Scenes}`.
  - `Game.Core` asmdef: `noEngineReferences: true`, 참조는 Newtonsoft.Json뿐.
  - `Game.Core.Tests` asmdef: EditMode NUnit.
- **Boot 씬:** 코드로 생성 (직교 카메라 1개, 이미 있으면 덮어쓰지 않음), 빌드 목록에 등록.
- **동기화:** `tools/sync.mjs` — 웹 `src/data/*.json` → `Data/`, `assets/sprites/**` → `Art/`. 내용이 바뀐 파일만 복사, 웹 커밋 해시를 `Data/SOURCE.txt`에 기록. 웹에서 사라진 파일은 목록만(`--prune`으로 삭제). 에디터 메뉴 `Tools/Sync Data & Art`.
- **PixelArtImporter (AssetPostprocessor):** `Art/` PNG는 Sprite · Point 필터 · 압축 없음 · Mip 없음 · PPU 64 · Clamp · NPOT 그대로. 설정 값은 `Settings/PixelArtImport.json` 하나.
  - 자동 슬라이스: TexturePacker 해시 JSON(`chibi.json`·`player.json`·`hands.json`, 발 위치 `foot`를 피벗으로) · 회전본 띠(`weapons32.json`의 `cell`·`dirs` → `*_rot32.png` 32칸) · JSON 없는 `*_rot.png`는 정사각형 띠(16칸).
  - 스프라이트 ID는 이름 해시로 고정 — 다시 임포트해도 참조가 끊기지 않는다.
- **문서:** `AGENTS.md`(관계·폴더·이식 원칙·토큰 절약·버전 규칙), `README.md`(두 저장소 배치·도구), 이 파일.
- **도구:** `tools/package.json` (`npm run sync` · `golden` · `unity:test`), `tools/unity-test.mjs`(배치 모드 테스트 → XML 요약).

### 구현 메모 (판단한 것)
- **웹 저장소 경로를 `../ARPG_web`으로 했다.** 로컬 `../ARPG`는 `wip/v0.14.0` 브랜치에 커밋 안 된 변경(core/save·stats·types, data/affixes 등)이 있어 기준(v0.19.1)과 다르다. 그 작업을 건드리지 않으려고 origin/main(v0.19.1, `604f0cb`)을 `../ARPG_web`에 따로 클론했다. `../ARPG`에는 아무것도 쓰지 않았다(`git fetch`로 원격 참조만 갱신됨).
- **PPU 64:** 웹은 월드 좌표가 타일 단위이고 타일 폭이 64px(`TILE_W`). 캐릭터 배율(웹 1.5배·선명 모드 4/3)과 Pixel Perfect Camera는 U2에서 정한다.
- **URP 2D 렌더러는 URP 메뉴와 같은 내부 함수(`Renderer2DMenus.CreateRendererAsset`)를 리플렉션으로 불러 만든다.** `CreateInstance`만 쓰면 기본 머티리얼·후처리 데이터 참조가 비어 있을 수 있다. 실패하면 `CreateInstance`로 대신한다.
- URP가 `Assets/UniversalRenderPipelineGlobalSettings.asset`·`DefaultVolumeProfile.asset`을 루트에 자동으로 만든다(URP 기본 위치라 그대로 둠).

### 검증
- 배치 모드로 프로젝트 열기·컴파일·설정 실행: 오류 없음.
- 배치 모드 EditMode 테스트: 1/1 통과 (`npm run unity:test`).
- 동기화: 288개 복사, 두 번째 실행은 0개 복사(같음 288).
- 슬라이스: `chibi.png` 30칸(발 피벗), `machete_rot32.png` 32칸 확인 (.meta).
