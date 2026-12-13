# Athletic Game installer helper (run by the NSIS installer, Windows PowerShell 5.1+).
#   0. reads the guide file update.json (download source, minimum installer version); falls back to built-in defaults
#   0b. if this installer is older than "installer_min": downloads the newest installer and asks NSIS to run it (exit 6)
#   1. finds the latest GitHub release that has an app package for this architecture
#   2. downloads it and verifies the SHA-256 published by GitHub
#   3. extracts it and copies ONLY missing/different files into the install folder
#      (files that are not part of the app - e.g. save data - are never touched)
#   4. removes files that an older version installed but the new version no longer ships
# Output is ASCII only (it is shown in the installer log).  Exit codes:
#   0 ok / 2 network error / 3 no release found / 4 verification failed / 5 could not write files
#   6 a newer installer was downloaded (its path is in <Work>\selfupdate.txt)
param(
    [Parameter(Mandatory)][string]$Arch,        # 64 or 32
    [Parameter(Mandatory)][string]$InstDir,
    [Parameter(Mandatory)][string]$Work,
    [int]$Compare = 0,                          # 1 = an installation already exists: compare before copying
    [string]$InstallerVersion = '0.0',
    [int]$NoSelfUpdate = 0,                     # 1 = never replace this installer by a newer one
    [string]$LocalZip = '',                     # testing only: use this zip instead of downloading
    [string]$ManifestUrl = 'https://raw.githubusercontent.com/potetiyummy/athletic-game/main/update.json'
)
$DefaultRepo = 'potetiyummy/athletic-game'
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
try { [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12 } catch { }
New-Item -ItemType Directory -Force -Path $Work | Out-Null
function Get-Sha256([string]$path) {   # plain .NET: the Get-FileHash cmdlet is unavailable in some hosts
    $sha = [Security.Cryptography.SHA256]::Create()
    $fs = [IO.File]::OpenRead($path)
    try { return ([BitConverter]::ToString($sha.ComputeHash($fs)) -replace '-', '').ToLowerInvariant() } finally { $fs.Close(); $sha.Dispose() }
}
function Find-Asset($rels, [string]$repo, [string]$pattern) {   # newest release that has a matching asset
    $best = $null; $asset = $null; $bestV = [version]'0.0'
    foreach ($r in $rels) {
        if ($r.draft) { continue }
        $v = $null
        if (-not [version]::TryParse($r.tag_name.TrimStart('v', 'V'), [ref]$v)) { continue }
        $a = $r.assets | Where-Object { $_.name -like $pattern -and $_.browser_download_url.StartsWith("https://github.com/$repo/releases/download/") } | Select-Object -First 1
        if ($a -and $v -gt $bestV) { $best = $r; $asset = $a; $bestV = $v }
    }
    if ($best) { return @{ Release = $best; Asset = $asset } }
    return $null
}
function Save-Verified($asset, [string]$dest) {   # download + SHA-256 check; exits on failure
    try {
        $req = [Net.HttpWebRequest]::Create($asset.browser_download_url)
        $req.UserAgent = 'AthleticGame-Installer'; $req.AllowAutoRedirect = $true; $req.Timeout = 30000; $req.ReadWriteTimeout = 30000
        $resp = $req.GetResponse(); $total = $resp.ContentLength
        $in = $resp.GetResponseStream(); $out = [IO.File]::Create($dest)
        $buf = New-Object byte[] 262144; $done = 0; $last = -10
        while (($n = $in.Read($buf, 0, $buf.Length)) -gt 0) {
            $out.Write($buf, 0, $n); $done += $n
            if ($total -gt 0) {
                $p = [int](100 * $done / $total)
                if ($p -ge $last + 10) { $last = $p; Write-Output "Downloading... $p%" }
            }
        }
        $out.Close(); $in.Close(); $resp.Close()
    } catch { Write-Output ('ERROR: download failed: ' + $_.Exception.Message); exit 2 }
    if (-not $asset.digest -or -not $asset.digest.StartsWith('sha256:')) { Write-Output 'ERROR: no SHA-256 published'; exit 4 }
    if ((Get-Sha256 $dest) -ne $asset.digest.Substring(7).ToLowerInvariant()) { Remove-Item -LiteralPath $dest -Force; Write-Output 'ERROR: SHA-256 mismatch'; exit 4 }
    Write-Output 'Download verified (SHA-256).'
}

if ($LocalZip) {
    $zip = Join-Path $Work 'app.zip'; Copy-Item -LiteralPath $LocalZip -Destination $zip -Force
    Set-Content -LiteralPath (Join-Path $Work 'version.txt') -Value 'local-test' -Encoding ASCII
} else {
    # ---- 0. guide file --------------------------------------------------------------------------------
    $Repo = $DefaultRepo; $instMin = $null
    try {
        $m = Invoke-RestMethod -Uri $ManifestUrl -Headers @{ 'User-Agent' = 'AthleticGame-Installer' } -TimeoutSec 10
        if ($m.source -match '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$') { $Repo = $m.source }
        $v = $null
        if ($m.installer_min -and [version]::TryParse([string]$m.installer_min, [ref]$v)) { $instMin = $v }
    } catch { Write-Output 'Guide file not available; using the built-in download source.' }
    Write-Output "Download source: $Repo"

    Write-Output 'Checking the latest version...'
    try {
        $rels = Invoke-RestMethod -Uri "https://api.github.com/repos/$Repo/releases?per_page=30" -Headers @{ 'User-Agent' = 'AthleticGame-Installer'; 'Accept' = 'application/vnd.github+json' } -TimeoutSec 20
    } catch { Write-Output ('ERROR: cannot reach GitHub: ' + $_.Exception.Message); exit 2 }

    # ---- 0b. this installer is too old -> fetch the newest installer ------------------------------------
    $mine = [version]'0.0'; [void][version]::TryParse($InstallerVersion, [ref]$mine)
    if (-not $NoSelfUpdate -and $instMin -and $mine -lt $instMin) {
        Write-Output "This installer ($InstallerVersion) is older than the required $instMin; downloading the newest installer..."
        $f = Find-Asset $rels $Repo "*-installer-${Arch}bit.exe"
        if (-not $f) { Write-Output 'ERROR: no newer installer was found'; exit 3 }
        $exe = Join-Path $Work 'newer-installer.exe'
        Save-Verified $f.Asset $exe
        Set-Content -LiteralPath (Join-Path $Work 'selfupdate.txt') -Value $exe -Encoding ASCII
        exit 6
    }

    # ---- 1. latest app package ----------------------------------------------------------------------------
    $f = Find-Asset $rels $Repo "*-app-${Arch}bit.zip"
    if (-not $f) { Write-Output 'ERROR: no release with an app package was found'; exit 3 }
    $version = $f.Release.tag_name.TrimStart('v', 'V')
    Write-Output "Latest version: $version"
    Set-Content -LiteralPath (Join-Path $Work 'version.txt') -Value $version -Encoding ASCII

    # ---- 2. download + verify -----------------------------------------------------------------------------
    $zip = Join-Path $Work 'app.zip'
    Save-Verified $f.Asset $zip
}

# ---- 3. extract + sync --------------------------------------------------------------------------
$x = Join-Path $Work 'x'
if (Test-Path -LiteralPath $x) { Remove-Item -LiteralPath $x -Recurse -Force }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory($zip, $x)
Remove-Item -LiteralPath $zip -Force

$srcRoot = (Get-Item -LiteralPath $x).FullName.TrimEnd('\')
$newFiles = New-Object System.Collections.Generic.List[string]
$newDirs = New-Object System.Collections.Generic.HashSet[string]
$updated = 0; $kept = 0
try {
    New-Item -ItemType Directory -Force -Path $InstDir | Out-Null
    foreach ($f in Get-ChildItem -LiteralPath $x -Recurse -File) {
        $rel = $f.FullName.Substring($srcRoot.Length).TrimStart('\')
        $newFiles.Add($rel)
        $d = Split-Path $rel -Parent
        while ($d) { [void]$newDirs.Add($d); $d = Split-Path $d -Parent }
        $dst = Join-Path $InstDir $rel
        $same = $false
        if ($Compare -eq 1 -and (Test-Path -LiteralPath $dst -PathType Leaf)) {
            $cur = Get-Item -LiteralPath $dst
            if ($cur.Length -eq $f.Length) {
                $same = ((Get-Sha256 $dst) -eq (Get-Sha256 $f.FullName))
            }
        }
        if ($same) { $kept++; continue }
        New-Item -ItemType Directory -Force -Path (Split-Path $dst -Parent) | Out-Null
        Copy-Item -LiteralPath $f.FullName -Destination $dst -Force
        $updated++
        Write-Output "Updated: $rel"
    }
} catch { Write-Output ('ERROR: could not write files: ' + $_.Exception.Message); exit 5 }
Write-Output "Files replaced: $updated, unchanged: $kept"

# ---- 4. manifest + cleanup of files dropped by the new version -----------------------------------
$manifest = Join-Path $InstDir '.athletic_manifest.txt'
if (Test-Path -LiteralPath $manifest) {
    $keep = New-Object System.Collections.Generic.HashSet[string] ([StringComparer]::OrdinalIgnoreCase)
    foreach ($n in $newFiles) { [void]$keep.Add($n) }
    foreach ($line in Get-Content -LiteralPath $manifest) {
        if ($line.StartsWith('F ')) {
            $rel = $line.Substring(2)
            if (-not $keep.Contains($rel)) {
                $old = Join-Path $InstDir $rel
                if (Test-Path -LiteralPath $old -PathType Leaf) { Remove-Item -LiteralPath $old -Force -ErrorAction SilentlyContinue; Write-Output "Removed: $rel" }
            }
        }
    }
}
$lines = New-Object System.Collections.Generic.List[string]
foreach ($n in ($newFiles | Sort-Object)) { $lines.Add('F ' + $n) }
foreach ($d in ($newDirs | Sort-Object { $_.Length } -Descending)) { $lines.Add('D ' + $d) }   # deepest first
Set-Content -LiteralPath $manifest -Value $lines -Encoding ASCII
Remove-Item -LiteralPath $x -Recurse -Force -ErrorAction SilentlyContinue
Write-Output 'Done.'
exit 0
