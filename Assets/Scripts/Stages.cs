using System.Collections.Generic;
using UnityEngine;
using static Gfx;

public abstract class Stage
{
    public string name; public float limit; public string[] hint;
    protected SasukeGame G { get { return SasukeGame.I; } }
    protected Gfx D { get { return Gfx.I; } }
    public abstract void Init();
    public abstract void Update(float dt);
    public abstract void Draw();
}

// 1. クインタプルステップ : 長押しでパワーを溜めてジャンプ
public class S1 : Stage
{
    class Plat { public float x, w, lim, st = -1; public bool start, goal; }
    List<Plat> plats; int i; float px, ch, cdir; int mode; /*0 stand 1 jump 2 splash*/ float jt, jx0, jx1; bool armed;
    public S1() { name = "クインタプルステップ"; limit = 40; hint = new[] { "下ボタン(B)を長押しでパワーを溜めて、離すとジャンプ！", "沈み始める足場の上に長居は禁物。ゴールまで跳び渡れ" }; }
    Plat P(float x, float w, float lim, bool start = false, bool goal = false) { return new Plat { x = x, w = w, lim = lim, start = start, goal = goal }; }
    public override void Init()
    {
        plats = new List<Plat> { P(90, 110, 0, true), P(270, 84, 2.2f), P(450, 84, 2.0f), P(590, 76, 1.8f), P(770, 80, 1.7f), P(930, 170, 0, false, true) };
        i = 0; px = 90; mode = 0; ch = 0; cdir = 1; armed = false;
    }
    float Off(Plat p) { return p.st < 0 ? 0 : Mathf.Min(130f, p.st * (45f / p.lim)); }
    public override void Update(float dt)
    {
        foreach (var p in plats) if (p.st >= 0) p.st += dt;
        if (!G.act) armed = true;
        if (mode == 0)
        {
            var cur = plats[i];
            if (cur.st >= 0 && cur.st > cur.lim) { G.Fail("足場が沈んだ！"); return; }
            if (G.act && armed)
            {
                ch += cdir * dt / 0.9f;
                if (ch >= 1) { ch = 1; cdir = -1; }
                if (ch <= 0) { ch = 0; cdir = 1; }
            }
            if (G.actR && armed) { jx0 = px; jx1 = px + 40 + ch * 260; jt = 0; mode = 1; ch = 0; cdir = 1; G.Beep(500, 0.1f); }
        }
        else if (mode == 1)
        {
            jt += dt / 0.55f; px = jx0 + (jx1 - jx0) * Mathf.Min(1, jt);
            if (jt >= 1)
            {
                int hit = -1;
                for (int k = 0; k < plats.Count; k++) { var p = plats[k]; if (Mathf.Abs(jx1 - p.x) < p.w / 2 && !(p.st >= 0 && p.st > p.lim)) hit = k; }
                if (hit < 0) { mode = 2; G.Fail("着水！"); return; }
                i = hit; mode = 0; var q = plats[hit];
                if (!q.start && !q.goal && q.st < 0) q.st = 0;
                G.Beep(300, 0.06f); G.Rumble(0.3f, 80);
                if (q.goal) G.Clear();
            }
        }
    }
    public override void Draw()
    {
        D.Bg(); D.Water();
        float cam = Mathf.Max(0, px - 300);
        D.Push(-cam, 0);
        foreach (var p in plats)
        {
            float o = Off(p), r = p.st >= 0 ? Mathf.Min(1, p.st / p.lim) : 0;
            if (!D.ImgRect(p.goal ? "platform_goal" : "platform", p.x - p.w / 2, 400 + o, p.w, 18, Color.Lerp(Color.white, new Color(1f, 0.35f, 0.3f), r)))
            {
                D.FillRect(p.x - p.w / 2, 400 + o, p.w, 18, p.goal ? Hx("#ffd24a") : Rgb(90 + r * 150, 110 - r * 60, 140 - r * 90));
                D.FillRect(p.x - p.w / 2, 400 + o, p.w, 4, new Color(1, 1, 1, 0.25f));
            }
            if (p.goal) D.Txt("GOAL", p.x, 385, 22, Hx("#ffd24a"));
        }
        float py = 400 + Off(plats[i]);
        if (mode == 1) py = 400 - Mathf.Sin(Mathf.PI * Mathf.Min(1, jt)) * 110;
        if (mode == 2) py = 400;
        D.Ninja(px, py + G.Fo(), mode == 1 ? 0.4f : 0, mode == 0 ? ch : 0, mode == 1 ? 2 : 0);
        if (mode == 0 && G.act && armed)
        {
            D.Bar(px - 40, py - 130, 80, 12, ch, Hx("#ffd24a"));
            D.FillRect(px + 40 + ch * 260, 380, 2, 40, new Color(1, 1, 1, 0.6f));
        }
        D.Pop();
    }
}

