# AGENTS.md — AI 작업자 인수인계 문서 (ARPG_Unity)

이 저장소에서 작업하는 AI(Claude, Codex 등)와 사람이 **가장 먼저 읽는 문서**입니다.

- 버전별 변경 내역: [CHANGELOG.md](CHANGELOG.md)
- 두 저장소 배치·도구 실행법: [README.md](README.md)
- core TS ↔ C# 대응표: [docs/core-map.md](docs/core-map.md)
- 게임 기획·설계 결정의 원본: 웹 저장소의 `AGENTS.md` (§6 Decision Log), `CHANGELOG.md`

> 마지막 갱신: 2026-12-07 · 현재 버전 **u0.2.0** (웹 기준 v0.19.1)

---

## 1. 웹 저장소와의 관계

| 항목 | 값 |
|---|---|
| 이 저장소 | https://github.com/smhotkdg/ARPG_Unity (`main`), Unity 6000.6.12f1 (Unity 6), URP 2D |
| 웹 저장소 (비교 기준) | https://github.com/smhotkdg/ARPG — Phaser + TypeScript, **v0.19.1에서 동결** (버그 수정만, 새 기능 없음) |
| 웹 저장소 로컬 경로 | `tools/paths.json`의 `webRepo` (지금 `../ARPG_web`). 모든 도구가 이 값을 쓴다 |
| 데이터 원본 | 웹 저장소 `src/data/*.json` → `Assets/_Project/Data/` (동기화본) |
| 그림 원본 | 웹 저장소 `assets/sprites/**` → `Assets/_Project/Art/` (동기화본) |

- **웹 저장소에는 아무것도 쓰지 않는다.** 골든 내보내기(`tools/golden/export.ts`)도 웹 소스를 상대 경로로 import만 한다. 웹 쪽 tsconfig·설정이 필요하면 이쪽 `tools/tsconfig.json`에서 맞춘다.
- **원본은 항상 웹 저장소다.** `Assets/_Project/Data/`, `Assets/_Project/Art/`를 직접 고치지 않는다. 수치를 바꾸려면 웹 저장소에서 바꾸고 `npm run sync`. (U4 이후 Unity를 원본으로 바꿀지는 그때 결정.)
- 동기화한 웹 커밋은 `Assets/_Project/Data/SOURCE.txt`에 남는다.

## 2. 폴더 규칙

```
Assets/_Project/
  Scripts/Core/      엔진 비의존 순수 C# (asmdef Game.Core, noEngineReferences: true) ← 웹 src/core 이식
  Scripts/Runtime/   Unity 의존 게임 코드 (U2부터)
  Scripts/Editor/    에디터 도구 (Game.Editor): 동기화 메뉴, PixelArtImporter, 프로젝트 설정
  Data/              웹 src/data/*.json 동기화본 (직접 수정 금지)
  Art/               웹 assets/sprites 동기화본 (직접 수정 금지, 임포트 설정은 코드)
  Settings/          URP 에셋, PixelArtImport.json(PPU·필터 — 값은 이 파일 하나에)
  Tests/EditMode/    NUnit (asmdef Game.Core.Tests)
  Tests/Golden/      TS가 만든 기준 결과 JSON (npm run golden 으로만 갱신)
  Scenes/            Boot.unity (코드로 생성: Tools/Setup)
  Generated/         (예정) 코드가 만든 에셋은 전부 여기
tools/               sync.mjs · golden/export.ts · unity-test.mjs · paths.json · unity-path.json
docs/                core-map.md (TS ↔ C# 대응표)
```

- **Core는 UnityEngine을 참조하지 않는다** (asmdef `noEngineReferences: true`, 참조는 Newtonsoft.Json뿐). 시간·저장소·로그가 필요하면 인터페이스로 주입한다 (`JsClock`, `ISaveStore`).
- **씬·프리팹은 가능한 한 코드로 생성한다.** 자동 생성물은 `Generated/` 폴더에 둔다.
- **사용자가 에디터에서 직접 고친 파일은 `git diff`로 확인한 뒤 덮어쓰지 않는다.** 생성 코드는 "없으면 만들기"가 기본이다 (예: `CreateBootScene`은 이미 있으면 그대로 둔다).

## 3. Core 이식 원칙 (U1)

