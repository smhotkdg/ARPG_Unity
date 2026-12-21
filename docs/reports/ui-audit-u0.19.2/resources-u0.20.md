# u0.20 화면 컨셉 통일안 + 리소스 제작 목록

배치·흐름은 `docs/design/ux-polish-u0.20.md`(걷는 베이스캠프 · 제목 화면 · 반반 창)에서 정했고 적용까지 끝났다. 이 문서는 그 위에 입힐 **보이는 모양의 규칙**과 **만들 그림 목록(GPT 프롬프트 포함)**이다.

장르 관례(어두운 ARPG: 아래 가운데 손 · 구슬 · 오른쪽 내 가방 · 왼쪽 상대 창)는 따르되 특정 게임의 그림·문양·배치를 따라 그리지 않는다. 프롬프트에 게임 이름을 넣지 않는다.

---

## 1. 큰 컨셉 — "탐사대의 스케치북과 장비 상자"

한 문장: **세계는 탐사대원이 잉크로 그린 현장 스케치, UI는 그 스케치북을 감싼 낡은 탐사 장비.**

| 층 | 재료 | 색 | 왜 |
|---|---|---|---|
| 월드 (지금 그대로) | 종이 위 흑백 잉크 | 종이 `#F4F1EA` · 잉크 `#1E1B18` | 이미 마음에 든다고 하신 부분. 건드리지 않는다 |
| UI 틀 (판넬·버튼·HUD) | 검게 그은 쇠 · 어두운 돌 · 낡은 가죽 | `#14110E`~`#2A241C`, 테 청동 `#4B3E2B`~`#8C7448` | 다크 그런지. 밝은 월드를 "액자"처럼 감싸 대비가 생긴다 |
| UI 안의 "문서" (지도·결과 보고·의뢰·도감) | 누런 양피지 + 잉크 | 양피지 `#CFC3A4`, 글자 잉크 | 월드 종이와 같은 재료 → 두 세계를 잇는 다리 |
| 강조 | 의미마다 한 색 | 생명 적 `#A8322A` · 자원 청 `#3E6FB0` · 금 `#C9A462` · 위험 주황 `#FF9A2A` · 등급 색 | 색 = 정보. 장식에 색을 쓰지 않는다 |

통일 규칙 5개 (모든 화면에 적용):
1. **재료 3개만**: 쇠·돌(틀) / 청동(테·장식) / 양피지(문서). 나무·유리·보석 장식은 쓰지 않는다.
2. **모서리 언어**: 깎은 모서리 + 네 귀퉁이 청동 캡(리벳 2개). 둥근 모서리 금지.
3. **문양 하나**: 탐사대 문장 = 곡괭이 + 열쇠가 겹친 X, 원 안에 아래를 가리키는 삼각형(▼ = "내려간다"). 제목·로고·결과 도장·로딩에만 쓴다.
4. **글꼴**: 제목·이름 = 세리프(Noto Serif KR, 넓은 자간), 본문·숫자 = 산세리프. 숫자는 늘 금색 또는 흰색.
5. **빛은 한 곳**: UI 안에서 빛나는 것은 "지금 누를 수 있는 것"과 "희귀한 것"뿐. 나머지는 무광.

---

## 2. 화면별 아이디어

### 2-1. 제목 화면 (적용됨: 마을 위에 제목 + 메뉴)
- 아이디어: **밤의 캠프 + 문장 로고**. 마을이 그대로 뒤에 보이고, 위쪽에 청동판에 새긴 듯한 로고, 아래에 쇠 버튼 3개.
- 연출: 켜면 모닥불 소리 → 로고가 잉크 번지듯 나타남(0.6초) → "아무 키나" 깜빡임.
- 필요: 로고 그림, 메뉴 버튼(기존 다크 버튼 사용), 화면 가장자리 비네트 한 장.

