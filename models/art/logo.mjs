// Builds the One Good Breath wordmark as outlines: Young Serif (SIL OFL), with the first O blown on a pipe.
// usage: node logo.mjs <opentype.js folder> <YoungSerif-Regular.ttf> <out folder>
import fs from 'fs';
import { createRequire } from 'module';
const [, , otDir, ttf, outDir] = process.argv;
const opentype = createRequire(import.meta.url)(otDir);
const font = opentype.loadSync(ttf), U = font.unitsPerEm;
const f = (n) => (Math.round(n * 10) / 10).toString();

/** Outline a word; returns the path data, its advance width and per-glyph boxes. */
function word(t, x, y, size, ls = 0) {
  const gs = font.stringToGlyphs(t); let d = '', cx = x; const box = [];
  gs.forEach((g, i) => {
    const p = g.getPath(cx, y, size); d += p.toPathData(1); box.push(p.getBoundingBox());
    cx += (g.advanceWidth * size) / U + ls;
    if (gs[i + 1]) cx += (font.getKerningValue(g, gs[i + 1]) * size) / U;
  });
  return { d, end: cx - ls, box };
}

/** The bubble O and its pipe. c centre, r radius, angle of the pipe in degrees above horizontal. */
function bubble(cx, cy, r, len, deg, mono) {
  const a = (-deg * Math.PI) / 180, ux = Math.cos(a), uy = Math.sin(a);
  const at = (d, s = 0) => [cx + ux * d - uy * s, cy + uy * d + ux * s];
  const poly = (pts) => 'M' + pts.map((p) => p.map(f).join(' ')).join('L') + 'Z';
  const w = r * 0.052;
  // Neck: the glass runs up the pipe.
  const n = [at(r * 0.93, -r * 0.34), at(r * 1.06, -r * 0.17), at(r * 1.22, -w * 1.7), at(r * 1.22, w * 1.7), at(r * 1.06, r * 0.17), at(r * 0.93, r * 0.34)];
  const neck = `M${f(n[0][0])} ${f(n[0][1])}Q${f(n[1][0])} ${f(n[1][1])} ${f(n[2][0])} ${f(n[2][1])}L${f(n[3][0])} ${f(n[3][1])}Q${f(n[4][0])} ${f(n[4][1])} ${f(n[5][0])} ${f(n[5][1])}Z`;
  const pipe = poly([at(r * 1.16, -w), at(len * 0.62, -w), at(len * 0.62, -w * 1.75), at(len * 0.90, -w * 1.75), at(len * 0.90, -w), at(len, -w * 0.8), at(len, w * 0.8), at(len * 0.90, w), at(len * 0.90, w * 1.75), at(len * 0.62, w * 1.75), at(len * 0.62, w), at(r * 1.16, w)]);
  const arc = (rad, a0, a1, t0, t1, tilt = 0) => { // crescent highlight between two angles, thickness swelling in the middle
    const o = [], q = [], N = 26;
    for (let i = 0; i <= N; i++) { const t = i / N, g = ((a0 + (a1 - a0) * t) * Math.PI) / 180, th = t0 + (t1 - t0) * Math.sin(Math.PI * t);
      o.push([cx + Math.cos(g) * (rad + th / 2), cy + Math.sin(g) * (rad + th / 2)]); q.unshift([cx + Math.cos(g) * (rad - th / 2), cy + Math.sin(g) * (rad - th / 2)]); }
    return poly([...o, ...q]);
  };
  if (mono) {
    // One colour: a ring that is thicker low down, like settled glass, with a highlight cut out of it.
    const ir = r * 0.70, icy = cy - r * 0.045;
    const ring = `M${f(cx - r)} ${f(cy)}a${f(r)} ${f(r)} 0 1 0 ${f(2 * r)} 0a${f(r)} ${f(r)} 0 1 0 ${f(-2 * r)} 0Z` +
      `M${f(cx - ir)} ${f(icy)}a${f(ir)} ${f(ir)} 0 1 1 ${f(2 * ir)} 0a${f(ir)} ${f(ir)} 0 1 1 ${f(-2 * ir)} 0Z`;
    return `<path fill-rule="evenodd" d="${ring}"/><path d="${neck}"/><path d="${pipe}"/><path d="${arc(r * 0.52, 178, 262, r * 0.01, r * 0.085)}"/>`;
  }

  return `<circle cx="${f(cx + ux * r * 0.5)}" cy="${f(cy + uy * r * 0.5)}" r="${f(r * 1.5)}" fill="url(#halo)"/>
<path d="${pipe}" fill="url(#iron)"/>
<circle cx="${f(cx)}" cy="${f(cy)}" r="${f(r)}" fill="url(#body)"/>
<circle cx="${f(cx)}" cy="${f(cy)}" r="${f(r)}" fill="url(#rim)"/>
<circle cx="${f(cx)}" cy="${f(cy)}" r="${f(r)}" fill="url(#heat)"/>
<path d="${neck}" fill="url(#neckg)"/>
<path d="${arc(r * 0.80, 182, 262, r * 0.01, r * 0.10)}" fill="#fff" fill-opacity=".92"/>
<path d="${arc(r * 0.80, 168, 175, r * 0.02, r * 0.055)}" fill="#fff" fill-opacity=".75"/>
<path d="${arc(r * 0.86, 28, 118, r * 0.01, r * 0.075)}" fill="#ffd9a0" fill-opacity=".85"/>
<path d="${arc(r * 0.965, 60, 200, r * 0.01, r * 0.035)}" fill="#bfe3ff" fill-opacity=".7"/>
<circle cx="${f(cx - r * 0.18)}" cy="${f(cy + r * 0.30)}" r="${f(r * 0.035)}" fill="#fff" fill-opacity=".55"/>
<circle cx="${f(cx - r * 0.05)}" cy="${f(cy + r * 0.40)}" r="${f(r * 0.020)}" fill="#fff" fill-opacity=".55"/>`.replace(/\n/g, '');
}

