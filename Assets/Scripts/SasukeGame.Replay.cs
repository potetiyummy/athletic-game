// 3Dリプレイ: プレイ中の描画命令 (箱・円・線・画像・忍者の姿勢) を記録しておき、
// 実際の3Dモデル (厚みのある足場・円柱の丸太・カプセルでできた忍者・水面・ライトと影) に組み直して、
// 自由に回せるカメラで再生する。
using System.Collections.Generic;
using UnityEngine;
using static Gfx;

public partial class SasukeGame
{
    const float U3 = 0.01f;   // 論理1px = 0.01unit
    St replayReturn;
    float rp, ryaw, rpitch, rdist = 8.2f, rspeed = 1f; bool rpaused;
    Transform rroot; Light rlight; Material litMat;
    readonly Dictionary<PrimitiveType, List<GameObject>> p3 = new Dictionary<PrimitiveType, List<GameObject>>();
    readonly Dictionary<PrimitiveType, int> p3n = new Dictionary<PrimitiveType, int>();
    readonly List<SpriteRenderer> rspr = new List<SpriteRenderer>(); int rsprN;
    MaterialPropertyBlock mpb; readonly List<Light> rlights = new List<Light>();

    void StartReplay()
    {
        if (D.Frames.Count < 2) return;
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
        if (!rpaused) rp += dt * rspeed;
        float end = (D.Frames.Count - 1) / 30f;
        if (rp > end) rp = 0;
        ryaw = Mathf.Clamp(ryaw + sx * dt * 1.6f, -1.45f, 1.45f);
        rpitch = Mathf.Clamp(rpitch - sy * dt * 1.0f, -0.1f, 1.2f);
        if (Mathf.Abs(sx) < 0.01f && Mathf.Abs(sy) < 0.01f) ryaw += Mathf.Sin(clock * 0.5f) * dt * 0.25f;   // 操作が無いときはゆっくり揺れる
    }

    // ---------------- 3D parts (pooled) ----------------
    GameObject Prim(PrimitiveType t, Color c)
    {
        List<GameObject> l; if (!p3.TryGetValue(t, out l)) { l = new List<GameObject>(); p3[t] = l; p3n[t] = 0; }
        int i = p3n[t]++;
        if (i == l.Count)
        {
            var go = GameObject.CreatePrimitive(t); Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(rroot, false); go.GetComponent<Renderer>().sharedMaterial = litMat; l.Add(go);
        }
        var o = l[i]; o.SetActive(true);
        mpb.SetColor("_Color", c); o.GetComponent<Renderer>().SetPropertyBlock(mpb);
        return o;
    }
    SpriteRenderer SprR()
    {
        if (rsprN == rspr.Count) { var go = new GameObject("img"); go.transform.SetParent(rroot, false); rspr.Add(go.AddComponent<SpriteRenderer>()); }
        var r = rspr[rsprN++]; r.gameObject.SetActive(true); return r;
    }
    void ResetPools()
    {
        var keys = new List<PrimitiveType>(p3n.Keys);
        foreach (var k in keys) p3n[k] = 0;
        rsprN = 0;
    }
    void HideUnused()
    {
        foreach (var kv in p3) for (int i = p3n[kv.Key]; i < kv.Value.Count; i++) kv.Value[i].SetActive(false);
        for (int i = rsprN; i < rspr.Count; i++) rspr[i].gameObject.SetActive(false);
    }

    static Vector3 P3(Matrix4x4 m, float x, float y, float z)
    {
        Vector3 p = m.MultiplyPoint3x4(new Vector3(x, y, 0));
        return new Vector3((p.x - 960f / 2f) * U3, (540f / 2f - p.y) * U3, z * U3);
    }
    static float RotOf(Matrix4x4 m) { return -Mathf.Atan2(m.m10, m.m00) * Mathf.Rad2Deg; }
    static Vector2 ScaleOf(Matrix4x4 m) { return new Vector2(new Vector2(m.m00, m.m10).magnitude, new Vector2(m.m01, m.m11).magnitude); }

