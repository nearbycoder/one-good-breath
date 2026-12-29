// The score. One key (D and its relatives), one pulse (a waltz at 96), one set of chords. Each place has its own tune over the same sixteen bars,
// so that at the end, when everybody turns up, all five can be played at once.
#include "synth.h"
const double Q = .625, BAR = 3 * Q; string OUT; bool WAVs = true;
const char* CA = "D D/F# G Gadd9 Bm Em A7 A D D/F# G Em D/A A7 D Dadd9";
const char* T1 = "A4:2 D5:1 | F#5:3 | G5:2 D5:1 | B4:3 | D5:2 C#5:1 | B4:2 E5:1 | C#5:3 | A4:2 r:1 | A4:2 D5:1 | F#5:2 A5:1 | B5:2 A5:1 | G5:2 E5:1 | F#5:1 D5:1 E5:1 | E5:2 C#5:1 | D5:3 | D5:2 r:1";
const char* T2 = "A4:.5 B4:.5 A4:1 F#4:1 | D4:1 F#4:1 A4:1 | B4:1.5 C#5:.5 D5:1 | B4:2 r:1 | D5:.5 C#5:.5 B4:1 F#4:1 | G4:1 B4:1 E5:1 | C#5:1 B4:.5 C#5:.5 E5:1 | A4:2 r:1 | A4:.5 B4:.5 A4:1 F#4:1 | D4:1 F#4:1 A4:1 | B4:1.5 C#5:.5 D5:1 | E5:2 D5:1 | F#5:1 D5:1 A4:1 | B4:1 C#5:1 E5:1 | D5:3 | D5:1 r:2";
const char* T3 = "D4:1.5 E4:.5 D4:1 | F#4:2 A4:1 | B4:3 | A4:1.5 G4:.5 D4:1 | F#4:2 B3:1 | E4:1.5 F#4:.5 G4:1 | E4:2 C#4:1 | A3:3 | D4:1.5 E4:.5 D4:1 | F#4:2 A4:1 | D5:2 B4:1 | G4:1.5 F#4:.5 E4:1 | F#4:2 D4:1 | E4:2 C#4:1 | D4:3 | D4:2 r:1";
const char* T4 = "D6:3 | A5:3 | B5:3 | D6:2 B5:1 | F#5:3 | G5:2 B5:1 | A5:3 | C#6:3 | D6:3 | F#6:2 D6:1 | B5:3 | G5:2 B5:1 | A5:3 | G5:2 E5:1 | F#5:6";
const char* T5 = "F#4:3 | A4:3 | D5:3 | B4:3 | D5:2 C#5:1 | E5:3 | E5:2 D5:1 | C#5:3 | D5:3 | F#5:3 | G5:2 F#5:1 | E5:3 | F#5:3 | E5:3 | D5:6";
// second halves: each place goes somewhere of its own
const char* CB1 = "G G D/F# D/F# Em A7 D D G A F#m Bm Em A7 Dsus A7", *B1 = "B4:2 D5:1 | G5:3 | F#5:2 E5:1 | D5:3 | E5:1 D5:1 B4:1 | C#5:2 E5:1 | D5:2 A4:1 | F#4:3 | B4:2 D5:1 | E5:2 C#5:1 | A5:2 F#5:1 | D5:3 | G5:2 E5:1 | C#5:1 B4:1 C#5:1 | D5:3 | r:3";
const char* CB2 = "A A7 D D A A7 Bm Bm G G D/F# D/F# Em A7 D A7", *B2 = "E4:1 A4:1 C#5:1 | E5:1.5 D5:.5 C#5:1 | D5:1 A4:1 F#4:1 | D4:2 r:1 | E4:1 A4:1 C#5:1 | E5:1.5 G5:.5 E5:1 | F#5:3 | D5:2 r:1 | B4:1 D5:1 G5:1 | F#5:.5 E5:.5 D5:1 B4:1 | A4:1 D5:1 F#5:1 | E5:.5 D5:.5 A4:1 F#4:1 | G4:1 B4:1 D5:1 | C#5:1 E5:1 G5:1 | D5:3 | r:3";
const char* CB3 = "Bm Bm G A Bm Bm G F#m G D/F# Em Bm G A Bm A", *B3 = "B3:1.5 C#4:.5 D4:1 | F#4:2 D4:1 | E4:1.5 D4:.5 B3:1 | C#4:3 | B3:1.5 C#4:.5 D4:1 | F#4:2 B4:1 | A4:1.5 G4:.5 D4:1 | F#4:3 | G4:2 B4:1 | A4:2 F#4:1 | G4:1.5 F#4:.5 E4:1 | D4:3 | B3:1 D4:1 G4:1 | E4:2 C#4:1 | B3:3 | r:3";
const char* CB4 = "Gmaj7 A/G Gmaj7 A/G F#m Bm Em Em Gmaj7 A/G F#m Bm Em G/A A7 A7", *B4 = "B5:3 | C#6:3 | D6:2 B5:1 | A5:3 | A5:2 C#6:1 | D6:3 | B5:2 G5:1 | E5:3 | B5:3 | E6:3 | C#6:2 A5:1 | F#5:3 | G5:2 B5:1 | D6:3 | C#6:6";
const char* CB5 = "Bm A G D/F# Em Bm G A Bm A/C# D G D/A A7 G A7", *B5 = "D5:3 | C#5:2 E5:1 | D5:2 B4:1 | A4:3 | G4:2 B4:1 | D5:3 | B4:2 D5:1 | C#5:3 | F#5:3 | E5:2 A5:1 | A5:2 F#5:1 | G5:3 | F#5:2 D5:1 | E5:2 C#5:1 | D5:3 | C#5:3";

