# u0.18.1 — 이펙트 시트 9장 · 새 유물 그림 2장 적용

> `ARPG_Unity`에서 실행. 기준: `d3a2396`(u0.18.0).
> 중간에 확인 질문 없이 끝까지 진행한다. 막히면 그 항목만 건너뛰고 `blocked.md`에 적는다.
> 이번 버전은 **화면만** 바꾼다. 봇 결과와 골든 테스트가 u0.18.0과 같아야 한다.
> u0.18.0 보고서 blocked #17(이펙트 시트·칸 순서 문서·유물 시트 없음)을 해결한다. **칸 순서는 이 문서의 표가 원본이다.** `docs/art/gpt-fx-and-relics.md`가 없어도 된다.

## 0. 그림 파일 찾기
- 있어야 할 파일
  - `ArtSource/cartoon/fx/`: `hit`, `tornado`, `lightning`, `fire`, `frost_water`, `plague`, `blood_void`, `light_powder`, `ui_burst`(.png)
  - `ArtSource/cartoon/weapons/weapons_relic2.png`
  - `ArtSource/cartoon/icons/uniques_c.png`
- 위치에 없으면 다음 순서로 **정확히 같은 파일명**만 찾는다.
  1. 저장소 루트와 `ArtSource/cartoon/` 바로 아래
  2. `ArtSource/cartoon/icons/weapons_relic2.png`. u0.18.0 보고서가 이 위치를 잘못 안내했다.
  3. `%USERPROFILE%\Downloads`, `%USERPROFILE%\Desktop`, `%USERPROFILE%\Pictures`
- 찾은 파일은 정해진 위치로 **복사**한다(원본은 그대로 둔다). 어디서 찾았는지 보고서에 적는다.
- 이름이 다른 파일은 추측해서 쓰지 않는다. 끝까지 없는 시트는 지금 코드 그림을 그대로 쓰고 "없음"으로 적는다.
- 각 시트의 실제 크기, 행·열, 칸별 불투명 덩어리 수를 표로 남긴다. 칸 배정은 **격자 기준**이다.
  - 칸 안에 덩어리가 여러 개면 한 칸으로 합친다(번개·메뚜기 떼·낙서처럼 끊긴 선이 많다).
  - 빈 칸은 불투명 픽셀이 없는 칸이다.

## 1. 이펙트 시트 칸 이름표 (`layout.json`에 `fx` 분류 추가)
- 공통 처리
  - 번짐 제거(`cleanHalo`)는 적용한다.
  - **색은 칠하지 않는다.** 흰 면과 회색은 `InkTint`가 원소 색으로 칠하고, 검은 선은 그대로 둔다.
  - 피벗은 표의 "피벗" 열을 따른다. 비어 있으면 가운데다.
  - 키는 `fx_<시트>_<칸 이름>`이다. 애니메이션 칸은 `_0`부터 번호를 붙인다.

| 시트 (격자) | 칸 순서 (왼쪽 위 → 오른쪽 → 다음 줄) | 피벗·메모 |
|---|---|---|
| hit (4×4) | slash_thin · slash_thick · slash_x · thrust · impact_s · impact_l · pow · sparkle · ring · ring_crack · dust · smoke_s · smoke_l · splat_l · splat_s · drip | slash·thrust는 왼쪽 가운데 |
| tornado (4×4) | tornado_0~7 · mega_0~3 · base_swirl · debris · scrap · gust_line | tornado·mega는 아래 가운데 |
| lightning (4×4, 세로 캔버스) | sky_0~3 · chain_seg_0 · chain_seg_1 · fork · crackle · orb_0~3 · cloud_0 · cloud_1 · strike_crack · scorch | sky는 아래 가운데(땅에 닿는 끝), chain_seg는 왼쪽 가운데 |
| fire (4×4) | flame_0~2 · embers · pillar_0~3 · blast_0~3 · meteor · crater · oil_flask · oil_puddle | pillar는 아래 가운데 |
| frost_water (4×4) | shard_0~2 · crystal_burst · comet · hail_cluster · hailstone · snowflake · wave_0~3 · water_puddle · splash · frozen_patch · icicle | icicle은 아래 가운데 |
| plague (4×4) | bubbles · gas_cloud · acid_puddle · poison_drop · locust · swarm_0~2 · toad · toad_fall · fly · fly_cluster · scarab · scarab_wing · plague_wisp · curse_mist | |
| blood_void (4×4) | blood_drops · blood_wave_0~2 · chain_link · chain_seg · chain_tense · shackle · rune_circle · sigil_eye · skull_wisp · curse_mark · void_0~3 | chain_seg·chain_tense는 왼쪽 가운데 |
| light_powder (4×4) | beam_seg · beam_start · beam_end · sun_rays · prism · prism_split · halo · sun_disc · dynamite · dynamite_bundle · fuse_spark · dynamite_string · rune_pillar · falling_star · twinkle_s · twinkle_l | beam_seg는 왼쪽 가운데, rune_pillar는 아래 가운데 |
| ui_burst (3×2) | ribbon · burst · badge · star_chain · crossed_bolts · wind_wreath | UI용 (TMP 글자는 위에 얹음) |

