# u0.17.1 ~ u0.18.0 — 다시 플레이 시 맵·캐릭터 버그 · 만든 아이콘·손 적용 · 화려한 연계 스킬·유물 · 이펙트 리소스

> `ARPG_Unity`에서 실행. 기준: `e01c25e`("아이템 추가"). u0.17.0까지 완료된 상태다.
> 이 문서 하나로 u0.17.1 → u0.17.2 → u0.18.0을 차례로 끝까지 진행한다.
> **이전 통합 문서의 "u0.17.1 아이템창 아이콘"은 이 문서의 u0.17.2로 옮겨졌다.** 그 문서의 u0.17.1은 하지 않는다.

## 진행 방식 (가장 중요)
- 먼저 읽을 것: `AGENTS.md`, `CHANGELOG.md`, `docs/progress.md`, `docs/reports/blocked.md`, `docs/reports/u0.16.1.md`~`u0.17.0.md`, `docs/how-to-modify.md`, `ArtSource/cartoon/layout.json`·`animations.json`·`README.md`
- 중간에 확인 질문 없이 끝까지 진행한다. 막히면 그 항목만 건너뛰고 `blocked.md`에 적는다. `progress.md`는 계속 갱신한다.
- 버전마다 확인하고 커밋·push한다.
  - MCP로 컴파일 오류 0, EditMode·PlayMode 테스트 전부 통과, `Tools/UI/Validate` 0건
  - 게임 흐름 플레이와 스크린샷(`docs/screenshots/<버전>/`)
- **그림은 일부만 있어도 멈추지 않는다.** 이펙트 9장과 새 유물 2장은 사용자가 GPT로 만드는 중이다(`ArtSource/cartoon/fx/`, `weapons/weapons_relic2.png`, `icons/uniques_c.png`). 없으면 코드 그림으로 대신하고 상태 표에 "없음"으로 적는다.
- 규칙 변경 여부
  - u0.17.1·u0.17.2는 화면·버그만 고친다. 봇 결과가 u0.17.0과 같아야 한다.
  - u0.18.0은 규칙 변경이다. 골든 테스트는 계속 통과해야 한다. 봇 기준은 새로 만들고 이유를 적는다.
- 지켜야 할 규칙: 사용자가 고친 파일 보호, UI·월드 프리팹 규칙, PC 자원 규칙(무거운 명령 하나씩, `-job-worker-count 4`), V3 우회 금지
- **사용자가 넣은 원본 그림(`ArtSource/cartoon/**`)도 이번부터 커밋한다.** 사용자가 이미 커밋했고, 저장소에 원본이 있어야 다시 처리할 수 있다.

---

# u0.17.1 — 다시 플레이하면 맵이 안 보이고 캐릭터가 예전 그림으로 돌아가는 버그

## 사용자 증상 (계속 재현됨)
- 한 판을 끝내고 Unity에서 플레이를 멈춘 뒤 다시 실행하면 **맵(바닥·벽)이 안 보인다.**
- 같은 때 **캐릭터가 예전 그림으로 돌아간다**(새 프레임 캐릭터 → 이전 캐릭터).
- 사용자는 이것을 "Unity 종료 후 다시 실행"이라고 표현했다. 아래 두 경우를 **둘 다** 재현해서 확인한다.
  - (A) 플레이 정지 → 다시 플레이
  - (B) 에디터를 완전히 껐다 켬

## 가장 유력한 원인 (코드에서 확인됨 — 재현으로 확정할 것)
- 사용자 커밋 `e01c25e`에서 `ProjectSettings/EditorSettings.asset`이 `m_EnterPlayModeOptions: 0 → 1`로 바뀌었다. 즉 **Enter Play Mode Options에서 "Domain Reload 끔"**이다. 이러면 플레이를 다시 시작해도 **정적(static) 필드가 초기화되지 않는다.**
- 플레이를 멈추면 Unity는 플레이 중 만든 Texture·Sprite·Material 같은 오브젝트를 없앤다. 그런데 정적 캐시는 그 **사라진 오브젝트를 계속 쥐고 있다.**
  - Unity의 가짜 null 상태다. `TryGetValue`로 꺼내면 null 검사 없이 그대로 쓴다.
