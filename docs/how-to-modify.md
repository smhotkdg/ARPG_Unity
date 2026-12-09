# 게임 고치는 법 (u0.12.0~)

에디터에서 직접 고치는 방법을 짧게 정리한 문서입니다. UI 화면 고치는 법은 [ui-guide.md](ui-guide.md)에 있습니다.

> 원칙
> - 수치(몬스터 체력, 스킬 계수, 드롭)는 `Assets/_Project/Data/*.json`에 있습니다. u0.12.0부터 **Unity가 원본**입니다.
> - 손맛(흔들림, 멈춤, 숫자, 소리)은 `Settings/Feel/*.asset`에 있습니다.
> - 모양(그림, 위치, 순서)은 프리팹과 `Art/Overrides/`에서 고칩니다.
> - 코드는 고치지 않아도 됩니다.

---

## 1. 몬스터·물건 그림 바꾸기

1. 메뉴 **Tools/Art/Export Placeholders**를 누릅니다.
   - `Assets/_Project/Art/Placeholders/`에 지금 쓰는 그림이 모두 PNG로 나옵니다. 크기는 원본과 같습니다.
   - `<키>.json`에는 기준점(발 위치)이 들어 있습니다.
2. 바꿀 그림을 찾습니다. 몬스터는 id와 이름이 같습니다(예: `mummy_laborer.png`). 바닥은 `floor_b<층>_<번호>`, 벽은 `wall_b<층>`입니다.
3. 고친 PNG를 **`Assets/_Project/Art/Overrides/`**에 **같은 이름**으로 넣습니다.
   - 크기를 바꿔도 됩니다. 기준점은 비율로 유지됩니다.
   - 기준점을 바꾸려면 같은 이름의 `.json`에 `{"pivot": [0.5, 0.9]}`를 적습니다(왼쪽 위 0,0 → 오른쪽 아래 1,1).
4. 플레이하면 바로 바뀝니다. 가져오기 설정(Point, 압축 없음, PPU 64)은 자동으로 맞춰집니다.
- 확인: **Tools/Art/List Overrides**는 덮어쓴 그림 목록을 보여 주고, 모르는 키는 따로 표시합니다.
- 한 몬스터만 프리팹으로 따로 만들려면 `World/Prefabs/Monster.prefab`의 변형(Prefab Variant)을 만들어 Body에 그림을 넣습니다. 그다음 `World/WorldPrefabs.asset`의 **Monsters** 목록에 `몬스터 id → 프리팹`을 추가합니다.

## 2. 화면 흔들림·멈춤(히트스톱)·피해 숫자 바꾸기

1. 메뉴 **Tools/Feel/Select Feel Settings**(또는 게임 중 F1 → **Feel 에셋 열기**)를 엽니다.
2. Inspector에서 값을 고칩니다. 플레이 중에도 바로 반영됩니다.

| 항목 | 뜻 |
|---|---|
| Shake Mul | 흔들림 세기 배율 (0 = 끔) |
| Shake Decay | 흔들림이 끝으로 갈수록 줄어드는 정도 (0 = 웹과 같음) |
| Hitstop Scale | 때릴 때 멈추는 시간 배율 (0 = 끔) |
| Flash Ms | 맞았을 때 흰색 번쩍임 길이 |
| Number Size / Crit Size / Number Rise / Number Dur | 피해 숫자 크기, 올라가는 높이, 시간 |
| Number Color / Crit Color / Hurt Color | 피해 숫자 색 |
| Follow Lerp / Look Ahead | 카메라가 따라오는 속도, 앞을 보는 거리 |
| Zoom Levels | 화면 크기 단계 (보통, 크게) |

- 소리 크기는 **Tools/Feel/Select Audio Mix**에서 바꿉니다. 효과음별 배율은 **Sounds** 목록에 `이름 → 배율`로 추가합니다.
- 손에 든 무기의 반동과 궤적은 **Tools/Feel/Select Hand Rig Feel**에서 바꿉니다.
- 봇과 테스트는 이 값을 쓰지 않습니다. 그래서 손맛을 고쳐도 게임 수치 검사는 바뀌지 않습니다.

