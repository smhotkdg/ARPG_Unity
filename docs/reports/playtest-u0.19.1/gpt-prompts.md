# GPT 이미지 프롬프트 — 플레이 점검 u0.19.1 리소스

> 목록·규격: [resources.md](resources.md) · 기존 프롬프트 기록: `ArtSource/cartoon/generation-details.json` (같은 말투·규칙을 이어 쓴다)

## 0. 쓰는 법

1. **한 번에 시트 한 장**만 요청한다. 칸 수가 틀리면 다시 생성한다(칸 수는 처리 도구가 센다).
2. 매번 **스타일 기준 그림을 첨부**한다: `ArtSource/cartoon/style/style_sheet.png`.
   - 몬스터·소품은 비슷한 결과물 한 장(예: `ArtSource/cartoon/frames/idle_se/00.png`)을 같이 붙이면 선 굵기가 잘 맞는다.
3. 프롬프트는 영어 그대로 붙인다. `[ ]` 안은 설명이니 지우지 않아도 된다.
4. 받은 PNG는 각 절 제목의 **저장 경로**에 그 이름으로 둔다. 그다음 `Tools/Art/Process Cartoon Sources`를 누른다.
5. 결과 확인 체크리스트
   - [ ] 칸 수·순서가 맞다 (왼→오, 위→아래)
   - [ ] 흑·백·회색만 쓴다 (포인트 색이 허락된 곳만 예외)
   - [ ] 칸끼리 겹치지 않고 여백이 넉넉하다
   - [ ] 글자·워터마크·칸 테두리가 없다
   - [ ] 같은 시트 안에서 크기·선 굵기가 같다
   - [ ] 몬스터는 발이 같은 기준선에 있다

### 공통 스타일 문장 (모든 프롬프트 끝에 이미 들어 있음)

```
Style: same as the attached style reference — minimalist hand-drawn ink doodle for an original 2D isometric action game. Pure white opaque fill, black slightly wobbly pen outline of medium-thin even thickness, minimal details, only a few light gray pencil hatch strokes for shading. BLACK, WHITE AND GRAY ONLY unless an accent color is explicitly allowed below. Looks drawn with a pen on paper, but NO paper backdrop. Fully transparent background, no ground, no cast shadow, no text, no labels, no numbers, no watermark, no cell borders or grid lines.
```

---

## 1. 몬스터 (R-1) — 저장: `ArtSource/cartoon/monsters/<id>.png`

모든 몬스터는 같은 틀이다: 3열×2행, 1536×1024. 윗줄은 오른쪽 아래를 보는 3/4 앞모습, 아랫줄은 오른쪽 위를 보는 3/4 뒷모습이다. 각 줄은 서기·왼발·오른발 순서다.

### 1-1. `mummy_laborer.png` — 미라 일꾼
```
Using the attached style reference sheet as STYLE reference, draw an original cartoon enemy: a skinny hunched MUMMY LABORER wrapped in loose white bandages with a few dangling bandage ends, two small dark hollow eye dots, carrying an old wooden pickaxe handle over one shoulder. Slightly clumsy, a bit sad, cute-creepy, not gory. Sprite sheet of exactly 6 frames: 3 columns x 2 rows of equal cells, canvas 1536x1024. TOP ROW = facing front-right (3/4 view, looking down-right toward the viewer): frame 1 standing, frame 2 walking with left foot forward, frame 3 walking with right foot forward. BOTTOM ROW = facing back-right (3/4 back view, looking up-right away from the viewer): same 3 poses. Identical scale and line thickness in all frames, feet on the same baseline near the bottom of each cell, generous transparent margin, no overlap between cells. Style: same as the attached style reference — minimalist hand-drawn ink doodle for an original 2D isometric action game. Pure white opaque fill, black slightly wobbly pen outline of medium-thin even thickness, minimal details, only a few light gray pencil hatch strokes for shading. BLACK, WHITE AND GRAY ONLY. Looks drawn with a pen on paper, but NO paper backdrop. Fully transparent background, no ground, no cast shadow, no text, no labels, no numbers, no watermark, no cell borders or grid lines.
```

### 1-2. `cursed_marksman.png` — 망령 사수
```
Using the attached style reference sheet as STYLE reference, draw an original cartoon enemy: a CURSED GHOST ARCHER — a hooded wraith whose lower body fades into wispy gray hatch strokes instead of legs, floating slightly above the ground, holding a crooked old short bow with an arrow nocked, two glowing-looking hollow eye dots (drawn as white dots inside a dark hood). Eerie but cute doodle, not gory. Sprite sheet of exactly 6 frames: 3 columns x 2 rows of equal cells, canvas 1536x1024. TOP ROW = facing front-right (3/4 view, looking down-right toward the viewer): frame 1 hovering idle, frame 2 drifting with the wisp tail swaying left, frame 3 drifting with the wisp tail swaying right. BOTTOM ROW = facing back-right (3/4 back view, looking up-right away from the viewer): same 3 poses. Identical scale and line thickness, the lowest point of each figure on the same baseline near the bottom of each cell, generous transparent margin, no overlap. Style: same as the attached style reference — minimalist hand-drawn ink doodle for an original 2D isometric action game. Pure white opaque fill, black slightly wobbly pen outline of medium-thin even thickness, minimal details, only a few light gray pencil hatch strokes for shading. BLACK, WHITE AND GRAY ONLY. Looks drawn with a pen on paper, but NO paper backdrop. Fully transparent background, no ground, no cast shadow, no text, no labels, no numbers, no watermark, no cell borders or grid lines.
```

