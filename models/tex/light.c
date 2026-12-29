// Light, the quick way: the same physics as light.blood (bent rays counted on the floor, and a small path tracer), in plain C because the machine had minutes and not hours.
//   gcc -O3 -march=native -ffast-math -fopenmp light.c -o light -lm && ./light <out folder> caustic glass studio night
// Writes raw RGBA files; build.sh turns them into PNG.
#include <math.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#define TAU 6.2831853f
typedef struct { float x, y, z; } V;
static inline V v3(float x, float y, float z) { return (V){x, y, z}; }
static inline V add(V a, V b) { return v3(a.x + b.x, a.y + b.y, a.z + b.z); }
static inline V sub(V a, V b) { return v3(a.x - b.x, a.y - b.y, a.z - b.z); }
static inline V mul(V a, float k) { return v3(a.x * k, a.y * k, a.z * k); }
static inline V times(V a, V b) { return v3(a.x * b.x, a.y * b.y, a.z * b.z); }
static inline float dot(V a, V b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
static inline V cross(V a, V b) { return v3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x); }
static inline V unit(V a) { return mul(a, 1.f / sqrtf(dot(a, a) + 1e-20f)); }
static inline float lum(V a) { return a.x * .2126f + a.y * .7152f + a.z * .0722f; }
static inline float cl(float x) { return x < 0 ? 0 : x > 1 ? 1 : x; }
static inline float mx(float a, float b) { return a > b ? a : b; }
static inline float mn(float a, float b) { return a < b ? a : b; }
static inline float mix(float a, float b, float t) { return a + (b - a) * t; }
static inline V mixv(V a, V b, float t) { t = cl(t); return add(mul(a, 1 - t), mul(b, t)); }
static inline float st(float a, float b, float x) { float t = cl((x - a) / (b - a)); return t * t * (3 - 2 * t); }
static inline float fr(float x) { return x - floorf(x); }
static inline float sq(float x) { return x > 0 ? sqrtf(x) : 0; }
static inline uint32_t hs(int x, int y, uint32_t s) { uint32_t h = (uint32_t)x * 0x8DA6B343u ^ (uint32_t)y * 0xD8163841u ^ s * 0x9E3779B1u; h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; return h ^ h >> 15; }
static inline float un(uint32_t h) { return (float)(h >> 8) * 5.9604645e-8f; }
static inline float pick(uint32_t id, uint32_t k) { uint32_t h = (id ^ k * 0x9E3779B9u) * 0x85EBCA6Bu, g = (h ^ h >> 13) * 0xC2B2AE35u; return un(g ^ g >> 16); }
static inline int wr(int i, int p) { int r = i % p; return r < 0 ? r + p : r; }
static inline float gr(uint32_t h, float x, float y) { float a = (h & 1023) * .0061359232f; return cosf(a) * x + sinf(a) * y; }
static float gn(float u, float v, int px, int py, uint32_t s) {
    float x = u * px, y = v * py, fx = floorf(x), fy = floorf(y), a = x - fx, b = y - fy; int ix = fx, iy = fy, x0 = wr(ix, px), x1 = wr(ix + 1, px), y0 = wr(iy, py), y1 = wr(iy + 1, py);
    float p = a * a * a * (a * (a * 6 - 15) + 10), q = b * b * b * (b * (b * 6 - 15) + 10);
    return mix(mix(gr(hs(x0, y0, s), a, b), gr(hs(x1, y0, s), a - 1, b), p), mix(gr(hs(x0, y1, s), a, b - 1), gr(hs(x1, y1, s), a - 1, b - 1), p), q) * 1.5f;
}
static float fbm(float u, float v, int px, int py, int oct, float gain, uint32_t s) { float a = 1, t = 0, w = 0; for (int o = 0; o < oct; o++) { t += a * gn(u, v, px, py, s + o * 101); w += a * a; a *= gain; px *= 2; py *= 2; } return t / sqrtf(w); }
/// Nearest stone of a jittered grid: distance to its middle, distance to its edge, identity.
static void cells(float u, float v, int px, int py, float jit, float off, uint32_t s, float *d, float *e, uint32_t *id) {
    float x = u * px, y = v * py, f1 = 99, f2 = 99; int ix = floorf(x), iy = floorf(y); *id = 0;
    for (int j = iy - 2; j < iy + 3; j++) { float row = wr(j, 2) ? off : 0; for (int i = ix - 2; i < ix + 3; i++) { uint32_t h = hs(wr(i, px), wr(j, py), s); float dx = x - i - .5f - row - (pick(h, 1) - .5f) * jit, dy = y - j - .5f - (pick(h, 2) - .5f) * jit, q = dx * dx + dy * dy; if (q < f1) { f2 = f1; f1 = q; *id = h; } else if (q < f2) f2 = q; } }
    *d = sqrtf(f1); *e = (sqrtf(f2) - sqrtf(f1)) * .5f;
}
static void save(const char *dir, const char *name, const uint8_t *o, size_t n) { char p[1024]; snprintf(p, sizeof p, "%s/%s.rgba", dir, name); FILE *f = fopen(p, "wb"); if (!f) { perror(p); exit(1); } fwrite(o, 1, n, f); fclose(f); }
static uint8_t byte(float x) { return (uint8_t)(cl(x) * 255 + .5f); }
static inline float rnd(uint32_t *s) { *s = *s * 747796405u + 2891336453u; uint32_t m = ((*s >> ((*s >> 28) + 4)) ^ *s) * 277803737u; return un((m >> 22) ^ m); }

