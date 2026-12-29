// Turns the raw model Blood writes into the BSM3 file the game loads (docs/MODELS.md): mirrors Z into Unity's left-handed space, turns shells that are
// inside out, welds, cuts long edges where the shade changes, and bakes ambient occlusion, thickness and a number per loose piece into every corner.
//   bakeao in.raw out.bytes [rays]
#include "bsm.h"
typedef struct { V p, n; uint32_t dye; int layer; } Vx;
typedef struct { char name[64]; V pivot; } Nd;
static uint8_t *in; static size_t inN, ip; static const char *NAME = "?";
static void die(const char *m) { fprintf(stderr, "%s: %s\n", NAME, m); exit(1); }
static uint32_t u32(void) { if (ip + 4 > inN) die("the raw file ends too soon"); uint32_t x; memcpy(&x, in + ip, 4); ip += 4; return x; }
static float f32(void) { uint32_t x = u32(); float f; memcpy(&f, &x, 4); return f; }
static void str(char *o, int cap) { uint32_t n = u32(); if (n >= (uint32_t)cap || ip + n > inN) die("bad name"); memcpy(o, in + ip, n); o[n] = 0; ip += n; }

static Vx *vx; static int nv, cv; static uint32_t *ix; static int nt, ct; static uint8_t *tn; // triangles, and the node of each
static Nd node[64]; static int nn; static uint8_t *vnode;
static float *ao, *th; static uint8_t *bad; static Bvh bvh; static float reach, eps, diag; static int floorOn, rays;
static uint32_t *comp; static uint32_t root(uint32_t i) { while (comp[i] != i) i = comp[i] = comp[comp[i]]; return i; }
static int addv(Vx a, int nd) { if (nv == cv) { cv = cv ? cv * 2 : 4096; vx = realloc(vx, cv * sizeof *vx); vnode = realloc(vnode, cv); } vx[nv] = a; vnode[nv] = nd; return nv++; }
static void addt(uint32_t a, uint32_t b, uint32_t c, int nd) { if (nt == ct) { ct = ct ? ct * 2 : 4096; ix = realloc(ix, ct * 12); tn = realloc(tn, ct); } ix[nt * 3] = a; ix[nt * 3 + 1] = b; ix[nt * 3 + 2] = c; tn[nt++] = nd; }

// Open sky over a corner: 1 = open. Hits far away count less. bad = mostly looking at the backs of things: the corner is buried inside something.
static float open_at(V p, V n, int count, uint32_t seed, int *buried) {
    V t, b; frame(n, &t, &b); V o = add(p, mul(n, eps)); float occ = 0; int back = 0; uint32_t s = seed * 2654435761u + 77; float j0 = rnd(&s), j1 = rnd(&s);
    for (int i = 0; i < count; i++) {
        float u = (i + j0) / count, v = i * 0.61803399f + j1; v -= floorf(v); V d = cosdir(n, t, b, u, v); Hit h = {.t = reach}; int hit = trace(&bvh, o, d, &h, 0);
        if (hit && h.back && h.t > eps * 2) back++;
        if (floorOn && d.y < 0 && o.y > 0) { float g = -o.y / d.y; if (g < h.t) h.t = g, hit = 1; }
        if (hit) { float k = 1 - h.t / reach; occ += k * (2 - k) * 0.5f + k * 0.5f; }
    }
    *buried = back * 2 > count; return 1 - occ / count;
}
static float thick_at(V p, V n, uint32_t seed) {
    V m = mul(n, -1), t, b; frame(m, &t, &b); V o = add(p, mul(m, eps)); float sum = 0; uint32_t s = seed * 2246822519u + 5; float j = rnd(&s); enum { K = 24 };
    for (int i = 0; i < K; i++) { float v = i * 0.61803399f + j; v -= floorf(v); Hit h = {.t = 0.2f}; trace(&bvh, o, cosdir(m, t, b, (i + 0.5f) / K, v), &h, 0); sum += h.t; } return sum / K;
}
static void bake1(int c, void *u) { int from = *(int *)u; for (int i = from + c * 64; i < from + c * 64 + 64 && i < nv; i++) { int b; ao[i] = open_at(vx[i].p, vx[i].n, rays, i, &b); bad[i] = b; th[i] = thick_at(vx[i].p, vx[i].n, i); } }
static void bake(int from) { ao = realloc(ao, nv * sizeof *ao + 4); th = realloc(th, nv * sizeof *th + 4); bad = realloc(bad, nv + 1); each((nv - from + 63) / 64, bake1, &from); }
static void build(void) { V *p = malloc(sizeof(V) * (nv + 1)); for (int i = 0; i < nv; i++) p[i] = vx[i].p; bvh_free(&bvh); bvh = bvh_make(p, ix, nt); free(p); }