function defs(cx, cy, r, len, deg, w) {
  const a = (-deg * Math.PI) / 180, ux = Math.cos(a), uy = Math.sin(a), hx = cx + ux * r, hy = cy + uy * r;
  const g = (id, x, y, rad, stops) => `<radialGradient id="${id}" gradientUnits="userSpaceOnUse" cx="${f(x)}" cy="${f(y)}" r="${f(rad)}">${stops.map(([o, c, al = 1]) => `<stop offset="${o}" stop-color="${c}" stop-opacity="${al}"/>`).join('')}</radialGradient>`;
  return '<defs>' +
    g('halo', cx + ux * r * 0.5, cy + uy * r * 0.5, r * 1.5, [[0, '#ff9a3c', 0.34], [0.55, '#ff7a1e', 0.12], [1, '#ff6a10', 0]]) +
    g('body', cx - r * 0.1, cy + r * 0.12, r * 1.1, [[0, '#9fd0ff', 0.10], [0.55, '#3d86e8', 0.22], [0.80, '#1f5fd6', 0.70], [1, '#0d3aa8', 0.95]]) +
    g('rim', cx, cy, r, [[0, '#8ecbff', 0], [0.90, '#6fb4ff', 0], [0.97, '#a9d8ff', 0.65], [1, '#d6eeff', 0.9]]) +
    g('heat', hx, hy, r * 1.25, [[0, '#fff3c8', 1], [0.16, '#ffc65a', 1], [0.36, '#ff8a22', 0.95], [0.62, '#e0480c', 0.55], [1, '#7a1a00', 0]]) +
    `<linearGradient id="neckg" gradientUnits="userSpaceOnUse" x1="${f(cx + ux * r * 0.9)}" y1="${f(cy + uy * r * 0.9)}" x2="${f(cx + ux * r * 1.25)}" y2="${f(cy + uy * r * 1.25)}"><stop offset="0" stop-color="#fff6d6"/><stop offset="1" stop-color="#ffb545"/></linearGradient>` +
    `<linearGradient id="iron" gradientUnits="userSpaceOnUse" x1="${f(cx + ux * r * 1.15)}" y1="${f(cy + uy * r * 1.15)}" x2="${f(cx + ux * len)}" y2="${f(cy + uy * len)}"><stop offset="0" stop-color="#ffb84a"/><stop offset=".12" stop-color="#e2611a"/><stop offset=".34" stop-color="#8a5a48"/><stop offset=".55" stop-color="#a9aab0"/><stop offset="1" stop-color="#e8e2d6"/></linearGradient>` +
    g('ink', cx + r * 0.4, cy, w * 0.72, [[0, '#ffc98a'], [0.20, '#ffe3bd'], [0.45, '#f7efe2'], [1, '#e3e8ec']]) + '</defs>';
}

function build(name, stacked, ink) {
  const S = 300, r = 124, cx = 134, cy = 137, deg = 34, len = 470;
  const ne = word('ne', 0, 250, S); // measure, then place beside the bubble
  const nx = cx + r + 26 - ne.box[0].x1; const w1 = word('ne', nx, 250, S);
  const gd = word('Good', 0, 250, S); const gx = w1.box[1].x2 + 78 - gd.box[0].x1; const w2 = word('Good', gx, 250, S);
  let right = w2.box[3].x2, d = w1.d + w2.d, bottom = 262;
  if (stacked) {
    const b = word('Breath', 0, 0, 1000); const size = (1000 * (right - 14)) / (b.box[5].x2 - b.box[0].x1);
    const y = 250 + 62 + (font.tables.os2.sCapHeight / U) * size * 1.02;
    const w3 = word('Breath', 14 - (b.box[0].x1 * size) / 1000, y, size); d += w3.d; bottom = y + 12; right = Math.max(right, w3.box[5].x2);
  } else {
    const b = word('Breath', 0, 250, S); const w3 = word('Breath', right + 78 - b.box[0].x1, 250, S); d += w3.d; right = w3.box[5].x2;
  }
  const pad = 40, top = -134, W = right + pad, H = bottom - top + 26;
  const mono = !!ink;
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="${f(-pad)} ${top} ${f(W + pad)} ${f(H)}" width="${f(W + pad)}" height="${f(H)}" role="img" aria-label="One Good Breath"><title>One Good Breath</title>` +
    (mono ? `<g fill="${ink}">${bubble(cx, cy, r, len, deg, true)}<path d="${d}"/></g>` : `${defs(cx, cy, r, len, deg, right)}<path d="${d}" fill="url(#ink)"/>${bubble(cx, cy, r, len, deg, false)}`) + '</svg>\n';
  fs.writeFileSync(`${outDir}/${name}.svg`, svg);
}
build('logo', true); build('logo-wide', false);
build('logo-mono', true, '#ffffff'); build('logo-wide-mono', false, '#ffffff'); build('logo-ink', true, '#14161c');
