# 패리티 점검 — 웹 v0.1.0 ~ v0.19.1 기능 대 Unity (u0.8.0 기준)

> 상태: ✅ 같음 · 🟡 같지만 표현·방식이 다름 · ⛔ 하지 않음(이유 있음)
> 확인 방법: **골든** = TS가 만든 기준 JSON과 C# 결과 비교(EditMode 테스트) · **테스트** = NUnit EditMode · **컴파일** = `build-runtime.sh`로 컴파일만 · **코드 대조** = 웹 소스와 줄 단위로 맞춰 읽음
> 이 세션에서는 새로 컴파일한 DLL 실행이 막혀(blocked #3) EditMode 테스트·봇·에디터 플레이를 직접 돌리지 못했다. "테스트"·"골든"은 테스트 코드가 있다는 뜻이고, 마지막으로 통과를 확인한 것은 u0.2.0(골든 전체 통과)이다. 실행 확인 절차는 FINAL.md "사용자가 할 일" 참고.

## 요약

| 구분 | 항목 수 | ✅ | 🟡 | ⛔ |
|---|---|---|---|---|
| 게임 규칙 (Core·Sim) | 31 | 31 | 0 | 0 |
| 화면·연출 (Runtime·UI) | 29 | 20 | 8 | 1 |
| 개발 도구 | 4 | 0 | 1 | 3 |
| 합계 | 64 | 51 | 9 | 4 |

## 1. 게임 규칙 (Core·Sim)

| 웹 | 기능 | Unity | 확인 | 차이 |
|---|---|---|---|---|
| 0.1.0 | 절차 생성 던전(방·복도·출구), 타일 충돌, A* 이동 | ✅ Core `MapGen`·`Pathfinding` | 골든(mapgen·pathfinding) | — |
| 0.1.0 | 몬스터 AI(추적·원거리·돌진), 스폰 | ✅ Sim `MonsterAI`·`Spawner` | 코드 대조·봇 | — |
| 0.1.0 | 레벨업 카드 3장 선택 | ✅ Core `Progression` | 골든(progression) | — |
| 0.1.0 | 아이템 등급·접두/접미 옵션·드랍 표 | ✅ Core `Items` | 골든(items) | — |
| 0.1.2 | 액션 조작 모드(좌클릭 = 커서 방향 공격) | ✅ `PlayerController` | 코드 대조 | — |
| 0.2.0 | 이동 막힘 해결(벽 미끄러짐·끼임 탈출) | ✅ `World.MoveActor` | 코드 대조 | — |
| 0.2.2 | 해골 궁수 뒷걸음 수정 | ✅ `MonsterAI` | 코드 대조 | — |
| 0.3.0 | 탈출 구조: 안전 주머니·사망 시 손실·밧줄·무너진 갱 채널링 | ✅ Core `Extraction`·`Portals` + Sim `GameSession` | 테스트(원정_포기 등) | — |
| 0.4.0 | 룬 24종·베이스 품질·수치 범위·대장간 | ✅ Core `Runewords`·`Blacksmith` | 골든(runewords·economy) | — |
| 0.5.0 | 룬 공명·도감 마일스톤 | ✅ Core `Resonance`·`Progression` | 골든(runewords·progression) | — |
| 0.6.0 | 무기 빌드(무기 → 주력 스킬, 직업 없음) | ✅ Core `Weapons`·`ItemSkills` + Sim `SkillRunner` | 골든(skills)·봇 | — |
| 0.7.0 | 은신처 시설·상인·수집가·의뢰·감정사·박물관 | ✅ Core `Hideout`·`Salvage` | 골든(economy·misc) | — |
| 0.7.0 | 도박 4종·확률표 | ✅ Core `Gamble` | 골든(gamble) | u0.9.0: rng 상태 32비트 자르기(2^53 전까지 같은 수열) |
| 0.8.0 | 저주받은 원정대 컨셉(유물·해독 노트·석관·저주) | ✅ Core `Relic` | 골든(relic) | u0.9.0: 유물 훅 없이 직접 연결(결과 같음) |
| 0.9.0 | 빠른 줍기(G)·주변 목록(Tab)·입력 버퍼 | ✅ `GameSession`·`PlayerController` | 코드 대조 | — |
| 0.10.0 | 미니맵 밝히기·아이콘 | ✅ Sim `MinimapModel` | 테스트 | — |
| 0.10.0 | 파괴 가능한 오브젝트·함정 | ✅ Core `Breakables`·`Traps` + Sim `Hazards` | 코드 대조 | — |
| 0.11.0 | 장비 일괄 정리 규칙 | ✅ Core `Salvage`·`Inventory` | 골든(inventory) | — |
| 0.11.0 | 튜토리얼 조건·순서 | ✅ `Tutorials`(데이터 그대로) | 테스트(데이터 읽기) | — |
| 0.12.0 | 장신구 4부위·발동(proc)·피해 변환·구르기 강화·구급 상자 | ✅ `Procs`·`World` | 골든·코드 대조 | — |
| 0.13.0 | 라벨 배치(더미·공개·접힘), 줍기 거리 | ✅ Core `LabelLayout` | 골든(labels) | — |
| 0.15.0 | 기력 자원 루프·무력화·오버킬·학살 연쇄·상태 반응 | ✅ Core `Combat`·`Stats` + Sim `World` | 골든(stats)·봇 | — |
| 0.16.0 | 스킬 31종·계열 숙련·계열 피해 | ✅ `SkillRunner` | 골든·봇 | — |
| 0.16.0 | 1층 난이도·깊이 배율·새 몬스터 2종·대제사장 | ✅ 데이터 그대로 | 봇(blocked #6) | — |
| 0.17.0 | 보스 후 포탈 위치·구역 이동 확인·공격 이동·기본 보급 악용 차단 | ✅ `GameSession`·`Departure` | 테스트·코드 대조 | — |
| 0.17.0 | 방향 결정(`facing`) | ✅ Core `Facing` | 코드 대조·테스트 | — |
| 0.18.0 | 애니메이션 규칙(공격 중 방향 고정) | ✅ Sim `AnimRules` | 테스트(웹 animRules 이식) | — |
| 0.18.0 | 우클릭 행동 6종(막기·비추기·차지·끌어당기기·정조준·밀쳐내기) | ✅ Sim `RightClickSystem` | 코드 대조 | — |
| 0.18.0 | 발굴 미니게임·보상·위험 | ✅ Core `Dig` + Sim `DigSystem` | 골든(dig) | — |
| 0.19.1 | 스카라베 떼 패링 창·발굴 재개 버그 수정 | ✅ | 코드 대조 | — |
| 전체 | 세이브 형식·버전·마이그레이션(웹 세이브 그대로 읽기) | ✅ Core `Save` + 웹 세이브 가져오기 | 골든(save) | 저장 위치만 파일(`persistentDataPath/saves`) |

## 2. 화면·연출 (Runtime·UI)

| 웹 | 기능 | Unity | 확인 | 차이 |
|---|---|---|---|---|
| 0.1.0 | 등각 타일 바닥·벽·장식, 깊이 정렬 | ✅ `MapView`(Isometric Tilemap) | 컴파일·u0.3.0 에디터 확인 | sortingOrder = depth × 8 |
| 0.1.0 | HUD(체력·기력·스킬 줄·경험치) | ✅ `HudView` | 컴파일 | UI Toolkit |
| 0.1.1 | 타격감: 히트스톱·흔들림·흰 번쩍임·피해 숫자 | 🟡 `FxView`·`CameraRig` | 컴파일 | **줌 펀치 없음**(Pixel Perfect와 충돌, blocked #4) |
| 0.1.1 | 스킬 가시성(경고 장판·궤적) | 🟡 `FxView` | 컴파일 | Phaser ADD 블렌드 → 일반 알파 (밝게 겹치는 정도가 약함) |
| 0.2.0 | PC 해상도·전체 화면(F11) | ✅ `GameRunner`·빌드 설정 | 컴파일 | 기본 1280×720, 전체 화면 창 |
| 0.2.1 | 선택창 오선택 방지(열린 직후 입력 무시) | ✅ `OverlayViews` | 코드 대조 | — |
| 0.3.0 | 탈출 결과 화면·출구/포탈/무너진 갱 표시와 라벨 | ✅ `EntityViews.SyncPortals`(u0.8.0 라벨·가까이 강조 추가) | 컴파일 | — |
| 0.4.0~0.7.0 | 베이스캠프(창고·시설·대장간·룬·도박·감정·박물관) | ✅ `TownView`·`HideoutPanels` | 컴파일 | — |
| 0.7.0 | 베이스캠프 배경(모닥불·원정대원·천막·포탈) | 🟡 `TownBackdrop`(u0.8.0) | 컴파일 | 같은 구성, 위치는 근사 |
| 0.8.0 | 저주받은 원정대 그림(코드 그림 텍스처) | ✅ Game.Art `Textures` | simcheck atlas 비교(u0.3.0) | — |
| 0.9.0 | 사거리 표시 링·"사거리 밖" 글자 | ✅ `HazardView.DrawRange`·`GameUi`(u0.8.0) | 컴파일 | — |
| 0.9.0 | 키 다시 지정·설정 화면 | ✅ `PauseMenu` | 컴파일 | — |
| 0.9.0 | 상황별 커서(기본·검·손·문) | ✅ `CursorArt`(u0.8.0, 같은 SVG 경로) | 컴파일 | OS 커서(32px) |
| 0.9.0 | 클릭 대상: 라벨·접힌 더미·출구·포탈·무너진 갱 | ✅ `GameRunner.ResolveClick`(u0.8.0) | 컴파일 | u0.7.0까지 빠져 있었음(이번에 발견·추가) |
| 0.9.0 | 커서 아래 몬스터 붉은 표적 링 | ✅ `EntityViews`(u0.8.0) | 컴파일 | — |
| 0.10.0 | 미니맵·큰 지도(M) | ✅ `MinimapView` | 컴파일 | — |
| 0.11.0 | 튜토리얼 스포트라이트 카드 | ✅ `Tutorials` | 컴파일 | CSS 선택자 → 클래스 조회 |
| 0.11.0 | 카메라 흔들림 완화(설정) | ✅ `FxView.Shake` | 코드 대조 | — |
| 0.12.0 | 장비창 5칸 추가·툴팁 | ✅ `InventoryPanel`·`ItemTooltip` | 컴파일 | — |
| 0.13.0 | 바닥 라벨·연속 줍기(끌기)·가방 가득 흔들림 | ✅ `EntityViews`·`GameRunner.UpdateDragPickup`(u0.8.0) | 컴파일 | — |
| 0.13.0 | 각인 홈 아이콘 표시 | ✅ Game.Art `Icons`·`ItemIcons` | 컴파일 | — |
| 0.14.0 | 플레이어 도트 스프라이트(무기 분리 부착) | 🟡 | — | v0.19.0 손 리그로 대체된 옛 리그는 옮기지 않음(웹도 손 리그가 기본) |
| 0.15.0 | 사운드(ZzFX 절차 생성)·재질음·환경음·볼륨 | 🟡 Game.Art `ZzFX`·`AudioBank` | simcheck zzfx 비교 | **노이즈 소리 51개 비트 단위 불일치**(blocked #5, 귀로는 같은 종류) |
| 0.15.0 | 피해 숫자 모드(전부/합산/치명타/끄기) | ✅ `FxView` | 코드 대조 | 월드 글자 TextMesh(blocked #2) |
| 0.15.0 | 총기 반동·총구 섬광·탄피 | ✅ `FxView` | 컴파일 | — |
| 0.16.0 | 스킬 정보 창·계열 표시 | ✅ `SkillInfoPanel` | 컴파일 | — |
| 0.18.0 | 우클릭 칸 HUD·흔적 표시·발굴 미니게임 화면 | ✅ `HudView`·`HazardView` | 컴파일 | — |
| 0.19.0 | 손 분리형 리그(몸 8방향 + 두 손 + 코드 애니메이션) | ✅ `HandRigView` | 컴파일·u0.3.0 에디터 확인 | 좌우 반전 규칙을 하나로(이중 반전 재발 방지) |
| 전체 | 월드 글자 품질 | ⛔ TextMeshPro 미사용 | — | 패키지 없음(blocked #2) → TextMesh + 그림자 |

## 3. 개발 도구

| 웹 | 기능 | Unity | 이유 |
|---|---|---|---|
| 0.14.0 | 앵커 편집기 `?anchors` | ⛔ | 옛 리그(0.14) 전용, 손 리그로 대체됨 |
| 0.19.0 | 손 리그 편집기 `?rig` | ⛔ | 조정값은 `Data/Overrides/handAnims.json` 직접 수정으로 대체. 필요하면 U5에서 에디터 창으로 |
| 전체 | 디버그 주소 옵션(`?debug` 등) | 🟡 F1 디버그 HUD | 같은 기능 일부(층 이동·골드·튜토리얼·웹 세이브 가져오기) |
| 전체 | Playwright 실제 입력 테스트 | ⛔ | Unity Play Mode 테스트로 옮길 일. 지금은 `-smoke` 빌드 자동 확인(u0.8.0) |

## 4. 이번(u0.8.0)에 찾아서 채운 것
1. **클릭 대상 연결 누락**: `PlayerController.ClickResolver`가 Unity에서 비어 있어 라벨 클릭 줍기·접힌 더미·출구·보스 포탈·무너진 갱 클릭이 안 됐다 → `GameRunner.ResolveClick`·`InteractAt`(웹 clickResolver·interactAt 그대로).
2. 연속 줍기(라벨 끌기), 상황별 커서 4종, 표적 링, 출구·포탈 라벨(가까우면 강조), 사거리 링·"사거리 밖", 베이스캠프 배경.
