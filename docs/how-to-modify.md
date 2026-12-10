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

## 11. 체인 스킬 추가하기 (u0.16.0~)

1. `Data/skills.json` → `skills`에 한 항목 추가. 일반 액티브(`impl`: cone·nova·blast·line·projectile·turret…)에 두 칸을 더하면 연쇄 스킬이 됩니다:
   ```json
   { "id": "my_bolt", "name": "내 번개", "kind": "active", "tag": "common", "icon": "flare", "target": "point",
     "mana": 12, "cooldown": 1.2, "family": "lightning", "stagger": 70, "anim": "shoot", "impl": "projectile",
     "params": { "damage": 70, "speed": 18, "range": 9 },
     "element": "lightning",
     "mods": [ { "mod": "chain", "n": 2 }, { "mod": "detonate" } ],
     "description": "번개 화살 {damage}% …", "color": "#ffd21a" }
   ```
   - `element`: lightning·fire·cold·water·poison·bleed·curse·earth·physical. 맞은 적에 남는 상태는 `cascade.json elementStatus`.
   - `mods`: chain·bounce·split·spread·detonate·tether·echo·pull. 빈 칸(range·pct·radius…)은 `cascade.json mods` 기본값.
2. `Data/skillCards.json` → `cards`에 강화 카드. `"param": "modN", "add": 1`이면 연쇄 수 +1.
3. 확인: `Tools/Data/Check` → EditMode `CascadeTests` → 플레이 중 레벨업 또는 콘솔 `levelup`.
4. 아이콘: `icon`은 기존 스킬 그림 키 중에서 고릅니다 (`SkillArt`).

## 12. 반지(유물) 효과 추가하기 (u0.16.0~)

`Data/uniques.json` → `uniques`에 `relic: true` 항목을 추가합니다. 일반 유니크 드랍에서는 빠지고, 유물 드랍(깊이 2+ · 보스 · 암시장 · 수집가)으로 나옵니다.
```json
{ "id": "storm_ring", "name": "폭풍 반지", "base": "brass_ring", "relic": true, "art": "relic_storm_ring",
  "effects": [ { "stat": "damagePct", "value": 8 } ],
  "mechanics": { "on": "kill", "chance": 30, "element": "lightning", "pct": 60, "mods": [ { "mod": "chain", "n": 2 } ], "text": "처치 30%: 번개 연쇄 2" },
  "flavor": "…", "minDepth": 2 }
```
- **`on`** (언제 발동하나)

  | 값 | 발동 시점 |
  |---|---|
  | `main` | 주력 적중 |
  | `kill` | 처치 |
  | `struck` | 피격 (가장 가까운 적에게) |
  | `cascade` | 연쇄 전체를 바꾸는 반지 |

  `chance`(%) · `pct`(첫 타격 피해 %) · `element` · `mods`는 스킬과 같은 모양입니다.
- **`on: "cascade"`일 때 쓰는 칸**

  | 칸 | 효과 |
  |---|---|
  | `addChain` + `elements` | 그 원소의 연쇄·튕김·분열·속박 수 +n |
  | `echoChance` · `echoMul` | 메아리 확률·피해 |
  | `prism` | 깊이마다 바꿔 입힐 원소 목록 |
  | `cascadePct` | 연쇄 피해 +% |

- **`special`** (코드에 이름이 있는 동작)

  | 값 | 동작 |
  |---|---|
  | `ouroboros` | 한 번 다시 시작 |
  | `twin` | 짝을 끼면 한 갈래 더 |
  | `void` | 깊이 감소 없음 + `depthPenalty` |

  새 special은 `Sim/Cascade/CascadeEngine.cs`에 한 줄을 추가해야 합니다.
- **그림**: `Art/Overrides/relic_<id>.png`. 없으면 바탕 아이템 그림을 씁니다.
- **드랍 확률**: `Data/cascade.json` → `drops` (normal·elite·boss·bossCount·minDepth).
- **확인**: 플레이 중 콘솔 `relic storm_ring` → `cascadestats`.

## 13. 조합 추가하기 (u0.16.0~)