double J(double a = .008) { return rng.r(-a, a); }
enum Ins { Gh, Gl, Pno, Acc, Str, Brs, Cho, Whi };
void put(Buf& b, Ins i, double t, double d, double m, double v, double pan) {
    v *= rng.r(.92, 1.06); switch (i) { case Gh: harmonica(b, t, d, m, v, pan); break; case Gl: glass(b, t, m, v, pan, 1, .4); break; case Pno: felt(b, t, d * 1.2, m, v, pan); break; case Acc: reed(b, t, d, m, v, pan); break; case Str: strings(b, t, d, m, v, pan, 1, .18); break; case Brs: brass(b, t, d, m, v, pan); break; case Cho: choir(b, t, d, m, v, pan, .7); break; case Whi: whistle(b, t, d, m, v, pan); } }
void line(Buf& b, Ins i, const vector<Note>& L, double t0, double tr, double v, double pan) { for (auto& n : L) put(b, i, t0 + n.t + J(), n.d, n.m + tr, v * n.v * (std::fmod(n.t + 1e-6, BAR) < .01 ? 1.06 : .95), pan); }
/// The same line a third or so below, on notes the chord agrees with.
void under(Buf& b, Ins i, const vector<Note>& L, const vector<Chord>& c, double t0, double tr, double v, double pan) { for (auto& n : L) { auto& k = c[std::min((int)(n.t / BAR + 1e-6), (int)c.size() - 1)]; int m = n.m - 3; for (int g = 0; g < 6; g++, m--) { bool ok = false; for (int p : k.pcs) ok |= m % 12 == p; if (ok) break; } put(b, i, t0 + n.t + J(), n.d, m + tr, v, pan); } }
/// Long chords, one per bar (or held while the harmony holds), gently voice-led by staying in one register.
void pad(Buf& b, Ins i, const vector<Chord>& c, double t0, int from, int n, double v, double wide, double ah = .4) {
    for (size_t k = 0; k < c.size(); k++) { auto s = stack(c[k], from, n); double d = BAR; for (int j = 0; j < n; j++) { double pan = n > 1 ? wide * (2. * j / (n - 1) - 1) : 0, t = t0 + k * BAR - .04; if (i == Gh) harmonica(b, t, d, s[j], v, pan, .8); else if (i == Str) strings(b, t, d, s[j], v, pan, .8, .5); else if (i == Cho) choir(b, t, d, s[j], v, pan, ah); else if (i == Acc) reed(b, t, d * .96, s[j], v, pan, .7, 6); else put(b, i, t, d, s[j], v, pan); } } }
