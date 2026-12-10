# u0.16.1 ~ u0.17.0 (최종 통합) — 손·체력바 수정 · 새 캐릭터 프레임·표정·머플러 · 과장된 무기 100종

> `ARPG_Unity`에서 실행. 기준: `d2de8dd`("카툰 리소스 추가") 바로 위.
> 이 문서 하나로 u0.16.1 → u0.16.2 → u0.17.0을 차례로 끝까지 진행한다. 이전에 따로 받은 u0.16.1·u0.16.2 문서는 이 문서로 대체된다.

## 진행 방식 (가장 중요)
- 먼저 읽을 것: `AGENTS.md`, `CHANGELOG.md`, `docs/progress.md`, `docs/reports/blocked.md`, `docs/reports/u0.14.0.md`·`u0.15.0.md`·`u0.16.0.md`, `docs/how-to-modify.md`, `docs/ui-guide.md`, `ArtSource/cartoon/layout.json`·`README.md`·`generation-details.json`
- 중간에 확인 질문 없이 끝까지 진행한다. 막히면 그 항목만 건너뛰고 `blocked.md`에 적는다. `progress.md`는 계속 갱신한다.
- 버전마다 확인하고 커밋·push한다.
  - MCP로 컴파일 오류 0, EditMode·PlayMode 테스트 전부 통과, `Tools/UI/Validate` 0건
  - 게임 흐름을 한 번 플레이하고 스크린샷을 `docs/screenshots/<버전>/`에 남긴다.
- **그림은 일부만 있어도 멈추지 않는다.**
  - 사용자가 `ArtSource/cartoon/`에 새 그림을 넣는 중이다(새 캐릭터 시트, 표정, 무기 25장).
  - 없는 그림은 지금 그림 또는 계열 대표 그림으로 대신한다. 처리 결과 표(`docs/art/cartoon-status.md`)에 "없음"으로 적는다.
  - 나중에 그림을 넣고 `Tools/Art/Process Cartoon Sources`만 다시 실행하면 반영되게 한다.
- 규칙 변경 여부
  - u0.16.1·u0.16.2는 **화면만** 바꾼다. 봇 결과가 u0.16.0과 같아야 한다.
  - u0.17.0은 아이템 데이터를 늘리는 **규칙 변경**이다. 골든 테스트(`Tests/GoldenData/`)는 계속 통과해야 한다. 봇 기준은 새로 만들고 바뀐 이유를 적는다.
  - 기존 아이템 id 19개는 **바꾸지 않는다.** 저장 파일 호환을 위해서다.
- 지켜야 할 규칙: 사용자가 고친 파일 보호(git 작성자 확인), UI·월드 프리팹 규칙, PC 자원 규칙(무거운 명령 하나씩, `-job-worker-count 4`), 웹 저장소 쓰기 금지, V3 우회 금지

---

# u0.16.1 — 손이 무기에 안 붙음 · 몬스터 체력바가 공중에 뜸 · 그림 번짐

## 1. 몬스터 체력바가 공중에 둥둥 뜸 (코드에서 원인 확인됨)
**원인**
- `ActorView` 생성자에서 높이를 `Height = (sprite.rect.height - sprite.pivot.y) * scale`로 잰다. 이건 **텍스처 픽셀** 기준이다.
  - 카툰 스프라이트는 PPU가 `size / fitUnits`라서 도트 PPU(64)의 몇 배다. 같은 월드 높이여도 px 값이 몇 배로 커진다.
  - 그 값으로 `ActorParts.SetHeight`가 체력바와 이름표를 그만큼 높이 올린다.
- 몸 그림은 나중에 방향·프레임별 카툰 그림으로 바뀐다(`EntityViews` 94행 `CartoonMonster`). 그런데 `Height`는 다시 재지 않는다.
- 체력바는 루트에 붙어 있다. 몸의 튀기·늘어남·돌진(`lunge`)·비행 흔들림(`bobY`)을 따라가지 않아서 몸과 따로 논다.

**고칠 것**
- 높이는 **월드 단위**로 잰다: `sprite.bounds.max.y × Body.localScale.y`를 `Coords.PPU`로 px로 바꾼다. 텍스처 px와 `rect`는 쓰지 않는다.
- **개체별 고정 높이**를 쓴다.
  - 몬스터는 `se` 대기 프레임 기준으로 한 번만 잰다.
  - 플레이어는 `s` 대기 프레임 기준으로 잰다.
  - 스타일 전환이나 그림 교체 때만 다시 잰다(`ActorView.RefreshHeight()`).
- 체력바·무력화 게이지·이름표·방패 위치(`Height * 0.45`)는 몸의 **세로 이동만** 따라간다(lunge·Lift·Bob·bobY). 잉크 떨림(jx·jy)과 찌그러짐 배율은 따라가지 않는다.
  - 방법: 매 프레임 `SetPosition`에서 "고정 높이 + 몸 세로 오프셋"으로 둔다.
