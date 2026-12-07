# core 이식 대응표 (TS → C#)

웹 `src/core/*.ts`(v0.19.1, `604f0cb`)와 `src/view/handAnims.ts`의 순수 부분을 `Assets/_Project/Scripts/Core/`(asmdef `Game.Core`, 엔진 참조 없음)로 옮긴 대응표다.
TS를 고치면 같은 이름의 C#을 찾아 고치고, `npm run golden`으로 골든을 다시 뽑아 비교한다.

## 이름 규칙

- 함수·필드는 PascalCase: `computeStats` → `ComputeStats`, `it.baseId` → `it.BaseId`.
- 상수(대문자)는 그대로: `BASES`, `RUNES`, `DIG`, `HAND`.
- TS 모듈 하나 = C# 정적 클래스 하나(아래 표). 타입(인터페이스)은 같은 파일의 `class`로.
- 숫자는 전부 `double`(JS number). 정수가 확실한 인덱스·개수만 `int`.
- 선택적 필드(`x?: T`)는 `T?`(값 타입) 또는 null 참조. JSON 직렬화 시 null은 쓰지 않는다(JS의 undefined와 같게).
- `Record<string, T>` → `JsDict<T>`(넣은 순서 유지 + JS 객체 키 순서 규칙). `Get(k, 기본값)`은 `x[k] ?? 기본값`.

## 모듈 → 클래스

| TS | C# 파일 | 클래스 |
|---|---|---|
| core/rng.ts | Rng.cs | `Rng`, `GlobalRng` (모듈 전역 `rng`) |
| core/types.ts | Types.cs | `Item`·`EquipItem`·`RuneItem`·`ConsumableItem`·`Equipment`…, `Slots`(`SLOTS`, `equipSlotFor`) |
| core/data.ts | Data.cs | `GameData`(상수·`getXxx`), `Db`(JSON 읽기, `Db.Raw(name)`), `Json`(Newtonsoft 설정) |
| core/iso.ts | Iso.cs | `Iso`, `Vec` |
| core/items.ts | Items.cs | `Items` |
| core/stats.ts | Stats.cs | `StatCalc`(이름 충돌 회피), `PLAYER_BASE` |
| core/skills.ts | Skills.cs | `Skills`, `CardStacks` |
| core/progression.ts | Progression.cs | `Progression`, `BuildState`, `Choice` |
| core/weapons.ts | Weapons.cs | `Weapons` |
| core/itemSkills.ts | ItemSkills.cs | `ItemSkills` |
| core/runewords.ts | Runewords.cs | `Runewords` |
| core/inventory.ts | Inventory.cs | `Inventory` |
| core/save.ts | Save.cs | `Save`, `Profile`, `ISaveStore`·`MemorySaveStore` |
| core/extraction.ts | Extraction.cs | `Extraction`, `RunHaul`, `Settlement` |
| core/blacksmith.ts | Blacksmith.cs | `Blacksmith` |
| core/salvage.ts | Salvage.cs | `Salvage` |
| core/gamble.ts | Gamble.cs | `Gamble` |
| core/hideout.ts | Hideout.cs | `Hideout` |
| core/relic.ts | Relic.cs | `Relic` |
| core/resonance.ts | Resonance.cs | `Resonance` |
| core/mapgen.ts | MapGen.cs | `MapGen`, `GameMap` |
| core/pathfinding.ts | Pathfinding.cs | `Pathfinding` |
| core/collision.ts | Pathfinding.cs | `Collision` |
| core/combat.ts | Combat.cs | `Combat` |
| core/breakables.ts | Breakables.cs | `Breakables` |
| core/traps.ts | Traps.cs | `Traps` |
| core/dig.ts | Dig.cs | `Dig` |
| core/rightClick.ts | RightClick.cs | `RightClick` |
| core/controls.ts | Controls.cs | `Controls` |
| core/keybinds.ts | Keybinds.cs | `Keybinds` |
| core/facing.ts | Facing.cs | `Facing` |
| core/portals.ts | Portals.cs | `Portals` |
| core/labelLayout.ts | LabelLayout.cs | `LabelLayout` |
| core/socketLayout.ts | SocketLayout.cs | `SocketLayout` |
| core/idmap.ts | IdMap.cs | `IdMap` |
| view/handAnims.ts (순수 부분) | HandAnims.cs | `HandAnims`, `Pose`, `AnimDef` |
| (JS 흉내) | Js.cs | `JsMath`(`Math.round`·int32 연산·`imul`), `JsSort`(안정 정렬), `JsFmt`(`toFixed` 등), `JsClock`(`Date.now`), `JsList`(`arr[i]` 범위 밖 = undefined) |