### 2-2. 베이스캠프 (적용됨: 걷는 마을)
- 아이디어: **모닥불을 둘러싼 원형 야영지**. 북쪽 = 갱 입구(출발), 왼쪽 = 장사(정비·보급·암상인), 오른쪽 = 연구(해독·감정·박물관), 아래 = 내 것(창고·의뢰·수집가).
- 사람은 잉크 캐릭터(월드 스타일 그대로) + 각자 **물건 하나**로 직업이 읽히게(모루·저울·주사위·돋보기·두루마리…).
- 이름표는 지금처럼 어두운 꼬리표, 마우스를 대면 설명 한 줄. 할 일이 있으면 머리 위 주황 `!`.
- 바닥은 월드 종이 타일 그대로, 모닥불 빛 원만 따뜻하게.
- 필요: NPC 9명, 창고 상자, 갱 입구, (선택) 야영 소품.

### 2-3. 시설 창 (적용됨: 왼쪽 = 시설, 오른쪽 = 창고)
- 아이디어: **상대의 작업대 / 나의 짐**. 왼쪽 창 위에 그 사람의 흉상 메달(원형 청동 테 안 잉크 초상) + 이름, 오른쪽은 늘 같은 내 창고.
- 창 머리띠(제목 줄)는 시설마다 같은 모양, 메달 안 그림만 바뀐다 → 통일감 + 누구와 이야기하는지 바로 보임.
- 필요: NPC 초상 9개(메달용), 창 머리띠 1개.

### 2-4. 전투 HUD (남은 일 — 다음 단계)
- 아이디어: **탐사대원의 허리띠**. 아래 가운데에 쇠 허리띠 하나: 왼쪽 생명 구슬(적 잉크가 출렁) · 가운데 스킬 칸 · 오른쪽 자원 구슬(청 잉크). 경험치는 허리띠 위 가는 사슬.
- 구슬 안 액체는 코드로 채우고(지금 방식), 그림은 **틀만**. 잉크 질감 한 장을 액체 위에 겹친다.
- 대상·보스 체력: 화면 위 가운데 가로 쇠막대, 보스는 양 끝에 가시 장식.
- 필요: 허리띠, 구슬 틀 2, 액체 질감, 스킬 칸, 경험치 사슬, 대상·보스 바.

### 2-5. 인벤토리·툴팁 (다크 판넬 적용됨)
- 아이디어: 툴팁 **머리띠 색 = 등급**(일반 회색 · 마법 청 · 희귀 금 · 유니크 주황 · 유물 녹슨 주황). 머리띠 아래 가는 청동 구분선, 속성 묶음 사이에도 같은 선.
- 비교 툴팁(착용 중)은 머리띠에 "장착 중" 작은 도장.
- 필요: 등급별 툴팁 머리띠 5, 구분선 1, "장착 중" 도장 1.

### 2-6. 바닥 라벨·빛기둥 (적용됨)
- 전투 중 라벨 숨김 + 등급 색 빛기둥. 그림 추가는 필요 없다(빛기둥 끝에 작은 잉크 별 하나 정도는 선택).

### 2-7. 레벨업·연쇄 카드
- 아이디어: **점술 카드처럼 세운 쇠판**. 위 머리(새 스킬/강화/변형) + 가운데 큰 아이콘 + 아래 설명. 이미 머리 그림 있음.
- 필요: 카드 몸통 1장(세로 9칸).

### 2-8. 원정 결과 (귀환/사망)
- 아이디어: **탐사 일지 한 장**. 양피지 위에 잉크 글씨로 기록(층·처치·획득), 맨 아래 큰 도장: 귀환 = 청동 문장 도장, 사망 = 붉은 잉크 X 도장.
- 이 화면은 "문서"라 양피지가 주인공 — 월드 종이와 UI를 잇는 장면.
- 필요: 양피지 한 장(9칸), 도장 2(귀환·사망).

### 2-9. 지도 (큰 지도·미니맵)
- 아이디어: **측량 지도**. 큰 지도는 양피지 위 잉크 선, 테두리는 쇠 액자. 미니맵 테는 이미 다크 그림 있음.
- 필요: 큰 지도 양피지 바탕 1, 나침반 장미 1(구석 장식).

