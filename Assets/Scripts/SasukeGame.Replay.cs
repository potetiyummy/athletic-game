// 3Dリプレイ: プレイ中の描画命令 (箱・円・線・画像・忍者の姿勢) を記録しておき、
// 実際の3Dモデル (面取りした厚みのある足場・円柱の丸太・関節と顔のある忍者・釣り鐘・水面・ライトと影) に組み直して、
// 自由に回せるカメラで再生する。
using System.Collections.Generic;
using UnityEngine;
using static Gfx;

public partial class SasukeGame
{
    const float U3 = 0.01f;   // 論理1px = 0.01unit
    St replayReturn; bool replayReal = true, replayInit;
    // 演出: 忍者に追従するカメラ / 水しぶき・紙吹雪・ほこり / 見せ場の自動スロー
    struct REv { public float t; public int kind; public Vector3 pos; public float waterY; }   // kind 1=クリア(紙吹雪) 2=ミス(ほこり) 3=着水(水しぶき)
    readonly List<REv> rEvs = new List<REv>(); readonly List<Vector2> rWin = new List<Vector2>();
    Vector3[] rNin; float autoSlow = 1f, rcamDist = 6.4f; Vector3 rcamT; bool rcamInit;
    static float Hash(int i, int s) { unchecked { uint h = (uint)(i * 73856093) ^ (uint)(s * 19349663); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return (h & 0xFFFFFF) / 16777215f; } }

    Vector3 NinAt(float t)
    {
        if (rNin == null || rNin.Length == 0) return new Vector3(0, -0.2f, 0);
        int fi = 0; while (fi + 1 < D.FrameT.Count && D.FrameT[fi + 1] <= t) fi++;
        int fj = Mathf.Min(fi + 1, rNin.Length - 1);
        float u = fj > fi ? Mathf.Clamp01((t - D.FrameT[fi]) / Mathf.Max(1e-4f, D.FrameT[fj] - D.FrameT[fi])) : 0f;
        return Vector3.Lerp(rNin[fi], rNin[fj], u);
    }

    void PrepareReplay()
    {
        int n = D.Frames.Count; rNin = new Vector3[n]; rEvs.Clear(); rWin.Clear();
        var water = new float[n]; Vector3 last = new Vector3(0, -0.2f, 0);
        for (int i = 0; i < n; i++)
        {
            water[i] = float.NaN;
            foreach (var c in D.Frames[i])
            {
                if (c.k == 5) { last = P3(c.m * Matrix4x4.Translate(new Vector3(c.a, c.b, 0)), 0, -40, 0); }
                else if (c.k == 6) { last = P3(c.m * Matrix4x4.TRS(new Vector3(c.a, c.b, 0), Quaternion.Euler(0, 0, c.c * Mathf.Rad2Deg), Vector3.one), 0, 50, 0); }
                else if (c.k == 3 && c.nm == "water") water[i] = P3(c.m, c.a, c.b, 0).y;
            }
            rNin[i] = last;
        }
        bool splash = false;
        for (int i = 1; i < n; i++)   // 水面を下向きに通過した瞬間 = 着水
        {
            if (float.IsNaN(water[i]) || float.IsNaN(water[i - 1])) continue;
            if (rNin[i - 1].y >= water[i] && rNin[i].y < water[i] && (rEvs.Count == 0 || D.FrameT[i] - rEvs[rEvs.Count - 1].t > 1f))
            { rEvs.Add(new REv { t = D.FrameT[i], kind = 3, pos = new Vector3(rNin[i].x, water[i], 0), waterY = water[i] }); splash = true; }
        }
        if (D.EvT >= 0 && D.EvKind == 1) rEvs.Add(new REv { t = D.EvT, kind = 1, pos = NinAt(D.EvT) });
        if (D.EvT >= 0 && D.EvKind == 2 && !splash) rEvs.Add(new REv { t = D.EvT, kind = 2, pos = NinAt(D.EvT) });
        foreach (var e in rEvs)   // 見せ場はゆっくり
            rWin.Add(e.kind == 1 ? new Vector2(e.t - 0.05f, e.t + 1.3f) : e.kind == 3 ? new Vector2(e.t - 0.3f, e.t + 0.9f) : new Vector2(e.t - 0.1f, e.t + 0.8f));
        autoSlow = 1f; rcamInit = false;
    }

