#!/usr/bin/env node
// Fills site/downloads.json (and the same numbers in press/game.json) from a folder of packed releases.
//   node site/sizes.mjs [dist folder, default dist] [--version 1.0.0] [--play folder of the browser game] [--check]
// Looks for one-good-breath-<version>-windows.zip, -mac.zip, -linux.zip and -android.apk. A file that is not there gets size 0, and the page then shows no size.
// Without --version it takes the newest version it finds in the folder. --check changes nothing and exits 1 if a download is missing or a number is out of date.
import fs from 'fs'; import path from 'path'; import { fileURLToPath } from 'url';
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), av = process.argv.slice(2), take = n => { const i = av.indexOf('--' + n); if (i < 0) return null; const v = av[i + 1]; av.splice(i, 2); return v; };
let version = take('version'), play = take('play'); const check = av.includes('--check'), dist = path.resolve(av.find(a => !a.startsWith('--')) ?? path.join(root, 'dist')), N = 'one-good-breath-', OS = { windows: 'zip', mac: 'zip', linux: 'zip', android: 'apk' };
const names = fs.existsSync(dist) ? fs.readdirSync(dist) : [], key = v => v.split('.').reduce((s, n) => s * 1000 + +n, 0), old = fs.existsSync(path.join(root, 'site/downloads.json')) ? JSON.parse(fs.readFileSync(path.join(root, 'site/downloads.json'), 'utf8')) : {};
version ??= names.map(n => n.match(/^one-good-breath-(\d+\.\d+\.\d+)-(windows|mac|linux|android)\./)?.[1]).filter(Boolean).sort((a, b) => key(b) - key(a))[0] ?? old.version ?? '1.0.0';
const bytes = f => { try { return fs.statSync(f).size; } catch { return 0; } };
/** What a visitor downloads to play in the browser: everything in the folder except maps. If each picture set has a phone twin, only one is loaded, so the biggest number is still honest. */
const weigh = d => fs.readdirSync(d, { withFileTypes: true, recursive: true }).filter(e => e.isFile() && !/\.map$/.test(e.name)).reduce((s, e) => s + bytes(path.join(e.parentPath ?? e.path, e.name)), 0);
const web = [play, path.join(dist, 'pages/play'), path.join(root, 'build/web')].filter(Boolean).find(d => fs.existsSync(path.join(d, 'index.html')));
const base = `https://github.com/nearbycoder/one-good-breath/releases/download/v${version}/`, files = Object.fromEntries(Object.entries(OS).map(([os, e]) => { const file = `${N}${version}-${os}.${e}`; return [os, { file, bytes: bytes(path.join(dist, file)) }]; }));
// What one visitor fetches: a computer gets PACK.data, a phone PACK.phone, never both.
const visit = d => { const m = /var PACK = (\{.*?\});/.exec(fs.readFileSync(path.join(d, 'index.html'), 'utf8')); if (!m) return weigh(d); const P = JSON.parse(m[1]), sum = l => (l ?? []).reduce((a, f) => a + f[1], 0); return weigh(d) - sum(P.phone?.filter(f => !P.data.some(g => g[0] === f[0]))); };
const D = { version, base, play: web ? visit(web) : 0, files }, text = '{\n' + `  "version": "${version}",\n  "base": "${base}",\n  "play": ${D.play},\n  "files": {\n` + Object.entries(files).map(([k, f]) => `    "${k}": { "file": "${f.file}", "bytes": ${f.bytes} }`).join(',\n') + '\n  }\n}\n', mb = b => b ? (b / 1e6).toFixed(1) + ' MB' : 'MISSING';
for (const [k, f] of Object.entries(files)) console.log(mb(f.bytes).padStart(9), f.file); console.log(mb(D.play).padStart(9), 'browser game', web ? path.relative(root, web) : '');
if (check) { const same = JSON.stringify(D) === JSON.stringify(old), all = D.play && Object.values(files).every(f => f.bytes); console.log(same ? 'downloads.json is right' : 'downloads.json is out of date'); process.exit(same && all ? 0 : 1); }
fs.writeFileSync(path.join(root, 'site/downloads.json'), text);
const P = path.join(root, 'press/game.json'); if (fs.existsSync(P)) { const g = JSON.parse(fs.readFileSync(P, 'utf8')); g.version = version; g.downloads = Object.fromEntries(Object.entries(files).map(([k, f]) => [k, { url: base + f.file, bytes: f.bytes }])); g.web_bytes = D.play; fs.writeFileSync(P, JSON.stringify(g, null, 2) + '\n'); }
// The page can say its version and the links must fit it, also where no script runs.
const H = path.join(root, 'site/index.html'), html = fs.readFileSync(H, 'utf8'), next = html.replace(/releases\/download\/v[\d.]+\/one-good-breath-[\d.]+-(windows|mac|linux|android)\.(zip|apk)/g, (_, o) => `releases/download/v${version}/${files[o].file}`).replace(/"softwareVersion":"[\d.]+"/, `"softwareVersion":"${version}"`); if (next !== html) fs.writeFileSync(H, next);
const pages = path.join(dist, 'pages'); if (fs.existsSync(path.join(pages, 'index.html'))) { fs.copyFileSync(path.join(root, 'site/downloads.json'), path.join(pages, 'downloads.json')); fs.copyFileSync(H, path.join(pages, 'index.html')); console.log('dist/pages has them too'); }