- `Height`를 쓰는 다른 곳도 같은 기준으로 맞춘다: `HazardView`(147·228행), `GameRunner`(카메라 380행), `GameUi`(떠오르는 글자 183행), 피해 숫자 시작점, 상태 아이콘, 줍기 라벨

## 2. 캐릭터 손(손가락)이 무기에 정상적으로 안 붙음 (코드에서 원인 확인됨)
**원인**
- 카툰 손은 **옆에서 본 오른손**(엄지 위, 손가락 오른쪽)이다. 그런데 `HandRigView`는 손에 `flipX`만 하고 **회전하지 않는다.** 무기가 위·아래·대각선을 향해도 손가락은 옆을 가리킨다.
- 쥔 손(`hand_grip`, C자)은 입구가 오른쪽이라 손잡이 방향과 맞지 않는다.
- 뒤쪽 그리기 순서(무기 −1, 손 −4·−3)에서는 **손이 무기 아래**에 그려져 손잡이가 손을 덮는다.
- 손 크기가 코드 주먹 높이 × 1.3으로 고정이라 몸통과 비율이 맞지 않는다.

**고칠 것 (주먹이 손잡이를 감싸는 방식 — 소울나이트·엔터 더 건전 방식)**
- **무기를 들면 손은 항상 `hand_fist`**를 쓴다. 주 손과 두 손 무기의 보조 손 모두 해당한다.
  - 손 중심을 쥐는 점(`grip`·`support`)에 정확히 맞춘다.
  - 손은 **항상 자기 무기보다 위에** 그린다. 몸 앞·뒤 규칙(front/back)은 그대로 두고, 그 안에서 무기 → 손 순서로 그린다.
- **손도 무기 각도로 회전**한다.
  - 무기가 왼쪽 반원(90°~270°)을 향하면 **y배율 −1**로 엄지가 항상 위에 오게 한다.
  - flipX와 섞지 않는다(이중 반전 금지, v0.19.1 교훈).
- 맨손(대기·달리기·구르기)은 `hand_open`을 쓴다(각도 0, 몸 좌우 방향). 상호작용·조준 보조는 `hand_point`를 쓴다.
  - `hand_grip`은 쓰지 않는다. 데이터 `cartoonHands` 표에서 fist로 바꾼다.
- **손 크기**는 몸통 높이 대비 비율(`HandRigFeel.CartoonHandScale`, 기본 24%)로 정한다.
  - 쉬는 자리는 몸통 옆 가장자리 바로 바깥, 몸통 높이 45~55% 지점이다.
  - 손 리그 편집 창에서 조절할 수 있게 한다.

## 3. GPT 그림 테두리 번짐 제거 (처리 도구)
- 사용자 몸통 시트는 외곽선 바깥에 **반투명 흰 번짐(글로우)**이 있다. 알파 1~223 픽셀이 시트당 약 2만 개다. 종이 바닥 위에서 둘레가 뿌옇게 보인다.
- 처리 단계에서 **검은 외곽선 바깥의 반투명 픽셀을 지운다.**
  1. 알파 ≥ 128이고 어두운 선 픽셀의 바깥 경계를 찾는다.
  2. 그 바깥은 알파 0으로 만든다.
  3. 선 가장자리 1px만 부드럽게 남긴다.
- 모든 분류에 공통으로 적용한다. `layout.json`의 `cleanHalo: true`가 기본값이다.

## 4. 확인
- MCP 스크린샷(카메라 줌 최대)
  - 무기 5계열 × 조준 8방향 × 대기·공격 → `docs/screenshots/u0.16.1/hands/`. 주먹이 손잡이를 감싸는지, 엄지가 위에 있는지, 손이 무기 밑으로 숨지 않는지 확인한다.
  - 몬스터 8종 × 대기·이동·공격, 카툰·도트 둘 다 → `docs/screenshots/u0.16.1/hpbar/`. 체력바가 머리 바로 위 일정한 간격으로 붙어 따라오는지 확인한다.
- 테스트 추가
  - `HpBarHeightTests`: 바 높이와 몸 그림 윗변의 차이가 8±2 px이고, 프레임이 바뀌어도 바 높이가 같다.
  - `HandGripTests`: 0~350°(10° 간격)에서 주먹 중심과 쥐는 점의 거리 ≤ 1px, 엄지 방향이 위쪽 반원, 손 sortingOrder > 무기 sortingOrder
  - `HaloCleanTests`: 처리 결과에 외곽선 바깥 반투명 픽셀이 0개
- 봇 결과는 u0.16.0과 같아야 한다.

커밋: `u0.16.1: 카툰 손 쥐기(주먹·회전·순서)·체력바 높이(월드 단위·고정·몸 따라감)·그림 번짐 제거`