// 2. ログバランス : 左スティックでバランス
public class S2 : Stage
{
    float th, om, t, dz, cd; const float need = 14f;
    const float DeadZone = 0.6f;   // ゲージの赤い範囲 (|傾き| がこれ以上)
    const float DeadLimit = 1f;    // デッドゾーンに居続けてよい秒数
    const float Cooldown = 0.5f;   // デッドゾーンから出た後、再突入すると即アウトになる秒数
    const float Fall = 0.85f;      // ゲージの端 (これ以上は傾かない)
    public S2() { name = "ログバランス"; limit = 25; hint = new[] { "左スティックで体勢を立て直せ！", "傾いている方向にスティックを倒すと戻る。赤いゾーンに1秒いるとアウト。出ても0.5秒は再突入できない。14秒耐えれば突破" }; }
    public override void Init() { th = 0.05f; om = 0; t = 0; dz = 0; cd = 0; }
    public override void Update(float dt)
    {
        t += dt;
        float a = 2.4f * th + 1.6f * Mathf.Sin(t * 2.1f) + 1.1f * Mathf.Sin(t * 3.7f + 1) * (t / need + 0.3f) - 7.5f * G.sx;
        om += a * dt; om *= 1 - 0.9f * dt; th += om * dt;
        // ゲージの端に達しても即アウトにはしない (端で止まる)。アウトになるのはデッドゾーン滞在が1秒に達したときだけ
        if (Mathf.Abs(th) > Fall) { th = Mathf.Sign(th) * Fall; if (om * th > 0) om = 0; }
        if (Mathf.Abs(th) >= DeadZone)
        {
            if (cd > 0) { G.Fail("クールダウン中にデッドゾーンへ…バランスを崩した！"); return; }
            if (dz == 0) G.Say("dz_in");
            dz += dt;
            if (dz >= DeadLimit) { G.Fail("デッドゾーンに1秒…バランスを崩した！"); return; }
        }
        else
        {
            if (dz > 0) { dz = 0; cd = Cooldown; G.Say("dz_out"); }   // 抜け出した → クールダウン開始
            else if (cd > 0) cd = Mathf.Max(0, cd - dt);
        }
        if (t >= need) G.Clear();
    }
    public override void Draw()
    {
        D.Bg(); D.Water();
        float cx = 480, cy = 410, r = 60;
        if (!D.Img("log", cx, cy, 0.5f, 0.5f, t * 2.2f))
        {
            D.Push(cx, cy, t * 2.2f);
            D.Circle(0, 0, r, Hx("#8a5a2b"));
            for (int k = 1; k < 4; k++) D.Circle(0, 0, k * 14, new Color(0.36f, 0.23f, 0.1f, 0.35f));
            D.Line(0, 0, r - 4, 0, 4, Hx("#5b3a1a"));
            D.Pop();
        }
        D.Ninja(cx, cy - r + 4 + G.Fo(), th * 1.3f, 0.3f, 1);
        D.Ui = true;
        D.FillRect(280, 70, 400, 16, new Color(0, 0, 0, 0.5f));
        float zw = 200f - DeadZone / Fall * 200f;   // 赤ゾーンの幅
        D.FillRect(280, 70, zw, 16, new Color(1, 0.35f, 0.35f, 0.5f)); D.FillRect(680 - zw, 70, zw, 16, new Color(1, 0.35f, 0.35f, 0.5f));
        D.FillRect(480 + th / Fall * 200 - 4, 64, 8, 28, Color.white);
        if (dz > 0)
        {
            float left = Mathf.Max(0, DeadLimit - dz);
            D.Bar(380, 126, 200, 10, left / DeadLimit, Hx("#ff5a5a"));
            D.Txt("DANGER  " + left.ToString("0.00"), 480, 156, 24, Hx("#ff5a5a"));
        }
        else if (cd > 0)
        {
            D.Bar(380, 126, 200, 10, cd / Cooldown, Hx("#facc15"));
            D.Txt("COOLDOWN  " + cd.ToString("0.00") + "  赤ゾーン禁止", 480, 156, 20, Hx("#facc15"));
        }
        D.Bar(280, 102, 400, 10, t / need, Hx("#4ade80"));
        D.Txt("BALANCE", 480, 62, 14, Hx("#9fd0ff"));
    }
}

