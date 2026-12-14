"""Build the release assets.

    python Installer/build.py --nsis <path-to-makensis.exe> --version 1.0.3

Expects the Unity player builds in Build/win64 and Build/win32 (see Assets/Editor/BuildScript.cs).
Output (Build/installers/ by default):
  Athletic_Game-v<ver>-app-<64|32>bit.zip        the game itself (what the installer downloads)
  Athletic_Game-v<ver>-installer-<64|32>bit.exe  small installer; downloads the LATEST app zip from GitHub Releases
"""
import argparse, glob, os, shutil, subprocess, sys, zipfile

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))


def make_zip(src, out):
    with zipfile.ZipFile(out, 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for dp, dn, fn in os.walk(src):
            dn.sort()
            for n in sorted(fn):
                full = os.path.join(dp, n)
                z.write(full, os.path.relpath(full, src).replace('\\', '/'))


def build_updater():
    """Compile Updater/AthleticUpdater.cs with the C# compiler that ships with Windows (.NET Framework 4.x)."""
    csc = None
    for w in (os.environ.get('WINDIR', r'C:\Windows'),):
        for fw in ('Framework64', 'Framework'):
            for p in glob.glob(os.path.join(w, 'Microsoft.NET', fw, 'v4*', 'csc.exe')):
                csc = p
            if csc:
                break
    if not csc:
        sys.exit('csc.exe (.NET Framework 4) not found')
    out = os.path.join(ROOT, 'Build', 'AthleticUpdater.exe')
    refs = ['System.dll', 'System.Core.dll', 'System.Drawing.dll', 'System.Windows.Forms.dll', 'System.IO.Compression.dll',
            'System.IO.Compression.FileSystem.dll', 'System.Web.Extensions.dll']
    subprocess.check_call([csc, '/nologo', '/target:winexe', '/platform:anycpu', '/optimize+', '/out:' + out] +
                          ['/r:' + r for r in refs] + [os.path.join(ROOT, 'Updater', 'AthleticUpdater.cs')])
    print('->', out, os.path.getsize(out))
    return out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--nsis', default='makensis')
    ap.add_argument('--version', required=True)
    ap.add_argument('--out', default=None, help='output folder (default Build/installers)')
    ap.add_argument('--arch', default='64,32')
    a = ap.parse_args()

    out_dir = a.out or os.path.join(ROOT, 'Build', 'installers')
    os.makedirs(out_dir, exist_ok=True)
    updater = build_updater()
    for arch in a.arch.split(','):
        src = os.path.join(ROOT, 'Build', 'win' + arch)
        if not os.path.isdir(src):
            sys.exit('missing player build: ' + src)
        shutil.copy(updater, os.path.join(src, 'AthleticUpdater.exe'))   # the in-game "Update" button runs this
        zp = os.path.join(out_dir, 'Athletic_Game-v%s-app-%sbit.zip' % (a.version, arch))
        make_zip(src, zp)
        print('->', zp, os.path.getsize(zp))
        out = os.path.join(out_dir, 'Athletic_Game-v%s-installer-%sbit.exe' % (a.version, arch))
        cmd = [a.nsis, '/V2', '/DARCH=' + arch, '/DVERSION=' + a.version, '/DOUTFILE=' + out,
               os.path.join(ROOT, 'Installer', 'athletic-game.nsi')]
        subprocess.check_call(cmd)
        print('->', out, os.path.getsize(out))


if __name__ == '__main__':
    main()