---

# u0.16.2 — 새 캐릭터(프레임이 길어짐)·표정·빨간 머플러

사용자가 새 캐릭터 시트를 `ArtSource/cartoon/player/`에 넣는다. **이전보다 프레임이 길다.**
- 걷기·대기 칸이 3칸보다 많을 수도 있고, 몸이 세로로 길어졌을 수도 있다. 두 경우 모두 자동으로 처리한다.
- 그림을 먼저 확인해서 어느 쪽인지 보고서에 적는다.
- 아직 새 시트가 없으면 지금 3칸 시트로 같은 기능을 만들고 검증한다.

## 1. 지금 구조가 새 시트에서 깨지는 이유 (코드에서 확인됨)
- `CartoonSheet.ProcessCell`이 `fit: height`로 **칸마다 따로** 키를 맞춘다. 찌그러짐·늘어남 프레임이 펴지고, 프레임마다 크기가 튄다.
- `ArtLib.CartoonBody`가 몸통을 **도트 칩 높이**(`ChibiMeta.height[dir]`)에 맞춘다. 길어진 몸이 눌린다.
- `HandRigView.Apply`가 카툰 프레임을 `0 대기, 1·2 걸음` **3칸 고정**으로 고른다(`cf = 1 + … % 2`).
- 발·가슴 위치(`meta.foot`, `meta.chest`)가 도트 칩 기준이다.
- `CartoonTools`가 `layout.json` 기본값에 몸통 칸 수를 3으로 박는다.

## 2. 몸통 처리
- **프레임 수 자동 감지**: 불투명 덩어리 수 = 프레임 수다(왼쪽 → 오른쪽, 여러 줄이면 위 → 아래). `layout.json`의 몸통은 `"frames": "auto"`로 두고, 이름은 `body_<dir>_<i>`로 만든다.
- **시트 단위 배율**: 한 시트 안 모든 프레임에 같은 배율과 같은 발 기준선을 쓴다.
  - 배율은 대기(0번) 프레임 키로 정한다. 프레임마다 다른 원래 키(찌그러짐·늘어남·점프)를 그대로 살린다.
  - 다섯 방향도 `s` 대기 프레임 키 기준으로 통일한다.
- **역할**: 기본값(N칸)은 0 = 대기, 1…N−1 = 걷기 순환이다.
  - 나뉜 시트가 있으면 그것을 우선한다: `body_<dir>_idle.png`, `body_<dir>_walk.png`, (선택) `body_<dir>_roll.png`
- **몸 기준점 자동 측정**: 대기 프레임에서 재서 `<키>.json`에 적는다.
  - `top`(머리·모자 윗변), `foot`(발 기준선 가운데), `chest`(몸통 세로 45%), `sideL`·`sideR`(가슴 높이 좌우 가장자리)
  - `face`: s·se·e 방향에서 눈·입의 작은 검은 덩어리가 모인 영역
  - `scarfTip`: 빨간 픽셀이 있으면 그 끝점
  - 손 리그 편집 창에서 끌어서 고칠 수 있게 한다.

## 3. 몸통을 게임에서 쓰기
- 월드 키는 `HandRigFeel.CartoonBodyHeight`(유닛)로 정한다. 기본값은 도트 키 × (새 그림 세로 ÷ 가로 비율 반영)이다. 길어진 몸이면 그만큼 커진다. 충돌 크기(Sim)는 그대로다.
- **걷기는 이동 거리 기반**: `CartoonStridePx`만큼 움직일 때마다 다음 프레임으로 간다. 프레임이 많아도 느려 보이지 않는다.
- 대기가 2칸 이상이면 `CartoonIdleFps`로 순환한다.
- 발소리 프레임은 `layout.json`의 `stepFrames`에 둔다. 기본값은 걷기 칸 수의 절반 간격 2개다.
- 멈추면 가장 가까운 양발 붙은 프레임을 거쳐 0.08초 안에 대기로 돌아간다.
- 손 쉬는 자리, 무기 높이, 얼굴, 그림자 폭, 체력바·이름표 높이는 모두 측정 기준점으로 계산한다. 도트 칩 `meta.foot`·`meta.chest`는 도트 스타일에서만 쓴다.
- `HandAnims` 키프레임(도트 px)은 카툰일 때 **도트 몸 높이 ↔ 카툰 몸 높이 비율로 환산**한다.

## 4. 표정 교체 (`player/faces.png`, 3×3, 얼굴 선만)
- 표정 9개: neutral · determined · happy · hurt · dizzy · scared · excited · smug · knocked_out
- 몸통 위 별도 SpriteRenderer로 덮어쓴다.
  - 위치·크기는 측정한 `face` 영역을 쓴다. s·se는 그대로, e는 옆으로 좁히고, ne·n은 숨긴다.
  - 몸통에 그려진 원래 얼굴은 같은 자리에 흰 덮개(얼굴 영역 마스크)를 깔아 지우고 표정을 올린다.