// 3. サーモンラダー : スティックを下→上に弾く
public class S3 : Stage
{
    int r; bool needUp; float lim, by; const int top = 8;
    public S3() { name = "サーモンラダー"; limit = 30; hint = new[] { "左スティックを「下→上」と素早く弾いてバーを1段ずつ押し上げろ！", "一段ごとに制限時間あり。止まると握力切れ" }; }
    public override void Init() { r = 0; needUp = false; lim = 3; by = 440; }
    public override void Update(float dt)
    {
        lim -= dt;
        if (!needUp && G.sy > 0.7f) { needUp = true; G.Beep(220, 0.05f); }
        else if (needUp && G.sy < -0.7f)
        {
            r++; needUp = false; lim = Mathf.Max(1.5f, 2.6f - r * 0.1f); G.Beep(500 + r * 60, 0.08f); G.Rumble(0.4f, 80);
            if (r >= top) { G.Clear(); return; }
        }
        if (lim <= 0) { G.Fail("握力が尽きた…"); return; }
        float target = 440 - r * 46 + (needUp ? 16 : 0);
        by += (target - by) * Mathf.Min(1, dt * 14);
    }
    public override void Draw()
    {
        D.Bg(); D.Water();
        if (!D.ImgRect("rail", 296, 60, 8, 410)) { D.FillRect(296, 60, 8, 410, Hx("#555566")); D.FillRect(656, 60, 8, 410, Hx("#555566")); }
        else D.ImgRect("rail", 656, 60, 8, 410);
        for (int k = 0; k <= top; k++)
        {
            float y = 440 - k * 46; Color c = k == top ? Hx("#ffd24a") : Hx("#9999aa");
            Color tn = k == top ? Hx("#ffd24a") : Color.white;
            if (!D.ImgRect("peg", 284, y, 22, 6, tn)) { D.FillRect(284, y, 22, 6, c); D.FillRect(654, y, 22, 6, c); }
            else D.ImgRect("peg", 654, y, 22, 6, tn);
        }
        D.Txt("GOAL", 480, 52, 20, Hx("#ffd24a"));
        if (!D.ImgRect("bar", 270, by - 4, 420, 8)) D.FillRect(270, by - 4, 420, 8, Hx("#ccccdd"));
        D.NinjaHang(480, by + 4 + G.Fo(), 0, needUp ? 10 : -4);
        D.Ui = true;
        D.Bar(380, 100, 200, 10, lim / 2.6f, lim < 0.7f ? Hx("#ff5a5a") : Hx("#ffd24a"));
        D.Txt(needUp ? "↑ 上に押し上げろ！" : "↓ 下に引け", 480, 92, 18, Color.white);
        D.Txt(r + " / " + top, 840, 120, 36, Color.white);
    }
}

// 4. ジャンプハング : 振り子の頂点でボタン
public class S4 : Stage
{
    int n; float ph, w, A, px, tw, fromX; const int goal = 5;
    public S4() { name = "ジャンプハング"; limit = 40; hint = new[] { "振り子が前方に振れきった瞬間に下ボタン(B)！", "早すぎても遅すぎても落下。成功するごとに加速する" }; }
    public override void Init() { n = 0; ph = 0; w = 3.4f; A = 0.75f; px = 130; tw = 0; fromX = 130; }
    float Ang() { return A * Mathf.Sin(ph); }
    public override void Update(float dt)
    {
        ph += w * dt;
        if (tw > 0) { tw -= dt; float u = 1 - Mathf.Max(0, tw) / 0.3f; px = fromX + (130 + n * 150 - fromX) * u; return; }
        if (G.actP)
        {
            if (Ang() > 0.88f * A)
            {
                fromX = px; n++; tw = 0.3f; w *= 1.07f; G.Beep(600 + n * 70, 0.1f); G.Rumble(0.5f, 100);
                if (n >= goal) G.Clear();
            }
            else G.Fail(Ang() > 0 ? "タイミングが合わなかった！" : "逆方向に飛んだ！");
        }
    }
    public override void Draw()
    {
        D.Bg(); D.Water();
        if (!D.ImgRect("beam", 40, 100, 880, 8)) D.FillRect(40, 100, 880, 8, Hx("#444455"));
        for (int i = 0; i <= goal; i++)
        {
            float x = 130 + i * 150;
            if (!D.Img("handle", x, 108, 0.5f, 0f, 0f, 1f, 1f, i == goal ? Hx("#ffd24a") : Color.white))
            { D.Circle(x, 130, 9, i == goal ? Hx("#ffd24a") : Hx("#ccccdd")); D.FillRect(x - 2, 108, 4, 22, Hx("#ccccdd")); }
        }
        float a = Ang();
        D.NinjaHang(px, 130 + G.Fo(), G.state == St.FailAnim ? 0 : -a, a * 20);
        bool inWin = a > 0.88f * A;
        D.Ui = true;
        D.FillRect(330, 490, 300, 14, new Color(0, 0, 0, 0.5f));
        D.FillRect(330 + 300 * (0.5f + 0.88f / 2), 490, 300 * 0.06f, 14, inWin ? Hx("#4ade80") : Hx("#666677"));
        D.FillRect(330 + 300 * (0.5f + a / A / 2) - 3, 484, 6, 26, Color.white);
        if (inWin) D.Txt("NOW!", 480, 470, 30, Hx("#4ade80"));
        D.Txt(n + " / " + goal, 860, 180, 34, Color.white);
    }
}