### 2-10. 일시정지·설정·도감
- 아이디어: **가죽 장정 일지**. 왼쪽 세로 탭이 책갈피처럼 튀어나온 모양.
- 필요: 책갈피 탭(보통·선택) 2.

### 2-11. 알림·배너 (적용됨)
- 구역 배너 = 찢긴 천(다크 그림 있음). 보스 배너 = 가시 쇠. 추가 없음.

---

## 3. 리소스 제작 목록

넣는 곳: `ArtSource/cartoon/<파일>.png` → `Tools/Art/Process Cartoon Sources`.
**연결 상태** = 그림만 넣으면 바로 보이는지(✅) / 칸 이름표는 있고 코드 연결이 남았는지(🔧) / 둘 다 남았는지(📝).

| 순위 | 파일 | 칸 | 키 | 쓰는 곳 | 연결 |
|---|---|---|---|---|---|
| 1 | `town/npcs_a.png` | 3×2, 칸 512×512 | npc_quests · npc_smith · npc_vendor · npc_gamble · npc_runes · npc_appraiser | 마을 사람 | ✅ |
| 1 | `town/npcs_b.png` | 3×1, 칸 512×512 | npc_museum · npc_collector · npc_facilities | 마을 사람 | ✅ |
| 1 | `town/objects.png` | 2×1, 칸 512×512 | town_stash · town_depart | 창고 상자 · 갱 입구 | ✅ |
| 2 | `ui/title_logo.png` | 1장 1600×480 | ui_title_logo | 제목 화면 로고 | 📝 |
| 2 | `ui/dark_hud_belt.png` | 1장 2048×384 | ui_dark_hud_belt | 전투 HUD 허리띠 | 📝 |
| 2 | `ui/dark_orbs.png` | 3×1, 칸 384×384 | ui_dark_orb_frame_l · ui_dark_orb_frame_r · ui_dark_orb_liquid | 생명·자원 구슬 | 📝 |
| 2 | `ui/dark_hud_parts.png` | 4×1, 칸 256×128 | ui_dark_skill_slot · ui_dark_xp_chain · ui_dark_target_bar · ui_dark_boss_bar | 스킬 칸 · 경험치 · 대상/보스 바 | 📝 |
| 3 | `town/portraits.png` | 3×3, 칸 256×256 | portrait_quests … portrait_facilities (2-2 순서) | 시설 창 메달 | 📝 |
| 3 | `ui/dark_tooltip_heads.png` | 1×6, 칸 512×64 | ui_dark_tip_normal · _magic · _rare · _unique · _relic · ui_dark_divider | 툴팁 머리띠·구분선 | 📝 |
| 3 | `ui/parchment.png` | 2×2, 칸 512×512 | ui_parchment · ui_stamp_return · ui_stamp_death · ui_compass | 결과 일지 · 지도 | 📝 |
| 4 | `ui/dark_misc.png` | 4×1, 칸 256×128 | ui_dark_card_body · ui_dark_bookmark · ui_dark_bookmark_on · ui_stamp_equipped | 카드 · 설정 탭 · 장착 도장 | 📝 |
| 4 | `town/camp_props.png` | 3×2, 칸 512×512 | town_board · town_anvil · town_cart · town_shelf · town_tent · town_banner | 야영 소품(선택) | 📝 |

순위 1은 그림이 오는 즉시 마을이 완성된다. 순위 2는 HUD 개편과 함께 연결한다.

### 공통 문장 A — 월드 잉크 (사람·물건)
```
Black and white ink cartoon game sprite, hand-drawn with a slightly wobbly thick black outline (about 6px at 512px), white fill, light gray cross-hatching for shadows only, no color except one small accent where stated. Chunky cute proportions (head about 1/3 of body height), standing on the ground, 3/4 view facing toward the lower right. Plain pure white background, no floor, no cast shadow, no text, no logos. Each figure centered in its own grid cell with feet on the same baseline at 85% of the cell height and at least 24px margin.
```