// ------------------------------------------------------------------ caustics
static void splat(float *o, int n, int wrap, float x, float y, float w) {
    float fx = floorf(x), fy = floorf(y), a = x - fx, b = y - fy; int x0 = fx, y0 = fy, x1 = x0 + 1, y1 = y0 + 1;
    if (wrap) { x0 = wr(x0, n); x1 = wr(x1, n); y0 = wr(y0, n); y1 = wr(y1, n); } else if (x0 < 0 || y0 < 0 || x1 >= n || y1 >= n) return;
    o[y0 * n + x0] += w * (1 - a) * (1 - b); o[y0 * n + x1] += w * a * (1 - b); o[y1 * n + x0] += w * (1 - a) * b; o[y1 * n + x1] += w * a * b;
}
/// Snell: how far a straight-down ray wanders sideways per metre of fall behind a surface leaning by (sx, sy). eta = n outside / n inside.
static void bend(float sx, float sy, float eta, float *bx, float *by) {
    float l = 1 / sqrtf(1 + sx * sx + sy * sy), c = l, k = 1 - eta * eta * (1 - c * c), t = eta * c - sq(k), rx = -t * sx * l, ry = -t * sy * l, rz = -eta + t * l; rz = mx(.05f, -rz); *bx = rx / rz; *by = ry / rz;
}
static void water(const char *dir) {
    enum { N = 512, M = 3072 }; uint8_t *o = calloc(N * N, 4); float mean = (float)M * M / (N * N);
#pragma omp parallel for schedule(dynamic, 1)
    for (int ch = 0; ch < 4; ch++) {
        int glass = ch >= 2, nw = glass ? 11 : 22; float *acc = calloc(N * N, 4), depth = (float[]){.30f, .34f, .26f, .22f}[ch], lo = glass ? 1.4f : 2, hi = glass ? 6.5f : 11, steep = glass ? .30f : .13f; uint32_t s = 300 + ch * 7, seed = 99 + ch;
        float KX[32], KY[32], P[32], AX[32], AY[32]; int w = 0;
        for (int i = 0; i < nw; i++) { uint32_t h = hs(i, 9, s); float a = i * 2.3999632f + (pick(h, 1) - .5f) * .9f + ch, k = lo * powf(hi / lo, i / (nw - 1.f)), kx = roundf(cosf(a) * k), ky = roundf(sinf(a) * k), kk = sqrtf(kx * kx + ky * ky); if (kk < .5f) continue; float amp = steep * powf(lo / kk, .35f) * (.6f + .8f * pick(h, 3)); KX[w] = kx * TAU; KY[w] = ky * TAU; P[w] = pick(h, 2) * TAU; AX[w] = amp * kx / kk; AY[w++] = amp * ky / kk; }
        for (int j = 0; j < M; j++) for (int i = 0; i < M; i++) {
            float u = (i + rnd(&seed)) / M, v = (j + rnd(&seed)) / M, U = u, W = v, sx = 0, sy = 0, bx, by; if (glass) { U += .02f * gn(u, v, 3, 3, s + 1); W += .02f * gn(u, v, 3, 3, s + 2); }
            for (int q = 0; q < w; q++) { float c = cosf(KX[q] * U + KY[q] * W + P[q]); sx += AX[q] * c; sy += AY[q] * c; }
            bend(sx, sy, glass ? 1.52f : .7502f, &bx, &by); splat(acc, N, 1, fr(u + bx * depth) * N, fr(v + by * depth) * N, 1);
        }
        float top = 0; for (int i = 0; i < N * N; i++) { float L = acc[i] / mean; top = mx(top, L); o[i * 4 + ch] = byte(sq(L / 6)); }
        fprintf(stderr, "caustic %d: brightest %.1f times the mean\n", ch, top); free(acc);
    }
    save(dir, "caustic", o, N * N * 4);
}
/// Thickness of four blown pieces seen from above, in piece radii.
static float piece(int k, float x, float y) {
    float r = sqrtf(x * x + y * y), a = atan2f(y, x), wob = 1 + .012f * sinf(a * 2 + .7f) + .008f * sinf(a * 5 + 2);
    if (k == 0) { float q = r / wob; return (sq(1 - q * q) - sq(.81f - (x - .03f) * (x - .03f) - (y + .02f) * (y + .02f))) * 2 + .012f * gn(x * .25f + .5f, y * .25f + .5f, 9, 9, 5) * st(1, .6f, q); }
    if (k == 1) { float q = r / (1 + .045f * cosf(a * 12) * st(.05f, .5f, r)); return (sq(1 - q * q) - sq(.7744f - r * r)) * 2; }
    if (k == 2) { float q = r / (1 + .040f * sinf(a * 9 + r * 5.5f) * st(.02f, .4f, r)); return (sq(1 - q * q) - sq(.7396f - r * r)) * 2; }
    float q = r / wob, body = sq(1 - q * q) - sq(.8281f - r * r), neck = sq(.1156f - r * r) - sq(.0676f - r * r), foot = .22f * expf(-(r - .62f) * (r - .62f) * 60) * (1 + .2f * sinf(a * 3));
    return body * 2 + neck * 1.6f + foot + .018f * gn(x * .25f + .5f, y * .25f + .5f, 7, 7, 6) * st(1, .6f, q);
}
static void blur(float *a, int n, float sig) {
    int R = (int)(sig * 3 + 1); float w[32], t = 0; for (int i = -R; i <= R; i++) t += w[i + R] = expf(-i * i / (2 * sig * sig)); float *b = malloc(n * n * 4);
    for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float s = 0; for (int i = -R; i <= R; i++) { int q = x + i; q = q < 0 ? 0 : q >= n ? n - 1 : q; s += w[i + R] * a[y * n + q]; } b[y * n + x] = s / t; }
    for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float s = 0; for (int i = -R; i <= R; i++) { int q = y + i; q = q < 0 ? 0 : q >= n ? n - 1 : q; s += w[i + R] * b[q * n + x]; } a[y * n + x] = s / t; }
    free(b);
}
static void cookies(const char *dir) {
    enum { N = 1024, Q = 512, M = 3000 }; uint8_t *o = malloc(N * N * 4); memset(o, 255, N * N * 4); float *acc[12]; for (int i = 0; i < 12; i++) acc[i] = calloc(Q * Q, 4);
#pragma omp parallel for schedule(dynamic, 1)
    for (int k = 0; k < 4; k++) { uint32_t seed = 7 + k; float drop = (float[]){1.45f, 1.5f, 1.55f, 1.35f}[k];
        for (int j = 0; j < M; j++) for (int i = 0; i < M; i++) {
            float x = ((i + rnd(&seed)) / M * 2 - 1) * 1.1f, y = ((j + rnd(&seed)) / M * 2 - 1) * 1.1f, r = sqrtf(x * x + y * y); if (r > 1.06f) continue;
            float e = .004f, t = piece(k, x, y), dx = (piece(k, x + e, y) - piece(k, x - e, y)) / (2 * e), dy = (piece(k, x, y + e) - piece(k, x, y - e)) / (2 * e), g = sqrtf(dx * dx + dy * dy); if (g > 14) continue;
            float lim = 1 / (1 + .45f * g), w = expf(-.10f * t) * (1 - .35f * st(1.5f, 12, g));
            // a wall that is thicker towards one side is a prism: light leans to the thick side, blue a little more than red
            for (int ch = 0; ch < 3; ch++) { float eta = (float[]){.500f, .522f, .548f}[ch] * drop * lim; splat(acc[k * 3 + ch], Q, 0, ((x + dx * eta) / 1.6f * .5f + .5f) * Q, ((y + dy * eta) / 1.6f * .5f + .5f) * Q, w); }
        }
        for (int ch = 0; ch < 3; ch++) { float *a = acc[k * 3 + ch], mean = (float)M * M * 1.6f * 1.6f / (1.1f * 1.1f) / (Q * Q), top = 0; blur(a, Q, k % 3 ? .9f : 1.7f);
            for (int i = 0; i < Q * Q; i++) { int x = i % Q, y = i / Q; float q = sqrtf((x - 255.5f) * (x - 255.5f) + (y - 255.5f) * (y - 255.5f)) / 256, L = a[i] / mean * st(1, .86f, q); top = mx(top, L); o[((k / 2 * Q + y) * N + k % 2 * Q + x) * 4 + ch] = byte(sq(L / 8)); }
            fprintf(stderr, "cookie %d.%d: brightest %.1f\n", k, ch, top); }
    }
    save(dir, "glass", o, N * N * 4);
}