void bass(Buf& b, int how, const vector<Chord>& c, double t0, double v) { for (size_t k = 0; k < c.size(); k++) { int m = low(c[k], 36); double t = t0 + k * BAR + J(.005); if (how == 0) { pizz(b, t, m, v, 0); if (k % 2) pizz(b, t + 2 * Q, m + (c[k].pcs[2] + 24 - c[k].bass) % 12, v * .55, 0); } if (how == 1) brass(b, t, Q * .8, m, v, -.1, .55, .35); if (how == 2) strings(b, t - .05, BAR, m, v, 0, .7, .3, .4); if (how == 3) felt(b, t, BAR, m, v, -.15); if (how == 4) { strings(b, t - .05, BAR, m, v, .1, .7, .3, .4); strings(b, t - .05, BAR, m - 12, v * .8, -.1, .6, .3, .3); } } }
/// Beats two and three: the pah and the other pah.
void pah(Buf& b, Ins i, const vector<Chord>& c, double t0, int from, int n, double v, double len = .5) { for (size_t k = 0; k < c.size(); k++) { auto s = stack(c[k], from, n); for (int q = 1; q < 3; q++) for (int j = 0; j < n; j++) put(b, i, t0 + (k * 3 + q) * Q + J() + (i == Pno ? j * .012 : 0), Q * len, s[j], v * (q == 1 ? 1 : .82), (j - 1) * .25); } }
/// Running quavers up and down a chord.
void ripple(Buf& b, Ins i, const vector<Chord>& c, double t0, int from, double v, int shape, double wide) { static const int S[3][6] = {{0, 1, 2, 3, 2, 1}, {0, 2, 1, 3, 2, 4}, {4, 3, 2, 1, 2, 3}}; for (size_t k = 0; k < c.size(); k++) { auto s = stack(c[k], from, 5); for (int q = 0; q < 6; q++) put(b, i, t0 + k * BAR + q * Q / 2 + J(.006), Q * .6, s[S[shape][q]], v * (q ? .72 + .1 * (q == 3) : 1), wide * std::sin(q * 1.05 + k)); } }

vector<Chord> cat(vector<Chord> a, const vector<Chord>& b) { a.insert(a.end(), b.begin(), b.end()); return a; }
void write(Buf& b, const string& n, bool mono) { b.save(OUT + "/" + n + ".wav", mono); }
/// Rooms, then every stem to its own share (rel, in LU against its neighbours), one common gain to the target for all of them together, one common limiter, files. Stems from number `stereo` on are written in mono.
void finish(vector<Buf*> v, vector<string> names, vector<double> rel, double target, double room, double wet, double damp = 4200, int stereo = 1) {
    Buf sum(v[0]->n / SR, v[0]->loop); for (size_t i = 0; i < v.size(); i++) { auto* b = v[i]; b->room(room, damp, wet); if ((int)i >= stereo) for (int k = 0; k < b->n; k++) b->l[k] = b->r[k] = (b->l[k] + b->r[k]) * .5f; b->gain(dbg(-24 + rel[i] - lufs(*b))); sum.add(*b, 1); }
    double g = dbg(target - lufs(sum)); for (auto* b : v) b->gain(g); limit(v, dbg(-1.6)); Buf s2(v[0]->n / SR, v[0]->loop); for (auto* b : v) s2.add(*b, 1);
    printf("%-14s sum %.1f LUFS peak %.1f dB  stems", names[0].c_str(), lufs(s2), 20 * std::log10(s2.peak())); for (size_t i = 0; i < v.size(); i++) { printf(" %.1f", lufs(*v[i])); write(*v[i], names[i], (int)i >= stereo); } puts("");
}

