# ARPG_Unity — 저주받은 원정대 (가제) Unity 판

웹 프로토타입([smhotkdg/ARPG](https://github.com/smhotkdg/ARPG), Phaser + TypeScript, v0.19.1)을 Unity로 옮기는 저장소입니다.
AI 작업자 규칙은 [AGENTS.md](AGENTS.md), 변경 내역은 [CHANGELOG.md](CHANGELOG.md).

## 두 저장소 배치

```
<상위 폴더>/
  ARPG_web/      웹 저장소 (비교 기준·데이터/그림 원본, 읽기 전용으로만 씀) — tools/paths.json 의 webRepo
  ARPG_Unity/    이 저장소 (Unity 6000.6.12f1 프로젝트가 저장소 루트)
```

웹 저장소가 없으면:

```bash
git clone https://github.com/smhotkdg/ARPG ../ARPG_web
cd ../ARPG_web && npm install
```

다른 경로에 두었다면 `tools/paths.json`의 `webRepo`만 고치면 됩니다. Unity 에디터 경로는 `tools/unity-path.json`.

## 도구

```bash
cd tools
npm install            # 처음 한 번 (tsx — 골든 내보내기용)
npm run sync           # 웹 src/data → Assets/_Project/Data, 웹 assets/sprites → Assets/_Project/Art (바뀐 파일만)
npm run golden         # 웹 core를 고정 시드로 돌려 Assets/_Project/Tests/Golden/*.json 생성
npm run unity:test     # Unity 배치 모드 EditMode 테스트 → 통과/실패 요약 (에디터가 이 프로젝트를 열고 있으면 안 됨)
```

에디터 메뉴:
- `Tools/Sync Data & Art` — `sync.mjs` 실행 후 임포트 새로고침
- `Tools/Reimport Art (pixel settings)` — `Settings/PixelArtImport.json`을 바꾼 뒤 다시 임포트
- `Tools/Setup/Project (URP 2D + Boot scene)` — URP 2D 렌더러 지정, Boot 씬 생성(이미 있으면 그대로)

## 진행 단계

| 단계 | 내용 | 상태 |
|---|---|---|
| U0 | 프로젝트 준비 (URP 2D, 동기화, 임포트 규칙, 문서) | u0.1.0 |
| U1 | 핵심 로직(core) C# 이식 + 골든 비교 | u0.2.0 |
| U2 | 월드·전투 (화면) | 예정 |
| U3 | UI | 예정 |
| U4 | 마무리 | 예정 |
