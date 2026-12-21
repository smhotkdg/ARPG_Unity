# 다크 그런지 UI 리소스 GPT 프롬프트 (u0.19.2)

방향: 월드(흑백 잉크 카툰)는 그대로, **UI만** 어두운 돌·녹슨 쇠·낡은 가죽·탁한 금 장식. 장르 공통 분위기(어두운 판타지 ARPG)를 쓰되 특정 게임의 UI 그림·문양·배치를 따라 그리지 않는다. 프롬프트에 게임 이름을 넣지 않는다.

받은 그림은 `ArtSource/cartoon/ui/<파일명>.png`에 넣고 `Tools/Art/Process Cartoon Sources`만 돌리면 된다. layout.json 항목과 코드 연결(`ArtLib.UiKey`: `ui_*` → `ui_dark_*`)은 이미 되어 있다. 그림이 없으면 지금의 코드 모양(어두운 상자 + 청동 테)을 쓴다.

공통 문장 (모든 프롬프트 끝에 붙인다):
```
Dark grunge fantasy game UI asset. Materials: dark weathered stone and blackened iron (#14110E to #2A241C), worn bronze trim (#4B3E2B to #8C7448) with subtle scratches, faint grime and soot texture. Muted, desaturated, low contrast inside, clear readable silhouette. Flat orthographic front view, no perspective, no glow, no lens effects, no drop shadow outside the shape. Fully transparent background outside the shapes. No text, no letters, no numbers, no logos, no watermark. Each item centered in its own grid cell with at least 12px empty margin. All ornament within 28px of the outer edge so the middle can stretch cleanly as a nine-slice; the middle area must be plain and evenly textured.
```

| 파일 | 칸 | 키 (순서대로) | 쓰는 곳 | 우선 |
|---|---|---|---|---|
| `ui/dark_panels.png` | 2×1, 칸 512×512 | `ui_dark_panel_outer` · `ui_dark_tooltip_card` | 모든 큰 판넬 8개 · 툴팁·튜토리얼 카드 | 높음 |
| `ui/dark_labels.png` | 4×2, 칸 256×96 | normal · magic · rare · unique · tablet · pile | 바닥 아이템 라벨 | 높음 |
| `ui/dark_buttons.png` | 4×1, 칸 256×96 | normal · hover · pressed · disabled | 모든 버튼 | 중간 |
| `ui/dark_frames.png` | 2×2, 칸 512×512 | minimap 테 · 구역 배너 뒤 · 보스 배너 · 조합 꼬리표 | 미니맵·배너 | 중간 |
| `ui/dark_card_heads.png` | 3×1, 칸 256×160 | new · upgrade · transform | 레벨업 카드 아이콘 뒤 | 낮음 |

## 1. 판넬 → `ui/dark_panels.png`
```
A sprite sheet, 2 columns x 1 row, canvas 1024x512, each cell 512x512. (1) A large inventory window panel: a square slab of dark weathered stone with a thick blackened iron frame, worn bronze corner caps with small rivets in each of the four corners, thin bronze inner line 10px inside the frame. (2) A tooltip card: a slightly smaller, thinner frame, dark stone, thin bronze edge with small angular corner brackets, slightly lighter top area is NOT drawn (plain even middle).
```

## 2. 바닥 라벨 → `ui/dark_labels.png`
```
A sprite sheet, 4 columns x 2 rows, canvas 1024x192, each cell 256x96 containing one horizontal name plate that will be stretched horizontally (nine-slice). All plates: near-black semi-opaque fill (#0E0C0A), flat straight long edges, decoration only on the short ends. Row 1: (1) plain thin dark bronze border, (2) thin cold blue (#4A6FD0) border, (3) double border in muted gold (#B8962E) with tiny diamond notches at both ends, (4) border in burnt orange (#C8853C) with small angular end caps. Row 2: (5) border in rusty orange (#D07020) with a tiny engraved rune tick at each end, (6) plain bronze border with a small downward pointing notch at the bottom center, (7) empty cell, (8) empty cell.
```