    void Limb(Vector3 a, Vector3 b, float rPx, Color c)
    {
        var go = Prim(PrimitiveType.Capsule, c);
        float len = Vector3.Distance(a, b);
        go.transform.position = (a + b) * 0.5f;
        go.transform.rotation = len > 1e-4f ? Quaternion.FromToRotation(Vector3.up, b - a) : Quaternion.identity;
        go.transform.localScale = new Vector3(rPx * 2f * U3, Mathf.Max(len, rPx * 2f * U3) * 0.5f, rPx * 2f * U3);
    }
    void Ball(Vector3 p, float rPx, Color c)
    {
        var go = Prim(PrimitiveType.Sphere, c); go.transform.position = p; go.transform.rotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * rPx * 2f * U3;
    }

    static readonly Color cDark = new Color(0.13f, 0.13f, 0.17f), cBody = new Color(1f, 0.48f, 0.09f), cArm = new Color(1f, 0.6f, 0.24f), cSkin = new Color(1f, 0.84f, 0.69f);
    void Head(Vector3 c)
    {
        Ball(c, 11, cSkin);
        var band = Prim(PrimitiveType.Cylinder, Color.white);
        band.transform.position = c + new Vector3(0, 3f * U3, 0); band.transform.rotation = Quaternion.identity;
        band.transform.localScale = new Vector3(22.6f * U3, 1.6f * U3, 22.6f * U3);
    }
    void Ninja3D(Cmd c)
    {
        var m = c.m * Matrix4x4.Translate(new Vector3(c.a, c.b, 0));
        float lean = c.c, crouch = c.d; int arms = (int)c.e; float leg = c.f;
        float hipY = -40 + crouch * 10, shY = -76 + crouch * 18, lx = lean * 28;
        Vector3 hip = P3(m, 0, hipY, 0), sh = P3(m, lx, shY + 4, 0);
        if (float.IsNaN(leg))
        {
            Limb(hip, P3(m, -10, 0, -5), 4.5f, cDark); Limb(hip, P3(m, 10, 0, 5), 4.5f, cDark);
        }
        else
        {
            float a = Mathf.Sin(leg) * 18f;
            Limb(hip, P3(m, a, -Mathf.Abs(Mathf.Cos(leg)) * 10f, -5), 4.5f, cDark); Limb(hip, P3(m, -a, -Mathf.Abs(Mathf.Sin(leg)) * 10f, 5), 4.5f, cDark);
        }
        Limb(hip, P3(m, lx, shY, 0), 7, cBody);
        if (arms == 1) { Limb(sh + new Vector3(0, 0, -.08f), P3(m, lx - 34, shY - 6, -9), 3.5f, cArm); Limb(sh + new Vector3(0, 0, .08f), P3(m, lx + 34, shY - 6, 9), 3.5f, cArm); }
        else if (arms == 2) { Limb(sh, P3(m, lx - 20, shY - 28, -9), 3.5f, cArm); Limb(sh, P3(m, lx + 20, shY - 28, 9), 3.5f, cArm); }
        else { Limb(sh, P3(m, lx - 16 - lean * 10, shY + 24, -9), 3.5f, cArm); Limb(sh, P3(m, lx + 16 - lean * 10, shY + 24, 9), 3.5f, cArm); }
        Head(P3(m, lx * 1.2f, shY - 14, 0));
    }
    void NinjaHang3D(Cmd c)
    {
        var m = c.m * Matrix4x4.TRS(new Vector3(c.a, c.b, 0), Quaternion.Euler(0, 0, c.c * Mathf.Rad2Deg), Vector3.one);
        float kick = c.d;
        Limb(P3(m, -7, 0, -9), P3(m, -4, 34, -6), 3.5f, cArm); Limb(P3(m, 7, 0, 9), P3(m, 4, 34, 6), 3.5f, cArm);
        Limb(P3(m, 0, 34, 0), P3(m, 0, 76, 0), 7, cBody);
        Limb(P3(m, 0, 76, 0), P3(m, -6 + kick, 112, -5), 4.5f, cDark); Limb(P3(m, 0, 76, 0), P3(m, 6 + kick, 112, 5), 4.5f, cDark);
        Head(P3(m, 0, 24, 0));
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
            var pl = Prim(PrimitiveType.Cube, new Color(0.02f, 0.09f, 0.2f));
            pl.transform.position = new Vector3(0, ctr.y - 0.12f, 3f); pl.transform.rotation = Quaternion.identity;
            pl.transform.localScale = new Vector3(40f, 0.24f, 30f);
            return;
        }
        if (nm == "wall" && spr != null)   // 曲面の壁: 絵の輪郭のまま、薄い層を重ねて厚みを付ける
        {
            const int N = 18; float dz = DepthOf(nm) * U3; Vector3 bb = spr.bounds.size;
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
        GameObject go;
        float frontZ;
        switch (nm)
        {
            case "log":
                go = Prim(PrimitiveType.Cylinder, body);
                go.transform.position = ctr; go.transform.rotation = Quaternion.Euler(90, 0, 0) * Quaternion.Euler(0, rot, 0);   // 軸を奥行き方向へ
                go.transform.rotation = Quaternion.Euler(0, 0, rot) * Quaternion.Euler(90, 0, 0);
                go.transform.localScale = new Vector3(w, depth * 0.5f, h);
                frontZ = -depth * 0.5f - 0.01f; break;
            case "rope": case "bar": case "beam":
                go = Prim(PrimitiveType.Cylinder, body); go.transform.position = ctr;
                bool horiz = w > h;
                go.transform.rotation = Quaternion.Euler(0, 0, rot) * (horiz ? Quaternion.Euler(0, 0, 90) : Quaternion.identity);
                float thick = Mathf.Min(w, h) * (nm == "rope" ? 1f : 1.25f), len = Mathf.Max(w, h);
                go.transform.localScale = new Vector3(thick, len * 0.5f, thick);
                frontZ = -thick * 0.5f - 0.005f; break;
            case "bell":
                go = Prim(PrimitiveType.Sphere, body); go.transform.position = ctr; go.transform.rotation = Quaternion.identity;
                go.transform.localScale = new Vector3(w * 0.95f, h * 0.95f, w * 0.95f);
                frontZ = -w * 0.5f - 0.005f; break;
            default:
                go = Prim(PrimitiveType.Cube, body); go.transform.position = ctr;
                go.transform.rotation = Quaternion.Euler(0, 0, rot);
                go.transform.localScale = new Vector3(w * 0.985f, h * 0.985f, depth);
                frontZ = -depth * 0.5f - 0.01f; break;
        }
        if (spr != null)
        {
            var r = SprR(); r.sprite = spr; r.color = c.col; r.sortingOrder = 0;
            Vector3 b = spr.bounds.size;
            r.transform.localPosition = new Vector3(ctr.x, ctr.y, frontZ);
            r.transform.localRotation = Quaternion.Euler(0, 0, rot);
            r.transform.localScale = new Vector3(w / b.x, h / b.y, 1);
        }
    }