### 1-3. `sand_jackal.png` — 모래 재칼
```
Using the attached style reference sheet as STYLE reference, draw an original cartoon enemy: a lean hungry DESERT JACKAL on four legs, very large pointed ears, thin tail, ribs suggested by two or three hatch lines, a few dotted sand grains trickling off its back. Mischievous and fast-looking, not gory. Sprite sheet of exactly 6 frames: 3 columns x 2 rows of equal cells, canvas 1536x1024. TOP ROW = facing front-right (3/4 view, looking down-right toward the viewer): frame 1 standing alert, frame 2 trotting with front-left and back-right legs forward, frame 3 trotting with the opposite legs forward. BOTTOM ROW = facing back-right (3/4 back view, looking up-right away from the viewer): same 3 poses. Identical scale and line thickness, paws on the same baseline near the bottom of each cell, generous transparent margin, no overlap. Style: same as the attached style reference — minimalist hand-drawn ink doodle for an original 2D isometric action game. Pure white opaque fill, black slightly wobbly pen outline of medium-thin even thickness, minimal details, only a few light gray pencil hatch strokes for shading. BLACK, WHITE AND GRAY ONLY. Looks drawn with a pen on paper, but NO paper backdrop. Fully transparent background, no ground, no cast shadow, no text, no labels, no numbers, no watermark, no cell borders or grid lines.
```

### 1-4. `scarab_swarm.png` — 스카라베 떼
```
Using the attached style reference sheet as STYLE reference, draw an original cartoon enemy: a SCARAB BEETLE SWARM — a tight cluster of 6 small round dung beetles crawling together as one blob-shaped group, shells drawn with a center line and a few gray hatch strokes, tiny legs, small speed lines. Cute-creepy, readable as one unit. Sprite sheet of exactly 6 frames: 3 columns x 2 rows of equal cells, canvas 1536x1024. TOP ROW = swarm moving toward the front-right (down-right toward the viewer): frame 1 resting cluster, frame 2 crawling with beetles shifted slightly left, frame 3 crawling with beetles shifted slightly right. BOTTOM ROW = swarm moving toward the back-right (up-right away from the viewer): same 3 poses. Identical scale and line thickness, the cluster sits on the same baseline near the bottom of each cell, generous transparent margin, no overlap. Style: same as the attached style reference — minimalist hand-drawn ink doodle for an original 2D isometric action game. Pure white opaque fill, black slightly wobbly pen outline of medium-thin even thickness, minimal details, only a few light gray pencil hatch strokes for shading. BLACK, WHITE AND GRAY ONLY. Looks drawn with a pen on paper, but NO paper backdrop. Fully transparent background, no ground, no cast shadow, no text, no labels, no numbers, no watermark, no cell borders or grid lines.
```

### 1-5. `shield_mummy.png` — 방패 미라
```
Using the attached style reference sheet as STYLE reference, draw an original cartoon enemy: a sturdy SHIELD MUMMY wrapped in bandages, holding a large tall rectangular wooden tomb-door shield in front of its body with a simple carved eye-like symbol and a few plank lines, only its bandaged head and feet visible around the shield. Stubborn and heavy-looking. Sprite sheet of exactly 6 frames: 3 columns x 2 rows of equal cells, canvas 1536x1024. TOP ROW = facing front-right (3/4 view, looking down-right toward the viewer): frame 1 standing guard, frame 2 stepping with left foot forward, frame 3 stepping with right foot forward. BOTTOM ROW = facing back-right (3/4 back view, looking up-right away from the viewer, shield seen from behind with its wooden back and strap): same 3 poses. Identical scale and line thickness, feet on the same baseline near the bottom of each cell, generous transparent margin, no overlap. Style: same as the attached style reference — minimalist hand-drawn ink doodle for an original 2D isometric action game. Pure white opaque fill, black slightly wobbly pen outline of medium-thin even thickness, minimal details, only a few light gray pencil hatch strokes for shading. BLACK, WHITE AND GRAY ONLY. Looks drawn with a pen on paper, but NO paper backdrop. Fully transparent background, no ground, no cast shadow, no text, no labels, no numbers, no watermark, no cell borders or grid lines.
```

