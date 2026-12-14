// 起動時の更新確認 (GitHub Releases)。
//  1. 「更新プログラムを確認しています...」を表示して最新リリースを問い合わせる
//  2. 新しい版があれば「更新」「このバージョンをスキップ」の2択を表示
//     - 更新: 自分のビットに合うインストーラーをダウンロード → SHA-256 検証 → 起動してゲームを終了
//     - スキップ: そのバージョンを記憶し、次回以降そのバージョンでは聞かない (さらに新しい版が出れば再度表示)
//  通信に失敗したら何も言わずにタイトルへ進みます。送信するのは GitHub API への GET のみで、個人情報は含みません。
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using static Gfx;

public partial class SasukeGame
{
    // 配布元は案内ファイル update.json で切り替えられる (取得できなければ下の既定値を使う)。
    const string DefaultRepo = "potetiyummy/athletic-game";
    const string ManifestUrl = "https://raw.githubusercontent.com/potetiyummy/athletic-game/main/update.json";
    string repo = DefaultRepo;
    string DownloadPrefix { get { return "https://github.com/" + repo + "/releases/download/"; } }

    [System.Serializable] class UpManifest { public string source; public string installer_min; }

    [System.Serializable] class GhAsset { public string name; public string browser_download_url; public string digest; }
    [System.Serializable] class GhRelease { public string tag_name; public bool draft, prerelease; public GhAsset[] assets; }
    [System.Serializable] class GhList { public GhRelease[] items; }

    string upTag, upUrl, upName, upDigest, upError = "";
    bool upPre;   // pre-release は通知に「Preview」を付ける
    string UpLabel { get { return upTag + (upPre ? " Preview" : ""); } }
    int upSel, upPrevDir;
    float upProgress;
    bool upCancel;
    UnityWebRequest upReq;

    static bool TryVer(string tag, out System.Version v)
    {
        v = null;
        return !string.IsNullOrEmpty(tag) && System.Version.TryParse(tag.TrimStart('v', 'V'), out v);
    }

    IEnumerator CheckUpdate()
    {
        state = St.Checking; upCancel = false;
        float t0 = Time.realtimeSinceStartup;
        System.Version cur;
        if (!TryVer(Application.version, out cur)) { state = St.Title; yield break; }

        // 案内ファイルから配布元を取得 (失敗しても既定の配布元で続行)
        upReq = UnityWebRequest.Get(ManifestUrl);
        upReq.SetRequestHeader("User-Agent", "AthleticGame-Updater");
        upReq.timeout = 5;
        var mop = upReq.SendWebRequest();
        while (!mop.isDone && !upCancel) yield return null;
        if (upCancel) { upReq.Abort(); upReq.Dispose(); state = St.Title; yield break; }
        if (upReq.result == UnityWebRequest.Result.Success)
        {
            try
            {
                var man = JsonUtility.FromJson<UpManifest>(upReq.downloadHandler.text);
                if (man != null && !string.IsNullOrEmpty(man.source) && System.Text.RegularExpressions.Regex.IsMatch(man.source, @"^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$"))
                    repo = man.source;
            }
            catch { }
        }
        upReq.Dispose();

        upReq = UnityWebRequest.Get("https://api.github.com/repos/" + repo + "/releases?per_page=20");
        upReq.SetRequestHeader("User-Agent", "AthleticGame-Updater");
        upReq.SetRequestHeader("Accept", "application/vnd.github+json");
        upReq.timeout = 8;
        var op = upReq.SendWebRequest();
        while (!op.isDone && !upCancel) yield return null;
        if (upCancel) { upReq.Abort(); upReq.Dispose(); state = St.Title; yield break; }

        float wait = 0.8f - (Time.realtimeSinceStartup - t0);   // 表示が一瞬で消えないように
        if (wait > 0) yield return new WaitForSeconds(wait);
        if (upReq.result != UnityWebRequest.Result.Success) { upReq.Dispose(); state = St.Title; yield break; }
        string json = upReq.downloadHandler.text; upReq.Dispose();

        GhList list = null;
        try { list = JsonUtility.FromJson<GhList>("{\"items\":" + json + "}"); } catch { }
        if (list == null || list.items == null) { state = St.Title; yield break; }

        string suffix = "-installer-" + (System.IntPtr.Size == 8 ? "64" : "32") + "bit.exe";
        System.Version bestV = cur; GhRelease best = null; GhAsset bestAsset = null;
        foreach (var r in list.items)
        {
            System.Version v;
            if (r == null || r.draft || r.assets == null || !TryVer(r.tag_name, out v) || v <= bestV) continue;
            foreach (var a in r.assets)
            {
                if (a != null && a.name != null && a.name.EndsWith(suffix) && a.browser_download_url != null && a.browser_download_url.StartsWith(DownloadPrefix))
                { best = r; bestV = v; bestAsset = a; break; }
            }
        }
        if (best == null || PlayerPrefs.GetString("skipVersion", "") == best.tag_name) { state = St.Title; yield break; }

        upTag = best.tag_name; upPre = best.prerelease; upUrl = bestAsset.browser_download_url; upName = bestAsset.name; upDigest = bestAsset.digest;
        upSel = 0; upPrevDir = 0; state = St.UpdatePrompt;
    }