// 5. そり立つ壁 : L/R交互連打で加速→ジャンプ→連打でよじ登る
public class S5 : Stage
{
    const float wx = 720f;
    float x, s, jt, jx0, cd; int last, phase /*0 run 1 jump 2 climb*/, cl, need;
    public S5() { name = "そり立つ壁"; limit = 25; hint = new[] { "L と R(または ZL / ZR)を交互に連打して加速！", "緑のゾーンで下ボタンでジャンプ → 最後は連打でよじ登れ" }; }
    public override void Init() { x = 60; s = 0; last = 0; phase = 0; cl = 0; cd = 3; jt = 0; need = 4; jx0 = 0; }
    public override void Update(float dt)
    {
        if (phase == 0)
        {
            int pr = G.lP ? 1 : G.rP ? 2 : 0;
            if (pr != 0) { s = Mathf.Min(1, s + (pr != last ? 0.085f : 0.02f)); last = pr; G.Beep(200 + s * 400, 0.03f, 0, 0.03f); }
            s = Mathf.Max(0, s - 0.3f * dt);
            x += s * 340 * dt;
            if (G.actP)
            {
                if (x >= wx - 110 && x <= wx - 15)
                {
                    if (s >= 0.6f) { phase = 1; jt = 0; jx0 = x; need = s > 0.85f ? 2 : 4; G.Beep(660, 0.1f); }
                    else G.Fail("スピード不足…壁を登れなかった！");
                }
                else if (x < wx - 110) G.Fail("ジャンプが早すぎた！");
            }
            if (x > wx - 10 && G.state == St.Play) G.Fail("ジャンプし損ねた！");
        }
        else if (phase == 1) { jt += dt * 2.2f; if (jt >= 1) { jt = 1; phase = 2; cd = 3.2f; } }
        else
        {
            cd -= dt; if (G.actP) { cl++; G.Beep(500 + cl * 80, 0.05f); G.Rumble(0.3f, 60); }
            if (cl >= need) G.Clear(); else if (cd <= 0) G.Fail("手が届かず落下！");
        }
    }
    static Vector2 Bez(Vector2 a, Vector2 b, Vector2 c, float t) { float u = 1 - t; return u * u * a + 2 * u * t * b + t * t * c; }
    public override void Draw()
    {
        D.Bg();
        float px = x, py = 420;
        if (phase == 1) { px = jx0 + (wx + 105 - jx0) * jt; py = 420 - 290 * Mathf.Sin(jt * Mathf.PI / 2); }
        float cam = Mathf.Max(0, Mathf.Min(px - 250, 120));
        D.Push(-cam, 0);
        if (!D.ImgRect("ground", -50, 420, 1200, 120)) D.FillRect(-50, 420, 1200, 120, Hx("#1b2a3a"));
        bool wallImg = D.ImgRect("wall", wx - 80, 120, 340, 300);
        Vector2 p0 = new Vector2(wx - 80, 420), p1 = new Vector2(wx + 90, 420), p2 = new Vector2(wx + 110, 120);
        Color wc = Hx("#7a4a2a");
        for (int k = 0; k < 40 && !wallImg; k++)
        {
            Vector2 a = Bez(p0, p1, p2, k / 40f), b = Bez(p0, p1, p2, (k + 1) / 40f);
            D.FillRect(a.x, a.y, Mathf.Max(2f, b.x - a.x + 1.5f), 420 - a.y, wc);
        }
        if (!wallImg) { D.FillRect(wx + 110, 120, 150, 300, wc); D.FillRect(wx + 110, 114, 150, 8, Hx("#ffd24a")); }
        D.Txt("GOAL", wx + 190, 100, 20, Hx("#ffd24a"));
        if (phase == 0) { D.FillRect(wx - 110, 400, 95, 20, new Color(0.29f, 0.87f, 0.5f, 0.35f)); D.Txt("JUMP", wx - 62, 392, 14, Hx("#4ade80")); }
        if (phase == 0) D.Ninja(x, py + G.Fo(), 0.6f, 0, 0, G.clock * (6 + s * 20));
        else if (phase == 1) D.Ninja(px, py + G.Fo(), 0.5f, 0, 2);
        else D.NinjaHang(wx + 112, 128 + (1 - (float)cl / need) * 40 + G.Fo(), 0, 6);
        D.Pop();
        D.Ui = true;
        if (phase == 0)
        {
            D.Bar(300, 70, 360, 16, s, s >= 0.6f ? Hx("#4ade80") : Hx("#ffd24a"));
            D.FillRect(300 + 360 * 0.6f - 2, 66, 4, 24, Color.white);
            D.Txt("SPEED  (L / R を交互に連打)", 480, 62, 14, Hx("#9fd0ff"));
        }
        if (phase == 2)
        {
            D.Txt("下ボタン連打！", 480, 150, 30, Hx("#ffd24a")); D.Txt(cl + " / " + need, 480, 190, 28, Color.white);
            D.Bar(380, 205, 200, 10, cd / 3.2f, Hx("#ff5a5a"));
        }
    }
}

