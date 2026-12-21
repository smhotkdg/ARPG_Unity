# 만들 리소스 목록 — 플레이 점검 u0.19.1

> 근거: [README.md](README.md) · 프롬프트: [gpt-prompts.md](gpt-prompts.md) · 그림 규칙: `docs/art/style-guide.md`, `ArtSource/cartoon/README.md`, 칸 규칙 `ArtSource/cartoon/layout.json`
> 지금 카툰 그림 상태: `docs/art/cartoon-status.md` — **있음 564 · 없음 94**. 없는 94개는 도트 그림을 키워 잉크 필터를 건 것으로 대신 그린다.

## 넣는 법 (이미 있는 칸)

1. GPT 결과 PNG를 아래 **파일 경로** 그대로 `ArtSource/cartoon/`에 둔다. 투명 바탕이 아니어도 된다(흰 종이 바탕은 지워진다).
2. Unity 메뉴 `Tools/Art/Process Cartoon Sources`를 한 번 누른다.
   - 결과는 `Assets/_Project/Art/Cartoon/<분류>/<키>.png`에 생긴다.
   - 상태 표 `docs/art/cartoon-status.md`가 갱신된다.
3. 상태 표에서 "없음"이 줄었는지 확인한다. 칸 수가 틀리면 "없음(빠짐)"으로 나온다.
4. 확인 순서: `Tools/World/Gallery Scene`(몬스터·소품) → `Tools/Art/Fx Sheet Browser`(이펙트) → `Tools/Capture/Visual Scenes - Before/After` → `Tools/Bot/Run Bot Set`

## 받은 그림 적용 상태 (2026-12-16)

GPT 그림 29장을 `ArtSource/cartoon/` 제자리로 옮기고 처리했다(`Tools/Art/Process Cartoon Sources` → 있음 808 · 없음 1, 없는 1개는 원래부터 빠진 `wpn_six_shooter`).

| ID | 상태 | 메모 |
|---|---|---|
| R-1·R-2 몬스터 8종 | **적용** | 크기는 도트 그림 높이에 맞춘다. 걷기 = 1·2번 칸 번갈아, 서기 = 0번 |
| R-3 동작 시트 8장 | **적용** | 맞으면 `hit`(0.16초), 예비동작 `windup`, 죽으면 `death_0` → `death_1` → 흐려짐(0.9초). 시간은 `FeelSettings`. 처리 도구에 `"uniform": "row"`(한 줄 같은 배율)를 더해 쓰러진 그림이 부풀지 않게 했다 |
| R-4 소품 | **적용** | |
| R-5 바닥 표시·장식 | **적용** | |
| R-6 파편 16종 | **적용** | |
| R-7 유물 무기 6종 | **적용** | 마젠타 쥐는 점 인식됨 |
| R-8 스킬 아이콘 73종 | **적용 (2차: 포인트 색 18종)** | 스킬 칸(HUD)·레벨업 카드에 그림, 없으면 문양 글자. `Slot.prefab`·`ChoiceCard.prefab`에 `IconImage` 칸 |
| R-9 궤적 | **적용** | 잉크 모드에서 무기 궤적 띠에 붓 획 그림. 고르는 규칙은 `fx.json ink.trail` |
| R-10 구슬 | **적용** | `Orb.prefab`: 바탕(빈 유리) → 채움 → 병 테 → 빗금. 채움 비율은 몸통 구간(`BarView.fillRange`)에 맞춘다. `ui_orb_wave`는 아직 안 씀 |
| R-11 종이 테 | **적용** | 미니맵 = `ui_frame_minimap`(지도 뒤), 일반 배너(구역 제목·감정 등) = `ui_frame_torn_wide`. 테 시트는 `fit: box`로 여백을 잘라 처리. `torn_tall`·`tag`는 아직 안 씀 |
| R-12 도장·배너 | **적용** | 결과 화면 도장(death·record·cleared), 보스 층 배너 리본, 이미 아는 연쇄 조합 = 번개 꼬리표(`banner_combo_small`, 처음 발견은 원래 리본), 레벨업 새 스킬 카드 = NEW 도장(`stamp_new` + 글자) |
| R-13 벽 | **끔 (2차도)** | 1차: 블록마다 굵은 테. 2차(윗면 테만): 칸마다 그림 한 장을 찍는 방식이라 블록 사이 테가 보도블록 무늬가 된다. 그림으로는 이음새를 없앨 수 없어 코드 벽(이웃 쪽 테 없음) 유지. **벽 그림은 더 만들지 않아도 된다** |
| R-15 종이 | **적용** | 처리 도구에 `"keepBackground"`(바탕을 지우지 않음)를 더했다. 이음새 차이 1~2 |
| R-14 소리 | 아직 | |

### 추가로 만들어 주면 좋은 그림

