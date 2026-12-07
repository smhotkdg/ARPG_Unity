// 골든 데이터 내보내기: 웹 저장소의 src/core(읽기 전용)를 그대로 실행해 결과를 JSON으로 남긴다.
// C# NUnit(Assets/_Project/Tests/EditMode/Golden*)이 같은 입력으로 다시 계산해 1e-9 안에서 비교한다.
// 실행: cd tools && npm run golden   (웹 저장소 위치는 tools/paths.json의 webRepo)
// 규칙: 무작위는 전부 시드 Rng. 전역 rng는 장면마다 reseed, Date.now는 고정. uid는 비교에서 뺀다.
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { execSync } from 'node:child_process';

const here = dirname(fileURLToPath(import.meta.url));
const paths = JSON.parse(readFileSync(resolve(here, '../paths.json'), 'utf8'));
const web = resolve(here, '../..', paths.webRepo);   // paths.json은 저장소 루트 기준
const OUT = resolve(here, '../../Assets/_Project/Tests/Golden');
const FIXED_NOW = 1_700_000_000_000;
Date.now = () => FIXED_NOW;

// eslint-disable-next-line @typescript-eslint/no-explicit-any
type Any = any;
const mod = (p: string): Promise<Any> => import(pathToFileURL(resolve(web, 'src', p + '.ts')).href);

const R = await mod('core/rng');
const D = await mod('core/data');
const TY = await mod('core/types');
const ISO = await mod('core/iso');
const IT = await mod('core/items');
const RELIC = await mod('core/relic');   // 유물 훅 연결 (게임과 같은 상태)
const ST = await mod('core/stats');
const SK = await mod('core/skills');
const WP = await mod('core/weapons');
const RW = await mod('core/runewords');
const INV = await mod('core/inventory');
const RES = await mod('core/resonance');
const SV = await mod('core/save');
const IDM = await mod('core/idmap');
const SLY = await mod('core/socketLayout');
const LBL = await mod('core/labelLayout');
const ISK = await mod('core/itemSkills');
const SAL = await mod('core/salvage');
const BS = await mod('core/blacksmith');
const GB = await mod('core/gamble');
const HO = await mod('core/hideout');
const CB = await mod('core/combat');
const PR = await mod('core/progression');
const RC = await mod('core/rightClick');
const DG = await mod('core/dig');
const TR = await mod('core/traps');
const BR = await mod('core/breakables');
const MG = await mod('core/mapgen');
const PF = await mod('core/pathfinding');
const COL = await mod('core/collision');
const PT = await mod('core/portals');
const EX = await mod('core/extraction');
const FC = await mod('core/facing');
const CT = await mod('core/controls');
const KB = await mod('core/keybinds');
const HA = await mod('view/handAnims');

const reseed = (s = 12345) => R.rng.reseed(s);
const clean = (x: unknown) => JSON.parse(JSON.stringify(x ?? null));
const ser = (it: Any) => (it ? IT.serializeItem(it) : null);
const profileOut = (p: Any) => clean(SV.toSaved(p));

let src = '';
try { src = execSync('git rev-parse --short HEAD', { cwd: web }).toString().trim(); } catch { /* 없음 */ }
mkdirSync(OUT, { recursive: true });
const counts: Record<string, number> = {};
function write(name: string, cases: { id: string; args?: unknown; out: unknown }[]) {
  writeFileSync(resolve(OUT, `${name}.json`), JSON.stringify({ module: name, source: src, now: FIXED_NOW, cases: clean(cases) }));
  counts[name] = cases.length;
}

// ===================== 공통 도우미 (C# GoldenHelpers와 같은 순서로 rng를 쓴다) =====================
const SLOT_BASES = (slot: string) => D.BASES.filter((b: Any) => b.slot === D.BASES.find((x: Any) => x.slot === slot)?.slot);
const baseSlotOf = (s: string) => (s === 'ring1' || s === 'ring2' ? 'ring' : s);
/** 슬롯별로 장비를 하나씩 만든다 (등급은 rarities 순환) */
function makeEquipment(r: Any, depth: number, i: number) {
  const eq = SV.emptyEquipment();
  const rar = ['normal', 'magic', 'rare', 'unique'];
  for (const [k, s] of (TY.SLOTS as string[]).entries()) {
    if (r.chance(0.15)) continue;
    const b = r.pick(D.BASES.filter((x: Any) => x.slot === baseSlotOf(s)));
    const rarity = rar[(i + k) % 4];
    eq[s] = rarity === 'unique' ? IT.generateItem(r, { rarity: 'magic', baseId: b.id, depth }) : IT.generateItem(r, { rarity, baseId: b.id, depth });
  }
  return eq;
}
/** 고대 주문 완성 아이템: 그 부위 첫 베이스에 홈을 뚫고 순서대로 박는다 */
function makeRunewordItem(rwId: string, r: Any, quality = 'normal') {
  const rw = D.getRuneword(rwId);
  const b = D.BASES.find((x: Any) => x.slot === rw.slot);
  const it = IT.createItem(b.id, 'normal', rw.sockets);
  it.quality = quality;
  for (const rn of rw.runes) RW.socketRune(it, rn, r);
  return it;
}
void SLOT_BASES;

// ===================== rng =====================
{
  const cases: Any[] = [];
  for (const seed of [1, 42, 12345, 3735928559, 2147483647]) {
    const r = new R.Rng(seed); const v: number[] = [];
    for (let i = 0; i < 2000; i++) v.push(r.next());
    cases.push({ id: `seq_${seed}`, args: { seed, n: 2000 }, out: v });
  }
  const r = new R.Rng(7); const ops: unknown[] = [];
  for (let i = 0; i < 50; i++) ops.push(r.int(1, 6));
  for (let i = 0; i < 20; i++) ops.push(r.range(-3, 5));
  for (let i = 0; i < 20; i++) ops.push(r.chance(0.3));
  for (let i = 0; i < 20; i++) ops.push(r.pick(['a', 'b', 'c']));
  for (let i = 0; i < 30; i++) ops.push(r.weighted({ a: 1, b: 2, c: 3.5 }));
  for (let i = 0; i < 5; i++) ops.push(r.shuffle([0, 1, 2, 3, 4, 5, 6, 7, 8, 9]));
  cases.push({ id: 'ops_7', args: { seed: 7 }, out: ops });
  // 큰 시드·음수 시드 (>>> 0)
  for (const seed of [-1, 4294967296 + 5, 1.7e12]) { const q = new R.Rng(seed); cases.push({ id: `seed_${seed}`, args: { seed }, out: [q.next(), q.next(), q.next()] }); }
  write('rng', cases);
}