### 1-6. `blast_scarab.png` — 자폭 스카라베 (포인트 색 1곳 허용)
```
Using the attached style reference sheet as STYLE reference, draw an original cartoon enemy: a chubby round BLAST SCARAB beetle with a short fuse sticking out of its back, a tiny bundle of two dynamite sticks strapped on with rope, worried little eye dots. The ONLY color allowed is one small flat orange spark at the very tip of the fuse; everything else black, white and gray. Sprite sheet of exactly 6 frames: 3 columns x 2 rows of equal cells, canvas 1536x1024. TOP ROW = facing front-right (3/4 view, looking down-right toward the viewer): frame 1 standing, frame 2 scuttling with legs on one side forward, frame 3 scuttling with the other legs forward. BOTTOM ROW = facing back-right (3/4 back view, looking up-right away from the viewer): same 3 poses. Identical scale and line thickness, legs on the same baseline near the bottom of each cell, generous transparent margin, no overlap. Style: same as the attached style reference — minimalist hand-drawn ink doodle for an original 2D isometric action game. Pure white opaque fill, black slightly wobbly pen outline of medium-thin even thickness, minimal details, only a few light gray pencil hatch strokes for shading. BLACK, WHITE AND GRAY ONLY except the single orange fuse spark. Looks drawn with a pen on paper, but NO paper backdrop. Fully transparent background, no ground, no cast shadow, no text, no labels, no numbers, no watermark, no cell borders or grid lines.
```

### 1-7. `tomb_robber.png` — 도굴꾼
```
Using the attached style reference sheet as STYLE reference, draw an original cartoon character: a sneaky TOMB ROBBER — small round human figure with a cloth mask over the lower face, a flat cap, a bulging loot sack over one shoulder and a short shovel, tiptoeing posture. Comedic thief, not scary. Sprite sheet of exactly 6 frames: 3 columns x 2 rows of equal cells, canvas 1536x1024. TOP ROW = facing front-right (3/4 view, looking down-right toward the viewer): frame 1 standing nervously, frame 2 running with left foot forward, frame 3 running with right foot forward. BOTTOM ROW = facing back-right (3/4 back view, looking up-right away from the viewer, loot sack clearly visible on the back): same 3 poses. Identical scale and line thickness, feet on the same baseline near the bottom of each cell, generous transparent margin, no overlap. Style: same as the attached style reference — minimalist hand-drawn ink doodle for an original 2D isometric action game. Pure white opaque fill, black slightly wobbly pen outline of medium-thin even thickness, minimal details, only a few light gray pencil hatch strokes for shading. BLACK, WHITE AND GRAY ONLY. Looks drawn with a pen on paper, but NO paper backdrop. Fully transparent background, no ground, no cast shadow, no text, no labels, no numbers, no watermark, no cell borders or grid lines.
```

### 1-8. `cursed_high_priest.png` — 저주받은 대제사장 (보스, R-2)
> 넣은 뒤 `layout.json`의 이 시트 항목에 `"scale": 1.5`를 더한다 (보스가 플레이어의 약 2배로 보이게).
```
Using the attached style reference sheet as STYLE reference, draw an original cartoon BOSS enemy: the CURSED HIGH PRIEST — a very tall, thin, imposing ancient priest in long layered robes and a wide stiff collar, a tall headdress, a long staff topped with a stylized jackal head, a few hanging talismans, a heavy cloak that flares at the bottom. Face mostly hidden in shadow (solid gray hatch) with two small white eye dots. Must read as a BOSS: a strong vertical silhouette clearly taller and wider than a normal enemy, bold shapes, a bit more detail than normal enemies but still a simple doodle. Sprite sheet of exactly 6 frames: 3 columns x 2 rows of equal cells, canvas 1536x1024, figure fills about 85% of the cell height. TOP ROW = facing front-right (3/4 view, looking down-right toward the viewer): frame 1 standing with staff planted, frame 2 gliding step with cloak swaying left, frame 3 gliding step with cloak swaying right. BOTTOM ROW = facing back-right (3/4 back view, looking up-right away from the viewer): same 3 poses. Identical scale and line thickness, robe hem on the same baseline near the bottom of each cell, generous transparent margin, no overlap. Style: same as the attached style reference — minimalist hand-drawn ink doodle for an original 2D isometric action game. Pure white opaque fill, black slightly wobbly pen outline of medium-thin even thickness, minimal details, only a few light gray pencil hatch strokes for shading. BLACK, WHITE AND GRAY ONLY. Looks drawn with a pen on paper, but NO paper backdrop. Fully transparent background, no ground, no cast shadow, no text, no labels, no numbers, no watermark, no cell borders or grid lines.
```

---

## 2. 몬스터 행동 프레임 (R-3, 코드 작업 필요) — 저장: `ArtSource/cartoon/monsters/<id>_act.png`

틀은 하나다. `{MONSTER}`에 1절의 몬스터 설명 문장(첫 문장)을 넣고, `{WINDUP}`·`{DEATH}`에 아래 표의 문구를 넣는다. 반드시 1절 결과 그림을 첨부해 **같은 몬스터**로 그리게 한다.

