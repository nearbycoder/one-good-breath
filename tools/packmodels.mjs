#!/usr/bin/env node
// Packs the baked models for the road:   node tools/packmodels.mjs [folder, default unity/Assets/OGB/Resources/Models]     BSM3 -> BSM4, in place; files already packed are left alone.
// BSM4: "BSM4", int32 length of the body once unpacked, then the body, deflated. The body is BSM3 from its box on, with every mesh turned into differences and laid out byte by byte:
//   positions as whole steps of the mesh's own box (10 to 16 bits, a step never above .2 mm unless 16 bits are not enough), normals in 10 bits, colours and marks exactly, indices as differences.
import fs from 'fs'; import path from 'path'; import zlib from 'zlib'; import { fileURLToPath } from 'url';
const D = process.argv[2] ?? path.join(path.dirname(fileURLToPath(import.meta.url)), '../unity/Assets/OGB/Resources/Models'); let was = 0, now = 0, n = 0, worst = 0;
const zig = d => d < 0 ? -2 * d - 1 : 2 * d, i32 = v => { const b = Buffer.alloc(4); b.writeInt32LE(v); return b; };
// one column after the other; in every column first all low bytes, then all high ones
const planes = (get, cols, nv, bits) => { const two = bits > 8, r = Buffer.alloc(nv * cols * (two ? 2 : 1)), M = 1 << bits; let o = 0; for (let c = 0; c < cols; c++) { let p = 0; for (let i = 0; i < nv; i++) { const x = get(i, c); let d = (x - p) & (M - 1); if (d >= M / 2) d -= M; p = x; const z = zig(d); r[o + i] = z & 255; if (two) r[o + nv + i] = z >> 8; } o += two ? nv * 2 : nv; } return r; };
for (const f of fs.readdirSync(D).filter(f => f.endsWith('.bytes'))) {
  const b = fs.readFileSync(path.join(D, f)); if (b.toString('latin1', 0, 4) !== 'BSM3') continue; let o = 32; const out = [b.subarray(8, 36)], nodes = b.readInt32LE(o); o += 4;
  for (let k = 0; k < nodes; k++) {
    const head = o; o += 4 + b.readInt32LE(o) + 12; const lo = [0, 4, 8].map(q => b.readFloatLE(o + q)), hi = [12, 16, 20].map(q => b.readFloatLE(o + q)); o += 24; const nv = b.readInt32LE(o); o += 4; const v = o; o += nv * 28; const ni = b.readInt32LE(o); o += 4; const w = nv > 65535 ? 4 : 2, x = o; o += (ni * w + 3) & ~3;
    out.push(b.subarray(head, v), i32(ni)); if (!nv) continue; const at = (i, c) => b.readFloatLE(v + i * 28 + c * 4); for (let i = 0; i < nv; i++) for (let c = 0; c < 3; c++) { lo[c] = Math.min(lo[c], at(i, c)); hi[c] = Math.max(hi[c], at(i, c)); }
    const span = Math.max(...hi.map((h, c) => h - lo[c]), 1e-6), bits = Math.min(16, Math.max(10, Math.ceil(Math.log2(span / .0002 + 1)))), top = (1 << bits) - 1; worst = Math.max(worst, span / top / 2);
    const box = Buffer.alloc(20); lo.forEach((l, c) => box.writeFloatLE(l, c * 4)); box.writeFloatLE(span, 12); box.writeInt32LE(bits, 16); out.push(box);
    out.push(planes((i, c) => Math.round((at(i, c) - lo[c]) / span * top), 3, nv, bits), planes((i, c) => Math.round(b.readInt16LE(v + i * 28 + 12 + c * 2) / 32767 * 511) & 1023, 3, nv, 10), planes(i => b.readUInt16LE(v + i * 28 + 18), 1, nv, 16), planes((i, c) => b[v + i * 28 + 20 + c], 8, nv, 8));
    const ix = Buffer.alloc(ni * 3); let p = 0; for (let i = 0; i < ni; i++) { const q = w === 4 ? b.readUInt32LE(x + i * 4) : b.readUInt16LE(x + i * 2), z = zig(q - p); p = q; ix[i] = z & 255; ix[ni + i] = z >> 8 & 255; ix[2 * ni + i] = z >> 16; } out.push(ix);
  }
  const body = Buffer.concat(out), z = zlib.deflateRawSync(body, { level: 9 }), all = Buffer.concat([Buffer.from('BSM4'), i32(body.length), z]); fs.writeFileSync(path.join(D, f), all); was += b.length; now += all.length; n++;
}
console.log(`packmodels: ${n} models, ${(was / 1e6).toFixed(1)} MB -> ${(now / 1e6).toFixed(1)} MB, worst step ${(worst * 1000).toFixed(2)} mm`);