// ===================== iso =====================
{
  const cases: Any[] = [];
  for (let i = -3; i <= 3; i++) for (let j = -3; j <= 3; j++) {
    const tx = i * 1.25, ty = j * 0.75;
    const s = ISO.tileToScreen(tx, ty);
    cases.push({ id: `p_${i}_${j}`, args: { tx, ty, sx: s.x + 7.3, sy: s.y - 3.1 }, out: { screen: s, tile: ISO.screenToTile(s.x + 7.3, s.y - 3.1), idx: ISO.screenToTileIndex(s.x + 7.3, s.y - 3.1), depth: ISO.depthOf(tx, ty, 0.5), dist: ISO.dist({ x: tx, y: ty }, { x: 0.3, y: -0.2 }) } });
  }
  write('iso', cases);
}

// ===================== items (드랍 1000건 + 생성 300건) =====================
{
  const cats = Object.keys(D.DROPTABLES.categories);
  const nd = JSON.parse(readFileSync(resolve(web, 'src/data/depths.json'), 'utf8')).depths.length;
  const skills = D.SKILLS.filter((s: Any) => s.kind === 'active').map((s: Any) => s.id);
  const cases: Any[] = [];
  for (let i = 0; i < 1000; i++) {
    const seed = 1000 + i; const category = cats[i % cats.length]; const depth = 1 + (i % nd);
    const ctx = { depth, magicFind: (i % 7) * 20, goldFind: (i % 3) * 25, itemQuantity: i % 4 === 0 ? 30 : 0, uniqueFind: (i % 5) * 10, unidentified: i % 2 === 0, smartSkills: i % 3 === 0 ? [skills[i % skills.length]] : undefined };
    const drops = IT.rollDrops(new R.Rng(seed), category, ctx);
    cases.push({ id: `drop_${i}`, args: { seed, category, ctx }, out: drops.map((d: Any) => ({ ...d, item: ser(d.item), value: d.item ? IT.itemValue(d.item) : null, name: d.item ? IT.itemDisplayName(d.item) : null, color: d.item ? IT.itemColorKey(d.item) : null, size: d.item ? IT.itemSize(d.item) : null })) });
  }
  for (let i = 0; i < 300; i++) {
    const seed = 5000 + i;
    const opts = { depth: 1 + (i % 4), magicFind: (i % 5) * 30, rarity: i % 10 === 0 ? 'unique' : undefined, minRarity: i % 7 === 0 ? 'rare' : undefined, unidentified: i % 3 === 0 };
    const it = IT.generateItem(new R.Rng(seed), opts);
    const out: Any = { item: ser(it), value: IT.itemValue(it), name: IT.itemDisplayName(it), maxSockets: IT.maxSocketsFor(it) };
    if (it.unid) { IT.identifyItem(it, 3, 0.15); out.identified = ser(it); }
    out.quality = IT.identifyQuality(it);
    out.links = ISK.itemSkillLinks(it);
    out.rc = RC.rcLinks(it);
    cases.push({ id: `gen_${i}`, args: { seed, opts }, out });
  }
  const w: Any[] = [];
  for (let d = 1; d <= nd + 1; d++) w.push({ depth: d, rw: IT.rarityWeights(d, 50, 20), rt: IT.runeTierWeights(d) });
  cases.push({ id: 'weights', out: w });
  const r = new R.Rng(99); const misc: Any[] = [];
  for (let i = 0; i < 100; i++) misc.push([IT.rollRarity(r, 1 + (i % 4), i, i % 3 ? 'normal' : 'magic', i % 2 * 50), IT.rollSkillMod(r, i % 2 ? [skills[0]] : []), IT.rollQuality(r), IT.rollRune(r, 1 + (i % 5)), IT.rollChestTier(r, 1 + (i % 5)), IT.rollSockets(r, i % 6)]);
  cases.push({ id: 'misc_rolls', args: { seed: 99 }, out: misc });
  write('items', cases);
}

// ===================== stats =====================
{
  const cases: Any[] = [];
  for (let i = 0; i < 150; i++) {
    const seed = 7000 + i; const r = new R.Rng(seed);
    const eq = makeEquipment(r, 1 + (i % 4), i);
    const level = 1 + (i % 30);
    const buffs = i % 5 === 0 ? [{ stat: 'damagePct', value: 20 }, { stat: 'attackSpeedPct', value: 15 }] : undefined;
    const s = ST.computeStats({ level, equipment: eq, buffs });
    const base = ST.computeStats({ level, equipment: SV.emptyEquipment() });
    cases.push({ id: `stats_${i}`, args: { seed, level, buffs: !!buffs }, out: { stats: s, diff: ST.diffStats(base, s).map((d: Any) => ({ label: d.label, before: d.before, after: d.after, delta: d.delta })), specials: ISK.equipSpecials(eq), main: WP.mainSkillOf(eq), tag: WP.weaponTag(eq) } });
  }
  // 공명: 두 고대 주문을 함께 착용
  RES.RESONANCES.forEach((res: Any, i: number) => {
    reseed(100 + i);
    const r = new R.Rng(300 + i);
    const eq = SV.emptyEquipment();
    for (const rw of res.runewords) { const it = makeRunewordItem(rw, r); eq[TY.equipSlotFor(D.getBase(it.baseId).slot, eq)] = it; }
    cases.push({ id: `res_${res.id}`, args: { seed: 300 + i, res: res.id }, out: { stats: ST.computeStats({ level: 5, equipment: eq }), active: RES.activeResonances(eq).map((x: Any) => x.id) } });
  });
  const xp: number[] = []; for (let l = 1; l <= 60; l++) xp.push(ST.xpToNext(l));
  cases.push({ id: 'xp', out: xp });
  const labels: Any = {};
  for (const k of Object.keys(ST.STAT_LABELS)) labels[k] = [ST.describeEffect({ stat: k, value: 12.5 }), ST.describeEffect({ stat: k, value: -3 }), ST.describeRange(k, 8, 14)];
  cases.push({ id: 'labels', out: labels });
  const ar: number[] = []; for (let a = 0; a <= 500; a += 7) ar.push(ST.armorReduction(a));
  cases.push({ id: 'armor', out: ar });
  write('stats', cases);
}

// ===================== skills =====================
{
  const cases: Any[] = [];
  D.SKILLS.forEach((s: Any, i: number) => {
    const r = new R.Rng(800 + i); const cards: Record<string, number> = {};
    for (const c of SK.cardsOfSkill(s.id)) if (r.chance(0.5)) cards[c.id] = c.kind === 'num' ? r.int(1, c.max ?? 3) : 1;
    const extra: Record<string, number> = {};
    for (const c of SK.cardsOfSkill(s.id)) if (c.kind === 'num' && r.chance(0.3)) extra[c.id] = r.int(1, 2);
    cases.push({ id: `skill_${s.id}`, args: { skill: s.id, cards, extra }, out: { params: SK.skillParams(s.id, cards, extra), plain: SK.skillParams(s.id), desc: SK.describeSkill(s.id, cards, extra), mods: SK.skillMods(s.id, cards).map((m: Any) => ({ mod: m.mod, params: m.params, card: m.card.id })), count: SK.cardCount(s.id, cards), mastery: SK.familyMastery(s.family, cards), avail: SK.cardsOfSkill(s.id).map((c: Any) => SK.cardAvailable(c, cards)) } });
  });
  cases.push({ id: 'cards', out: D.CARDS.map((c: Any) => [SK.describeCard(c.id), SK.describeCard(c.id, 2)]) });
  write('skills', cases);
}