```
Using the attached sprite of this enemy as CHARACTER reference and the style sheet as STYLE reference, draw the SAME enemy: {MONSTER}. Action sprite sheet of exactly 8 frames: 4 columns x 2 rows of equal cells, canvas 1536x1024. TOP ROW = facing front-right (3/4 view, looking down-right toward the viewer), BOTTOM ROW = facing back-right (3/4 back view). In each row, left to right: frame 1 HIT REACTION — body knocked back and squashed, head jolted, eyes turned into small x marks, two short ink impact strokes beside it; frame 2 ATTACK WIND-UP — {WINDUP}; frame 3 DEATH start — {DEATH}; frame 4 DEATH end — collapsed flat pile on the ground with a tiny puff of gray dust. Identical scale and line thickness, feet or lowest point on the same baseline near the bottom of each cell, generous transparent margin, no overlap. Style: same as the attached style reference — minimalist hand-drawn ink doodle for an original 2D isometric action game. Pure white opaque fill, black slightly wobbly pen outline of medium-thin even thickness, minimal details, only a few light gray pencil hatch strokes for shading. BLACK, WHITE AND GRAY ONLY. No blood. Fully transparent background, no ground, no cast shadow, no text, no labels, no watermark, no cell borders or grid lines.
```

| id | {WINDUP} | {DEATH} |
|---|---|---|
| mummy_laborer | pickaxe handle raised high behind the head, body leaning back | bandages unravelling, knees buckling |
| cursed_marksman | bow fully drawn, body leaning back, hood tilted | wisp body tearing apart into hatch strokes |
| sand_jackal | crouched low on hind legs, ready to pounce, ears flat | flipped on its side, legs up |
| scarab_swarm | beetles bunched up tightly, wings half open | beetles scattering in all directions on their backs |
| shield_mummy | shield pulled back for a heavy shield bash | shield falling forward, mummy tipping over |
| blast_scarab | body glowing-looking with radiating ink lines, fuse burning short (keep the small orange spark) | body puffed up round right before bursting |
| tomb_robber | shovel swung back over the shoulder | dropping the loot sack, coins (gray) spilling |
| cursed_high_priest | staff raised overhead with both hands, cloak billowing, ink sigil lines around the staff head | kneeling, staff cracking, headdress tilting |

---

## 3. 부서지는 소품 (R-4) — 저장: `ArtSource/cartoon/props/props_b0.png`
```
Using the attached style reference sheet as STYLE reference, draw six original breakable dungeon props for an isometric ancient-tomb level, each seen from the same 3/4 isometric top-down-ish angle. Sheet of exactly 6 items: 3 columns x 2 rows of equal cells, canvas 1024x1024. TOP ROW left to right: 1 a tall clay amphora jar with a narrow neck and two small handles, simple band pattern; 2 the SAME jar broken into a low pile of curved shards; 3 a wooden expedition supply crate with plank lines and a rope handle. BOTTOM ROW left to right: 4 the SAME crate smashed into a pile of planks and splinters; 5 a small stone sarcophagus with a simple carved face on the lid; 6 the SAME sarcophagus cracked open with the lid broken in two pieces. Each object sits on the bottom center of its cell, same scale for all, generous transparent margin, no overlap. Style: same as the attached style reference — minimalist hand-drawn ink doodle for an original 2D isometric action game. Pure white opaque fill, black slightly wobbly pen outline of medium-thin even thickness, minimal details, only a few light gray pencil hatch strokes for shading. BLACK, WHITE AND GRAY ONLY. Looks drawn with a pen on paper, but NO paper backdrop. Fully transparent background, no ground, no cast shadow, no text, no labels, no numbers, no watermark, no cell borders or grid lines.
```

---

## 4. 바닥 표시·장식 (R-5)

### 4-1. `ArtSource/cartoon/tiles/marks.png`
```
Using the attached style reference sheet as STYLE reference, draw eight flat floor decals for an isometric ink-doodle dungeon, seen flat on the floor (squashed to an isometric ellipse, about 2:1 wide). Sheet of exactly 8 items: 4 columns x 2 rows of equal cells, canvas 1024x512. TOP ROW: four different thin black ink CRACKS in stone floor — a short single crack, a branching crack, a star-shaped crack, a long zigzag crack. BOTTOM ROW: four different gray INK STAINS — a round blot, a splattered blot with a few dots, a smeared drag stain, a faint ring stain; stains are light-to-mid gray, semi-dry, never black. Subtle — these are background details and must not draw attention. Each item centered in its cell, generous transparent margin, no overlap. BLACK, WHITE AND GRAY ONLY, no white fill needed for cracks. Fully transparent background, no text, no watermark, no cell borders or grid lines.
```