| 무엇 | 왜 |
|---|---|
| ~~벽 다시 그리기~~ (필요 없음 — 위 R-13) | 지금 그림은 블록마다 네 변 테가 있어 이어 놓으면 벽돌 무늬가 된다. **윗면 마름모만 굵은 테, 옆면은 가는 회색 선 1~2개, 좌우 끝 세로선 없음** — 이어 붙여도 하나의 낮은 벽으로 보이게 |
| **원소 스킬 아이콘 색 한 점** | 73개가 모두 흑백이다. 원소 스킬(ember·frost·venom·blood·sun·storm 계열)은 포인트 색 한 곳이 있으면 슬롯에서 바로 구분된다. 지금 그림 그대로도 쓸 수는 있다 |

## 우선순위 표

| ID | 무엇 | 파일 (ArtSource/cartoon/…) | 캔버스 · 칸 | 키 | 코드 작업 | 우선 |
|---|---|---|---|---|---|---|
| R-1 | 일반 몬스터 7종 | `monsters/<id>.png` ×7 | 1536×1024 · 3열×2행 | `<id>_se_0~2`, `<id>_ne_0~2` | 없음 | ★★★ |
| R-2 | 보스 저주받은 대제사장 | `monsters/cursed_high_priest.png` | 1536×1024 · 3×2 | `cursed_high_priest_se_0~2`, `_ne_0~2` | layout에 `"scale": 1.5` 한 줄 | ★★★ |
| R-3 | 몬스터 피격·예비동작·사망 프레임 | `monsters/<id>_act.png` ×8 (새 시트) | 1536×1024 · 4×2 | `<id>_se_hit`, `_se_windup`, `_se_death_0`, `_se_death_1`, `ne` 같음 | **필요** — layout 항목 + 몬스터 뷰가 상태별 키를 찾게 | ★★ |
| R-4 | 부서지는 소품 | `props/props_b0.png` | 1024×1024 · 3×2 | `brk_clay_jar`, `brk_rubble_clay_jar`, `brk_supply_crate`, `brk_rubble_supply_crate`, `brk_small_sarcophagus`, `brk_rubble_small_sarcophagus` | 없음 | ★★ |
| R-5 | 바닥 표시·장식 | `tiles/marks.png`, `tiles/scribbles.png` | marks 1024×512 · 4×2 / scribbles 1024×1024 · 2×2 | marks: `ink_crack_0~3`, `ink_stain_0~3` / scribbles: `decor_vines`, `decor_roots`, `ink_scribble_0`, `ink_scribble_1` | 없음 | ★ |
| R-6 | 파편 이펙트 16종 | `fx/fx_parts.png` | 1024×1024 · 4×4 | `fxp_spark ring splat smoke / bolt chain_link ember drop / shard star slash swirl / skull leaf scribble dot` | 없음 (색은 `InkTint`가 칠함) | ★★★ |
| R-7 | 새 유물 무기 6종 | `weapons/weapons_relic2.png` | 1536×1024 · 3×2 · **마젠타 쥐는 점** | `relic_shu_whirl_harpoon`, `relic_set_storm_pick`, `relic_locust_khopesh`, `relic_ra_prism_gun`, `relic_hail_shotgun`, `relic_blood_river_trident` | 없음 | ★★ |
| R-8 | 스킬 아이콘 73종 | `icons/skills_a.png` ~ `skills_e.png` (새 시트 5장, 4×4) | 1024×1024 · 4×4 | `skill_<icon>` (아래 표) | **필요** — `Presenters/SkillArt.cs`가 그림을 먼저 찾고 없으면 기호 | ★★ |
| R-9 | 잉크 무기 궤적 | `fx/trail.png` (새) | 1024×512 · 1×4 (가로 띠 4개) | `fx_trail_thin`, `fx_trail_thick`, `fx_trail_heavy`, `fx_trail_thrust` | **필요** — `TrailParts`가 잉크 모드에서 텍스처 띠 사용 | ★★ |
| R-10 | HP/MP 잉크 구슬 | `ui/orbs.png` (새) | 1024×512 · 4×1 | `ui_orb_frame`, `ui_orb_fill_mask`, `ui_orb_wave`, `ui_orb_glass_hatch` | **필요** — Hud 프리팹 구슬 이미지 교체(프리팹 편집) | ★★ |
| R-11 | 미니맵·패널 종이 테 | `ui/frames.png` (새) | 1024×1024 · 2×2 | `ui_frame_minimap`, `ui_frame_torn_wide`, `ui_frame_torn_tall`, `ui_frame_tag` | **필요** — 9-slice 테두리 지정 | ★ |
| R-12 | 도장·배너 | `ui/stamps.png` (새) | 1536×1024 · 3×2 | `ui_stamp_death`, `ui_stamp_record`, `ui_stamp_cleared`, `ui_banner_boss`, `ui_banner_combo_small`, `ui_stamp_new` | **필요** — 결과 화면·보스 배너 연결 | ★ |
| R-13 | 벽 블록 | `tiles/walls.png` | 1024×384 · 4×1 | `wall_b0~3` | 없음. 지금 코드 벽(u0.19.0에서 맞춤)이 잘 되어 있어 **낮음** | ☆ |
| R-14 | 소리 | `Assets/_Project/Audio/Overrides/<이름>.wav` (새 폴더) | wav 44.1kHz 16bit mono | `hit_blade`, `hit_heavy`, `mat_*` … (아래 표) | **필요** — AudioBank가 Overrides를 먼저 찾게 | ★★ |
| R-15 | 종이 바닥 | `tiles/paper_b0.png` | 512×512 · 1칸, 이음매 없음 | `paper_b0` | 없음 | ☆ |

