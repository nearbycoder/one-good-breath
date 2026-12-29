using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Debug = UnityEngine.Debug;

/// <summary>
/// Unity's web sound is AAC that never goes below 96 kbit, even for one short mono click. With OGB_WEBAUDIO=1 this packs the same clips again with ffmpeg, 64 kbit for stereo and 48 for mono.
/// A clip keeps its place in the file; the bytes it no longer needs become an empty box that gzip squeezes to nothing. A clip that would decode to another number of samples is left alone,
/// so loops and layered music still line up. Off by default: only worth it when the download is too large.
/// </summary>
public static class WebAudio
{
    static readonly byte[] Head = Encoding.ASCII.GetBytes("ftyp");   // the brand after it depends on the machine: mp42 on a Mac, isom on Linux

    public static void Shrink(string file)
    {
        bool on = Environment.GetEnvironmentVariable("OGB_WEBAUDIO") == "1"; if (!on) { var all = Find(File.ReadAllBytes(file)); long sum = 0; foreach (var c in all) sum += c.size; Debug.Log($"BUILD web audio: {all.Count} clips, {sum / 1048576f:0.0} MB as Unity made them"); return; }
        var b = File.ReadAllBytes(file); var clips = Find(b); string dir = Path.GetFullPath(UnityEditor.FileUtil.GetUniqueTempPathInProject()); Directory.CreateDirectory(dir); long was = 0, now = 0; int kept = 0;
        Parallel.ForEach(clips, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount / 2) }, c =>
        {
            Interlocked.Add(ref was, c.size); var o = Encode(b, c.at, c.size, Path.Combine(dir, c.at.ToString())); int spare = o == null ? 0 : c.size - o.Length;
            if (o == null || spare < 8) { Interlocked.Increment(ref kept); Interlocked.Add(ref now, c.size); return; }
            Buffer.BlockCopy(o, 0, b, c.at, o.Length); Array.Clear(b, c.at + o.Length, spare); int p = c.at + o.Length; b[p] = (byte)(spare >> 24); b[p + 1] = (byte)(spare >> 16); b[p + 2] = (byte)(spare >> 8); b[p + 3] = (byte)spare; b[p + 4] = (byte)'f'; b[p + 5] = (byte)'r'; b[p + 6] = b[p + 7] = (byte)'e'; Interlocked.Add(ref now, o.Length);
        });
        Directory.Delete(dir, true); File.WriteAllBytes(file, b); Debug.Log($"BUILD web audio: {clips.Count} clips, {was / 1048576f:0.0} MB to {now / 1048576f:0.0} MB, {kept} left as they were");
    }

    static List<(int at, int size)> Find(byte[] b)
    {
        var l = new List<(int, int)>(); var s = b.AsSpan(); int from = 0;
        while (true)
        {
            int i = s.Slice(from).IndexOf(Head); if (i < 0) return l; int at = from + i - 4, q = at; bool moov = false, mdat = false;
            while (q + 8 <= b.Length) { int n = Big(b, q); if (n < 8 || q + (long)n > b.Length) break; string t = Encoding.ASCII.GetString(b, q + 4, 4); if (t != "ftyp" && t != "moov" && t != "free" && t != "mdat") break; if (t == "ftyp" && q != at) break; q += n; moov |= t == "moov"; mdat |= t == "mdat"; if (moov && mdat) break; }
            if (moov && mdat) { l.Add((at, q - at)); from = q; } else from += i + 4;
        }
    }
    static int Big(byte[] b, int i) => b[i] << 24 | b[i + 1] << 16 | b[i + 2] << 8 | b[i + 3];

    static byte[] Encode(byte[] b, int at, int size, string path)
    {
        // The sample description names the number of channels twenty bytes in.
        int d = b.AsSpan(at, size).IndexOf(Encoding.ASCII.GetBytes("mp4a")); bool mono = d > 0 && b[at + d + 21] == 1; string a = path + ".m4a", o = path + ".out.m4a";
        using (var f = File.Create(a)) f.Write(b, at, size);
        if (Run("-v", "error", "-y", "-i", a, "-c:a", "aac", "-b:a", mono ? "48k" : "64k", "-brand", "mp42", "-movflags", "+faststart", "-map_metadata", "-1", o) == null || !File.Exists(o)) return null; string was = Count(a); if (was == null || was != Count(o)) return null;
        var r = File.ReadAllBytes(o); return r.Length > 8 && r.AsSpan(4, 4).SequenceEqual(Head) ? r : null;
    }
    /// <summary>How long a clip is once unpacked, in bytes of 16 bit samples.</summary>
    static string Count(string f) { string raw = f + ".raw"; return Run("-v", "error", "-y", "-i", f, "-f", "s16le", raw) == null || !File.Exists(raw) ? null : new FileInfo(raw).Length.ToString(); }
    static string Run(params string[] args)
    {
        try
        {
            var info = new ProcessStartInfo("ffmpeg") { UseShellExecute = false, RedirectStandardError = true, RedirectStandardOutput = true, RedirectStandardInput = true }; info.ArgumentList.Add("-nostdin"); foreach (var x in args) info.ArgumentList.Add(x);
            using var p = Process.Start(info); string o = p.StandardOutput.ReadToEnd(); p.StandardError.ReadToEnd(); p.WaitForExit(); return p.ExitCode == 0 ? o : null;
        }
        catch (Exception) { return null; }
    }
}
