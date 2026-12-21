# UI 리소스 GPT 프롬프트 (u0.19.2)

공통: 같은 스타일 참조 시트(`ArtSource/cartoon/` 기존 시트 한 장)를 첨부한다. 받은 그림은 `ArtSource/cartoon/ui/<파일명>.png`에 넣으면 처리 규칙(layout.json)을 붙인다.

공통 문장 (모든 프롬프트 끝에 붙인다):
```
Black ink pen doodle style on off-white paper (#F4F1EA), bold wobbly black outline (#1E1B18), light diagonal hatching for shade, no gradients, no glow, no drop shadows. Fully transparent background outside the shapes. No text, no letters, no numbers, no watermark. Each item centered in its own grid cell with at least 12px empty margin. Keep all decoration within 24px of the edges so the middle can stretch (9-slice).
```

## R-U1 바닥 라벨 꼬리표 → `ui/labels.png`
```
A sprite sheet, 4 columns x 2 rows, canvas 1024x384, each cell 256x96 containing one small horizontal paper luggage tag that will be stretched horizontally as a nine-slice label for item names. Row 1: (1) plain off-white tag with thin ink border, (2) same tag with a thin cobalt blue (#2F5E9E) inner line along the border, (3) same tag with a double ink border and a tiny gold (#A87A12) diamond in each corner, (4) tag fully filled with burnt orange (#B0541E) and a thin off-white inner line. Row 2: (5) tag filled solid black ink with a thin off-white inner line, (6) plain tag with a small downward pointing notch at the bottom center (for stacked piles), (7) plain tag drawn slightly bolder with a small hand-drawn pointer tick on the left edge (hover state), (8) empty cell. The tags have flat straight long edges so they stretch cleanly; only the short ends are decorated.
```

## R-U2 툴팁 카드 → `ui/tooltip.png`
```
A sprite sheet, 2 columns x 2 rows, canvas 1024x1024, each cell 512x512. (1) A tall paper card for item tooltips: off-white paper, bold ink border with slightly torn corners, a few hatching strokes inside the bottom-right corner. (2) A horizontal header ribbon strip 480x80 drawn in plain white with ink outline, to be tinted by rarity color in game. (3) Three horizontal divider lines stacked with space between them, each about 440px long: a plain wobbly ink line, a line with a small diamond in the middle, a dotted line. (4) A small round seal 96x96 with an empty middle (for the item level badge).
```

## R-U3 판넬 종이 2단계 → `ui/panels.png`
```
A sprite sheet, 2 columns x 1 row, canvas 1024x512, each cell 512x512. (1) Outer panel: slightly darker paper (#E4DFD4) square with a bold ink border, rough torn edges and sparse hatching inside the border. (2) Inner panel: lighter paper (#F4F1EA) square with a thin ink border and no texture. Both must stretch cleanly as nine-slice: decoration only near the edges, flat plain middle.
```

## R-U4 잉크 버튼 → `ui/buttons.png`
```
A sprite sheet, 4 columns x 1 row, canvas 1024x96, each cell 256x96, one rounded rectangle button per cell for nine-slice stretching. (1) normal: off-white with bold ink border, (2) hover: same with a second offset ink outline like a quick redraw, (3) pressed: border drawn heavier and the button shifted down 3px with hatching on top edge, (4) disabled: light gray (#B9B4AA) dashed border and pale fill.
```

## R-U5 바닥 줍기 아이콘 → `ui/pickups.png`
```
A sprite sheet, 4 columns x 1 row, canvas 512x128, each cell 128x128 small objects lying on the floor seen from 3/4 isometric view. (1) a small round glass health flask with red (#B3221A) liquid, (2) three gold coins (#C9A227) small pile, (3) a medium pile of gold coins, (4) a large heap of gold coins with one coin standing on edge.
```

## R-U6 빈 장비 칸 실루엣 → `ui/slots.png`
```
A sprite sheet, 4 columns x 3 rows, canvas 512x384, each cell 128x128, simple light gray (#B9B4AA) silhouettes drawn with dashed outlines (placeholders for empty equipment slots): explorer pith helmet, machete, field jacket, gloves, belt, boots, ring, amulet charm, satchel bag, rune tablet, potion flask, empty cell.
```

## R-U7 레벨업 카드 머리 도장 → `ui/card_heads.png`
```
A sprite sheet, 3 columns x 1 row, canvas 768x160, each cell 256x160, rubber-stamp style badges with empty centers for text: (1) a burst star stamp, (2) an upward arrow ribbon stamp, (3) a diamond shaped stamp split into two halves. Ink only, slightly rough stamp texture.
```
