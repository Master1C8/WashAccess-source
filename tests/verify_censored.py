"""Check the delivered masks on every scheduled frame and the complete AAC payload."""
from pathlib import Path
import argparse
import subprocess as sp
import sys

import numpy as np
from verify_discord import probe, require, stream

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from censor_ryan import FOLDER, TAKES, boxes, digest, track


def audio(path):
    return sp.check_output(["ffmpeg", "-nostdin", "-v", "error", "-xerror", "-i", path,
                            "-map", "0:a:0", "-c", "copy", "-f", "hash", "-hash", "sha256", "-"])


def boundaries(mode, output):
    """The uniform brightness tile makes a remaining dark mask easy to detect."""
    width = TAKES[mode][1]
    regions = track(mode)
    sides = [(n+delta, rect) for n, rect in regions.items() for delta in (-1, 1)
             if n+delta not in regions]
    for n, rect in sides:
        x, y, w, h = list(boxes(rect, width))[-1]
        graph = f"extractplanes=y,crop={w-8}:{h-8}:{x+4}:{y+4}"
        data = sp.check_output(["ffmpeg", "-nostdin", "-v", "error", "-xerror", "-threads", "3",
                                "-ss", f"{(n-.1)/24:.6f}", "-i", output, "-frames:v", "1",
                                "-vf", graph, "-pix_fmt", "gray", "-f", "rawvideo", "-"])
        require(len(data) == (w-8)*(h-8), f"Missing boundary frame {n}")
        luma = np.frombuffer(data, dtype=np.uint8).mean()
        require(abs(luma-46) > 6, f"Possible lingering block at frame {n}, luma {luma}")
    print(mode, len(sides), "clear interval boundaries")


def verify(mode, output):
    name, width, count, _, _, expected = TAKES[mode]
    source = FOLDER / "Discord" / name
    require(digest(source) == expected, "Unexpected Discord input")
    require(audio(source) == audio(output), "Different AAC payload")
    video = stream(probe(output), "video")
    require(video["width"] == width and int(video["nb_frames"]) == count, "Wrong video")
    regions = track(mode)
    bounds = []
    for n in regions:
        if not bounds or n > bounds[-1][1]+1:
            bounds.append([n, n])
        bounds[-1][1] = n
    selector = "+".join(f"between(n,{a},{b})" for a, b in bounds)
    # Keep luma in TV range. Ignore the outside few pixels of each block
    # where the H.264 transform and in-loop deblocking can mix nearby detail.
    graph = f"select='{selector}',extractplanes=y,scale=iw/2:ih/2:flags=area"
    cmd = ["ffmpeg", "-nostdin", "-v", "error", "-xerror", "-threads", "4", "-i", output,
           "-vf", graph, "-fps_mode", "passthrough", "-pix_fmt", "gray", "-f", "rawvideo", "-"]
    shape = (width*9//32, width//2)
    worst = (0, 0, 0)
    with sp.Popen(cmd, stdout=sp.PIPE) as proc:
        for n, rect in regions.items():
            frame = np.frombuffer(proc.stdout.read(shape[0]*shape[1]), dtype=np.uint8).reshape(shape)
            for i, (x, y, w, h) in enumerate(boxes(rect, width)):
                require(w*h < width*width*0.009, "Mask is too large for one view")
                inside = frame[(y+5)//2:(y+h-4)//2, (x+5)//2:(x+w-4)//2]
                require(inside.size > 0, f"Empty mask at {n}")
                error = float(np.abs(inside.astype(np.int16)-46).mean())
                worst = max(worst, (error, n, i+1))
        require(not proc.stdout.read(1), "Unexpected extra frames")
        require(proc.wait() == 0, "Decode failed")
    print(mode, len(regions)*6, "mask interiors. Worst mean luma error, frame, view", worst)
    require(worst[0] < 6, "Check the mask geometry or timing")
    boundaries(mode, output)
    print(digest(output), "AAC matches", audio(output).decode().strip())


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mode", choices=TAKES)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    verify(args.mode, args.output)
