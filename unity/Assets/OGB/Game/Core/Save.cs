using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace OGB
{
    /// <summary>
    /// Keeps the game. Written every 10 s, on every big event and whenever the player looks away. A header carries version, UTC time, length and checksum, so a torn or
    /// edited file is noticed and the one before it is used: save, spare (the save before), and old (what this session started from).
    /// On the web it goes to localStorage first (done before the call returns, so a closing tab cannot lose it) and to IndexedDB as files after that.
    /// </summary>
    public static class Save
    {
        public const int Version = 1; const double Longest = 400 * 86400.0;
        /// <summary>Scripts and the autopilot play in their own slot, never over a real game.</summary>
        public static string Slot = "ogb";
        /// <summary>What happened at the last Load: "" fine or new, "spare" the backup was used, "cracked" pieced together from a torn one, "lost" nothing could be read.</summary>
        public static string Trouble { get; private set; } = "";
        public static bool Existed { get; private set; }
        /// <summary>Seconds since the loaded game was last saved, by UTC. Never negative: a clock that was put back counts as no time at all.</summary>
        public static double AwaySeconds { get; private set; }
        public static double SinceSave => (Now - lastMs) / 1000.0; public static int Writes { get; private set; } public static int Bytes { get; private set; } public static bool Off;
        static string last; static long lastMs, serial; static bool failed;

        static string Dir => Application.persistentDataPath; static string F(string ext) => Path.Combine(Dir, Slot + ext); static string K(string part) => Slot + part;
        public static long Now => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        // ---------------------------------------------------------------- the envelope
        static uint[] table;
        static uint Crc(byte[] b)
        {
            if (table == null) { table = new uint[256]; for (uint i = 0; i < 256; i++) { uint c = i; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ c >> 1 : c >> 1; table[i] = c; } }
            uint r = ~0u; foreach (byte x in b) r = table[(r ^ x) & 255] ^ r >> 8; return ~r;
        }
        /// <summary>First line: OGB, version, UTC milliseconds, bytes, checksum, serial number of the write. Which copy is newer is told by the serial, never by the clock.</summary>
        public static string Pack(string body, long ms, long nr = 0) { var b = Encoding.UTF8.GetBytes(body); return $"OGB {Version} {ms} {b.Length} {Crc(b):x8} {nr}\n{body}"; }
        static long Nr(string s) { try { var h = s[..s.IndexOf('\n')].Trim().Split(' '); return h.Length > 5 && long.TryParse(h[5], out long n) ? n : 0; } catch { return 0; } }
        public static bool Unpack(string s, out string body, out long ms)
        {
            body = null; ms = 0; if (string.IsNullOrEmpty(s)) return false; if (s[0] == '\uFEFF') s = s[1..]; int n = s.IndexOf('\n'); if (n < 8 || n > 120 || !s.StartsWith("OGB ", StringComparison.Ordinal)) return false;
            var h = s[..n].Trim().Split(' '); if (h.Length < 5 || !int.TryParse(h[1], out int v) || v < 1 || v > 999 || !long.TryParse(h[2], out ms) || !int.TryParse(h[3], out int len)) return false;
            body = s[(n + 1)..]; var b = Encoding.UTF8.GetBytes(body); return b.Length == len && Crc(b).ToString("x8") == h[4];
        }

        // ---------------------------------------------------------------- writing
        /// <summary>Writes the game now. Cheap enough to call on any big event; safe to call from a closing window.</summary>
        public static bool Write(bool closing = false)
        {
            if (Off || G.R == null || Main.I == null || !Main.I.Playing) return false;
            if (!closing && lastMs != 0 && Math.Abs(Now - lastMs) < 700 && Writes > 0) return true;        // two reasons at once are one save
            string text; try { var body = Rule.Store(G.R); if (string.IsNullOrEmpty(body)) return false; lastMs = Now; text = Pack(body, lastMs, ++serial); } catch (Exception e) { Main.Report("Save.Store", e); return false; }
            Bytes = text.Length; Writes++; bool ok = false;
            if (Web.On) { if (last != null) Web.Put(K(".spare"), last); ok = Web.Put(K(".save"), text); if (!ok) { Web.Drop(K(".spare")); Web.Drop(K(".old")); ok = Web.Put(K(".save"), text); } if (!ok) Web.Drop(K(".save")); }
            if (!Web.On || !ok || closing || (Writes & 3) == 1)
            {
                string m = F(".save"), t = F(".tmp"), s = F(".spare"), dir = Dir; long nr = serial;
                // The disk may take its time, and somebody may be in the middle of a breath: ordinary saves are written beside the game. A closing game waits for them.
                if (Web.On || closing) { lock (gate) ok |= Files(text, nr, dir, m, t, s); if (ok) Web.Flush(); } else { ok = true; System.Threading.Tasks.Task.Run(() => { lock (gate) Files(text, nr, dir, m, t, s); }); }
            }
            if (trouble != null && !failed) { failed = true; Debug.LogWarning("could not save: " + trouble); try { G.Ui?.Toast("Could not write your save. Is the disk full?"); } catch { } } else if (trouble == null) failed = false;
            if (ok) last = text; return ok;
        }
        static readonly object gate = new(); static long written; static volatile string trouble;
        static bool Files(string text, long nr, string dir, string m, string t, string s)
        {
            if (nr < written) return true;
            try
            {
                Directory.CreateDirectory(dir);
                using (var f = new FileStream(t, FileMode.Create, FileAccess.Write, FileShare.None)) { var b = Encoding.UTF8.GetBytes(text); f.Write(b, 0, b.Length); try { f.Flush(!Web.On); } catch { f.Flush(); } }
                if (File.Exists(m)) { if (Web.On) { File.Copy(m, s, true); File.Delete(m); File.Move(t, m); } else try { File.Replace(t, m, s); } catch { File.Copy(m, s, true); File.Delete(m); File.Move(t, m); } } else File.Move(t, m);
                written = nr; trouble = null; return true;
            }
            catch (Exception e) { trouble = e.Message; return false; }
        }

        // ---------------------------------------------------------------- reading
        static string Read(string file) { try { return File.Exists(file) ? File.ReadAllText(file) : ""; } catch { return ""; } }
        /// <summary>Loads the newest copy that is whole into G.R. False = there is nothing to load, start a new game.</summary>
        public static bool Load()
        {
            Trouble = ""; AwaySeconds = 0; Existed = false; var all = new List<(string body, long ms, string text, int rank)>(); int seen = 0, rank = 0, firstBad = -1;
            void Try(string s) { int r = rank++; if (string.IsNullOrEmpty(s)) return; seen++; if (Unpack(s, out var b, out long ms)) all.Add((b, ms, s, r)); else if (firstBad < 0) firstBad = r; }
            if (Web.On) { Try(Web.Get(K(".save"))); Try(Web.Get(K(".spare"))); Try(Web.Get(K(".old"))); }
            Try(Read(F(".save"))); Try(Read(F(".spare"))); Try(Read(F(".old"))); Existed = seen > 0; if (seen == 0) return false;
            all.Sort((a, b) => { long x = Nr(a.text), y = Nr(b.text); return x != y ? y.CompareTo(x) : a.rank.CompareTo(b.rank); }); bool spare = firstBad >= 0 && (all.Count == 0 || firstBad < all[0].rank);
            foreach (var c in all)
                try
                {
                    var r = Rule.Read(c.body); if (r == null) { spare = true; continue; } G.R = r; last = c.text; lastMs = c.ms; serial = Math.Max(serial, Nr(c.text)); double away = (Now - c.ms) / 1000.0; AwaySeconds = double.IsNaN(away) || away < 0 ? 0 : Math.Min(away, Longest); Trouble = spare ? "spare" : ""; Keep(c.text); return true;
                }
                catch (Exception e) { spare = true; Debug.LogWarning("a save could not be read, trying the one before it: " + e.Message); }
            // Nothing is whole. The rules can mend a torn save line by line, so the biggest wreck gets a chance before everything starts anew.
            string wreck = ""; foreach (var w in new[] { Web.Get(K(".save")), Web.Get(K(".spare")), Read(F(".save")), Read(F(".spare")), Read(F(".old")) }) if (w != null && w.Length > wreck.Length) wreck = w;
            try { if (wreck != "") File.WriteAllText(F(".broken"), wreck); } catch { }
            try { var r = Rule.Read(wreck); if (r != null && r.Pieces > 0) { G.R = r; lastMs = Now; Trouble = "cracked"; return true; } } catch { }
            Trouble = "lost"; return false;
        }
        static void Keep(string text) { if (Web.On) Web.Put(K(".old"), text); try { File.WriteAllText(F(".old"), text); } catch { } }

        /// <summary>Forgets this game for good (after the player confirmed it). The old one stays as "old" until the next start.</summary>
        public static void Forget()
        {
            last = null; lock (gate) foreach (var p in new[] { ".save", ".spare", ".tmp" }) { if (Web.On) Web.Drop(K(p)); try { File.Delete(F(p)); } catch { } } Web.Flush();
        }

        // ---------------------------------------------------------------- as text, to carry to another machine
        public static string Export()
        {
            if (G.R == null) return ""; var raw = Encoding.UTF8.GetBytes(Pack(Rule.Store(G.R), Now));
            try { using var m = new MemoryStream(); using (var z = new GZipStream(m, System.IO.Compression.CompressionLevel.Optimal, true)) z.Write(raw, 0, raw.Length); return "OGBZ" + Convert.ToBase64String(m.ToArray()); }
            catch (Exception) { return "OGBT" + Convert.ToBase64String(raw); }
        }
        /// <summary>For the self-test: overwrites the newest copy (or all of them) with s; null removes them.</summary>
        public static void Damage(string s, bool all = false)
        {
            foreach (var p in all ? new[] { ".save", ".spare", ".old" } : new[] { ".save" }) { if (Web.On) { if (s == null) Web.Drop(K(p)); else Web.Put(K(p), s); } try { if (s == null) File.Delete(F(p)); else File.WriteAllText(F(p), s); } catch { } } if (all && s == null) try { File.Delete(F(".broken")); } catch { }
        }
        /// <summary>Takes a text made by Export. Null when it worked, otherwise a sentence for the player. The game running now is kept as the spare.</summary>
        public static string Import(string s) { var bad = TryText(s, out var r); if (bad != null) return bad; Write(true); G.R = r; Main.I.Adopt(false); Write(true); return null; }
        public static string TryText(string s) => TryText(s, out _);
        static string TryText(string s, out OGB.Rules.GameRules r)
        {
            r = null; if (string.IsNullOrWhiteSpace(s)) return "There was nothing to read."; s = s.Trim();
            try
            {
                string text; if (s.StartsWith("OGBZ") || s.StartsWith("OGBT")) { var sb = new StringBuilder(s.Length); for (int i = 4; i < s.Length; i++) if (!char.IsWhiteSpace(s[i])) sb.Append(s[i]); var b = Convert.FromBase64String(sb.ToString()); if (s[3] == 'Z') { using var z = new GZipStream(new MemoryStream(b), CompressionMode.Decompress); using var o = new MemoryStream(); z.CopyTo(o); b = o.ToArray(); } text = Encoding.UTF8.GetString(b); } else text = s;
                if (!Unpack(text, out var body, out _)) return "That is not a whole save. A piece of it is missing."; r = Rule.Read(body); return r == null ? "That save is from a glassworks we do not know." : null;
            }
            catch (Exception) { return "That is not a save. It looks like a letter."; }
        }
    }
}