### 공통 문장 B — 다크 UI (prompts-dark.md와 같음)
```
Dark grunge fantasy game UI asset. Materials: dark weathered stone and blackened iron (#14110E to #2A241C), worn bronze trim (#4B3E2B to #8C7448) with subtle scratches, faint grime and soot texture. Muted, desaturated, clear readable silhouette. Flat orthographic front view, no perspective, no glow, no lens effects, no drop shadow outside the shape. Fully transparent background outside the shapes. No text, no letters, no numbers, no logos, no watermark. Each item centered in its own grid cell with at least 12px empty margin.
```

### 공통 문장 C — 양피지 문서
```
Aged parchment game UI asset, warm yellowed paper (#CFC3A4) with soft stains, faint fold lines and slightly torn edges, drawn in the same black ink cartoon line style as the characters. Flat front view, transparent background outside the paper, no text, no letters, no numbers.
```

### 1. 마을 사람 → `town/npcs_a.png` (공통 A)
```
A sprite sheet, 3 columns x 2 rows, canvas 1536x1024, each cell 512x512, six different camp characters of an archaeological expedition. Accent color for all: a small dark red scarf or band (#A8322A). (1) A courier/liaison in a long coat holding a sealed letter and a satchel. (2) A stocky mechanic-smith in a leather apron holding a big hammer, small anvil at the feet. (3) A quartermaster with a cap holding a hanging balance scale, a crate beside them. (4) A shady hooded dealer with a wide grin shaking a pair of dice, a small locked box under the arm. (5) A scholar-decipherer with round glasses reading a cracked stone tablet. (6) An appraiser with a jeweler's loupe on one eye, holding up a small gem.
```

### 2. 마을 사람 → `town/npcs_b.png` (공통 A)
```
A sprite sheet, 3 columns x 1 row, canvas 1536x512, each cell 512x512, three more camp characters, same style and baseline. Accent: small dark red scarf (#A8322A). (1) A museum curator in a tidy vest carrying a small display stand with a relic on it. (2) An eccentric private collector with a feathered hat and a sack full of odd trinkets. (3) A camp overseer with a clipboard and a whistle, a small flag pole behind them.
```

### 3. 창고·갱 입구 → `town/objects.png` (공통 A, 이 칸은 정면 3/4 시점)
```
A sprite sheet, 2 columns x 1 row, canvas 1024x512, each cell 512x512. (1) A large iron-banded wooden expedition storage chest with a heavy padlock, sitting on the ground, isometric 3/4 view. (2) A mine shaft entrance: a wooden headframe arch made of thick beams with a hanging lantern and a pulley rope, dark hole going down into the ground below it, a small wooden sign post with a downward arrow shape (no letters). Isometric 3/4 view, bottom of the arch on the baseline.
```

### 4. 제목 로고 → `ui/title_logo.png` (공통 B)
```
A game title emblem, canvas 1600x480, transparent background. Center: a round bronze medallion with a crossed pickaxe and old key forming an X, and a small downward pointing triangle below them. Left and right of the medallion: long empty horizontal blackened iron plates with bronze rivets, wide enough to hold a title (leave the plates blank, NO letters). Subtle soot and scratches.
```

### 5. HUD 허리띠 → `ui/dark_hud_belt.png` (공통 B)
```
A wide bottom-of-screen action bar, canvas 2048x384, transparent background. A thick blackened iron and dark leather belt shape spanning the width, with two large empty round sockets at the far left and far right (about 340px diameter, inside fully transparent), and a straight middle section with a recessed shelf for a row of skill slots (leave the shelf empty). Bronze buckles and rivets at the joints. Top edge flat so a thin bar can sit above it.
```

### 6. 구슬 → `ui/dark_orbs.png` (공통 B, 3번 칸은 예외)
```
A sprite sheet, 3 columns x 1 row, canvas 1152x384, each cell 384x384. (1) A round orb frame for the left side: blackened iron ring with bronze claw prongs holding a glass sphere, the inside fully transparent, a small ornament pointing left. (2) The same frame mirrored for the right side. (3) A grayscale liquid texture filling the whole cell: swirling ink clouds in mid gray on white, seamless top and bottom, soft, no frame (this one is NOT transparent).
```

