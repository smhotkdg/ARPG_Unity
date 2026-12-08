# 최종 보고 — Unity 전환 U2~U4 (u0.3.0 → u0.9.0)

> 2026-12-07 · 웹 기준 v0.19.1 · 마지막 커밋 `u0.9.0: U4b TS 이식 버그 수정`

## 1. 사용자가 할 일 (먼저 읽기)

**가장 중요한 사실**: 이번 작업(u0.3.0~u0.9.0)은 모두 **컴파일까지만 확인**했다.

이유는 두 가지다.
- Unity 에디터에 MCP가 붙지 않았다(blocked #1).
- AhnLab V3가 새로 컴파일한 DLL 실행을 막아 테스트·봇·헤드리스 확인을 돌리지 못했다(blocked #3). 보안 프로그램은 우회하지 않았다.

컴파일 검사는 Unity가 쓰는 DLL에 대고 내장 csc로 했다(`tools/simcheck/build*.sh`). 그래서 에디터에서도 컴파일될 가능성이 높지만, **실행 동작은 사람이 확인해야 한다.**

### 1-1. 에디터에서 (순서대로)
1. **에디터 창을 눌러 스크립트를 다시 불러온다.**
   - `Scripts/Sim`·`Art`·`Runtime` 아래 파일에 아직 `.meta`가 없다. 에디터가 u0.3.0 이후 한 번도 다시 불러오지 않았다는 뜻이다.
   - 불러오면 `.meta`가 생긴다. 생긴 `.meta`와 `Assets/_Project/Resources/UiAssets.asset`을 커밋한다.
2. **Console에 컴파일 오류가 0인지 본다.** 오류가 있으면 그 줄만 고치면 된다. 오류 내용을 붙여 주면 이어서 고친다.
3. **Window › General › Test Runner › EditMode › Run All**
   - 기대 결과: 골든 2,409건(`Golden.stats.labels[Unity기준]` 포함), 이식 테스트, Sim 테스트, `UnityBasisTests` 7개가 모두 통과.
   - 마지막으로 실제 통과를 확인한 것은 u0.2.0이다(2,696 통과).
4. **씬과 플레이**
   - `Assets/_Project/Scenes/Boot.unity`를 열고 Play를 누른다(없으면 메뉴 `Tools/Setup`).
   - 시작하면 베이스캠프 화면이 나온다. 출발 → 지하 1층으로 간다.
   - 조작: 좌클릭 공격·이동, 우클릭 행동, 1~4 스킬, E 상호작용, I 가방, Tab 주변, M 지도, K 도감, ESC 메뉴, F1 디버그 HUD, F11 전체 화면.
   - 꼭 볼 것:
     - 바닥 라벨을 클릭해 줍기
     - 출구 라벨 클릭
     - 커서 모양이 바뀌는지
     - 사거리 링
     - 피해 숫자
     - 레벨업 카드
     - 탈출 → 결과 → 감정 → 베이스캠프
5. **웹 세이브 가져오기 (선택)**
   - 웹 브라우저 localStorage의 `rune-arpg/save/v3` 값을 `%USERPROFILE%/AppData/LocalLow/<회사>/<제품>/import/v3.json`에 저장한다.
   - 베이스캠프에서 F1 → "웹 세이브 가져오기"를 누른다.

### 1-2. 빌드
- 메뉴 `Tools/Build/Windows (IL2CPP x64)`를 실행한다. 결과물은 `Build/Win64/ARPG.exe`이고, `Build/`는 커밋하지 않는다.
- IL2CPP가 실패하면 자동으로 Mono로 빌드한다(`Build/Win64-Mono/`). 이유는 `Build/build-report.txt`에 남는다.
  - IL2CPP에는 Unity Hub 모듈 "Windows Build Support (IL2CPP)"와 Visual Studio "C++를 사용한 데스크톱 개발"이 필요하다.
- 자동 확인: `Build/Win64/ARPG.exe -smoke -batchmode -nographics` → `Build/Win64/smoke.json`에 `"ok":true`가 나오고 종료 코드 0이면 된다.
- 봇 비교: `ARPG.exe -botcompare -seeds 3 -batchmode -nographics` → `bot.json`이 나온다. 웹 봇 결과와 비교한다(blocked #6에 방법).
- 실행 파일도 V3가 막으면 V3 예외에 `Build/`를 넣을지는 직접 판단해야 한다. 우회는 하지 않았다.

### 1-3. blocked.md 요약 ([docs/reports/blocked.md](blocked.md))
| # | 내용 | 풀기 |
|---|---|---|
| 1 | MCP for Unity가 에디터에 붙지 않음 (instances 0) | 에디터 MCP 창에서 HTTP 연결 다시 시작 |
| 2 | TextMeshPro 없음 → 월드 글자는 TextMesh | 패키지 추가 결정 후 `WorldText` 한 곳만 바꾸면 된다 |
| 3 | V3가 새 DLL 실행 차단 → 테스트·봇·smoke 헤드리스 실행 불가 | 에디터 Test Runner로 확인, 또는 V3 예외(사용자 판단) |
| 4 | 줌 펀치는 기록만 (Pixel Perfect와 충돌) | 필요하면 카메라 방식 결정 |
| 5 | ZzFX 노이즈 소리 51개는 비트 단위로 다름 (같은 종류 소리) | 귀로 확인 |
| 6 | 웹 봇과 ±10% 비교 못 함 | 웹 복제본에서 웹 봇 + `-botcompare` |
| 7 | 프로파일링·영상 | 에디터에서 |
| 8 | Windows 빌드 실제 실행 못 함 | 위 1-2 |
| 9 | 성능 전후 수치 없음 | Profiler `GC.Alloc`·F1 HUD |

### 1-4. 결정이 필요한 것 (u0.13.0 기준)
1. **Steam 업적 목록**: `PlatformServices.OnEvent` 자리만 있다.
2. **회사·제품 이름**(Player Settings): 세이브 폴더 `LocalLow/<회사>/<제품>/saves`가 이 이름을 따른다. Steam 출시 전에 정하고, 바꾸면 세이브 폴더도 옮겨야 한다. 빌드 스크립트는 이 이름을 건드리지 않는다.
3. **줌 펀치 기본값**: 구현은 끝났고 기본은 끔이다(확대 순간 도트 폭이 고르지 않음, u0.13.0.md §3). `FeelSettings.ZoomPunch`를 켤지 정한다.
4. **Game.unity 카메라 Pixel Perfect**: 지금 꺼져 있다(사용자 커밋 1af7a08). 일부러 끈 것인지 정한다.

정해진 것 (지난 목록): TextMeshPro 도입(u0.10.0) · ADD 블렌드(u0.13.0, 기본 켬) · 줌 펀치 방식(u0.13.0, 위 3) · 데이터 원본 = Unity(u0.12.0).

## 2. 버전별 한 줄 요약
| 버전 | 내용 | 보고서 |
|---|---|---|
| u0.3.0 | U2a 월드·이동·기본 전투·손 리그 (Sim 분리, 등각 타일맵, HandRig, 봇) | [u0.3.0.md](u0.3.0.md) |
| u0.4.0 | U2b 스킬·우클릭 6종·발굴·함정·사운드(ZzFX)·탈출 흐름 | [u0.4.0.md](u0.4.0.md) |
| u0.5.0 | U3a UI Toolkit 기반·HUD·미니맵·전투 UI(레벨업·확인창·결과) | [u0.5.0.md](u0.5.0.md) |
| u0.6.0 | U3b 가방·창고·장비·툴팁·감정·일괄 정리·아이템 아이콘 | [u0.6.0.md](u0.6.0.md) |
| u0.7.0 | U3c 베이스캠프·시설·도박·도감·설정·키 설정·튜토리얼·웹 세이브 가져오기 | [u0.7.0.md](u0.7.0.md) |
| u0.8.0 | U4a 패리티 점검, 클릭 대상·커서·표적 링·배경 보강, 풀링, Windows 빌드·smoke, Steam 스텁 | [u0.8.0.md](u0.8.0.md) |
| u0.9.0 | U4b TS 버그 5개 Unity 쪽 수정 (rng 32비트·유물 훅·범위 부호·설정 null·pull 종류) | [u0.9.0.md](u0.9.0.md) |
| u0.10.0 | UI를 uGUI(Canvas)+TextMeshPro로 전환 | [u0.10.0.md](u0.10.0.md) |
| u0.11.0 | UI 프리팹 단순화 (View·Presenter 분리, 공용 위젯, 갤러리, 검사기) | [u0.11.0.md](u0.11.0.md) |
| u0.12.0 | 월드 프리팹·튜닝 에셋·그림 교체·데이터 원본 Unity | [u0.12.0.md](u0.12.0.md) |
| u0.13.0 | 디버그 패널·콘솔, 손 리그 편집 창, ADD 블렌드·줌 펀치, PlayMode 입력 테스트, 성능, Mono 빌드·smoke | [u0.13.0.md](u0.13.0.md) |

## 3. 패리티 체크리스트 요약 ([docs/parity.md](../parity.md))
- 전체 64개 중 **같음 51 · 차이 있음 9 · 미구현 4**
- **차이 있음 9개**
  1. 줌 펀치
  2. ADD 블렌드
  3. ZzFX 노이즈
  4. 베이스캠프 배경 위치(근사)
  5. v0.14 도트 리그(손 리그로 대체)
  6. 디버그 도구(F1 HUD로 일부)
  7. 월드 글자(TextMesh)
  8. 타격감 연출(줌 펀치 빠짐)
  9. 스킬 가시성(블렌드)
- **미구현 4개**
  1. TextMeshPro
  2. 앵커 편집기
  3. 손 리그 편집기
  4. Playwright 입력 테스트(→ `-smoke`로 대체)
- 게임 규칙(Core·Sim) 31개는 전부 같다. u0.9.0의 의도적 차이 5개는 `docs/core-map.md` 끝에 있다.
- u0.8.0에서 찾은 누락: **클릭 대상 연결**(라벨·더미·출구·포탈·무너진 갱 클릭)이 빠져 있었다. 고쳤다.

## 4. 봇·성능
### 봇 (무기 × 층, 웹 대비 ±10% 목표) — **측정 전**
| 무기 | 1층 | 2층 | 3층 |
|---|---|---|---|
| kit | 측정 전 | 측정 전 | 측정 전 |
| machete | 측정 전 | 측정 전 | 측정 전 |
| cleaver | 측정 전 | 측정 전 | 측정 전 |
| pickaxe | 측정 전 | 측정 전 | 측정 전 |
| harpoon | 측정 전 | 측정 전 | 측정 전 |
| firearm | 측정 전 | 측정 전 | 측정 전 |

참고 수치(u0.3.0, kit 1층 시드 1, 함정 없음): 레벨 8, 처치 105. 웹 v0.15는 레벨 9, 처치 114.

### 성능 — **수치 측정 전**, 바꾼 곳
| 항목 | 전 | 후 |
|---|---|---|
| 연출 스프라이트 21곳 | 매번 생성·삭제 | `FxPool` 재사용 |
| 피해 숫자·글자 | TextMesh 2개 생성·삭제 | 재사용 |
| 투사체·함정·설치물 뷰 | 매번 생성·삭제 + 매 프레임 집합 할당 | 재사용 |
| `World.Update` 몬스터 목록 | 매 프레임 `ToList` 2번 | 버퍼 재사용·조건부 |
| 라벨 서명 | 매 프레임 문자열 | 정수 해시 |

## 5. 눈에 보이는 차이 (웹과)
- 줌 펀치가 없다(흔들림·히트스톱·번쩍임은 있다).
- 가산(ADD) 블렌드 대신 알파라서 경고 장판·포탈이 겹칠 때 덜 밝다.
- 월드 글자(피해 숫자·라벨)가 TextMesh라 웹 캔버스 글자보다 거칠다. UI 글자는 Noto Sans KR·Galmuri로 웹과 비슷하다.
- 화면 배율: Pixel Perfect 960×540(보통)·640×360(크게)이다. 웹(약 853×480)보다 시야가 조금 넓다.
- 커서는 OS 커서 32px이고 그림은 같다.
- 베이스캠프 배경 소품 위치는 근사치다.
- 노이즈 계열 소리 일부는 파형이 다르다(같은 종류).

## 6. 다음 작업 후보
1. 에디터 확인 결과 반영: 컴파일·테스트·플레이에서 나온 문제 고치기. 가장 먼저 할 일이다.
2. 봇 ±10% 비교를 실제로 돌리고 차이가 큰 곳 맞추기.
3. Profiler로 전투 장면(몬스터 40+, 범위 스킬) 측정 → 다음 병목(Sim JObject 설정 조회 캐시, `MonstersInRadius` LINQ 등).
4. TextMeshPro·가산 블렌드 머티리얼 결정 후 적용.
5. Steamworks.NET 연결: `IPlatformServices` 구현, Auto-Cloud 설정, 업적 목록.
6. Play Mode 테스트(클릭 대상·커서·탈출 흐름)로 `-smoke` 보강.
7. 데이터 원본을 Unity로 옮길지 결정하고, 그에 맞춰 sync·골든 운영 바꾸기.
