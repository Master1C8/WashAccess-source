"""Prepare local assets. Run with uv run --no-project --python 3.12 prepare-voices.py."""
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
import hashlib
import subprocess
import tarfile
import urllib.request

root = Path(__file__).resolve().parent
assets = root / ".voices"
for target, package in ((".sherpa1", "sherpa-onnx==1.12.39"), (".espeak", "espeakng-loader==0.2.4")):
    subprocess.run(["uv", "pip", "install", "--target", str(root / target),
                    "--python", "3.12", package], check=True)

def download(url, path, digest):
    path.parent.mkdir(exist_ok=True, parents=True)
    if not path.is_file():
        tmp = path.with_suffix(path.suffix + ".part")
        urllib.request.urlretrieve(url, tmp)
        tmp.replace(path)
    if hashlib.file_digest(path.open("rb"), "sha256").hexdigest() != digest:
        raise ValueError(f"Unexpected download: {path}")

def piper(item):
    name, digest = item
    filename = f"vits-piper-ru_RU-{name}-medium.tar.bz2"
    archive = assets / filename
    download("https://github.com/k2-fsa/sherpa-onnx/releases/download/tts-models/" + filename, archive, digest)
    with tarfile.open(archive) as tar:
        for member in tar:
            if member.isfile() and (member.name.endswith((".onnx", "tokens.txt", "MODEL_CARD"))
                                    or name == "denis" and "espeak-ng-data/" in member.name):
                tar.extract(member, assets, filter="data")

with ThreadPoolExecutor(3) as pool:
    list(pool.map(piper, {
        "denis":"efa4c18e0b5e32b81d1b6df36b9d312831e5d545200e27848ef926a4cd930300",
        "dmitri":"c86d0803737de13d441923ff3b3f309482fab8d7af3ec85949942809eb9a3660",
        "ruslan":"0690b1cad01f86e8db9ba988af24898bdc1af774e23cb2e46b9c730269b6fd83",
    }.items()))
for name, digest in {
    "vocab.json":"be08518915cb99084a7b799253c28bd6aec26e2b32187191498d31de6ed1c68d",
    "onnx/model_quantized.onnx":"723627389b53c8abcc73c20a37a4c9824a4883379dc1bfc06b3a2611b87e4ea9",
    "onnxruntime_c_api.h":"9ed0d7054a4e74249467365b25b415d36f51a44a6349e2a994a1812e4723d1e2",
    "onnxruntime_ep_c_api.h":"e94ac3490697bdb107844fa9d403952ee7136134132a057eae5c1207b57ce352",
}.items():
    base = ("https://raw.githubusercontent.com/microsoft/onnxruntime/v1.24.4/include/onnxruntime/core/session/"
            if name.endswith(".h") else "https://huggingface.co/bernettorlando/mms-tts-tgl-ONNX-q8/resolve/main/")
    download(base+name, assets / "fil" / Path(name).name, digest)
