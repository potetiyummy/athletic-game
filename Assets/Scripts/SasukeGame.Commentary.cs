// 実況: Resources/Voice/<key>.wav (VOICEVOX:ずんだもん) を再生し、字幕を出す。
// 音声は Tools/make_voice.py で Resources/Voice/lines.json から生成します。
using System.Collections.Generic;
using UnityEngine;
using static Gfx;

[System.Serializable] public class VLine { public string key, text; public int prio; }
[System.Serializable] public class VList { public VLine[] lines; }

public partial class SasukeGame
{
    Dictionary<string, VLine> vlines = new Dictionary<string, VLine>();
    readonly Dictionary<string, float> vLast = new Dictionary<string, float>();
    AudioSource voiceSrc;
    string subText = ""; float subT, voiceUntil; int voicePrio;
    bool cmtOn = true;
    bool saidHalf, saidHurry;

    void InitVoice()
    {
        voiceSrc = gameObject.AddComponent<AudioSource>(); voiceSrc.playOnAwake = false;
        cmtOn = PlayerPrefs.GetInt("commentary", 1) == 1;
        var ta = Resources.Load<TextAsset>("Voice/lines");
        if (ta == null) return;
        VList vl = null;
        try { vl = JsonUtility.FromJson<VList>(ta.text); } catch { }
        if (vl == null || vl.lines == null) return;
        foreach (var l in vl.lines) if (l != null && !string.IsNullOrEmpty(l.key)) vlines[l.key] = l;
    }

    // 実況を喋る。優先度が低いものは、喋っている最中は無視。同じ台詞は4秒以内に繰り返さない。
    public void Say(string key)
    {
        VLine l;
        if (!cmtOn || !vlines.TryGetValue(key, out l)) return;
        float last;
        if (vLast.TryGetValue(key, out last) && Time.time - last < 4f) return;
        if (Time.time < voiceUntil && l.prio <= voicePrio) return;
        var clip = Resources.Load<AudioClip>("Voice/" + key);
        float dur = 2f;
        voiceSrc.Stop();
        if (clip != null) { voiceSrc.clip = clip; voiceSrc.Play(); dur = clip.length; }
        subText = l.text; subT = dur + 0.5f; voiceUntil = Time.time + dur; voicePrio = l.prio; vLast[key] = Time.time;
    }
    void SayOne(string a, string b) { Say(Random.value < 0.5f ? a : b); }

    void ToggleCommentary()
    {
        cmtOn = !cmtOn; PlayerPrefs.SetInt("commentary", cmtOn ? 1 : 0);
        if (!cmtOn) { voiceSrc.Stop(); subT = 0; }
    }

    void CommentaryStep(float dt)
    {
        if (subT > 0) subT -= dt;
        if (state == St.Play)
        {
            var s = stages[idx];
            if (!saidHalf && stTime >= s.limit * 0.4f) { saidHalf = true; Say("half"); }
            if (!saidHurry && s.limit - stTime <= 5f) { saidHurry = true; Say("hurry"); }
        }
    }

    void Subtitle()
    {
        if (subT <= 0 || string.IsNullOrEmpty(subText)) return;
        D.FillRect(0, 432, W, 40, new Color(0, 0, 0, 0.6f));
        D.Txt(subText, W / 2, 462, 24, Color.white);
    }
}