- 언제 바꾸는지는 `playerFaces.json`에 둔다.

  | 상황 | 표정 | 유지 |
  |---|---|---|
  | 공격 중 | determined | 공격 동안 |
  | 줍기 | happy | 0.6초 |
  | 피격 | hurt | 0.3초 |
  | 체력 25% 미만 | scared | 계속 |
  | 기절·혼란 | dizzy | 상태 동안 |
  | 레벨업 | excited | 1초 |
  | 치명타 | smug | 0.4초 |
  | 사망 | knocked_out | — |

  우선순위도 같은 파일에 둔다.
- 표정 시트가 없으면 이 기능은 꺼진다.

## 5. 빨간 머플러
- **월드 색 규칙의 유일한 예외**다. 흰 몬스터 무리 속에서 플레이어를 찾게 해 주는 표식이다.
- 몸통 시트에 빨간 픽셀(머플러)이 있으면, 코드로 **머플러 꼬리**를 덧붙인다.
  - 형태: 빨간 리본 2~3마디. LineRenderer 또는 스프라이트 마디. 시작점은 `scarfTip`이다.
  - 움직임: 이동 반대 방향으로 늘어지고, 대시·넉백 때 크게 휘날린다. 세기는 `HandRigFeel`에 둔다.
- 빨간 픽셀이 없으면 꺼진다(`ScarfEnabled` 자동).

## 6. 확인
- 5방향 × 걷기 전 프레임을 이어 붙인 스크린샷(크기 튐 없음), 표정 9개, 머플러 휘날림
- 테스트 추가
  - `BodyFrameTests`: 한 시트 안 배율이 같고 발 기준선 차이 ≤ 1px, 걷기 순환이 N−1칸을 모두 쓴다.
  - `FaceRuleTests`: 상황별 표정과 우선순위
- 봇 결과는 u0.16.0과 같아야 한다.

커밋: `u0.16.2: 몸통 프레임 자동(시트 단위 배율·거리 기반 걷기)·몸 기준점 측정·표정 교체·빨간 머플러`

---

# u0.17.0 — 과장된 무기 100종 (5계열 × 5형태 × 4단계)

목표: 캐릭터는 고정이고 **바뀌는 건 무기뿐**이다. 무기를 주울 때마다 모양·드는 법·스킬 성향이 달라지는 "변화하는 재미"를 만든다.

## 1. 데이터 구조
- 새 파일 `Data/weaponForms.json`을 만든다. 아래 표 25형태가 들어간다.
- 형태 하나 = 바탕 아이템 4개(T1~T4)다. `items.json`의 `bases`는 이 파일에서 **생성**한다.
  - 생성기는 `Tools/Data/Build Weapon Bases`. 결과는 `items.json`에 쓴다. 사람이 고친 값은 `"locked": true`로 보호한다.
- 바탕 아이템 필드 추가
  - `form`, `tier`, `cartoonLength`(몸 키 대비), `hold`(쥐는 법 종류), `hands`(1/2)
  - `mainsOverride`: 형태별 주력 스킬 가중치. 지금 `weaponTypes.mains`를 대신한다.
  - `cardAffinity`: 레벨업 카드 가중치 보너스
  - `implicit`: 고정 특성. u0.16.0 체인 변형·트리거 형식으로 쓴다.
- **기존 19개 id는 그대로**, 표의 해당 칸에 넣는다(아래 굵은 글씨). 이 19개의 기존 수치는 **기준점**이다. 바꾸지 않는다.
- **수치 생성**
  - 같은 계열·같은 단계의 기준 DPS = 그 계열 기존 바탕들의 단계별 평균이다. 단계 배율은 T1 1.0 / T2 1.45 / T3 2.0 / T4 2.7이다.
  - 형태별 성향(피해×, 속도×)을 곱한다. 단, 같은 계열·같은 단계 안에서 DPS 차이는 ±10% 안이다(성향만 다르게).
  - 소켓 최대: T1 2 / T2 3 / T3 4 / T4 5. 한 손 무기는 −1.
  - 고정 특성 세기는 단계별로 오른다(표의 T1→T4 값).
  - 가방 칸(w·h)은 `cartoonLength`와 손 수로 정한다. 한 손 1×3, 두 손 2×3, 아주 긴 것 2×4.
- **드롭**: T1 깊이 1+, T2 깊이 2+, T3 깊이 3+, T4 깊이 4+ 또는 보스. 높은 단계일수록 가중치를 낮게 한다. 도박·수집가 목록에도 넣는다.
- **도감**: 무기 100종 수집 탭을 만든다. 못 찾은 것은 실루엣으로 보인다. 보상(기존 보상 체계 안에서 정함):

  | 수집 | 보상 |
  |---|---|
  | 10 | 보관함 칸 |
  | 25 | 골드 |
  | 50 | 도박 할인 |
  | 75 | 시작 보급 무기 선택 |
  | 100 | 칭호 |