- 해당하는 정적 캐시(일부):
  - `ArtLib`: `code`·`chibi`·`flat`·`cartoon`·`overrideTex`, `paperTex`/`paperFor`
  - `MapView`: `grainSp`/`grainFor`
  - `ItemArt`: `tex`·`sprites`
  - `CursorArt.cache`, `HazardView.digSprites`, `CartoonOverlay.faces`
  - `CartoonBody`: `Current`, `overrides`([KeepOnReload])
  - `ArtLib.style`([KeepOnReload])
- 맵이 안 보이는 이유: 바닥 타일·종이 텍스처·벽 스프라이트를 캐시에서 꺼냈는데 이미 사라진 오브젝트라서 그려지지 않는다.
- 캐릭터가 돌아가는 이유: `CartoonBody.Current`나 카툰 스프라이트 캐시가 사라진 그림을 가리켜서, 대체 경로(이전 몸통·코드 그림)로 떨어진다.
- 그 밖에도 정적 상태는 남는다. 정적 이벤트 구독(`StyleChanged`, `DataReload.Reloaded` 등)이 플레이할 때마다 겹쳐 쌓이고, Sim 정적 상태(id 카운터·Rng·`CascadeEngine` 상태)도 그대로 남는다.

## 고칠 것
1. **플레이 시작 시 정적 상태 초기화 체계** `Runtime/PlaySession.cs`
   - `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`에서 `PlaySession.ResetAll()`을 부른다.
   - 초기화 대상: 모든 정적 캐시 비우기, 정적 이벤트 구독 해제, Sim·Core 진행 상태(id 카운터·Rng·연쇄 엔진·도감 캐시) 기본값으로 되돌리기, `CartoonBody.Current` 다시 읽기, `ArtLib.style`을 `WorldConfig` 기본값으로.
   - 각 형식은 `[ResetOnPlay]` 속성이 붙은 정적 메서드를 갖는다. `PlaySession`이 리플렉션으로 모두 부른다(`DataReload`와 같은 방식). Core·Sim은 엔진을 모르므로 Core에 `IResettable`/속성을 두고 Runtime이 부른다.
2. **캐시가 사라진 오브젝트를 돌려주지 않게**: 캐시 조회 공통 함수 `CacheGet`을 만든다.
   - 꺼낸 값이 Unity null(`obj == null`)이면 지우고 다시 만든다.
   - `ArtLib`, `ItemArt`, `CursorArt`, `MapView`, `HazardView`, `CartoonOverlay`의 모든 조회에 적용한다.
   - 이것은 Domain Reload를 켜든 끄든 안전장치로 남긴다.
3. **누락 방지 검사**: EditMode 테스트 `StaticStateAuditTests`
   - `Game.*` 어셈블리에서 `UnityEngine.Object`(또는 그 컬렉션·딕셔너리)를 담는 정적 필드를 모두 찾는다.
   - 각 필드가 `[ResetOnPlay]` 초기화 목록에 들어 있는지, 또는 `[KeepOnPlay]`로 이유와 함께 예외 표시돼 있는지 확인한다. 둘 다 아니면 실패한다.
   - 정적 이벤트도 같은 방식으로 검사한다.
4. **(B)도 재현되면** 디스크에 남는 상태를 의심한다.
   - 대상: 판이 끝날 때 저장되는 프로필(`Profile.Weapons`·`StartWeapon`·도감)·설정·`PlayerPrefs`, 그리고 플레이 중에 에셋(ScriptableObject·`TileSet.asset`·`WorldPrefabs.asset`·Feel 에셋)에 런타임 오브젝트를 넣어 저장하는 코드
   - 확인 방법: 플레이 전후 `git status`와 에셋 diff를 비교해서 플레이 중에 바뀐 에셋이 있는지 본다. 있으면 런타임에서 에셋을 바꾸지 않게 고친다(복제본 사용).
   - 세이브 파일을 지우면 증상이 사라지는지도 확인하고, 원인 필드를 찾아 고친다.
5. **설정**: Domain Reload 끔(빠른 플레이 진입)은 사용자가 바꾼 설정이므로 **되돌리지 않는다.** 위 1~3으로 끈 상태에서도 정상 동작하게 만든다.