// ===================== runewords =====================
{
  const cases: Any[] = [];
  D.RUNEWORDS.forEach((rw: Any, i: number) => {
    const r = new R.Rng(900 + i);
    const it = makeRunewordItem(rw.id, r, D.QUALITIES[i % D.QUALITIES.length].id);
    const ranges = rw.effects.map((_: Any, k: number) => RW.rollRange(it, k));
    const empty = IT.createItem(D.BASES.find((x: Any) => x.slot === rw.slot).id, 'normal', rw.sockets);
    const previews = [
      RW.socketPreview(empty, rw.runes[0], [], {}),
      RW.socketPreview(empty, rw.runes[0], [rw.id], {}),
      RW.socketPreview(empty, rw.runes[0], [], { [rw.id]: 1 }),
      RW.socketPreview(empty, rw.runes[0], [], { [rw.id]: 3 }),
      RW.socketPreview(empty, D.RUNES[(i * 5) % D.RUNES.length].id, [rw.id], {}),
    ];
    cases.push({ id: `rw_${rw.id}`, args: { seed: 900 + i, rw: rw.id, quality: D.QUALITIES[i % D.QUALITIES.length].id }, out: { item: ser(it), ranges, perfect: RW.isPerfectRuneword(it), match: RW.matchRuneword(it)?.id ?? null, previews, effects: ST.itemEffects(it), links: ISK.itemSkillLinks(it), resOf: RES.resonancesOf(rw.id).map((x: Any) => x.id) } });
  });
  write('runewords', cases);
}

// ===================== inventory =====================
{
  const cases: Any[] = [];
  for (let i = 0; i < 20; i++) {
    const seed = 1100 + i; const r = new R.Rng(seed); const inv = new INV.Inventory(10, 6); const log: Any[] = [];
    for (let k = 0; k < 60; k++) {
      const op = r.int(0, 3);
      if (op <= 1) { const it = r.chance(0.2) ? IT.createRune(r.pick(D.RUNES).id) : IT.generateItem(r, { depth: 1 + (k % 4) }); log.push(['add', inv.add(it)]); }
      else if (op === 2 && inv.entries.length) { const e = inv.entries[r.int(0, inv.entries.length - 1)]; const x = r.int(0, 10), y = r.int(0, 6); log.push(['place', inv.place(e.item, x, y), inv.overlapping(e.item, x, y).length]); }
      else if (inv.entries.length) { const e = inv.entries[r.int(0, inv.entries.length - 1)]; log.push(['remove', !!inv.remove(e.item.uid)]); }
      else log.push(['noop']);
    }
    const data = INV.gridToData(inv);
    const back = INV.gridFromData(data, 8, 8);
    cases.push({ id: `inv_${i}`, args: { seed }, out: { log, data, back: INV.gridToData(back.inv), overflow: back.overflow.length, at: [inv.itemAt(0, 0) ? 1 : 0, inv.itemAt(5, 3) ? 1 : 0] } });
  }
  write('inventory', cases);
}

// ===================== mapgen (50 시드) + 함정·오브젝트·발굴 =====================
const mapOut = (m: Any) => ({
  w: m.width, h: m.height, tiles: Array.from(m.tiles).join(''), rooms: m.rooms, start: m.start, exit: m.exit, extract: m.extract, corridors: m.corridors,
  deco: m.rooms.map((rr: Any) => MG.decorationSpots(m, rr)), bfs: Array.from(MG.bfsDistances(m, m.start)).reduce((a: number, b: number) => a + b, 0),
});
{
  const cases: Any[] = [];
  for (let seed = 1; seed <= 50; seed++) {
    const m = MG.generateField(new R.Rng(seed));
    const out: Any = mapOut(m);
    if (seed <= 12) {
      const depth = 1 + (seed % 4);
      out.traps = TR.placeTraps(m, new R.Rng(seed + 100), depth);
      out.breakables = BR.placeBreakables(m, new R.Rng(seed + 200), depth, [{ x: m.start.x + 2, y: m.start.y }]);
      out.edge = m.rooms.map((rr: Any) => BR.edgeSpots(m, rr));
      const dr = new R.Rng(seed + 300);
      out.digPlan = DG.digPlanForFloor(dr, depth);
      out.digSites = DG.placeDigSites(m, dr, 4);
      out.extract2 = MG.pickExtractSpot(m);
    }
    cases.push({ id: `map_${seed}`, args: { seed }, out });
  }
  cases.push({ id: 'boss', out: mapOut(MG.generateBossArena()) });
  write('mapgen', cases);
}

// ===================== pathfinding · collision =====================
{
  const cases: Any[] = [];
  for (let seed = 1; seed <= 10; seed++) {
    const m = MG.generateField(new R.Rng(seed)); const fl = m.floorTiles(); const r = new R.Rng(seed + 50); const res: Any[] = [];
    for (let k = 0; k < 20; k++) {
      const a = r.pick(fl), b = r.pick(fl);
      const from = { x: a.x + r.range(-0.4, 0.4), y: a.y + r.range(-0.4, 0.4) };
      const to = { x: b.x + r.range(-2, 2), y: b.y + r.range(-2, 2) };
      res.push({ from, to, path: PF.findPath(m, from, to), line: PF.lineWalkable(m, from, to), near: PF.nearestFloor(m, Math.round(to.x) + 3, Math.round(to.y), 3) });
    }
    const col: Any[] = [];
    for (let k = 0; k < 40; k++) {
      const a = r.pick(fl); const x = a.x + r.range(-1.2, 1.2), y = a.y + r.range(-1.2, 1.2);
      col.push({ x, y, res: COL.resolveWalls(m, x, y, 0.35), sweep: COL.sweepCircle(m, x, y, r.range(-2, 2), r.range(-2, 2), 0.3), w: m.walkableR(x, y, 0.3) });
    }
    cases.push({ id: `path_${seed}`, args: { seed }, out: { res, col } });
  }
  write('pathfinding', cases);
}