## 3. 버튼 → `ui/dark_buttons.png`
```
A sprite sheet, 4 columns x 1 row, canvas 1024x96, each cell 256x96, one rectangular button per cell for nine-slice stretching, slightly chamfered corners. (1) normal: dark iron plate with thin bronze edge, (2) hover: same plate with brighter muted gold edge and a faint warm inner rim, (3) pressed: plate looks pushed in, darker inner area, edge thicker at the top, (4) disabled: flat dark gray plate, dull gray edge, no shine.
```

## 4. 테·배너 → `ui/dark_frames.png`
```
A sprite sheet, 2 columns x 2 rows, canvas 1024x1024, each cell 512x512. (1) A square minimap frame: blackened iron ring-square frame with bronze corner caps, the inside fully transparent (empty window). (2) A wide horizontal banner backdrop for an area title: a long strip of dark torn leather/cloth with frayed left and right ends, about 480x120, plain middle. (3) A boss area banner: the same strip but with jagged iron spikes on the top edge and a darker red-brown tint (#3A1A14). (4) A small horizontal tag for a combo name: short dark iron plate with a small lightning-like engraved notch on the left end, about 300x90.
```

## 5. 레벨업 카드 머리 → `ui/dark_card_heads.png`
```
A sprite sheet, 3 columns x 1 row, canvas 768x160, each cell 256x160, engraved emblems with an empty round center for a skill icon (about 90px empty circle): (1) a starburst of bronze rays around a ring, (2) an upward chevron crest of iron with bronze edge, (3) a diamond-shaped crest split into two halves. Worn metal, muted colors.
```

## 이미 받은 종이 그림

종이 그림(`ui_label_*`·`ui_panel_*`·`ui_button_*`·`ui_tooltip_*`·`ui_frame_*`·`ui_card_head_*`)은 지우지 않는다. `InkStyle.UiDark = false` + `Tools/UI/Apply Paper Look`(또는 `Backups/ui-paper-u0.19.2`)이면 그대로 다시 쓰인다. 바닥 줍기 그림(`ui_pickup_*`)과 빈 장비 칸 실루엣(`ui_slot_*`)은 다크에서도 그대로 쓴다.

## 6. 캠프 배경 → `ui/dark_town_bg.png` (새 메인화면, 우선 높음)

메인화면이 캠프 장면이 됐다(가운데 캐릭터, 둘레에 시설 표지 10개, 아래 출발 버튼). 지금은 코드 그라데이션(`ArtLib.CampBackdrop`)이다. 그림을 넣으면 `ui_town_bg`(다크 = `ui_dark_town_bg`)로 바로 바뀐다 — layout.json 항목은 아래 한 줄을 넣으면 된다.

```
{"file":"ui/dark_town_bg","category":"ui","fit":"box","cols":1,"rows":1,"grid":true,"keepBackground":true,"target":[1920,1080],"names":["ui_dark_town_bg"]}
```

```
A wide 1920x1080 background illustration for a game hub screen: a night-time expedition base camp at the mouth of a ruined underground dig site. Dark, muted, painterly grunge. A small campfire glow in the lower center (where a character will stand, keep the center area 500x500 relatively empty and darker ground), canvas tents, crates, a broken stone archway leading down into darkness at the top center, scaffolding and rope ladders, a workbench with tools on the left, a merchant cart on the right, scattered ancient carved stones. Colors: near-black browns and grays (#0E0C0A to #2A241C), warm orange firelight only near the center, faint cold blue moonlight on the edges. Heavy vignette at the edges so UI icons placed in a ring around the center stay readable. No characters, no text, no logos, no watermark. Opaque image, no transparency.
```

시설 표지는 지금 레벨업 카드 머리(`ui_dark_card_head_upgrade`) + 기호 글자다. 시설마다 그림을 원하면 다음 단계로 `ui/dark_camp_spots.png`(5×2, 칸 256×256: 창고·석판 보관함·정비 작업대·보급관·개인 수집가·후원 재단·시설·암시장·감정사·박물관 — 둥근 메달 안의 물건 그림)를 만들면 된다.