## 이름이 바뀐 것

| TS | C# | 이유 |
|---|---|---|
| `gamble()` | `Gamble.DoGamble()` | 클래스 이름과 충돌 |
| `salvage()` | `Salvage.DoSalvage()` | 클래스 이름과 충돌 |
| `needleZone()` | `Dig.NeedleZoneFor()` | 반환 타입 `NeedleZone`과 충돌 |
| `trapCounts()` | `Traps.TrapCountsFor()` | 반환 타입 `TrapCounts`와 충돌 |
| `relicProps()` | `Relic.RelicPropsOf()` | 반환 타입 `RelicProps`와 충돌 |
| `equipSpecials()` | `ItemSkills.GetEquipSpecials()` | 반환 타입 `EquipSpecials`와 충돌 |
| `milestoneBonuses()` | `Resonance.GetMilestoneBonuses()` | 반환 타입 `MilestoneBonuses`와 충돌 |
| `inv.items()` | `inv.AllItems()` | `Items` 클래스와 충돌 |
| `gridToData` / `gridFromData` | `Inventory.ToData` / `Inventory.FromData` | 클래스 안으로 |
| `setRelicDropHook` 등(relic.ts import 부작용) | `Items.SetRelicHooks(bool)` | 아래 "유물 훅" |
| `PLAYER_BASE.unarmed.min/max` | `PLAYER_BASE.unarmedMin/Max` | 중첩 객체를 평탄화 |
| `computeStats` 등 stats.ts 전부 | `StatCalc.*` | `Stats` 타입과 충돌 |
| `gripClass(weaponLike)` | `HandAnims.GripClass(hasWeapon, twoHanded, attackAnim)` | 객체 대신 필요한 값만 |
| `rotPoint(size, cell, D, frame, q)` | `HandAnims.RotPoint(w, h, cell, D, frame, q)` | 튜플 대신 두 값 |
| `digNoiseTargets(ms, at)` | `Dig.DigNoiseTargets(ms, at, 선택자)` | 몬스터 타입이 view에 있어 선택자로 받음 |
| `synthesize(p, id, { chance })` | `Save.Synthesize(p, id, Rng)` | 확률 원천을 `Rng`로 |

## 유물 훅

TS는 `relic.ts`를 import하는 순간 items.ts의 훅(이름·가치·드랍)이 켜진다. 게임은 항상 import하므로 **C#은 기본으로 켠다**. 테스트에서 끄려면 `Items.SetRelicHooks(false)`.

## 전역 상태

- `GlobalRng.Instance`: TS 모듈 전역 `rng`. 세이브 마이그레이션과 `socketRune`·`synthesize` 기본값에만 쓰인다. 다시 시드하려면 `GlobalRng.Instance = new Rng(seed)`.
- `Items.ResetUid()`: uid 카운터.
- `JsClock.Now`: `Date.now()`. 골든 비교 때는 `() => 1.7e12`로 고정.

## 골든 비교

- 내보내기: `tools/golden/export.ts`(`npm run golden`, tsx로 웹 코드를 직접 import) → `Assets/_Project/Tests/Golden/<module>.json` + `index.json`(원본 커밋).
- 비교: `Tests/EditMode/Golden/GoldenTests.cs`가 같은 시나리오를 C#으로 돌려 JSON끼리 비교. 숫자는 절대 1e-9(또는 상대 1e-12) 안이면 같음. `uid` 키는 무시.
- 한쪽에만 있는 키는 다른 쪽이 "빈 값"(null·false·0·""·[]·{})일 때만 같다고 본다(TS는 `undefined` 필드를 빼고 C#은 기본값을 쓰는 경우). 실제로 이 규칙이 쓰인 곳은 `replace=false`(진행 선택지)와 도박 결과의 `jackpot/items/runes/gold/crystals` 기본값뿐이다.

## u0.9.0 웹과 의도적으로 다른 곳 (U4b)
| 웹 | Unity | 차이 |
|---|---|---|
| `Rng.next` 상태 `s += …` (double) | `Rng.Next` 상태 `ToUint32` | 2^53 이후(시드당 약 490만 번)만 다름 |
| relic.ts import 훅 (`setRelicHooks`) | `Items`가 `Relic` 직접 호출 | `SetRelicHooks` 없음 |
| `describeRange` 문자열 → `sign()` 부호 없음 | `StatCalc.LV(lo, hi)` 범위 | `피해 +8~14%` (골든 stats.labels = Unity 기준) |
| `loadProfile` settings 병합(null 덮어씀) | `Save.MergeSettings` (null 건너뜀) | |
| `pullPlan` 모르는 kind = normal | 모르는 kind = 거리 0 | |