// ===================== labels · socketLayout =====================
{
  const cases: Any[] = [];
  for (let i = 0; i < 100; i++) {
    const seed = 1300 + i; const r = new R.Rng(seed); const n = 1 + (i % 25); const items: Any[] = [];
    for (let k = 0; k < n; k++) {
      const tx = r.range(0, 8), ty = r.range(0, 8); const s = ISO.tileToScreen(tx, ty); const rank = r.int(0, 9);
      items.push({ id: 10 + k * 3, tx, ty, sx: s.x, sy: s.y, w: r.int(60, 180), h: 18, rank, notable: rank >= 6 });
    }
    const piles = LBL.buildPiles(items);
    const o = { showAll: i % 4 === 0, revealed: i % 3 === 0 && piles.length ? piles[i % piles.length].id : null, collapsedSize: i % 5 === 0 ? { w: 120, h: 20 } : undefined, viewport: i % 2 === 0 ? { x: -100, y: -60, w: 500, h: 300 } : undefined };
    cases.push({ id: `lbl_${i}`, args: { items, o }, out: { piles, layout: LBL.layoutLabels(items, o) } });
  }
  const m = MG.generateField(new R.Rng(1));
  for (let i = 0; i < 20; i++) {
    const r = new R.Rng(1400 + i); const fl = m.floorTiles(); const c = r.pick(fl); const ex: Any[] = [];
    for (let k = 0; k < i % 6; k++) ex.push({ x: c.x + r.range(-1, 1), y: c.y + r.range(-1, 1) });
    cases.push({ id: `spread_${i}`, args: { x: c.x, y: c.y, n: 1 + (i % 8), existing: ex }, out: LBL.spreadDrops(c.x, c.y, 1 + (i % 8), ex, (x: number, y: number) => m.walkableR(x, y, 0.2)) });
  }
  const sock: Any[] = [];
  for (let w = 1; w <= 2; w++) for (let h = 1; h <= 4; h++) for (let n = 0; n <= 6; n++) sock.push({ w, h, n, pos: SLY.socketPositions(w, h, n), d: SLY.socketDiameter(w, h, n) });
  cases.push({ id: 'sockets', out: sock });
  write('labels', cases);
}

// ===================== progression (레벨업 선택지) =====================
{
  const cases: Any[] = [];
  const wts = Object.keys(D.WEAPON_TYPES);
  for (let i = 0; i < 300; i++) {
    const seed = 1500 + i; const r = new R.Rng(seed);
    const wt = wts[i % wts.length]; const tag = D.WEAPON_TYPES[wt].tag; const main = Object.keys(D.WEAPON_TYPES[wt].mains)[0];
    const usable = D.SKILLS.filter((s: Any) => s.kind !== 'main' && WP.skillUsable(s.id, tag) && !s.hidden);
    const skills: string[] = []; for (const s of usable) if (r.chance(i % 4 === 0 ? 0 : 0.25)) skills.push(s.id);
    const actives = skills.filter((s) => D.getSkill(s).kind === 'active');
    const slots: (string | null)[] = [0, 1, 2, 3].map((k) => actives[k] ?? null);
    const cards: Record<string, number> = {};
    for (const c of D.CARDS) if ((c.skill === main || skills.includes(c.skill)) && r.chance(0.2)) cards[c.id] = 1;
    const st = { skills, slots, cards, mainSkill: main, tag };
    const before = clean(st);
    const ch = PR.rollChoices(r, st);
    const after = clean(st); const idx = ch.length ? PR.applyChoice(after, ch[0], i % 4) : -2;
    cases.push({ id: `lv_${i}`, args: { seed, st: before, slot: i % 4 }, out: { choices: ch, applied: idx, state: after, info: ch.map((c: Any) => { const x = PR.choiceInfo(c); return { skillId: x.skillId, card: x.card?.id ?? null }; }) } });
  }
  write('progression', cases);
}

