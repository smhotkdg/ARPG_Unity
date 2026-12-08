#!/usr/bin/env node
// 웹 저장소 → Unity 동기화 (읽기 전용으로 웹 저장소를 읽는다. 웹 저장소에는 아무것도 쓰지 않는다)
//   <webRepo>/src/data/*.json      → Assets/_Project/Data/
//   <webRepo>/assets/sprites/**    → Assets/_Project/Art/
// 내용이 바뀐 파일만 복사하고, 복사한 웹 저장소 커밋 해시를 Assets/_Project/Data/SOURCE.txt에 기록한다.
// 웹 저장소에서 사라진 파일은 지우지 않고 목록만 보여 준다 (--prune 을 주면 .meta와 함께 지운다).
//
// u0.12.0~ 데이터 원본은 Unity다 (웹 v0.19.1 동결). 이 스크립트는 Unity에서 고친 밸런스·그림을 웹 값으로 덮어쓴다.
// 그래서 --overwrite-unity-data 를 줄 때만 실행한다. Art/Overrides·Placeholders·Tiles, Data/Overrides 는 건드리지 않는다.
import { createHash } from 'node:crypto';
import { execFileSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(here, '..');
const paths = JSON.parse(fs.readFileSync(path.join(here, 'paths.json'), 'utf8'));
const web = path.resolve(root, paths.webRepo);
const prune = process.argv.includes('--prune');
if (!process.argv.includes('--overwrite-unity-data')) {
  console.error('경고: 데이터 원본은 이제 Unity입니다 (u0.12.0). 동기화하면 Assets/_Project/Data·Art 의 Unity 쪽 수정이 웹 v0.19.1 값으로 덮어써집니다. 정말 하려면: node sync.mjs --overwrite-unity-data  (에디터: Tools/Sync Data & Art 의 경고창)');
  process.exit(2);
}

if (!fs.existsSync(path.join(web, 'src', 'data'))) {
  console.error(`웹 저장소를 찾을 수 없습니다: ${web}\n tools/paths.json 의 webRepo 를 확인하거나 git clone https://github.com/smhotkdg/ARPG ${paths.webRepo}`);
  process.exit(1);
}

const hash = (p) => createHash('sha1').update(fs.readFileSync(p)).digest('hex');
function walk(dir, filter) {
  const out = [];
  if (!fs.existsSync(dir)) return out;
  for (const e of fs.readdirSync(dir, { withFileTypes: true })) {
    const p = path.join(dir, e.name);
    if (e.isDirectory()) out.push(...walk(p, filter));
    else if (filter(p)) out.push(p);
  }
  return out;
}

const jobs = [
  { name: 'Data', src: path.join(web, 'src', 'data'), dst: path.join(root, 'Assets', '_Project', 'Data'), filter: (p) => p.endsWith('.json') && path.dirname(p) === path.join(web, 'src', 'data') },
  { name: 'Art', src: path.join(web, 'assets', 'sprites'), dst: path.join(root, 'Assets', '_Project', 'Art'), filter: () => true },
];
// 동기화본 폴더에 원래 있는 파일 (웹 저장소에 없어도 정상)
const OWN = new Set(['SOURCE.txt', 'README.md']);
// Unity에서 만든 폴더 (웹 저장소에 없다 — 지우지 않는다)
const OWN_DIRS = ['Overrides', 'Placeholders', 'Tiles'];
const isOwn = (rel) => OWN_DIRS.some((d) => rel === d || rel.startsWith(d + path.sep) || rel.startsWith(d + '/'));

let total = { copied: 0, same: 0, stale: 0 };
for (const j of jobs) {
  const files = walk(j.src, j.filter);
  let copied = 0, same = 0;
  const changed = [];
  for (const f of files) {
    const rel = path.relative(j.src, f);
    const d = path.join(j.dst, rel);
    if (fs.existsSync(d) && hash(d) === hash(f)) { same++; continue; }
    fs.mkdirSync(path.dirname(d), { recursive: true });
    fs.copyFileSync(f, d);
    copied++; changed.push(rel);
  }
  const srcRel = new Set(files.map((f) => path.relative(j.src, f)));
  const stale = walk(j.dst, (p) => !p.endsWith('.meta') && !OWN.has(path.basename(p)))
    .map((p) => path.relative(j.dst, p)).filter((r) => !srcRel.has(r) && !isOwn(r));
  if (prune) for (const r of stale) { const p = path.join(j.dst, r); fs.rmSync(p); if (fs.existsSync(`${p}.meta`)) fs.rmSync(`${p}.meta`); }
  console.log(`[${j.name}] 원본 ${files.length}개 · 복사 ${copied} · 같음 ${same}${stale.length ? ` · 원본에 없음 ${stale.length}${prune ? ' (삭제함)' : ' (--prune 으로 삭제)'}` : ''}`);
  for (const r of changed.slice(0, 20)) console.log(`   + ${r.replaceAll('\\', '/')}`);
  if (changed.length > 20) console.log(`   … 외 ${changed.length - 20}개`);
  for (const r of stale.slice(0, 20)) console.log(`   ? ${r.replaceAll('\\', '/')}`);
  total.copied += copied; total.same += same; total.stale += stale.length;
}

let commit = 'unknown', dirty = false, subject = '';
try {
  commit = execFileSync('git', ['-C', web, 'rev-parse', 'HEAD'], { encoding: 'utf8' }).trim();
  subject = execFileSync('git', ['-C', web, 'log', '-1', '--format=%s'], { encoding: 'utf8' }).trim();
  dirty = execFileSync('git', ['-C', web, 'status', '--porcelain', '--', 'src/data', 'assets/sprites'], { encoding: 'utf8' }).trim().length > 0;
} catch { /* git 없음 */ }
const pkg = JSON.parse(fs.readFileSync(path.join(web, 'package.json'), 'utf8'));
const source = [
  '# 이 폴더(Data)와 Art 폴더는 웹 저장소의 동기화본입니다. 직접 고치지 마세요 — 원본은 웹 저장소입니다.',
  `webRepo: ${paths.webRepo}`,
  `version: ${pkg.version}`,
  `commit: ${commit}${dirty ? ' (+ 커밋 안 된 변경 있음)' : ''}`,
  `subject: ${subject}`,
  '',
].join('\n');
const sourcePath = path.join(root, 'Assets', '_Project', 'Data', 'SOURCE.txt');
const prev = fs.existsSync(sourcePath) ? fs.readFileSync(sourcePath, 'utf8') : '';
if (prev !== source) fs.writeFileSync(sourcePath, source);
console.log(`웹 저장소 v${pkg.version} ${commit.slice(0, 7)}${dirty ? ' (커밋 안 된 변경 있음!)' : ''} — 복사 ${total.copied} · 같음 ${total.same}${total.stale ? ` · 원본에 없음 ${total.stale}` : ''}`);
