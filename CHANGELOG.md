# 변경 이력 (CHANGELOG)

Unity 전환 저장소의 버전별 변경 내역입니다. 버전은 `u0.x.y`(Unity 전환 단계)를 씁니다.
각 버전에는 **요청 배경**, **바뀐 것**, **구현 메모**(판단한 것), **검증**을 적습니다. 규칙은 [AGENTS.md](AGENTS.md).

---

## [u0.21.0] — 2026-12-21 — 고전 핵앤슬래시식 파밍: 드랍 연출 · 줍기 개편 · 석판 합성 · 고대 주문 30 · 세트 장비 · 고대의 · 수치 굴림

### 요청 배경
- 아이템 줍기가 여전히 불편하다. 고대 석판(룬)·고대 주문(룬워드)을 살려 고전 핵앤슬래시(룬·룬워드·세트·전설 빛기둥) 파밍 경험을 바탕으로, 장비 클릭 줍기도 그 계열 관례로 다시 만든다. 이름·조합·그림은 이 게임 것(고대 문명·발굴)으로.
- 설계 `docs/design/loot-u0.21.md`(1~4단계)를 순서대로 진행했다.

### 바뀐 것
- **줍기**: 평소에는 마법·홈 달린 흰 장비·해독 노트까지 이름이 늘 보인다(전에는 레어 이상만, 나머지는 커서를 대야 보였다). 홈 없는 흰 장비·골드는 커서를 대면. 더미 접기는 8개부터(전 4). 클릭하면 손이 닿는 거리(1.6타일)에 들어오는 순간 멈추지 않고 줍는다. 골드 줍기 반경 1.0 → 1.8, 석판·해독 노트 자동 줍기 0.9 → 1.6.
- **드랍 연출**: 석판·유니크 이상은 평소에도 빛기둥(등급별 높이) + 바닥 빛. 대박(유물·고대 주문·상급 석판·고대의)은 굵고 번진 기둥, 더 높이 튀고 새 소리 `dropGreat`. 보스·고블린·정예 드랍은 하나씩 쏟아지고 좋은 것이 마지막(`controls.json dropStagger`). 미니맵에 석판 따로(주황 마름모).
- **석판 합성**(정비 작업대): 같은 석판 3개 → 다음 순번 1개, 실패 없음. 비용은 등급별 골드(+ 중급·상급은 심연 파편), `blacksmith.json runeUpgrade`. 운에 거는 "석판 맞추기"(도박)는 그대로.
- **고대 주문 11 → 30**: 모든 장비 슬롯(허리띠 제외)에 2개 이상. 효과는 이미 있는 능력치만.
- **세트 장비**(새 등급 `set`, 초록): 6세트 × 3~4조각, 2·3·4개 보너스(`Data/sets.json`, `Core/Sets`). 1층 2세트 · 2층 +2 · 3층 +1 · 4층 +1. 툴팁에 세트 목록(입은 조각 ●)·열린 보너스·조각 수치 범위.
- **같은 이름, 다른 수치**: 유니크 효과(3 이상 수치)가 기준값 ±15%로 굴려진다. 유니크·세트의 4~10%(층별)가 **고대의**(모든 고유 수치 ×1.3). 2층부터 마법·레어 옵션 상한이 올라간다(×1.1 / 1.2 / 1.3, `depths.json affixMul`).

### 구현 메모
- 세이브: 새 필드 `setId`·`ancient`·`uRolls`·`ilvl`은 비면 저장하지 않는다. 옛 유니크(굴림 없음)는 기준값 그대로.
- 골든: 새 규칙은 `sets.json`(세트·고대의·굴림)과 `depths.json`의 새 칸이 있을 때만 켜진다. 골든 고정 데이터(`Tests/GoldenData`)에는 없어 기존 골든·RNG 소비가 그대로다(`Db.TryRaw`: 없는 파일은 null, 세트 가중치 0이면 등급 후보에서 빠짐).
- 줍기 순위 `PICK_RANK`에 `relic`(9)·`set`(8) 추가 — 유물이 순위 1(흰 장비)로 떨어져 라벨이 숨던 문제도 같이 고쳤다.
- 빛기둥은 따로 층(`beamLines`, 월드 글자 아래)에 흰 텍스처(`Gfx.White`)로 그린다. 기본 스프라이트 재질은 텍스처가 비면 색이 어둡게 나와 기둥이 검게 보였다.
- 하지 않은 것: 유니크·세트 미감정 드랍(감정 흐름 전체를 바꿔야 해서 보류), 상급 석판 드랍 확률 하향(합성이 생겼으니 플레이 뒤 판단).

### 검증
- EditMode 3,046 / 3,046(새 `LootU021Tests` 11개 포함). 컴파일 경고 새로 없음.
- 봇 세트: 15판 중 7판이 바뀜(유니크 굴림이 RNG를 더 쓰고 옵션 범위가 넓어짐). 사망 15/15로 기준과 같고, 판당 처치 93.3 → 86.1 · 레벨 6.87 → 6.53. 이유를 적고 `Save As Baseline`.
- 플레이: 바닥 라벨·빛기둥·바닥 빛 스크린샷 `docs/reports/loot-u0.21/field_after.png`, 세트·고대의 툴팁 문구 확인.

---

## [u0.20.1] — 2026-12-21 — 화면 덜 난잡하게: 회색 벽 · 주변 어둡게 · 깨지는 물건 회색

### 요청 배경
- 파밍은 재밌지만 화면이 난잡하다. 원인을 보니 검은 이중선 벽과 몬스터만큼 진한 항아리·상자가 몬스터·플레이어와 같은 무게로 보였다. 전후 스크린샷을 먼저 보고 적용하기로 했다.

### 바뀐 것
- **벽**: 카툰에서 회색(`InkStyle.WallTint`)으로 가라앉힌다. 벽 투명 처리도 이 색 기준.
- **주변 어둡게**: 플레이어 주변은 밝고 화면 가장자리는 서서히 어둡게(`InkStyle.LightInner·LightOuter·LightAlpha`, 그림 `ArtLib.PlayerLight`). 설정 → "주변 어둡게" 켬/끔(`Extra.playerLight`, 기본 켬). 큰 지도를 열면 꺼진다.
- **깨지는 물건**: 회색(`InkStyle.BreakableTint`), 커서를 대면 원래 색(`ActorView.SetBaseTint`).
- 일반 몬스터 이름 숨기기는 하지 않았다. 이름은 원래 정예만 뜬다.

### 구현 메모
- 모두 화면 전용이다. Sim·봇·세이브는 그대로. 스타일 가이드 §4에 같은 값을 적었다.
- 전후 화면 `docs/reports/ui-audit-u0.19.2/clutter/`(before · after_preview · after).

### 검증
- EditMode 3,035 / 3,035. 플레이: 깨지는 물건 25개 모두 회색, 주변 어둡게 켬/끔 전환 확인.

---

## [u0.20.0] — 2026-12-21 — 걷는 베이스캠프 · 제목 화면 · 다크 그런지 UI · 전투 중 클릭 우선순위 (u0.19.2 포함)

### 요청 배경
- u0.19.2(커밋 안 된 상태로 이어서 작업): 플레이 점검 → 경고 원 실루엣·좁은 화면 인벤토리·창 겹침·파편색·줌/크기·바닥 라벨 가독성, UI를 어두운 ARPG 분위기(다크 그런지)로. 월드 잉크 스타일은 그대로.
- u0.20.0: 시작 화면이 UI 덩어리라 게임처럼 느껴지지 않는다 → 마을로 꾸미고, 장르 관례(어두운 ARPG)를 따르되 그림·배치는 따라 하지 않는다. 전투 중 바닥 아이템 글자가 몬스터 클릭을 가로챈다.

### 바뀐 것
- **걷는 베이스캠프** (`Runtime/TownWalk`, `Data/town.json`): 모닥불 광장을 클릭·WASD로 걷는다. 사람 9 + 창고 상자 + 북쪽 발굴 갱 입구(= 출발). 클릭·E 대화, I 창고, 마우스를 대면 설명, 할 일이 있으면 머리 위 `!`. 바닥은 월드와 같은 종이 타일.
- **제목 화면** (`Screens/Title`, `TitlePresenter`): 게임을 켰을 때 한 번, 걷는 마을 위에 제목 + 메뉴. 아무 키 = 시작.
- **시설 창**: 왼쪽 = 시설, 오른쪽 = 창고(상대 / 나). 창이 열리면 마을 제목·버튼 줄은 숨는다.
- **다크 그런지 UI** (u0.19.2): `InkStyle.Dark*`·`ForUi`·`UiRarity`, 9칸 그림 `ui_dark_*`(19장), `Tools/UI/Apply Dark Grunge Look`, 떠 있는 글자 밑깔림 재질.
- **전투 중 라벨** (u0.19.2): 글자 라벨을 모두 숨기고 레어 이상은 등급 색 빛기둥. 모달·일시정지 때도 숨김.
- **전투 중 클릭** (u0.20.0): 몬스터가 커서 아래(자석 28px 포함)에 있으면 아이템보다 몬스터가 먼저. 숨은 아이템은 그림을 14px 안에서 눌러야 줍는다. 전투 중에는 커서를 대도 더미가 펼쳐지지 않는다. 라벨은 전투가 끝나고 2.5초 뒤 돌아온다(전 1.2초). 커서 모양도 같은 순서. 값은 `labels.json view.combatClick`·`combatCalm`.
- 카메라 휠 줌, 플레이어 키 6.5~7.5%, Canvas Scaler Expand, 경고 영역 안 플레이어 강조 (u0.19.2).

### 구현 메모
- 마을·제목·클릭 우선순위는 모두 화면 전용이다. Sim·봇·세이브는 그대로(`Hovered` 자석은 Runtime `UpdatePointer`에서만, 봇은 훅을 비운다).
- 제목 화면은 자동 확인(`-smoke`)·튜토리얼 끔에서 건너뛰고, 제목이 떠 있는 채로 원정이 시작되면 걷어낸다.
- 그림 자리: `town/npcs_a`·`npcs_b`·`objects`(layout.json) — `npc_<id>`·`town_<id>`가 오면 바로 쓰인다. 목록·프롬프트 `docs/reports/ui-audit-u0.19.2/resources-u0.20.md`.
- 설계 `docs/design/ux-polish-u0.20.md`.

### 검증
- EditMode 3,035 / 3,035, PlayMode(Game) 8 / 8, `Tools/UI/Validate` 문제 없음.
- 플레이: 제목 → 시작 → 정비공까지 걸어가 창 열림, 전투 상태에서 몸 밖 20px 커서 → 몬스터 노림 · 아이템 클릭 무시.

---

## [u0.19.1] — 2026-12-14 — 이펙트 잉크 규율 · 피해 숫자 합치기 · 라벨 종이 꼬리표 · 이름 위치

### 요청 배경
- 지시서 u0.19.0~u0.19.2의 둘째 단계다. 이펙트가 주인공이 되도록 덩어리·얼룩·숫자를 절제한다. 화면만 바꾼다.

### 바뀐 것
- 줄 이펙트는 검은 외곽선 + 색 심지다. 번개는 시트가 없으면 외곽선 4px + 심지 2px, 광선은 외곽선 + 원소 색 몸통 + 흰 심지(굵기 60%)다.
- 얼룩은 화면에 최대 24개, 수명 4초다. 처치 때 큰 얼룩 1 + 작은 방울 2, 맞을 때는 튀김만이다. 흩뿌림은 절반, 채도는 70%다.
- 크기 단계: 작은 타격은 몸 높이의 0.6 이하, 한 이펙트는 화면 가로의 35% 이하다(폭주 제외). 연쇄 단계 굵기를 줄였고, 가장자리 낙서는 폭주만이다.
- 큰 이펙트 예산: 최대 12개, 넘치면 오래된 것부터 0.15초에 사라진다(`Fx/BigFxBudget`).
- 피해 숫자: 합치기 0.25초, 대상당 최대 3줄로 쌓는다(`Fx/NumberStacks`). 일반 = 작은 회색, 치명 = 빨강 크게, 받은 피해 = 머플러 빨강이다.
- 라벨은 종이 꼬리표 + 등급 점이고, 골드는 동전 점 + 숫자다.
- 정예·보스 이름은 체력 바 위 4px다.
- 연쇄 반응·상호작용 이름은 월드에 띄우지 않는다.