## 확인
- MCP로 직접 재현하고 고친 뒤 다시 확인한다. 각 회차마다 `MapView.PaperCount`, 바닥 타일 수, 벽 수, 플레이어 몸통 스프라이트 키를 로그와 스크린샷으로 남긴다.
  1. 플레이 → 한 판(탈출 또는 사망) → 정지 → 플레이, **3회 반복**
  2. 에디터 재시작 후 플레이
  3. 판 중간 정지 → 플레이
- PlayMode 테스트 `ReplayTests`
  - `PlaySession.ResetAll()` 전후로 맵을 두 번 만들었을 때 바닥·벽·종이 개수와 플레이어 몸통 키가 같다.
  - 캐시에 사라진 텍스처를 넣어 두면 `CacheGet`이 다시 만든다.
- 보고서 맨 위에 원인(재현 결과로 확정한 것)과 전후 스크린샷을 둔다.

커밋: `u0.17.1: 다시 플레이 시 맵·캐릭터 사라짐 수정(정적 상태 초기화·캐시 유효성·누락 검사)`

---

# u0.17.2 — 만든 아이템 아이콘·손 그림 적용

이전 통합 문서의 "u0.17.1 — 아이템창 아이콘" 절을 **그대로 수행**하되 아래를 반영한다.

## 1. 사용자 시트 실제 상태 (확인됨)
| 시트 | 크기 | 덩어리 | 메모 |
|---|---|---|---|
| helm | 1254² | 4 | 2×2 |
| armor | 1024×1536 | 4 | 2×2, 칸 비율 2:3 |
| offhand | 1536×1024 | 5 | 3×2, 6번 빔 |
| gloves | 1254² | 4 | 2×2 |
| boots | 1536×1024 | 5 | 3×2, 6번 빔 |
| belts | 1774×887 | 4 | 2×2 (각 칸 가로 2:1 구도) |
| amulets · rings | 1536×1024 | 5 | 3×2, 6번 빔 |
| uniques_a | 1774×887 | 8 | 4×2 |
| uniques_b | 1774×887 | 7 | 4×2, 8번 빔 |
| rings_relic | 1774×887 | 8 | 4×2 |
| tablets | 2172×724 | 3 | 3×1 |
| glyphs | 1536×1024 | **21** | 6×4 — 문양 일부가 여러 획으로 나뉘거나 붙어 있다 |
| misc | 1254² | 9 | 3×3 |

- 시트 크기를 고정값으로 가정하지 않는다. 행·열 수로 격자를 나눈다.
- **덩어리 감지는 확인용으로만 쓴다.** 칸 배정은 격자 기준이다(특히 `glyphs`). 칸 안에 덩어리가 여러 개면 합쳐서 한 아이콘으로 만든다.
- 빈 칸은 격자 칸 안 불투명 픽셀이 없는 것으로 판단한다.

## 2. 새 손 그림 (`ArtSource/cartoon/equipment/`)
- 사용자가 손을 **낱장 파일**로 새로 넣었다: `fist.png`·`grip.png`·`open.png`·`point.png`. 이것을 `player/hands.png`(2×2)보다 **우선** 쓴다(키 `hand_fist` 등).
- u0.16.1 규칙은 그대로다: 무기를 들면 fist, 손잡이 위, 회전, 엄지 위. grip은 쓰지 않는다.
- 새 손으로 무기 5계열 × 8방향 손 쥐기 스크린샷을 다시 찍는다.
- `equipment/pickaxe.png`(곡괭이 낱장 그림)는 용도가 정해지지 않았다.
  - 처리 결과 표에 "미사용"으로 적는다.
  - 원정대 곡괭이(`dig_pickaxe`) 대체 그림으로 쓸 수 있게 `layout.json`에 주석 처리된 항목만 만든다.
  - 사용자가 켜면 쓰인다.

## 3. 유물 시트 크기
- `weapons/weapons_relic.png`(1254², 3×3 마지막 칸 빔)를 격자 3×3으로 처리한다. 이전 보고서의 "크기 이상 6"을 해결한다.

