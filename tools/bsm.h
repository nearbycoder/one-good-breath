// Shared by bakeao.c and look.c: small vectors, a threaded loop, a BVH over triangles. No dependencies.
#include <math.h>
#include <pthread.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <unistd.h>
typedef struct { float x, y, z; } V;
static inline V V3(float x, float y, float z) { return (V){x, y, z}; }
static inline V add(V a, V b) { return V3(a.x + b.x, a.y + b.y, a.z + b.z); }
static inline V sub(V a, V b) { return V3(a.x - b.x, a.y - b.y, a.z - b.z); }
static inline V mul(V a, float k) { return V3(a.x * k, a.y * k, a.z * k); }
static inline V mulv(V a, V b) { return V3(a.x * b.x, a.y * b.y, a.z * b.z); }
static inline float dot(V a, V b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
static inline V cross(V a, V b) { return V3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x); }
static inline float len(V a) { return sqrtf(dot(a, a)); }
static inline V unit(V a) { float l = len(a); return l > 1e-20f ? mul(a, 1 / l) : V3(0, 1, 0); }
static inline V mix(V a, V b, float t) { return add(mul(a, 1 - t), mul(b, t)); }
static inline V vmin(V a, V b) { return V3(fminf(a.x, b.x), fminf(a.y, b.y), fminf(a.z, b.z)); }
static inline V vmax(V a, V b) { return V3(fmaxf(a.x, b.x), fmaxf(a.y, b.y), fmaxf(a.z, b.z)); }
static inline float sat(float x) { return x < 0 ? 0 : x > 1 ? 1 : x; }
static inline float at(V a, int k) { return k == 0 ? a.x : k == 1 ? a.y : a.z; }
static inline uint32_t hash32(uint32_t h) { h ^= h >> 16; h *= 0x7feb352du; h ^= h >> 15; h *= 0x846ca68bu; return h ^ (h >> 16); }
static inline float rnd(uint32_t *s) { *s = *s * 747796405u + 2891336453u; uint32_t w = ((*s >> ((*s >> 28) + 4)) ^ *s) * 277803737u; return ((w >> 22) ^ w) * 2.3283064e-10f; }
// A frame round a direction, and a cosine-weighted direction in it.
static inline void frame(V n, V *t, V *b) { float s = n.z >= 0 ? 1 : -1, a = -1 / (s + n.z), c = n.x * n.y * a; *t = V3(1 + s * n.x * n.x * a, s * c, -s * n.x); *b = V3(c, s + n.y * n.y * a, -n.y); }
static inline V cosdir(V n, V t, V b, float u, float v) { float r = sqrtf(u), p = 6.2831853f * v; return add(add(mul(t, r * cosf(p)), mul(b, r * sinf(p))), mul(n, sqrtf(fmaxf(0, 1 - u)))); }

typedef struct { void (*f)(int, void *); void *u; int n, next; } Job;
static int threads(void) { char *e = getenv("OGB_THREADS"); int n = e ? atoi(e) : (int)sysconf(_SC_NPROCESSORS_ONLN) / 2; return n < 1 ? 1 : n > 64 ? 64 : n; }
static void *work(void *p) { Job *j = p; for (;;) { int i = __atomic_fetch_add(&j->next, 1, __ATOMIC_RELAXED); if (i >= j->n) return 0; j->f(i, j->u); } }
static void each(int n, void (*f)(int, void *), void *u) { Job j = {f, u, n, 0}; pthread_t t[64]; int k = threads(); for (int i = 1; i < k; i++) pthread_create(&t[i], 0, work, &j); work(&j); for (int i = 1; i < k; i++) pthread_join(t[i], 0); }