// ===================== 경제: gamble · relic · salvage · blacksmith · hideout · extraction =====================
function richProfile(seed: number) {
  reseed(seed);
  const r = new R.Rng(seed);
  const p = SV.defaultProfile();
  p.gold = 200000; p.crystals = 60; p.stats.maxDepth = 1 + (seed % 4);
  for (const rn of D.RUNES) p.runeStorage[rn.id] = 1 + (r.int(0, 3));
  for (let k = 0; k < 14; k++) p.stash.add(IT.generateItem(r, { depth: 1 + (k % 4), rarity: ['normal', 'magic', 'rare', 'unique'][k % 4] }));
  p.stash.add(makeRunewordItem(D.RUNEWORDS[seed % D.RUNEWORDS.length].id, r));
  p.loadout.weapon = IT.generateItem(r, { rarity: 'magic', baseId: D.BASES.find((b: Any) => b.slot === 'weapon').id });
  return p;
}
{
  const cases: Any[] = [];
  for (let i = 0; i < 12; i++) {
    const seed = 2000 + i; const p = richProfile(seed); const r = new R.Rng(seed + 1); const log: Any[] = [];
    for (let k = 0; k < 40; k++) {
      const op = (k + i) % 4;
      if (op === 0) { const chest = IT.createConsumable('sealed_chest', 1 + (k % 3)); const res = GB.openChest(p, chest, r); log.push(clean({ ...res, items: res.items?.map(ser) })); }
      else if (op === 1) { const pick = k % 3 === 0 ? { weaponType: Object.keys(D.WEAPON_TYPES)[k % Object.keys(D.WEAPON_TYPES).length] } : { slot: ['helm', 'armor', 'shield', 'gloves', 'amulet', 'ring', 'belt', 'boots'][k % 8] }; const res = GB.gamble(p, pick, r); log.push(clean({ ...res, items: res.items?.map(ser), price: GB.gamblerPrice(p, pick) })); }
      else if (op === 2) {
        const tier = ['lesser', 'middle', 'greater'][k % 3]; const pool = D.RUNES.filter((x: Any) => x.tier === tier && (p.runeStorage[x.id] ?? 0) > 0);
        const three = [r.pick(pool)?.id, r.pick(pool)?.id, r.pick(pool)?.id].filter(Boolean);
        const res = GB.rollRuneDice(p, three, r); log.push(clean({ args: three, ...res }));
      } else {
        const it = IT.generateItem(r, { depth: 2, rarity: ['normal', 'magic', 'rare', 'unique'][k % 4] }); if (it.unid) GB.appraise(p, it);
        const res = GB.corrupt(p, it, r); log.push(clean({ ...res, items: res.items?.map(ser) }));
      }
    }
    const tables: Any = {};
    for (const kind of GB.GAMBLE_KINDS) tables[kind] = [0, 5, 10, 20, 40].map((ms) => GB.outcomeTable(kind, ms, p, 2).map((x: Any) => [x.o.id, x.pct]));
    cases.push({ id: `gamble_${i}`, args: { seed }, out: { log, tables, profile: profileOut(p) } });
  }
  write('gamble', cases);
}
{
  const cases: Any[] = [];
  for (let i = 0; i < 60; i++) {
    const seed = 2100 + i; const r = new R.Rng(seed); const it = RELIC.createRelic(r, 1 + (i % 5));
    const p = SV.defaultProfile(); p.gold = 50000; p.pity.relic = i % 12;
    const steps: Any[] = [];
    for (let k = 0; k < 4; k++) steps.push({ name: IT.itemDisplayName(it), rev: RELIC.revealed(it), ev: RELIC.expectedValue(it), bm: RELIC.blackMarketPrice(it), next: RELIC.nextStageCost(it), value: IT.itemValue(it), donate: RELIC.canDonate(it), res: clean((() => { const x = RELIC.appraiseRelic(p, it, r); return { ...x, reward: typeof x.reward === 'object' ? ser(x.reward) : x.reward }; })()) });
    const fame = RELIC.canDonate(it) === null ? RELIC.donate(p, it, IT.itemDisplayName(it)) : null;
    cases.push({ id: `relic_${i}`, args: { seed, depth: 1 + (i % 5), pity: i % 12 }, out: { item: ser(it), steps, final: [RELIC.finalAuthentic(it), RELIC.finalJackpot(it)], fame, tier: RELIC.museumTier(p), sell: RELIC.sellRelic(p, it), profile: profileOut(p), chance: ['normal', 'elite', 'boss', 'goblin', 'swarm'].map((c) => RELIC.relicDropChance(c, 1 + (i % 5))) } });
  }
  write('relic', cases);
}
{
  const cases: Any[] = [];
  for (let i = 0; i < 10; i++) {
    const seed = 2200 + i; const p = richProfile(seed); const r = new R.Rng(seed + 7); const log: Any[] = [];
    HO.fillRequests(p, r); HO.fillQuests(p, r); HO.refreshStock(p, r);
    log.push(['requests', p.collector.map((q: Any) => HO.describeRequest(q))], ['quests', p.quests.map((q: Any) => HO.describeQuest(q))]);
    const items = p.stash.items().filter((x: Any) => x.kind === 'equip');
    for (const it of items.slice(0, 6)) log.push(['preview', SAL.salvagePreview(it), BS.canPunch(it), BS.socketPunchCost(it, p), BS.qualityUpgradeInfo(it, p), BS.mainRerollCost(it, p), SAL.altCost('socketPunch', it), SAL.altCost('qualityUpgrade', it), HO.sellPrice(it), SAL.junkPrice(it), SAL.relatedToBuild(p, it)]);
    for (const it of items.slice(0, 4)) log.push(['punch', BS.punchSocket(p, it, it.sockets % 2 === 1)], ['quality', BS.upgradeQuality(p, it, r)], ['mainReroll', BS.rerollMainSkill(p, it, r)]);
    const rwIt = items.find((x: Any) => x.runeword);
    if (rwIt) { log.push(['reroll', BS.reroll(p, rwIt, r), rwIt.rwRolls], ['dismantle', BS.dismantle(p, rwIt, r), ser(rwIt)]); }
    log.push(['expand', BS.expandStash(p), BS.stashExpandCost(p)]);
    const bt = SAL.bulkTargets(p, { maxRarity: 'rare', maxQuality: 'any', unrelatedOnly: i % 2 === 0, noSocketsOnly: i % 3 === 0 });
    log.push(['bulk', bt.targets.map(ser), bt.excluded]);
    const toSalvage = bt.targets.slice(0, 3);
    log.push(['bulkApply', SAL.bulkApply(p, toSalvage, i % 2 ? 'sell' : 'salvage', r)]);
    for (let k = 0; k < p.collector.length; k++) log.push(['fulfill', clean(HO.fulfillRequest(p, 0, r, p.stash.items().find((x: Any) => x.kind === 'equip' && HO.requestMatches(p.collector[0], x))))]);
    p.stats.extracts = 3; log.push(['junk', SAL.maybeJunkCart(p, r)]);
    const rep = { outcome: 'extract', via: i % 2 ? 'sealed' : 'boss', depth: 1 + (i % 4), elites: i, bowBoss: i % 3 === 0, runewordWorn: true, value: 5000 + i * 300, breakables: i, rareOpened: i % 2, digs: i % 4 };
    log.push(['eval', HO.evaluateQuests(p, rep), HO.updateRecords(p, rep)]);
    for (let k = 0; k < p.quests.length; k++) if (p.quests[k].done) log.push(['claim', clean(HO.claimQuest(p, k, r))]);
    log.push(['rerollQuest', HO.rerollQuest(p, 0, r)], ['buy', clean(HO.buyStock(p, 0))], ['upgrade', HO.upgradeFacility(p, 'blacksmith'), HO.upgradeFacility(p, 'altar')]);
    log.push(['synth', SV.synthesize(p, D.RUNES[i % 6].id, r), SV.synthCost(p)], ['fragment', SV.addFragment(p), SV.addFragment(p)], ['pouch', SV.putInPouch(p, D.RUNES[0].id), SV.pouchSize(p)]);
    log.push(['exhibit', HO.exhibit(p, items[items.length - 1])]);
    const dep = EX.departLoadout(p);
    const bag = new INV.Inventory(10, 6); bag.add(IT.generateItem(r, { rarity: 'rare' })); bag.add(IT.createRune(D.RUNES[3].id));
    const safe = new INV.Inventory(2, 2); safe.add(IT.createConsumable('identify_scroll'));
    const haul = { equipment: dep.equipment, bag, safe, gold: 321, crystals: 2 };
    const sum = EX.summarizeHaul(haul);
    const settle = i % 2 ? EX.settleExtract(p, haul) : EX.settleDeath(p, haul);
    log.push(['depart', dep.autoKit, dep.returned.length], ['haul', sum], ['settle', { kept: settle.kept.length, lost: settle.lost.length, overflow: settle.overflow.length, ret: settle.returnedSupply.length, gk: settle.goldKept, gl: settle.goldLost, ck: settle.crystalsKept, cl: settle.crystalsLost }]);
    log.push(['kit', EX.grantBasicKit(SV.defaultProfile())]);
    cases.push({ id: `econ_${i}`, args: { seed }, out: { log: clean(log), profile: profileOut(p)} });
  }
  write('economy', cases);
}

