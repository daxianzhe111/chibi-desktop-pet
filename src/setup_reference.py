"""Install optional IP-Adapter weights from their publisher, with SHA-256 verification."""
import hashlib
import json
from pathlib import Path
import urllib.request

FILES = {
    "ip-adapter-plus_sd15.safetensors": (
        "models/ip-adapter-plus_sd15.safetensors",
        "a1c250be40455cc61a43da1201ec3f1edaea71214865fb47f57927e06cbe4996"),
    "image_encoder/model.safetensors": (
        "models/image_encoder/model.safetensors",
        "6ca9667da1ca9e0b0f75e46bb030f7e011f44f86cbfb8d5a36590fcd7507b030"),
}
ENCODER = {
    "architectures": ["CLIPVisionModelWithProjection"], "attention_dropout": 0.0,
    "hidden_act": "gelu", "hidden_size": 1280, "image_size": 224,
    "initializer_factor": 1.0, "initializer_range": 0.02, "intermediate_size": 5120,
    "layer_norm_eps": 1e-5, "model_type": "clip_vision_model",
    "num_attention_heads": 16, "num_channels": 3, "num_hidden_layers": 32,
    "patch_size": 14, "projection_dim": 1024, "torch_dtype": "float16",
}


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def install(root):
    for name, (source, expected) in FILES.items():
        target = root / name
        target.parent.mkdir(parents=True, exist_ok=True)
        if target.exists() and digest(target) == expected:
            print(name + ": verified", flush=True)
            continue
        partial = target.with_suffix(".part")
        offset = partial.stat().st_size if partial.exists() else 0
        request = urllib.request.Request(
            "https://huggingface.co/h94/IP-Adapter/resolve/main/" + source,
            headers={"Range": "bytes=%d-" % offset} if offset else {})
        with urllib.request.urlopen(request, timeout=60) as response:
            append = offset and response.status == 206
            if append and not response.headers.get("Content-Range", "").startswith("bytes %d-" % offset):
                raise ValueError("Unexpected partial download range")
            total = int(response.headers.get("Content-Length", 0)) + (offset if append else 0)
            done = offset if append else 0
            report = -1
            with partial.open("ab" if append else "wb") as stream:
                while chunk := response.read(1024 * 1024):
                    stream.write(chunk)
                    done += len(chunk)
                    percent = done * 100 // max(1, total)
                    if percent != report:
                        print(name + ": %d%%" % percent, flush=True)
                        report = percent
        if digest(partial) != expected:
            partial.unlink()
            raise ValueError("SHA-256 mismatch: " + name)
        partial.replace(target)
    (root / "image_encoder" / "config.json").write_text(json.dumps(ENCODER), encoding="utf-8")
    print("Reference image support installed. All weights verified.", flush=True)


if __name__ == "__main__":
    try:
        install(Path(__file__).resolve().parent / "models" / "reference")
    except Exception as error:
        print("Install failed: " + str(error), flush=True)
        print("Run this installer again to resume the download.", flush=True)
    input("Press Enter to close...")