    void UpdateFail(string msg) { upError = msg; state = St.UpdateError; }

    IEnumerator DoUpdate()
    {
        state = St.Downloading; upProgress = 0;
        string path = Path.Combine(Path.GetTempPath(), upName);
        var req = new UnityWebRequest(upUrl, UnityWebRequest.kHttpVerbGET);
        req.downloadHandler = new DownloadHandlerFile(path) { removeFileOnAbort = true };
        req.SetRequestHeader("User-Agent", "AthleticGame-Updater");
        var op = req.SendWebRequest();
        while (!op.isDone) { upProgress = req.downloadProgress; yield return null; }
        bool ok = req.result == UnityWebRequest.Result.Success; req.Dispose();
        if (!ok) { UpdateFail("ダウンロードに失敗しました。"); yield break; }

        // GitHub が付ける SHA-256 と照合 (改ざん・破損の検出)
        if (!string.IsNullOrEmpty(upDigest) && upDigest.StartsWith("sha256:"))
        {
            string expect = upDigest.Substring(7).ToLowerInvariant(), actual;
            using (var sha = System.Security.Cryptography.SHA256.Create())
            using (var fs = File.OpenRead(path))
                actual = System.BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
            if (actual != expect) { try { File.Delete(path); } catch { } UpdateFail("ダウンロードしたファイルの検証に失敗しました。"); yield break; }
        }

        bool started = false;
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = path, UseShellExecute = true });
            started = true;
        }
        catch { }
        if (!started) { UpdateFail("インストーラーを起動できませんでした。"); yield break; }
        upProgress = 1;
        Application.Quit();
    }

    // 更新関連の状態の入力処理。処理した場合は true
    bool UpdateStep()
    {
        switch (state)
        {
            case St.Checking:
                if (actP || startP) upCancel = true;     // 通信に時間がかかる場合はボタンで中断してタイトルへ
                return true;
            case St.UpdatePrompt:
                {
                    int dir = sx < -0.5f ? -1 : sx > 0.5f ? 1 : 0;
                    if (dir != 0 && dir != upPrevDir) upSel = dir < 0 ? 0 : 1;
                    upPrevDir = dir;
                    if (actP)
                    {
                        if (upSel == 0) StartCoroutine(DoUpdate());
                        else { PlayerPrefs.SetString("skipVersion", upTag); PlayerPrefs.Save(); state = St.Title; }
                        Beep(660, 0.1f);
                    }
                    return true;
                }
            case St.Downloading: return true;
            case St.UpdateError: if (actP) state = St.Title; return true;
        }
        return false;
    }

    void Button(float x, float y, float w, float h, string label, bool sel)
    {
        D.FillRect(x - 3, y - 3, w + 6, h + 6, sel ? Hx("#ffffff") : new Color(0, 0, 0, 0));
        D.FillRect(x, y, w, h, sel ? Hx("#ffd24a") : Hx("#1b2a3a"));
        D.Txt(label, x + w / 2, y + 36, 22, sel ? Hx("#1a1208") : Color.white);
    }

    // 更新関連の状態の描画。描いた場合は true
    bool RenderUpdate()
    {
        if (state != St.Checking && state != St.UpdatePrompt && state != St.Downloading && state != St.UpdateError) return false;
        D.Bg(); D.Water();
        D.Txt("ATHLETIC GAME", W / 2, 190, 76, Hx("#ff8a1f"));
        D.FillRect(0, 260, W, 200, new Color(0, 0, 0, 0.85f));
        switch (state)
        {
            case St.Checking:
                D.Txt("更新プログラムを確認しています...", W / 2, 345, 30, Color.white);
                D.Txt("Aボタンでスキップ", W / 2, 400, 16, Hx("#9fd0ff"));
                break;
            case St.UpdatePrompt:
                D.Txt("新しいバージョン " + UpLabel + " があります", W / 2, 305, 30, Color.white);
                D.Txt("現在のバージョン: v" + Application.version, W / 2, 335, 18, Hx("#9fd0ff"));
                Button(W / 2 - 285, 358, 240, 52, "更新", upSel == 0);
                Button(W / 2 - 15, 358, 300, 52, "このバージョンをスキップ", upSel == 1);
                D.Txt("←→ で選択 / Aボタンで決定", W / 2, 440, 16, Hx("#9fd0ff"));
                break;
            case St.Downloading:
                D.Txt("更新プログラムをダウンロードしています... " + Mathf.RoundToInt(upProgress * 100) + "%", W / 2, 345, 26, Color.white);
                D.Bar(W / 2 - 200, 375, 400, 14, upProgress, Hx("#4ade80"));
                break;
            case St.UpdateError:
                D.Txt(upError, W / 2, 345, 26, Hx("#ff5a5a"));
                D.Txt("Aボタンで続行", W / 2, 400, 18, Hx("#ffd24a"));
                break;
        }
        return true;
    }
}