// ===================== 발굴 · 오브젝트 드랍 =====================
{
  const cases: Any[] = [];
  const r = new R.Rng(2300); const zones: Any[] = [];
  for (let i = 0; i < 60; i++) zones.push(DG.needleZone(r, i % 4, { assist: i % 2 === 0, pickaxe: i % 3 === 0, luckPct: (i % 5) * 10 }));
  cases.push({ id: 'zones', args: { seed: 2300 }, out: zones });
  const ang: Any[] = []; for (let t = -0.1; t <= 1.7; t += 0.05) { const a = DG.needleAngle(t); ang.push([a, DG.needleHit(a, { start: 120, width: 60 })]); }
  cases.push({ id: 'angles', out: ang });
  for (let i = 0; i < 80; i++) {
    const seed = 2400 + i; const rr = new R.Rng(seed); const s = i % 4; const depth = 1 + (i % 4);
    const outcome = DG.rollDigOutcome(rr, s, depth);
    const drops = DG.digDrops(rr, s, outcome, depth, { magicFind: 20, goldFind: (i % 3) * 30 });
    cases.push({ id: `dig_${i}`, args: { seed, s, depth }, out: { outcome, drops: drops.map((d: Any) => ({ ...d, item: ser(d.item) })) } });
  }
  for (let i = 0; i < 90; i++) {
    const seed = 2500 + i; const rr = new R.Rng(seed); const tier = ['common', 'uncommon', 'rare'][i % 3]; const depth = 1 + (i % 4);
    const roll = BR.rollBreakable(rr, depth);
    const res = BR.rollBreakableDrops(rr, tier, depth, { magicFind: 10, goldFind: 20 });
    cases.push({ id: `brk_${i}`, args: { seed, tier, depth }, out: { roll: { type: roll.type.id, hazard: roll.hazard }, outcome: res.outcome, drops: res.drops.map((d: Any) => ({ ...d, item: ser(d.item) })) } });
  }
  const noise = DG.digNoiseTargets([{ id: 1, x: 7, y: 0 }, { id: 2, x: 7.01, y: 0 }, { id: 3, x: 1, y: 1, dead: true }, { id: 4, x: 2, y: 0, breakable: {} }, { id: 5, x: -3, y: 4 }], { x: 0, y: 0 }).map((m: Any) => m.id);
  cases.push({ id: 'noise', out: noise });
  write('dig', cases);
}

// ===================== save (마이그레이션 포함) =====================
{
  const kvOf = (init: Record<string, string>) => { const mem = new Map(Object.entries(init)); return { mem, kv: { getItem: (k: string) => mem.get(k) ?? null, setItem: (k: string, v: string) => void mem.set(k, v) } }; };
  const cases: Any[] = [];
  const old = (t: Record<string, string>, i: number) => Object.keys(t)[i % Object.keys(t).length];
  for (let i = 0; i < 8; i++) {
    const T = IDM.TABLET_IDS, I = IDM.INCANTATION_IDS, B = IDM.BASE_IDS, U = IDM.UNIQUE_IDS, RS = IDM.RESONANCE_IDS, W = IDM.WEAPON_TYPE_IDS;
    const sword = { kind: 'equip', baseId: old(B, i), rarity: 'normal', name: 'x', affixes: [], sockets: 2, socketed: [old(T, i), old(T, i + 1)], runeword: i % 2 ? old(I, i) : undefined, rwRolls: i % 4 === 1 ? [10, 9] : undefined };
    const uniq = { kind: 'equip', baseId: old(B, i + 3), rarity: 'unique', name: 'u', uniqueId: old(U, i), affixes: [], sockets: 0, socketed: [] };
    const v2 = {
      version: 2, runeStorage: { [old(T, i)]: 2, [old(T, i + 2)]: 1 }, pouch: [old(T, i + 4)], codex: [old(I, i), old(I, i + 1)], hints: { [old(I, i + 2)]: 2 }, fragments: 3, gold: 777,
      resonances: [old(RS, i)], resonanceHints: { [old(RS, i + 1)]: 1 },
      stash: { cols: 10, rows: 8, entries: [{ item: uniq, x: 0, y: 0 }, { item: { kind: 'rune', runeId: old(T, i + 5) }, x: 3, y: 0 }] },
      safePouch: { cols: 2, rows: 2, entries: [] }, loadout: { weapon: sword, helm: null },
      collector: [{ type: 'runes', rune: old(T, i + 6), count: 3 }, { type: 'mainSkill', skill: 'x', weaponType: old(W, i) }],
      gallery: [uniq], stats: { runs: 5, maxDepth: 3 }, settings: { shake: 3, unknownKey: 'keep' },
    };
    reseed(4000 + i);
    const { mem, kv } = kvOf({ [SV.SAVE_KEY_V2]: JSON.stringify(v2) });
    const p = SV.loadProfile(kv);
    cases.push({ id: `v2_${i}`, args: { seed: 4000 + i, store: { [SV.SAVE_KEY_V2]: JSON.stringify(v2) } }, out: { profile: profileOut(p), written: mem.has(SV.SAVE_KEY), migrated: IDM.migrateSaveV2toV3(clean(v2)) } });
  }
  for (let i = 0; i < 4; i++) {
    const v1 = { runeStorage: { [old(IDM.TABLET_IDS, i)]: 3 }, pouch: [old(IDM.TABLET_IDS, i + 1), old(IDM.TABLET_IDS, i + 1)], codex: [old(IDM.INCANTATION_IDS, i)], hints: { [old(IDM.INCANTATION_IDS, i + 3)]: 1 }, fragments: 4 + i, stats: { runs: 9, deaths: 2 }, settings: { autoPickup: false } };
    reseed(4100 + i);
    const { kv } = kvOf({ [SV.SAVE_KEY_V1]: JSON.stringify(v1) });
    cases.push({ id: `v1_${i}`, args: { seed: 4100 + i, store: { [SV.SAVE_KEY_V1]: JSON.stringify(v1) } }, out: { profile: profileOut(SV.loadProfile(kv)) } });
  }
  for (let i = 0; i < 6; i++) {
    const p = richProfile(4200 + i);
    p.settings.keybinds = { action: { dash: 'F' } }; p.settings.tutorialsSeen = ['a']; p.junkCart = i % 2 ? { offers: [{ slot: 'helm', rarity: 'magic', left: 2 }], arrivedAt: 3 } : null;
    const saved = SV.toSaved(p);
    // 옛 아이템 흔적: 고대 주문 수치 없음 · 주력 없음 · 보급품 표시 없음
    if (i % 2 === 0) { delete (saved as Any).supplyMigrated; for (const e of (saved as Any).stash.entries) if (e.item.kind === 'equip') { delete e.item.rwRolls; delete e.item.mainSkill; } }
    if (i === 3) (saved as Any).settings.shakeV11 = false;
    const json = JSON.stringify(saved);
    reseed(4300 + i);
    const { kv } = kvOf({ [SV.SAVE_KEY]: json });
    cases.push({ id: `v3_${i}`, args: { seed: 4300 + i, store: { [SV.SAVE_KEY]: json } }, out: { profile: profileOut(SV.loadProfile(kv)) } });
  }
  { const { kv } = kvOf({ [SV.SAVE_KEY]: '{broken' }); cases.push({ id: 'broken', args: { seed: 1, store: { [SV.SAVE_KEY]: '{broken' } }, out: { profile: profileOut(SV.loadProfile(kv)) } }); }
  cases.push({ id: 'items', out: [IDM.migrateItemIds({ kind: 'rune', runeId: old(IDM.TABLET_IDS, 0) }), IDM.migrateItemIds({ kind: 'equip', baseId: old(IDM.BASE_IDS, 2), socketed: [old(IDM.TABLET_IDS, 3)], runeword: old(IDM.INCANTATION_IDS, 1), uniqueId: 'nope' }), IDM.migrateItemIds({ kind: 'consumable', cid: 'relic' })] });
  write('save', cases);
}

