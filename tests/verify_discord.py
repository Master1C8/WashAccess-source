"""Compare one compressed Discord MP4 with the matching full-size lesson."""
import argparse
import json
from pathlib import Path
import subprocess as sp

def probe(path):
    return json.loads(sp.check_output(['ffprobe', '-v', 'error', '-show_streams',
                                       '-show_chapters', '-show_format', '-of', 'json', path]))

def stream(info, kind):
    entry, = (s for s in info['streams'] if s['codec_type'] == kind)
    return entry

def chapters(info):
    return [(c['tags']['title'], round(float(c['start_time'])*1000),
             round(float(c['end_time'])*1000)) for c in info['chapters']]

def captions(path):
    return sp.check_output(['ffmpeg', '-nostdin', '-v', 'error', '-xerror', '-i', path,
                            '-map', '0:s:0', '-f', 'srt', '-'])

def require(ok, message):
    if not ok:
        raise ValueError(message)

def verify(source, delivery):
    size = delivery.stat().st_size
    require(0 < size < 100_000_000, 'Outside the decimal 100 MB limit')
    src, dst = probe(source), probe(delivery)
    require(src['format']['tags']['title'] == dst['format']['tags']['title'], 'Different titles')
    video = stream(dst, 'video')
    original = stream(src, 'video')
    require(video['codec_name'] == 'h264' and video['pix_fmt'] == 'yuv420p', 'Unexpected video codec')
    require(video['width'] * 9 == video['height'] * 16 and video['height'] >= 900, 'Wrong dimensions')
    require(video['avg_frame_rate'] == original['avg_frame_rate'] == '24/1' and
            video['nb_frames'] == original['nb_frames'], 'Frame count or rate changed')
    audio = stream(dst, 'audio')
    require(audio['codec_name'] == 'aac' and audio['channels'] == 2 and audio['sample_rate'] == '48000'
            and audio['disposition']['default'] == 1, 'Expected default stereo audio')
    for kind in ('audio', 'video'):
        a, b = stream(src, kind), stream(dst, kind)
        for field in ('start_time', 'duration'):
            require(abs(float(a[field])-float(b[field])) < .04, f'{kind} {field} changed')
    require(chapters(dst) and chapters(src) == chapters(dst), 'Navigation changed')
    require(stream(dst, 'subtitle')['tags']['language'] == audio['tags']['language'] == 'eng', 'Language')
    subs = captions(source)
    require(subs and subs == captions(delivery), 'Caption text or timing changed')
    sp.run(['ffmpeg', '-nostdin', '-v', 'error', '-xerror', '-threads', '4', '-i', delivery,
            '-map', '0:v:0', '-map', '0:a:0', '-f', 'null', '-'], check=True)
    print(delivery, size, 'bytes,', video['height'], 'p,', video['nb_frames'],
          'frames,', len(dst['chapters']), 'chapters, matching subtitles. Full decode passed.')

if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('source', type=Path)
    parser.add_argument('delivery', type=Path)
    args = parser.parse_args()
    verify(args.source, args.delivery)