## 3. 새 몬스터 추가하기

1. `Assets/_Project/Data/monsters.json`의 `monsters`에 항목을 하나 복사해 넣고 `id`, `name`, `hp`, `damage`, `xp`를 고칩니다.
2. 어느 층에 나올지 정하려면 같은 파일 `monsters.json`의 `spawns` → 층 → `weights`에 `"새id": 무게`를 추가합니다.
3. 그림은 위 1번처럼 `Art/Overrides/<새id>.png`로 넣습니다. 없으면 기본 미라 그림을 씁니다.
4. 메뉴 **Tools/Data/Check**를 누릅니다. 문제가 있으면 `파일 · 위치 · 값 — 이유`가 콘솔에 나옵니다.
5. 게임 중에는 **F5**(또는 F1 → 데이터 다시 읽기)를 누릅니다. 다음에 나오는 몬스터부터 바뀝니다.

## 4. 아이템 옵션(어픽스) 바꾸기

- `Data/affixes.json`의 `affixes`에서 `min`, `max`(값 범위), `slots`(붙는 장비 칸)를 고칩니다.
- 새 옵션을 만들려면 기존 항목을 복사해 `id`를 바꿉니다. `type`은 `prefix`/`suffix`이고, `stat`은 게임이 아는 능력치 이름이어야 합니다(기존 항목에 있는 이름을 쓰세요).
- F5를 누르면 **다음에 떨어지는 아이템부터** 바뀝니다. 이미 가진 아이템은 그대로입니다.

## 5. 스킬 수치 바꾸기

- `Data/skills.json`의 `skills`에서 스킬 id를 찾아 `params`(예: `damage` 계수, `radius`, `atkSpeed`, `knockback`)를 고칩니다.
- 레벨업 카드 강화는 `Data/skillCards.json`의 `cards`에 있습니다.
  - `skill`: 대상 스킬 id. `skills.json`에 있어야 합니다(Tools/Data/Check가 확인합니다).
  - `param`: 올릴 값 이름. `mul`은 한 번에 오르는 비율, `max`는 최대 횟수입니다.

## 6. 손 리그(무기 쥐는 모양) 고치기

- 덮어쓰기 파일은 `Assets/_Project/Data/Overrides/handAnims.json`입니다. 원본 `Data/handAnims.json`은 그대로 둡니다.
- 위치나 각도를 숫자로 바꾸고 플레이해서 확인합니다.
- u0.13.0에서 **Tools/Art/Hand Rig Editor** 창(끌어서 고치기, 저장 전 차이 보기)이 생깁니다.

## 7. 데이터를 고친 뒤 확인하기

1. **Tools/Data/Check**: 형식, 빠진 값, 없는 id 참조, 중복 id를 검사합니다. 게임 시작 때도 자동으로 검사합니다.
2. **Window/General/Test Runner → EditMode → Run All**
   - 골든 테스트는 `Tests/GoldenData/`의 고정 사본을 읽습니다. 그래서 밸런스를 고쳐도 깨지지 않습니다.
   - 깨지는 테스트가 있으면 규칙 코드가 바뀐 것입니다.
3. **Tools/Bot/Run Bot Set**: 무기 5종 × 시드 3으로 봇을 돌려 기준(`docs/reports/bot/baseline.json`)과 비교합니다.
   - 밸런스를 일부러 바꿨다면 결과가 달라지는 것이 정상입니다.
   - 새 기준으로 삼으려면 **Tools/Bot/Save As Baseline**을 누릅니다.
4. 웹 저장소에서 데이터를 다시 가져오는 **Tools/Sync Data & Art**는 Unity에서 고친 데이터를 **덮어씁니다**. 경고 창이 뜨면 신중히 결정하세요.

## 8. 월드 프리팹 한눈에 보기