// 6. ロープクライム : L/R交互連打
public class S6 : Stage
{
    float p, grip, sw; int last;
    public S6() { name = "ファイナル・ロープクライム"; limit = 30; hint = new[] { "L と R(または ZL / ZR)を交互に連打して登れ！", "同じ側の連打は握力ダウン。頂上のベルを鳴らせば完全制覇！" }; }
    public override void Init() { p = 0; grip = 100; last = 0; sw = 0; }
    public override void Update(float dt)
    {
        grip -= (14 + p * 10) * dt;
        int pr = G.lP ? 1 : G.rP ? 2 : 0;
        if (pr != 0)
        {
            if (pr != last) { p += 0.02f; grip = Mathf.Min(100, grip + 2.6f); G.Beep(300 + p * 500, 0.04f, 1, 0.05f); }
            else grip -= 5;
            last = pr; sw = pr == 1 ? -1 : 1;
        }
        sw *= 1 - Mathf.Min(1, dt * 6);
        if (grip <= 0) { G.Fail("握力が尽きた…"); return; }
        if (p >= 1) { p = 1; G.Clear(); }
    }
    public override void Draw()
    {
        D.Bg();
        if (!D.ImgRect("ground", 0, 480, W, 60)) D.FillRect(0, 480, W, 60, Hx("#1b2a3a"));
        if (!D.ImgRect("rope", 477, 60, 6, 420)) D.FillRect(477, 60, 6, 420, Hx("#c9a36a"));
        if (!D.Img("bell", 480, 36, 0.5f, 0.05f, Mathf.Sin(G.clock * 4f) * 0.12f))
            D.Circle(480, 58, 20 + Mathf.Sin(G.clock * 6) * 1.5f, Hx("#ffd24a"));
        D.Txt("BELL", 480, 90, 16, Hx("#ffd24a"));
        float hy = 130 + (1 - p) * 200;
        D.NinjaHang(480 + sw * 3, hy + G.Fo(), sw * 0.06f, sw * 8);
        D.Ui = true;
        D.FillRect(80, 420 - 300 * grip / 100, 24, 300 * grip / 100, grip < 30 ? Hx("#ff5a5a") : Hx("#4ade80"));
        D.Txt("握力", 92, 108, 16, Hx("#9fd0ff"));
        D.Txt(Mathf.RoundToInt(p * 100) + "%", 840, 200, 40, Color.white);
        D.Txt("L / R 交互に連打！", 840, 240, 16, Hx("#9fd0ff"));
    }
}
