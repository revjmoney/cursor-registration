using System;
using System.IO;

// Every sound is made here from arithmetic. Short and quiet.
public static class Sounds {
    const int Rate = 22050;
    static byte[] Wav(double[] mix, double gain) {
        MemoryStream s = new MemoryStream(); BinaryWriter w = new BinaryWriter(s); int n = mix.Length;
        w.Write("RIFF".ToCharArray()); w.Write(36 + n * 2); w.Write("WAVEfmt ".ToCharArray());
        w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data".ToCharArray()); w.Write(n * 2);
        for (int i = 0; i < n; i++) w.Write((short)(Math.Tanh(mix[i]) * gain));
        w.Flush(); return s.ToArray();
    }
    static double[] Buf(double secs) { return new double[(int)(secs * Rate)]; }
    static void Bell(double[] m, double at, double f, double len, double amp) {
        int s = (int)(at * Rate);
        for (int i = s; i < m.Length && i < s + (int)(len * Rate); i++) {
            double t = (i - s) / (double)Rate, env = Math.Exp(-t * 3.5) * Math.Min(1, t / 0.005);
            m[i] += (Math.Sin(2 * Math.PI * f * t) + 0.35 * Math.Sin(2 * Math.PI * f * 2.76 * t) * Math.Exp(-t * 8)) * env * amp;
        }
    }
    // "Now serving": two tones, high then low.
    public static byte[] Chime() { double[] m = Buf(1.6); Bell(m, 0, 784, 1.0, 0.8); Bell(m, 0.45, 622, 1.15, 0.8); return Wav(m, 7000); }
    public static byte[] Ding() { double[] m = Buf(0.6); Bell(m, 0, 1046, 0.6, 0.6); return Wav(m, 5000); }
    // A rubber stamp on a counter.
    public static byte[] Stamp() {
        double[] m = Buf(0.3); Random r = new Random(5);
        for (int i = 0; i < m.Length; i++) { double t = i / (double)Rate; m[i] = (Math.Sin(2 * Math.PI * (90 + 60 * Math.Exp(-t * 50)) * t) * 1.2 + (r.NextDouble() - 0.5) * Math.Exp(-t * 90)) * Math.Exp(-t * 26); }
        return Wav(m, 14000);
    }
    public static byte[] Buzz() {
        double[] m = Buf(0.45);
        for (int i = 0; i < m.Length; i++) { double t = i / (double)Rate; m[i] = ((t * 110) % 1 < 0.5 ? 0.5 : -0.5) * Math.Min(1, (0.45 - t) / 0.05); }
        return Wav(m, 5000);
    }
    // Camera flash: a pop and a whine.
    public static byte[] Flash() {
        double[] m = Buf(0.7); Random r = new Random(11);
        for (int i = 0; i < m.Length; i++) { double t = i / (double)Rate; m[i] = (r.NextDouble() - 0.5) * 2 * Math.Exp(-t * 60) + Math.Sin(2 * Math.PI * (3000 + 3000 * t) * t) * 0.08 * Math.Exp(-t * 5); }
        return Wav(m, 9000);
    }
    // The boot: heavy metal on a wheel.
    public static byte[] Clunk() {
        double[] m = Buf(0.6); Random r = new Random(3);
        for (int i = 0; i < m.Length; i++) {
            double t = i / (double)Rate;
            m[i] = Math.Sin(2 * Math.PI * 70 * t) * Math.Exp(-t * 14) * 1.4 + (Math.Sin(2 * Math.PI * 420 * t) + Math.Sin(2 * Math.PI * 1130 * t) * 0.6) * Math.Exp(-t * 18) * 0.5
                + (r.NextDouble() - 0.5) * Math.Exp(-t * 120);
            if (t > 0.12) m[i] += Math.Sin(2 * Math.PI * 520 * (t - 0.12)) * Math.Exp(-(t - 0.12) * 25) * 0.4;
        }
        return Wav(m, 13000);
    }
    public static byte[] Named(string s) {
        switch (s) {
            case "chime": return Chime(); case "ding": return Ding(); case "stamp": return Stamp(); case "buzz": return Buzz();
            case "flash": return Flash(); case "clunk": return Clunk(); default: return null;
        }
    }
}
