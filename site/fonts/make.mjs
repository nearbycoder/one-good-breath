#!/usr/bin/env node
// Turns the game's fonts into small web fonts: keeps the letters a page in English needs, empties the rest, packs as WOFF2. No packages.
//   node site/fonts/make.mjs      reads unity/Assets/OGB/Resources/Fonts/*.ttf, writes site/fonts/*.woff2
import fs from 'fs'; import path from 'path'; import zlib from 'zlib'; import { fileURLToPath } from 'url';
const here = path.dirname(fileURLToPath(import.meta.url)), src = path.join(here, '../../unity/Assets/OGB/Resources/Fonts');
const want = new Set(); for (let c = 32; c < 127; c++) want.add(c); for (let c = 160; c < 256; c++) want.add(c); for (const c of '–—‘’“”•…✦×→←↓£€−') want.add(c.codePointAt(0));
const TAGS = ['cmap', 'head', 'hhea', 'hmtx', 'maxp', 'name', 'OS/2', 'post', 'cvt ', 'fpgm', 'glyf', 'loca', 'prep', 'CFF ', 'VORG', 'EBDT', 'EBLC', 'gasp', 'hdmx', 'kern', 'LTSH', 'PCLT', 'VDMX', 'vhea', 'vmtx', 'BASE', 'GDEF', 'GPOS'];
const KEEP = ['cmap', 'head', 'hhea', 'hmtx', 'maxp', 'name', 'OS/2', 'post', 'cvt ', 'fpgm', 'glyf', 'loca', 'prep', 'gasp', 'GPOS', 'GDEF'];
const pad = b => Buffer.concat([b, Buffer.alloc(-b.length & 3)]);
function base128(n) { const o = []; do { o.unshift(n & 127); n >>>= 7; } while (n); return Buffer.from(o.map((v, i) => i < o.length - 1 ? v | 128 : v)); }
function gids(cmap) {
  const n = cmap.readUInt16BE(2), out = new Map();
  for (let i = 0; i < n; i++) {
    const o = cmap.readUInt32BE(8 + i * 8), f = cmap.readUInt16BE(o);
    if (f === 4) { const s = cmap.readUInt16BE(o + 6) / 2, E = o + 14, S = E + s * 2 + 2, D = S + s * 2, R = D + s * 2;
      for (const c of want) for (let k = 0; k < s; k++) if (c <= cmap.readUInt16BE(E + k * 2)) { const a = cmap.readUInt16BE(S + k * 2); if (c >= a) { const d = cmap.readInt16BE(D + k * 2), r = cmap.readUInt16BE(R + k * 2); let g = r ? cmap.readUInt16BE(R + k * 2 + r + (c - a) * 2) : c; if (g) g = (g + d) & 65535; if (g) out.set(c, g); } break; } }
  }
  return out;
}
/** A cmap with only the wanted letters, format 4, one segment per letter run. */
function newCmap(m) {
  const cs = [...m.keys()].sort((a, b) => a - b), seg = []; for (const c of cs) { const g = m.get(c), l = seg.at(-1); if (l && c === l[1] + 1 && g - c === l[2]) l[1] = c; else seg.push([c, c, g - c]); } seg.push([65535, 65535, 1]);
  const n = seg.length, b = Buffer.alloc(12 + 16 + n * 8); b.writeUInt16BE(1, 2); b.writeUInt16BE(3, 4); b.writeUInt16BE(1, 6); b.writeUInt32BE(12, 8);
  const e = Math.floor(Math.log2(n)), t = 12; [4, 16 + n * 8, 0, n * 2, 2 << e, e, n * 2 - (2 << e)].forEach((v, i) => b.writeUInt16BE(v, t + i * 2));
  seg.forEach((s, i) => { b.writeUInt16BE(s[1], t + 14 + i * 2); b.writeUInt16BE(s[0], t + 16 + n * 2 + i * 2); b.writeUInt16BE(s[2] & 65535, t + 16 + n * 4 + i * 2); }); return b;
}
for (const file of fs.readdirSync(src).filter(f => f.endsWith('.ttf'))) {
  const f = fs.readFileSync(path.join(src, file)), T = {}; for (let i = 0; i < f.readUInt16BE(4); i++) { const o = 12 + i * 16; T[f.toString('latin1', o, o + 4)] = f.subarray(f.readUInt32BE(o + 8), f.readUInt32BE(o + 8) + f.readUInt32BE(o + 12)); }
  if (!T.glyf) { console.log(file, 'has no glyf table, skipped'); continue; }
  const long = T.head.readInt16BE(50), G = T.maxp.readUInt16BE(4), at = i => long ? T.loca.readUInt32BE(i * 4) : T.loca.readUInt16BE(i * 2) * 2, map = gids(T.cmap), use = new Set([0, ...map.values()]);
  for (const g of use) { const a = at(g); if (at(g + 1) - a > 10 && T.glyf.readInt16BE(a) < 0) for (let p = a + 10, fl = 32; fl & 32;) { fl = T.glyf.readUInt16BE(p); use.add(T.glyf.readUInt16BE(p + 2)); p += 4 + (fl & 1 ? 4 : 2) + (fl & 8 ? 2 : fl & 64 ? 4 : fl & 128 ? 8 : 0); } }
  const parts = [], loca = Buffer.alloc((G + 1) * 4); let pos = 0; for (let g = 0; g < G; g++) { loca.writeUInt32BE(pos, g * 4); if (use.has(g)) { const b = pad(T.glyf.subarray(at(g), at(g + 1))); parts.push(b); pos += b.length; } } loca.writeUInt32BE(pos, G * 4);
  const head = Buffer.from(T.head); head.writeInt16BE(1, 50); head.writeUInt32BE(0, 8); const hm = Buffer.from(T.hmtx), nh = T.hhea.readUInt16BE(34); for (let g = 0; g < nh; g++) if (!use.has(g)) hm.writeUInt32BE(0, g * 4);
  const post = Buffer.from(T.post.subarray(0, 32)); post.writeUInt32BE(0x00030000, 0); const lay = { ...T, glyf: Buffer.concat(parts), loca, head, hmtx: hm, post, cmap: newCmap(map) };
  const tags = KEEP.filter(t => lay[t]), dir = [], body = []; let sfnt = 12 + tags.length * 16;
  // Table checksums live in the unpacked font, which the browser rebuilds, so nothing to write here but lengths. 0xC0 = glyf and loca stored as they are.
  for (const t of tags) { const i = TAGS.indexOf(t), b = lay[t]; dir.push(Buffer.from([(i < 0 ? 63 : i) | (t === 'glyf' || t === 'loca' ? 0xC0 : 0)]), ...(i < 0 ? [Buffer.from(t, 'latin1')] : []), base128(b.length)); body.push(b); /* no padding inside the stream */ sfnt += pad(b).length; }
  const z = zlib.brotliCompressSync(Buffer.concat(body), { params: { [zlib.constants.BROTLI_PARAM_QUALITY]: 11, [zlib.constants.BROTLI_PARAM_MODE]: zlib.constants.BROTLI_MODE_FONT, [zlib.constants.BROTLI_PARAM_LGWIN]: 22 } }), d = Buffer.concat(dir), h = Buffer.alloc(48);
  h.write('wOF2', 0, 'latin1'); h.writeUInt32BE(0x00010000, 4); h.writeUInt32BE(48 + d.length + z.length + (-(48 + d.length + z.length) & 3), 8); h.writeUInt16BE(tags.length, 12); h.writeUInt32BE(sfnt, 16); h.writeUInt32BE(z.length, 20); h.writeUInt16BE(1, 24);
  const out = path.join(here, file.replace('.ttf', '.woff2')); fs.writeFileSync(out, pad(Buffer.concat([h, d, z]))); console.log(path.basename(out), fs.statSync(out).size, 'bytes,', map.size, 'letters', [...want].filter(c => !map.has(c)).map(c => String.fromCodePoint(c)).join(''));
}
for (const f of fs.readdirSync(src).filter(f => f.endsWith('-OFL.txt'))) fs.copyFileSync(path.join(src, f), path.join(here, f));