### 4-2. `ArtSource/cartoon/tiles/scribbles.png`
```
Using the attached style reference sheet as STYLE reference, draw four small decorative doodles for an isometric ink-doodle tomb level. Sheet of exactly 4 items: 2 columns x 2 rows of equal cells, canvas 1024x1024. TOP ROW: 1 a small clump of dry hanging VINES growing up from the floor, 2 a few twisted dead tree ROOTS poking out of the floor. BOTTOM ROW: 3 a loose spiral pen SCRIBBLE lying flat on the floor, 4 a few short hatch-line SCRIBBLES like pencil doodle marks lying flat on the floor. Each item sits on the bottom center of its cell, small and subtle, generous transparent margin, no overlap. Style: same as the attached style reference — minimalist hand-drawn ink doodle, black slightly wobbly pen lines, light gray hatching, BLACK, WHITE AND GRAY ONLY. Fully transparent background, no ground, no cast shadow, no text, no watermark, no cell borders or grid lines.
```

---

## 5. 파편 이펙트 16종 (R-6) — 저장: `ArtSource/cartoon/fx/fx_parts.png`
> 이펙트는 **흰 채움 + 검정 외곽**으로 그린다. 게임이 흰 부분을 원소 색으로 칠한다(`InkTint`).
```
Using the attached style reference sheet as STYLE reference, draw sixteen small separate particle sprites for ink-doodle game hit effects. Sheet of exactly 16 items: 4 columns x 4 rows of equal cells, canvas 1024x1024, each item centered in its cell and filling about 60% of it. Row 1 left to right: SPARK (a short 4-point star burst with two tiny side ticks), RING (a thin hand-drawn circle with an open gap), SPLAT (a round ink splat with 3 droplets), SMOKE (a soft round cloud puff). Row 2: BOLT (a short zigzag lightning bolt), CHAIN LINK (a single oval chain link), EMBER (a small teardrop flame), DROP (a single liquid droplet). Row 3: SHARD (a sharp triangular stone shard), STAR (a 5-point cartoon star), SLASH (a single curved crescent slash stroke, thick in the middle and tapering to points), SWIRL (a small spiral wind swirl). Row 4: SKULL (a tiny simple cartoon skull), LEAF (a single small leaf), SCRIBBLE (a messy tangled pen scribble ball), DOT (a single round dot). Every sprite: PURE WHITE opaque fill with a bold black wobbly pen outline, no gray, no colors at all (the game tints the white). Simple, readable at very small size. Fully transparent background, no text, no labels, no watermark, no cell borders or grid lines, no overlap.
```

---

