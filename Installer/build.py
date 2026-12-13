"""Build the Windows installers with NSIS.

    python Installer/build.py --nsis <path-to-makensis.exe> [--version 1.0.2]

Expects the Unity player builds in Build/win64 and Build/win32
(see Assets/Editor/BuildScript.cs). Output: Build/installers/
"""
import argparse, os, shutil, subprocess, sys, tempfile

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--nsis', default='makensis')
    ap.add_argument('--version', default='1.0.2')
    a = ap.parse_args()

    out_dir = os.path.join(ROOT, 'Build', 'installers')
    os.makedirs(out_dir, exist_ok=True)
    for arch in ('64', '32'):
        orig = os.path.join(ROOT, 'Build', 'win' + arch)
        if not os.path.isdir(orig):
            sys.exit('missing player build: ' + orig)
        # NSIS cannot open paths longer than MAX_PATH, so stage the build in a short temp folder
        tmp = tempfile.mkdtemp(prefix='ag')
        src = os.path.join(tmp, 's')
        shutil.copytree(orig, src)
        gen = os.path.join(tmp, 'g')
        os.makedirs(gen)
        lines = []
        for name in sorted(os.listdir(src)):
            if os.path.isdir(os.path.join(src, name)):
                lines.append('RMDir /r "$INSTDIR\\%s"' % name)
            else:
                lines.append('Delete "$INSTDIR\\%s"' % name)
        with open(os.path.join(gen, 'uninst_items.nsh'), 'w', encoding='utf-8-sig') as f:
            f.write('\n'.join(lines) + '\n')
        out = os.path.join(out_dir, 'Athletic_Game-v%s-installer-%sbit.exe' % (a.version, arch))
        cmd = [a.nsis, '/V2', '/DARCH=' + arch, '/DVERSION=' + a.version, '/DSRC=' + src,
               '/DGEN=' + gen, '/DOUTFILE=' + out, os.path.join(ROOT, 'Installer', 'athletic-game.nsi')]
        print(' '.join(cmd))
        try:
            subprocess.check_call(cmd)
        finally:
            shutil.rmtree(tmp, ignore_errors=True)
        print('->', out, os.path.getsize(out))


if __name__ == '__main__':
    main()