## 2. 25형태 설계표
성향: 피해×/속도×. 주력은 `weaponTypes` 계열 주력 중 가중치. 카드 친화는 레벨업 카드 가중치 +60%.

### 마체테 (한 손, 보조구 가능) — 주력 후보: bash · rend · ember_slash · shield_bash
| 형태 id | T1 / T2 / T3 / T4 이름 | 성향 | 쥐는 법 | 길이 | 주력 가중치 | 카드 친화 | 고정 특성 (T1→T4) |
|---|---|---|---|---|---|---|---|
| jungle_machete | **녹슨 마체테(rusty_machete)** / **야전 마체테(field_machete)** / 정예 마체테 / 왕가의 마체테 | 1.0/1.0 | 몸 앞 비스듬히 위로 | 1.2 | bash 40·rend 25·ember_slash 20·shield_bash 15 | echo_slash, battle_cry, kill_haste | 3번째 타격마다 휘두르기 범위 +20/30/40/50%. T4: 3번째 타격에 echo 1회 |
| kukri | 낡은 쿠크리 / **쿠크리(kukri)** / 구르카 쿠크리 / 피의 제단 쿠크리 | 1.05/0.95 | 몸 앞 낮게 | 1.0 | rend 45·bash 25·ember_slash 15·shield_bash 15 | blood_chain, blood_frenzy, execute, blood_expert | 출혈 적 처치 시 출혈 번짐(spread) 반경 2/2.5/3/3.5. T4: 번질 때 연쇄 깊이 +1 |
| sabre | 낡은 기병도 / **장교용 군도(officers_sabre)** / 근위대 군도 / 파라오 근위 군도 | 0.9/1.15 | 칼끝을 아래로 늘어뜨림 | 1.5 | bash 35·rend 30·ember_slash 25·shield_bash 10 | arc_lash, static_lance, echo_slash, sharp_blades | 치명타 시 근처 1명에게 체인(피해 40/50/60/70%). T4: 체인 2회 |
| saw_blade | 톱날 정글도 / 벌채 톱칼 / 이중 톱날 / 악어 이빨 칼 | 0.85/1.2 | 몸 앞 수평 | 1.2 | rend 40·bash 30·ember_slash 15·shield_bash 15 | venom_slash, venom_split, cascade_mastery | 같은 적 연타 3회마다 다음 연쇄 깊이 +1, 피해 +5/8/11/15%. T4: 연타 2회마다 |
| guard_blade | 손보호 단도 / 너클 마체테 / 철갑 손칼 / 스핑크스 발톱 | 1.1/0.9 | 주먹 쥐듯 몸 가까이 | 0.9 | shield_bash 45·bash 35·rend 10·ember_slash 10 | counter, iron_will, iron_skin, grave_pull | 막기·받아치기 성공 시 주변 적에게 튕김(bounce 1/1/2/2). T4: 튕김에 기절 |

### 벌목도 — 주력 후보: cleave · gs_whirl · sweep · blood_reap
| 형태 id | T1 / T2 / T3 / T4 | 성향 | 쥐는 법 | 손 | 길이 | 주력 가중치 | 카드 친화 | 고정 특성 |
|---|---|---|---|---|---|---|---|---|
| wood_cleaver | **녹슨 벌목도(rusty_cleaver)** / 벌목꾼의 벌목도 / 정예 벌목도 / 신전 벌목도 | 1.0/1.0 | 어깨에 얹음 | 2 | 1.3 | cleave 40·sweep 25·gs_whirl 20·blood_reap 15 | flame_cleave, fissure, tremor | 휘두르기에 맞은 적 1명당 피해 +4/5/6/8%(최대 5명) |
| great_cleaver | 녹슨 문짝칼 / **대형 벌목도(great_cleaver)** / 성벽 가르개 / 오벨리스크 칼 | 1.25/0.75 | 어깨에 무겁게 걸침 | 2 | 1.8 | gs_whirl 40·cleave 35·sweep 15·blood_reap 10 | ground_slam, powder_keg, chain_reaction | 무력화 게이지 +15/20/25/30%. T4: 처치 시 시체 폭발 |
| brush_hook | 덤불칼 / **탐험대 벌채도(expedition_cleaver)** / 갈고리 벌채도 / 덩굴신의 낫칼 | 0.95/1.05 | 몸 옆에 늘어뜨림 | 2 | 1.4 | sweep 40·cleave 30·gs_whirl 20·blood_reap 10 | grave_pull, chain_hook, sand_whirl | 휘두르기 끝에 걸린 적을 당김(pull 1.0/1.3/1.6/2.0타일) |
| stoker_blade | 그을린 삽칼 / 화부의 삽칼 / 기관실 삽칼 / 라의 화로칼 | 1.0/0.95 | 삽처럼 앞으로 | 2 | 1.4 | cleave 35·sweep 25·gs_whirl 20·blood_reap 20 | flame_cleave, ember_cascade, ember_ricochet, ember_expert | 화상 확률 10/15/20/25%, 화상 적 처치 시 불길 번짐(spread). T4: 번짐 2회 |
| khopesh | 낡은 케페시 / 케페시 / 근위대 케페시 / 세트의 케페시 | 0.95/1.1 | 한 손, 갈고리를 앞으로 | **1** | 1.1 | blood_reap 45·sweep 25·cleave 20·gs_whirl 10 | blood_frenzy, berserker, lifesteal, curse_brand | 출혈 적에게 detonate(쌓인 출혈 30/40/50/60% 즉시). T4: 터질 때 체력 회복 |

