// One Good Breath: a small offline synthesiser. Glass, wood, reeds, strings, brass and air, all from sines, saws and noise.
#pragma once
#include <algorithm>
#include <cmath>
#include <cstdint>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <map>
#include <string>
#include <vector>
using std::string; using std::vector;
inline double SR = 32000; constexpr double TAU = 6.283185307179586;
inline double mtof(double m) { return 440 * std::pow(2, (m - 69) / 12); }
inline double sm(double a, double b, double x) { x = std::clamp((x - a) / (b - a), 0., 1.); return x * x * (3 - 2 * x); }
inline double dbg(double d) { return std::pow(10, d / 20); }
struct Rng { uint32_t s = 0x9E3779B9; float u() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s / 4294967296.f; } float n() { return u() * 2 - 1; } float r(float a, float b) { return a + (b - a) * u(); } };
inline Rng rng;

struct LP { double y = 0; float operator()(double x, double fc) { y += (1 - std::exp(-TAU * fc / SR)) * (x - y); return y; } };
struct SVF { // topology-preserving state variable filter
    double a = 0, b = 0, lo = 0, bp = 0, hi = 0;
    void operator()(double x, double fc, double q) { double g = std::tan(M_PI * std::min(fc, SR * .45) / SR), k = 1 / q, d = 1 / (1 + g * (g + k)); double v1 = d * (a + g * (x - b)), v2 = b + g * v1; a = 2 * v1 - a; b = 2 * v2 - b; bp = v1; lo = v2; hi = x - k * v1 - v2; }
};
struct Saw { // band-limited enough for our registers (polyBLEP)
    double p = 0; explicit Saw(double ph = 0) : p(ph) {}
    float operator()(double f) { double d = f / SR; p += d; if (p >= 1) p -= 1; double v = 2 * p - 1; if (p < d) { double t = p / d; v -= t + t - t * t - 1; } else if (p > 1 - d) { double t = (p - 1) / d; v -= t * t + t + t + 1; } return v; }
};

/// A stereo sheet of sound with a reverb send. When loop is set everything that runs over the end comes back in at the start.
struct Buf {
    int n; bool loop; vector<float> l, r, sl, sr;
    Buf(double sec, bool lp) : n((int)std::lround(sec * SR)), loop(lp), l(n), r(n), sl(n), sr(n) {}
    template <class F> void voice(double t, double len, double pan, double gain, double send, F f) {
        long i0 = std::lround(t * SR), m = (long)(len * SR); double a = (pan + 1) * M_PI / 4; float gl = std::cos(a) * 1.414 * gain, gr = std::sin(a) * 1.414 * gain, s = send;
        for (long i = 0; i < m; i++) { float v = f(i / SR); long k = i0 + i; if (loop) k = ((k % n) + n) % n; else if (k < 0 || k >= n) continue; float x = v * gl, y = v * gr; l[k] += x; r[k] += y; sl[k] += x * s; sr[k] += y * s; }
    }
    void add(const Buf& o, double g) { for (int i = 0; i < n && i < o.n; i++) { l[i] += o.l[i] * g; r[i] += o.r[i] * g; } }
    void gain(double g) { for (int i = 0; i < n; i++) { l[i] *= g; r[i] *= g; } }
    /// Eight-line feedback network. A loop runs twice: the first pass only fills the room, so the seam is exact.
    void room(double secs, double damp, double wet, double size = 1) {
        static const int base[8] = {1116, 1356, 1422, 1617, 1557, 1188, 1277, 1491}; vector<float> d[8]; int p[8] = {}; double g[8]; LP lp[8]; SVF hpL, hpR;
        for (int i = 0; i < 8; i++) { int m = int(base[i] * 1.9 * size * SR / 44100) | 1; d[i].assign(m, 0); g[i] = std::pow(10, -3. * m / SR / secs); }
        int pre = int(.018 * SR); int first = loop ? -n : 0; vector<float> wl(n), wr(n);
        for (long i = first; i < n; i++) {
            int k = i < 0 ? i + n : i; long q = i - pre; float xl = 0, xr = 0; if (loop) { int kk = ((q % n) + n) % n; xl = sl[kk]; xr = sr[kk]; } else if (q >= 0) { xl = sl[q]; xr = sr[q]; }
            float v[8], s = 0; for (int j = 0; j < 8; j++) { v[j] = lp[j](d[j][p[j]], damp) * g[j]; s += v[j]; } s *= .25f;
            for (int j = 0; j < 8; j++) { d[j][p[j]] = v[j] - s + (j & 1 ? xr : xl) * .5f; if (++p[j] >= (int)d[j].size()) p[j] = 0; }
            float a = v[0] - v[2] + v[4] - v[6] + .4f * (v[1] - v[3]), b = v[1] + v[3] - v[5] - v[7] + .4f * (v[4] - v[6]); hpL(a, 120, .7); hpR(b, 120, .7); if (i >= 0) { wl[k] = hpL.hi; wr[k] = hpR.hi; }
        }
        for (int i = 0; i < n; i++) { l[i] += wl[i] * wet; r[i] += wr[i] * wet; }
    }
    void edges(double in, double out) { int a = in * SR, b = out * SR; for (int i = 0; i < a && i < n; i++) { float g = sm(0, a, i); l[i] *= g; r[i] *= g; } for (int i = 0; i < b && i < n; i++) { float g = sm(0, b, i); l[n - 1 - i] *= g; r[n - 1 - i] *= g; } }
    float peak() const { float m = 0; for (int i = 0; i < n; i++) m = std::max(m, std::max(std::fabs(l[i]), std::fabs(r[i]))); return m; }
    void norm(double db) { float p = peak(); if (p > 0) gain(dbg(db) / p); }
    void save(const string& path, bool mono) const {
        FILE* f = fopen(path.c_str(), "wb"); if (!f) { perror(path.c_str()); exit(1); } uint32_t ch = mono ? 1 : 2, by = n * ch * 4, rate = SR; auto w4 = [&](uint32_t v) { fwrite(&v, 4, 1, f); }; auto w2 = [&](uint16_t v) { fwrite(&v, 2, 1, f); };
        fwrite("RIFF", 1, 4, f); w4(36 + by); fwrite("WAVEfmt ", 1, 8, f); w4(16); w2(3); w2(ch); w4(rate); w4(rate * ch * 4); w2(ch * 4); w2(32); fwrite("data", 1, 4, f); w4(by);
        vector<float> o(n * ch); for (int i = 0; i < n; i++) if (mono) o[i] = (l[i] + r[i]) * .5f; else { o[2 * i] = l[i]; o[2 * i + 1] = r[i]; } fwrite(o.data(), 4, o.size(), f); fclose(f);
    }
};