## 4. 확인
- 처리 결과 표에 아이콘 키별 상태(그림 / 자동(무기) / 대체)를 적는다.
- 스크린샷: 가방 가득(모든 부위), 무기 아이콘 모음, 석판 24종, 고유 툴팁
- `ItemIconTests` 통과
- 봇 결과는 u0.17.0과 같아야 한다.

커밋: `u0.17.2: 아이템창 아이콘(무기 자동·부위별 그림·석판 합성·등급 테두리)·새 손 그림`

---

# u0.18.0 — 화려한 연계 스킬 · 스킬 오브젝트 상호작용 · 새 유물 · 이펙트 리소스

목표: 회오리, 벼락, 재앙 같은 **눈에 보이는 스킬 오브젝트**가 서로 닿으면 합체·변신해서 화면이 터지는 게임. 무기·반지·장비가 이 합체를 유도한다.

## 1. 스킬 오브젝트 상호작용 (Sim, `Sim/Interact/`)
- 스킬이 만든 오브젝트에 **태그**를 붙인다: `tornado`, `cloud`, `orb`, `pillar`, `puddle_oil`, `puddle_water`, `ice`, `swarm`, `wave`, `beam`, `prism`, `void`, `explosive`
  - 원소 태그도 붙는다: fire·cold·lightning·poison·bleed·curse·light·earth
- 투사체, 불타는 적, 젖은 적도 원소 태그를 가진 것으로 본다.
- 두 오브젝트(또는 오브젝트와 원소)가 겹치면 `interactions.json`의 규칙으로 결과를 만든다.
  - 결과 종류: 변신 / 생성 / 흡수 / 강화
  - 처음 일어나면 조합 배너와 도감 기록(u0.16.0 `combos`와 같은 체계, 조합 id로 등록)
- 안전장치(`interactions.json` 상단)
  - 동시에 있는 오브젝트 상한(회오리 6, 구름 3, 웅덩이 12, 떼 4)
  - 같은 쌍의 재상호작용 간격 0.5초
  - 상호작용도 연쇄 깊이 +1을 소모한다(u0.16.0 예산 그대로)
- 결정성: World rng만 쓴다.

| 규칙 id | A + B | 결과 |
|---|---|---|
| fire_tornado | tornado + fire | **화염 회오리**: 닿은 적 화상, 지나간 자리에 불길(spread) |
| storm_tornado | tornado + lightning | **뇌운 회오리**: 안에 있는 적 사이로 0.3초마다 체인 |
| blizzard | tornado + cold | **눈보라**: 반경 +40%, 빙결 누적 |
| plague_cyclone | tornado + poison 또는 swarm | **역병 회오리**: 독·메뚜기를 싣고 다님 |
| sand_storm | tornado + earth | **모래 폭풍**: 적 명중률 감소, 출혈 |
| mega_tornado | tornado + tornado | **거대 회오리**: 크기 ×1.8, 지속 +2초, 흡수한 원소를 모두 유지 |
| void_vortex | tornado + void | **공허 소용돌이**: 주변을 모두 빨아들인 뒤 폭발 |
| supercell | cloud + tornado | **슈퍼셀**: 구름이 회오리 위로 올라가 낙뢰 빈도 ×2 |
| conduction_field | lightning + puddle_water 또는 젖은 적 | **전도 장판**: 물 위 적 전체 감전 + 체인 |
| inferno_field | fire + puddle_oil | **폭염 장판**: 큰 화염 장판 + 폭발 1회 |
| fuse_chain | fire 또는 explosion + explosive | **연쇄 폭파**: 즉시 폭발, 근처 폭발물로 이어짐 |
| black_ice | cold + puddle_water | **빙판**: 미끄러짐, 넘어진 적 받는 피해 + |
| prism_split | beam 또는 projectile + prism | **프리즘 분광**: 3갈래(prism_ring이면 5갈래, 최대 반사 5) |
| refraction | beam + ice | **굴절 산란**: 얼음에서 광선이 사방으로 짧게 |
| blood_whirl | wave(blood) + tornado | **피의 소용돌이**: 출혈 적 끌어모음 |
| burning_swarm | swarm + fire | **불타는 메뚜기**: 떼가 화상 부여 |
| orbit_storm | orb + tornado | **궤도 폭풍**: 구슬이 회오리 둘레를 돌며 체인 시작점 |
| meteor_blast | meteor + puddle_oil | **대폭발**: 반경 ×2 |
| tailwind | gust + projectile(아군) | **순풍**: 투사체 속도·크기 +50% |

