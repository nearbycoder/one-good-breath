#!/usr/bin/env node
// Blanks the names of this computer's folders in finished builds:   node tools/scrub.mjs <folder or file>
// The compiler notes where it kept its debug symbols, which nobody else has. The note keeps its length, so nothing in the file moves. Gzipped pieces (.gzp) are only looked at, not changed.
import fs from 'fs'; import path from 'path'; import os from 'os'; import zlib from 'zlib';
const root = path.resolve(process.argv[2] ?? '.'), home = os.homedir() + '/', H8 = Buffer.from(home), H16 = Buffer.from(home, 'utf16le'); let bad = 0;
const walk = p => { const s = fs.lstatSync(p); if (s.isSymbolicLink()) return []; return s.isDirectory() ? fs.readdirSync(p).flatMap(n => walk(path.join(p, n))) : [p]; };
for (const f of walk(root)) {
  const b = fs.readFileSync(f); if (f.endsWith('.gzp')) { const u = zlib.gunzipSync(b), i = u.indexOf(H8); if (i >= 0 || u.includes(H16)) { console.log(`scrub: ${path.relative(root, f)} (packed) names a home folder: ${u.subarray(i, i + 160).toString('latin1').replace(/[^ -~].*/s, '').replace(home, '~/')}`); bad++; } continue; }
  let n = 0;
  for (const [key, step] of [[H8, 1], [H16, 2]]) for (let i = b.indexOf(key); i >= 0; i = b.indexOf(key, i + 1)) {
    let e = i; while (e + step <= b.length && b[e] >= 32 && b[e] < 127 && (step === 1 || b[e + 1] === 0)) e += step;
    const all = b.subarray(i, e), txt = all.toString(step === 1 ? 'latin1' : 'utf16le'), last = Buffer.from(txt.split('/').pop(), step === 1 ? 'latin1' : 'utf16le'); all.fill(0); last.copy(b, i); n++;
  }
  if (n) { fs.writeFileSync(f, b); console.log(`scrub: ${n} folder names blanked in ${path.relative(root, f)}`); }
}
process.exit(bad ? 1 : 0);