/// Integrated loudness, ITU BS.1770 with both gates.
inline double lufs(const Buf& b) {
    double K = std::tan(M_PI * 1681.974450955533 / SR), Q = .7071752369554196, Vh = std::pow(10, 3.999843853973347 / 20), Vb = std::pow(Vh, .4996667741545416), a0 = 1 + K / Q + K * K, b0 = (Vh + Vb * K / Q + K * K) / a0, b1 = 2 * (K * K - Vh) / a0, b2 = (Vh - Vb * K / Q + K * K) / a0, a1 = 2 * (K * K - 1) / a0, a2 = (1 - K / Q + K * K) / a0;
    double k = std::tan(M_PI * 38.13547087602444 / SR), q = .5003270373238773, c0 = 1 + k / q + k * k, c1 = 2 * (k * k - 1) / c0, c2 = (1 - k / q + k * k) / c0; int hop = SR / 10; vector<double> e(b.n / hop + 1);
    for (int c = 0; c < 2; c++) { double x1 = 0, x2 = 0, y1 = 0, y2 = 0, z1 = 0, z2 = 0; const auto& s = c ? b.r : b.l; for (int i = 0; i < b.n; i++) { double x = s[i], y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2, z = y - 2 * y1 + y2 - c1 * z1 - c2 * z2; x2 = x1; x1 = x; y2 = y1; y1 = y; z2 = z1; z1 = z; e[i / hop] += z * z; } }
    vector<double> bl; for (size_t i = 0; i + 4 <= e.size(); i++) bl.push_back((e[i] + e[i + 1] + e[i + 2] + e[i + 3]) / (4. * hop)); auto mean = [&](double g) { double s = 0; int c = 0; for (double v : bl) if (v > g) { s += v; c++; } return c ? s / c : 1e-12; };
    double m = mean(std::pow(10, (-70 + .691) / 10)); return -.691 + 10 * std::log10(mean(m * .1));
}
/// One gain curve that keeps the SUM under the ceiling, applied to every stem alike, so stems still add up to the same mix.
inline void limit(vector<Buf*> v, double ceil) {
    int n = v[0]->n, L = SR * .006; vector<float> g(n, 1), h(n); for (int i = 0; i < n; i++) { float a = 0, b = 0; for (auto* x : v) { a += x->l[i]; b += x->r[i]; } float p = std::max(std::fabs(a), std::fabs(b)); g[i] = p > ceil ? ceil / p : 1; }
    bool lp = v[0]->loop; auto at = [&](long i) { return lp ? g[((i % n) + n) % n] : g[std::clamp<long>(i, 0, n - 1)]; }; double y = 1; for (long i = lp ? -n / 2 : 0; i < n; i++) { float m = 1; if (true) { static thread_local vector<float> dq; m = 1; for (int k = 0; k <= L; k += 1) { float q = at(i + k); if (q < m) m = q; } } y = m < y ? y + (m - y) * (1 - std::exp(-1 / (.0015 * SR))) : y + (m - y) * (1 - std::exp(-1 / (.18 * SR))); if (i >= 0) h[i] = y; }
    for (auto* x : v) for (int i = 0; i < n; i++) { x->l[i] *= h[i]; x->r[i] *= h[i]; }
}