typedef struct { V lo; uint32_t a; V hi; uint32_t n; } Node; // n = 0: children a and a+1, otherwise n triangles from a
typedef struct { V p, e, f; uint32_t id; } Tri;
typedef struct { Node *nodes; Tri *tris; int nn, nt; } Bvh;
typedef struct { float t, u, v; int id; int back; } Hit;
static V *bc_;
static void split(Bvh *b, int ni, int depth) {
    Node *n = &b->nodes[ni]; int first = n->a, count = n->n; V lo = V3(1e30f, 1e30f, 1e30f), hi = mul(lo, -1), cl = lo, ch = hi;
    for (int i = first; i < first + count; i++) { Tri *t = &b->tris[i]; V q = add(t->p, t->e), r = add(t->p, t->f), c = bc_[t->id]; lo = vmin(lo, vmin(t->p, vmin(q, r))); hi = vmax(hi, vmax(t->p, vmax(q, r))); cl = vmin(cl, c); ch = vmax(ch, c); }
    n->lo = lo; n->hi = hi; if (count <= 3 || depth > 60) return;
    int best = -1, cut = 0; float cost = 1e30f; enum { B = 16 };
    for (int k = 0; k < 3; k++) {
        float o = at(cl, k), w = at(ch, k) - o; if (w < 1e-9f) continue; struct { V lo, hi; int n; } bin[B]; for (int i = 0; i < B; i++) bin[i].lo = V3(1e30f, 1e30f, 1e30f), bin[i].hi = V3(-1e30f, -1e30f, -1e30f), bin[i].n = 0;
        for (int i = first; i < first + count; i++) { Tri *t = &b->tris[i]; int s = (int)((at(bc_[t->id], k) - o) / w * B); s = s >= B ? B - 1 : s; V q = add(t->p, t->e), r = add(t->p, t->f); bin[s].n++; bin[s].lo = vmin(bin[s].lo, vmin(t->p, vmin(q, r))); bin[s].hi = vmax(bin[s].hi, vmax(t->p, vmax(q, r))); }
        float ra[B]; int rn[B]; V l = V3(1e30f, 1e30f, 1e30f), h = mul(l, -1); int c = 0;
        for (int i = B - 1; i > 0; i--) { l = vmin(l, bin[i].lo); h = vmax(h, bin[i].hi); c += bin[i].n; V d = sub(h, l); ra[i] = c ? d.x * d.y + d.y * d.z + d.z * d.x : 0; rn[i] = c; }
        l = V3(1e30f, 1e30f, 1e30f), h = mul(l, -1), c = 0;
        for (int i = 0; i < B - 1; i++) { l = vmin(l, bin[i].lo); h = vmax(h, bin[i].hi); c += bin[i].n; if (!c || !rn[i + 1]) continue; V d = sub(h, l); float s = (d.x * d.y + d.y * d.z + d.z * d.x) * c + ra[i + 1] * rn[i + 1]; if (s < cost) cost = s, best = k, cut = i; }
    }
    int mid = first; if (best >= 0) { float o = at(cl, best), w = at(ch, best) - o; for (int i = first; i < first + count; i++) { int s = (int)((at(bc_[b->tris[i].id], best) - o) / w * B); s = s >= B ? B - 1 : s; if (s <= cut) { Tri t = b->tris[i]; b->tris[i] = b->tris[mid]; b->tris[mid++] = t; } } }
    if (mid == first || mid == first + count) { if (count <= 8) return; mid = first + count / 2; }
    int l = b->nn; b->nn += 2; b->nodes[l] = (Node){.a = first, .n = mid - first}; b->nodes[l + 1] = (Node){.a = mid, .n = first + count - mid}; n->a = l; n->n = 0; split(b, l, depth + 1); split(b, l + 1, depth + 1);
}
// p: positions, ix: 3 per triangle
static Bvh bvh_make(const V *p, const uint32_t *ix, int nt) {
    Bvh b = {malloc(sizeof(Node) * (2 * nt + 2)), malloc(sizeof(Tri) * (nt + 1)), 1, nt}; bc_ = malloc(sizeof(V) * (nt + 1));
    for (int i = 0; i < nt; i++) { V a = p[ix[i * 3]], q = p[ix[i * 3 + 1]], r = p[ix[i * 3 + 2]]; b.tris[i] = (Tri){a, sub(q, a), sub(r, a), i}; bc_[i] = mul(add(a, add(q, r)), 1 / 3.f); }
    b.nodes[0] = (Node){.a = 0, .n = nt}; if (nt) split(&b, 0, 0); free(bc_); return b;
}
static void bvh_free(Bvh *b) { free(b->nodes); free(b->tris); }
// Nearest hit closer than h->t, or any hit at all when `any`. back = seen from behind (left-handed: the outside is where cross(e, f) points).
static int trace(const Bvh *b, V o, V d, Hit *h, int any) {
    if (!b->nt) return 0; V inv = V3(1 / d.x, 1 / d.y, 1 / d.z); int st[128], sp = 0, hit = 0; st[sp++] = 0;
    while (sp) {
        const Node *n = &b->nodes[st[--sp]];
        float x0 = (n->lo.x - o.x) * inv.x, x1 = (n->hi.x - o.x) * inv.x, y0 = (n->lo.y - o.y) * inv.y, y1 = (n->hi.y - o.y) * inv.y, z0 = (n->lo.z - o.z) * inv.z, z1 = (n->hi.z - o.z) * inv.z;
        float a = fmaxf(fmaxf(fminf(x0, x1), fminf(y0, y1)), fmaxf(fminf(z0, z1), 0)), c = fminf(fminf(fmaxf(x0, x1), fmaxf(y0, y1)), fminf(fmaxf(z0, z1), h->t)); if (a > c * 1.00001f) continue;
        if (!n->n) { int l = n->a, r = l + 1; const Node *L = &b->nodes[l]; int near = dot(sub(add(L->lo, L->hi), add(b->nodes[r].lo, b->nodes[r].hi)), d) < 0; if (sp < 126) { st[sp++] = near ? r : l; st[sp++] = near ? l : r; } continue; }
        for (uint32_t i = n->a; i < n->a + n->n; i++) {
            const Tri *t = &b->tris[i]; V q = cross(d, t->f); float det = dot(t->e, q); if (fabsf(det) < 1e-20f) continue; float k = 1 / det; V s = sub(o, t->p); float u = dot(s, q) * k; if (u < 0 || u > 1) continue; V r = cross(s, t->e); float w = dot(d, r) * k; if (w < 0 || u + w > 1) continue; float z = dot(t->f, r) * k;
            if (z > 0 && z < h->t) { h->t = z; h->u = u; h->v = w; h->id = t->id; h->back = det < 0; hit = 1; if (any) return 1; }
        }
    }
    return hit;
}
// How many solids a point is inside of, by one ray: faces left behind minus faces entered.
static int winding(const Bvh *b, V o, V d) {
    V inv = V3(1 / d.x, 1 / d.y, 1 / d.z); int st[128], sp = 0, w = 0; st[sp++] = 0;
    while (sp) {
        const Node *n = &b->nodes[st[--sp]]; float x0 = (n->lo.x - o.x) * inv.x, x1 = (n->hi.x - o.x) * inv.x, y0 = (n->lo.y - o.y) * inv.y, y1 = (n->hi.y - o.y) * inv.y, z0 = (n->lo.z - o.z) * inv.z, z1 = (n->hi.z - o.z) * inv.z;
        float a = fmaxf(fmaxf(fminf(x0, x1), fminf(y0, y1)), fmaxf(fminf(z0, z1), 0)), c = fminf(fminf(fmaxf(x0, x1), fmaxf(y0, y1)), fmaxf(z0, z1)); if (a > c * 1.00001f) continue; if (!n->n) { if (sp < 126) { st[sp++] = n->a; st[sp++] = n->a + 1; } continue; }
        for (uint32_t i = n->a; i < n->a + n->n; i++) { const Tri *t = &b->tris[i]; V q = cross(d, t->f); float det = dot(t->e, q); if (fabsf(det) < 1e-20f) continue; float k = 1 / det; V s = sub(o, t->p); float u = dot(s, q) * k; if (u < 0 || u > 1) continue; V r = cross(s, t->e); float v = dot(d, r) * k; if (v < 0 || u + v > 1) continue; if (dot(t->f, r) * k > 0) w += det < 0 ? 1 : -1; }
    }
    return w;
}
static const char *LAYERS[] = {"flagstone", "cobble", "oak", "darkwood", "brick", "plaster", "iron", "brass", "slate", "moonrock", "sand", "cloth", "leather", "skin", "leaf", "paint"};
static const char *SPECIAL[] = {"glow", "window", "wax", "ember", "glass", "water-wet"};
static int layer_of(const char *s) {
    for (int i = 0; i < 16; i++) if (!strcmp(s, LAYERS[i])) return i;
    for (int i = 0; i < 6; i++) if (!strcmp(s, SPECIAL[i])) return 100 + i;
    static const struct { const char *n; int l; } alias[] = {{"stone", 0}, {"wood", 2}, {"steel", 6}, {"metal", 6}, {"copper", 7}, {"gold", 7}, {"rope", 11}, {"canvas", 11}, {"straw", 10}, {"wet", 105}, {"water", 105}, {"waterwet", 105}, {"moon", 9}, {"rock", 9}, {"tile", 8}, {"face", 13}};
    for (unsigned i = 0; i < sizeof alias / sizeof *alias; i++) if (!strcmp(s, alias[i].n)) return alias[i].l;
    return -1;
}