## 2. 어디에 쓰는가 (그림이 있으면 그림, 없으면 지금 코드 연출)
- **스킬 오브젝트**(`SkillObjectView`, `InkFxArt` 키 `ifx_*` 다음 순서로 찾음)

  | 오브젝트 | 쓰는 칸 |
  |---|---|
  | ifx_tornado | tornado_0~7 순환 (거대 회오리 = mega_0~3, 바닥 = base_swirl, 주변에 debris·scrap 회전) |
  | ifx_cloud | cloud_0 (뇌운·슈퍼셀은 cloud_1 겹침) |
  | ifx_orb | orb_0~3 |
  | ifx_puddle | 기름 = oil_puddle, 물 = water_puddle, 산성·독 = acid_puddle, 빙판 = frozen_patch |
  | ifx_locust | locust(한 마리), 떼 전체 윤곽 = swarm_0~2 |
  | ifx_wave | 피 = blood_wave_0~2, 물 = wave_0~3 |
  | ifx_beam | beam_start + beam_seg 이어 붙임 + beam_end |
  | ifx_prism | prism (분광 순간 = prism_split) |
  | ifx_void | void_0~3 |
  | ifx_dynamite | dynamite (줄 = dynamite_string, 불붙음 = fuse_spark) |
  | ifx_gust | gust_line |
  | ifx_pillar | pillar_0~3 |
  | ifx_ice | shard_0~2 무작위, 큰 것 = crystal_burst |
  | ifx_meteor | meteor (서리 혜성 = comet) |

  - 애니메이션 칸은 `fx.json`의 `animFps`(기본 11)로 돈다. 칸마다 선이 조금씩 다른 손그림 "꿈틀거림"을 그대로 살린다.
  - 크기는 지금 오브젝트 크기(월드 단위)에 맞춘다. **메뚜기는 14px → 24px**로 키운다(u0.18.0 남은 문제). `fx.json` `objectScale`에서 조절한다.
- **스킬·상호작용 연출**
  - 낙뢰(벼락·뇌운·폭풍 부르기·피뢰침): sky_0~3 무작위, 땅에 strike_crack, 남는 자국 scorch(데칼)
  - 체인 번개: LineRenderer 대신 chain_seg_0/1을 이어 붙인다. 길이에 맞춰 반복하고 0.05초마다 0↔1을 바꾼다. 갈래에는 fork, 튀는 점에 crackle.
  - 사슬(tether·chain_sabre·사슬 묶기): chain_seg 타일링. 팽팽할 때는 chain_tense, 묶인 적 위에 shackle.
  - 불기둥 = pillar, 폭발 = blast_0~3, 유성 낙하 = meteor 뒤 crater, 기름병 투사체 = oil_flask
  - 우박 = hail_cluster·hailstone, 눈보라 입자 = snowflake, 고드름 = icicle, 물 튐 = splash
  - 독 = bubbles·gas_cloud·poison_drop, 두꺼비 비 = toad_fall → 착지 toad, 파리·풍뎅이 소환 = fly·fly_cluster·scarab·scarab_wing
  - 저주·표식 = rune_circle·sigil_eye·curse_mark, 영혼 = skull_wisp·plague_wisp, 저주 안개 = curse_mist
  - 빛 = sun_rays·halo·sun_disc, 별똥 = falling_star, 반짝임 = twinkle_s/l, 빛기둥 = rune_pillar