void place(int p) {
    const double L = 32 * BAR, H = 16 * BAR; Buf bed(L, true), mov(L, true), joy(L, true); auto A = chords(CA); const char* cb[5] = {CB1, CB2, CB3, CB4, CB5}; const char* ta[5] = {T1, T2, T3, T4, T5}; const char* tb[5] = {B1, B2, B3, B4, B5}; auto B = chords(cb[p]), C = cat(A, B); auto a = tune(ta[p], Q), b = tune(tb[p], Q), one = tune(T1, Q); rng.s = 77 + p * 131;
    static const char* nm[5] = {"bench", "square", "harbour", "observatory", "crater"}; double room = 2.2, wet = .5, damp = 4200;
    if (p == 0) { // a felt piano in a stone room, and one wet finger on a glass
        line(bed, Pno, a, 0, 0, .80, .08); line(bed, Pno, b, H, 0, .74, .08); bass(bed, 3, C, 0, .50); pah(bed, Pno, C, 0, 54, 2, .26, 1.4); pad(bed, Gh, C, 0, 50, 2, .10, .5);
        bass(mov, 0, C, 0, .52); ripple(mov, Gl, C, 0, 74, .13, 0, .6); for (int k = 0; k < 32; k++) { brush(mov, (k * 3 + 1) * Q + J(), .13, .3); brush(mov, (k * 3 + 2) * Q + J(), .10, .35); }
        line(joy, Gh, a, 0, 12, .42, -.1); line(joy, Gh, b, H, 12, .40, -.1); under(joy, Str, a, A, 0, 0, .36, .3); under(joy, Str, b, B, H, 0, .36, .3); for (int k = 0; k < 32; k += 2) glass(joy, k * BAR, stack(C[k], 86, 1)[0], .20, .5, 1.2, .3); wet = .42; }
    if (p == 1) { // the Near Miss has a band, but it is raining, so at first only the cornet came
        line(bed, Brs, a, 0, 0, .52, -.1); line(bed, Brs, b, H, 0, .50, -.1); pad(bed, Str, C, 0, 50, 3, .17, .6); bass(bed, 2, C, 0, .26);
        bass(mov, 1, C, 0, .62); pah(mov, Brs, C, 0, 57, 3, .20, .42); for (int k = 0; k < 32; k++) { thud(mov, k * BAR, .30, 80, 50, 14); for (int q = 1; q < 3; q++) brush(mov, (k * 3 + q) * Q + J(.004), .22, .2, 3600, .12); if (k % 4 == 3) for (int q = 0; q < 3; q++) brush(mov, (k * 3 + 2 + q / 3.) * Q, .13, .2, 3600, .08); }
        under(joy, Brs, a, A, 0, 0, .34, .3); under(joy, Brs, b, B, H, 0, .34, .3); line(joy, Whi, a, 0, 12, .25, .4); line(joy, Whi, b, H, 12, .25, .4); line(joy, Gl, a, 0, 24, .17, -.4); line(joy, Gl, b, H, 24, .17, -.4); pad(joy, Brs, B, H, 50, 2, .15, .5); for (int k = 0; k < 32; k++) for (int q = 1; q < 3; q++) brush(joy, (k * 3 + q) * Q, .12, -.35, 7000, .07); room = 1.9; wet = .55; damp = 3400; }
    if (p == 2) { // an accordion that has been to sea
        line(bed, Acc, a, 0, 0, .60, .1); line(bed, Acc, b, H, 0, .60, .1); pad(bed, Acc, C, 0, 50, 2, .17, .5); bass(bed, 2, C, 0, .32);
        for (int k = 0; k < 32; k++) { auto s = stack(C[k], 50, 4); double t = k * BAR; static const int o[4] = {0, 2, 1, 3}; static const double w[4] = {0, 1, 1.5, 2}; for (int q = 0; q < 4; q++) felt(mov, t + w[q] * Q + J(), Q, s[o[q]], q ? .34 : .46, -.25 + q * .15); thud(mov, t, .26, 84, 52, 15); knock(mov, t + 2 * Q + J(), .10, 310, .4); if (k % 2) knock(mov, t + 2.5 * Q + J(), .06, 370, .45); } bass(mov, 0, C, 0, .46);
        bowedSaw(joy, a, 0, 12, .30, .3); bowedSaw(joy, b, H, 12, .30, .3); under(joy, Acc, a, A, 0, 0, .34, -.3); under(joy, Acc, b, B, H, 0, .34, -.3); for (int k = 0; k < 32; k += 4) bell(joy, k * BAR, stack(C[k], 62, 1)[0], .24, -.5); pad(joy, Gh, C, 0, 69, 2, .10, .6); room = 2.6; wet = .46; damp = 3000; }
    if (p == 3) { // above the clouds: a bowed saw, and somebody counting stars on glasses
        bowedSaw(bed, a, 0, 0, .36, .1); bowedSaw(bed, b, H, 0, .36, .1); pad(bed, Gh, C, 0, 57, 3, .17, .6); bass(bed, 2, C, 0, .28);
        ripple(mov, Gl, C, 0, 69, .26, 1, .7); bass(mov, 0, C, 0, .42); for (int k = 0; k < 32; k += 1) glass(mov, k * BAR + 2.5 * Q, stack(C[k], 88, 2)[k & 1], .10, k & 1 ? .7 : -.7, .8, .3);
        pad(joy, Str, C, 0, 55, 3, .26, .7); pad(joy, Cho, C, 0, 62, 2, .20, .5, .1); line(joy, Pno, one, 0, 12, .30, -.2); ripple(joy, Pno, B, H, 62, .24, 0, .4); for (int k = 0; k < 32; k += 4) bell(joy, k * BAR, stack(C[k], 74, 1)[0], .14, .4); room = 4; wet = .55; damp = 5600; }
    if (p == 4) { // a hymn for something large that fell over
        pad(bed, Str, C, 0, 50, 3, .26, .6); bass(bed, 4, C, 0, .34); line(bed, Gh, a, 0, 0, .52, 0); line(bed, Gh, b, H, 0, .52, 0);
        for (int k = 0; k < 32; k++) { double t = k * BAR; thud(mov, t, .52, 70, 40, 6, .6); if (k % 2) thud(mov, t + 2 * Q, .26, 66, 40, 8, .6); auto s = stack(C[k], 50, 4); for (int q = 0; q < 9; q++) felt(mov, t + q * Q / 3 + J(.005), Q * .5, s[(q % 3) + (q / 3 == 1)], q % 3 ? .22 : .32, -.3 + .1 * (q % 3)); } bass(mov, 0, C, 0, .4);
        line(joy, Cho, a, 0, 0, .44, 0); line(joy, Cho, b, H, 0, .44, 0); under(joy, Cho, a, A, 0, 0, .30, .3); under(joy, Cho, b, B, H, 0, .30, .3); pad(joy, Brs, C, 0, 50, 3, .16, .6); line(joy, Gl, one, 0, 12, .24, .3); ripple(joy, Gl, B, H, 74, .15, 0, .6); for (int k = 0; k < 32; k += 4) bell(joy, k * BAR, stack(C[k], 50, 1)[0], .30, -.3, 1.2); room = 3.6; wet = .55; damp = 4600; }
    string n = nm[p]; finish({&bed, &mov, &joy}, {"m_" + n + "_bed", "m_" + n + "_move", "m_" + n + "_joy"}, {3, p == 1 || p == 3 ? .5 : 0, 1}, -16, room, wet, damp);
}