## 2. 새 스킬 19 + 지속 효과 4 (`skills.json`, `skillCards.json`)
- 새 계열 **바람(wind)**을 추가한다. 원소는 없고 흡수로 원소를 얻는다. `familyMastery`에 항목을 추가한다.
- 새 `impl`: `tornado`(이동 필드, 끌어당김, 흡수), `cloud`(따라다니는 낙뢰 구름), `orbit`(몸 주위 구슬), `skyStrike`(하늘에서 여러 번 낙하), `swarm`(추적하는 무리), `wave`(전진하는 줄), `beam`(휩쓰는 광선), `puddle`(바닥 웅덩이), `totem`(설치물), `mineLine`(일렬 설치 폭발물). 각각 Sim 단위 테스트를 만든다.

| id | 이름 | 계열 | impl | 핵심 | 태그 |
|---|---|---|---|---|---|
| tornado | 회오리 | wind | tornado | 천천히 전진, 적을 끌어당김, 닿은 원소 1개 흡수해 변신 | tornado |
| twin_tornado | 쌍둥이 회오리 | wind | tornado | 두 개가 교차 전진, 만나면 거대 회오리 | tornado |
| cyclone_spin | 태풍 돌기 | wind | field(self) | 내 주위 회전, 적 투사체를 튕겨 냄 | tornado |
| gust_shot | 돌풍탄 | wind | projectile | 적 밀어냄, 지나간 길에 순풍(아군 투사체 강화) | gust |
| thunderbolt | 벼락 | lightning | skyStrike | 지점에 낙뢰 3회, 감전 적 위에 추가 낙뢰 | lightning |
| thundercloud | 뇌운 | lightning | cloud | 6초간 머리 위 구름, 주변 무작위 낙뢰 | cloud, lightning |
| orbit_orbs | 번개 구슬 궤도 | lightning | orbit | 구슬 3개가 몸 주위를 돎, 닿은 적에서 체인 | orb, lightning |
| fire_pillar | 불기둥 | fire | skyStrike(땅) | 앞으로 불기둥 3개가 차례로 솟음 | pillar, fire |
| oil_flask | 기름병 | fire | puddle | 기름 웅덩이(둔화), 불이 닿으면 폭염 장판 | puddle_oil |
| meteor_shower | 유성우 | fire | skyStrike | 범위에 유성 6개, 크레이터 화염 | meteor, fire |
| frost_comet | 서리 혜성 | cold | skyStrike | 큰 혜성 1개 + 얼음 파편 bounce 3 | ice, cold |
| hailstorm | 우박 폭풍 (재앙) | cold | field | 범위 우박 연타, 빙결 누적 | cold |
| locust_swarm | 메뚜기 떼 (재앙) | poison | swarm | 적 추적·갉아먹음, 처치 시 떼 증식(최대 3무리) | swarm, poison |
| toad_rain | 두꺼비 비 (재앙) | poison | skyStrike | 떨어진 두꺼비가 튀며 독 웅덩이 | poison |
| blood_river | 피의 강 (재앙) | bleed | wave | 전진하는 피 물결, 출혈 적을 끌고 감 | wave, bleed |
| sun_beam | 태양 광선 | light | beam | 1.5초간 휩쓰는 광선 | beam, light |
| prism_totem | 프리즘 | light | totem | 8초 설치, 지나가는 광선·투사체를 3갈래로 | prism |
| void_orb | 공허 구체 | curse | projectile+totem | 멈춘 자리에서 적·적 투사체 흡수 2초 → 방출 폭발 | void, curse |
| dynamite_line | 다이너마이트 줄 | physical | mineLine | 앞으로 5개 설치, 1초 뒤 연쇄 폭발(불 닿으면 즉시) | explosive |