- 메뉴 **Tools/World/Gallery Scene** → 플레이합니다.
  - 등록된 프리팹(플레이어, 몬스터, 보스, 전리품, 포탈, 이펙트…)이 한 줄로 나옵니다.
  - **공격 / 피격 / 치명타 / 사망** 버튼으로 연출을 봅니다. Feel 값을 고치면 다음 버튼부터 반영됩니다.
- 프리팹 목록은 `World/WorldPrefabs.asset`입니다. 칸이 비면 기본 프리팹을 씁니다.

## 9. 카툰(흑백 잉크 낙서풍) 그림 넣기 (u0.14.0~)

1. GPT로 만든 시트를 `ArtSource/cartoon/<분류>/<이름>.png`에 넣습니다(Assets 밖). 이름과 칸 수는 `ArtSource/cartoon/layout.json`의 `sheets`에 있습니다.
2. 메뉴 **Tools/Art/Process Cartoon Sources**를 누릅니다.
   - 칸을 잘라 여백을 지우고, 발 위치를 피벗으로, 고품질로 줄여 `Assets/_Project/Art/Cartoon/<분류>/<키>.png`(+ `.json`)에 둡니다.
   - 결과 표는 `docs/art/cartoon-status.md`(있음 / 없음 / 크기가 이상함). 칸이 빠진 시트는 빠진 키를 적습니다.
3. 플레이하면 바로 바뀝니다. 그림이 없는 키는 기존 그림을 부드럽게 키워 잉크로 씁니다.
- 크기는 같은 키의 도트 그림에 맞춥니다. 더 크게: 그 그림의 `.json`에 `"scale": 1.2`.
- 피벗: `.json`의 `"pivot": [x, y]`(왼쪽 위 0,0 → 오른쪽 아래 1,1).
- 선이 너무 가늘면: `layout.json` 분류의 `lineTargetPx`(1080p 화면 굵기 목표)·`screenPxPerOutPx`를 고친 뒤 다시 처리합니다.
- 무기 쥐는 점: `Data/weaponAnchors.json` → `cartoon.types.<무기 종류>`(기본) 또는 `cartoon.grips.<그림 키>`(그림별). 같은 종류의 다른 바탕은 `typeKeys` 그림을 `tints` 색으로 씁니다.
- 손 그림 고르기: `Data/handAnims.json` → `rig.cartoonHands`(동작 이름 → open·fist·grip·point).
- 스타일 바꾸기: `Resources/WorldConfig.asset` → *Art Style*, 게임 중에는 F1 → **그림** 버튼. 비교 스크린샷: 플레이 중 **Tools/Capture/Dungeon Compare**.

## 10. 잉크 이펙트 값 고치기 (u0.15.0~)

- `Data/fx.json` → `ink`:
  - `elements`: 원소 색 (`"fire": "#ff6a1a"`). 새 원소는 줄 하나 추가.
  - `cascadeTiers`: 연쇄 깊이 `min`부터 그 단계. `width` 선 굵기, `bright` 밝기, `splat` 얼룩·방울 배율, `edgeScribble` 화면 가장자리 낙서, `shake` 흔들림, `darken` 종이 어둡게(0~1), `glow` 가산 빛남.
  - `splat.max`(품질별 얼룩 수)·`fadeSec`, `budget`(품질별 파티클 수), `impactFrame`, `hopDelay`(연쇄 한 번마다 연출 지연 초), `semitoneMax`.
- 연쇄 소리: `Data/sfx.json` → `zap_hop`·`chain_bind`·`spread`·`overload`·`combo_found`.
- 모양: 번개 `World/Prefabs/Fx/Fx_Lightning`(줄 재질·끝 모양), 방울 `Fx_InkParticles`(중력·크기 곡선), HUD `UI/Prefabs/Screens/Cascade`(카운터·배너 위치·글꼴).
- 확인: 플레이 중 \` 콘솔 `cascade 9 lightning` / `cascade 6 fire spread` / `combo 이름 first`.