/// Sixteen bars, six layers, five tunes at once. Layer k comes in on finale beat k.
void finale() {
    const double L = 16 * BAR; vector<Buf> s; for (int i = 0; i < 7; i++) s.emplace_back(L, true); auto A = chords(CA); rng.s = 4242; auto t1 = tune(T1, Q), t2 = tune(T2, Q), t3 = tune(T3, Q), t4 = tune(T4, Q), t5 = tune(T5, Q);
    pad(s[0], Gh, A, 0, 50, 3, .22, .5); bass(s[0], 2, A, 0, .34); for (int k = 0; k < 16; k++) { thud(s[0], k * BAR, .30, 62, 40, 8, .5); }                       // breath and pulse
    line(s[1], Pno, t1, 0, 0, .74, .1); line(s[1], Gh, t1, 0, 12, .30, -.1); pah(s[1], Pno, A, 0, 54, 2, .24, 1.2);                                              // the bench
    line(s[2], Brs, t2, 0, 0, .40, -.35); bass(s[2], 1, A, 0, .5); pah(s[2], Brs, A, 0, 57, 3, .15, .42); for (int k = 0; k < 16; k++) for (int q = 1; q < 3; q++) brush(s[2], (k * 3 + q) * Q, .18, .2, 3600, .12); // the square
    line(s[3], Acc, t3, 0, 0, .50, .35); under(s[3], Acc, t3, A, 0, 0, .26, .4); for (int k = 0; k < 16; k++) { knock(s[3], (k * 3 + 2) * Q, .10, 310, .4); } bass(s[3], 0, A, 0, .4); // the harbour
    bowedSaw(s[4], t4, 0, 0, .30, .25); ripple(s[4], Gl, A, 0, 74, .22, 1, .7);                                                                               // the hill
    line(s[5], Cho, t5, 0, 0, .46, 0); under(s[5], Cho, t5, A, 0, 0, .30, -.3); pad(s[5], Str, A, 0, 50, 4, .30, .7); bass(s[5], 4, A, 0, .3);                      // the crater
    pad(s[6], Brs, A, 0, 50, 4, .24, .7); line(s[6], Gl, t1, 0, 24, .26, .4); line(s[6], Str, t1, 0, 12, .34, -.2); for (int k = 0; k < 16; k++) { thud(s[6], k * BAR, .6, 70, 38, 5, .6); if (k % 4 == 3) for (int q = 0; q < 6; q++) thud(s[6], (k * 3 + 1.5 + q * .25) * Q, .10 + q * .05, 70, 42, 9, .6); if (k % 2 == 0) bell(s[6], k * BAR, stack(A[k], 62, 1)[0], .34, -.4, 1.1); } // everybody
    vector<Buf*> v; vector<string> n; for (int i = 0; i < 7; i++) { v.push_back(&s[i]); n.push_back("m_finale_" + std::to_string(i)); } finish(v, n, {0, 1.5, .5, .5, 0, 2, 1.5}, -14.5, 3.6, .5, 4600, 1);
}