// ---------------------------------------------------------------- instruments
/// Glass harmonica: a wet finger on a turning rim. Slow to speak, never quite still.
inline void harmonica(Buf& b, double t, double d, double m, double v, double pan, double send = .7) {
    double f = mtof(m), at = .16 + .1 * rng.u(), rel = .55, w = rng.r(3.7, 4.9), p1 = rng.u(), p2 = rng.u(), hi = std::clamp(1.3 - f / 1600, .15, 1.); double a = rng.u() * TAU, c = rng.u() * TAU; SVF bf; double da = TAU * f / SR, dc = da * 1.0013; uint32_t sd = rng.s; Rng q{sd};
    b.voice(t, d + rel, pan, v * .32, send, [&](double x) { double e = sm(0, at, x) * (1 - sm(d, d + rel, x)), tr = 1 - .10 * (1 + std::sin(TAU * (w * x + p1))) - .05 * std::sin(TAU * (w * 2.07 * x + p2)), dr = 1 + .0011 * std::sin(TAU * (.31 * x + p2)); a += da * dr; c += dc; bf(q.n(), f, 18); return float(e * tr * (std::sin(a) + hi * .26 * std::sin(2 * a + .4) + hi * .10 * std::sin(3 * a) + hi * .045 * std::sin(4.02 * a) + .45 * std::sin(c) + .06 * bf.bp)); });
}
/// Struck glass: a few stretched partials that die at their own speeds. soft = felt stick, 1 = bare knuckle.
inline void glass(Buf& b, double t, double m, double v, double pan, double ring = 1, double hard = .5, double send = .5) {
    static const double R[5] = {1, 2.756, 5.404, 8.93, 2.0}, A[5] = {1, .30, .13, .06, .12}, D[5] = {1, .42, .20, .11, .6}; double f = mtof(m), T = ring * 1.7 * std::pow(660 / f, .45); double ph[5]; for (auto& p : ph) p = rng.u() * .3; double len = std::min(T * 1.5, 7.); Rng q{rng.s};
    LP lp; b.voice(t, len, pan, v * .5, send, [&](double x) { double s = 0; for (int i = 0; i < 5; i++) { double fi = f * R[i]; if (fi > SR * .42) continue; s += A[i] * (i && i < 4 ? .35 + 1.3 * hard : 1) * std::exp(-6.9 * x / (T * D[i])) * (std::sin(TAU * fi * x + ph[i]) + .35 * std::sin(TAU * fi * 1.0023 * x)); } double k = lp(q.n(), 5000) * std::exp(-x * 420) * .5 * hard; return float((s * .74 + k) * sm(0, .0012, x) * (1 - sm(len * .8, len, x))); });
}
/// Upright piano with felt between hammer and string: more thump than sparkle.
inline void felt(Buf& b, double t, double d, double m, double v, double pan, double send = .35) {
    double f = mtof(m), T = 3.6 * std::pow(220 / f, .42), rel = .22; int N = std::clamp(int(3600 / f), 2, 14); double am[14], dc[14], fr[14]; double sum = 0; for (int i = 0; i < N; i++) { int h = i + 1; am[i] = std::pow(h, -1.35) * std::exp(-(h - 1) * (.42 - .26 * v)) * (1 - .55 * std::pow(std::sin(M_PI * h / 7.3), 2) * (h > 3)); sum += am[i]; fr[i] = TAU * h * f * std::sqrt(1 + .00045 * h * h); dc[i] = 6.9 / (T / (1 + .32 * i)); } Rng q{rng.s}; LP lp, l2; double len = std::min(d + rel * 3, T * 1.3);
    b.voice(t, len, pan, v * .62, send, [&](double x) { double s = 0, da = x > d ? std::exp(-(x - d) / rel * 3) : 1; for (int i = 0; i < N; i++) s += am[i] * (.62 * std::exp(-dc[i] * 2.4 * x) + .38 * std::exp(-dc[i] * .7 * x)) * (std::sin(fr[i] * x) + .6 * std::sin(fr[i] * 1.0009 * x + .5)); double th = l2(lp(q.n(), 300), 300) * std::exp(-x * 55) * 2.2; return float((s / sum * 1.15 * da + th * .5) * sm(0, .004, x) * (1 - sm(len - .05, len, x))); });
}
/// Bass string plucked with a thumb.
inline void pizz(Buf& b, double t, double m, double v, double pan, double send = .25) {
    double f = mtof(m); b.voice(t, 1.3, pan, v * .7, send, [&](double x) { double s = 0; for (int h = 1; h <= 6; h++) s += std::pow(h, -1.5) * std::exp(-x * (3.2 + h * 1.9)) * std::sin(TAU * f * h * x * (1 + .012 * std::exp(-x * 30))); return float(s * sm(0, .005, x) * (1 - sm(1.2, 1.3, x))); });
}
/// Free reeds, three to a note and none of them in full agreement. wet = how far apart they are, in cents.
inline void reed(Buf& b, double t, double d, double m, double v, double pan, double bright = 1, double wet = 8, double send = .3) {
    double f = mtof(m), at = .045, rel = .09, c = std::pow(2, wet / 1200); Saw s1(rng.u()), s2(rng.u()), s3(rng.u()), s4(rng.u()); LP lp, l2; SVF bod, hp; double w = rng.r(4.4, 5.4), p = rng.u();
    b.voice(t, d + rel, pan, v * .30, send, [&](double x) { double e = sm(0, at, x) * (1 - sm(d, d + rel, x)) * (.9 + .1 * std::sin(TAU * (w * x * .5 + p))) * (1 - .22 * sm(0, 1.8, x)); double y = s1(f) + .8 * s2(f * c) + .8 * s3(f / c) + .4 * s4(f * .5); double z = l2(lp(y, 1500 * bright + f), 3200 * bright + f); bod(z, 900, 1.2); hp(z * .7 + bod.bp * .5, 130, .7); return float(hp.hi * e * .62); });
}
/// A small string section, low and close together.
inline void strings(Buf& b, double t, double d, double m, double v, double pan, double bright = 1, double at = .35, double send = .6) {
    double f = mtof(m), rel = .6; for (int k = 0; k < 4; k++) { double det = std::pow(2, rng.r(-9, 9) / 1200), w = rng.r(4.6, 5.8), p = rng.u(), of = rng.r(0, .03); Saw s(rng.u()); LP l1, l2; b.voice(t + of, d + rel, std::clamp(pan + (k - 1.5) * .22, -1., 1.), v * .15, send, [&](double x) { double e = sm(0, at, x) * (1 - sm(d, d + rel, x)), vb = 1 + .0032 * sm(.2, .9, x) * std::sin(TAU * (w * x + p)); double c = (500 + 900 * v * e) * bright + f * .8; return float(l2(l1(s(f * det * vb), c), c * 1.6) * e); }); }
}
/// Brass from the far end of the street. The harder it is blown the brighter it gets.
inline void brass(Buf& b, double t, double d, double m, double v, double pan, double bright = 1, double send = .6) {
    double f = mtof(m), at = .05 + .02 * rng.u(), rel = .12; for (int k = 0; k < 2; k++) { double det = std::pow(2, (k ? 5. : -4.) / 1200), p = rng.u(); Saw s(rng.u()); SVF lp; LP l2; b.voice(t + k * .006, d + rel, pan + (k ? .12 : -.12), v * .26, send, [&](double x) { double e = sm(0, at, x) * (1 - sm(d, d + rel, x)) * (1 - .25 * sm(.1, .6, x)); double pi = f * det * (1 - .012 * std::exp(-x * 38)) * (1 + .0035 * sm(.35, 1, x) * std::sin(TAU * (5.1 * x + p))); double c = f * (1.1 + 3.4 * bright * e * (.4 + v)); lp(s(pi), std::min(c, 3400.), .9); return float(l2(lp.lo, 2600) * e); }); }
}
/// People, more or less in tune. ah = 0 is a hum behind closed lips, 1 is an open mouth.
inline void choir(Buf& b, double t, double d, double m, double v, double pan, double ah = .5, double send = .8) {
    double f = mtof(m), at = .28, rel = .7; double F1 = 330 + 420 * ah, F2 = 780 + 420 * ah, F3 = 2500; for (int k = 0; k < 4; k++) { double det = std::pow(2, rng.r(-13, 13) / 1200), w = rng.r(4.6, 6.1), p = rng.u(), of = rng.r(0, .06); Saw s(rng.u()); SVF a, c, e3; LP l0; Rng q{rng.s + k * 77u}; b.voice(t + of, d + rel, std::clamp(pan + (k - 1.5) * .3, -1., 1.), v * .34, send, [&](double x) { double e = sm(0, at, x) * (1 - sm(d, d + rel, x)), vb = 1 + .005 * sm(.2, .8, x) * std::sin(TAU * (w * x + p)); double y = s(f * det * vb) + .05 * q.n(); a(y, std::max(F1, f), 5); c(y, F2, 6); e3(y, F3, 7); return float((a.bp * .42 + c.bp * .22 * (.4 + ah) + e3.bp * .05 * ah + l0(y, f) * .3) * e); }); }
}
struct Note { double t, d, m, v; };
/// The bowed saw: one line, one bow. It slides between notes because it cannot do anything else.
inline void bowedSaw(Buf& b, const vector<Note>& L, double t0, double tr, double v, double pan, double send = .8) {
    if (L.empty()) return; double end = L.back().t + L.back().d + .6, m = L[0].m, a = 0; size_t i = 0; Rng q{rng.s}; SVF bf; double amp = 0, since = 0;
    b.voice(t0, end, pan, v * .5, send, [&](double x) { while (i + 1 < L.size() && x >= L[i + 1].t) { i++; since = 0; } since += 1 / SR; bool on = x < L[i].t + L[i].d - .03 && x >= L[i].t; double tg = on ? L[i].v * (.75 + .25 * sm(0, .5, since)) : 0; amp += (tg - amp) * (1 - std::exp(-1 / ((on ? .09 : .16) * SR))); m += (L[i].m - m) * (1 - std::exp(-1 / (.055 * SR))); double f = mtof(m + tr + .28 * sm(.18, .7, since) * std::sin(TAU * 5.3 * x)); a += TAU * f / SR; bf(q.n(), f, 10); return float(amp * (std::sin(a) + .10 * std::sin(2 * a) + .05 * std::sin(3 * a) + .05 * bf.bp) * (1 - sm(end - .1, end, x))); });
}
/// A tin whistle for the pub end of the street.
inline void whistle(Buf& b, double t, double d, double m, double v, double pan, double send = .6) {
    double f = mtof(m), a = 0; Rng q{rng.s}; SVF bf; b.voice(t, d + .08, pan, v * .26, send, [&](double x) { double e = sm(0, .025, x) * (1 - sm(d, d + .08, x)); a += TAU * f * (1 + .004 * sm(.2, .5, x) * std::sin(TAU * 5.6 * x) - .02 * std::exp(-x * 60)) / SR; bf(q.n(), f, 6); return float(e * (std::sin(a) + .18 * std::sin(2 * a) + .05 * std::sin(3 * a) + .22 * bf.bp)); });
}
inline void thud(Buf& b, double t, double v, double f0 = 92, double f1 = 46, double dec = 9, double send = .3) { LP lp; Rng q{rng.s}; double a = 0; b.voice(t, .7, 0, v, send, [&](double x) { a += TAU * (f1 + (f0 - f1) * std::exp(-x * 34)) / SR; return float((std::sin(a) * std::exp(-x * dec) + lp(q.n(), 500) * std::exp(-x * 60) * .7) * sm(0, .003, x) * (1 - sm(.6, .7, x))); }); }
inline void brush(Buf& b, double t, double v, double pan, double fc = 4200, double len = .16, double send = .3) { SVF f; Rng q{rng.s}; b.voice(t, len * 2, pan, v * .5, send, [&](double x) { f(q.n(), fc, .8); return float(f.bp * sm(0, len * .25, x) * std::exp(-x / len * 3.2) * (1 - sm(len * 1.7, len * 2, x))); }); }
inline void knock(Buf& b, double t, double v, double f, double pan, double send = .3) { Rng q{rng.s}; LP lp; b.voice(t, .22, pan, v * .7, send, [&](double x) { return float((std::sin(TAU * f * x) * std::exp(-x * 42) + .5 * std::sin(TAU * f * 2.31 * x) * std::exp(-x * 70) + .3 * std::sin(TAU * f * 4.7 * x) * std::exp(-x * 120) + lp(q.n(), 2500) * std::exp(-x * 260) * .8) * sm(0, .001, x) * (1 - sm(.2, .22, x))); }); }
/// A proper bell, with the flat third that makes it a bell. m is the note you hear.
inline void bell(Buf& b, double t, double m, double v, double pan, double ring = 1, double send = .6) {
    static const double R[8] = {.5, 1, 1.183, 1.506, 2, 2.514, 2.662, 4.17}, A[8] = {.55, .8, .5, .22, .75, .2, .16, .14}, D[8] = {1.3, 1, .75, .55, .5, .35, .3, .2}; double f = mtof(m), T = ring * 4.2 * std::pow(300 / f, .4), len = std::min(T * 1.2, 7.5); double ph[8]; for (auto& p : ph) p = rng.u() * TAU;
    b.voice(t, len, pan, v * .3, send, [&](double x) { double s = 0; for (int i = 0; i < 8; i++) if (f * R[i] < SR * .42) s += A[i] * std::exp(-6.9 * x / (T * D[i])) * std::sin(TAU * f * R[i] * (1 + .0006 * std::sin(TAU * .7 * x + i)) * x + ph[i]); return float(s * sm(0, .003, x) * (1 - sm(len * .75, len, x))); });
}