- **기본 타격**(u0.15.0 부품)
  - 휘두르기 = slash_thin/thick/x, 찌르기 = thrust, 명중 = impact_s/l, 큰 치명 = pow
  - 충격파 = ring·ring_crack, 먼지 = dust, 연기 = smoke_s/l
  - 잉크 얼룩 데칼 = splat_l·splat_s·drip, 피 = blood_drops
  - 원소 색은 `InkTint`로 칠한다.
- **UI**
  - 조합 배너: burst 위에 ribbon, 글자는 TMP. 처음 발견하면 금색에 wind_wreath 추가.
  - 연쇄 카운터: badge 안에 숫자, 단계가 오르면 star_chain 한 칸씩
  - 번개 조합 = crossed_bolts 장식
  - UI 규칙(View/Presenter, 프리팹, Validate 0건)을 따른다. 그림은 위젯 프리팹의 Image에 연결한다.
- 기존 코드 연출은 지우지 않는다. 그림이 없거나 이펙트 품질이 "낮음"일 때 대체로 쓴다.

## 3. 새 유물 그림
- `weapons/weapons_relic2.png` (3×2, 마젠타 점 처리)
  - 칸 순서: shu_whirl_harpoon · set_storm_pick · locust_khopesh · ra_prism_gun · hail_shotgun · blood_river_trident
  - 키는 `relic_<id>`다. 월드 무기 그림과 아이템창 자동 아이콘(u0.17.2)에 둘 다 쓴다.
  - 쥐는 점은 마젠타 점으로 정한다. 없으면 기본값을 쓴다.
  - 두 손 무기: harpoon·pick·gun·shotgun·trident. khopesh는 한 손이다.
- `icons/uniques_c.png` (4×2)
  - 칸 순서: eye_of_storm_helm · lightning_rod_coat · plague_scroll · thundercloud_boots · oil_belt · prism_gloves · void_lantern · storm_ring
  - 키는 `icon_<id>`다. 아이콘 구도 규칙(u0.17.2: 부위별 칸 비율)을 따른다.
- 그림이 들어오면 지금 대체(바탕 그림 + 유물 테두리) 대신 이 그림을 쓴다. 유물 포인트 색은 그림 그대로다(InkTint 적용 안 함).

## 4. 확인
- 처리 결과 표(`docs/art/cartoon-status.md`): 시트별 크기·격자·칸별 상태(그림 / 빈 칸 / 없음)·찾은 위치
- 스크린샷(`docs/screenshots/u0.18.1/`)
  - 상호작용 19종을 u0.18.0과 같은 구도로 다시 찍는다(`Tools/Capture/Interactions`). 전후 비교 4장을 보고서 맨 위에 둔다(화염 회오리, 전도 장판, 거대 회오리, 공허 소용돌이).
  - 새 스킬 19종, 체인 번개·사슬 근접 장면, 조합 배너·연쇄 카운터
  - 유물 무기 6종 손에 든 모습(대기·공격), 아이템창에 유물 14종
  - 갤러리 "이펙트 넘겨보기"(시트별 칸 전체를 애니메이션으로 재생)
- 테스트
  - `FxSheetTests`: 이름표 칸 수 = 격자 칸 수, 모든 키가 그림 또는 대체를 가짐, 애니메이션 칸 순서 유지
  - `RelicArtTests`: 유물 14종 그림·아이콘·쥐는 점
  - 기존 테스트 전부 통과, `Tools/UI/Validate` 0건
- 성능: `Tools/Perf/Interaction Stress`를 u0.18.0과 같은 조건으로 돌린다. 프레임 시간과 GC가 u0.18.0 대비 10% 안이어야 한다. 넘으면 아틀라스로 묶기와 칸 스프라이트 캐시로 줄인다.
- 봇 결과는 u0.18.0과 같아야 한다.

커밋: `u0.18.1: 이펙트 시트 9장(칸 이름표·애니메이션·체인 조각·배너)·새 유물 그림 14 적용`
보고서: `docs/reports/u0.18.1.md`. 맨 위에 "사용자가 할 일"(아직 없는 시트, 눈으로 볼 것)을 둔다.