### 구현 메모
- 반응 이름 숨김은 `SimFx.Callout`의 `combo` 표시(화면 전용 칸)로 한다. 무작위·피해·순서는 그대로라 봇이 같다.
- 테스트는 실제 `Data/`를 읽는다. 이 어셈블리의 기본은 GoldenData 고정 사본이라, 데이터를 바꿔도 기본으로는 옛 값을 본다.
- `InkFxTests` 단계 기대값을 새 값(1.15, 거세게 단계 낙서 없음)으로 바꿨다.

### 검증
- EditMode 3,033 / 3,033, 봇 세트 기준과 같음, `build-runtime.sh` ok.
- Fx Sheet Stress: 프레임과 GC는 u0.18.1보다 좋다. 그리기 시간은 +9~18%로 잡음 범위다.
- 보고서 `docs/reports/u0.19.1.md`.

## [u0.19.0] — 2026-12-14 — 스타일 규칙 · 검은 띠 제거 · 종이 바깥 · 카메라 가깝게 · 벽 낮추기 · 바닥 단순화 · 플레이어 강조

### 요청 배경
- 사용자 판단: UI와 이펙트가 난잡하고, 게임으로 보이는 완성도가 부족하다. 방향은 흰 종이 위 흑백 잉크 낙서이고, 색은 이펙트에만 쓴다. 지시서 u0.19.0~u0.19.2의 첫 단계다. 화면만 바꾼다(봇·골든 그대로).

### 바뀐 것
- 스타일 규칙 `docs/art/style-guide.md`(색·선·층·화면 무게·글꼴·동시 노출)를 썼다. 코드 값은 `Runtime/InkStyle.cs` 한 곳이다.
- 검은 띠를 없앴다. 카메라 화면 칸을 전체로 되돌리고, 좁은 화면은 가로 시야를 지킨다. 맵 바깥은 진한 종이 + 연필 빗금 + 가장자리 번짐이다.
- 카메라: 기본 줌에서 플레이어 키가 화면 높이의 9.5%다(`FeelSettings.FreeZoom` = [0.955, 1.4]).
- 벽: 높이 45%, 이웃 벽 쪽 테 없음(한 덩어리), 이음새 4칸에 1번, 가림은 선만이다(`InkArt.WallInk`·`ArtLib.InkWall`).
- 바닥: 종이 `#F4F1EA`, 칸 점선 마름모를 없앴고, 균열은 화면당 3~5개다. 소품은 띄엄띄엄 두고 회색 톤이다.
- 플레이어: 발밑에 빨간 잉크 원을 두고, 겹친 몬스터 위에 그린다. 몬스터·소품 잉크는 빗금 절반, 외곽선 3px다.
- 월드 글자(피해 숫자·라벨)를 적 경고 위로 올렸다.
- 도구 `Tools/Capture/Visual Scenes - Before/After`: 고정 시드로 7장면을 찍는다.
- 테스트 `VisualRuleTests` 6개.

### 구현 메모
- 검은 띠의 원인: Pixel Perfect를 끈 뒤에도 카메라 rect가 (0, 0.12, 1, 0.76)으로 남아 있었다.
- 바닥 점선의 원인: 종이 칸 그림의 투명 픽셀 RGB가 검정이라 필터링 때 칸 테두리에 비쳤다.
- 지운 카메라가 스타일 변경 구독을 쥐고 있으면 예외가 났다(EditMode에서 발견). `OnStyle`에서 구독을 푼다.
- 피격 순간 외곽선 굵게는 셰이더가 필요해 남겼다(보고서 §3).

### 검증
- EditMode 3,026 / 3,026, 봇 세트 기준과 같음, `build-runtime.sh` ok.
- 전후 7장면, 보고서 `docs/reports/u0.19.0.md`.

## [u0.18.1] — 2026-12-14 — 이펙트 시트 9장(칸 이름표·애니메이션·체인 조각·배너) · 새 유물 그림 14 적용

### 요청 배경
- u0.18.0에서 없던 이펙트 시트 9장과 유물 장비 시트(`uniques_c`)가 들어왔다. 칸 이름표대로 잘라 게임 연출·UI에 붙인다. 화면만 바꾸는 버전이다(봇 결과·골든 그대로). blocked #17을 푼다.

### 바뀐 것
- `layout.json`:
  - 분류 `fx` 9장(`fx_<시트>_<칸>` 134칸)을 더했다. 칸마다 피벗을 줄 수 있다(`pivots`, 새로 `left`).
  - `weapons/weapons_relic2`(3×2)와 `icons/uniques_c`(4×2)를 더했다.
- `Runtime/Fx/FxSheets`: 칸 찾기, 애니메이션(`Loop`·`Once`·`Pick`), 코드 그림 크기 맞추기(`Fit`). 값은 `fx.json ink.sheets`(animFps 11, chainSwap 0.05, lowUsesCode, objectScale)에서 읽는다.
- 그리는 곳:
  - 스킬 오브젝트 14종: 회오리·큰 회오리 애니메이션, 광선 조각 이어 붙이기, 메뚜기 24px.
  - 체인 번개: 조각 2장을 0.05초마다 바꾼다 + 갈래·튀는 점.
  - 사슬: 팽팽함과 족쇄.
  - 기본 타격: 충격·고리·베기·치명타 POW·먼지·얼룩.
- 새 화면 이벤트(Sim → 화면만):
  - `Strike`(낙뢰: 하늘 번개 + 갈라짐 + 그을음)
  - `SkyDrop`(유성·혜성·우박·두꺼비)
  - `Blast`(폭발 + 연기)
- `Cascade.prefab`: 배너(폭발·리본·화환·교차 번개)와 카운터(배지·별 사슬) 이미지 6개. View는 `[Optional]`, Presenter가 별 채움·번개 조합을 정한다.
- 유물 장비 8 = `icon_<id>`(그린 색 유지, `CartoonIcons`).
- 도구:
  - `Tools/Art/Fx Sheet Browser`(이펙트 넘겨보기)
  - `Tools/Perf/Fx Sheet Stress`(코드 그림 대 시트 그리기 비교)
  - `Tools/Capture/Fx Sheets (u0.18.1)`
- 테스트 `FxSheetTests`·`RelicArtTests`.

