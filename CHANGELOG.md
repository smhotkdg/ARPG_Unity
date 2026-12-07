# 변경 이력 (CHANGELOG)

Unity 전환 저장소의 버전별 변경 내역입니다. 버전은 `u0.x.y`(Unity 전환 단계)를 씁니다.
각 버전에는 **요청 배경**, **바뀐 것**, **구현 메모**(판단한 것), **검증**을 적습니다. 규칙은 [AGENTS.md](AGENTS.md).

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