### 곡괭이 — 주력 후보: smash · quake_line · shockwave · quake_slam
| 형태 id | T1 / T2 / T3 / T4 | 성향 | 쥐는 법 | 손 | 길이 | 주력 가중치 | 카드 친화 | 고정 특성 |
|---|---|---|---|---|---|---|---|---|
| hand_pick | **손 곡괭이(hand_pick)** / 강철 손곡괭이 / 발굴 대장 손곡괭이 / 석공의 망치곡괭이 | 0.8/1.3 | 한 손, 머리를 위로 | 1 | 0.9 | smash 45·quake_line 25·shockwave 20·quake_slam 10 | tremor, echo_mind, kill_haste | 3타마다 작은 충격파(반경 1.2/1.4/1.6/1.8) |
| expedition_pick | 낡은 곡괭이 / **원정대 곡괭이(dig_pickaxe)** / 정예 곡괭이 / 왕묘 발굴 곡괭이 | 1.0/1.0 | 어깨 뒤로 걸침 | 2 | 1.2 | smash 35·quake_line 25·shockwave 25·quake_slam 15 | ground_slam, sand_whirl, iron_skin | 파기·석관 열기 속도 +20/30/40/50%, 내려찍기 범위 +10/15/20/25% |
| great_pick | 바위 깨는 곡괭이 / **대형 곡괭이(great_pickaxe)** / 암반 파쇄기 / 피라미드 쐐기 | 1.3/0.75 | 머리를 등 뒤로 크게 | 2 | 1.8 | quake_slam 40·shockwave 30·smash 20·quake_line 10 | ground_slam, ice_crush, seismic_charge | 내려찍기 시 지진 echo 1회(피해 30/40/50/60%) |
| mining_pick | 갱도 곡괭이 / **광산용 곡괭이(mining_pick)** / 탄광 감독 곡괭이 / 지하왕국 곡괭이 | 1.0/1.0 | 어깨에 걸치고 랜턴이 흔들림 | 2 | 1.3 | smash 30·shockwave 30·quake_line 25·quake_slam 15 | sun_strike, sentry_lantern, mana_tide | 빛 피해 추가 +3/6/10/15%, 랜턴 빛 반경(lanternSlow 효과 약하게) |
| rock_drill | 수동 착암 정 / 증기 착암기 / 전동 착암기 / 테슬라 착암기 | 0.95/1.05 | 두 손으로 앞에 수평 | 2 | 1.4 | smash 30·quake_line 30·shockwave 25·quake_slam 15 | spark_bolt, tesla_coil, overcharge, static_field, storm_web | 타격 시 감전 10/15/20/25%, 감전 적에게 체인 1회. T4: 체인 2회 |