### 구현 메모
- 칸은 격자로 배정한다(덩어리 수와 무관). 시트 10장 모두 빈 칸 0이고, 칸별 덩어리 수는 상태 표 `(확인)` 줄에 있다.
- 시트가 없거나 효과 품질이 낮음이면 이전 코드 연출을 쓴다. 회오리 등의 크기는 코드 그림 월드 폭에 맞췄다(`FxSheets.Fit`).
- 낙뢰는 원래 `LightBeam` 이벤트였다. 새 이벤트 `Strike`를 보내고, 그림이 없으면 `LightBeam`으로 그린다. 무작위·피해는 그대로다.
- 새 테스트는 고정 골든 데이터가 아니라 실제 `Data/`를 읽는다(OneTimeSetUp에서 바꾸고 되돌림). 고정 사본에는 u0.18 유물이 없다.
- `weapons_relic2.png`를 찾지 못해 유물 무기 6은 바탕 무기 그림으로 대신한다(blocked #19). 안 쓰는 칸 34개는 예비로 둔다(보고서 §4).

### 검증
- EditMode 3,020 / 3,020, UI Validate 0, 봇 세트 기준과 같음, `build-runtime.sh` ok.
- 그리기 성능(같은 부하, 코드 그림 → 시트): 프레임 −6.2%, 그리기 −3.8%, GC −9.8%.
- Sim 상호작용 스트레스: 같은 날 u0.18.0 코드와 차이가 잡음 안이다.
- 스크린샷 75장, 보고서 `docs/reports/u0.18.1.md`.

## [u0.18.0] — 2026-12-10 — 바람 계열 · 스킬 오브젝트 상호작용 19 · 연계 스킬 19 + 지속 4 · 유물 14 · 연계 조합 14 · 잉크 이펙트 리소스

### 요청 배경
- 스킬이 남기는 오브젝트(회오리·구름·웅덩이·떼·물결·광선·프리즘·공허·폭발물)끼리, 또는 원소·투사체와 겹치면 새 효과가 일어나게 한다. 이를 쓰는 스킬·유물·조합을 더하고, 이펙트 그림을 넣을 자리(물들이기 셰이더·프리팹)를 만든다.

### 바뀐 것
- 상호작용 엔진 `World.Interact`(`Sim/Interact/`) + 규칙 19개 `Data/interactions.json`, 태그 판정 `Core/InteractData`. 상한(회오리 6 · 구름 3 · 웅덩이 12 · 떼 4 …, 넘으면 오래된 것부터), 같은 쌍 0.5초, 한 번 = 연쇄 깊이 +1.
- 새 impl 10종(`SkillRunner.Objects.cs`) · 스킬 19 + 지속 4 · 카드 38 · 계열 이름 바람·번개.
- 유물 14(무기 6 · 장비 8, `mechanics.special`) · 연계 조합 14(`requires.interactions`, 조합 30개) · 형태 카드 친화(weaponForms → items.json).
- 그리기 `Runtime/Fx/SkillObjectView` · 코드 그림 `Art/InkFxArt`(`ifx_*`) · 셰이더 `Game/InkTint` · 프리팹 `World/Prefabs/Fx/Fx_Obj_*` 14개(등록표 Fx 칸).
- 콘솔 `lab`(상호작용 실험실: 두 스킬 겹쳐 쏘기) · `interact` · `interactstats` · `objclear` · `relicfx`. 도구 `Tools/Bot/Interaction Balance` · `Tools/Perf/Interaction Stress` · `Tools/Capture/Interactions (u0.18.0)`.

### 구현 메모
- 이펙트 시트·칸 순서 문서·유물 시트가 없어 코드 그림으로 대신했다(blocked #17). 갤러리 씬은 Sim이 없어 실험실은 게임 안 콘솔로 만들었다.
- 겹쳐 불리는 접촉(폭발 → 접촉 → 폭발)에서 공유 버퍼가 덮여 컬렉션 수정 예외가 났다 → 호출마다 사본(맞는 규칙이 있을 때만 할당).
- 유성 + 기름은 폭염 장판보다 대폭발이 먼저. 태풍 돌기는 매 프레임 적 투사체를 튕긴다.
- 피뢰침 외투 번개 저항은 능력치가 없어 전체 저항으로(blocked #18).
- 봇 세트 기준을 새로 저장했다: 새 스킬 23개가 레벨업 후보에 들어가 rng 순서가 바뀜(처치/분 −8%~+2%, 사망·오류 같음).

### 검증
- EditMode 3,009 / 3,009 · PlayMode 8 / 8 · UI Validate 0 · Data Check 문제 없음 · 봇 세트 새 기준과 같음.
- 상호작용 밸런스 80판: 켬/끔 기본 +0~1%, 새 스킬·유물 묶음 +4~12%(계열 최대 +39%) — +40% 이하. 연쇄 깊이 한도·프레임 피해 상한·대기열 넘침 0.
- 성능(회오리 6 + 구름 3 + 떼 4 + 웅덩이 12): Sim 평균 0.39 ms, 99% 5.7 ms. 스크린샷 53장. 보고서 `docs/reports/u0.18.0.md`.

## [u0.17.2] — 2026-12-10 — 아이템창 아이콘 · 새 손 그림

### 요청 배경
- 사용자가 만든 아이콘 시트 14장(부위별·유니크·유물 반지·석판·문양·기타)과 낱장 손 그림을 게임에 넣는다. 화면만 바꾸는 버전(봇 결과 그대로).

### 바뀐 것
- 카툰 아이템 아이콘: 바탕·유니크·유물 반지·소모품 = 시트 그림, 무기 = 무기 그림을 칸에 맞게 돌려 자동, 석판 = 석판 + 문양(등급 색) 합성, 등급 테두리(일반·소켓·석판·소모품 제외).
- `layout.json` 분류 `icons`(격자 배정·칸 안 덩어리 합치기·빈 칸 판단), `weapons_relic` 3×3, 낱장 손 4장 우선, `equipment/pickaxe` 미사용(disabled).
- `Scripts/Art/IconCompose`, `Runtime/UI/Presenters/CartoonIcons`, 도구 `Item Icon Status`·`Item Icon Sheets`·`Item Icons Play`, `ItemIconTests`.
- 툴팁 네모 자리에서 긴 아이콘이 납작하던 것 → 비율 유지(`ItemCellView`).

### 구현 메모
- 덩어리 감지는 확인용(상태 표 `(확인)` 줄)이고 배정은 격자다. 문양 시트는 덩어리 30개지만 칸 24개로 정확히 나뉜다.
- 아이콘 해상도는 1칸 128px(UI 1칸 51px). 바닥 아이템 스프라이트 PPU를 해상도에 맞췄다.
- 쌍둥이 유물 반지 a·b는 한 그림(`icon_relic_twin_ring`, 끝 _a·_b를 빼고 찾는다).
- 고친 것: weaponAnchors.json `_comment` 공백이 쓸 때마다 늘던 문제.

### 검증
- EditMode 2,878 / 2,878 · PlayMode 8 / 8 · UI Validate 0 · Data Check 문제 없음 · 봇 u0.17.0 기준과 같음.
- 아이콘 상태: 그림 65 · 자동(무기) 113 · 석판 합성 24 · 대체 0. 처리 "크기가 이상함" 0. 보고서 `docs/reports/u0.17.2.md`.

---

## [u0.17.1] — 2026-12-10 — 다시 플레이 시 맵·캐릭터 사라짐 수정

### 요청 배경
- 두 번째 플레이부터 맵이 안 보이고 옛 캐릭터(도트 칩)가 나왔다. Domain Reload를 끈 설정(Enter Play Mode Options)은 그대로 두고 고친다.

### 바뀐 것
- `Core/PlayState.cs` `[ResetOnPlay]`·`[KeepOnPlay("이유")]`, `Runtime/PlaySession.cs` 플레이 시작(SubsystemRegistration)에 표시된 정적 필드·메서드를 되돌린다(필드 63 · 메서드 7).
- `UnityCache.CacheGet`: 캐시에 든 Unity 오브젝트가 사라졌으면 지우고 다시 만든다. ArtLib·ItemArt·CursorArt·HazardView·CartoonOverlay 조회에 적용.
- 진행 상태(id 카운터·전역 rng·MathRandom·UiStack·연쇄 스위치·NextSeed)·싱글턴·정적 이벤트·CartoonBody·ArtLib.style도 되돌린다.
- 검사 `StaticStateAuditTests`, PlayMode `ReplayTests`, 확인 도구 `Tools/Debug/Replay Check`.

### 구현 메모
- 원인: 플레이를 멈추면 실행 중 텍스처·스프라이트가 사라지는데 ArtLib·CartoonOverlay 캐시가 `TryGetValue`만 보고 그대로 돌려줬다(렌더러 905개 중 753개 빈 그림, 몸통은 대체 경로의 칩).
- 되돌림(ResetOnPlay)과 안전장치(CacheGet)를 둘 다 둔다. ReplayTests가 각각 따로 확인한다.
- 감사는 Game.* 클래스 안쪽 필드까지 본다(예: `CartoonWeaponArt`). 자동 속성 뒷필드도 본다 → `MenusPresenter.Instance` 등 3개를 더 찾았다.

### 검증
- EditMode 2,859 / 2,859 · PlayMode 8 / 8 · UI Validate 0 · Data Check 문제 없음 · 봇 u0.17.0 기준과 같음.
- 끝내기 → 멈춤 → 플레이 3번, 원정 중 멈춤 → 플레이: 사라진 그림 0, 몸통 카툰. 보고서 `docs/reports/u0.17.1.md`.

---

## [u0.17.0] — 2026-12-10 — 무기 100종 (5계열 × 5형태 × 4단계)

### 요청 배경
- 무기 19종만으로는 고를 거리가 적음. 계열마다 형태 5개 × 단계 4개, 형태별 주력·카드 친화·고정 특성, 쥐는 점 자동, 계열별 공격 자세, 무기 도감. 규칙을 바꾸는 버전.

### 바뀐 것
- `Data/weaponForms.json`(형태 25 · 단계 값 · 도감 보상 · 형태 보정) → `Tools/Data/Build Weapon Bases`가 `items.json` 무기 바탕 100개를 만든다(원본 19개 id·수치·크기·홈 그대로).
- 규칙 `Core/WeaponForms`: 단계 DPS ×1 / 1.45 / 2 / 2.7, 홈 2~5, 깊이·보스별 단계 드랍, 형태별 주력, 손(형태 우선).
- 고정 특성 = 연쇄 엔진 항목 `implicit:<바탕>` + 능력치. 새 트리거 `nth`·`crit`·`block`. 바쁠 때 양보(`ImplicitYield`).
- 카드 친화(가중치 ×1.6), 무기 도감(`Profile.Weapons`·`StartWeapon`, 보상 5단계, 도감 › 무기 탭 실루엣).
- 쥐는 점: 형태 시트의 마젠타 점을 찾아 지우고 `weaponAnchors.json`에 기록(`locked`면 유지), 빠진 단계는 가까운 단계 + 장식으로.
- 화면: 계열별 공격 과장(휘두르기·내리찍기·찌르기·총, `HandRigFeel`), 형태 길이·들기 각도, 바꿀 때 튀어나옴. 툴팁 형태·단계·고정 특성·비교.
- 도구: `Tools/Bot/Weapon Form Balance`·`Weapon Form Calibrate`, `Tools/Capture/Rig Sheets/Weapons (u0.17.0)`·`Weapons Play (u0.17.0)`, 월드 갤러리 무기 넘겨보기, 콘솔 `weapon <id>`.

### 구현 메모
- 형태 밸런스는 실제 판 대신 시험장(근접 10마리 × 2파도, 체력 ×4, 불사, 주력 고정)에서 잰다. 실제 판은 사망 잡음으로 같은 무기가 ±50% 흔들렸다.
- 형태 차이는 바탕 DPS가 아니라 고정 특성의 "형태 보정 피해 ±N%"(`balance`)로 맞춘다. 툴팁에 보이고, 바탕 DPS 규칙(±10%)은 그대로.
- 고정 특성 5개 약하게: 쿠크리·톱날·코페시·삼지창·조명탄총.
- 그림 생성기의 분홍빛 마젠타 때문에 마젠타 판정을 넓혔다(R ≥ 200 · G ≤ 60 · B ≥ 120). 마젠타 시트는 바깥 외곽선만 굵게(`ThickenOuter`).
- 손곡괭이 형태는 한 손(원본 `dig_pickaxe`는 양손 그대로).
- 고친 것: 테스트(`Process(..., assets: false)`)가 진짜 `docs/art/cartoon-status.md`를 덮던 문제(u0.16.2에 가짜 표가 커밋됨).

### 검증
- EditMode 2,855 / 2,855(골든 포함) · PlayMode Game 6 / 6 · UI Validate 0 · Data Check 문제 없음.
- 봇: 기준과 다름(처치 1,272 → 1,451, 이유는 보고서) → 새 기준 저장, 두 번 돌려 같음.
- 형태 편차: 최대 77% → 51%. ±15% 밖 14/50칸, 남은 것으로 적음.
- 연쇄 예산 넘침 0. 보고서 `docs/reports/u0.17.0.md`.

---

## [u0.16.2] — 2026-12-10 — 몸통 프레임 자동 · 몸 기준점 · 표정 · 빨간 머플러

### 요청 배경
- 새 캐릭터 그림(방향마다 대기·걷기·공격 9칸, 표정 9개, 빨간 머플러)이 들어와 3칸 고정 코드로는 쓸 수 없음. 화면만 바꾸는 버전.

### 바뀐 것
- 처리 도구: `frames: auto`(덩어리 수 = 프레임 수), `animations.json` 클립 1순위, 한 벌 같은 배율·같은 발 기준선(`Art/BodyFrames`, `Editor/BodyClips`), 몸 기준점(top·foot·chest·side·face·scarfTip)을 키마다 기록, 목록 `player/body_index.json`, 표정 시트 `grid: true`.
- 게임: `CartoonBody`(세트 PPU·기준점) · `CartoonBodyAnim`(거리 기반 걷기·멈춤 프레임·대기 순환·공격 클립) · `CartoonOverlay`(표정 + 가리개, 머플러 꼬리) · `FaceRules` + `Data/playerFaces.json`.
- 손 가슴 위치·HandAnims 환산·그림자 폭·체력바 높이가 기준점을 쓴다(도트는 그대로).
- 플레이어 프리팹에 `Face`·`FaceMask`·`Scarf`. 그리는 순서 앞쪽 무기·손 +2.
- Hand Rig Editor "카툰 몸 기준점"(→ `Data/Overrides/bodyAnchors.json`). `Tools/Capture/Rig Sheets/Body Frames (u0.16.2)`.

### 구현 메모
- 새 그림은 "프레임이 길어진" 경우(키 비율은 도트와 같음) → 자동 몸 키 = 도트 칩 키.
- 얼굴 측정은 눈·입 띠(키 15~52%)만 보고, 너무 크면 버린 뒤 같은 방향 대기 얼굴을 빌린다(배 아이콘·나침반을 얼굴로 잡던 문제).
- `HeightUnits` ↔ `Anchor` 서로 부르던 무한 재귀 → 자동 키는 기준점 원본 값(비율)으로 계산.

### 검증
- EditMode 2,838 · PlayMode 8 + 2 건너뜀 · UI Validate 0 · 봇 기준과 같음(15판). 보고서 `docs/reports/u0.16.2.md`.

---

## [u0.16.1] — 2026-12-10 — 카툰 손 쥐기 · 체력바 높이 · 그림 번짐 제거

### 요청 배경
- 카툰 손이 무기에 붙지 않음(회전 없음·손잡이 밑에 숨음), 몬스터 체력바가 공중에 뜸, GPT 그림 외곽선 바깥의 흰 번짐. 화면만 바꾸는 버전.

### 바뀐 것
- 체력바·이름표·방패·카메라·떠오르는 글자·게이지 높이 = 월드 단위 보이는 윗변(`SpriteTop`), 개체별 고정 높이(`ActorView.RefreshHeight`), 몸 세로 이동만 따라감.
- 카툰 손: 무기를 들면 주먹(fist)이 쥐는 점 가운데 + 무기 각도 회전 + 왼쪽 반원 y배율 −1, 손은 늘 무기 위(`CartoonGrip`). 맨손 open, 보조 point, grip 안 씀. 손 크기 `HandRigFeel.CartoonHandScale`(Hand Rig Editor 막대).
- 처리 도구: 외곽선 바깥 반투명 번짐 지우기(`CartoonSheet.CleanHalo`, `layout.json` `cleanHalo` 기본 켬).
- 도구: `Tools/Capture/Rig Sheets/Hands`·`Hp Bars`(플레이 없이 접촉 시트).

### 구현 메모
- 손 뒤집기 기준은 조준이 아니라 무기 자신의 각도(조준 반전 지연 때문에 210°에서 엄지가 옆을 향함 — 테스트가 잡음).
- Unity 6.6에서 `GetInstanceID`가 오류(obsolete error) → 스프라이트 참조로 기억.
- 피해 숫자 높이는 Sim 이벤트 값 그대로(카툰 그림이 도트 키에 맞춰져 같음, Sim을 바꾸면 봇이 바뀜).

### 검증
- EditMode 2,828 · PlayMode 8 + 2 건너뜀 · UI Validate 0 · 봇 기준과 같음(15판). 보고서 `docs/reports/u0.16.1.md`.

---

## [u0.16.0] — 2026-12-09 — 연쇄 엔진 · 체인 변형 · 전기 계열 · 체인 스킬 24 · 특수 무기 8 · 특수 반지 8 · 조합 16

### 요청 배경
- 한 번의 적중이 변형·상태 반응·장비로 계속 이어지는 연쇄 전투. u0.15의 잉크 연출·HUD에 실제 판정을 붙인다. Sim 규칙 변경이 허용된 버전.

### 바뀐 것
- 연쇄 엔진 `Sim/Cascade/CascadeEngine`(`World.Cascade`) + `Data/cascade.json`(한도·상태·변형 기본값·반응 6종·유물 드랍).
- 체인 변형 8종(chain·bounce·split·spread·detonate·tether·echo·pull), 새 원소 번개(감전)·물(젖음).
- 반응 6종: 과부하·초전도·전도·급랭·역병 불꽃·피의 번개.
- 스킬 24종(전기 8, 체인 변형 12, 연쇄 패시브 4) + 카드 37장. 스킬에 `element`·`mods` 칸.
- 유물 등급 "유물": 무기 8 · 반지 8종(9개). 깊이 2부터 드랍, 보스 반드시 1개, 암시장·수집가. 그림 키 `relic_<id>`.
- 조합 16종 `Data/combos.json` + 도감 "조합" 탭(실루엣 + 힌트), 발견 기록(`Profile.Combos`).
- 툴팁(유물 동작·조합 후보), 스킬 정보(원소·변형·장착 유물).
- 도구: `Tools/Bot/Cascade Balance`, `Tools/Perf/Cascade Stress`, `Tools/Capture/Combos·Combo Step·Codex Combos`.
- 콘솔: `combodemo`·`relic`·`cascadestats`·`codex`·`despawn`·`monsterhp`.

### 구현 메모
- 무작위는 전역 rng(World rng) 하나만 → 같은 시드 = 같은 결과.
- 반응은 들어오는 원소 상태를 먼저 더해 판정한다. 기존 독성 폭발이 독+불을 먼저 지우기 때문.
- 연쇄·튕김 대상이 방금 맞았거나 죽었으면 가까운 다른 적으로 갈아탄다.
- 유물은 `unique` 등급 + `relic: true`. 골든 고정 사본에는 없어 골든 결과가 그대로다. 빈 `combos`는 저장하지 않아 웹 세이브 모양을 유지한다.
- 새 정적 필드는 readonly가 아니다(데이터 다시 읽기 규칙, 테스트가 잡았다).
- 밸런스: blood_kukri·twin_revolver 발동 확률을 낮췄다. drowned_storm 깊이 조건 4 → 3.

### 검증
- EditMode 2,820 (연쇄 60 포함, 골든 통과) · PlayMode 8 + 2 건너뜀 · UI Validate 0.
- 연쇄 켬/끔 처치 속도 +2%(깊이 1·3). 성능: 몬스터 80 + 반지 3 Sim 평균 1.6 ms.
- 봇 기준 새로 저장. 15판 중 12판 바뀜: 레벨업 후보에 새 스킬. 평균 −2.6%.
- 보고서 `docs/reports/u0.16.0.md`.

---

## [u0.15.0] — 2026-12-09 — 잉크 이펙트 시스템

### 요청 배경
- 흑백 잉크 화면에서 이펙트가 읽히고, 연쇄가 길어질수록 화면이 단계적으로 거세지게. 연쇄 HUD 준비(판정은 u0.16.0).

### 바뀐 것
- `InkRules`(fx.json `ink`) · `InkFx`: 바닥 잉크 얼룩, 임팩트 프레임, 파티클 예산, 번개·사슬·튕김·퍼짐, 연쇄 단계(cascadeTiers).
- 잉크 이펙트 색(채도)·펜 외곽선, 가산 블렌드 기본 끔(심연·폭주만), 적 경고 빨간 빗금 + 맨 위 정렬, 손글씨 피해 숫자(Gaegu, OFL), 피격 선 떨림.
- 설정: 내 이펙트 불투명도·이펙트 품질·임팩트 프레임(세이브 확장 칸). HUD 연쇄 카운터 + 조합 배너(`Cascade` 화면). 소리 5개. 콘솔 `cascade`·`combo`.

### 구현 메모
- `SimFx.CascadeHop`·`Combo`는 연출 이벤트라 봇(이벤트 끔)·Sim 결과에 영향이 없다.
- 새 설정은 `Settings.Extra`에 둔다 — 골든 비교(한쪽에만 있는 키)와 웹 세이브 형식을 바꾸지 않으려고.

### 검증
- EditMode 2,760 · PlayMode 6 · UI Validate 0 · 봇 기준과 같음. 보고서 `docs/reports/u0.15.0.md`.

---

## [u0.14.0] — 2026-12-09 — 카툰(흑백 잉크 낙서풍) 아트 파이프라인

### 요청 배경
- 그림을 도트에서 흑백 잉크 낙서풍으로 바꾼다(밝은 회색 종이 바닥, 흰 덩어리 + 검은 펜 선, 색은 이펙트·숫자·등급·유물 포인트에만). 그림이 아직 없어도 도구와 대체 경로로 게임이 돌아야 한다.

### 바뀐 것
- `WorldConfig.ArtStyle`(Pixel/Cartoon, 기본 Cartoon), 찾는 순서 Overrides → Art/Cartoon → 구운 그림 → 코드 그림. 카툰 그림이 없으면 EPX×2 + 잉크 필터.
- `Tools/Art/Process Cartoon Sources`(+ `ArtSource/cartoon/layout.json`, `docs/art/cartoon-status.md`), `ArtImporter`(Bilinear·BC7·PPU 256), 분류별 Sprite Atlas.
- 종이 바닥·잉크 벽·낙서 장식·빗금 그림자, 카툰 플레이어(몸통 프레임·손 4자세·무기 한 장 회전·찌그러짐), 카툰 몬스터(프레임·튀기·늘어나기·"펑" 사망).
- 카메라 자유 배율, 줌 펀치 기본 켬. F1 "그림: Pixel ↔ Cartoon", 손 리그 편집 창 카툰 몸통, `Tools/Capture/*`.

### 검증
- EditMode 2,750 · PlayMode 6 · UI Validate 0 · 봇 기준과 같음. 보고서 `docs/reports/u0.14.0.md`.

---

## [u0.13.2] — 2026-12-09 — 처치 때 화면 왼쪽 절반 흰 판·흰 시체 버그

### 요청 배경
- 몬스터를 잡을 때 화면 왼쪽 절반이 잠깐 흰색으로 덮였다 사라진다.
- 자폭 스카라베(폭발하는 몬스터)가 흰색으로 보인다.

### 원인
- **왼쪽 절반 흰 판**: `World/Sprites/WhitePixel.png`가 Multiple 모드인데, 실제 쓰이는 조각 `WhitePixel_0`의 피벗이 **가운데**였다(파일 기본 피벗만 왼쪽 가운데).
  화면 번쩍임 `ScreenFlash` 프리팹은 왼쪽 피벗을 가정해 x=-20, 폭 40으로 놓여 있어 카메라 왼쪽 절반(-40~0)만 덮었다. 치명타(`World.Combat` ScreenFlash 0.08)로 잡을 때 잘 보였다.
  같은 이유로 몬스터 체력바·경직 바도 왼쪽으로 밀려 있었고 줄어들 때 가운데로 줄었다.
- **흰 몬스터**: 맞는 순간 `ActorView.Flash`(흰 채우기 110ms)가 켜지고 같은 프레임에 죽으면, 시체 연출(`CorpseAnim`)·사라지는 중 목록은 `ActorView.Tick`을 부르지 않아 흰색이 끝까지 남았다.
  체력 10인 자폭 스카라베는 거의 항상 한 방에 죽어 늘 흰 시체로 보였다(다른 몬스터도 마지막 한 방에 죽으면 같음).

### 바뀐 것
- `WhitePixel_0` 피벗 → 왼쪽 가운데 (0, 0.5). 화면 번쩍임이 화면 전체를 덮고, 체력바가 몬스터 가운데에서 왼쪽부터 줄어든다.
- 바닥 아이템 이름표 바탕·유물 더미 바탕(`LabelBg`)은 가운데 피벗을 가정하고 있어 왼쪽 끝 기준으로 위치를 바꿨다(`EntityViews`).
- `ActorView.TickFlash(dt)` 추가, `EntityViews`의 사라지는 중 목록(시체 포함)이 매 프레임 불러 흰색이 제때 풀린다.
- EditMode `WorldSpriteTests`: 흰 점 피벗이 왼쪽 가운데인지 확인.

### 검증
- `bash tools/simcheck/build-runtime.sh` 통과, 새 테스트 파일 csc 컴파일 통과.
- 에디터 실행 확인(치명타 처치 화면 번쩍임·체력바·바닥 이름표·스카라베 시체)은 아직.

---

## [u0.13.1] — 2026-12-09 — 다른 PC에서 pull 했을 때 ugui·TextMeshPro 패키지가 빠지는 문제

### 요청 배경
- 다른 PC에서 pull 하면 TextMeshPro·uGUI 패키지가 설치되지 않아 `TextMeshPro could not be found` 컴파일 오류가 났다.

### 원인
- 커밋된 `Packages/manifest.json`에는 `com.unity.ugui` 2.6.0이 있다. 그런데 에디터를 연 채로 u0.9.0 → u0.13.0을 pull 했더니
  Package Manager가 캐시에 남은 예전 해석 결과(ugui 없음)로 manifest·lock을 다시 써서 ugui 줄이 지워졌다(에디터 로그: ugui가 한 번도 등록되지 않음).

### 바뀐 것
- `Packages/manifest.json`·`packages-lock.json`을 커밋된 상태(ugui 2.6.0 포함)로 되돌렸다.
- `Assets/_Project/Scripts/EditorBootstrap/RequiredPackages.cs` + asmdef `Game.PackageGuard`(에디터 전용, **참조 없음**):
  에디터를 열 때마다 manifest에 필수 패키지(ugui·inputsystem·newtonsoft-json·URP·2d.sprite·2d.tilemap·tilemap.extras·test-framework)가 있는지 보고,
  빠졌으면 넣은 뒤 `Client.Resolve()`. ugui 버전은 그 에디터의 내장 패키지 버전을 읽는다. 메뉴 `Tools/Packages/Check Required Packages`.
- README에 "다른 PC에서 받기", AGENTS §2·§2-3에 규칙 한 줄.

### 구현 메모
- 지킴이를 Game.Editor에 넣지 않은 이유: Game.Editor는 TMP를 참조하므로 ugui가 없으면 같이 컴파일되지 않는다. 참조 없는 별도 어셈블리만 그 상태에서도 돈다.
- JSON 라이브러리(Newtonsoft는 패키지) 없이 정규식으로 `"dependencies": {` 뒤에 줄을 넣는다. 정리된 형식은 Package Manager가 다음에 쓸 때 맞춘다.
- 사용자 쪽 MCP 패키지 줄은 여전히 커밋하지 않는다. 지킴이는 필수 목록에 없는 패키지는 건드리지 않는다.

### 검증
- `RequiredPackages.cs`를 Unity 6000.6.12f1 UnityEngine·UnityEditor DLL에 대고 csc로 컴파일 — 통과.
- 에디터에서의 실제 동작(빠진 줄 되살리기)은 에디터를 다시 열어 확인해야 한다.

---

## [u0.13.0] — 2026-12-09 — 디버그 콘솔·손 리그 편집 창·ADD 블렌드·줌 펀치·입력 테스트·성능·빌드

### 요청 배경
- 지시서 `claude-code-prompt-unity-u0.12.0-u0.13.0.md` 후반부: 디버그·조정 도구, 손맛 토글, 입력 테스트, 성능 측정, 실제 빌드.
- 동작(골든·Sim·봇 결과)은 바꾸지 않는다.

### 바뀐 것
- **§1 디버그**
  - F1 IMGUI HUD → uGUI `DebugPanel` 프리팹 + `DebugPanelView`·`DebugPresenter`(화면 ID `debug`, Notify 층).
  - ` 키 치트 콘솔 `DevConsole`(에디터·개발 빌드): item·spawn·boss·next·depth·gold·god·reveal·time·killall·levelup·reload·heal·perf. Tab 자동완성, ↑↓ 기록.
  - 콘솔을 여는 동안 게임 입력·단축키·레벨업 숫자 키를 막는다(`DebugHud.Typing`).
- **§2 `Tools/Art/Hand Rig Editor`**
  - 방향 5개 + 반전, 동작 고르기, 타임라인.
  - 손·무기 끝을 끌어 키프레임을 고친다.
  - 차이를 보여 준 뒤 `Data/Overrides/handAnims.json`에 저장한다. 플레이 중 바로 적용도 된다.
- **§3 손맛**
  - ADD 블렌드: `Game/SpriteAdd` + `FxBlend`, 경고 장판·포탈·화면 번쩍임, `FeelSettings.AddBlend` 기본 켬.
  - 줌 펀치를 실제로 구현했다(Pixel Perfect 켬 = 기준 해상도, 끔 = orthographicSize). 도트 폭이 고르지 않아 `FeelSettings.ZoomPunch` **기본 끔**.
- **§4 PlayMode 입력 테스트** `Tests/PlayMode/InputFlowTests.cs` 6개(InputTestFixture): 가방·ESC 순서, 레벨업 숫자 키, 월드/UI 클릭, 우클릭, 키 다시 지정, 튜토리얼. manifest `testables`에 inputsystem을 추가했다.
- **§5 성능**
  - 콘솔 `perf`, `Tools/Perf/*`, `GameRunner.Update` 구간 표시를 넣었다.
  - 매 프레임 할당을 줄였다: SweepCircle·ResolveWalls `ref` 버전, 만료 거르기, SurroundPoint 재사용 목록, `Iso.TileToScreen` out 버전, KeyLabel 표, EntityViews 집합 재사용, 손 리그 그림 키.
  - 게임 쪽 GC: 가만히 37.7→21.0 KB, 전투 86→28 KB/프레임.
- **§6 빌드**
  - Mono 빌드와 `-smoke`에 성공했다. IL2CPP는 모듈이 없다.
  - 빌드에서 찾은 버그를 고쳤다: `CursorArt`의 에디터 전용 속성, 옛 `Boot.unity` 빌드.
  - 빌드 스크립트가 사용자 Player Settings를 덮어쓰지 않게 했다.
  - `tools/simcheck/build-runtime.sh`를 고쳤다(uGUI·TMP 참조, 빌드 조건 검사).
- **문서**: `docs/reports/u0.13.0.md`, blocked #4·#7·#8·#9 정리(#6은 웹 저장소가 없어 계속 막힘), FINAL.md 결정 목록.

### 구현 메모
- **Sim을 고친 곳**은 모두 계산 순서를 유지했다.
  - `ref` 버전은 같은 식을 쓴다.
  - 목록 거르기는 지울 것이 있을 때만 새로 만들어, 결과 목록이 같다.
  - SurroundPoint는 Id가 겹치지 않으므로 안정 삽입 정렬 = JsSort이고, 합계도 같은 순서로 더한다.
- **`GameRunner.MemorySaves`**: 테스트가 실제 세이브를 건드리지 않게 하는 정적 플래그.
- **ArtLib**: 플레이를 멈추면 실행 중 만든 chibi 텍스처가 지워진다 → 다시 읽는다(편집 창이 쓴다).
- **줌 펀치 판단 근거**: 확대 전후 같은 줄의 도트 폭 분포(2·4·8 → 2·3·4·8). 보고서 §3.

### 검증
- 컴파일 오류 0, `build-runtime.sh` runtime·editor ok.
- EditMode 2740/2740, PlayMode 6/6, `Tools/UI/Validate` 0건.
- `Tools/Bot/Run Bot Set` 기준과 같음(5×3판).
- 빌드 `ARPG.exe -smoke` ok.
- 흐름 스크린샷 `docs/screenshots/u0.13.0/` 01~10.

---

## [u0.12.0] — 2026-12-08 — 월드 프리팹·튜닝 에셋·그림 교체·데이터 원본 Unity

### 요청 배경
- 지시서 `claude-code-prompt-unity-u0.12.0-u0.13.0.md`: UI처럼 월드도 에디터에서 고칠 수 있게 한다. 대상은 프리팹, 손맛 값, 그림 교체, 데이터 원본.
- 동작(골든·Sim·봇 결과)은 바꾸지 않는다.

### 바뀐 것
- **§0 UI (프리팹·문구만)**
  - 접힌 디버그 버튼 "HUD (F1)"를 오른쪽 아래 구석으로 옮겼다.
  - 베이스캠프 창고 칸을 900에서 1020으로 넓히고 시설 패널 시작점을 939에서 1059로 옮겼다. 창고 10×8이 가로 스크롤 없이 다 보인다.
  - 제목을 「저주받은 원정대」로 바꾸고 뒤에 반투명 띠(`TitleBand`)를 깔았다. 화면에 남은 옛 이름(RUNE · ARPG)도 바꿨다. 세이브 키와 폴더 이름은 그대로다.
- **§1 월드 프리팹**
  - `World/Prefabs/`에 35종 + 이펙트 변형 6종을 만들었다:
    - 캐릭터: Player(손 리그), Monster·Boss·Breakable
    - 물건: Loot(라벨), Portal·Exit·Sealed·TargetRing, Projectile·Trap·Banner·Turret·Glow·Field, Wall·Decor
    - 글자: DamageNumber·WorldLabel·PileLabel·LabelBg
    - 이펙트: Fx_Sprite·Fx_Hit·Fx_Slash·Fx_Ring·Fx_Disc·Fx_Shard·Fx_Streak, Fx_Warning·Fx_WarningLine·Fx_Beam·Fx_Shell·Fx_Afterimage·Fx_WeaponTrail·Fx_DroppedWeapon
    - 그 밖: Gfx·Group·Map(Grid+바닥 Tilemap)·TownBackdrop·Audio·ScreenFlash, 씬용 Main Camera·Game
  - 등록표 `World/WorldPrefabs.asset`: 종류 ID → 프리팹. 몬스터 id별·그림 키별 변형 목록이 있고, 비면 기본 프리팹을 쓴다.
  - 묶음 `Resources/WorldConfig.asset`: 등록표, Feel 3종, TileSet, SpriteFlash 재질, 흰 점 스프라이트.
  - 부품 컴포넌트 `Runtime/World/Parts/*Parts.cs`(ViewBase: 참조 + Set): ActorParts, HandRigParts, LootParts, TelegraphParts, LineFxParts, BeamParts, TrailParts, FieldParts, MapParts, GfxParts, AudioRig.
  - `FxPool`을 프리팹 풀로 바꿨다(`PoolItem`이 처음 모양을 기억했다가 되돌린다). 런타임의 `new GameObject`·`AddComponent`는 타일맵 채우기와 카메라 없는 경우의 대비만 남았다.
  - 1회용 생성기 `Editor/WorldPrefabBuilder.cs`는 프리팹을 만든 뒤 지웠다.
- **§2 튜닝 에셋** `Settings/Feel/`. 기본값은 이전 코드 상수와 같다.
  - FeelSettings: 카메라 따라가기·앞보기·줌 단계, 흔들림 배율·감쇠, 히트스톱 배율, 번쩍임, 피해 숫자 크기·높이·시간·색, 커서 반응, ADD 블렌드·줌 펀치 토글(u0.13용).
  - AudioMix: 버스 배율, 동시 재생 수, 소리별 배율, 바람·웅웅·물방울·벌레·심장 박동 값.
  - HandRigFeel: 반동, 궤적 표본 수·두께·색, 차지 빛, 운반 부드러움, 무기 떨어뜨리기.
  - 메뉴 `Tools/Feel/Select Feel Settings`(+ Audio Mix·Hand Rig Feel)와 F1 디버그 "Feel 에셋 열기" 버튼을 추가했다.
- **§3 그림·타일**
  - ArtLib가 그림을 찾는 순서: `Art/Overrides/<키>.png` → `Generated/Textures` → 코드 그림. 피벗은 같은 이름 .json → Placeholders .json → 코드 정의 순서로 정한다.
  - `Tools/Art/Export Placeholders`는 98장을 같은 크기로 내보내고 `<키>.json`(pivot·foot)을 함께 쓴다. `List Overrides`와 `Open Overrides Folder`도 추가했다.
  - PixelArtImporter가 Placeholders·Overrides에 .json 피벗과 FullRect를 적용한다.
  - 타일: `Art/Tiles/floor_b{0..3}_{0..3}.asset` 16장, `TileSet.asset`(바이옴 → 바닥 4장 + 벽), `Palette.prefab`. MapView와 TownBackdrop이 TileSet을 쓴다.
  - 빌드는 Generated/Textures도 StreamingAssets로 복사한다.
- **§4 데이터 원본 = Unity**
  - `sync.mjs`는 `--overwrite-unity-data`가 있어야만 돈다. 에디터 메뉴는 경고 창을 띄운다.
  - Unity 쪽 폴더(Overrides·Placeholders·Tiles)는 지우지 않는다.
  - `Tests/GoldenData/`는 Data 사본이다. 전역 SetUpFixture가 Game.Core.Tests를 이 사본으로 돌린다.
  - `Tools/Data/Reload`, F5, F1 버튼을 추가했다. 다음 스폰·층·드롭부터 반영된다(`Core/DataReload.cs`).
  - 불러올 때 검사(`Core/DataCheck.cs`)를 한다:
    - 형식, 빠진 값, 없는 id 참조, 중복 id
    - 결과는 `파일 · 위치 · 값 — 이유` 줄로 나온다.
    - `Tools/Data/Check`로도 돌린다.
- **§5 씬**
  - `World_Gallery.unity`(`Tools/World/Gallery Scene`)를 만들었다. 등록표의 프리팹을 늘어놓고 공격·피격·치명타·사망 버튼이 있다. Feel 값은 바로 반영된다.
  - GameSceneSetup은 씬이 없을 때만 프리팹으로 씬을 만든다.
- **§6** Sim `World.cs`(7개)와 `SkillRunner.cs`(6개)를 partial로 나눴다. 600줄 넘는 파일은 이제 없다.
- **§7 문서**
  - 새 문서: `docs/how-to-modify.md`(몬스터 그림, 흔들림·히트스톱, 새 몬스터, 어픽스, 스킬, 손 리그, 데이터 확인, 월드 갤러리).
  - 갱신: AGENTS.md(§1 데이터 원본, §2 폴더, §2-2 월드 규칙, 결정 기록), game-map.md.

### 구현 메모
- **데이터 다시 읽기는 정적 초기화를 다시 돌린다.**
  - 처음에는 readonly 정적 필드를 데이터 표시로 썼다. 그런데 Mono JIT는 초기화된 readonly 정적 참조를 상수로 접어 넣는다. 다시 읽은 뒤에는 컴파일된 코드가 수거된 옛 개체를 가리킨다.
  - 그 결과 새 도메인에서 `Relic` 초기화가 NullReferenceException을 냈고, 테스트 중 에디터가 멈췄다(Mono 스택 추적 중 충돌).
  - 고친 방법:
    - 다시 읽는 형식(Core·Sim 전체 + ArtLib·FxView·AudioBank·HandRigView의 JSON 필드)의 참조 정적 필드에서 readonly를 뺐다.
    - 진행 중 상태(uid·keySeq·MathRandom·DataDir·Reader·HitstopScale)는 `[KeepOnReload]`로 표시했다.
    - 컴파일러가 만든 람다 캐시 형식(`<>c`)은 대상에서 뺐다. 처음에는 68종이었는데 지금은 38종이다.
  - 테스트 `다시_읽는_형식에_readonly_참조_정적_필드가_없다`가 이 규칙을 지킨다.
- 손맛 값과 Sim:
  - Sim이 받는 값은 `World.HitstopScale`(기본 1) 하나뿐이다. 1이면 계산식도 바뀌지 않는다(`HitstopScale == 1 ? ms : …`).
  - BotRunner는 판마다 1로 되돌린다. 오디오·흔들림 배율도 1이면 같은 식을 쓴다.
- 화면 번쩍임 판을 하나 고쳤다. 흰 점 피벗이 왼쪽 가운데라 예전에는 카메라 오른쪽 반만 덮었다. 프리팹에서 가운데로 옮겨 이제 화면 전체를 덮는다(웹 `cam.flash`와 같음).
- 프리팹의 그림 칸은 비워 둔다. 그러면 코드 그림이 들어간다. 그림을 넣은 변형 프리팹을 만들면 코드 그림 대신 그 그림을 쓴다.
- TownBackdrop은 프리팹 위치가 원본이다. 천막은 Gfx 부품 위치를 기준으로 그린다.

### 검증 (MCP)
- 컴파일 오류 0. EditMode **2,740/2,740** 통과(Game.Core.Tests + Game.Sim.Tests). `Tools/UI/Validate` 0건.
- 봇 5무기 × 3시드: 분할 전 기준(`docs/reports/bot/baseline.json`)과 **같음**. 분할 뒤, 프리팹 전환 뒤, readonly 정리 뒤에 각각 다시 확인했다.
- 플레이 흐름(베이스캠프 → 출발 → 전투 → 처치·전리품 → 레벨업 → 가방 → 탈출 → 정산 → 베이스캠프)에서 오류와 경고 0. 스크린샷은 `docs/screenshots/u0.12.0/`.

---

## [u0.11.0] — 2026-12-08 — UI 프리팹 단순화 (View·Presenter 분리, 공용 위젯, 갤러리, 검사기)

### 요청 배경
- 사용자 결정: UI 보기를 쉽게 바꿀 수 있어야 한다.
  - 프리팹을 원본으로 한다.
  - 코드는 값만 넣는다.
  - 이름으로 찾는 코드는 없앤다.
- u0.10.0과 같은 작업에서 이어서 했다.

### 바뀐 것
- 화면 생성기 `Editor/UiPrefabBuilder*.cs`를 지웠다. 이제 프리팹(`UI/Prefabs/`)이 원본이다. 1회용 `UiSetup`(TMP·글꼴·스프라이트)만 남았다.
- 검사기 `Tools/UI/Validate`(`Editor/UiValidator.cs`)가 보는 것:
  - 필수 참조, Missing Script, 깊이 ≤ 6
  - 이름: PascalCase·기본 이름
  - 글자: 레거시 Text, 장식 Raycast, 투명 글자, 한글 대체 글꼴
  - UiScreens 항목, View 줄 수·금지 코드
  - 콘솔 줄을 클릭하면 그 오브젝트로 간다.
- View Inspector: 필수 참조 상태, Auto Bind, Preview Sample, 참조 선택, 샘플 버튼.
- Hierarchy: View가 참조하는 오브젝트를 굵게 표시한다.
- 샘플:
  - `UiSample`(ScriptableObject) + `UI/Samples/*.asset` 10개(가방 가득·빈 상태·긴 이름·최대 수치 등).
  - View마다 `ApplySample`이 있다.
  - 프리팹 편집 중 넣은 샘플은 저장할 때 되돌린다(`Editor/UiSamplePreview`).
- 갤러리: `Scenes/UI_Gallery.unity` + `UiGallery`.
  - 화면·위젯 목록, 샘플, 해상도 버튼.
  - `Tools/UI/Capture Gallery`로 세 해상도 PNG를 만든다.
- 테스트: EditMode `UiPrefabTests` 5개.
- 고친 것:
  - 문서 글자 스타일 색이 투명하던 문제(결과 화면 목록이 비어 보임)
  - 아이콘 없는 칸이 흰 사각형으로 그려지던 문제
  - 기본 이름 `Text`·`Panel`
- 문서: `docs/ui-guide.md`(사용자용), AGENTS.md §2-1 UI 규칙·§7 결정, `docs/game-map.md`.

### 구현 메모
- 투명 글자의 원인: 생성기의 정적 스타일 배열이 색 상수보다 먼저 초기화됐다(C# 정적 필드는 적힌 순서대로 초기화). 생성기는 지웠지만 같은 실수를 검사기가 잡도록 규칙을 남겼다.
- Preview Sample 되돌림은 넣기 전에 모든 컴포넌트를 JSON으로 저장하는 방식이다. 샘플을 넣은 뒤 같은 오브젝트를 손으로 고치면 그 수정도 되돌아간다(ui-guide에 적음).
- 에디터 Game 뷰 해상도는 공개 API로 바꿀 수 없다. 그래서 갤러리 해상도 버튼은 빌드에서만 창 크기를 바꾸고, 에디터 확인은 캡처 도구로 한다.
- 깊이 규칙은 중첩 프리팹 인스턴스 루트에서 멈춘다. 안쪽은 원본 위젯 프리팹이 따로 검사된다.

### 검증
- 컴파일 오류 0
- `Tools/UI/Validate` 0건
- EditMode 테스트 2,735개 모두 통과
- 스크린샷: `docs/screenshots/u0.11.0/`(해상도마다 40장 + 흐름 6장)
- 보고서: `docs/reports/u0.11.0.md`

---

## [u0.10.0] — 2026-12-08 — UI를 uGUI(Canvas) + TextMeshPro로 전환

### 요청 배경
- 사용자 결정: 에디터에서 UI를 직접 고칠 수 있게 UI Toolkit을 uGUI + TextMeshPro로 바꾼다.
- MCP로 에디터에 붙어 진행한다. u0.11.0(프리팹 단순화)과 같은 작업에서 이어서 했다.

### 바뀐 것
- 패키지: `com.unity.ugui` 2.6.0(TMP 포함)을 추가하고 TMP Essentials를 가져왔다.
- 캔버스: `Resources/UiRoot.prefab`을 씬 `Game.unity`에 넣었다.
  - 캔버스 6층: HUD·패널·모달·툴팁/끌기·알림·튜토리얼, 정렬 10~60.
  - Canvas Scaler 1920×1080, Match 0.5, Pixel Perfect.
  - EventSystem은 InputSystemUIInputModule을 쓴다.
- 화면 20개를 프리팹으로 다시 만들었다(`UI/Prefabs/Screens/`). 공용 위젯 프리팹 40여 개(`UI/Prefabs/Widgets/`).
  - HUD, 알림, 레벨업, 출구 확인, 결과, 일괄 정리, 확인창, 일시정지, 도감, 스킬 정보, 가방, 베이스캠프, 툴팁, 우클릭 메뉴, 감정, 튜토리얼, 잭팟, 끌기, 미니맵, 큰 지도.
- 코드: `Scripts/Runtime/UI/`를 `Core/`(UiRoot·UiScreens·ViewBase·UiPool·UiStateSwitch·UiBox·UiPointer…), `Widgets/`, `Views/`, `Presenters/`로 나눴다.
- 글꼴: `Fonts/TMP/`에 TMP 동적 SDF를 만들었다.
  - 글꼴: Noto Sans KR(기본), Galmuri11(Point).
  - OS 대체 글꼴: Segoe UI Symbol·Historic·Emoji, 맑은 고딕.
  - 기본 스프라이트는 `Generated/UI/`에 있다.
- 월드 글자: `WorldText`·라벨·피해 숫자를 TextMeshPro로 바꿨다(blocked #2 해결).
- UI 위 클릭은 월드 클릭으로 넘어가지 않는다(`GameRunner.PointerOverUi` = EventSystem 광선).
- 지운 것: UI Toolkit UI 전부.
  - `UI/**` UXML·USS
  - `Resources/UiAssets.asset`
  - `UiAssetsBuilder`
  - 옛 `Runtime/UI/*.cs`(GameUi·HudView·OverlayViews·ItemBoard…)
- 사용자 파일 `Assets/UI Toolkit/PanelSettings.asset`은 남겼다. 보고서에 "삭제해도 되는 파일"로 적었다.
- 문서: AGENTS.md(폴더·UI 규칙·결정), `docs/game-map.md`, blocked.md(#1·#2 해결, #3 에디터로 우회)를 고쳤다.

### 구현 메모
- 좌표: 웹 px × 1.5 = 캔버스 단위(`UiRoot.K`). 웹 USS 값을 그대로 곱해 옮겼다.
- 지시서의 "이름으로 찾기"·`UiTheme`·`Build Missing Prefabs`는 u0.11.0 규칙(참조 직렬화, 테마 없음, 생성기 삭제)으로 바로 갔다. 이유는 보고서 4장.
- 스킬 아이콘의 이집트 상형 문자(U+13xxx)가 빠져서 Segoe UI Historic을 대체 글꼴로 넣었다.
- `UiBox`(채움·테두리 메시)에 CanvasRenderer가 없으면 그리지 않는 문제가 있었다. `RequireComponent`를 넣어 고쳤다.
- 캔버스 정렬은 10 간격(10~60)이다. 층 사이에 새 캔버스를 끼울 자리를 남겼다.
- 디버그 HUD(IMGUI)는 그대로 둔다.
- `Packages/manifest.json`에서 사용자가 넣은 MCP 패키지(`com.coplaydev.unity-mcp`) 줄은 커밋에 넣지 않았다. 작업 폴더에는 그대로 있다.
- `ProjectSettings/QualitySettings.asset`의 에디터 자동 변경도 커밋에 넣지 않았다.

### 검증
- 컴파일 오류 0
- EditMode 테스트 2,734개 모두 통과(MCP Test Runner)
- 플레이 흐름(베이스캠프 → 출발 → 레벨업 → 가방 끌기 → 탈출 → 일괄 정리): 콘솔 오류 0, 스크린샷 `docs/screenshots/u0.11.0/flow/`
- 보고서: `docs/reports/u0.10.0.md`

---

## [u0.9.0] — 2026-12-07 — U4b TS 이식 버그 수정

### 요청 배경
- U1에서 웹과 똑같이 옮긴 TS 버그 5개를 패리티 확인(u0.8.0) 뒤에 **Unity 쪽에서만** 고친다.
- 영향받는 골든은 "Unity 기준"으로 바꾼다.

### 바뀐 것
- rng: 상태를 32비트로 자른다. 웹은 2^53을 넘으면 수열이 망가지고, 시드 1에서는 4,917,760번째 호출부터다.
- 유물: relic.ts import에 기대던 숨은 훅을 없애고 Relic을 직접 부른다. `Items.SetRelicHooks`를 지웠다.
- describeRange: 범위에도 부호를 붙인다(`피해 +8~14%`).
- 세이브: 설정 병합에서 저장된 null 값은 기본값을 덮지 않는다.
- pullPlan: 모르는 몬스터 종류는 끌어오지 않는다(거리 0).
- 골든:
  - `Tests/Golden/Unity/<module>.unity.json`이 있으면 그 케이스는 Unity 기준과 비교한다. 지금은 `stats.labels` 하나이고, 테스트 이름에 `[Unity기준]`이 붙는다.
  - 새 동작은 `UnityBasisTests` 7개로 고정했다.

### 구현 메모
- rng 수정은 세이브에 영향이 없다(rng 상태를 저장하지 않음). 시드 재현은 약 490만 번 호출까지 웹과 같다.
- 모르는 pull 종류를 "일반"이 아니라 "움직이지 않음"으로 정했다. 새 등급이 생기면 그때 명시하게 하려는 것이다.
- 설정 null 건너뛰기는 settings에만 적용했다. stats·records 등 다른 병합은 웹과 같다(지시 범위).
- 웹 원본 골든(`<module>.json`)은 손대지 않았다. `npm run golden`은 Unity 폴더를 덮어쓰지 않는다.

### 검증
- 컴파일: Core+Sim+Art, Runtime+Editor, 테스트 어셈블리 오류 0
- 실행은 blocked #3으로 막혀 있다.
- 보고서: `docs/reports/u0.9.0.md`

---

## [u0.8.0] — 2026-12-07 — U4a 패리티 점검·성능·Windows 빌드

### 요청 배경
- U4a 범위:
  - 웹 v0.1.0~v0.19.1 기능 패리티 점검표
  - 봇 ±10% 비교
  - 풀링·전투 루프 할당 제거와 전후 표
  - Windows IL2CPP 빌드 스크립트·자동 확인
  - Steam 스텁

### 바뀐 것
- `docs/parity.md`: 64항목. ✅51 · 🟡9 · ⛔4이고, 항목마다 확인 방법과 차이를 적었다.
- 클릭 대상 연결: 라벨 클릭 줍기, 접힌 더미 → 주변 패널, 출구·보스 포탈·무너진 갱 클릭. u0.7.0까지 빠져 있던 누락이다.
- 화면에 새로 넣은 것:
  - 라벨 끌어서 연속 줍기
  - 상황별 커서 4종(조작 안내에 범례)
  - 커서 아래 몬스터 표적 링
  - 출구·포탈·무너진 갱 라벨(가까우면 강조)
  - 사거리 링과 "사거리 밖" 글자
  - 베이스캠프 배경
- 성능:
  - `FxPool`: 연출 스프라이트·피해 숫자·글자를 재사용한다.
  - `World.Update`에서 매 프레임 `ToList`를 쓰지 않는다.
  - 라벨 서명을 문자열 대신 해시로 만든다.
- 빌드·플랫폼:
  - `Editor/BuildScript`: 메뉴와 `-executeMethod`. IL2CPP x64로 빌드하고, 실패하면 Mono로 다시 빌드한다.
  - `Runtime/SmokeTest`: 실행 인자 `-smoke`·`-botcompare`.
  - `Runtime/Platform/PlatformServices`: 업적·클라우드 스텁.

### 구현 메모
- 클릭·커서 판정은 웹 GameScene과 같은 화면 px 반경을 쓴다(출구·포탈 40, 무너진 갱 36, 숨은 아이템 `spritePickRadius`).
- 풀은 자식·부품이 추가된 오브젝트를 받지 않고 지운다. 잔상·탄피·빔·경고선은 원래대로 만들고 지운다.
- `-smoke`는 메모리 세이브를 써서 실제 세이브를 건드리지 않고, 튜토리얼도 끈다.

### 검증
- Core+Sim+Art와 Runtime+Editor는 컴파일만 확인했다.
- 실행·빌드·봇·Profiler는 막혀 있다(blocked #1·#3·#8·#9).
- 보고서: `docs/reports/u0.8.0.md`

---

## [u0.7.0] — 2026-12-07 — U3c 베이스캠프·아웃게임·튜토리얼

### 요청 배경
- U3c 범위: 베이스캠프(TownScene)와 시설 패널, 일시정지 메뉴(설정·키 설정), 도감, 스킬 정보, 튜토리얼, 웹 세이브 가져오기, 결과 화면 → 베이스캠프

### 바뀐 것
- **흐름**:
  - 게임을 켜면 베이스캠프에서 시작한다. "출발"을 누르면 원정이 시작된다.
  - 결과 화면 다음은 감정 연출(미감정 장비가 있을 때), 그다음 베이스캠프다.
  - 탈출로 끝났으면 결과 화면에 "일괄 정리 ▶"가 있어 베이스캠프의 일괄 정리 창으로 바로 간다.
  - `GameRunner.GoTown`·`Depart`: 임시 보관함이 차 있으면 출발할 수 없다. 반입 장비가 없으면 기본 보급을 받았다는 토스트가 뜬다.
  - 베이스캠프 환경음 "town"을 튼다.
- **`TownView`** (web TownScene):
  - 창고·반입 장비 보드(ItemBoard 재사용), 기본 보급, 임시 보관함, 재료, 일괄 정리
  - 시설 바 9개와 알림 배지
  - 석판 보관함(합성·석판 가방), 정비 작업대(각인 홈·품질·해체·재련·주력 재굴림·창고 확장, 골드 또는 재료로)
  - 우클릭 메뉴: 반입/창고, 판매, 분해(확인 창), 버리기, 잠금
  - 조작 모드 전환, 전체 화면(F11), 출발
- **`HideoutPanels`**:
  - 보급관(재고·고물상 수레·판매), 개인 수집가, 후원 재단 의뢰, 시설 업그레이드
  - 암시장 4종(석관·상인·석판 맞추기·저주 각인, 확률표·천장 막대)
  - 감정사(유물 단계 감정·암시장 매각·기증), 박물관(기증·전시·기록·잭팟 기록)
- **`PauseMenu`** (web PauseMenu):
  - 메인, 조작 안내, 설정 20줄(+Unity 전용 화면 배율), 키 설정(키보드·마우스 버튼 지정, 맞바꾸기, 기본값), 원정 포기(= 사망 처리), 게임 종료(빌드에서만)
  - 설정이 바뀌면 입력 맵을 다시 만들고 HUD 키 이름과 베이스캠프를 갱신한다.
- **`CodexPanel`(K)**: 진행 바와 마일스톤 눈금, 고대 주문·주문 공명·석판 사전·상태 반응 탭
- **`SkillInfoPanel`(C/S)**: 스킬별 기본 → 카드 → 장비 → 최종 표, 변형 카드, 장비 출처(누르면 가방에서 번쩍)
- **`Tutorials`**:
  - 스포트라이트(주변 4면 어둡게 + 강조 테두리)와 단계 카드, 다시 보지 않기, 대기열, ? 버튼
  - 판 중에 뜨면 월드를 멈춘다.
  - 띄우는 시점: Sim `Tutorial` 이벤트, run_start(1.7초), rc_<행동>(2.6초·장비가 바뀔 때), levelup, boss_choice, cleanup, 시설 탭, 암시장 하위 탭
  - 대상 CSS 선택자는 클래스 조회로 바꾼다 (`[속성]`은 무시).
- **잭팟 연출**: 금색 섬광, 패널 흔들림, 큰 글씨
- **Sim**: `GameSession.AbandonRun`(web abandonRun), `World.RaisePlayerDied`
- **개발 메뉴** (F1, 베이스캠프): 웹 세이브 가져오기(`persistentDataPath/import/v3.json`·`v2.json`·`v1.json` → 기존 마이그레이션 그대로), 골드 추가, 튜토리얼 끄기. 판 중 HUD에 "캠프" 버튼
- 이전 임시 일시정지 창(OverlayViews.TogglePause)은 지웠다.
- `UI/Town/Town.uss`

### 구현 메모
- 베이스캠프 배경(모래 바닥 타일·모닥불·천막·포탈 그림)은 아직 그리지 않았다. 지금은 단색 배경이다.
- 키 지정은 Input System의 `Keyboard.allKeys`에서 이번 프레임에 눌린 키를 찾아 웹 키 이름으로 바꾼다 (`PauseMenu.KeyName`, InputBridge.PathOf의 반대). 지정을 기다리는 동안에는 게임 입력을 받지 않는다.
- 일시정지 중에는 월드뿐 아니라 연출(dt)도 멈춘다.

### 검증
- `build.sh`, `build-runtime.sh`(runtime ok / editor ok), `build-tests.sh` 모두 컴파일 오류 0
- 테스트 추가:
  - 원정 포기 → 사망 결과 (두 번 불러도 한 번)
  - 임시 보관함이 있으면 출발 불가, 기본 보급
  - 튜토리얼 데이터 읽기
- 실행 확인은 막혀 있다 (blocked #1·#3).

---

## [u0.6.0] — 2026-12-07 — U3b 가방·창고·아이템 UI

### 요청 배경
- U3b 범위: 아이템 아이콘, ItemBoard(격자 끌어다 놓기), Tooltip(비교), InventoryPanel, ContextMenu, SocketOverlay, Identify, BulkCleanup

### 바뀐 것
- **Art**:
  - `Ctx2D.cs`: HTML Canvas2D의 일부를 흉내 낸다.
    - 경로: moveTo·lineTo·quadraticCurveTo·arc·ellipse·rect·roundRect
    - 채우기는 nonzero, 선은 거리 기반으로 그린다.
    - 선형·원형 그라데이션을 지원한다.
    - 글자는 Texts로 모은다.
  - `Icons.cs`: web view/icons.ts의 아이템 아이콘을 그리기 명령 그대로 옮겼다 (장비 40여 종, 석판, 소모품).
  - `Canvas.Shade`: 점마다 색을 정해 채운다 (그라데이션용).
- **Sim** `ItemActions.cs`:
  - `EquipRules.EquipFrom`·`UnequipTo`·`CanTakeRune` (web ItemBoard 장착 규칙)
  - GameSession:
    - `Socket`(석판·현장 감정 키트), `CelebrateRuneword`, `CheckResonances`, `OnCodexGrew`
    - `NearbyRows`·`NearbyClick`·`PickAllNearby`·`EquipFromGround`, `WeaponSwapLines`
  - 장비가 바뀌면 공명을 확인한다 (web onEquipmentChanged와 같다).
  - 줍기에서 빌드 연결 장비 토스트·FeedLine 이벤트를 웹과 같게 했다.
- **Runtime UI**:
  - `ItemIcons`: 텍스처 캐시, 아이콘 요소(문양 글자·각인 홈 레이어·고대 주문 금색 선·잠금), 바닥 아이템 스프라이트
  - `ItemTooltip`:
    - 웹 툴팁의 모든 줄: 주력, 품질, 베이스, 옵션, 발동·변환·변형, 유니크, 석판, 고대 주문 범위·완벽, 공명, 연결 스킬·우클릭
    - 장착 비교, 무기 교체 미리보기
    - `TooltipView`가 위치를 잡는다.
  - `ItemBoard`: 장비 10칸 배치(웹 SLOT_LAYOUT)와 격자를 지원한다.
    - 끌기: 유령 그림, 놓을 자리 초록·빨강
    - 석판 끌기 미리보기: 다음 홈 번호, 주문 진행도, 박을 수 없으면 붉은 테
    - 우클릭: 장착·해제·메뉴
    - 밖으로 끌기: 버리기
    - 바닥 '주변' 목록에서 끌어오기
  - `InventoryPanel` (I·TAB): 주변 목록(클릭·Shift·Ctrl·모두 줍기·장비 제외), 장비, 안전 주머니, 가방, 스탯
  - `Menus`: 우클릭 메뉴, 확인 창
  - `IdentifyView`: 감정 카드 연출, 건너뛰기, ESC
  - `BulkCleanupView`: 조건, 미리보기, 판매·분해
  - 머리 위 줍기 피드
  - HUD 칸 마우스 툴팁
  - 결과 화면에서 미감정 장비가 있으면 감정 연출로 넘어간다.
- 바닥 아이템이 아이템 아이콘으로 보인다 (이전에는 색을 입힌 조각 그림).
- `UI/Items/Items.uss`

### 구현 메모
- 아이콘의 글자(석판 문양 등)는 Canvas에 그리지 않고 UI Label로 겹친다.
  - 글꼴 그리기를 엔진 비의존 코드로 옮기지 않으려고 이렇게 했다.
  - 그래서 바닥 아이템 스프라이트에는 석판 문양 글자가 없다. 판 위에서는 라벨이 이름을 보여 준다.
- 원형 그라데이션은 끝 원 중심으로부터의 거리 비율로 근사했다. 웹 아이콘은 두 원의 중심이 같거나 가까워 차이가 작다.
- shadowBlur(석판 문양 빛)는 Label textShadow로 대신했다.

### 검증
- `build.sh` · `build-runtime.sh`(runtime ok / editor ok) · `build-tests.sh` 컴파일 통과
- 테스트 추가: 양손 무기·보조구 규칙, 바닥 장비 바로 장착·주변 목록, 석판 박기, 모든 베이스 아이콘이 그려지는지, Ctx2D 원·반원 면적
- 실행은 막혀 있다 (blocked #1·#3).

---

## [u0.5.0] — 2026-12-07 — U3a UI 기반·HUD·전투 UI

### 요청 배경
- U3a 범위 (claude-code-prompt-unity-U2-U4.md):
  - UI Toolkit 기반(테마·PanelSettings·글꼴)과 UiStack 이식
  - HUD: 구슬·스킬 칸·우클릭 칸·경험치·미니맵·알림·저체력 비네트
  - 전투 UI: 레벨업 카드·보스 체력바·결과 화면

### 바뀐 것
- **UI 기반**:
  - `UI/Common/theme.uss`: 웹 ui.css 변수·버튼·오버레이
  - `UI/Common/RuntimeTheme.tss`
  - `Runtime/UI/UiRoot.cs`: PanelSettings를 코드로 만들고(기준 1280×720) 층 4개를 둔다(월드·HUD·오버레이·알림). 마우스가 UI 위인지 판정하고 ESC를 처리한다.
  - `UiAssets` 목록: `Editor/UiAssetsBuilder.cs`가 `UI/**`의 UXML·USS와 글꼴을 모아 `Resources/UiAssets.asset`을 자동으로 만든다.
  - 글꼴: `Assets/_Project/Fonts/` (Noto Sans KR · Galmuri, OFL)
- **Sim**:
  - `UiStack.cs`: 웹 UiStack 이식. [Ignore]돼 있던 테스트 3개를 다시 켰다.
  - `MinimapModel.cs`: 밝히기·아이콘·진행 방향 (web Minimap.ts 로직, GameScene.minimapIcons)
  - `GameSession.BuildGateInfo`: 확인창 정보 (web openZoneGate·openPortal)
- **HUD** (`UI/Hud/Hud.uxml·uss` + `Runtime/UI/HudView.cs`), web Hud.ts 그대로:
  - 체력·기력 구슬, 경험치
  - 칸: 우클릭·좌클릭·스킬 4칸·구르기. 재사용 대기는 부채꼴 `CooldownElement`(Painter2D)로 그린다.
  - 충전 수, 잠금, 기력 부족, 쓸 수 있게 될 때 테두리 강조(+mana_ready 소리)
  - 버프, 대상 프레임, 보스 체력바·경직 바, 맵 정보, 스킬 실패 문구, 벨트 구급 상자, 저체력 비네트(박동)
- **알림** (`NotifyView`): 배너(하나만), 토스트(쌓임)
- **오버레이** (`OverlayViews`):
  - 레벨업 3지선다: 새로고침·슬롯 교체·장비 시너지 배지·숫자키, 0.9초 잠금 규칙
  - 포탈·출구 확인창: 탈출·더 깊이·구역, '희귀 이상일 때만 묻기' 체크
  - 결과 화면(ResultScene)
  - ESC 일시정지 메뉴(계속·포기)
- **미니맵** (`MinimapView`): 밝힌 칸을 텍스처에 한 번씩 찍는다. 아이콘 11종과 플레이어 화살촉, 휠 확대, M 큰 지도.
- GameRunner에 연결:
  - 배너·토스트·레벨업·확인창·결과·스킬 실패·스킬 사용·기력 반짝임 이벤트
  - UI 위 클릭은 월드에 전달하지 않음
  - ESC → UiStack → 일시정지
- 디버그 HUD의 레벨업·결과 창은 UI 자산이 없을 때만 나온다.

### 구현 메모
- USS에 그라데이션·keyframes가 없어 다음과 같이 대체했다:
  - 스킬 칸 바탕: radial-gradient → 스킬 색과 바탕색을 섞은 단색
  - 재사용 대기: conic-gradient → Painter2D 부채꼴
  - 비네트 박동: C#에서 sin
- 글자의 HTML 태그는 UI Toolkit 리치 텍스트(`<color>`·`<b>`·`<size>`)로 옮겼다.
- 결과 화면의 '감정하기'(Identify)와 '일괄 정리'는 U3b·U3c 범위다. 지금은 '베이스캠프로' 버튼이 새 판을 시작한다.
- 장비 강화 출처(⚙ 배지)는 U3b의 아이템 UI와 함께 붙인다.

### 검증
- `build.sh`(Core+Sim) · `build-runtime.sh`(runtime ok / editor ok) · `build-tests.sh` 컴파일 통과
- 테스트 추가:
  - Sim: 미니맵 밝히기·아이콘, 확인창 정보
  - Core: UiStack ESC, 공격 중 방향 고정, 우클릭 자세 표
- 실행은 하지 못했다:
  - 테스트 DLL 실행은 V3가 막았다 (blocked #3).
  - 에디터 MCP가 연결되지 않아 화면을 확인하지 못했다 (blocked #1).

---

## [u0.4.0] — 2026-12-07 — U2b 스킬·우클릭·탐험·사운드·탈출 흐름

### 요청 배경
- U2b 범위:
  - 모든 스킬과 레벨업 선택
  - 우클릭(6행동 + 밀기), 발굴, 랜턴
  - 함정, 파괴 오브젝트, 보스, 도굴꾼
  - 전리품 라벨
  - 탈출 흐름
  - ZzFX, 환경음
  - 세이브
  - 봇 비교, 프로파일링, 영상

### 바뀐 것
- **Sim** (웹 `src/game` 나머지):
  - `Hazards.cs`:
    - TrapSystem: 굴러오는 바위, 화살 구멍, 꺼지는 바닥, 랜턴으로 드러내기
    - BreakableSystem: 드문 오브젝트 빛, 위험 단서(흔들림), 저주 스카라베, 독가스
  - `DigSystem.cs`: 흔적 배치·드러내기, 바늘 게이지 3회, 소음, 보상·무너짐
  - `RightClickSystem.cs`:
    - 막기·패링·반사
    - 비추기(기름)
    - 차지 강타 3단계
    - 끌어당기기(보스면 내가 끌려감)
    - 정조준
    - 밀쳐내기
    - 자세·HUD 정보
  - `GameSession`:
    - 위 시스템을 웹과 같은 순서로 만든다. 순서는 rng 소비 순서와 같다: 필드 → 출구 → 함정 → 오브젝트 → 발굴 계획 → 발굴 → 우클릭.
    - 함정·오브젝트·우클릭은 히트스톱 중 멈추고, 발굴은 실시간으로 돈다.
    - 튜토리얼 신호(sealed·trap·breakable·first_dig)를 낸다.
    - 오브젝트가 부서지면 드랍이 나오고, 랜턴 기름통이 나올 수 있다.
  - `World.RcPoseFn`: 우클릭 자세를 리그에 넘긴다.
  - `SimFx.RigPlayRc`: 리그에 우클릭 동작(패링·당기기·밀기)을 재생시킨다.
- **Runtime**:
  - `HazardView`:
    - 함정 그림(바위·화살·구멍 빛·금 간 바닥)
    - 드묾 빛, 독가스
    - 발굴 흙더미·구덩이와 바늘 게이지
    - 우클릭 그림(막기 호·빛 부채꼴·차지 원·조준선·작살 줄)
    - 위험 표시
    - 탈출 정신 집중 원
  - `Gfx`: Phaser Graphics 같은 즉시 모드 메시(채움·선·호).
  - `EntityViews` 전리품 라벨: 웹 Loot.ts의 relayout과 근처 공개를 옮겼다.
    - `LabelLayout` 배치: 더미, 접힌 라벨, 화면 안으로 당기기
    - 연결선, 다시 배치할 조건
  - `AudioBank`:
    - 환경음: 바이옴별 바람·웅웅거림 반복 클립, 물방울·벌레 무작위
    - 저체력 심장 박동
    - 환경음 버스 볼륨, 지연 재생
  - 입력: rightClick 액션 → `Rc.Down/Up`. 리그 hold 자세·바라볼 방향.
  - ActorView에 `wobble`(위험 단서)을 추가했다.
  - 디버그 HUD에 우클릭·함정·발굴 상태를 표시하고, `함정 작동`, `기름 +50` 버튼을 추가했다.
- **테스트**: `SimTests` +4. 내용:
  - 필드·보스방 함정과 오브젝트 유무
  - 함정 작동
  - 발굴 3회 완료
  - 우클릭 행동과 밀쳐내기 쿨다운

### 구현 메모 (판단한 것)
- 그림은 Sim 상태를 매 프레임 읽어 다시 그린다. 웹처럼 시스템이 직접 이미지를 들고 있지 않는다. Sim에서 엔진 의존을 빼기 위해서다.
- 환경음:
  - WebAudio 그래프(갈색 잡음 → 대역 통과 + LFO) 대신 4초 반복 클립을 미리 계산한다.
  - 이음매가 나지 않게 LFO와 웅웅거림 주파수를 4초 주기에 맞췄다. 바람 LFO 0.09→0.25Hz, 웅웅 48.7→48.75Hz, 96.3→96.25Hz. 느낌은 비슷하지만 값이 웹과 정확히 같지는 않다.
- 레벨업 선택(디버그 HUD), 모든 스킬(SkillRunner), 보스·도굴꾼(MonsterAI), 세이브(FileSaveStore)는 u0.3.0에서 이미 들어갔다.

### 검증
- `build.sh`(Core+Sim+Art), `build-runtime.sh`(Runtime·Editor), `build-tests.sh`(NUnit 테스트) 컴파일: **오류 0**.
- **실행 검증은 못 했다**:
  - 새로 빌드한 DLL을 보안 소프트웨어가 막는다(blocked #3).
  - 봇 ±10% 비교, 프로파일링, 영상은 blocked #6·#7.
  - 에디터 연결(#1)과 V3 예외(#3)가 풀리면 `simcheck smoke`, 봇, Test Runner를 먼저 돌릴 것.

---

## [u0.3.0] — 2026-12-07 — U2a 월드·이동·기본 전투·손 리그

### 요청 배경
- `claude-code-prompt-unity-U2.md`와 `-U2-U4.md`의 U2a: 게임 로직(Sim) 이식, 코드로 만드는 Game.unity, 등각 타일맵과 바이옴 그림, Pixel Perfect 카메라, 클릭 이동·WASD·대시, 손 분리형 리그, 몬스터와 기본 전투, 디버그 HUD, Sim 테스트.

### 바뀐 것
- **Sim** (`Scripts/Sim`, asmdef Game.Sim, 엔진 비의존): 웹 `src/game` 로직 전체 이식.
  - World, PlayerController, SkillRunner(주력·액티브·변형 전부), MonsterAI·BossAI, Procs, Spawner, Loot, RunState
  - 흐름: GameSession(웹 GameScene), Departure
  - 봇: CombatBot·BotRunner
  - 연출·소리는 `SimFx` 이벤트로 쌓인다.
- **Art** (`Scripts/Art`, Game.Art, 엔진 비의존):
  - `Raster`: Phaser Graphics와 같은 이름의 명령을 쓰는 래스터라이저. 4×4 표본 안티에일리어싱, Phaser 색 darken/lighten(HSV).
  - `Textures`: view/textures.ts 이식. 타일·이펙트·캐릭터·바이옴 4종·파괴 오브젝트·주먹, 67+개.
  - `Zzfx`: ZzFX 이식. `Png`·`Bake`가 `Generated/Textures/*.png` 97개와 `Generated/Audio/*.wav` 76개를 굽는다.
- **Runtime** (`Scripts/Runtime`, Game.Runtime):
  - GameRunner: 세션·뷰·입력·맵 전환.
  - MapView: 바닥 Isometric Tilemap, 벽·장식, fadeWalls.
  - ActorView: 그림자·체력바·무력화 게이지·방패, 피격 번쩍임·찌그러짐·돌진·준비 자세·넘어짐.
  - HandRigView: HandRig.ts 전체. 5방향+반전 3, 주먹 2개, 무기 32방향, 앞/뒤 층 히스테리시스, 키프레임 동작, 내려 들기, 궤적, 사망 시 무기 떨어뜨림.
  - FxView: fx.ts 전체 이벤트.
  - EntityViews: 몬스터·투사체·덫·깃발·포탑·장판·전리품 라벨·포털, 시체·잔해.
  - CameraRig: Pixel Perfect 960×540/640×360, 따라가기, 커서 쪽 앞당기기, 흔들림, 섬광.
  - InputBridge: keybinds.json에서 Input System 액션 맵을 만든다.
  - AudioBank: ZzFX 소리 재생, 동시 재생 수 제한.
  - WorldText.
  - `Debug/DebugHud`(IMGUI, F1): 상태, 레벨업 선택, 무기 바꾸기, 맵 이동, 속도, 화면 크기, 조작 방식, 저장.
- **Editor**: `GameSceneSetup`이 Game.unity를 코드로 만든다. 에디터가 스크립트를 다시 불러올 때 씬이 없으면 자동으로 만든다. 같이 하는 일:
  - 빌드 씬 목록에 넣는다.
  - URP 2D 정렬 축을 정한다.
  - `Tools/Bake Generated` 메뉴를 추가한다.
- **Core**:
  - `SkillConfig.LevelUpHealPct` 필드를 추가했다(데이터에 있던 값).
  - `HandAnims.HAND`가 `Data/Overrides/handAnims.json`이 있으면 덮어쓴다.
- **세이브**: `Sim/FileSaveStore` — persistentDataPath/saves, 원자적 쓰기와 `.bak` 1개.
- **도구** (`tools/simcheck`, Unity 없이 Unity 내장 .NET SDK로):
  - 봇 실행.
  - `smoke`, `preview`(맵 소프트웨어 렌더 PNG), `atlas`, `bake`, `zzfx`(웹과 비교).
  - `build-runtime.sh`: Runtime·Editor를 Unity DLL에 대고 컴파일 검사.
  - `build-tests.sh`: 헤드리스 NUnit.
- **테스트**: `Tests/Sim/SimTests.cs`(Game.Sim.Tests) 8종.
- **문서**:
  - `docs/game-map.md`(웹 게임·뷰 계층 ↔ Unity)
  - AGENTS.md 결정 15건과 PC 자원 규칙
  - `docs/progress.md`, `docs/reports/blocked.md`, `docs/reports/u0.3.0.md`

### 구현 메모 (판단한 것)
- Unity 에디터 MCP가 연결되지 않아 에디터 안에서 하는 일을 할 수 없었다(blocked #1). 이 일들이 막혔다:
  - 씬 만들기, 플레이, 스크린샷, Test Runner
  - 대신 한 것:
    - 모든 C#을 Unity 관리 DLL에 대고 csc로 컴파일 검사했다.
    - Sim은 헤드리스로 실제 실행해 검증했다(봇·smoke).
    - 그림은 소프트웨어 렌더로 확인했다.
  - 씬은 에디터가 다음에 스크립트를 다시 불러올 때 자동으로 생긴다.
- 그리는 순서는 웹 `depthOf`를 그대로 sortingOrder로 쓴다(×8). 액터는 SortingGroup 하나로 묶어서, 손·무기의 앞/뒤는 그룹 안 순서로 정한다.
- 웹은 장식을 놓기 전에 바닥·벽을 그린다. 그래서 장식 칸 밑에도 바닥이 있고, 장식 칸 둘레에는 벽이 없다. 이 동작을 `World.ViewFloor/ViewWall`로 옮겼다.
- Phaser `Color.darken/lighten`은 HSL이 아니라 HSV의 V를 ±amount/100만큼 바꾼다. Phaser 3.80 소스로 확인했다.
- ZzFX: 노이즈가 없는 25개는 웹과 같고, 노이즈가 있는 51개는 큰 인수 sin의 정밀도 차이로 비트 단위까지는 같지 않다(blocked #5).

### 검증
- `build-runtime.sh`: Core+Sim+Art+Runtime, Editor 컴파일 **오류 0**.
- `simcheck smoke`: 1~4층 세션 생성·2초 진행, 봇 결정성, HSV 색, 벽 크기, 파일 세이브·백업 **전부 통과**.
- 봇 6무기 1층: 예외 0. 웹 v0.15 봇 결과와 비슷하다 — kit 시드 1은 레벨 8, 처치 105, 맵 시간 169초·118초.
- 소프트웨어 렌더 미리보기: `docs/screenshots/u2a/preview-depth1~4.png`, `textures-atlas.png`.
- 에디터 Test Runner(Core 골든 2,409 + 이식 289 + Sim 8)와 플레이 스크린샷은 에디터 연결 뒤에 해야 한다(blocked #1, #3).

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
