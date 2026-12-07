#!/usr/bin/env node
// 배치 모드 EditMode 테스트 실행 → Logs/editmode.xml 에서 통과/실패만 요약.
// 에디터가 이 프로젝트를 열고 있으면 배치 모드를 띄울 수 없다(에디터의 Test Runner 또는 MCP로 실행).
import { spawnSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(here, '..');
const unity = JSON.parse(fs.readFileSync(path.join(here, 'unity-path.json'), 'utf8')).editor;
const xml = path.join(root, 'Logs', 'editmode.xml');
const log = path.join(root, 'Logs', 'test.log');
const filter = process.argv.find((a) => a.startsWith('--filter='));
fs.mkdirSync(path.dirname(xml), { recursive: true });
if (fs.existsSync(xml)) fs.rmSync(xml);
if (fs.existsSync(path.join(root, 'Temp', 'UnityLockfile'))) {
  try { fs.rmSync(path.join(root, 'Temp', 'UnityLockfile')); } catch { console.error('에디터가 이 프로젝트를 열고 있습니다 — 에디터의 Test Runner(또는 MCP)로 실행하세요.'); process.exit(2); }
}
const args = ['-batchmode', '-job-worker-count', '4', '-projectPath', root, '-runTests', '-testPlatform', 'EditMode', '-testResults', xml, '-logFile', log];
if (filter) args.push('-testFilter', filter.slice(9));
const t0 = Date.now();
const r = spawnSync(unity, args, { stdio: 'ignore' });
const sec = ((Date.now() - t0) / 1000).toFixed(0);
if (!fs.existsSync(xml)) {
  const lines = fs.existsSync(log) ? fs.readFileSync(log, 'utf8').split(/\r?\n/).filter((l) => /error CS|Exception|Scripts have compiler errors/.test(l)) : [];
  console.error(`테스트 결과 없음 (종료 코드 ${r.status}, ${sec}s). 로그 오류 줄:\n${[...new Set(lines)].slice(0, 30).join('\n')}`);
  process.exit(1);
}
const x = fs.readFileSync(xml, 'utf8');
const run = x.match(/<test-run [^>]*/)[0];
const attr = (k) => (run.match(new RegExp(`${k}="([^"]*)"`)) ?? [])[1];
console.log(`EditMode: ${attr('result')} — 전체 ${attr('total')} · 통과 ${attr('passed')} · 실패 ${attr('failed')} · 건너뜀 ${attr('skipped')} (${sec}s)`);
const fails = [...x.matchAll(/<test-case [^>]*fullname="([^"]*)"[^>]*result="Failed"[\s\S]*?<message><!\[CDATA\[([\s\S]*?)\]\]><\/message>/g)];
for (const f of fails.slice(0, 40)) console.log(`  ✗ ${f[1]}\n      ${f[2].trim().split('\n').slice(0, 4).join('\n      ')}`);
process.exit(attr('failed') === '0' ? 0 : 1);
