"""Generate the commentary wav files with a locally running VOICEVOX engine (ずんだもん).

    python Tools/make_voice.py [--host http://127.0.0.1:50021] [--speaker 3]

Reads Assets/Resources/Voice/lines.json and writes Assets/Resources/Voice/<key>.wav.
Credit required by the VOICEVOX terms: "VOICEVOX:ずんだもん".
"""
import argparse, json, os, urllib.parse, urllib.request

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
VOICE = os.path.join(ROOT, 'Assets', 'Resources', 'Voice')


def post(url, data=None, ctype='application/json'):
    req = urllib.request.Request(url, data=data, method='POST', headers={'Content-Type': ctype})
    with urllib.request.urlopen(req, timeout=60) as r:
        return r.read()


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--host', default='http://127.0.0.1:50021')
    ap.add_argument('--speaker', type=int, default=3)   # 3 = ずんだもん (ノーマル)。lines.json の "speaker" で行ごとに上書き (76 = なみだめ)
    ap.add_argument('--force', action='store_true')   # 既にある wav も作り直す (通常は足りないものだけ生成)
    a = ap.parse_args()
    lines = json.load(open(os.path.join(VOICE, 'lines.json'), encoding='utf-8'))['lines']
    for l in lines:
        if not a.force and os.path.exists(os.path.join(VOICE, l['key'] + '.wav')):
            continue
        sp = l.get('speaker', a.speaker)
        q = post('%s/audio_query?speaker=%d&text=%s' % (a.host, sp, urllib.parse.quote(l['text'])))
        qd = json.loads(q)
        qd['outputSamplingRate'] = 24000
        qd['outputStereo'] = False
        wav = post('%s/synthesis?speaker=%d' % (a.host, sp), json.dumps(qd).encode('utf-8'))
        with open(os.path.join(VOICE, l['key'] + '.wav'), 'wb') as f:
            f.write(wav)
        print(l['key'], len(wav))


if __name__ == '__main__':
    main()