`Data/combos.json` → `combos`에 한 항목을 추가합니다. 한 연쇄 안에서 `requires`를 모두 채우면 한 번 터지고, 처음이면 도감에 기록됩니다.
```json
{ "id": "my_combo", "name": "내 조합",
  "requires": { "elements": ["lightning", "water"], "tags": ["chain|bounce"], "reactions": ["conduct"], "items": ["conductor_ring"], "minDepth": 3 },
  "bonus": { "damagePct": 30, "explode": { "radius": 2, "pct": 80 }, "healPct": 3, "mana": 10 },
  "banner": "배너 작은 글", "hint": "도감에서 모를 때 보이는 힌트", "color": "#6ad0ff" }
```
- **`requires` 칸** (쓴 칸은 모두 채워야 합니다)

  | 칸 | 뜻 |
  |---|---|
  | `tags` | 체인 변형 이름. `a\|b`는 둘 중 하나. `skill:<id>` · `item:<id>`도 됩니다 |
  | `elements` | 이 연쇄에 나온 원소 |
  | `reactions` | 이 연쇄에서 일어난 반응 (`cascade.json reactions`의 id) |
  | `items` | 장착한 유물 id |
  | `minDepth` | 연쇄 깊이 |

- **`bonus`**: 남은 연쇄 피해 +%, 마지막 대상 자리 폭발, 체력·기력 회복.
- **반복**: 같은 조합은 `cascade.json limits.comboCooldown`초 안에 다시 터지지 않습니다.
- **확인**:
  1. EditMode `CascadeTests.조합마다_조건을_채울_수_있다` · `조합마다_엔진에서_실제로_터진다`. 새 조합도 자동으로 들어가서, 채울 수 없는 조건이면 실패합니다.
  2. 플레이 중 콘솔 `spawn sand_jackal 8` → `monsterhp 100` → `combodemo my_combo`.
  3. 도감은 `codex combos`.

**값 고치기**: 연쇄 한도·상태 시간·반응 수치는 `Data/cascade.json`입니다 (`limits`·`statuses`·`reactions`). 고친 뒤 `Tools/Bot/Cascade Balance`로 처치 속도를 확인합니다 (켬/끔 +40% 이하).


## 14. 카툰 몸통 프레임·기준점 고치기 (u0.16.2~)

- **그림 넣기**: `ArtSource/cartoon/frames/<state>_<dir>/NN.png` + `animations.json`(1순위) 또는 `player/<idle|walk|attack>_<dir>.png` 시트, 또는 `player/body_<dir>.png`(0 = 대기, 1… = 걷기). 칸 수는 자동입니다(`"frames": "auto"`).
- `Tools/Art/Process Cartoon Sources` → `Art/Cartoon/player/body_*.png` + `.json`(피벗·기준점) + `body_index.json`.
- **크기**: `HandRigFeel.CartoonBodyHeight`(유닛, 0 = 자동). 한 벌은 늘 같은 배율이라 프레임마다 크기가 튀지 않습니다.
- **걷기 빠르기**: `CartoonStridePx`(몇 px 움직일 때 한 칸). 발소리 프레임은 `layout.json bodyClips.stepFrames.walk`.
- **기준점이 어긋날 때**: Hand Rig Editor → "카툰 몸 기준점"에서 지금 방향 대기 0번 키의 얼굴 상자·머플러 끝·가슴을 고칩니다 → `Data/Overrides/bodyAnchors.json`. 다른 키도 같은 형식(`"body_s_walk_3": { "face": [x, y, w, h] }`, 결과 그림 px)으로 손으로 넣을 수 있습니다.
- **확인**: EditMode `BodyFrameTests` · `Tools/Capture/Rig Sheets/Body Frames (u0.16.2)`.

## 15. 표정 규칙 바꾸기 (u0.16.2~)

- 파일: `Data/playerFaces.json`. 줄마다 `when`(dead · stunned · hit · levelUp · crit · pickup · lowHp · attack) · `face`(그림 `face_<이름>`) · `priority`(큰 것이 이김) · `sec`(이벤트 유지 초) · `hpBelow`(lowHp 기준).
- 표정 그림: `ArtSource/cartoon/player/faces.png`(3×3, `layout.json`의 이름 순서). 그림이 없으면 표정 기능은 꺼집니다.
- 옆(e) 얼굴 폭 `HandRigFeel.FaceSideSquash`, 끄기 `FacesEnabled`.
- 새 이벤트를 넣으려면 `GameRunner`에서 `Rig.FaceEvent("<이름>")`를 부르고 json에 같은 `when` 줄을 더합니다.
- **확인**: EditMode `FaceRuleTests`(규칙의 표정 그림이 모두 있는지도 봅니다) · `Tools/Capture/Rig Sheets/Body Frames (u0.16.2)`의 `faces_9.png`.

