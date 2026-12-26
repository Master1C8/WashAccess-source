"""Prepare targeted six-view edits for the two recorded English Ryan lessons."""
from pathlib import Path
import argparse
import hashlib
import math
import os
import subprocess as sp
import tempfile

ROOT = Path(__file__).resolve().parent
FOLDER = ROOT / "Видео/Первая смена с Райаном"
TAKES = {
    "assisted": ("01 — Assisted — F1 to F4.mp4", 1920, 16644, 944,
                 "5fecc5897c941cae52fa7d212e054691a6badfbb112c03e9fdea93f5946de164",
                 "f68aa2eaba7eb799d2c5f103e8c86d477bfa440b78db8d52b88c9785245cc495"),
    "manual": ("02 — Manual — F2 and F3.mp4", 1600, 28613, 495,
               "3d0316bb34b12241d7786f926d4aa872e1ec1ff95ca54db6fa3d490a23020c4a",
               "8bba80b2c2d4d55eabe7c42878a21fc2f0a0ab9a1d2878278251d71558fe2b6a")
}


def digest(path):
    h = hashlib.sha256()
    with path.open("rb") as f:
        for block in iter(lambda: f.read(1048576), b""):
            h.update(block)
    return h.hexdigest()


def track(mode):
    """Interpolate in capture frames, before scaling into the six panels."""
    data = ROOT / "tests" / f"ryan_{mode}_masks.txt"
    result = {}
    for row in data.read_text().splitlines():
        if row.startswith("#") or not row.strip():
            continue
        fields = row.split()
        first, last, w, h = map(int, fields[:4])
        points = [tuple(map(int, p.replace(":", ",").split(","))) for p in fields[4:]]
        if not (0 <= first < last < TAKES[mode][2] and
                first == points[0][0] and last == points[-1][0] and first > max(result, default=-1)):
            raise ValueError(row)
        for (a, x, y), (b, u, v) in zip(points, points[1:]):
            if a >= b:
                raise ValueError(row)
            for n in range(a, b+1):
                cx = x + (u-x)*(n-a)/(b-a)
                cy = y + (v-y)*(n-a)/(b-a)
                result[n] = (max(0, cx-w), max(0, cy-h), min(320, cx+w), min(180, cy+h))
    return result


def boxes(region, width):
    left, top, right, bottom = region
    scale = width / 2560
    for i in range(6):
        x, y = 20 + 632*(i % 3), 134 + 412*(i // 3)
        l = math.floor((x+616*left/320)*scale)
        t = math.floor((y+346*top/180)*scale)
        r = math.ceil((x+616*right/320)*scale)
        b = math.ceil((y+346*bottom/180)*scale)
        if not (0 < l < r < 1910*scale and 0 < t < b < 902*scale):
            raise ValueError(region)
        yield l, t, r-l, b-t


def filters(mode, commands):
    width = TAKES[mode][1]
    frames = track(mode)
    intervals = []
    previous = {}
    with commands.open("w") as f:
        for n, region in frames.items():
            if not intervals or n > intervals[-1][1]+1:
                intervals.append([n, n])
            intervals[-1][1] = n
            updates = []
            for i, box in enumerate(boxes(region, width)):
                for key, val in zip("xywh", box):
                    name = f"drawbox@tile{i} {key}"
                    if previous.get(name) != val:
                        updates.append(f"{name} {val}")
                        previous[name] = val
            # Schedule between adjacent PTS values, avoiding timestamp rounding at 24 fps.
            if updates:
                print(f"{(n-0.5)/24:.6f}", ",".join(updates)+";", file=f)
    enable = "+".join(f"between(n,{a},{b})" for a, b in intervals)
    graph = [f"scale={width}:-2:flags=lanczos,setsar=1,format=yuv420p",
             f"sendcmd=f={commands.name}"]
    graph.extend(f"drawbox@tile{i}=x=0:y=0:w=2:h=2:color=0x182536:t=fill:enable='{enable}'"
                 for i in range(6))
    print(mode, len(frames), "masked frames", intervals, flush=True)
    return ",".join(graph)


def render(mode):
    name, _, _, bitrate, master_hash, discord_hash = TAKES[mode]
    master = FOLDER / name
    discord = FOLDER / "Discord" / name
    target = discord.parent / "Censored" / (discord.stem + " — Censored.mp4")
    if target.exists() or target.is_symlink():
        raise FileExistsError(target)
    if digest(master) != master_hash or digest(discord) != discord_hash:
        raise ValueError("The masks and copied tracks require the reviewed recordings.")
    runs = ROOT / ".wash-runs"
    runs.mkdir(exist_ok=True)
    work = Path(tempfile.mkdtemp(prefix="censor-"+mode+"-", dir=runs))
    print(work, flush=True)
    output = work / "result.mp4"
    graph = filters(mode, work / "movement.txt")
    sp.run(["ffmpeg", "-nostdin", "-v", "error", "-xerror", "-n", "-threads", "3",
            "-i", master, "-i", discord, "-map", "0:v:0", "-map", "1:a:0", "-map", "1:s:0",
            "-map_chapters", "1", "-map_metadata", "1", "-vf", graph,
            "-metadata", "comment=WashAccess | Censored edition",
            "-c:v", "libx264", "-preset", "veryfast", "-threads:v", "5",
            "-b:v", f"{bitrate}k", "-pix_fmt", "yuv420p", "-g", "192",
            "-c:a", "copy", "-c:s", "copy", "-disposition:s:0", "0",
            "-movie_timescale", "1000", "-movflags", "+faststart",
            "-progress", "progress.log", output], cwd=work, check=True)
    sp.run(["python3", "-B", ROOT / "tests/verify_discord.py", discord, output], check=True)
    target.parent.mkdir(exist_ok=True)
    os.link(output, target)
    print(target, digest(target), flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mode", choices=TAKES)
    render(parser.parse_args().mode)