### 7. HUD 조각 → `ui/dark_hud_parts.png` (공통 B)
```
A sprite sheet, 4 columns x 1 row, canvas 1024x128, each cell 256x128. (1) A square skill slot: recessed dark iron socket with bronze corner caps, inside plain dark. (2) A thin horizontal chain-link bar for experience, iron links, plain middle that can stretch. (3) A horizontal enemy health bar frame: thin dark iron rail with small bronze end caps, inside transparent. (4) A boss health bar frame: thicker iron rail with jagged spikes on the top edge and a small horned ornament at each end, inside transparent.
```

### 8. 초상 메달 → `town/portraits.png` (공통 A 선 스타일 + 배경)
```
A sprite sheet, 3 columns x 3 rows, canvas 768x768, each cell 256x256. Head-and-shoulders portraits in black and white ink cartoon style matching the camp characters, each inside a plain dark circle (#1D1915), small red scarf accent visible. Order: liaison with letter, mechanic-smith, quartermaster, hooded dice dealer, decipherer with glasses, appraiser with loupe, museum curator, feathered-hat collector, overseer with whistle. Transparent outside the circle. No text.
```

### 9. 툴팁 머리띠 → `ui/dark_tooltip_heads.png` (공통 B)
```
A sprite sheet, 1 column x 6 rows, canvas 512x384, each cell 512x64, horizontal header strips for item tooltips that stretch horizontally (decoration only on the short ends). (1) gray iron, (2) cold blue tint (#3E6FB0), (3) muted gold (#B8962E) with tiny diamond end notches, (4) burnt orange (#C8853C) with angular end caps, (5) rusty orange (#D07020) with a small engraved rune tick at each end, (6) a thin bronze divider line with a tiny diamond in the center.
```

### 10. 양피지 → `ui/parchment.png` (공통 C)
```
A sprite sheet, 2 columns x 2 rows, canvas 1024x1024, each cell 512x512. (1) A rectangular parchment sheet, plain middle that can stretch (nine-slice), torn edges within 32px of the border. (2) A round bronze wax-seal style stamp with crossed pickaxe and key (return/success). (3) A red ink stamp (#A8322A) shaped as a rough brush X inside a broken circle (death). (4) An ink-drawn compass rose with eight points, no letters.
```

### 11. 기타 → `ui/dark_misc.png` (공통 B)
```
A sprite sheet, 4 columns x 1 row, canvas 1024x128, each cell 256x128. (1) A tall card body piece cropped to this cell: dark iron plate with bronze rim, plain middle for nine-slice. (2) A leather bookmark tab sticking out to the left, dark brown, bronze tip. (3) The same tab highlighted: lighter edge, warm gold tip. (4) A small rectangular bronze stamp mark with an empty middle (for an "equipped" label drawn by code).
```

### 12. 야영 소품 (선택) → `town/camp_props.png` (공통 A, 3/4 시점)
```
A sprite sheet, 3 columns x 2 rows, canvas 1536x1024, each cell 512x512, black and white ink cartoon camp props. (1) A wooden notice board with pinned papers (no readable text). (2) An anvil on a stump with tongs. (3) A small hand cart with sacks. (4) A wooden shelf holding cracked stone tablets. (5) A small canvas tent with an open flap. (6) A tall pole with a torn cloth banner showing a crossed pickaxe and key. Accent only on the banner: dark red.
```

---

## 4. 다음 순서 제안
1. 순위 1(사람·창고·갱 입구)을 먼저 받으면 넣고 Process만 돌리면 마을이 완성된다.
2. 그동안 HUD 허리띠 배치(아래 가운데 구슬 2 + 스킬 칸)를 코드 상자로 먼저 잡고, 순위 2 그림이 오면 갈아 끼운다.
3. 그다음 시설 창 메달 · 툴팁 머리띠 · 결과 일지 순서.