// ------------------------------------------------------------------ panoramas
typedef struct { int ball; V a, b, c, glow; int mat; float gloss; } Solid;
static Solid S[1024]; static int ns, lamps[256], nl; static float SO[6][1024] __attribute__((aligned(64))); static int nb, balls[128], nball, boxof[1024]; static V eye; static float boost = 1; // a lamp is far brighter than the 16 the picture can hold: what it throws on the walls is counted in full
static float lin1(int v) { float x = (v & 255) / 255.f; return x <= .04045f ? x / 12.92f : powf((x + .055f) / 1.055f, 2.4f); }
static V hex(int v) { return v3(lin1(v >> 16), lin1(v >> 8), lin1(v)); }
static Solid *bx(float x0, float y0, float z0, float x1, float y1, float z1, int c, int mat) { Solid *s = &S[ns++]; *s = (Solid){.a = v3(x0, y0, z0), .b = v3(x1, y1, z1), .c = hex(c), .mat = mat}; return s; }
static Solid *ball(float x, float y, float z, float r, int c) { Solid *s = &S[ns++]; *s = (Solid){.ball = 1, .a = v3(x, y, z), .b = v3(r, 0, 0), .c = hex(c)}; return s; }
static void lamp(Solid *s, V glow) { s->glow = glow; lamps[nl++] = (int)(s - S); }
static void ready(void) { nb = nball = 0; for (int i = 0; i < ns; i++) if (S[i].ball) balls[nball++] = i; else { float *p[6] = {&S[i].a.x, &S[i].a.y, &S[i].a.z, &S[i].b.x, &S[i].b.y, &S[i].b.z}; for (int k = 0; k < 6; k++) SO[k][nb] = *p[k]; boxof[nb++] = i; } while (nb & 7) { for (int k = 0; k < 6; k++) SO[k][nb] = k < 3 ? 9e8f : 9.1e8f; boxof[nb++] = 0; } }
static float cast(V o, V d, V *n, int *who) {
    float ix = 1 / (fabsf(d.x) < 1e-6f ? 1e-6f : d.x), iy = 1 / (fabsf(d.y) < 1e-6f ? 1e-6f : d.y), iz = 1 / (fabsf(d.z) < 1e-6f ? 1e-6f : d.z), T[1024] __attribute__((aligned(64))), best = 1e8f; int w = -1;
#pragma omp simd aligned(T : 64)
    for (int i = 0; i < nb; i++) {
        float x0 = (SO[0][i] - o.x) * ix, x1 = (SO[3][i] - o.x) * ix, y0 = (SO[1][i] - o.y) * iy, y1 = (SO[4][i] - o.y) * iy, z0 = (SO[2][i] - o.z) * iz, z1 = (SO[5][i] - o.z) * iz;
        float nx = x0 < x1 ? x0 : x1, fx = x0 < x1 ? x1 : x0, ny = y0 < y1 ? y0 : y1, fy = y0 < y1 ? y1 : y0, nz = z0 < z1 ? z0 : z1, fz = z0 < z1 ? z1 : z0;
        float a = nx > ny ? nx : ny, b = fx < fy ? fx : fy; a = a > nz ? a : nz; b = b < fz ? b : fz; float t = a > .001f ? a : b; T[i] = (b < a || b < .001f) ? 1e9f : t;
    }
    for (int i = 0; i < nb; i++) if (T[i] < best) { best = T[i]; w = i; }
    int hit = w < 0 ? -1 : boxof[w];
    if (w >= 0) { V p = add(o, mul(d, best)); Solid *s = &S[hit]; float e = 9, q; V m = v3(0, 1, 0);
        q = fabsf(p.x - s->a.x); if (q < e) { e = q; m = v3(1, 0, 0); } q = fabsf(p.x - s->b.x); if (q < e) { e = q; m = v3(1, 0, 0); } q = fabsf(p.y - s->a.y); if (q < e) { e = q; m = v3(0, 1, 0); } q = fabsf(p.y - s->b.y); if (q < e) { e = q; m = v3(0, 1, 0); } q = fabsf(p.z - s->a.z); if (q < e) { e = q; m = v3(0, 0, 1); } q = fabsf(p.z - s->b.z); if (q < e) { e = q; m = v3(0, 0, 1); }
        *n = dot(m, d) > 0 ? mul(m, -1) : m; }
    for (int i = 0; i < nball; i++) { Solid *s = &S[balls[i]]; V q = sub(o, s->a); float b = dot(q, d), k = b * b - dot(q, q) + s->b.x * s->b.x; if (k > 0) { float r = sqrtf(k), t = -b - r > .001f ? -b - r : -b + r; if (t > .001f && t < best) { best = t; hit = balls[i]; *n = unit(sub(add(o, mul(d, t)), s->a)); } } }
    *who = hit; return best;
}
/// The colour and the glow of a solid where the ray met it: stones, planks, coals, flags, the window.
static void dress(Solid *s, V p, V n, V *c, V *e) {
    float a = fabsf(n.x) > .6f ? p.z : p.x, b = fabsf(n.y) > .6f ? p.z : p.y, d, g; uint32_t id; *c = s->c; *e = s->glow;
    if (s->mat == 1) { cells(fr(a * .125f), fr(b * .125f), 26, 36, .6f, .5f, 5, &d, &g, &id); *c = mul(s->c, (.55f + .75f * pick(id, 1)) * st(0, .10f, g) * (.85f + .3f * fbm(fr(a * .125f), fr(b * .125f), 60, 60, 3, .6f, 3)) + .05f); }
    else if (s->mat == 2) { float x = a * 5.5f; *c = mul(s->c, (.6f + .6f * un(hs((int)floorf(x), 3, 8))) * st(0, .05f, .5f - fabsf(fr(x) - .5f)) * (.9f + .35f * gn(fr(a * .2f), fr(b * .2f), 160, 6, 4)) + .02f); }
    else if (s->mat == 3) *e = mul(s->glow, mx(.12f, .5f + .8f * fbm(fr(a * .5f), fr(b * .5f), 14, 14, 4, .6f, 6)));
    else if (s->mat == 4) { float r = floorf(b / .62f), x = a / .62f + r * .37f, q = mn(mn(fr(x), 1 - fr(x)), mn(fr(b / .62f), 1 - fr(b / .62f))); *c = mul(s->c, (.55f + .7f * un(hs((int)floorf(x), (int)r, 9))) * st(0, .04f, q) + .04f); }
    else if (s->mat == 5) { float y = cl((p.y - s->a.y) / (s->b.y - s->a.y)), hill = .30f + .10f * sinf(p.x * 2.3f) + .05f * sinf(p.x * 5.1f + 1), q = expf(-((p.x - 1.35f) * (p.x - 1.35f) * 5 + (y - hill) * (y - hill) * 9)); *e = mul(s->glow, y < hill ? .05f : .28f + .75f * q); }
}
/// What the night sky sends down: stars, haze low down, and the cold light of the thing behind the hill.
static V sky(V d) {
    float up = mx(d.y, 0), g = mx(0, dot(d, unit(v3(.42f, .10f, .90f)))), u = atan2f(d.x, d.z) / TAU + .5f, v = asinf(mx(-1, mn(1, d.y))) / 3.14159265f + .5f, sd, se; V cold = v3(.42f, .62f, .95f), base = mixv(v3(.010f, .016f, .040f), v3(.0022f, .0035f, .011f), st(0, .7f, up)); uint32_t id;
    float cloud = st(-.1f, .9f, fbm(fr(u), fr(v), 5, 9, 5, .58f, 41)); V c = add(base, mul(cold, .55f * powf(g, 90) + .16f * powf(g, 14) + .03f * powf(g, 3))); c = mixv(c, add(v3(.012f, .014f, .022f), mul(cold, .20f * powf(g, 10))), cloud * .6f * (1 - up * .6f));
    cells(fr(u), fr(v), 120, 60, 1, 0, 42, &sd, &se, &id); float star = pick(id, 1) > .62f ? expf(-sd * sd * 420) * powf(pick(id, 2), 6) * 3 : 0; return add(c, mul(v3(.8f, .9f, 1), star * st(.02f, .2f, d.y) * (1 - cloud)));
}
static V around(V n, float a, float b) { V t = fabsf(n.y) < .9f ? v3(0, 1, 0) : v3(1, 0, 0), x = unit(cross(n, t)), y = cross(n, x); float r = sq(a), f = b * TAU; return add(add(mul(x, r * cosf(f)), mul(y, r * sinf(f))), mul(n, sq(1 - a))); }
/// What the eye met first: its own light, its colour, its lean and how far off it is.
typedef struct { V e, c, n; float t; } First;
static V trace(V o, V d, uint32_t *s, First *f0) {
    V w = v3(1, 1, 1), L = {0}; int direct = 1;
    for (int k = 0; k < 5; k++) {
        V n, c, e; int i; float t = cast(o, d, &n, &i); if (i < 0) { L = add(L, times(sky(d), w)); if (!k) *f0 = (First){L, {0}, {0}, 99}; break; }
        Solid *q = &S[i]; V p = add(o, mul(d, t)); dress(q, p, n, &c, &e); if (direct) L = add(L, times(e, w)); if (!k) *f0 = (First){e, c, n, t}; if (lum(q->glow) > 0) break; V ep = add(p, mul(n, .002f));
        if (q->gloss > 0) { float f = mx(.06f, q->gloss) + (1 - q->gloss) * powf(1 - mx(0, -dot(d, n)), 5); if (rnd(s) < f) { V r = sub(d, mul(n, 2 * dot(d, n))); d = unit(add(r, mul(v3(rnd(s) - .5f, rnd(s) - .5f, rnd(s) - .5f), .16f))); if (dot(d, n) < 0) break; o = ep; if (q->gloss > .4f) w = times(w, c); direct = 1; continue; } }
        w = times(w, c);
        if (nl) { int li = lamps[(int)mn(rnd(s) * nl, nl - 1)]; Solid *z = &S[li]; V pt; if (z->ball) { float h = rnd(s) * 2 - 1, f = rnd(s) * TAU, r = sq(1 - h * h); pt = add(z->a, mul(v3(r * cosf(f), h, r * sinf(f)), z->b.x)); } else pt = v3(mix(z->a.x, z->b.x, rnd(s)), mix(z->a.y, z->b.y, rnd(s)), mix(z->a.z, z->b.z, rnd(s)));
            V v = sub(pt, ep); float r2 = dot(v, v); V vd = mul(v, 1 / sqrtf(r2)); float ca = dot(vd, n);
            if (ca > 0) { V m, zc, ge; int j; float h = cast(ep, vd, &m, &j); if (j == li) { V x = sub(z->b, z->a); float area = z->ball ? 3.14159f * z->b.x * z->b.x : fabsf(vd.x) * x.y * x.z + fabsf(vd.y) * x.x * x.z + fabsf(vd.z) * x.x * x.y; dress(z, add(ep, mul(vd, h)), m, &zc, &ge); V add1 = mul(times(ge, w), ca * area / (3.14159f * mx(r2, .02f)) * nl * boost); float top = mx(add1.x, mx(add1.y, add1.z)); L = add(L, top > 6 ? mul(add1, 6 / top) : add1); } } }
        d = around(n, rnd(s), rnd(s)); o = ep; direct = 0; if (k > 1 && lum(w) < .01f) break;
    }
    return L;
}
static void panorama(const char *dir, const char *name, int spp) {
    enum { W = 1024, H = 512 }; V *im = malloc(W * H * sizeof(V)), *tmp = malloc(W * H * sizeof(V)); First *F = calloc(W * H, sizeof(First)); ready(); fprintf(stderr, "%s: %d solids, %d lamps\n", name, ns, nl);
#pragma omp parallel for schedule(dynamic, 4)
    for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { uint32_t s = hs(x, y, 99); V c = {0}; First f, *A = &F[y * W + x]; float k1 = 1.f / spp;
        for (int k = 0; k < spp; k++) { float ph = ((x + rnd(&s)) / W - .5f) * TAU, th = (.5f - (y + rnd(&s)) / H) * 3.14159265f; V l = sub(trace(eye, v3(sinf(ph) * cosf(th), sinf(th), cosf(ph) * cosf(th)), &s, &f), f.e); float m = mx(l.x, mx(l.y, l.z)); c = add(c, m > 6 ? mul(l, 6 / m) : l); A->e = add(A->e, mul(f.e, k1)); A->c = add(A->c, mul(f.c, k1)); A->n = add(A->n, mul(f.n, k1)); A->t += f.t * k1; }
        c = mul(c, k1); im[y * W + x] = v3(c.x / (A->c.x + .01f), c.y / (A->c.y + .01f), c.z / (A->c.z + .01f)); }
    // few rays make grain: average the light (not the colour of things) over neighbours that lie on the same surface
    for (int step = 1; step <= 8; step *= 2) {
#pragma omp parallel for schedule(dynamic, 8)
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { First *a = &F[y * W + x]; V t = {0}; float ws = 0;
            for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++) { int Y = y + j * step, X = wr(x + i * step, W); if (Y < 0 || Y >= H) continue; First *b = &F[Y * W + X]; float w = (float[]){1, .67f, .17f}[abs(i)] * (float[]){1, .67f, .17f}[abs(j)] * powf(mx(0, dot(a->n, b->n)), 12) * expf(-fabsf(a->t - b->t) / (.03f * a->t * step)) + (i | j ? 0 : 1e-4f); t = add(t, mul(im[Y * W + X], w)); ws += w; }
            tmp[y * W + x] = mul(t, 1 / ws); }
        V *q = im; im = tmp; tmp = q; }
    for (int i = 0; i < W * H; i++) im[i] = add(F[i].e, times(im[i], add(F[i].c, v3(.01f, .01f, .01f))));
    uint8_t *o = calloc(W * H, 4); double mean = 0;
    for (int i = 0; i < W * H; i++) { V c = im[i]; mean += lum(c); float r = sq(c.x / 16), g = sq(c.y / 16), b = sq(c.z / 16), m = mx(2 / 255.f, mn(1, ceilf(mx(r, mx(g, b)) * 255) / 255)); o[i * 4] = byte(r / m); o[i * 4 + 1] = byte(g / m); o[i * 4 + 2] = byte(b / m); o[i * 4 + 3] = byte(m); }
    fprintf(stderr, "%s: mean light %.4f\n", name, mean / (W * H)); save(dir, name, o, W * H * 4); free(im); free(tmp); free(F); free(o);
}
static void studio(const char *dir, int spp) {
    ns = nl = 0; V fire = v3(15, 5.2f, 1.15f), glow = v3(15, 7.6f, 2.4f); const int stone = 0x7A7264, brick = 0x7A4532, steel = 0x2A2A2C;
    // the shell; the eye is where the glass hangs, 1.1 m up
    bx(-2.6f, -.2f, -2.6f, 2.6f, 0, 2.2f, 0x6E6A60, 4)->gloss = .05f; bx(-2.6f, 2.9f, -2.6f, 2.6f, 3.1f, 2.2f, 0x4A3524, 2); bx(-2.8f, 0, -2.6f, -2.5f, 3, 2.2f, stone, 1); bx(2.5f, 0, -2.6f, 2.8f, 3, 2.2f, stone, 1);
    // back wall with a window hole towards the right
    bx(-2.6f, 0, 2, .85f, 3, 2.3f, stone, 1); bx(1.95f, 0, 2, 2.6f, 3, 2.3f, stone, 1); bx(.85f, 0, 2, 1.95f, 1.05f, 2.3f, stone, 1); bx(.85f, 2.3f, 2, 1.95f, 3, 2.3f, stone, 1);
    lamp(bx(.80f, 1, 2.34f, 2, 2.35f, 2.36f, 0, 5), v3(.55f, .95f, 1.75f));
    for (int i = 0; i < 2; i++) { float x = i ? 1.58f : 1.21f, y = i ? 1.88f : 1.46f; bx(x - .018f, 1.05f, 2.08f, x + .018f, 2.3f, 2.13f, 0x2A2018, 0); bx(.85f, y - .016f, 2.08f, 1.95f, y + .016f, 2.13f, 0x2A2018, 0); } bx(.75f, .98f, 1.88f, 2.05f, 1.06f, 2.1f, 0x5A4430, 2);
    for (int i = 0; i < 3; i++) { float z = -1.4f + 1.3f * i; bx(-2.6f, 2.62f, z - .09f, 2.6f, 2.86f, z + .09f, 0x3E2A1C, 2); }
    // the furnace on the left: a brick block with a stepped arch, coals inside
    bx(-2.5f, 0, -.85f, -1.55f, .72f, .85f, brick, 1); bx(-2.5f, 1.42f, -.85f, -1.55f, 1.95f, .85f, brick, 1); bx(-2.5f, .72f, -.85f, -1.55f, 1.42f, -.36f, brick, 1); bx(-2.5f, .72f, .36f, -1.55f, 1.42f, .85f, brick, 1); bx(-2.5f, 1.26f, -.36f, -1.55f, 1.42f, -.22f, brick, 1); bx(-2.5f, 1.26f, .22f, -1.55f, 1.42f, .36f, brick, 1); bx(-2.3f, 1.95f, -.4f, -1.75f, 2.9f, .4f, brick, 1);
    lamp(bx(-2.02f, .74f, -.34f, -1.98f, 1.40f, .34f, 0, 3), fire); bx(-1.56f, 1.40f, -.42f, -1.50f, 1.46f, .42f, steel, 0); bx(-1.56f, .68f, -.46f, -1.44f, .73f, .46f, steel, 0);
    // tool wall: dark things on pegs, a shelf with bottles that catch the fire
    bx(-1.7f, .95f, 1.94f, .6f, 2.35f, 2.02f, 0x4A3322, 2); for (int i = 0; i < 13; i++) { uint32_t h = hs(i, 1, 60); float x = -1.6f + .17f * i, len = .18f + .4f * pick(h, 1); bx(x, 2.15f - len, 1.86f, x + .025f + .05f * pick(h, 2), 2.15f, 1.93f, pick(h, 3) > .6f ? 0xA87E3C : 0x3A3B40, 0)->gloss = .35f; }
    bx(-1.7f, 1.18f, 1.72f, .6f, 1.21f, 2, 0x3A281A, 0); for (int i = 0; i < 11; i++) { uint32_t h = hs(i, 2, 61); float r = .035f + .035f * pick(h, 1); ball(-1.6f + .2f * i, 1.21f + r, 1.84f, r, (int[]){0x8A4A20, 0x2A6A60, 0x24408A, 0x8A2030, 0x9AA0A0}[(int)(pick(h, 2) * 4.99f)])->gloss = .25f; }
    // bench arms, the steel table, a kiln
    bx(-.9f, .62f, .34f, 1.3f, .70f, .44f, 0x4E3522, 2); bx(-.9f, .62f, -.52f, 1.3f, .70f, -.42f, 0x4E3522, 2); bx(.9f, .55f, .8f, 1.9f, .62f, 1.5f, 0x4A4C50, 0)->gloss = .45f; bx(.95f, 0, .85f, 1.05f, .55f, .95f, steel, 0); bx(1.75f, 0, 1.35f, 1.85f, .55f, 1.45f, steel, 0); bx(1.9f, 0, -.7f, 2.45f, 1.25f, .4f, 0x35302C, 0);
    // lamps: one over the bench, one far right, one by the tools
    float P[3][4] = {{.55f, 2.25f, .55f, .055f}, {2.1f, 1.75f, -.9f, .05f}, {-1, 2.45f, 1.55f, .045f}}; for (int i = 0; i < 3; i++) { float x = P[i][0], y = P[i][1], z = P[i][2]; lamp(ball(x, y, z, P[i][3], 0), glow); bx(x - .12f, y + .09f, z - .12f, x + .12f, y + .105f, z + .12f, 0x2E2A26, 0); bx(x - .006f, y + .10f, z - .006f, x + .006f, 2.7f, z + .006f, 0x1A1A1A, 0); }
    // a big dark door frame behind the camera with a slice of night in it
    bx(-2.6f, 0, -2.8f, -.7f, 3, -2.5f, 0x6A6258, 1); bx(.9f, 0, -2.8f, 2.6f, 3, -2.5f, 0x6A6258, 1); bx(-.7f, 2.2f, -2.8f, .9f, 3, -2.5f, 0x6A6258, 1); eye = v3(0, 1.1f, 0); boost = 5; panorama(dir, "studio", spp);
}
static void night(const char *dir, int spp) {
    ns = nl = 0; V warm = v3(9, 4.3f, 1.3f); bx(-60, -1, -60, 60, 0, 60, 0x3A3A3C, 4)->gloss = .10f;
    for (int i = 0; i < 64; i++) { uint32_t h = hs(i, 1, 70); float a = i / 64.f * TAU, r = 34 + 8 * pick(h, 1), up = 3 + 4 * pick(h, 2) + 3.5f * cosf(a - .45f); ball(sinf(a) * r, up - 9, cosf(a) * r, 9 + 2 * pick(h, 3), 0x14161A); }
    // a ring of crooked houses with gaps between them, some windows lit
    for (int i = 0; i < 13; i++) { uint32_t h = hs(i, 2, 71); float a = (i + .25f * pick(h, 1)) / 13 * TAU + .2f; if (i == 0 || i == 7) continue; float r = 11 + 5 * pick(h, 2), x = sinf(a) * r, z = cosf(a) * r, w = 1.5f + .9f * pick(h, 3), t = 3.4f + 2.4f * pick(h, 4);
        bx(x - w, 0, z - w, x + w, t, z + w, 0x56504A, 1); for (int k = 0; k < 10; k++) { float f = 1 - k / 10.f; bx(x - w * f - .1f, t + k * .16f, z - w - .15f, x + w * f + .1f, t + .16f + k * .16f, z + w + .15f, 0x23262B, 0); } bx(x + w * .4f, t, z - .3f, x + w * .4f + .5f, t + 2.4f, z + .2f, 0x4A3A34, 1);
        for (int k = 0; k < 4; k++) { if (pick(h, 10 + k) < .30f) continue; float y = .9f + k / 2 * 1.7f, q = k % 2 * 1.3f - .95f; V g = mul(warm, (.25f + .75f * pick(h, 20 + k)) * .55f); Solid *s; if (fabsf(x) > fabsf(z)) { float fx = x > 0 ? x - w : x + w, o = x > 0 ? -.03f : .03f; s = bx(mn(fx, fx + o), y, z + q, mx(fx, fx + o), y + .85f, z + q + .6f, 0, 0); } else { float fz = z > 0 ? z - w : z + w, o = z > 0 ? -.03f : .03f; s = bx(x + q, y, mn(fz, fz + o), x + q + .6f, y + .85f, mx(fz, fz + o), 0, 0); } lamp(s, g); } }
    float P[4][2] = {{-3.4f, 5}, {4.6f, 3.2f}, {-5.2f, -3}, {3, -5.4f}}; for (int i = 0; i < 4; i++) { float x = P[i][0], z = P[i][1]; bx(x - .05f, 0, z - .05f, x + .05f, 2.9f, z + .05f, 0x1C1D20, 0); lamp(ball(x, 3.1f, z, .16f, 0), v3(15, 8.2f, 2.9f)); bx(x - .2f, 3.3f, z - .2f, x + .2f, 3.36f, z + .2f, 0x1C1D20, 0); }
    eye = v3(0, 1.3f, 0); boost = 4; panorama(dir, "night", spp);
}
int main(int n, char **a) {
    if (n < 3) { fprintf(stderr, "light <out folder> caustic glass studio night   (SPP=128 rays a texel)\n"); return 1; } int spp = getenv("SPP") ? atoi(getenv("SPP")) : 128;
    for (int i = 2; i < n; i++) { if (!strcmp(a[i], "caustic")) water(a[1]); else if (!strcmp(a[i], "glass")) cookies(a[1]); else if (!strcmp(a[i], "studio")) studio(a[1], spp); else if (!strcmp(a[i], "night")) night(a[1], spp); else { fprintf(stderr, "%s?\n", a[i]); return 1; } } return 0;
}
