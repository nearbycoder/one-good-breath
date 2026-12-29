#!/usr/bin/env node
// Blanks this computer's folder names inside the packed pieces of a finished web build and gives the changed pieces their new names:   node tools/repack.mjs build/web
// Every name keeps its length, so nothing inside the code or the data moves. A name cut in two by the edge of a piece is found as well.
import fs from 'fs'; import path from 'path'; import os from 'os'; import zlib from 'zlib'; import crypto from 'crypto';
const dir = path.resolve(process.argv[2]), index = path.join(dir, 'index.html'); let html = fs.readFileSync(index, 'utf8');
const key = Buffer.from(os.homedir() + '/'), put = Buffer.from('/' + 'x'.repeat(key.length - 2) + '/'), files = []; let n = 0;
for (const part of ['data', 'phone', 'code']) {
  const m = new RegExp(`"${part}":(\\[\\[.*?\\]\\])`).exec(html); if (!m) continue; const list = JSON.parse(m[1]), all = Buffer.concat(list.map(l => zlib.gunzipSync(fs.readFileSync(path.join(dir, 'Build', l[0]))))); const hit = new Set();
  let at = []; for (let k = 0, o = 0; k < list.length; k++) { at.push(o); o += list[k][2]; } at.push(all.length);
  for (let i = all.indexOf(key); i >= 0; i = all.indexOf(key, i + 1)) { put.copy(all, i); n++; for (let k = 0; k < list.length; k++) if (i < at[k + 1] && i + key.length > at[k]) hit.add(k); }
  for (const k of hit) { const z = zlib.gzipSync(all.subarray(at[k], at[k + 1]), { level: 9 }), name = crypto.createHash('sha256').update(z).digest('hex').slice(0, 16) + '.gzp'; fs.writeFileSync(path.join(dir, 'Build', name), z); files.push(list[k][0]); html = html.replaceAll(`["${list[k][0]}",${list[k][1]},${list[k][2]}]`, `["${name}",${z.length},${list[k][2]}]`); }
}
fs.writeFileSync(index, html); for (const f of files) fs.rmSync(path.join(dir, 'Build', f)); console.log(`repack: ${n} folder names blanked, ${files.length} pieces packed again`);
