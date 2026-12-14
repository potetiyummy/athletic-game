// Athletic Game updater: a small stand-alone window used by the game's "Update" button.
//   game closes -> this window: check the latest app package -> download + SHA-256 check ->
//   compare with the installed files -> replace ONLY the files that differ -> restart the game.
// Files that are not part of the app (save data etc.) are never touched.
// Built with the C# compiler that ships with Windows (.NET Framework 4.x, C# 5): see Installer/build.py.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Athletic Game Updater")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace AthleticUpdater
{
    class UpdateException : Exception { public UpdateException(string m) : base(m) { } }

    static class Program
    {
        public static string Dir = "", Arch = "64", Tag = "", GameExe = "AthleticGame.exe";
        public static int Pid;
        const string DefaultRepo = "potetiyummy/athletic-game";
        const string ManifestUrl = "https://raw.githubusercontent.com/potetiyummy/athletic-game/main/update.json";
        const string UnKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\AthleticGame";
        static readonly bool Ja = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja";
        public static string T(string ja, string en) { return Ja ? ja : en; }

        [STAThread]
        static int Main(string[] a)
        {
            bool fromTemp = false;
            for (int i = 0; i < a.Length; i++)
            {
                string v = i + 1 < a.Length ? a[i + 1] : "";
                switch (a[i])
                {
                    case "--dir": Dir = v; i++; break;
                    case "--arch": Arch = v; i++; break;
                    case "--pid": int.TryParse(v, out Pid); i++; break;
                    case "--tag": Tag = v; i++; break;
                    case "--exe": GameExe = v; i++; break;
                    case "--from-temp": fromTemp = true; break;
                }
            }
            Application.EnableVisualStyles();
            if (Arch != "64" && Arch != "32") Arch = "64";
            GameExe = Path.GetFileName(GameExe);
            if (string.IsNullOrEmpty(Dir) || !Directory.Exists(Dir) || !File.Exists(Path.Combine(Dir, GameExe)) || !Directory.Exists(Path.Combine(Dir, "AthleticGame_Data")))
            {
                MessageBox.Show(T("更新するゲームのフォルダが見つかりません。", "The game folder to update was not found."), "Athletic Game", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
            Dir = Path.GetFullPath(Dir).TrimEnd('\\');

            // run from a temporary copy so that this tool can also replace its own file
            if (!fromTemp)
            {
                try
                {
                    string tmp = Path.Combine(Path.GetTempPath(), "AthleticGameUpdater_" + Guid.NewGuid().ToString("N").Substring(0, 8));
                    Directory.CreateDirectory(tmp);
                    string me = Path.Combine(tmp, "AthleticUpdater.exe");
                    File.Copy(Assembly.GetExecutingAssembly().Location, me, true);
                    Process.Start(new ProcessStartInfo { FileName = me, Arguments = Args() + " --from-temp", UseShellExecute = false });
                    return 0;
                }
                catch (Exception ex) { MessageBox.Show(ex.Message, "Athletic Game", MessageBoxButtons.OK, MessageBoxIcon.Error); return 1; }
            }

            // no write permission (e.g. Program Files) -> ask for administrator rights once
            if (!CanWrite(Dir) && !IsAdmin())
            {
                try
                {
                    Process.Start(new ProcessStartInfo { FileName = Assembly.GetExecutingAssembly().Location, Arguments = Args() + " --from-temp", Verb = "runas", UseShellExecute = true });
                }
                catch (Exception)
                {
                    MessageBox.Show(T("管理者権限が許可されなかったため、更新できませんでした。ゲームを起動します。", "Administrator permission was not granted, so the update could not be done. The game will start."),
                        "Athletic Game", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    LaunchGame();
                }
                return 0;
            }
            Application.Run(new MainForm());
            return 0;
        }

        static string Q(string s) { return "\"" + s + "\""; }
        static string Args() { return "--dir " + Q(Dir) + " --arch " + Arch + " --pid " + Pid + " --tag " + Q(Tag) + " --exe " + Q(GameExe); }
        static bool IsAdmin() { return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator); }
        static bool CanWrite(string dir)
        {
            try { string f = Path.Combine(dir, ".ag_write_test"); File.WriteAllText(f, "x"); File.Delete(f); return true; }
            catch (Exception) { return false; }
        }

        // explorer.exe starts the game with the normal (non-elevated) user rights
        public static void LaunchGame()
        {
            try { Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = Q(Path.Combine(Dir, GameExe)), UseShellExecute = false }); } catch (Exception) { }
        }

        // ------------------------------------------------------------------------------------------------
        static string LogFile = Path.Combine(Path.GetTempPath(), "AthleticGameUpdater.log");
        static void L(string m) { try { File.AppendAllText(LogFile, DateTime.Now.ToString("HH:mm:ss ") + m + "\r\n"); } catch (Exception) { } }

        public static void Run(Action<string> step0, Action<string> log0, Action<int> progress)
        {
            Action<string> step = delegate (string m) { L("STEP " + m); step0(m); };
            Action<string> log = delegate (string m) { L("  " + m); log0(m); };
            try { File.Delete(LogFile); } catch (Exception) { }
            try { RunWork(step, log, progress); } catch (Exception ex) { L("ERROR " + ex); throw; }
        }

        static void RunWork(Action<string> step, Action<string> log, Action<int> progress)
        {
            string work = Path.Combine(Path.GetTempPath(), "AthleticGameUpdate_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(work);
            try { RunCore(work, step, log, progress); }
            finally { try { Directory.Delete(work, true); } catch (Exception) { } }
        }

        static void RunCore(string work, Action<string> step, Action<string> log, Action<int> progress)
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;   // TLS 1.2
            var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

            step(T("ゲームの終了を待っています…", "Waiting for the game to close..."));
            if (Pid > 0)
            {
                try { using (var p = Process.GetProcessById(Pid)) { if (!p.WaitForExit(30000)) throw new UpdateException(T("ゲームが終了しませんでした。ゲームを閉じてからやり直してください。", "The game did not close. Close it and try again.")); } }
                catch (ArgumentException) { }
            }

            step(T("最新バージョンを確認しています…", "Checking the latest version..."));
            string repo = DefaultRepo;
            try
            {
                var m = js.DeserializeObject(GetText(ManifestUrl)) as Dictionary<string, object>;
                object s;
                if (m != null && m.TryGetValue("source", out s) && s is string && Regex.IsMatch((string)s, @"^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$")) repo = (string)s;
            }
            catch (Exception) { }
            object[] rels;
            try { rels = js.DeserializeObject(GetText("https://api.github.com/repos/" + repo + "/releases?per_page=30")) as object[]; }
            catch (Exception ex) { throw new UpdateException(T("GitHub に接続できませんでした: ", "Could not reach GitHub: ") + ex.Message); }
            if (rels == null) throw new UpdateException(T("リリース情報を読み取れませんでした。", "Could not read the release list."));

            string pattern = "-app-" + Arch + "bit.zip", prefix = "https://github.com/" + repo + "/releases/download/";
            string version = null, url = null, digest = null; Version best = new Version(0, 0);
            foreach (object o in rels)
            {
                var r = o as Dictionary<string, object>; if (r == null) continue;
                if (r.ContainsKey("draft") && (r["draft"] is bool) && (bool)r["draft"]) continue;
                string tag = r.ContainsKey("tag_name") ? r["tag_name"] as string : null; Version v;
                if (tag == null || !Version.TryParse(tag.TrimStart('v', 'V'), out v)) continue;
                if (Tag.Length > 0 ? !string.Equals(tag, Tag, StringComparison.OrdinalIgnoreCase) : v <= best) continue;
                var assets = r.ContainsKey("assets") ? r["assets"] as object[] : null; if (assets == null) continue;
                foreach (object ao in assets)
                {
                    var a = ao as Dictionary<string, object>; if (a == null) continue;
                    string n = a.ContainsKey("name") ? a["name"] as string : null, u = a.ContainsKey("browser_download_url") ? a["browser_download_url"] as string : null;
                    if (n != null && u != null && n.EndsWith(pattern) && u.StartsWith(prefix))
                    { best = v; version = tag.TrimStart('v', 'V'); url = u; digest = a.ContainsKey("digest") ? a["digest"] as string : null; break; }
                }
            }
            if (url == null) throw new UpdateException(T("更新ファイルが見つかりませんでした。", "No update package was found."));
            log("v" + version);

            step(T("ダウンロードしています…", "Downloading..."));
            string zip = Path.Combine(work, "app.zip");
            try
            {
                var req = (HttpWebRequest)WebRequest.Create(url);
                req.UserAgent = "AthleticGame-Updater"; req.Timeout = 30000; req.ReadWriteTimeout = 30000;
                using (var resp = req.GetResponse())
                using (var inp = resp.GetResponseStream())
                using (var outp = File.Create(zip))
                {
                    long total = resp.ContentLength, done = 0; var buf = new byte[262144]; int n;
                    while ((n = inp.Read(buf, 0, buf.Length)) > 0) { outp.Write(buf, 0, n); done += n; if (total > 0) progress((int)(100 * done / total)); }
                }
            }
            catch (Exception ex) { throw new UpdateException(T("ダウンロードに失敗しました: ", "Download failed: ") + ex.Message); }

            step(T("ファイルを検証しています (SHA-256)…", "Verifying the file (SHA-256)..."));
            if (digest == null || !digest.StartsWith("sha256:")) throw new UpdateException(T("検証用のハッシュが公開されていません。", "No SHA-256 hash is published for this file."));
            if (!string.Equals(Sha256(zip), digest.Substring(7), StringComparison.OrdinalIgnoreCase)) throw new UpdateException(T("ダウンロードしたファイルの検証に失敗しました。", "The downloaded file failed verification."));
            log(T("検証OK", "Verified"));

            step(T("更新対象のファイルを確認しています…", "Checking which files need updating..."));
            string x = Path.Combine(work, "x");
            ZipFile.ExtractToDirectory(zip, x);
            File.Delete(zip);
            string root = Path.GetFullPath(x).TrimEnd('\\');
            var all = new List<string>(); var changed = new List<string>(); var dirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string f in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
            {
                string rel = f.Substring(root.Length).TrimStart('\\'); all.Add(rel);
                for (string d = Path.GetDirectoryName(rel); !string.IsNullOrEmpty(d); d = Path.GetDirectoryName(d)) dirs.Add(d);
                string dst = Path.Combine(Dir, rel); bool same = false;
                if (File.Exists(dst) && new FileInfo(dst).Length == new FileInfo(f).Length) same = Sha256(dst) == Sha256(f);
                if (!same) changed.Add(rel);
            }
            log(T("更新するファイル: ", "Files to update: ") + changed.Count + " / " + all.Count);

            step(T("ファイルを更新しています…", "Updating files..."));
            for (int i = 0; i < changed.Count; i++)
            {
                string dst = Path.Combine(Dir, changed[i]);
                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                for (int t = 0; ; t++)
                {
                    try { File.Copy(Path.Combine(root, changed[i]), dst, true); break; }
                    catch (IOException) { if (t >= 6) throw new UpdateException(T("ファイルを書き込めませんでした: ", "Could not write: ") + changed[i]); Thread.Sleep(500); }
                    catch (UnauthorizedAccessException) { if (t >= 6) throw new UpdateException(T("ファイルを書き込めませんでした: ", "Could not write: ") + changed[i]); Thread.Sleep(500); }
                }
                progress(100 * (i + 1) / Math.Max(1, changed.Count));
            }

            step(T("仕上げをしています…", "Finishing up..."));
            string manifest = Path.Combine(Dir, ".athletic_manifest.txt");
            if (File.Exists(manifest))
            {
                var keep = new HashSet<string>(all, StringComparer.OrdinalIgnoreCase);
                foreach (string line in File.ReadAllLines(manifest))   // files an older version shipped but this one dropped
                    if (line.StartsWith("F ") && !keep.Contains(line.Substring(2)))
                    { try { string old = Path.Combine(Dir, line.Substring(2)); if (File.Exists(old)) { File.Delete(old); log(T("削除: ", "Removed: ") + line.Substring(2)); } } catch (Exception) { } }
                var sb = new StringBuilder(); all.Sort(StringComparer.Ordinal);
                foreach (string n in all) sb.Append("F ").Append(n).Append("\r\n");
                var dl = new List<string>(dirs); dl.Sort((p, q) => q.Length.CompareTo(p.Length));   // deepest first
                foreach (string d in dl) sb.Append("D ").Append(d).Append("\r\n");
                File.WriteAllText(manifest, sb.ToString(), Encoding.ASCII);
            }
            foreach (RegistryKey hive in new[] { Registry.LocalMachine, Registry.CurrentUser })   // version shown in "Apps & features"
            {
                try { using (var k = hive.OpenSubKey(UnKey, true)) { if (k != null) k.SetValue("DisplayVersion", version); } } catch (Exception) { }
            }
        }

        static string GetText(string url)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "AthleticGame-Updater"; req.Accept = "application/vnd.github+json"; req.Timeout = 15000;
            using (var resp = req.GetResponse()) using (var rd = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) return rd.ReadToEnd();
        }

        static string Sha256(string path)
        {
            using (var sha = SHA256.Create()) using (var fs = File.OpenRead(path)) return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
        }
    }

    class MainForm : Form
    {
        Label stepLabel; ProgressBar bar; ListBox list; Button launch, close;

        public MainForm()
        {
            Text = Program.T("Athletic Game 更新", "Athletic Game Update");
            ClientSize = new Size(480, 300); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen; Font = new Font("Yu Gothic UI", 9.5f);
            stepLabel = new Label { Left = 16, Top = 14, Width = 448, Height = 24, Font = new Font(Font, FontStyle.Bold), Text = "…" };
            bar = new ProgressBar { Left = 16, Top = 44, Width = 448, Height = 18, Style = ProgressBarStyle.Marquee };
            list = new ListBox { Left = 16, Top = 74, Width = 448, Height = 170, IntegralHeight = false, SelectionMode = SelectionMode.None };
            launch = new Button { Left = 248, Top = 256, Width = 130, Height = 30, Text = Program.T("ゲームを起動", "Start the game"), Visible = false };
            close = new Button { Left = 386, Top = 256, Width = 78, Height = 30, Text = Program.T("閉じる", "Close"), Visible = false };
            launch.Click += delegate { Program.LaunchGame(); Close(); };
            close.Click += delegate { Close(); };
            Controls.AddRange(new Control[] { stepLabel, bar, list, launch, close });
            Shown += delegate { var t = new Thread(Work) { IsBackground = true }; t.Start(); };
        }

        void UI(Action a) { try { BeginInvoke(a); } catch (Exception) { } }

        void Work()
        {
            try
            {
                Program.Run(
                    s => UI(delegate { stepLabel.Text = s; list.Items.Add("・ " + s); list.TopIndex = list.Items.Count - 1; bar.Style = ProgressBarStyle.Marquee; }),
                    s => UI(delegate { list.Items.Add("    " + s); list.TopIndex = list.Items.Count - 1; }),
                    p => UI(delegate { bar.Style = ProgressBarStyle.Continuous; bar.Value = Math.Max(0, Math.Min(100, p)); }));
                UI(delegate
                {
                    bar.Style = ProgressBarStyle.Continuous; bar.Value = 100;
                    stepLabel.Text = Program.T("更新が完了しました。ゲームを起動します…", "Update complete. Starting the game...");
                });
                Thread.Sleep(1200);
                Program.LaunchGame();
                UI(Close);
            }
            catch (Exception ex)
            {
                UI(delegate
                {
                    bar.Style = ProgressBarStyle.Continuous; bar.Value = 0;
                    stepLabel.Text = Program.T("更新できませんでした", "The update failed");
                    list.Items.Add(ex.Message); list.TopIndex = list.Items.Count - 1;
                    launch.Visible = true; close.Visible = true;
                });
            }
        }
    }
}