| 지속 효과 id | 이름 | 효과 |
|---|---|---|
| eye_of_storm | 폭풍의 눈 | 회오리 크기 +30%, 흡수 원소 2개까지 |
| rod_body | 피뢰침 몸 | 내 낙뢰가 회오리·구름·물에 닿으면 1회 더 |
| plague_prophet | 재앙의 예언자 | 재앙 스킬을 이어 쓰면 다음 재앙 +25%. 재앙 3종이 동시에 있으면 조합 **열 가지 재앙**(화면 어두워짐 + 전체 피해 +30%, 6초) |
| fuse_master | 도화선 장인 | 폭발이 근처 폭발물을 즉시 터뜨림, 연쇄 깊이 +1 |

- 수치는 같은 쿨타임·마나의 기존 스킬과 비슷한 DPS로 잡는다. 상호작용으로 강해지는 몫은 기본 수치에 넣지 않는다.
- 설명에는 어떤 것과 합쳐지는지 한 줄을 쓴다. 예: "불이 닿으면 화염 회오리".
- **무기 형태 카드 친화 추가**(`weaponForms.json`)

  | 형태 | 친화 스킬 |
  |---|---|
  | harpoon·whaling_harpoon | tornado, gust_shot |
  | boat_hook | hailstorm, frost_comet |
  | great_pick | thunderbolt |
  | rock_drill | thundercloud, orbit_orbs |
  | arc_gun | orbit_orbs, thunderbolt, sun_beam |
  | mining_pick | sun_beam, prism_totem |
  | stoker_blade | oil_flask, fire_pillar, meteor_shower |
  | flare_gun | meteor_shower |
  | crowbar | dynamite_line |
  | shotgun | gust_shot |
  | khopesh·trident | locust_swarm, toad_rain, blood_river |
  | sabre | twin_tornado, cyclone_spin |

## 3. 새 유물 무기 6 · 유물 장비 8 (`uniques.json`, `mechanics`)
| id | 바탕 | 효과 | 그림 |
|---|---|---|---|
| shu_whirl_harpoon | harpoon_t4 | 찌를 때마다 작은 회오리(2초). 찌른 적의 원소를 흡수 | weapons_relic2 #1 |
| set_storm_pick | great_pick_t4 | 내려찍으면 낙뢰 2 + 뇌운 4초 | #2 |
| locust_khopesh | khopesh_t4 | 처치 시 메뚜기 3(최대 12) | #3 |
| ra_prism_gun | arc_gun_t4 | 탄이 짧은 3갈래 광선. 프리즘 근처면 5갈래 | #4 |
| hail_shotgun | shotgun_t4 | 산탄이 우박. 냉기 적에 파편 튕김 | #5 |
| blood_river_trident | trident_t4 | 찌르기마다 짧은 피의 물결 | #6 |
| eye_of_storm_helm | leaders_pith | 회오리 흡수 원소 +1, 지속 +1초 | uniques_c #1 |
| lightning_rod_coat | canvas_duster | 내 낙뢰가 30%로 1번 더, 번개 저항 + | #2 |
| plague_scroll | idol_necklace | 재앙 스킬 쿨타임 −20%, 재앙 2종 동시면 피해 +20% | #3 |
| thundercloud_boots | riding_boots | 대시 경로에 작은 낙뢰 3 | #4 |
| oil_belt | bandolier | 구급 상자 사용 시 주변 기름 웅덩이 | #5 |
| prism_gloves | brass_gloves | 투사체·광선 갈래 +1 | #6 |
| void_lantern | storm_lantern | 공허 흡수 상한 +50%, 랜턴 빛 안 적을 천천히 당김 | #7 |
| storm_ring | brass_ring | 회오리가 근처 낙뢰·구름을 끌어와 합체, 회오리 피해 +15% | #8 |

- 드롭은 u0.16.0 유물 규칙(지하 2층부터, 보스 확정 1)을 따른다.
- **연계 조합 이름** 14개를 `combos.json`에 추가한다(위 상호작용 규칙 id와 이름). 기존 조합 id(blood_circus, plague_storm, prism_burst, twin_storm 등 16개)와 겹치지 않게 한다. 예: 화염 회오리, 뇌운 회오리, 눈보라, 역병 회오리, 거대 회오리, 공허 소용돌이, 슈퍼셀, 전도 장판, 폭염 장판, 연쇄 폭파, 프리즘 분광, 피의 소용돌이, 불타는 메뚜기, 열 가지 재앙.