### 작살 — 주력 후보: pierce · triple_thrust · spear_sweep · venom_spear
| 형태 id | T1 / T2 / T3 / T4 | 성향 | 쥐는 법 | 길이 | 주력 가중치 | 카드 친화 | 고정 특성 |
|---|---|---|---|---|---|---|---|
| crowbar | **쇠지렛대(crowbar)** / 강철 지렛대 / 금고털이 지렛대 / 석관 여는 지렛대 | 1.1/0.95 | 한 손으로 질질 끔, 끝이 바닥 가까이 | 1.3 | spear_sweep 45·pierce 25·triple_thrust 20·venom_spear 10 | charge, counter, rush | 맞은 적 기절 5/8/11/15%, 상자 열기 속도 +50% |
| harpoon | 낡은 작살 / **작살(harpoon)** / 정예 작살 / 나일 사냥 작살 | 1.0/1.0 | 창처럼 앞으로, 두 손 벌림 | 1.5 | pierce 40·triple_thrust 30·spear_sweep 20·venom_spear 10 | chain_hook, chain_spear, rush | 꿰뚫은 적 1명당 다음 찌르기 피해 +6/8/10/12%(최대 4) |
| whaling_harpoon | 녹슨 포경 작살 / **포경 작살(whaling_harpoon)** / 포경선장의 작살 / 리바이어던 작살 | 1.2/0.8 | 어깨 위로 들고 던질 듯 | 1.8 | pierce 45·spear_sweep 25·triple_thrust 20·venom_spear 10 | blood_chain, chain_spear, grave_pull | 찌른 적을 사슬로 묶음(tether 2/2/3/3, 피해 공유 20/25/30/35%) |
| boat_hook | 낡은 갈고리 장대 / **갈고리 장대(boat_hook)** / 항만 갈고리 / 나일 뱃사공 갈고리 | 0.9/1.05 | 장대를 비스듬히 세움 | 1.6 | spear_sweep 35·pierce 30·triple_thrust 25·venom_spear 10 | tidal_wave, rain_bolt, frost_web | 당기기(pull 1.2/1.5/1.8/2.2타일). T4: 당긴 적 젖음 |
| trident | 어부의 삼지창 / 늪지 삼지창 / 독사냥 삼지창 / 소베크의 삼지창 | 0.95/1.05 | 창처럼 앞으로 | 1.5 | venom_spear 45·triple_thrust 30·pierce 15·spear_sweep 10 | venom_split, poison_dart, scarab_familiar, venom_expert | 독 적 명중 시 독이 3갈래로 갈라짐(split 피해 30/40/50/60%) |

### 총기 — 주력 후보: rapid_shot · pierce_arrow · spread_shot · frost_shot
| 형태 id | T1 / T2 / T3 / T4 | 성향 | 쥐는 법 | 손 | 길이 | 주력 가중치 | 카드 친화 | 고정 특성 |
|---|---|---|---|---|---|---|---|---|
| revolver | 낡은 리볼버 / **6연발 리볼버(six_shooter)** / 보안관 리볼버 / 황금 탄창 리볼버 | 0.9/1.2 | 한 손으로 앞을 겨눔 | 1 | 0.9 | rapid_shot 50·pierce_arrow 20·spread_shot 15·frost_shot 15 | trigger_habit, roll_reload, ricochet_shot | 6발째 탄 치명타 확정 + 피해 +20/30/40/50% |
| rifle | 낡은 사냥총 / **레버식 소총(lever_rifle)** / 사냥꾼 소총 / 사막의 저격총 | 1.2/0.8 | 두 손, 앞손은 총열 아래 | 2 | 1.5 | pierce_arrow 45·rapid_shot 25·frost_shot 15·spread_shot 15 | mark, marksman, static_lance | 관통 +1/1/2/2, 먼 적일수록 피해 최대 +10/15/20/25% |
| shotgun | 톱질한 엽총 / **쌍발 엽총(double_shotgun)** / 코끼리 엽총 / 나팔 총구 엽총 | 1.15/0.85 | 두 손, 허리 높이 | 2 | 1.5 | spread_shot 50·rapid_shot 20·frost_shot 15·pierce_arrow 15 | frost_volley, incendiary_round, disengage | 근접 넉백 +, 산탄 튕김(bounce 0/1/1/2) |
| flare_gun | 낡은 신호총 / **신호탄 권총(flare_pistol)** / 해군 신호총 / 라의 신호총 | 1.0/0.95 | 한 손, 하늘 쪽으로 살짝 | 1 | 0.9 | spread_shot 30·pierce_arrow 25·rapid_shot 25·frost_shot 20 | flare_shot, incendiary_round, explosive_arrow, ember_ricochet | 명중 시 작은 화염 폭발(반경 0.8/1.0/1.2/1.5) |
| arc_gun | 전기 실험 권총 / 방전총 / 아크 방사기 / 번개신의 방사기 | 0.95/1.05 | 두 손, 코일이 빛남 | 2 | 1.2 | rapid_shot 30·pierce_arrow 30·frost_shot 20·spread_shot 20 | spark_bolt, arc_lash, ball_lightning, storm_call | 탄이 감전 적 사이로 체인(1/1/2/3) |

- 유물 8종(u0.16.0)은 그대로 두고, 바탕 형태만 위 표의 형태 id로 연결한다. 예: `tesla_harpoon` → whaling_harpoon 형태
- 기존 `weaponTypes.mains`는 형태에 `mainsOverride`가 없을 때만 쓴다.
- 스킬 id가 실제로 없으면 가장 가까운 기존 스킬로 바꾸고 보고서에 적는다.

## 3. 그림 (사용자가 GPT로 만드는 중)
- 시트: `weapons/<형태 id>.png`(세로 4줄 = T1~T4, 1024×1536). `_a`·`_b`로 나뉜 경우는 이어 읽는다.
- 키는 `wpn_<바탕 id>`다. 그림이 없으면 다음 순서로 대신한다.
  1. 같은 형태의 가까운 단계 그림 + 단계 장식(T3 리벳 점, T4 상형문자 문양을 코드로 덧그림)
  2. 계열 대표 그림(예전 `weapons_base`)
  3. 코드 그림