/// Let go. A breath of nothing, one struck glass, then the light goes home through every place it has been, and stops on a marble.
/// Written to the pictures (Stage/Finale.cs): up until 11 s, crater 11.4, hill 14.8, harbour 18.2, square 21.6, the bench 25, the marble 29.6, credits at 37.6.
void letgo() {
    Buf b(40, false); rng.s = 99; double t = .35; glass(b, t, 74, .9, 0, 2.2, .7, .9); glass(b, t, 86, .4, .2, 2, .5, .9); harmonica(b, t + .1, 6.5, 62, .30, -.2); harmonica(b, t + .6, 6, 69, .3, .2);
    const double up[9] = {74, 78, 81, 86, 88, 90, 93, 98, 102}; for (int i = 0; i < 9; i++) { harmonica(b, t + 1.8 + i * .82, 3.4, up[i], .34 - i * .022, (i % 3 - 1) * .4); glass(b, t + 1.8 + i * .82, up[i], .10, (i % 3 - 1) * -.5, 1.4, .3, .9); }
    auto z = chords("D G Gmaj7 D"); double s = 4.2; for (int k = 0; k < 2; k++) for (int j = 0; j < 4; j++) { int m = stack(z[k], 50, 4)[j]; strings(b, s + k * 3.6, 3.6, m, .20 + .10 * k, j * .4 - .6, 1, 1.2); choir(b, s + .4 + k * 3.6, 3.3, m + 12, .12 + .10 * k, j * .4 - .6, .5 + .3 * k); } strings(b, s, 3.6, 38, .34, 0, 1, 1.5); strings(b, s + 3.6, 3.6, 43, .4, 0, 1, .8);
    const double u = 3.4, q = u / 6; auto hold = [&](double at, double d, const char* c, double v) { auto k = chords(c)[0]; auto x = stack(k, 50, 3); strings(b, at, d, low(k, 36), v, 0, .9, .3); for (int j = 0; j < 3; j++) strings(b, at, d, x[j], v * .6, j * .5 - .5, .8, .3); }; auto frag = [&](const char* x, Ins i, double at, double tr, double v, double pan) { line(b, i, tune(x, q), at, tr, v, pan); };
    s = 11.4; hold(s, u, "D/F#", .40); frag("F#4:2 A4:2 D5:2", Cho, s, 0, .5, -.2); frag("F#4:2 A4:2 D5:2", Cho, s, 12, .34, .2); bell(b, s, 50, .4, -.3, 1.3); thud(b, s, .6, 70, 38, 5, .6);              // the crater
    s += u; hold(s, u, "G", .30); bowedSaw(b, tune("B5:2 D6:1 F#6:3", q), s, 0, .42, .3); for (int i = 0; i < 6; i++) glass(b, s + i * q, stack(chords("G")[0], 79, 6)[i], .16, i * .3 - .7, 1, .4, .6);                       // the hill
    s += u; hold(s, u, "Em7", .26); frag("D4:1.5 E4:.5 G4:1 B4:3", Acc, s, 0, .56, .2); bell(b, s + 3 * q, 62, .16, -.5);                                                                                                       // the harbour
    s += u; hold(s, u, "A7", .24); frag("A4:.5 B4:.5 A4:1 G4:1 E4:1 C#4:2", Brs, s, 0, .52, -.3); brass(b, s, u * .9, 45, .3, .1, .5);                                                                                       // the square
    s += u + .3; felt(b, s + .2, 1.6, 69, .74, 0); felt(b, s + 1.7, .9, 74, .74, 0); felt(b, s + 2.6, 5, 78, .8, 0); felt(b, s + 2.6, 5, 38, .5, 0); felt(b, s + 2.6, 5, 57, .3, 0); harmonica(b, s + 2.6, 5, 66, .2, -.3); harmonica(b, s + 2.7, 4.8, 74, .16, .3);
    glass(b, 29.7, 86, .62, .1, 1.8, .6, .8); glass(b, 29.78, 98, .18, .1, 1.3, .6, .8); felt(b, 32, 1, 81, .4, 0); felt(b, 32.9, 5, 78, .42, 0); felt(b, 32.9, 5, 50, .34, 0); harmonica(b, 32.9, 3.6, 81, .10, .2);
    b.room(4.2, 5200, .6); b.gain(dbg(-17.5 - lufs(b))); limit({&b}, dbg(-1.6)); b.edges(.002, 1.5); printf("letgo %.1f LUFS\n", lufs(b)); write(b, "m_letgo", false);
}

