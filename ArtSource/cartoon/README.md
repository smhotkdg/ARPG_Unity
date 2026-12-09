# 카툰(흑백 잉크 낙서풍) 원본 시트

- GPT로 만든 시트를 여기에 넣는다 (`player/body_se.png`, `weapons/weapons_base.png` …). 파일 이름과 칸 규칙은 `layout.json`.
- 넣은 뒤 Unity 메뉴 **Tools/Art/Process Cartoon Sources** 한 번 → `Assets/_Project/Art/Cartoon/<분류>/<키>.png` + 상태 표 `docs/art/cartoon-status.md`.
- 칸 수가 표와 다르면(총이 빠진 시트 등) 불투명 덩어리로 자동 감지하고, 빠진 키는 상태 표에 "없음(빠짐)"으로 적는다. 빠진 키는 게임이 기존 그림을 부드럽게 키워 잉크로 대신 쓴다.
- 바탕이 흰 종이(투명 아님)여도 된다: 테두리 색과 비슷한 바탕을 지운다(`bgTolerance`).
- 그림 규칙: 흑·백·회색 + 검은 펜 외곽선. 색은 유물의 포인트 한 곳만. 무기는 손잡이 왼쪽, 끝 오른쪽(수평).