// ---------------------------------------------------------------- reading music
inline double spell(const string& s) { static const int pc[7] = {9, 11, 0, 2, 4, 5, 7}; int p = pc[s[0] - 'A'], i = 1; while (i < (int)s.size() && (s[i] == '#' || s[i] == 'b')) p += s[i++] == '#' ? 1 : -1; return 12 * (atoi(s.c_str() + i) + 1) + p; }
/// "A4:2 D5:1 | r:3" to notes. Lengths in beats, r is a rest, a bar line is only for people.
inline vector<Note> tune(const string& s, double beat, double legato = .97) { vector<Note> o; double t = 0; size_t i = 0; while (i < s.size()) { while (i < s.size() && (s[i] == ' ' || s[i] == '|' || s[i] == '\n')) i++; size_t j = i; while (j < s.size() && s[j] != ' ' && s[j] != '\n') j++; if (j == i) break; string w = s.substr(i, j - i); i = j; size_t c = w.find(':'); double d = c == string::npos ? 1 : atof(w.c_str() + c + 1); string p = w.substr(0, c); if (p != "r") o.push_back({t * beat, d * beat * legato, spell(p), 1}); t += d; } return o; }
struct Chord { int bass; vector<int> pcs; };
inline vector<Chord> chords(const string& s) {
    vector<Chord> o; size_t i = 0; while (i < s.size()) { while (i < s.size() && (s[i] == ' ' || s[i] == '|')) i++; size_t j = i; while (j < s.size() && s[j] != ' ') j++; if (j == i) break; string w = s.substr(i, j - i); i = j; string bs; size_t sl = w.find('/'); if (sl != string::npos) { bs = w.substr(sl + 1); w = w.substr(0, sl); } size_t k = 1; if (k < w.size() && (w[k] == '#' || w[k] == 'b')) k++; int r = (int)spell(w.substr(0, k) + "0") % 12; string q = w.substr(k); Chord c; bool mn = q[0] == 'm'; c.pcs = {r, (r + (q == "sus" ? 5 : mn ? 3 : 4)) % 12, (r + 7) % 12}; if (q == "7" || q == "m7") c.pcs.push_back((r + 10) % 12); if (q == "maj7") c.pcs.push_back((r + 11) % 12); if (q == "6") c.pcs.push_back((r + 9) % 12); if (q == "add9") c.pcs.push_back((r + 2) % 12); c.bass = bs.empty() ? r : (int)spell(bs + "0") % 12; o.push_back(c); } return o;
}
/// The first n chord notes at or above a floor.
inline vector<int> stack(const Chord& c, int from, int n) { vector<int> o; for (int m = from; (int)o.size() < n; m++) for (int p : c.pcs) if (m % 12 == p) { o.push_back(m); break; } return o; }
inline int low(const Chord& c, int from) { int m = from; while (m % 12 != c.bass) m++; return m; }