typedef struct { uint64_t k; float want, err; } Edge; static Edge *eh; static uint32_t em;
static uint32_t *pid; static int npid; // corners in the same place share a number
static Edge *edge(uint32_t a, uint32_t b) { uint32_t p = pid[a], q = pid[b]; if (p > q) { uint32_t t = p; p = q; q = t; } uint64_t k = ((uint64_t)p << 32 | q) + 1; uint32_t h = hash32(p * 31u + q) & em; while (eh[h].k && eh[h].k != k) h = (h + 1) & em; if (!eh[h].k) eh[h].k = k, eh[h].want = -1; return &eh[h]; }
static void places(void) {
    uint32_t m = 1; while (m < (uint32_t)nv * 2 + 2) m <<= 1; int *t = malloc(m * 4); memset(t, 255, m * 4); pid = realloc(pid, nv * 4 + 4); npid = 0; float q = 1 / fmaxf(diag * 2e-6f, 1e-7f);
    for (int i = 0; i < nv; i++) { int64_t x = llroundf(vx[i].p.x * q), y = llroundf(vx[i].p.y * q), z = llroundf(vx[i].p.z * q); uint32_t h = hash32((uint32_t)x * 73856093u ^ (uint32_t)y * 19349663u ^ (uint32_t)z * 83492791u) & (m - 1); while (t[h] >= 0) { V o = vx[t[h]].p; if (llroundf(o.x * q) == x && llroundf(o.y * q) == y && llroundf(o.z * q) == z) break; h = (h + 1) & (m - 1); } if (t[h] < 0) t[h] = i; pid[i] = t[h]; } free(t);
}
static void weld(void) {
    uint32_t m = 1; while (m < (uint32_t)nv * 2 + 2) m <<= 1; int *t = malloc(m * 4), *to = malloc(nv * 4 + 4); memset(t, 255, m * 4); int k = 0;
    for (int i = 0; i < nv; i++) {
        Vx *a = &vx[i]; int qx = lroundf(a->n.x * 500), qy = lroundf(a->n.y * 500), qz = lroundf(a->n.z * 500); uint32_t f[3]; memcpy(f, &a->p, 12); for (int j = 0; j < 3; j++) if (f[j] == 0x80000000u) f[j] = 0;
        uint32_t h = f[0]; h = hash32(h ^ 17) + f[1]; h = hash32(h) + f[2]; h = hash32(h) + a->dye; h = hash32(h) + qx * 7 + qy * 131 + qz * 9176 + a->layer * 77 + vnode[i]; h = hash32(h) & (m - 1);
        while (t[h] >= 0) { Vx *b = &vx[t[h]]; if (b->p.x == a->p.x && b->p.y == a->p.y && b->p.z == a->p.z && b->dye == a->dye && b->layer == a->layer && vnode[t[h]] == vnode[i] && dot(b->n, a->n) > 0.9999f) break; h = (h + 1) & (m - 1); }
        if (t[h] < 0) { t[h] = k; vx[k] = *a; vnode[k] = vnode[i]; to[i] = k++; } else to[i] = t[h];
    }
    nv = k; int o = 0; for (int i = 0; i < nt; i++) { uint32_t a = to[ix[i * 3]], b = to[ix[i * 3 + 1]], c = to[ix[i * 3 + 2]]; if (a == b || b == c || c == a) continue; ix[o * 3] = a; ix[o * 3 + 1] = b; ix[o * 3 + 2] = c; tn[o++] = tn[i]; } nt = o; free(t); free(to);
}
static int down(const void *a, const void *b) { float x = *(float *)a, y = *(float *)b; return x < y ? 1 : x > y ? -1 : 0; }
static V facen(int i) { V a = vx[ix[i * 3]].p; return cross(sub(vx[ix[i * 3 + 1]].p, a), sub(vx[ix[i * 3 + 2]].p, a)); }