// ===================== handAnims (순수 부분) =====================
{
  const cases: Any[] = [];
  const eases = ['quadIn', 'quadOut', 'cubicIn', 'cubicOut', 'sineInOut', 'bounceOut', 'linear', undefined];
  cases.push({ id: 'ease', out: eases.map((e) => [-0.2, 0, 0.1, 0.25, 0.36, 0.5, 0.72, 0.9, 0.95, 1, 1.3].map((t) => HA.ease(e, t))) });
  for (const name of Object.keys(HA.HAND.anims)) {
    const def = HA.HAND.anims[name];
    const rest = HA.restPose('one', null); const start = HA.restPose('two', 'shield');
    const scheds = [[0.5, 0.2], [0.3, 0.05], [1.2, 0.6], [0.2, 0], [0.4, 0.4]].map(([t, i]) => HA.attackSchedule(def, t, i));
    const scaled = [HA.scaledSchedule(def), HA.scaledSchedule(def, 0.9), HA.scaledSchedule(def, 0)];
    const samples: Any[] = [];
    const durs = scheds[0];
    for (let t = -0.05; t <= 0.8; t += 0.037) samples.push(HA.sampleAnim(def, durs, t, start, rest));
    cases.push({ id: `anim_${name}`, args: { name }, out: { base: HA.baseDuration(def), scheds, scaled, samples } });
  }
  const grips = [null, { twoHanded: false }, { twoHanded: true }, { attackAnim: 'shoot' }, { attackAnim: 'shoot', twoHanded: true }].map((w) => HA.gripClass(w));
  const rests: Any[] = []; for (const c of ['one', 'two', 'pistol', 'rifle', 'none']) for (const o of [null, 'shield', 'lantern']) rests.push(HA.restPose(c, o));
  const animFor = ['slash', 'heavy', 'shoot', 'cast', 'nope', 'kick', 'dig', 'roll'].map((a) => [HA.animFor(a), HA.animFor(a, true)]);
  const ang: Any[] = [];
  for (let a = -400; a <= 400; a += 13.7) ang.push([HA.normDeg(a), HA.handsInFront(a, true), HA.handsInFront(a, false), HA.weaponFlipped(a, true), HA.weaponFlipped(a, false), HA.rotFrame(a), HA.rotFrame(a, 16), HA.weaponFrame(a, true), HA.weaponFrame(a, false), HA.lerpDeg(a, -a * 0.7, 0.3), HA.poseAngle(a, 20, a > 0), HA.handPos(a, 15, 9, 2, a > 90)]);
  const carry = ['one', 'two', 'pistol', 'rifle', 'none', 'x'].map((c) => [HA.carryAngle(c, false), HA.carryAngle(c, true)]);
  const rp: Any[] = []; for (let d = 0; d < 32; d += 3) rp.push(HA.rotPoint([24, 10], 40, 32, d, { x: 3, y: 7 }));
  cases.push({ id: 'misc', out: { grips, rests, animFor, ang, carry, rp, lerp: HA.lerpPose(HA.ZERO_POSE, HA.restPose('rifle', null), 0.37) } });
  write('handAnims', cases);
}

