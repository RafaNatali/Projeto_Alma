using System.Collections.Generic; using System.IO; using UnityEngine;
// Só para teste: grava a saída final do som num WAV.
public class Gravador : MonoBehaviour
{
    private readonly List<float> data = new List<float>(); private int channels = 2; private bool on;
    public void Begin(){ lock(data) data.Clear(); on = true; }
    private void OnAudioFilterRead(float[] d, int c){ if(!on) return; channels = c; lock(data) data.AddRange(d); }
    public string End(string path){ on = false; float[] s; lock(data) s = data.ToArray(); int rate = AudioSettings.outputSampleRate; float peak = 0; int clip = 0;
        using(var w = new BinaryWriter(File.Create(path))){ int n = s.Length*4; w.Write(0x46464952); w.Write(36+n); w.Write(0x45564157); w.Write(0x20746d66); w.Write(16); w.Write((short)3); w.Write((short)channels); w.Write(rate); w.Write(rate*channels*4); w.Write((short)(channels*4)); w.Write((short)32); w.Write(0x61746164); w.Write(n); foreach(float v in s){ w.Write(v); float a = Mathf.Abs(v); if(a > peak) peak = a; if(a >= 1f) clip++; } }
        return Path.GetFileName(path)+" "+(s.Length/(float)channels/rate).ToString("F1")+" s pico "+(20*Mathf.Log10(Mathf.Max(peak,1e-6f))).ToString("F1")+" dB cortes "+clip; }
}