- **동작이 TS와 완전히 같아야 한다.** 리팩터링·개선은 이식이 끝난 뒤 따로. TS 쪽 버그·애매한 동작도 그대로 옮기고 CHANGELOG "발견한 것"에 적는다.
- 숫자는 `double`. JS 규칙이 다른 곳은 `Js` 헬퍼를 쓴다 (`Scripts/Core/Js.cs`):
  - `JsMath.Round`(JS `Math.round`, 반올림 .5는 +∞ 쪽) — C# `Math.Round`(은행가 반올림) 금지
  - `JsMath.Hypot`(V8 알고리즘 그대로), `JsMath.Imul`, `>>>`는 `uint` 캐스팅
  - `JsDict<V>`: JS 객체 키 순서(정수 키 먼저 오름차순, 나머지는 넣은 순서, 지우면 순서에서 빠짐). `Object.entries`·`for...in` 순서가 RNG 소비 순서를 정하므로 `Dictionary` 대신 쓴다
  - `JsSort.Sort`: 안정 정렬 (C# `List.Sort`는 불안정 — 금지)
  - `JsFmt.Num`: 숫자 → 문자열 (JS `String(n)`)
- **RNG(mulberry32)는 비트 단위로 같다.** 호출 순서를 바꾸면 골든이 깨진다.
- JSON은 Newtonsoft로 **필드 이름 그대로** 읽는다(대소문자 무시). 세이브는 형식·버전·마이그레이션을 그대로 유지해 웹 세이브를 그대로 읽는다. 저장 위치만 `ISaveStore`로 추상화.
- 이름은 C# 관례(PascalCase). 파일·클래스 대응은 `docs/core-map.md`.

## 4. 검증

```bash
cd tools && npm install          # 처음 한 번 (tsx)
npm run sync                     # 웹 → Data/Art 동기화 (에디터 메뉴 Tools/Sync Data & Art 와 같음)
npm run golden                   # 웹 core로 골든 JSON 다시 만들기 → Assets/_Project/Tests/Golden/
npm run unity:test               # 배치 모드 EditMode 테스트, 결과 요약 (에디터가 열려 있으면 에디터 Test Runner/MCP 사용)
```

- 골든 비교: C# 테스트가 같은 입력으로 다시 돌려 **완전히 같은지** 본다 (실수 1e-9 이하 허용, `uid`·시각은 비교하지 않음).
- 웹 데이터를 동기화한 뒤에는 반드시 `npm run golden`도 다시 돌린다 (골든은 데이터에 따라 바뀐다).

## 5. 토큰 절약 규칙 (Unity 작업 전반)

- `.unity`·`.prefab`·`.asset`·`.meta` YAML은 꼭 필요할 때만 읽는다. 씬·프리팹은 코드로 만든다.
- 웹 저장소는 필요한 파일만 골라 읽는다 (전체 탐색 금지).
- Unity 로그는 오류·경고 줄만 걸러 읽는다: `grep -E "error|Error|Exception|warning CS" Logs/*.log`.
- MCP 조회는 필요한 오브젝트·필드만.
- PC 자원: 무거운 명령은 하나씩. Unity 배치 모드는 `-job-worker-count 4`. 에디터가 열려 있으면 배치 모드를 띄우지 말고 MCP로.

## 6. 버전 규칙

- 버전은 `u0.x.y` (Unity 전환 단계). u0.1.0 = U0 준비, u0.2.0 = U1 core 이식, 이후 U2(월드·전투) · U3(UI) · U4(마무리).
- 커밋 메시지: `u0.x.y: 한 줄 요약` (한국어). `CHANGELOG.md` 맨 위에 항목(요청 배경 / 바뀐 것 / 구현 메모 / 검증)을 추가한다.
- 사용자는 한국어로 소통한다. 보고도 한국어로.

## 7. 설계 결정 (Unity 전환)

| 버전 | 결정 | 이유 |
|---|---|---|
| u0.1.0 | Unity 6000.6.12f1 + URP 2D, 새 저장소 루트에 프로젝트 | 사용자 결정 (지시서) |
| u0.1.0 | 웹 저장소 로컬 사본은 `../ARPG_web`(origin/main v0.19.1 깨끗한 클론) | 로컬 `../ARPG`는 커밋 안 된 작업이 있는 `wip/v0.14.0` 브랜치라 기준으로 쓸 수 없음 |
| u0.1.0 | PPU 64 (웹 타일 폭 64px = 1 유닛) | 웹 월드 좌표가 타일 단위. 캐릭터 배율·Pixel Perfect는 U2 |
| u0.1.0 | Art 슬라이스는 임포트할 때마다 아틀라스 JSON에서 다시 정함, 스프라이트 ID는 이름 해시 | 동기화본이라 손으로 고칠 일이 없고, 다시 임포트해도 참조가 끊기지 않게 |
| u0.2.0 | Core 런타임 모델은 C# 클래스, 세이브 마이그레이션·느슨한 설정(gamble 등)은 `JObject` | 마이그레이션은 형식 그대로 다뤄야 웹 세이브와 1:1 |
| u0.2.0 | 전역 상태(uid 카운터·전역 RNG·`Date.now`)는 `Items.ResetUid`·`GlobalRng`·`JsClock`으로 테스트에서 고정 | 골든 재현 |
| u0.2.0 | 유물 훅(이름·가치·드랍)은 C#에서 기본으로 켠다 (`Items.SetRelicHooks`) | TS는 relic.ts import 부작용으로 켜지고, 게임은 항상 import한다 |
| u0.2.0 | 골든 비교: 숫자 1e-9, `uid` 무시, 한쪽에만 있는 키는 다른 쪽이 빈 값일 때만 같음 | TS `undefined` 필드 생략 ↔ C# 기본값. 실제 적용은 `replace=false`·도박 결과 기본값뿐 |
| u0.2.0 | 웹 테스트 중 `src/ui`(UiStack)·`src/view/animRules` 대상 3개는 `[Ignore]` | U1 범위 밖. U2·U3에서 해당 계층과 함께 이식 |