## 6. 새 유물 무기 6종 (R-7) — 저장: `ArtSource/cartoon/weapons/weapons_relic2.png`
> 쥐는 점: 손이 쥐는 곳에 **순수 마젠타(#FF00FF) 점** 하나 (`weaponAnchors.json` cartoon.grips가 읽는다). 손잡이는 왼쪽, 끝은 오른쪽, 수평.
```
Using the attached style reference sheet as STYLE reference, create six separate magical archaeology-adventure weapon illustrations in a 3-column x 2-row grid of equal cells, canvas 1536x1024 landscape. Each weapon lies perfectly HORIZONTAL with the handle on the LEFT and the tip on the RIGHT, centered in its own cell with generous empty spacing. On each weapon put ONE small solid pure magenta (#FF00FF) round dot exactly where the hand grips the handle (for two-handed weapons, the rear hand position); this dot is a technical marker, keep it small and perfectly flat. Each weapon has only ONE small flat accent color part; everything else black, white and gray. TOP ROW left to right: 1 SHU WHIRL HARPOON — long harpoon with a spiral wind ribbon wrapped around the shaft, accent: pale cyan swirl at the tip; 2 SET STORM PICK — heavy two-handed pickaxe with a jagged storm-cloud shaped head, accent: one yellow lightning zigzag on the head; 3 LOCUST KHOPESH — sickle-shaped one-handed Egyptian sword with a row of small insect-bite notches along the back of the blade and one tiny locust perched on the guard, accent: the locust in sickly green. BOTTOM ROW left to right: 4 RA PRISM GUN — chunky old-fashioned electric arc gun with copper coils (drawn in gray) and a clear crystal set into the muzzle that splits one ray into three short rays, accent: a tiny golden sun glint inside the crystal; 5 HAIL SHOTGUN — double-barrel shotgun with a cold wet barrel, a few frost crystals and dripping drops around the muzzle, accent: icy light-blue muzzle crystals; 6 BLOOD RIVER TRIDENT — long trident fished out of a river, wavy water lines along the shaft, accent: deep red water dripping from the prongs. Exactly six items, no substitutions or extra props, no hands, no people. Style: same as the attached style reference — minimalist hand-drawn ink doodle, pure white opaque fill, black slightly wobbly pen outline of medium-thin even thickness, very few gray hatch lines. Fully transparent background, no text, no labels, no watermark, no cell borders or grid lines.
```

---

## 7. 스킬 아이콘 73종 (R-8, 코드 작업 필요) — 저장: `ArtSource/cartoon/icons/skills_a.png` ~ `skills_e.png`

틀은 하나다. `{LIST}`에 시트별 16칸 목록을 넣는다(왼→오, 위→아래). 마지막 시트 e는 9칸만 차고 나머지 7칸은 빈 칸으로 둔다.

```
Using the attached style reference sheet as STYLE reference, draw a set of square skill icons for an original ink-doodle action RPG. Sheet: 4 columns x 4 rows of equal square cells, canvas 1024x1024. Each icon is a single bold simple symbol centered in its cell, filling about 70% of it, inside a slightly wobbly hand-drawn circle outline. Icons must read clearly at 48x48 pixels: thick black outlines, white fill, at most 2-3 light gray hatch strokes. BLACK, WHITE AND GRAY ONLY (the game adds element colors). Left to right, top to bottom: {LIST}. Fully transparent background outside the circles, no text, no letters, no numbers, no watermark, no cell borders or grid lines, no overlap.
```

**skills_a** {LIST}:
```
1 alchemy: a round flask with a swirl turning into a small coin; 2 arrow: a single arrow flying right with speed lines; 3 axe: a small hand axe spinning with motion arcs; 4 banner: an expedition flag on a pole; 5 barrage: a revolver with many muzzle flash dots; 6 bash: a machete chopping down with an impact mark; 7 berserk: an angry face with a cliff edge underneath; 8 blade: a whetstone sharpening a blade with sparks; 9 blood: a drop with a curling cursed tongue; 10 bloodexp: a hunting knife with a single drop; 11 bloodreap: a sickle harvesting drops; 12 boom: a bundle of dynamite with a lit fuse; 13 brand: a branding iron with a curse sigil; 14 chain: a short heavy chain with a hook; 15 charge: a shoulder bursting forward with dash lines; 16 charge2: a small explosive charge stuck to a rock
```
**skills_b** {LIST}:
```
1 cleave: a machete cutting through bushes; 2 counter: a raised guard arm with a return arrow; 3 cry: a shouting mouth with sound waves; 4 dart: three small poison darts; 5 disengage: a figure stepping back while shooting; 6 ember: a blade with a small flame on its edge; 7 emberexp: a flame inside a tiny laurel ring; 8 execute: a heavy downward strike over a skull; 9 eye: a crosshair eye; 10 familiar: a scarab with a leash string; 11 fist: a clenched fist; 12 flamecleave: a wide arc slash made of flames; 13 flare: a flare round with a bright burst; 14 flow: a calm spiral of breath; 15 frenzy: crossed claws with drops; 16 frost: a snowflake burst
```
**skills_c** {LIST}:
```
1 frostshot: a bullet with an ice tip; 2 frostvolley: three ice pellets spreading; 3 groundslam: a fist hitting cracked ground; 4 haste: a running boot with wind lines; 5 hook: a grappling hook with rope; 6 icecrush: a falling ice block crushing ground; 7 incendiary: an oil bottle with a burning rag; 8 iron: a fist with thick skin patches; 9 ironwill: a shield with a firm brow; 10 leap: a figure jumping down with a landing ring; 11 mark: a target reticle on a skull; 12 medic: a first-aid satchel with a cross; 13 quake: a split rock with zigzag crack; 14 rage: gritted teeth with steam puffs; 15 rain: many arrows falling from above; 16 reload: a revolver cylinder rolling with an arrow loop
```
**skills_d** {LIST}:
```
1 rend: three deep claw slashes; 2 ricochet: a bullet bouncing off a wall angle; 3 rush: three overlapping dash silhouettes; 4 sandwhirl: a sand tornado; 5 scarab: a swarm of three scarabs; 6 sentry: a hanging lantern with an eye; 7 shield: a small buckler pushing forward; 8 shock: falling rocks with a shock ring; 9 smash: a pickaxe smashing down; 10 storm: a dark cloud with lightning; 11 sun: a sun disc with rays; 12 sunstrike: a sun-blade striking downward; 13 sweep: a long lever swinging in a wide arc; 14 taunt: a waving torch; 15 thrust: a harpoon thrusting forward; 16 tide: a wave curling with a small spark
```
**skills_e** {LIST} (9칸 + 빈 칸 7):
```
1 tonic: a small bottle with a lightning label; 2 trap: an open bear trap; 3 tremor: a stomping boot with ground ripples; 4 trigger: a trigger finger with a small chain spark; 5 venom: a dripping fang; 6 venomexp: a perfume bottle with a skull; 7 venomslash: a blade dripping poison; 8 venomspear: a harpoon with a dripping tip; 9 whirl: a spinning blade whirlwind; cells 10 to 16: leave completely EMPTY and transparent
```
> 키 이름: 시트 순서대로 `skill_<icon>`. 처리 도구에 넣으려면 `layout.json`에 시트 5개 항목(분류 `icons`, 4×4, names = 위 순서)을 추가한다.

---

## 8. HUD·화면 그림 (R-9 ~ R-15, R-15는 선택)

### 8-1. 잉크 무기 궤적 (R-9) — `ArtSource/cartoon/fx/trail.png`
```
Using the attached style reference sheet as STYLE reference, draw four horizontal ink brush strokes used as weapon swing trails, stacked in 4 rows, canvas 1024x512, each stroke spanning almost the full width and centered in its row. Row 1 THIN: a fast thin dry-brush stroke, starting thick on the left and tapering to a sharp point on the right, a few broken bristle gaps. Row 2 THICK: a wider confident brush stroke with dry-brush streaks at the tail. Row 3 HEAVY: a very thick heavy stroke with rough splattered edges and two flying ink droplets at the end. Row 4 THRUST: a straight narrow stroke with speed lines, sharp tip on the right. Pure black ink on transparent background, no gray, no color, no paper. No text, no watermark, no borders.
```

### 8-2. 잉크 구슬 (R-10) — `ArtSource/cartoon/ui/orbs.png`
```
Using the attached style reference sheet as STYLE reference, draw four separate UI pieces for a health/mana orb in an ink-doodle game, 4 columns x 1 row of equal square cells, canvas 1024x256 (each cell 256x256). 1 ORB FRAME: a round glass flask seen from the front, thick wobbly black pen outline, a short neck with a cork at the top, two small hatch highlights on the glass, the inside left COMPLETELY TRANSPARENT. 2 FILL MASK: a solid pure white circle exactly matching the inside of the flask. 3 LIQUID WAVE: a horizontal wavy liquid surface line, white fill below the wave with a black wobbly top edge, as wide as the flask. 4 GLASS HATCH: only a few light gray diagonal hatch strokes and one curved highlight to be laid over the liquid. BLACK, WHITE AND GRAY ONLY (the game colors the liquid red or blue). Fully transparent background, no text, no watermark, no borders.
```

### 8-3. 종이 테 (R-11) — `ArtSource/cartoon/ui/frames.png`
```
Draw four torn-paper UI frames for an ink-doodle game, 2 columns x 2 rows of equal cells, canvas 1024x1024. 1 MINIMAP FRAME: a square sheet of off-white paper (#F4F1EA) with gently torn edges, a black wobbly pen border drawn slightly inside the edge, and a tiny compass doodle in one corner; the center area is flat paper with no texture so it can be 9-sliced. 2 WIDE PANEL: a wide horizontal torn paper strip with a wobbly pen border. 3 TALL PANEL: a tall vertical torn paper sheet with a wobbly pen border. 4 TAG: a small paper luggage tag with a punched hole and a string. Paper color #F4F1EA only, black ink lines, light gray shading only at torn edges. Fully transparent background around the paper, no text, no watermark.
```

### 8-4. 도장·배너 (R-12) — `ArtSource/cartoon/ui/stamps.png`
> 글자는 게임이 TMP로 얹는다. 그림에는 글자를 넣지 않는다.
```
Using the attached style reference sheet as STYLE reference, draw six UI stamp and banner graphics for an ink-doodle game, 3 columns x 2 rows of equal cells, canvas 1536x1024. TOP ROW: 1 DEATH STAMP — a big rough rubber-stamp rectangle with a double border, cracked and slightly rotated, with a small skull doodle in the left part and an EMPTY area for a word; 2 RECORD STAMP — a round rubber stamp with a star in the center and an empty ring band for words; 3 CLEARED STAMP — a rough check-mark stamp in a circle. BOTTOM ROW: 4 BOSS BANNER — a long horizontal brush-stroke ribbon with torn ends, a small horned skull at the center top, EMPTY center for a name; 5 SMALL COMBO TAG — a short paper tag with two tiny lightning ticks, EMPTY center; 6 NEW BADGE — a small starburst badge. Stamps are deep red ink (#B3221A) with uneven rubber-stamp texture; banners and tags are black ink on white. NO letters, NO words, NO numbers anywhere. Fully transparent background, no watermark, no cell borders.
```

### 8-5. 벽 블록 (R-13, 선택) — `ArtSource/cartoon/tiles/walls.png`
> 지금 코드 벽은 u0.19.0에서 맞춘 것이다. 그림으로 바꾸면 `VisualRuleTests`·전후 캡처로 꼭 비교한다.
```
Using the attached style reference sheet as STYLE reference, draw four variants of one LOW isometric stone wall block for an ink-doodle dungeon, 4 columns x 1 row, canvas 1024x384, each block centered at the bottom of its cell. The block is a short isometric cube segment (top face diamond 2:1, two visible side faces), about as tall as half its width. Off-white top face, side faces with a few light gray hatch lines, wobbly black pen outlines, subtle brick seams. Variants: 1 plain, 2 one cracked brick, 3 a small chip missing from the top edge, 4 a few vine strokes on one side. Must stay quiet and low-contrast so characters stand out. BLACK, WHITE AND GRAY ONLY. Fully transparent background, no ground, no shadow, no text, no watermark.
```

### 8-5b. 벽 블록 다시 (2026-12-16 — 첫 결과는 블록마다 테가 있어 끔)
> 이어 붙였을 때 하나의 낮은 벽으로 보여야 한다. 좌우 끝에 세로 테를 그리지 않는다.
```
Using the attached style reference sheet as STYLE reference, draw four variants of one LOW isometric stone wall SEGMENT for an ink-doodle dungeon, 4 columns x 1 row, canvas 1024x384, each segment centered at the bottom of its cell. Each segment is a short isometric slab whose top face is a 2:1 diamond and whose height is about one third of its width. The segments will be placed edge to edge in a continuous wall, so: draw a bold black pen outline ONLY around the top diamond face and along the bottom ground line; do NOT draw vertical outlines on the left or right ends; the side faces have only one or two thin light-gray (#B9B4AA) horizontal mortar strokes and a little sparse hatching, no brick grid. Top face plain off-white (#F4F1EA). Variant 1 plain, 2 with one small crack on the top edge, 3 with a chipped corner, 4 with a tiny vine. Very quiet and low contrast compared to characters. Fully transparent background, no text, no watermark, no borders.
```

### 8-6. 종이 바닥 (R-15, 선택) — `ArtSource/cartoon/tiles/paper_b0.png`
```
Create a 512x512 SEAMLESS TILEABLE texture of plain off-white drawing paper (#F4F1EA) with very subtle fiber grain and faint uneven tone, no folds, no stains, no lines, no text. Must tile perfectly on all four edges with no visible seams. Extremely low contrast so it never distracts.
```

---

## 9. 소리 (GPT가 아닌 소리 생성 도구용)

GPT(이미지)는 wav를 만들지 못한다. ElevenLabs Sound Effects, Stable Audio 같은 소리 생성 도구나, 라이선스를 확인한 녹음 소리 모음을 쓴다. 아래는 그런 도구에 넣을 영어 설명이다.

받은 소리는 다음처럼 맞춘다.
- 형식: mono 44.1kHz 16-bit wav
- 앞 무음: 5ms 이하
- 크기: -1 dBFS로 맞춤
- 파일 이름: `Generated/Audio`와 같게

| 파일 | 길이 | 프롬프트 |
|---|---|---|
| `hit_blade` | 0.15s | `short sharp machete blade hitting dry cloth-wrapped body, crisp transient, small fabric tear tail, game hit sound, no reverb` |
| `hit_heavy` | 0.25s | `heavy pickaxe impact on body, deep thud with crunchy low end, short punchy, game melee hit, no reverb` |
| `hit_pierce` | 0.15s | `fast harpoon stab into body, tight wet-less pierce thunk, short, game hit sound` |
| `hit_bullet` | 0.12s | `old revolver bullet impact on body, quick dull thwack, short` |
| `hit_light` | 0.1s | `light quick punch hit, small snappy thump, cartoon game` |
| `crit` | 0.4s | `critical hit, sharp metallic clang layered with heavy thud and short bright ring tail, satisfying, game` |
| `mat_bandage` | 0.2s | `dry old linen bandage tearing quickly, dusty` |
| `mat_cloth` | 0.15s | `thick cloth hit, soft muffled puff` |
| `mat_flesh` | 0.15s | `dull muffled body hit, cartoon, not gory` |
| `mat_shell` | 0.15s | `beetle shell cracking, crisp crunchy click` |
| `mat_stone` | 0.2s | `blade hitting stone, short sharp chink with tiny grit` |
| `mat_sand` | 0.25s | `swipe into a sand pile, short granular hiss` |
| `swing_blade` | 0.2s | `fast blade swoosh through air, thin and quick` |
| `swing_heavy` | 0.35s | `heavy tool swung through air, low slow whoosh` |
| `swing_thrust` | 0.15s | `quick spear thrust whoosh, short airy stab` |
| `kill` | 0.3s | `enemy defeated, short crumbling dry collapse with a dust puff, cartoon` |
| `overkill` | 0.5s | `exaggerated cartoon knockout, big thud plus flying whoosh` |
| `stagger_break` | 0.6s | `armor guard breaking, glassy crack followed by heavy drop, game` |
| `playerHurt` | 0.25s | `small cartoon character grunt with soft impact, not voice words` |
| `levelUp` | 1.0s | `pen scribble followed by a warm short chime, paper and ink themed level up` |
| `ui_hover` (새) | 0.05s | `tiny paper rustle tick, very soft UI hover` |
| `paper_rustle` (새) | 0.3s | `sheet of paper being slid and lifted, soft UI open sound` |
| `stamp` (새) | 0.25s | `rubber stamp pressed firmly on paper on a wooden desk, solid thunk` |