// Takes out corners nobody would miss: smooth ones whose removal moves the surface less than `tol` and the paint hardly at all. No corner moves, seams stay.
static float paint(uint32_t a, uint32_t b) { float s = 0; float x = (a >> 24) / 255.f, y = (b >> 24) / 255.f; for (int i = 0; i < 24; i += 8) s = fmaxf(s, fabsf((a >> i & 255) * x - (b >> i & 255) * y) / 255); return fmaxf(s, fabsf(x - y)); }
static void simplify(float tol, int most) {
    typedef struct { float a[10]; } Q; Q *q = calloc(nv, sizeof(Q)); float *dev = calloc(nv, 4); int *first = malloc(nv * 4 + 4), *cnt = malloc(nv * 4 + 4); uint8_t *hold = malloc(nv), *many = malloc(nv); int *fan = 0;
    for (int i = 0; i < nt; i++) { V n = facen(i); if (len(n) < 1e-16f) continue; n = unit(n); float d = -dot(n, vx[ix[i * 3]].p), v[4] = {n.x, n.y, n.z, d}; for (int k = 0; k < 3; k++) { float *a = q[pid[ix[i * 3 + k]]].a; int m = 0; for (int x = 0; x < 4; x++) for (int y = x; y < 4; y++) a[m++] += v[x] * v[y]; } }
    float t2 = tol * tol; for (int pass = 0; pass < 28; pass++) {
        if (pass >= 12) { if (nt <= most) break; t2 *= 1.7f; } int did = 0; memset(cnt, 0, nv * 4); for (int i = 0; i < nt * 3; i++) cnt[pid[ix[i]]]++; int sum = 0; for (int i = 0; i < nv; i++) first[i] = sum, sum += cnt[i], cnt[i] = 0; fan = realloc(fan, sum * 4 + 4); for (int i = 0; i < nt * 3; i++) fan[first[pid[ix[i]]] + cnt[pid[ix[i]]]++] = i;
        memset(hold, 0, nv); memset(many, 0, nv); for (int i = 0; i < nt * 3; i++) { uint32_t *f = &ix[fan[first[pid[ix[i]]]]]; if (*f != ix[i]) many[pid[ix[i]]] = 1; } float lim = t2 * (pass < 12 ? (pass + 1) / 12.f : 1); lim = pass < 12 ? lim * lim / t2 : lim;
        for (int p = 0; p < nv; p++) {
            int c = cnt[p]; if (c < 3 || c > 24 || many[p] || hold[p]) continue; int *f = fan + first[p]; uint32_t nb[24], nx[24]; int ok = 1; // the ring: each neighbour must be left once and entered once
            for (int i = 0; i < c && ok; i++) { int t = f[i] / 3, k = f[i] % 3; nb[i] = ix[t * 3 + (k + 1) % 3]; nx[i] = ix[t * 3 + (k + 2) % 3]; if (hold[pid[nb[i]]]) ok = 0; } for (int i = 0; i < c && ok; i++) { int in = 0; for (int j = 0; j < c; j++) if (nx[j] == nb[i]) in++; if (in != 1) ok = 0; } if (!ok) continue; // the same corner on both sides: no seam runs along this edge
            uint32_t me = ix[f[0]]; V o = vx[me].p; int best = -1; float bc = lim;
            for (int i = 0; i < c; i++) {
                V r = vx[nb[i]].p; float *a = q[p].a, e = a[0] * r.x * r.x + 2 * a[1] * r.x * r.y + 2 * a[2] * r.x * r.z + 2 * a[3] * r.x + a[4] * r.y * r.y + 2 * a[5] * r.y * r.z + 2 * a[6] * r.y + a[7] * r.z * r.z + 2 * a[8] * r.z + a[9]; float d = dev[p] + paint(vx[me].dye, vx[nb[i]].dye); if (d > (pass < 12 ? 0.07f : 0.14f)) continue; e = fabsf(e) + t2 * d; if (e >= bc || dot(vx[me].n, vx[nb[i]].n) < (pass < 12 ? 0.92f : 0.80f)) continue; int good = 1;
                for (int j = 0; j < c && good; j++) { if (nb[j] == nb[i] || nx[j] == nb[i]) continue; V u = vx[nb[j]].p, w = vx[nx[j]].p, n0 = cross(sub(u, o), sub(w, o)), n1 = cross(sub(u, r), sub(w, r)); float l0 = len(n0), l1 = len(n1); if (l1 < 1e-16f || dot(n0, n1) < (pass < 12 ? 0.975f : 0.94f) * l0 * l1) good = 0; else { float m = fmaxf(len(sub(u, r)), fmaxf(len(sub(w, r)), len(sub(u, w)))); if (l1 < m * m * 0.02f) good = 0; } }
                if (good) best = i, bc = e;
            }
            if (best < 0) continue; uint32_t to = nb[best]; hold[p] = 1; for (int i = 0; i < c; i++) hold[pid[nb[i]]] = 1; for (int i = 0; i < c; i++) ix[f[i]] = to; for (int k = 0; k < 10; k++) q[pid[to]].a[k] += q[p].a[k]; dev[pid[to]] = fmaxf(dev[pid[to]], dev[p] + paint(vx[me].dye, vx[to].dye)); did++;
        }
        int o = 0; for (int i = 0; i < nt; i++) { uint32_t a = ix[i * 3], b = ix[i * 3 + 1], c = ix[i * 3 + 2]; if (a == b || b == c || c == a) continue; ix[o * 3] = a; ix[o * 3 + 1] = b; ix[o * 3 + 2] = c; tn[o++] = tn[i]; } nt = o; if (!did && pass >= 12 && t2 > tol * tol * 60) break;
    }
    int *to = malloc(nv * 4 + 4), k = 0; memset(to, 255, nv * 4); for (int i = 0; i < nt * 3; i++) if (to[ix[i]] < 0) to[ix[i]] = 0; for (int i = 0; i < nv; i++) if (to[i] == 0) { vx[k] = vx[i]; vnode[k] = vnode[i]; to[i] = k++; } for (int i = 0; i < nt * 3; i++) ix[i] = to[ix[i]]; nv = k; free(to); free(q); free(dev); free(first); free(cnt); free(hold); free(many); free(fan);
}
#define N10(a) (int16_t)(lroundf((a) * 511) * 64)
static uint8_t *out; static size_t on, oc; static void w(const void *p, size_t n) { if (on + n > oc) { oc = (on + n) * 2; out = realloc(out, oc); } memcpy(out + on, p, n); on += n; }
static void wu(uint32_t x) { w(&x, 4); } static void wv(V a) { w(&a, 12); }
static uint32_t lerp8(uint32_t a, uint32_t b) { uint32_t r = 0; for (int i = 0; i < 32; i += 8) r |= (((a >> i & 255) + (b >> i & 255) + 1) >> 1) << i; return r; }

