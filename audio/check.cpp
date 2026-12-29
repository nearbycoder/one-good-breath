// Reads decoded float stereo on stdin and says what is wrong with it.   check <name> <rate> <loop 0|1>
#include "synth.h"
int main(int c, char** v) {
    SR = atof(v[2]); bool loop = atoi(v[3]); string name = v[1]; vector<float> d; float t[8192]; size_t k; while ((k = fread(t, 4, 8192, stdin)) > 0) d.insert(d.end(), t, t + k); Buf b(d.size() / 2 / SR, loop); for (int i = 0; i < b.n; i++) { b.l[i] = d[2 * i]; b.r[i] = d[2 * i + 1]; }
    double pk = 20 * std::log10(b.peak() + 1e-9), dc = 0, bad = 0; for (float x : b.l) { dc += x; if (!(std::fabs(x) < 4)) bad++; } dc /= b.n; auto* p = &b.l; string w;
    // the largest step anywhere near the seam, against the largest ordinary step in the clip
    double big = 0; for (int i = 1; i < b.n; i++) big = std::max(big, (double)std::fabs((*p)[i] - (*p)[i - 1])); double seam = std::fabs((*p)[0] - (*p)[b.n - 1]), a = std::fabs((*p)[0]), z = std::fabs((*p)[b.n - 1]);
    double e0 = 0, e1 = 0; int m = SR * .1; for (int i = 0; i < m && i < b.n; i++) { e0 += (*p)[i] * (*p)[i]; e1 += (*p)[b.n - 1 - i] * (*p)[b.n - 1 - i]; } double jump = 10 * std::log10((e0 + 1e-9) / (e1 + 1e-9));
    // second difference at the seam compared with the usual one: a click is a kink, not only a step
    double usual = 0; for (int i = 2; i < b.n; i++) { double q = (*p)[i] - 2 * (*p)[i - 1] + (*p)[i - 2]; usual += q * q; } usual = std::sqrt(usual / b.n); double kink = 0; if (loop) for (int j = -2; j < 3; j++) { auto at = [&](int i) { return (*p)[((i % b.n) + b.n) % b.n]; }; kink = std::max(kink, (double)std::fabs(at(j) - 2 * at(j - 1) + at(j - 2))); }
    if (bad) w += " NAN"; if (pk > -.9) w += " HOT"; if (std::fabs(dc) > .002) w += " DC"; if (loop && seam > big * .8 && seam > .01) w += " SEAM"; if (loop && kink > usual * 7 && kink > .004) w += " KINK"; if (!loop && (a > .03 || z > .004)) w += " EDGE";
    printf("%-24s %6.2f s  peak %6.1f  %6.1f LUFS  start %.4f end %.4f%s%s\n", name.c_str(), b.n / SR, pk, b.n / SR > .45 ? lufs(b) : 0., a, z, loop ? (" kink " + std::to_string(kink / usual).substr(0, 4)).c_str() : "", w.empty() ? "" : ("   <--" + w).c_str());
    return w.empty() ? 0 : 1; }