// ===================== 기타: combat · rightClick · facing · controls · keybinds · portals · resonance =====================
{
  const cases: Any[] = [];
  const mana: Any[] = []; for (let i = 0; i < 8; i++) { let got = 0; for (let k = 0; k < 6; k++) { const v = CB.manaFromHit(k, got, { ranged: i % 2 === 1, genPct: i * 15 }); mana.push(v); got += v; } }
  const stg: Any[] = []; for (const kind of ['elite', 'boss']) { const s = CB.newStagger(1000, kind); for (let t = 0; t < 30; t += 0.7) { stg.push([CB.addStagger(s, 90 + (t * 10) % 50, t, kind), { ...s }]); CB.decayStagger(s, t + 0.35, 0.35); stg.push({ ...s, st: CB.isStaggered(s, t + 0.4) }); } }
  const tiers: Any[] = []; for (let d = 0; d <= 60; d += 3) tiers.push([CB.hitTier(d, 100), CB.hitTier(d, 100, { strong: true }), CB.hitTier(d, 100, { canFall: false }), CB.isOverkill(d, 20)]);
  const st = ['frozen', 'bleed', 'burn', 'poison', 'stun', 'staggered', 'knockdown']; const hs = ['strong', 'crit', 'execute', 'trap', 'fire', 'poison'];
  const reacts: Any[] = []; for (let m = 0; m < 128; m += 5) for (let h = 0; h < 64; h += 7) { const S: Any = {}; st.forEach((k, j) => { S[k] = !!(m & (1 << j)); }); const H: Any = {}; hs.forEach((k, j) => { if (h & (1 << j)) H[k] = true; }); reacts.push([m, h, CB.reactionsFor(S, H).map((x: Any) => x.id)]); }
  const dm = new CB.DamageMerger(); const merges: Any[] = []; for (let k = 0; k < 40; k++) { const r = dm.add(k % 3, 5 + k, k * 0.12, { crit: k % 7 === 0, kind: k % 9 === 0 ? 'reaction' : undefined }); merges.push([r.action, { ...r.entry }]); if (k % 10 === 9) dm.prune(k * 0.12); }
  const shows: Any[] = []; for (const mode of ['all', 'merged', 'crit', 'off']) for (const o of [{}, { crit: true }, { kind: 'reaction' }, { kind: 'normal' }, { player: true }]) shows.push(CB.showDamageNumber(mode, o));
  const mc = new CB.MassacreChain(); const mas: Any[] = []; for (const t of [0, 0.5, 1, 1.4, 2, 5, 5.1, 5.2, 9, 9.5]) { mas.push(mc.kill(t), mc.expire(t + 1.5)); }
  cases.push({ id: 'combat', out: { mana, stg, tiers, reacts, merges, shows, mas } });

  const rcs: Any[] = [];
  for (const dig of [true, false]) for (const wt of [null, ...Object.keys(D.WEAPON_TYPES)]) for (const two of [false, true]) for (const off of [null, 'shield', 'lantern']) rcs.push(RC.resolveRightClick({ digInReach: dig, weaponType: wt, twoHanded: two, offhand: off }));
  const offs = D.BASES.filter((b: Any) => b.slot === 'shield').map((b: Any) => RC.offhandKind({ baseId: b.id }));
  const nums: Any[] = []; for (let t = -0.1; t <= 2.5; t += 0.09) nums.push([RC.isParry(0.3, 0.3 + t), RC.inFrontArc(0.2, t * 3), RC.blockedDamage(100 * t, t * 10), RC.chargeStage(t, (t * 30) % 40), RC.chargeStrike(Math.round(t * 2)), RC.aimSwayAmp(t), RC.aimSway(t), RC.aimBonus(t, 12), RC.pullPlan(t * 4, ['normal', 'elite', 'boss'][Math.round(t * 10) % 3])]);
  cases.push({ id: 'rightClick', out: { rcs, offs, nums } });

  const fc: Any[] = []; let prev: Any = null; let since = 0;
  for (let k = 0; k < 120; k++) { const a = Math.sin(k * 0.37) * 200 + k * 3; const d = FC.pickDir(a, prev, since); since = d === prev ? since + 0.05 : 0; prev = d; fc.push([a, d, FC.nearestDir(a), FC.angDiff(a, k * 7)]); }
  const drawnSets = [['s', 'se', 'e', 'ne', 'n'], ['se', 'e'], ['s'], ['n', 'ne'], []];
  const res: Any[] = []; for (const dr of drawnSets) for (const d of FC.DIR8) res.push(FC.resolveDir(d, new Set(dr)));
  const ta: Any[] = []; for (let k = 0; k < 30; k++) ta.push([FC.screenAngle(k - 15, 7 - k), FC.tileAngle(k * 3 - 40, 20 - k * 2)]);
  cases.push({ id: 'facing', out: { fc, res, ta } });

  const pr = new R.Rng(2600); const items: Any[] = [];
  const kinds = ['item', 'rune', 'consumable', 'gold', 'fragment', 'globe', 'crystal'];
  for (let k = 0; k < 40; k++) items.push({ id: k + 1, x: pr.range(-6, 6), y: pr.range(-6, 6), kind: kinds[k % kinds.length], rank: pr.int(0, 9) });
  const picks: Any[] = []; for (let k = 0; k < 20; k++) { const p = { x: pr.range(-5, 5), y: pr.range(-5, 5) }; picks.push([CT.quickPickTarget(items, p), CT.sortNearby(items, p).map((x: Any) => x.id), CT.assistTarget(items, p)?.id ?? null, CT.inReach({ ...p, radius: 0.4 }, { ...items[k], radius: 0.5 }, 1.6)]); }
  const clicks: Any[] = []; for (let m = 0; m < 16; m++) clicks.push(CT.actionClick({ shift: !!(m & 1), target: !!(m & 2), ahead: !!(m & 4), whiffGuard: !!(m & 8) }));
  cases.push({ id: 'controls', out: { picks, clicks, auto: [CT.autoPickKinds(true), CT.autoPickKinds(false)] } });

  const ov: Any = {}; const kb: Any[] = [];
  const keys = ['Q', 'W', 'E', 'R', 'SPACE', 'F', 'G', 'MOUSE2', 'SHIFT', 'ESCAPE', 'A', 'TAB', 'I'];
  for (let k = 0; k < 40; k++) { const mode = k % 3 ? 'action' : 'classic'; const action = KB.BIND_ACTIONS[k % KB.BIND_ACTIONS.length]; const key = keys[(k * 5) % keys.length]; kb.push([mode, action, key, KB.rebind(ov, mode, action, key), clean(ov), KB.actionOfKey(KB.keymapOf(mode, ov), key)]); if (k === 30) KB.resetKeybinds(ov, 'classic'); }
  const codes = ['KeyA', 'Digit5', 'Numpad3', 'F11', 'Space', 'ShiftRight', 'Backslash', 'ArrowUp', 'Quote', 'Fn'].map((c) => KB.codeToKey(c));
  const mb = [0, 1, 2, 3, 4, 5].map((b) => KB.mouseButtonKey(b)); const lab = keys.map((k) => KB.keyLabel(k));
  cases.push({ id: 'keybinds', out: { kb, codes, mb, lab, maps: ['action', 'classic'].map((m) => KB.keymapOf(m, ov)) } });

  const pts: Any[] = [];
  for (let k = 0; k < 20; k++) { const room = { x: 3 + k, y: 5, w: 10 + (k % 6), h: 9 + (k % 5) }; const death = { x: room.x + (k % room.w), y: room.y + room.h / 2 }; pts.push(PT.pickPortalSpots(room, death, (x: number, y: number) => (x + y + k) % 7 > 0.6, k % 2 ? { lootR: 2, minApart: 4 } : {})); }
  const left = PT.leftoverSummary([{ rank: 7, kind: 'item' }, { rank: 2, kind: 'gold' }, { rank: 6, kind: 'rune' }, { rank: 1, kind: 'consumable' }]);
  const ask = ['always', 'rare', 'never'].flatMap((m) => [0, 2].map((n) => PT.shouldAskExit(m, n)));
  const rev = [1, 0, 1, 1, 0, 0, 1, 0, 0, 1]; const exp = PT.exploredPct(rev, (i: number) => i % 3 !== 0);
  const av = [[1, 1], [5, 5], [2.9, 1]].map(([x, y]) => PT.inAvoid(x, y, [{ x: 0, y: 0, r: 2 }, { x: 3, y: 1, r: 0.5 }]));
  cases.push({ id: 'portals', out: { pts, left, ask, exp, av } });

  const ms: Any[] = [];
  for (let n = 0; n <= 14; n += 2) { const p = SV.defaultProfile(); p.codex = D.RUNEWORDS.slice(0, n).map((x: Any) => x.id); p.resonances = RES.RESONANCES.slice(0, n % 3).map((x: Any) => x.id); p.stashUpgrades = n % 4; p.facilities.stash = n % 3; ms.push([RES.codexCount(p), RES.codexTotal(), RES.nextMilestone(p)?.count ?? null, RES.milestoneBonuses(p), RES.applyMilestones(p, n - 3).map((m: Any) => m.count), p.stash.rows, p.safePouch.cols, p.safePouch.rows, p.title, RES.discoverResonance(p, RES.RESONANCES[0].id)]); }
  cases.push({ id: 'resonance', out: ms });
  write('misc', cases);
}

const total = Object.values(counts).reduce((a, b) => a + b, 0);
writeFileSync(resolve(OUT, 'index.json'), JSON.stringify({ source: src, now: FIXED_NOW, counts, total }, null, 1));
console.log(`골든 ${total}건 → ${OUT}`);
console.log(counts);