/// A band of everybody. which: 0 = credits, forty bars. 1 = the 45 second cut for the title and the trailer.
void band(int which) {
    auto A = chords(CA), B = chords(CB1); auto t1 = tune(T1, Q), t2 = tune(T2, Q), t3 = tune(T3, Q), t4 = tune(T4, Q), t5 = tune(T5, Q), b1 = tune(B1, Q); double H = 16 * BAR; rng.s = 2026 + which;
    auto cut = [](vector<Note> v, double a, double z) { vector<Note> o; for (auto n : v) if (n.t >= a - .01 && n.t < z - .01) { n.t -= a; o.push_back(n); } return o; }; auto sub = [](const vector<Chord>& c, int a, int z) { return vector<Chord>(c.begin() + a, c.begin() + z); };
    if (which == 0) {
        Buf b(49 * BAR + 5, false); double t = .2; // first time quietly
        line(b, Pno, t1, t, 0, .8, .1); bass(b, 3, A, t, .5); pah(b, Pno, A, t, 54, 2, .28, 1.3); pad(b, Gh, A, t, 57, 2, .12, .5); auto a2 = sub(A, 8, 16); line(b, Gh, cut(t1, 8 * BAR, H), t + 8 * BAR, 12, .34, -.2); pad(b, Str, a2, t + 8 * BAR, 50, 3, .2, .6);
        t += H; line(b, Str, b1, t, 12, .34, -.2); line(b, Acc, b1, t, 0, .42, .3); bass(b, 1, B, t, .5); pah(b, Brs, B, t, 57, 3, .16, .42); pad(b, Str, B, t, 50, 3, .22, .6); ripple(b, Gl, B, t, 74, .14, 0, .6); for (int k = 0; k < 16; k++) { thud(b, t + k * BAR, .34, 80, 50, 12); for (int q = 1; q < 3; q++) brush(b, t + (k * 3 + q) * Q, .2, .2, 3600, .12); }
        t += H; line(b, Str, t1, t, 12, .42, -.2); line(b, Brs, t1, t, 0, .46, 0); line(b, Brs, t2, t, 0, .24, -.4); line(b, Acc, t3, t, 0, .36, .4); bowedSaw(b, t4, t, 0, .22, .3); line(b, Cho, t5, t, 0, .36, 0); bass(b, 1, A, t, .5); bass(b, 4, A, t, .3); pah(b, Brs, A, t, 57, 3, .17, .42); pad(b, Str, A, t, 50, 4, .24, .7); line(b, Gl, t1, t, 24, .22, .4); for (int k = 0; k < 16; k++) { thud(b, t + k * BAR, .5, 74, 42, 8, .5); for (int q = 1; q < 3; q++) brush(b, t + (k * 3 + q) * Q, .22, .2, 3600, .12); if (k % 4 == 0) bell(b, t + k * BAR, stack(A[k], 62, 1)[0], .3, -.4); }
        t += H; auto z = chords("D"); for (int j = 0; j < 5; j++) { strings(b, t, 4.4, stack(z[0], 50, 5)[j], .3, j * .3 - .6); choir(b, t, 4.4, stack(z[0], 57, 5)[j], .2, j * .3 - .6, .7); } strings(b, t, 4.6, 38, .4, 0); thud(b, t, .6, 70, 38, 5, .6); bell(b, t, 62, .4, -.3, 1.3); felt(b, t + 3 * Q, 1.2, 69, .6, 0); felt(b, t + 5 * Q, .8, 74, .6, 0); felt(b, t + 6 * Q, 5, 78, .6, 0); glass(b, t + 9 * Q, 86, .5, .2, 1.6, .5, .8);
        b.room(3, 4400, .5); b.gain(dbg(-16 - lufs(b))); limit({&b}, dbg(-1.6)); b.edges(.002, 2); printf("credits %.1f LUFS %.1f s\n", lufs(b), b.n / SR); write(b, "m_credits", false);
    } else {
        Buf b(45, false); double t = .1; // four bars of glass, eight of piano, eight of everybody, one breath of nothing, and the tag
        auto c0 = chords("D Dadd9 G A7"); pad(b, Gh, c0, t, 57, 3, .26, .6); glass(b, t, 86, .5, .2, 1.6, .5, .8); for (int k = 1; k < 4; k++) glass(b, t + k * BAR, stack(c0[k], 81, 1)[0], .3, k * .3 - .6, 1.2, .4); line(b, Gh, tune("A4:2 D5:1 F#5:3 r:1 A5:2 E5:3", Q), t, 12, .34, 0);
        t += 4 * BAR; auto a1 = sub(A, 0, 8), a2 = sub(A, 8, 16); line(b, Pno, cut(t1, 0, 8 * BAR), t, 0, .85, .1); bass(b, 3, a1, t, .5); bass(b, 0, a1, t, .4); pah(b, Pno, a1, t, 54, 2, .28, 1.3); ripple(b, Gl, a1, t, 74, .13, 0, .6); pad(b, Str, sub(A, 4, 8), t + 4 * BAR, 50, 3, .24, .6); for (int k = 4; k < 8; k++) { thud(b, t + k * BAR, .3, 80, 50, 12); for (int q = 1; q < 3; q++) brush(b, t + (k * 3 + q) * Q, .14 + .02 * k, .2, 3600, .12); }
        t += 8 * BAR; auto m1 = cut(t1, 8 * BAR, 14 * BAR), m2 = cut(t2, 8 * BAR, 14 * BAR), m3 = cut(t3, 8 * BAR, 14 * BAR), m4 = cut(t4, 8 * BAR, 14 * BAR), m5 = cut(t5, 8 * BAR, 14 * BAR); auto e = sub(A, 8, 14); line(b, Str, m1, t, 12, .42, -.2); line(b, Brs, m1, t, 0, .46, 0); line(b, Brs, m2, t, 0, .22, -.4); line(b, Acc, m3, t, 0, .34, .4); bowedSaw(b, m4, t, 0, .2, .3); line(b, Cho, m5, t, 0, .36, 0); bass(b, 1, e, t, .5); bass(b, 4, e, t, .3); pah(b, Brs, e, t, 57, 3, .17, .42); pad(b, Str, e, t, 50, 4, .24, .7); line(b, Gl, m1, t, 24, .22, .4); for (int k = 0; k < 6; k++) { thud(b, t + k * BAR, .5, 74, 42, 8, .5); for (int q = 1; q < 3; q++) brush(b, t + (k * 3 + q) * Q, .22, .2, 3600, .12); } for (int q = 0; q < 12; q++) thud(b, t + (5 * 3 + q * .25) * Q, .08 + q * .03, 70, 42, 9, .5);
        t += 6 * BAR + .9; glass(b, t, 86, .95, 0, 2.2, .7, .9); glass(b, t, 74, .6, 0, 2.2, .5, .9); auto z = chords("D"); for (int j = 0; j < 4; j++) { harmonica(b, t + .1, 4, stack(z[0], 62, 4)[j], .24, j * .4 - .6); strings(b, t + .6, 3.6, stack(z[0], 50, 4)[j], .24, j * .4 - .6); } felt(b, t + 3 * Q, 1.2, 69, .7, 0); felt(b, t + 5 * Q, .7, 74, .7, 0); felt(b, t + 6 * Q, 4, 78, .75, 0); felt(b, t + 6 * Q, 4, 38, .5, 0);
        b.room(2.8, 4600, .48); b.gain(dbg(-15 - lufs(b))); limit({&b}, dbg(-1.4)); b.edges(.002, 1.4); printf("title %.1f LUFS %.1f s, breath held at %.1f s, tag at %.1f s\n", lufs(b), b.n / SR, t - .9, t); write(b, "title", false);
    }
}

int main(int c, char** v) { if (c < 3) return 1; OUT = v[2]; string w = v[1]; SR = 32000; if (w[0] == 'p') place(w[1] - '0'); if (w == "finale") finale(); if (w == "letgo") letgo(); if (w == "credits") band(0); if (w == "title") { SR = 44100; band(1); } }