## 16. 새 무기 형태 추가하기 (u0.17.0~)
- 파일: `Data/weaponForms.json` `forms`에 한 줄. 칸: `id`·`name`(형태 이름)·`family`(machete·cleaver·pickaxe·harpoon·firearm)·`hands`(1/2)·`hold`(쥐는 법 글)·`cartoonLength`(몸 키 대비 길이)·`dmg`·`spd`(성향)·`names`(T1~T4 이름 4개)·`ids`(기존 id를 쓸 칸, 새 칸은 `null` → `<형태>_t<단계>`)·`mains`(주력 가중치)·`cardAffinity`(레벨업 카드 친화 스킬)·`implicit`(`text` 4개 · `stats` 4칸 · `mechanic` 4칸, 형식은 `uniques.json`의 `mechanics`와 같고 `on`에 `crit`·`block`·`nth`(+`n`)를 더 쓸 수 있음).
- `Tools/Data/Build Weapon Bases` → `items.json` 무기 줄을 다시 만든다. 기존 19개 id의 수치·크기는 손대지 않는다.
- 그림: `ArtSource/cartoon/weapons/<형태 id>.png`(1024×1536, 세로 4줄 = T1~T4, 손잡이 왼쪽). 손잡이에 마젠타 점(왼쪽 = 쥐는 점, 다음 = 두 손 보조). `Tools/Art/Add Weapon Form Sheets`(layout.json 줄 추가) → `Tools/Art/Process Cartoon Sources`.
- 대기·달리기 각도: `Data/handAnims.json` `rig.carry.forms.<형태 id>`(아래로 °, 음수 = 위로). 공격 과장 갈래는 `Runtime/WeaponStyle.cs`(계열 기본 + 형태 예외).
- **확인**: EditMode `WeaponFormTests` · `WeaponAnchorTests` · `HandGripTests` → `Tools/Bot/Weapon Form Balance`.

## 17. 무기 단계 수치 바꾸기 (u0.17.0~)
- `Data/weaponForms.json` 위쪽 값: `tierMul`(단계 DPS 배율, 기본 1 / 1.45 / 2 / 2.7) · `tierSockets`(최대 각인 홈, 한 손 −1) · `tierDropWeight`(높은 단계일수록 낮게) · `tierMinDepth`(T1~T4가 나오는 깊이, T4는 보스면 깊이와 상관없이) · `weaponShare`(형태 하나의 드랍 가중치 = 일반 바탕 하나 대비, 0.76이면 예전 무기 비중 19/55) · `cardAffinityBonus`(친화 카드 가중치 +60%) · `bag`(가방 칸) · `codex`(도감 보상).
- 바꾼 뒤 `Tools/Data/Build Weapon Bases`. 한 바탕만 손으로 고치려면 `items.json`의 그 줄에 `"locked": true`를 넣는다(생성기가 건너뜀).
- **형태 보정**: `weaponForms.json`의 `balance`(형태 id → 피해 %)는 고정 특성에 "형태 보정 피해 ±N%"로 붙는다(툴팁에 보임, 바탕 DPS는 그대로). `Tools/Bot/Weapon Form Calibrate`가 시험장(근접 10마리 × 2파도, 체력 ×4, 플레이어 불사, 주력 고정)에서 형태 처치 시간을 재 한 걸음 고치고 `Build Weapon Bases`까지 한다(−60%~+100%). 끝에 닿으면 숫자 대신 그 형태의 고정 특성·주력 가중치를 고친다.
- **확인**: `WeaponFormTests`(같은 계열·단계 DPS ±10%) → `Tools/Bot/Weapon Form Balance`(형태 편차 ±15%, 단계 사다리) → `Tools/Bot/Run Bot Set`, 규칙을 바꿨으면 이유를 적고 `Save As Baseline`.