## 4. 이펙트 리소스 연결 (`ArtSource/cartoon/fx/`)
- 시트 9장(4×4, `ui_burst`만 3×2): `hit`·`tornado`·`lightning`·`fire`·`frost_water`·`plague`·`blood_void`·`light_powder`·`ui_burst`. 칸 이름표는 `layout.json`에 `fx` 분류로 추가한다.
  - 칸 순서는 프롬프트 문서 `docs/art/gpt-fx-and-relics.md`와 같다. 사용자가 이 문서를 같이 넣는다.
- **잉크 색 입히기 셰이더** `InkTint`
  - 흰색 부분 → 지정 색, 검은 선 → 그대로, 회색 → 지정 색의 어두운 톤
  - 원소 색은 `fx.json`의 원소 색 표에서 가져온다.
  - 한 그림을 모든 원소에 쓴다.
- **애니메이션 칸**(회오리 8, 거대 회오리 4, 번개 구슬 4, 불기둥 4, 폭발 4, 파도 4, 메뚜기 떼 3, 피의 물결 3, 공허 4)
  - 10~12fps로 반복한다.
  - 칸마다 선이 살짝 다른 것은 손그림 "꿈틀거림"으로 그대로 쓴다.
- 기존 코드 이펙트(`Fx_*` 프리팹, u0.15.0 부품)를 그림이 있으면 그림으로 바꾼다. 없으면 코드 그림을 쓴다.
  - 번개 줄기: LineRenderer 지그재그 대신 `lightning` 시트 줄기 조각을 이어 붙인다. 줄기 그림이 없으면 기존 방식을 쓴다.
  - 사슬: `blood_void` 사슬 고리
  - 조합 배너: `ui_burst` 리본 + 뒤 폭발 모양
- 각 새 스킬·상호작용 결과마다 이펙트 프리팹을 만든다(`World/Prefabs/Fx/`). 등록표(`WorldPrefabs.asset`)에 연결한다.
- 성능: 회오리 6 + 구름 3 + 메뚜기 4무리 + 웅덩이 12가 동시에 있는 장면에서 프레임 시간, GC, 파티클 수를 표로 남긴다. 예산을 넘으면 오래된 것부터 줄인다.

## 5. 확인과 밸런스
- 스크린샷: 상호작용 19종 발동 장면, 새 스킬 19종, 유물 14종 → `docs/screenshots/u0.18.0/`
- 갤러리에 "상호작용 실험실"을 추가한다. 두 스킬을 골라 겹쳐 쏴 볼 수 있게 한다.
- 테스트
  - `InteractionTests`: 규칙 19개 각각 발동, 상한·재발동 간격, 결정성
  - `NewSkillTests`: impl 10종
  - `RelicMechanicsTests`
  - 조합 14개 만족 가능성
- 밸런스
  - 봇: 무기 5계열 × 시드 2 × 지하 1·3층, 새 유물 착용 세트 포함
  - 처치 속도는 u0.17.0 대비 최대 +40%까지 허용한다
  - 연쇄 예산 초과 횟수와 한 프레임 피해 상한을 기록한다

커밋: `u0.18.0: 바람 계열·스킬 오브젝트 상호작용 19·연계 스킬 19+지속 4·유물 14·연계 조합 14·잉크 이펙트 리소스`

---

## 보고 (한국어, 버전마다 `docs/reports/<버전>.md`)
1. **사용자가 할 일**(맨 위): 넣어야 할 그림과 상태, 눈으로 확인할 것, 결정할 것
2. 바뀐 구조와 사용자가 고칠 곳
3. 근거: 테스트 수, 봇 전후 비교
4. 스크린샷(u0.17.1은 원인과 전후를 맨 위에)
5. 남은 문제
- `docs/how-to-modify.md`에 추가할 것: 상호작용 규칙 추가, 새 스킬 오브젝트 만들기, 이펙트 그림 넣기, 정적 캐시 추가 시 `[ResetOnPlay]` 규칙