int main(int c, char **v) {
    if (c < 3) { fprintf(stderr, "bakeao in.raw out.bytes [rays]\n"); return 2; }
    char nm[128]; char *s = strrchr(v[1], '/'); snprintf(nm, sizeof nm, "%s", s ? s + 1 : v[1]); if ((s = strrchr(nm, '.'))) *s = 0; NAME = nm; rays = c > 3 ? atoi(v[3]) : 96;
    FILE *f = fopen(v[1], "rb"); if (!f) die("no raw file"); fseek(f, 0, SEEK_END); inN = ftell(f); rewind(f); in = malloc(inN + 1); if (fread(in, 1, inN, f) != inN) die("cannot read"); fclose(f);
    char t[128], mat[128]; str(t, 128); if (strcmp(t, "BSMR")) die("not a raw model"); int parts = u32(); strcpy(node[0].name, "main"); nn = 1; int odd = 0, nans = 0;
    for (int p = 0; p < parts; p++) {
        str(t, 128); str(mat, 128); int l = layer_of(mat); if (l < 0) { fprintf(stderr, "%s: no material layer called \"%s\"\n", NAME, mat); return 1; }
        int nd = 0; if (t[0] == '~') { for (nd = 1; nd < nn && strcmp(node[nd].name, t); nd++) ; if (nd == nn) { if (nn == 64) die("too many nodes"); snprintf(node[nn++].name, 64, "%s", t); } }
        int base = nv, k = u32(); for (int i = 0; i < k; i++) { Vx a; a.p.x = f32(); a.p.y = f32(); a.p.z = -f32(); a.n.x = f32(); a.n.y = f32(); a.n.z = -f32(); a.dye = u32(); a.layer = l; if (!isfinite(a.p.x + a.p.y + a.p.z)) a.p = V3(0, 0, 0), nans++; if (!isfinite(a.n.x + a.n.y + a.n.z) || len(a.n) < 0.1f) a.n = V3(0, 0, 0); else a.n = unit(a.n); uint32_t d = a.dye; a.dye = (d & 0xFF00FF00u) | (d >> 16 & 255) | (d & 255) << 16; addv(a, nd); }
        k = u32() / 3; for (int i = 0; i < k; i++) { uint32_t a = base + u32(), b = base + u32(), q = base + u32(); if (a >= (uint32_t)nv || b >= (uint32_t)nv || q >= (uint32_t)nv) die("index out of range"); addt(a, q, b, nd); }
    }
    if (ip + 4 <= inN) { int k = u32(); while (k--) { str(t, 128); V p; p.x = f32(); p.y = f32(); p.z = -f32(); int f = 0; for (int i = 1; i < nn; i++) if (!strcmp(node[i].name, t)) node[i].pivot = p, f = 1; if (!f) fprintf(stderr, "%s: pivot for \"%s\", but it has no parts\n", NAME, t); } }
    if (!nt) die("no triangles"); int hang = 0; if (ip + 4 <= inN) hang = u32();
    V lo = V3(1e30f, 1e30f, 1e30f), hi = mul(lo, -1); for (int i = 0; i < nv; i++) lo = vmin(lo, vx[i].p), hi = vmax(hi, vx[i].p); diag = len(sub(hi, lo)); eps = fmaxf(diag * 2e-5f, 2e-5f); reach = diag < 4 ? diag * 0.3f : 1.2f + (diag - 4) * 0.1f;
    static const char *air[] = {"pipe", "shelf", "rafter", "lampcage", "bunting", "airship", "jar", "sign", "orrery_", 0}; floorOn = !hang && lo.y > -0.25f * (hi.y - lo.y) - 0.01f && strncmp(NAME, "t_", 2); for (int i = 0; air[i]; i++) if (!strcmp(NAME, air[i])) floorOn = 0;
    int raw = nt; weld(); places(); build();
    // shells drawn inside out: when most of a loose piece looks into itself, turn it
    comp = malloc(nv * 4 + 4); for (int i = 0; i < nv; i++) comp[i] = pid[i]; for (int i = 0; i < nt; i++) { uint32_t a = root(ix[i * 3]), b = root(ix[i * 3 + 1]); comp[a] = b; a = root(ix[i * 3 + 2]); comp[a] = root(b); }
    for (int i = 0; i < nt; i++) { V n = facen(i), m = add(vx[ix[i * 3]].n, add(vx[ix[i * 3 + 1]].n, vx[ix[i * 3 + 2]].n)); if (dot(n, m) < -0.2f * len(n) * len(m)) { odd++; } }
    // a patch = faces joined over edges they walk in opposite directions, so a lid put on the wrong way round is judged by itself
    uint32_t *patch = malloc(nt * 4 + 4); uint8_t *gaps = calloc(nt + 1, 1); { em = 1; while (em < (uint32_t)nt * 6 + 16) em <<= 1; int *own = malloc(em * 4); uint8_t *dir = calloc(em, 1), *both = calloc(em, 1); eh = calloc(em, sizeof *eh); em--; comp = realloc(comp, (nt > nv ? nt : nv) * 4 + 4); for (int i = 0; i < nt; i++) comp[i] = i;
        for (int i = 0; i < nt; i++) for (int k = 0; k < 3; k++) { uint32_t a = ix[i * 3 + k], b = ix[i * 3 + (k + 1) % 3]; if (pid[a] == pid[b]) continue; Edge *e = edge(a, b); int h = e - eh, d = pid[a] < pid[b] ? 1 : 2; if (e->want < 0) e->want = 1, own[h] = i, dir[h] = d; else if (dir[h] != d) { both[h] = 1; uint32_t x = root(i), y = root(own[h]); comp[x] = y; } } for (int i = 0; i < nt; i++) patch[i] = root(i); for (int i = 0; i < nt; i++) for (int k = 0; k < 3; k++) { uint32_t a = ix[i * 3 + k], b = ix[i * 3 + (k + 1) % 3]; if (pid[a] != pid[b] && !both[edge(a, b) - eh]) gaps[patch[i]] = 1; } free(own); free(dir); free(eh); free(both); }
    // a patch with no open edge and a negative volume is inside out
    float *vol = calloc(nt + 1, 4); for (int i = 0; i < nt; i++) vol[patch[i]] += dot(vx[ix[i * 3]].p, cross(vx[ix[i * 3 + 1]].p, vx[ix[i * 3 + 2]].p)); int turned = 0;
    for (int i = 0; i < nt; i++) if (!gaps[patch[i]] && vol[patch[i]] < 0) { turned++; uint32_t q[3]; for (int k = 0; k < 3; k++) { Vx x = vx[ix[i * 3 + k]]; x.n = mul(x.n, -1); q[k] = addv(x, tn[i]); } ix[i * 3] = q[0]; ix[i * 3 + 1] = q[2]; ix[i * 3 + 2] = q[1]; }
    // normals that point the other way than the face they belong to follow the face
    for (int i = 0; i < nt; i++) { V n = unit(facen(i)); for (int k = 0; k < 3; k++) { Vx *a = &vx[ix[i * 3 + k]]; if (dot(a->n, a->n) < 0.5f) a->n = n; else if (dot(a->n, n) < -0.35f) { Vx b = *a; b.n = n; ix[i * 3 + k] = addv(b, tn[i]); } } }
    char *mx = getenv("OGB_MAX"), *tl = getenv("OGB_TOL"); static const char *hero[] = {"workshop", "furnace", "bench", "fallenmoon", "craterfloor", "cobbles", 0}; int most = mx ? atoi(mx) : 26000; if (!mx) for (int i = 0; hero[i]; i++) if (!strcmp(hero[i], NAME)) most = 45000;
    places(); weld(); places(); if (most) simplify(diag * (tl ? atof(tl) : 0.0003f), most);
    if (c < 4 && nv > 20000) rays = 64; int start = nt; weld(); places(); build(); bake(0);
    // cut long edges where the shade in the middle is not the middle of the shades
    for (int pass = 0; pass < 4; pass++) {
        float most = diag * (pass < 2 ? 0.02f : 0.012f); int room = (int)(start * 0.35f) + 2500 - (nt - start); if (room < 200) break; em = 1; while (em < (uint32_t)nt * 6 + 16) em <<= 1; eh = calloc(em, sizeof *eh); em--; int cuts = 0, was = nv;
        typedef struct { int a, b; Edge *e; } Q; Q *q = malloc(sizeof(Q) * (nt * 3 + 1)); int nq = 0;
        for (int i = 0; i < nt; i++) for (int k = 0; k < 3; k++) { int a = ix[i * 3 + k], b = ix[i * 3 + (k + 1) % 3]; if (len(sub(vx[a].p, vx[b].p)) < most) continue; Edge *e = edge(a, b); V n = add(vx[a].n, vx[b].n); if (len(n) < 0.3f) continue; q[nq++] = (Q){a, b, e}; int bu; float o = open_at(mul(add(vx[a].p, vx[b].p), 0.5f), unit(n), 14, i, &bu); if (bu && bad[a] && bad[b]) continue; float m = (ao[a] + ao[b]) * 0.5f; float er = (bad[a] != bad[b] ? 0.4f : fabsf(o - m)) * sqrtf(len(sub(vx[a].p, vx[b].p)) / diag); if (er > e->err && (fabsf(o - m) > 0.13f || bad[a] != bad[b])) e->err = er; }
        float *er = malloc(nq * 4 + 4); int ne = 0; for (int i = 0; i < nq; i++) if (q[i].e->err > 0 && q[i].e->want < 0) er[ne++] = q[i].e->err, q[i].e->want = 0; qsort(er, ne, 4, down); float least = ne > room / 2 ? er[room / 2] : 0; free(er); for (int i = 0; i < nq; i++) if (q[i].e->want == 0 && q[i].e->err > least) q[i].e->want = 1, cuts++;
        free(q); if (!cuts) { free(eh); break; }
        int old = nt; for (int i = 0; i < old; i++) {
            uint32_t a[3] = {ix[i * 3], ix[i * 3 + 1], ix[i * 3 + 2]}; int m[3], n = 0; for (int k = 0; k < 3; k++) { int p = a[k], r = a[(k + 1) % 3]; m[k] = -1; if (len(sub(vx[p].p, vx[r].p)) < most * 0.999f || edge(p, r)->want <= 0) continue; Vx x = vx[p]; x.p = mul(add(vx[p].p, vx[r].p), 0.5f); x.n = unit(add(vx[p].n, vx[r].n)); x.dye = lerp8(vx[p].dye, vx[r].dye); m[k] = addv(x, tn[i]); n++; }
            if (!n) continue; uint32_t *o = ix + i * 3; int d = tn[i];
#define SET(x, y, z) (o[0] = x, o[1] = y, o[2] = z)
            if (n == 3) { SET(m[0], m[1], m[2]); addt(a[0], m[0], m[2], d); addt(m[0], a[1], m[1], d); addt(m[2], m[1], a[2], d); }
            else for (int k = 0; k < 3; k++) { int j = (k + 1) % 3, l = (k + 2) % 3; if (n == 1 && m[k] >= 0) { SET(a[k], m[k], a[l]); addt(m[k], a[j], a[l], d); break; } if (n == 2 && m[k] < 0) { SET(a[l], m[l], m[j]); addt(a[k], a[j], m[j], d); addt(a[k], m[j], m[l], d); break; } }
        }
        free(eh); weld(); places(); bake(was);
    }
    // buried corners take the shade of their neighbours that can see out
    for (int pass = 0; pass < 12; pass++) { float *sum = calloc(nv, 4); int *cnt = calloc(nv, 4), left = 0; for (int i = 0; i < nt; i++) for (int k = 0; k < 3; k++) { int a = ix[i * 3 + k]; for (int j = 1; j < 3; j++) { int b = ix[i * 3 + (k + j) % 3]; if (bad[a] && !bad[b]) sum[a] += ao[b], cnt[a]++; } } for (int i = 0; i < nv; i++) if (cnt[i]) ao[i] = sum[i] / cnt[i], bad[i] = 0, left++; free(sum); free(cnt); if (!left) break; }
    comp = realloc(comp, nv * 4 + 4); for (int i = 0; i < nv; i++) comp[i] = pid[i]; for (int i = 0; i < nt; i++) { uint32_t a = root(ix[i * 3]), b = root(ix[i * 3 + 1]); comp[a] = b; a = root(ix[i * 3 + 2]); comp[a] = root(b); }
    int pieces = 0; for (int i = 0; i < nv; i++) if (root(i) == (uint32_t)i) pieces++;
    lo = V3(1e30f, 1e30f, 1e30f), hi = mul(lo, -1); for (int i = 0; i < nv; i++) lo = vmin(lo, vx[i].p), hi = vmax(hi, vx[i].p);
    // small steps cost nothing to look at and halve the download: positions on a fine binary grid, normals to 10 bits, paint to 6
    float step = 1; while (step > diag / 24000) step *= 0.5f; while (step * 2 <= diag / 24000) step *= 2;
#define SNAP(a) (roundf((a) / step) * step)
    for (int i = 0; i < nv; i++) vx[i].p = V3(SNAP(vx[i].p.x), SNAP(vx[i].p.y), SNAP(vx[i].p.z)); for (int i = 0; i < nn; i++) node[i].pivot = V3(SNAP(node[i].pivot.x), SNAP(node[i].pivot.y), SNAP(node[i].pivot.z));
    w("BSM3", 4); wu(3); wv(lo); wv(hi); wu(nn); int *to = malloc(nv * 4 + 4), *lst = malloc(nv * 4 + 4);
    for (int d = 0; d < nn; d++) {
        int k = 0, m = 0; for (int i = 0; i < nv; i++) to[i] = -1; for (int i = 0; i < nt; i++) if (tn[i] == d) { m++; for (int j = 0; j < 3; j++) { int a = ix[i * 3 + j]; if (to[a] < 0) to[a] = k, lst[k++] = a; } }
        V l = V3(1e30f, 1e30f, 1e30f), h = mul(l, -1), pv = node[d].pivot; for (int i = 0; i < k; i++) { V q = sub(vx[lst[i]].p, pv); l = vmin(l, q); h = vmax(h, q); } if (!k) l = h = V3(0, 0, 0);
        int L = strlen(node[d].name); wu(L); w(node[d].name, L); wv(pv); wv(l); wv(h); wu(k);
        for (int i = 0; i < k; i++) { int a = lst[i]; Vx *x = &vx[a]; wv(sub(x->p, pv)); int16_t q[4] = {N10(x->n.x), N10(x->n.y), N10(x->n.z), 0}; w(q, 8); uint32_t dy = x->dye; if (dy >> 24 == 0) dy = 0; for (int j = 0; j < 4; j++) { uint32_t e = dy >> j * 8 & 255; e = (e * 63 + 127) / 255 * 255 / 63; w(&e, 1); } uint32_t r = root(a); V at = vx[r].p; uint32_t id = hash32((uint32_t)(int)lroundf(at.x * 977) * 31u + (uint32_t)(int)lroundf(at.y * 977) * 1009u + (uint32_t)(int)lroundf(at.z * 977) + r * 0u); uint8_t b[4] = {(uint8_t)x->layer, (uint8_t)(lroundf(sat(ao[a]) * 63) * 255 / 63), (uint8_t)(lroundf(sqrtf(sat(th[a] / 0.2f)) * 31) * 255 / 31), (uint8_t)(id & 255)}; w(b, 4); }
        wu(m * 3); for (int i = 0; i < nt; i++) if (tn[i] == d) for (int j = 0; j < 3; j++) { uint32_t a = to[ix[i * 3 + j]]; if (k > 65535) wu(a); else { uint16_t s = a; w(&s, 2); } } if (k <= 65535 && (m & 1)) { uint16_t z = 0; w(&z, 2); }
    }
    char tmp[4096]; snprintf(tmp, sizeof tmp, "%s.tmp", v[1]); f = fopen(tmp, "wb"); if (!f || fwrite(out, 1, on, f) != on) die("cannot write"); fclose(f);
    if (rename(tmp, v[2])) { f = fopen(v[2], "wb"); if (!f || fwrite(out, 1, on, f) != on) die("cannot write the model"); fclose(f); remove(tmp); } // in one go: nobody ever reads half a model
    V sz = sub(hi, lo); double m = 0; for (int i = 0; i < nv; i++) m += ao[i];
    printf("%-14s %6d tris (%d drawn) %6d corners %4d pieces  %.2f x %.2f x %.2f m  y %.2f..%.2f  ao %.2f%s", NAME, nt, raw, nv, pieces, sz.x, sz.y, sz.z, lo.y, hi.y, m / nv, floorOn ? "" : " hangs"); for (int i = 1; i < nn; i++) printf(" %s", node[i].name); if (turned) printf("  [turned %d inside-out faces]", turned); if (odd > nt / 50) printf("  [%d normals against their faces]", odd); if (nans) printf("  [%d NaN corners]", nans); printf("\n"); return 0;
}