★★★ = 이번 주 · ★★ = 다음 · ★ = 여유 있을 때 · ☆ = 지금 그대로도 괜찮음

## R-1·R-2 몬스터 칸 규칙

- **칸 순서**(왼→오, 위→아래)
  - 윗줄: `se`(오른쪽 아래를 보는 앞모습 3/4) 0 서기 · 1 왼발 · 2 오른발
  - 아랫줄: `ne`(오른쪽 위를 보는 뒷모습 3/4) 같은 순서
- 왼쪽을 보는 방향은 게임이 좌우 반전한다(`flipX`). 그래서 **오른쪽 방향만** 그린다.
- 맞춤: 키 기준(fit height), 결과 칸 최대 320×256, 피벗 = 발(아래 불투명 줄 가운데). **세 칸의 발 기준선이 같아야** 걷기가 튀지 않는다.
- 크기(월드 단위)는 게임이 같은 키의 도트 그림 크기에 맞춘다. 상대 크기를 바꾸려면 layout 항목에 `"scale"`을 넣는다.

| id | 이름 | 행동 | 그림 포인트 |
|---|---|---|---|
| `mummy_laborer` | 미라 일꾼 | 근접 | 붕대 감긴 마른 일꾼, 곡괭이 자루, 구부정 |
| `cursed_marksman` | 망령 사수 | 원거리 | 반투명 느낌 망령(회색 빗금), 낡은 활 또는 투석구, 떠 있는 하반신 |
| `sand_jackal` | 모래 재칼 | 근접(빠름) | 마른 재칼, 큰 귀, 등에 모래 흘러내림(점묘) |
| `scarab_swarm` | 스카라베 떼 | 떼 | 작은 풍뎅이 5~7마리 무리 한 덩어리 |
| `shield_mummy` | 방패 미라 | 근접(막음) | 큰 직사각 나무 방패, 상형 무늬, 방패 뒤 미라 |
| `blast_scarab` | 자폭 스카라베 | 자폭 | 등에 도화선 달린 통통한 풍뎅이(도화선 불꽃만 주황 한 점) |
| `tomb_robber` | 도굴꾼 | 도망 | 자루를 멘 도굴꾼, 복면, 삽 (체력 120 — 잡으면 보상) |
| `cursed_high_priest` | 저주받은 대제사장(보스) | 보스 | 키 큰 제사장, 자칼 머리 지팡이, 금박 대신 굵은 테 장신구, 망토. **보스답게 실루엣이 크고 위로 솟게** |

## R-8 스킬 아이콘 키 73개 (`skills.json`의 `icon` 칸)

```
alchemy arrow axe banner barrage bash berserk blade blood bloodexp bloodreap boom brand chain charge charge2
cleave counter cry dart disengage ember emberexp execute eye familiar fist flamecleave flare flow frenzy frost
frostshot frostvolley groundslam haste hook icecrush incendiary iron ironwill leap mark medic quake rage rain
reload rend ricochet rush sandwhirl scarab sentry shield shock smash storm sun sunstrike sweep taunt thrust
tide tonic trap tremor trigger venom venomexp venomslash venomspear whirl
```
- 시트 5장에 16칸씩 나눠 그린다(마지막 장은 9칸만 차고 나머지는 빔). 프롬프트는 gpt-prompts §6에 시트별로 나눠 두었다.
- 원소 스킬(ember·frost·venom·blood·sun·storm)만 포인트 색 한 곳. 나머지는 흑백.

## R-14 소리 우선순위 (지금은 전부 ZzFX 합성)

| 우선 | 파일 이름 (같은 이름으로 교체) | 원하는 느낌 |
|---|---|---|
| 1 | `hit_blade`, `hit_heavy`, `hit_pierce`, `hit_bullet`, `hit_light`, `crit` | 짧고(80~180ms) 앞이 단단한 타격. 치명은 금속 울림 꼬리 |
| 2 | `mat_bandage`, `mat_cloth`, `mat_flesh`, `mat_shell`, `mat_stone`, `mat_sand` | 맞은 재질 질감 (붕대 찢김·천 퍽·살 둔탁·껍질 바삭·돌 딱·모래 샥) |
| 3 | `swing_blade`, `swing_heavy`, `swing_light`, `swing_thrust`, `swing` | 바람 가르는 소리, 무거울수록 낮고 길게 |
| 4 | `kill`, `overkill`, `knockdown`, `stagger_break`, `massacre` | 처치 마무리 강조 |
| 5 | `playerHurt`, `levelUp`, `ui`, `pickup`, `gold`, `dropRare`, `dropUnique` | UI·보상 |
| 새 | `ui_hover`, `paper_rustle`, `stamp` | 종이 UI용 (코드 연결 필요) |