- **쥐는 점 = 마젠타 점**: 칸마다 순수 마젠타(#FF00FF ±40) 덩어리를 찾는다.
  - 중심 = 쥐는 점이다. 왼쪽 점이 `grip`, 그다음 점이 `support`다.
  - 찾은 뒤 마젠타는 주변 흰 면 색으로 메워 지운다(외곽선 위면 검정).
  - 점이 없으면 기본값: 왼쪽 끝에서 폭의 18%(보조는 45%), 세로는 그 x의 불투명 구간 가운데
  - 결과는 `weaponAnchors.json`의 `cartoon.<키>`에 `grip`·`support`·`tip`으로 적는다. 사용자가 고친 값(`locked`)은 덮어쓰지 않는다.
- 처리 목표 해상도는 `cartoonLength`에 맞춰 키운다. 줄였을 때 외곽선이 1920×1080에서 2~3px가 되게 한다.

## 4. 무기마다 드는 법과 공격이 달라 보이게
- 표의 "쥐는 법"을 `handAnims.json`의 `carry.<형태 id>`(대기·달리기 자세)로 만든다.
  - 손 위치는 `grip`·`support`에 맞춘다(u0.16.1 주먹 규칙). 두 손 무기는 두 주먹 모두 무기 위에 그린다.
- 공격 과장(값은 `HandRigFeel`)

  | 계열 | 과장 |
  |---|---|
  | 휘두르기 | 크게 젖혔다 넘김(호 각도 +30%). 넘기는 순간 길이 방향 1.15배 늘림(스미어). 끝에서 0.05초 멈춤 |
  | 내려찍기(곡괭이·대형 벌목도) | 머리 위로 크게 들었다 찍음. 맞는 순간 무기와 몸 찌그러짐 + 잉크 먼지 |
  | 찌르기(작살·삼지창) | 뒤로 당겼다 길게 뻗음. 뻗을 때 1.2배 늘림 |
  | 총기 | 반동으로 총구가 튐. 큰 총은 몸이 뒤로 밀림. 총구 = `tip` |

- 무기를 바꾸면 손에서 "뿅" 커졌다 줄어들며 나타난다(0.15초).
- **주웠을 때 비교**: 바닥 무기 툴팁에 지금 무기와 나란히 그림, 형태, 단계, 고정 특성 차이를 보여 준다. "변화"가 한눈에 보이게 한다.
- 갤러리 씬에 "무기 넘겨보기"를 추가한다. 100종을 한 개씩 들려 보고 공격해 본다.

## 5. 확인과 밸런스
- 처리 결과 표: 형태별 그림 있음/없음, 쥐는 점(마젠타 / 기본값), 빠진 칸
- 스크린샷: 계열별 5형태 × T1·T4 대기·공격 → `docs/screenshots/u0.17.0/weapons/`
- 테스트 추가
  - `WeaponFormTests`: 100개 바탕 생성. 기존 19개 id·수치 불변. 같은 계열·단계 DPS ±10%. 모든 주력·카드 친화 스킬 id 존재. 고정 특성이 엔진에서 실행 가능
  - `WeaponAnchorTests`: 모든 무기에 grip이 있고, 두 손 무기는 support도 있음. 결과 그림 마젠타 0
  - `HandGripTests`를 100종 + 유물 8종으로 확장
  - 저장 호환: u0.16.0 저장 파일을 불러와도 무기가 그대로
- 밸런스
  - 봇: 계열 5 × 형태 5 × 시드 2, 지하 1·3층
  - 형태 간 평균 처치 시간 차이가 ±15% 안
  - 단계가 오를수록 처치 시간이 줄어든다
  - 고정 특성으로 연쇄 예산 초과가 늘지 않는다

커밋: `u0.17.0: 무기 100종(5계열×5형태×4단계)·형태별 주력·카드 친화·고정 특성·쥐는 점 자동·계열별 자세·도감`

---

## 보고 (한국어, 버전마다 `docs/reports/<버전>.md`)
1. **사용자가 할 일**(맨 위): 넣어야 할 그림 목록과 상태, 눈으로 확인할 것, 고칠 쥐는 점
2. 바뀐 구조와 사용자가 고칠 곳(데이터 파일·에셋)
3. 근거: 테스트 수, 봇 전후 비교(u0.17.0은 바뀐 이유 포함)
4. 전후 비교 스크린샷(u0.16.1은 손 2장·체력바 2장을 맨 위에)
5. 남은 문제
- `docs/how-to-modify.md`에 추가할 것: 새 무기 형태 추가, 단계 수치 바꾸기, 쥐는 점 고치기, 표정 규칙 바꾸기