## 18. 무기 쥐는 점 고치기 (u0.17.0~)
- 자동 값: `Data/weaponAnchors.json` `cartoon.grips.wpn_<바탕 id>` = `grip`·`support`·`tip`(그림 안 비율, 왼쪽 위 0,0)과 `auto`(magenta · default · magenta+default). Process를 다시 돌리면 덮어쓴다.
- 손으로 고칠 때: 그 줄에 `"locked": true`를 넣고 값을 고친다(다시 처리해도 그대로). 또는 원본 시트의 마젠타 점 위치를 옮기고 다시 처리한다.
- 마젠타 = R ≥ 200 · G ≤ 60 · B ≥ 120(#FF00FF와 그림 생성기의 분홍빛 마젠타). 처리하면서 점과 둘레 검은 고리를 지운다(외곽선 위면 검정, 아니면 둘레 흰색).
- **확인**: `WeaponAnchorTests`(모든 무기 grip, 두 손 support, 결과 그림 마젠타 0) · `HandGripTests` · `Tools/Capture/Rig Sheets/Weapons (u0.17.0)`.

## 19. 정적 캐시·카운터를 만들 때 — `[ResetOnPlay]` 규칙 (u0.17.1~)
- 이 프로젝트는 Domain Reload를 끈다(플레이 진입이 빠르다). 그래서 `static` 필드는 **지난 플레이 값을 그대로 쥔다**. 플레이를 멈추면 실행 중 만든 텍스처·스프라이트는 사라진다.
- Unity 오브젝트(텍스처·스프라이트·재질·싱글턴 MonoBehaviour), 그것을 담는 사전·목록, 이벤트·대리자를 담는 정적 필드:
  - 캐시·싱글턴이면 `[ResetOnPlay]` (사전·목록은 비우고, 나머지는 기본값). 이벤트는 `[field: ResetOnPlay] public static event ...`.
  - 일부러 남기면 `[KeepOnPlay("이유")]` (예: 에셋 참조, 에디터 훅).
- 캐시를 읽을 때는 `UnityCache.CacheGet(dict, key, out v)`를 쓴다. 사라진 오브젝트면 `false`를 돌려주고 지우므로 다시 만들면 된다.
- 진행 카운터(id 순번 등)는 `[ResetOnPlay(1)]`처럼 처음 값을 적는다. `new Rng()`처럼 새로 만들어야 하면 `[ResetOnPlay] static void ResetOnPlay() { ... }`(인자 없는 static void).
- **확인**: EditMode `StaticStateAuditTests`(표시가 빠지면 실패, 값 필드는 검사하지 않으니 카운터는 직접 표시) · PlayMode `ReplayTests` · 플레이 중 `Tools/Debug/Replay Check`.

## 20. 아이템 아이콘 그림 바꾸기·추가하기 (u0.17.2~)
- 원본 시트: `ArtSource/cartoon/icons/*.png`. 칸 규칙은 `layout.json`의 `icons/...` 항목(`cols`·`rows`·`names`). **이름 순서 = 칸 순서**(왼쪽→오른쪽, 위→아래). 빈 칸은 이름을 빼면 된다(마지막 칸만).
- 키: 바탕 `icon_<바탕 id>` · 유니크 `icon_u_<유니크 id>` · 유물 반지 `icon_relic_<유물 id>` · 석판 `tablet_lesser|middle|greater` + `glyph_<룬 id>` · 소모품 `icon_cons_<cid>`(석관 `icon_cons_chest1~3`). 무기는 그리지 않아도 된다(무기 그림 자동).
- 바꾼 뒤: `Tools/Art/Process Cartoon Sources` → `Tools/Art/Item Icon Status`(대체 0이어야 함) → `Tools/Capture/Item Icon Sheets (u0.17.2)`로 눈으로 확인.
- 한 장만 바꾸려면 `Art/Overrides/<키>.png`도 된다(유물은 `relic_<id>`가 가장 먼저).
- 등급 테두리 굵기 `CartoonIcons.OUTLINE_PX`, 석판 문양 색 `CartoonIcons.TABLET_INK`.

## 21. 상호작용 규칙 추가하기 (u0.18.0~)
- `Data/interactions.json` `rules[]`에 한 줄: `id`·`name`(배너·도감 이름)·`a`(오브젝트 태그 하나)·`b`(상대 태그 목록, `|`로 여럿)·`result`·`color`·`element`·`params`·`text`.
  - 태그: 오브젝트 `tornado cloud orb pillar puddle_oil puddle_water ice swarm wave beam prism void explosive` (+ 표시용 `meteor gust`), 원소 `fire cold lightning poison bleed curse light earth`. 상태 이상 적은 `statusTags`로 태그를 얻는다(불타는 적 = fire, 젖은 적 = puddle_water).
  - 새 태그를 쓰려면 `Core/InteractData.cs` `OBJECT_TAGS`/`ELEMENT_TAGS`에도 넣는다.
- 결과 동작은 `Sim/Interact/InteractEngine.Rules.cs` `Apply`의 `case "<id>"`. 조건(이미 변신했나, 흡수 한도)은 `Applicable`. 수치는 `r.P("이름", 기본값)`으로 `params`에서 읽는다(코드 상수 금지).
- 조합으로 보이게 하려면 `Data/combos.json`에 같은 id + `"requires": { "interactions": ["<id>"] }` (처음 일어나면 배너 + 도감).
- 시험 장면은 `InteractEngine.Demo.cs`에 `case`를 하나 넣는다 → `InteractionTests`가 규칙마다 자동으로 확인한다.
- 상한·간격: `limits.caps`(종류별 동시 개수, 넘으면 오래된 것부터 사라짐) · `pairCooldown` · `perFrame` · `touchPerFrame`.
- **확인**: EditMode `InteractionTests` · 플레이 중 콘솔 `interact <id>` · `Tools/Bot/Interaction Balance`(켬/끔 +40% 이하) → `Tools/Bot/Run Bot Set`.

## 22. 새 스킬 오브젝트 만들기 (u0.18.0~)
- 스킬 JSON(`Data/skills.json`)의 `impl`을 새 오브젝트 impl(`tornado cloud orbit skyStrike swarm wave beam puddle totem mineLine`) 중 하나로 두면 코드 없이 된다. 수치는 `params`(예: tornado `r`·`speed`·`life`·`pull`·`absorb`·`count`·`follow`).
- 새 종류가 필요하면:
  1. `InteractEngine.Objects.cs`에 `Spawn<종류>`(태그를 붙여 `Make` → `Add`)와 `Tick`의 `case`(움직임·피해).
  2. `SkillRunner.Objects.cs` `CastObject`에서 impl → Spawn 연결.
  3. 그리기 `Runtime/Fx/SkillObjectView.cs` `Draw`의 `case`(그림 키 `ArtKey`, 크기 `Fit`, 순서 바닥/서 있음).
  4. 그림 `Scripts/Art/InkFxArt.cs`에 `ifx_<종류>` 코드 그림 + `KEYS`에 추가 → 프리팹은 `World/Prefabs/Fx/Fx_Obj_*`를 복제(재질 `InkTint`)하고 `WorldPrefabs.asset` Fx 칸에 `ifx_<종류>`로 등록.
  5. 상한이 필요하면 `interactions.json limits.caps`.
- 정적 필드(순번 등)는 `[ResetOnPlay]` (§19).
- **확인**: `NewSkillTests`에 동작 테스트 · 콘솔 `lab <스킬>` · `Tools/Perf/Interaction Stress`.

## 23. 이펙트 그림 넣기 (u0.18.0~)
- 스킬 오브젝트 한 장: `Art/Overrides/ifx_<종류>.png`를 넣으면 바로 쓰인다(두 스타일 공통). **흑백으로** 그린다: 흰색 = 원소 색, 검정 = 펜 선 그대로, 회색 = 원소 색의 어두운 톤(`Game/InkTint`, 어둡기 `_Dark`는 `World/Materials/InkTint.mat`). 피벗은 같은 이름 `.json`(`{"pivotX":0.5,"pivotY":0.9}`)이나 코드 기본값.
- 원소 색 표: `Data/fx.json` `ink.elements`.
- 이펙트 시트(`ArtSource/cartoon/fx/<이름>.png`, 4×4): 칸 순서 문서가 들어오면 `layout.json`에 `fx` 분류(`cols`·`rows`·`names`)를 적고 `Tools/Art/Process Cartoon Sources`. 아직 시트가 없어 코드 그림을 쓴다(blocked #17).
- 프리팹 모양(재질·순서)은 `World/Prefabs/Fx/Fx_Obj_*.prefab`에서 고친다.