    void RenderReplay()
    {
        int fi = Mathf.Clamp((int)(rp * 30f), 0, D.Frames.Count - 1);
        var cmds = D.Frames[fi];
        ResetPools();
        foreach (var c in cmds)
        {
            switch (c.k)
            {
                case 0:
                {
                    Vector2 sc = ScaleOf(c.m); float w = c.c * sc.x * U3, h = c.d * sc.y * U3;
                    var go = Prim(PrimitiveType.Cube, c.col);
                    go.transform.position = P3(c.m, c.a + c.c / 2f, c.b + c.d / 2f, 0); go.transform.rotation = Quaternion.Euler(0, 0, RotOf(c.m));
                    go.transform.localScale = new Vector3(w, h, Mathf.Clamp(Mathf.Min(w, h), 0.06f, 0.4f)); break;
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
        HideUnused();

        // 軌道カメラ (ステージの中心を向く)
        Vector3 target = new Vector3(0, -0.2f, 0);
        var cam = D.Cam;
        Quaternion rot = Quaternion.Euler(rpitch * Mathf.Rad2Deg, ryaw * Mathf.Rad2Deg, 0);
        cam.transform.position = target + rot * new Vector3(0, 0, -rdist);
        cam.transform.LookAt(target);
        rlight.transform.rotation = Quaternion.Euler(48, -28 + ryaw * 20f, 0);

        float end = (D.Frames.Count - 1) / 30f;
        D.FillRect(0, 0, W, 40, new Color(0, 0, 0, 0.55f));
        D.Txt("3D REPLAY" + (rpaused ? "  (一時停止)" : rspeed < 1f ? "  (スロー)" : ""), 14, 28, 20, Hx("#ffd24a"), 0);
        D.Txt("スティック: カメラ  L: スロー  R: 一時停止  A: もどる", W - 14, 28, 15, Color.white, 2);
        D.Bar(280, 510, 400, 8, Mathf.Clamp01(rp / Mathf.Max(0.01f, end)), Hx("#4ade80"));
        Subtitle();
    }
}