    float rp, ryaw, rpitch, rdist = 8.2f, rspeed = 1f; bool rpaused;
    Transform rroot; Light rlight; Material litMat;
    enum PK { Sphere, Box, Cyl, Capsule, Bell }
    class Part { public GameObject go; public Renderer r; public Mesh mesh; public Vector4 key = new Vector4(-1, -1, -1, -1); }
    readonly Dictionary<PK, List<Part>> p3 = new Dictionary<PK, List<Part>>();
    readonly Dictionary<PK, int> p3n = new Dictionary<PK, int>();
    static Mesh sphereHi, sphereLo, sphereSimple;
    readonly List<SpriteRenderer> rspr = new List<SpriteRenderer>(); int rsprN;
    MaterialPropertyBlock mpb; readonly List<Light> rlights = new List<Light>();

    void StartReplay()
    {
        if (D.Frames.Count < 2) return;
        PrepareReplay();
        replayReturn = state; state = St.Replay;
        rp = 0; ryaw = 0.55f; rpitch = 0.28f; rpaused = false; rspeed = 1f;
        var cam = D.Cam; cam.orthographic = false; cam.fieldOfView = 40; cam.nearClipPlane = 0.1f; cam.farClipPlane = 60f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Hx("#04060f");
        if (rroot == null)
        {
            rroot = new GameObject("Replay3D").transform; rroot.SetParent(transform, false);
            var lg = new GameObject("Sun"); lg.transform.SetParent(rroot, false);
            rlight = lg.AddComponent<Light>(); rlight.type = LightType.Directional; rlight.intensity = 1.15f; rlight.shadows = LightShadows.Soft;
            rlight.transform.rotation = Quaternion.Euler(48, -28, 0);
            mpb = new MaterialPropertyBlock();
            litMat = Resources.Load<Material>("Mat/Lit");
            if (litMat == null) litMat = new Material(Shader.Find("Standard"));
        }
        if (!replayInit || replayReal != realQ) { ClearParts(); replayReal = realQ; replayInit = true; }
        rlight.shadows = realQ ? LightShadows.Soft : LightShadows.Hard;
        rlights.Clear(); foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l != rlight && l.enabled) { rlights.Add(l); l.enabled = false; }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.42f, 0.44f, 0.55f);
        QualitySettings.shadowDistance = 30f;
        rroot.gameObject.SetActive(true);
        Say("replay");
    }

    void ExitReplay()
    {
        if (rroot != null) rroot.gameObject.SetActive(false);
        foreach (var l in rlights) if (l != null) l.enabled = true;
        D.ResetCam();
        state = replayReturn;
        if (state == St.ClearAnim) failT = Mathf.Max(failT, 3.01f);   // リプレイの後は次へ進む
    }

    void ReplayStep(float dt)
    {
        if (actP) { ExitReplay(); return; }
        if (rP) rpaused = !rpaused;
        if (lP) rspeed = rspeed < 1f ? 1f : 0.3f;
        float want = 1f; foreach (var w in rWin) if (rp >= w.x && rp <= w.y) want = 0.3f;
        autoSlow = Mathf.MoveTowards(autoSlow, want, dt * 4f);
        if (!rpaused) rp += dt * rspeed * autoSlow;
        float end = D.FrameT[D.FrameT.Count - 1];
        if (rp > end) { rp = 0; autoSlow = 1f; rcamInit = false; }
        ryaw = Mathf.Clamp(ryaw + sx * dt * 1.6f, -1.45f, 1.45f);
        rpitch = Mathf.Clamp(rpitch - sy * dt * 1.0f, -0.1f, 1.2f);
        if (Mathf.Abs(sx) < 0.01f && Mathf.Abs(sy) < 0.01f) ryaw += Mathf.Sin(clock * 0.5f) * dt * 0.25f;   // 操作が無いときはゆっくり揺れる
    }

    // ---------------- 3D parts (pooled) ----------------
    void ClearParts()
    {
        foreach (var kv in p3) foreach (var pt in kv.Value) { if (pt.mesh != null) Destroy(pt.mesh); Destroy(pt.go); }
        p3.Clear(); p3n.Clear();
    }
    static float Q(float v) { return Mathf.Round(v * 500f) / 500f; }
    Part GetPart(PK k, Color c)
    {
        List<Part> l; if (!p3.TryGetValue(k, out l)) { l = new List<Part>(); p3[k] = l; p3n[k] = 0; }
        int i = p3n[k]++;
        if (i == l.Count)
        {
            var go = new GameObject("p"); go.transform.SetParent(rroot, false);
            var mf = go.AddComponent<MeshFilter>(); var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = litMat;
            var pt = new Part { go = go, r = mr };
            if (k != PK.Sphere) { pt.mesh = new Mesh(); mf.sharedMesh = pt.mesh; }
            l.Add(pt);
        }
        var o = l[i]; o.go.SetActive(true);
        mpb.SetColor("_Color", c); o.r.SetPropertyBlock(mpb);
        return o;
    }
    Part Place(Part p, Vector3 pos, Quaternion rot, Vector3 scale) { p.go.transform.position = pos; p.go.transform.rotation = rot; p.go.transform.localScale = scale; return p; }

    // 面取りした箱 (寸法は world 単位)
    void Box(Vector3 ctr, float w, float h, float d, Quaternion rot, Color c, float bevel)
    {
        var p = GetPart(PK.Box, c);
        if (!realQ) bevel *= 0.4f;
        var key = new Vector4(Q(w), Q(h), Q(d), Q(bevel));
        if (p.key != key) { p.key = key; MeshGen.Box(p.mesh, Mathf.Max(0.002f, key.x) * 0.5f, Mathf.Max(0.002f, key.y) * 0.5f, Mathf.Max(0.002f, key.z) * 0.5f, key.w, realQ ? (Mathf.Min(w, h, d) < 0.05f ? 2 : 4) : 1); }
        Place(p, ctr, rot, Vector3.one);
    }
    // 円柱 (軸は rot の Y)
    void Cyl(Vector3 ctr, float radius, float len, Quaternion rot, Color c, float bevel = 0.012f)
    {
        var p = GetPart(PK.Cyl, c);
        var key = new Vector4(Q(radius), Q(len), Q(bevel), 0);
        if (p.key != key) { p.key = key; MeshGen.Cylinder(p.mesh, Mathf.Max(0.002f, key.x), Mathf.Max(0.004f, key.y), key.z, realQ ? (radius > 0.1f ? 56 : 28) : (radius > 0.1f ? 20 : 12)); }
        Place(p, ctr, rot, Vector3.one);
    }
    void Bell3D(Vector3 ctr, float w, float h, Color c)
    {
        var p = GetPart(PK.Bell, c);
        var key = new Vector4(Q(w), Q(h), 0, 0);
        if (p.key != key) { p.key = key; MeshGen.Bell(p.mesh, key.x, key.y, realQ ? 48 : 16); }
        Place(p, ctr, Quaternion.identity, Vector3.one);
    }
    static Mesh MakeSphere(int seg, int rings) { var m = new Mesh(); MeshGen.Sphere(m, seg, rings); return m; }
    void Ball(Vector3 pos, float rPx, Color c)
    {
        var p = GetPart(PK.Sphere, c);
        float d = rPx * 2f * U3;
        if (sphereHi == null) { sphereHi = MakeSphere(48, 28); sphereLo = MakeSphere(20, 12); sphereSimple = MakeSphere(14, 8); }
        p.go.GetComponent<MeshFilter>().sharedMesh = !realQ ? sphereSimple : d > 0.07f ? sphereHi : sphereLo;
        Place(p, pos, Quaternion.identity, Vector3.one * d);
    }
    void Limb(Vector3 a, Vector3 b, float rPx, Color c)
    {
        var p = GetPart(PK.Capsule, c);
        float r = rPx * U3, len = Vector3.Distance(a, b), L = Mathf.Max(0f, len - 2f * r);
        var key = new Vector4(Q(r), Q(L), 0, 0);
        if (p.key != key) { p.key = key; MeshGen.Capsule(p.mesh, Mathf.Max(0.002f, key.x), key.y, realQ ? 32 : 14, realQ ? 9 : 4); }
        Place(p, (a + b) * 0.5f, len > 1e-4f ? Quaternion.FromToRotation(Vector3.up, b - a) : Quaternion.identity, Vector3.one);
    }
    // 2本の線分で曲げた手足 (ひじ・ひざ)
    void Limb2(Vector3 a, Vector3 b, Vector3 bend, float r0, float r1, Color c)
    {
        if (!realQ) { Limb(a, b, (r0 + r1) * 0.5f, c); return; }
        Vector3 k = (a + b) * 0.5f + bend;
        Limb(a, k, r0, c); Limb(k, b, r1, c); Ball(k, (r0 + r1) * 0.5f, c);
    }
    SpriteRenderer SprR()
    {
        if (rsprN == rspr.Count) { var go = new GameObject("img"); go.transform.SetParent(rroot, false); rspr.Add(go.AddComponent<SpriteRenderer>()); }
        var r = rspr[rsprN++]; r.gameObject.SetActive(true); return r;
    }
    void ResetPools()
    {
        var keys = new List<PK>(p3n.Keys);
        foreach (var k in keys) p3n[k] = 0;
        rsprN = 0;
    }
    void HideUnused()
    {
        foreach (var kv in p3) for (int i = p3n[kv.Key]; i < kv.Value.Count; i++) kv.Value[i].go.SetActive(false);
        for (int i = rsprN; i < rspr.Count; i++) rspr[i].gameObject.SetActive(false);
    }

    static Vector3 P3(Matrix4x4 m, float x, float y, float z)
    {
        Vector3 p = m.MultiplyPoint3x4(new Vector3(x, y, 0));
        return new Vector3((p.x - 960f / 2f) * U3, (540f / 2f - p.y) * U3, z * U3);
    }
    static float RotOf(Matrix4x4 m) { return -Mathf.Atan2(m.m10, m.m00) * Mathf.Rad2Deg; }
    static Vector2 ScaleOf(Matrix4x4 m) { return new Vector2(new Vector2(m.m00, m.m10).magnitude, new Vector2(m.m01, m.m11).magnitude); }

    static readonly Color cDark = new Color(0.13f, 0.13f, 0.17f), cBody = new Color(1f, 0.48f, 0.09f), cArm = new Color(1f, 0.6f, 0.24f), cSkin = new Color(1f, 0.84f, 0.69f);
    // 頭: 顔・はちまき・結び目と たなびく尾・目。mode 0 = 右向き / 1 = 正面 (カメラ向き)
    void HeadAt(Matrix4x4 m, float hx, float hy, int mode)
    {
        Vector3 c = P3(m, hx, hy, 0);
        Ball(c, 11, cSkin);
        Cyl(c + new Vector3(0, 3.4f * U3, 0), 11.7f * U3, 3.6f * U3, Quaternion.identity, Color.white, 0.012f);   // はちまき
        if (!realQ) return;   // シンプル: 顔・はちまきの飾りは省く
        float sw = Mathf.Sin(clock * 9f);
        if (mode == 0)
        {
            Vector3 knot = P3(m, hx - 12f, hy - 3.4f, 0);
            Ball(knot, 3.2f, Color.white);
            Limb(knot, P3(m, hx - 26f, hy - 1f + sw * 3f, -3f), 1.8f, Color.white); Limb(knot, P3(m, hx - 24f, hy + 7f - sw * 3f, 3f), 1.8f, Color.white);
            Ball(P3(m, hx + 7f, hy - 0.5f, -4.2f), 1.9f, cDark); Ball(P3(m, hx + 7f, hy - 0.5f, 4.2f), 1.9f, cDark);   // 目
            Ball(P3(m, hx + 9f, hy + 3.5f, 0), 1.2f, new Color(0.9f, 0.62f, 0.5f));                                      // 鼻
        }
        else
        {
            Vector3 knot = P3(m, hx, hy - 3.4f, 11f);
            Ball(knot, 3.2f, Color.white);
            Limb(knot, P3(m, hx - 5f + sw * 2f, hy + 10f, 15f), 1.8f, Color.white); Limb(knot, P3(m, hx + 5f - sw * 2f, hy + 9f, 15f), 1.8f, Color.white);
            Ball(P3(m, hx - 4.4f, hy - 0.5f, -9.6f), 1.9f, cDark); Ball(P3(m, hx + 4.4f, hy - 0.5f, -9.6f), 1.9f, cDark);
        }
    }
    void Ninja3D(Cmd c)
    {
        var m = c.m * Matrix4x4.Translate(new Vector3(c.a, c.b, 0));
        float lean = c.c, crouch = c.d; int arms = (int)c.e; float leg = c.f;
        float hipY = -40 + crouch * 10, shY = -76 + crouch * 18, lx = lean * 28;
        Vector3 hip = P3(m, 0, hipY, 0), sh = P3(m, lx, shY + 4, 0), neck = P3(m, lx, shY, 0);
        // 脚 (ひざを曲げ、くつを付ける)
        Vector3 fa, fb;
        if (float.IsNaN(leg)) { fa = P3(m, -10, 0, -5); fb = P3(m, 10, 0, 5); }
        else
        {
            float a = Mathf.Sin(leg) * 18f;
            fa = P3(m, a, -Mathf.Abs(Mathf.Cos(leg)) * 10f, -5); fb = P3(m, -a, -Mathf.Abs(Mathf.Sin(leg)) * 10f, 5);
        }
        Vector3 kneeBend = new Vector3(0.05f, 0.0f, 0f);
        Limb2(hip + new Vector3(0, 0, -.05f), fa, kneeBend, 5.2f, 4.2f, cDark); Limb2(hip + new Vector3(0, 0, .05f), fb, kneeBend, 5.2f, 4.2f, cDark);
        if (realQ) { Limb(fa, fa + new Vector3(0.1f, 0, 0), 4.6f, cDark); Limb(fb, fb + new Vector3(0.1f, 0, 0), 4.6f, cDark); }   // くつ
        // 胴・帯・胸
        Limb(hip, neck, 7.2f, cBody);
        if (realQ)
        {
            Ball(Vector3.Lerp(hip, neck, 0.72f), 8.4f, cBody);
            Vector3 axis = neck - hip; Quaternion ar = axis.sqrMagnitude > 1e-8f ? Quaternion.FromToRotation(Vector3.up, axis) : Quaternion.identity;
            Cyl(Vector3.Lerp(hip, neck, 0.12f), 8.1f * U3, 3.8f * U3, ar, cDark, 0.012f);
            Ball(Vector3.Lerp(hip, neck, 0.12f) + new Vector3(0.07f, 0, -0.02f), 2.6f, cDark);
        }
        // 腕 (肩・ひじ・手)
        Vector3 shL = sh + new Vector3(0, 0, -0.08f), shR = sh + new Vector3(0, 0, 0.08f), hL, hR;
        if (arms == 1) { hL = P3(m, lx - 34, shY - 6, -9); hR = P3(m, lx + 34, shY - 6, 9); }
        else if (arms == 2) { hL = P3(m, lx - 20, shY - 28, -9); hR = P3(m, lx + 20, shY - 28, 9); }
        else { hL = P3(m, lx - 16 - lean * 10, shY + 24, -9); hR = P3(m, lx + 16 - lean * 10, shY + 24, 9); }
        if (realQ) { Ball(shL, 4.9f, cArm); Ball(shR, 4.9f, cArm); }
        Limb2(shL, hL, new Vector3(0, -0.04f, -0.03f), 3.9f, 3.3f, cArm); Limb2(shR, hR, new Vector3(0, -0.04f, 0.03f), 3.9f, 3.3f, cArm);
        Ball(hL, 4.2f, cSkin); Ball(hR, 4.2f, cSkin);
        HeadAt(m, lx * 1.2f, shY - 14, 0);
    }
    void NinjaHang3D(Cmd c)
    {
        var m = c.m * Matrix4x4.TRS(new Vector3(c.a, c.b, 0), Quaternion.Euler(0, 0, c.c * Mathf.Rad2Deg), Vector3.one);
        float kick = c.d;
        Vector3 hL = P3(m, -7, 0, -9), hR = P3(m, 7, 0, 9), sL = P3(m, -4, 34, -6), sR = P3(m, 4, 34, 6);
        Limb2(hL, sL, new Vector3(-0.03f, 0, -0.02f), 3.6f, 4.2f, cArm); Limb2(hR, sR, new Vector3(0.03f, 0, 0.02f), 3.6f, 4.2f, cArm);
        Ball(hL, 4.4f, cSkin); Ball(hR, 4.4f, cSkin); if (realQ) { Ball(sL, 4.9f, cArm); Ball(sR, 4.9f, cArm); }
        Vector3 hip = P3(m, 0, 76, 0), neck = P3(m, 0, 34, 0);
        Limb(hip, neck, 7.2f, cBody);
        if (realQ)
        {
            Ball(Vector3.Lerp(hip, neck, 0.72f), 8.4f, cBody);
            Vector3 axis = neck - hip; Quaternion ar = axis.sqrMagnitude > 1e-8f ? Quaternion.FromToRotation(Vector3.up, axis) : Quaternion.identity;
            Cyl(Vector3.Lerp(hip, neck, 0.12f), 8.1f * U3, 3.8f * U3, ar, cDark, 0.012f);
        }
        Vector3 fa = P3(m, -6 + kick, 112, -5), fb = P3(m, 6 + kick, 112, 5);
        Limb2(hip, fa, new Vector3(0, 0, -0.03f), 5.2f, 4.2f, cDark); Limb2(hip, fb, new Vector3(0, 0, 0.03f), 5.2f, 4.2f, cDark);
        if (realQ) { Limb(fa, fa + new Vector3(0, -0.02f, -0.08f), 4.6f, cDark); Limb(fb, fb + new Vector3(0, -0.02f, -0.08f), 4.6f, cDark); }
        HeadAt(m, 0, 24, 1);
    }

    // 画像名ごとの立体の作り方 (depth は奥行きpx)
    static Color BodyColor(string nm)
    {
        switch (nm)
        {
            case "platform": return new Color(0.36f, 0.42f, 0.56f);
            case "platform_goal": return new Color(0.9f, 0.7f, 0.15f);
            case "ground": return new Color(0.11f, 0.17f, 0.23f);
            case "wall": return new Color(0.3f, 0.34f, 0.42f);
            case "rail": return new Color(0.33f, 0.33f, 0.4f);
            case "peg": return new Color(0.7f, 0.7f, 0.8f);
            case "bar": return new Color(0.8f, 0.8f, 0.87f);
            case "beam": return new Color(0.27f, 0.27f, 0.33f);
            case "rope": return new Color(0.79f, 0.64f, 0.42f);
            case "handle": return new Color(0.8f, 0.8f, 0.87f);
            case "bell": return new Color(1f, 0.82f, 0.29f);
            case "log": return new Color(0.54f, 0.35f, 0.17f);
        }
        return new Color(0.4f, 0.4f, 0.45f);
    }
    static float DepthOf(string nm)
    {
        switch (nm)
        {
            case "platform": case "platform_goal": return 80;
            case "ground": return 420;
            case "wall": return 130;
            case "rail": return 14;
            case "peg": return 26;
            case "handle": return 18;
            case "log": return 100;
        }
        return 30;
    }

    void Image3D(Cmd c)
    {
        Vector3 ctr = P3(c.m, c.a, c.b, 0);
        Vector2 sc = ScaleOf(c.m);
        float w = c.c * sc.x * U3, h = c.d * sc.y * U3, rot = RotOf(c.m);
        var spr = D.GetSprite(c.nm);
        string nm = c.nm;
        if (nm == "bg")
        {
            if (spr == null) return;
            var r = SprR(); r.sprite = spr; r.sortingOrder = -10; r.color = c.col;
            float k = 4.4f; Vector3 b = spr.bounds.size;
            r.transform.localPosition = new Vector3(0, 0, 7f); r.transform.localRotation = Quaternion.identity;
            r.transform.localScale = new Vector3(w * k / b.x, h * k / b.y, 1);
            return;
        }
        if (nm == "water")
        {
            Box(new Vector3(0, ctr.y - 0.12f, 3f), 40f, 0.24f, 30f, Quaternion.identity, new Color(0.02f, 0.09f, 0.2f), 0.05f);
            return;
        }
        if (nm == "wall" && spr != null)   // 曲面の壁: 絵の輪郭のまま、薄い層を重ねて厚みを付ける
        {
            int N = realQ ? 40 : 16; float dz = DepthOf(nm) * U3; Vector3 bb = spr.bounds.size;
            for (int k = 0; k < N; k++)
            {
                var r = SprR(); r.sprite = spr; r.sortingOrder = k; r.color = c.col * (k == 0 ? 1f : 0.82f);
                r.transform.localPosition = new Vector3(ctr.x, ctr.y, -dz * 0.5f + dz * k / (N - 1));
                r.transform.localRotation = Quaternion.Euler(0, 0, rot);
                r.transform.localScale = new Vector3(w / bb.x, h / bb.y, 1);
            }
            return;
        }
        float depth = DepthOf(nm) * U3;
        Color body = BodyColor(nm) * c.col; body.a = 1;
        Color dark = body * 0.72f; dark.a = 1;
        float frontZ;
        Quaternion qz = Quaternion.Euler(0, 0, rot);
        switch (nm)
        {
            case "log":
            {
                float rad = Mathf.Min(w, h) * 0.5f;
                Quaternion ax = qz * Quaternion.Euler(90, 0, 0);   // 軸を奥行き方向へ
                Cyl(ctr, rad, depth, ax, body, 0.03f);
                for (int k = 0; realQ && k < 5; k++)                // 年輪のような節
                    Cyl(ctr + new Vector3(0, 0, -depth * 0.5f + depth * (k + 0.5f) / 5f), rad + 0.012f, 0.035f, ax, dark, 0.008f);
                frontZ = -depth * 0.5f - 0.01f; break;
            }
            case "rope": case "bar": case "beam":
            {
                bool horiz = w > h;
                Quaternion ax = qz * (horiz ? Quaternion.Euler(0, 0, 90) : Quaternion.identity);
                float thick = Mathf.Min(w, h) * (nm == "rope" ? 1f : 1.25f), len = Mathf.Max(w, h);
                Cyl(ctr, thick * 0.5f, len, ax, body, thick * 0.3f);
                Vector3 dir = ax * Vector3.up;
                if (!realQ) { }
                else if (nm == "rope")   // よりを表す小さな節
                {
                    int n = Mathf.Max(2, Mathf.FloorToInt(len / 0.09f));
                    for (int k = 0; k < n; k++) Ball(ctr + dir * (-len * 0.5f + len * (k + 0.5f) / n) + new Vector3((k % 2 == 0 ? 1 : -1) * thick * 0.18f, 0, 0), thick * 0.62f / U3 * 0.5f, dark);
                }
                else { Ball(ctr + dir * len * 0.5f, thick * 0.75f / U3 * 0.5f, dark); Ball(ctr - dir * len * 0.5f, thick * 0.75f / U3 * 0.5f, dark); }
                frontZ = -thick * 0.5f - 0.005f; break;
            }
            case "bell":
            {
                Bell3D(ctr, w, h, body);
                if (realQ) { Ball(ctr + new Vector3(0, -h * 0.48f, 0), w * 0.09f / U3, dark); Ball(ctr + new Vector3(0, h * 0.52f, 0), w * 0.06f / U3, dark); }   // 舌と上の輪
                frontZ = -w * 0.5f - 0.005f; break;
            }
            default:
            {
                Box(ctr, w * 0.985f, h * 0.985f, depth, qz, body, Mathf.Min(0.05f, Mathf.Min(w, h, depth) * 0.3f));
                if (realQ && (nm == "platform" || nm == "platform_goal"))   // 縁のびょう
                {
                    int n = Mathf.Max(2, Mathf.FloorToInt(w / 0.36f));
                    for (int k = 0; k < n; k++)
                        Ball(ctr + new Vector3(-w * 0.5f + w * (k + 0.5f) / n, h * 0.5f - 0.075f, -depth * 0.5f - 0.004f), 2.6f, dark);
                }
                frontZ = -depth * 0.5f - 0.01f; break;
            }
        }
        if (spr != null)
        {
            var r = SprR(); r.sprite = spr; r.color = c.col; r.sortingOrder = 0;
            Vector3 b = spr.bounds.size;
            r.transform.localPosition = new Vector3(ctr.x, ctr.y, frontZ);
            r.transform.localRotation = qz;
            r.transform.localScale = new Vector3(w / b.x, h / b.y, 1);
        }
    }

    static readonly Color[] confetti = { new Color(1f, 0.35f, 0.4f), new Color(1f, 0.82f, 0.25f), new Color(0.35f, 0.85f, 1f), new Color(0.45f, 0.95f, 0.55f), new Color(0.9f, 0.5f, 1f), Color.white };
    void DrawEffects()
    {
        foreach (var e in rEvs)
        {
            float t = rp - e.t; if (t < 0f) continue;
            if (e.kind == 3 && t < 1.7f)   // 水しぶき: 水滴 + ひろがる波紋
            {
                int cnt = realQ ? 44 : 18; Color drop = new Color(0.68f, 0.88f, 1f);
                for (int i = 0; i < cnt; i++)
                {
                    float ang = Hash(i, 1) * 6.2832f, sp = 0.5f + Hash(i, 2) * 1.7f, vy = 2.4f + Hash(i, 3) * 3.6f;
                    float y = vy * t - 4.5f * 9f * 0.1f * t * t * 1.1f; if (y < -0.02f) continue;
                    Ball(e.pos + new Vector3(Mathf.Cos(ang) * sp * t, y, Mathf.Sin(ang) * sp * t * 0.7f), 2.2f + Hash(i, 4) * 2.8f, drop);
                }
                for (int r = 0; r < 2; r++)
                {
                    float tt = t - r * 0.18f; if (tt < 0f || tt > 1.4f) continue;
                    Cyl(e.pos + new Vector3(0, 0.04f, 0), 0.12f + tt * 1.25f, 0.02f, Quaternion.identity, Color.Lerp(new Color(0.8f, 0.94f, 1f), new Color(0.02f, 0.09f, 0.2f), tt / 1.4f), 0.004f);
                }
            }
            else if (e.kind == 1 && t < 3.6f)   // 紙吹雪
            {
                int cnt = realQ ? 110 : 40;
                for (int i = 0; i < cnt; i++)
                {
                    float vx = (Hash(i, 1) - 0.5f) * 5f, vy = 2.4f + Hash(i, 2) * 4.6f, vz = (Hash(i, 3) - 0.5f) * 2.4f;
                    float y = vy * t - 0.5f * 3.4f * t * t; if (y < -3.2f) continue;
                    Vector3 p = e.pos + new Vector3((Hash(i, 4) - 0.5f) * 0.4f + vx * t + Mathf.Sin(t * 6f + i) * 0.12f * t, 0.3f + y, vz * t);
                    Quaternion q = Quaternion.Euler(t * (240f + Hash(i, 5) * 360f), t * (180f + Hash(i, 6) * 300f), Hash(i, 7) * 360f);
                    Box(p, 0.075f, 0.045f, 0.006f, q, confetti[i % confetti.Length], 0.002f);
                }
            }
            else if (e.kind == 2 && t < 0.9f)   // ほこり
            {
                int cnt = realQ ? 12 : 6;
                for (int i = 0; i < cnt; i++)
                {
                    float ang = Hash(i, 1) * 6.2832f, sp = 0.3f + Hash(i, 2) * 0.7f, k = t / 0.9f;
                    Ball(e.pos + new Vector3(Mathf.Cos(ang) * sp * t, 0.1f + t * (0.3f + Hash(i, 3) * 0.5f), Mathf.Sin(ang) * sp * t * 0.6f), 4f + k * 7f, Color.Lerp(new Color(0.78f, 0.76f, 0.7f), new Color(0.35f, 0.38f, 0.5f), k));
                }
            }
        }
    }

    void RenderReplay()
    {
        int fi = 0; while (fi + 1 < D.FrameT.Count && D.FrameT[fi + 1] <= rp) fi++;
        var cmds = D.Frames[fi];
        ResetPools();
        foreach (var c in cmds)
        {
            switch (c.k)
            {
                case 0:
                {
                    Vector2 sc = ScaleOf(c.m); float w = c.c * sc.x * U3, h = c.d * sc.y * U3;
                    float dep = Mathf.Clamp(Mathf.Min(w, h), 0.06f, 0.4f);
                    Box(P3(c.m, c.a + c.c / 2f, c.b + c.d / 2f, 0), w, h, dep, Quaternion.Euler(0, 0, RotOf(c.m)), c.col, Mathf.Min(0.03f, dep * 0.3f)); break;
                }
                case 1:
                {
                    Vector2 sc = ScaleOf(c.m); Ball(P3(c.m, c.a, c.b, 0), c.c * sc.x, c.col); break;
                }
                case 2:
                    Limb(P3(c.m, c.a, c.b, 0), P3(c.m, c.c, c.d, 0), c.e * 0.5f * ScaleOf(c.m).x, c.col); break;
                case 3: Image3D(c); break;
                case 5: Ninja3D(c); break;
                case 6: NinjaHang3D(c); break;
            }
        }
        DrawEffects();
        HideUnused();

        // 追従カメラ: 忍者を追い、見せ場ではぐっと寄る。スティックで角度を変えられる
        Vector3 np = NinAt(rp), want3 = Vector3.Lerp(new Vector3(0, -0.2f, 0), np, 0.85f);
        foreach (var e in rEvs) if (e.kind == 3 && rp >= e.t) want3.y = Mathf.Max(want3.y, e.waterY + 0.1f);   // 水没後はカメラを水面より上に留める
        float wantDist = 6.4f; foreach (var w in rWin) if (rp >= w.x && rp <= w.y) wantDist = 4.6f;
        if (!rcamInit) { rcamT = want3; rcamDist = wantDist; rcamInit = true; }
        float kk = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 4.5f);
        rcamT = Vector3.Lerp(rcamT, want3, kk); rcamDist = Mathf.Lerp(rcamDist, wantDist, kk * 0.7f);
        Vector3 target = rcamT;
        var cam = D.Cam;
        Quaternion rot = Quaternion.Euler(rpitch * Mathf.Rad2Deg, ryaw * Mathf.Rad2Deg, 0);
        cam.transform.position = target + rot * new Vector3(0, 0, -rcamDist);
        cam.transform.LookAt(target);
        rlight.transform.rotation = Quaternion.Euler(48, -28 + ryaw * 20f, 0);

        float end = D.FrameT[D.FrameT.Count - 1];
        D.UiFit();
        D.FillRect(0, 0, W, 40, new Color(0, 0, 0, 0.55f));
        D.Txt("3D REPLAY" + (rpaused ? "  (一時停止)" : rspeed < 1f ? "  (スロー)" : autoSlow < 0.9f ? "  (スロー)" : ""), 14, 28, 20, Hx("#ffd24a"), 0);
        D.Txt("スティック: カメラの角度  L: スロー  R: 一時停止  A: もどる", W - 14, 28, 15, Color.white, 2);
        D.Bar(280, 510, 400, 8, Mathf.Clamp01(rp / Mathf.Max(0.01f, end)), Hx("#4ade80"));
        Subtitle();
    }
}
