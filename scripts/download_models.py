"""Download fixed model weights and verify their published SHA-256 values."""
import argparse
import hashlib
import json
from pathlib import Path
import time
import urllib.request


def checksum(path):
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        while data := stream.read(1024 * 1024):
            digest.update(data)
    return digest.hexdigest()


def download(spec, root):
    target = (root / spec["filename"]).resolve()
    if not target.is_relative_to(root):
        raise ValueError("The model filename leaves the installation directory.")
    target.parent.mkdir(parents=True, exist_ok=True)
    if target.is_file() and checksum(target) == spec["sha256"]:
        print(f"{target.name}: verified existing file", flush=True)
        return
    partial = target.with_suffix(target.suffix + ".part")
    for attempt in range(8):
        offset = partial.stat().st_size if partial.exists() else 0
        request = urllib.request.Request(spec["download_url"])
        if offset:
            request.add_header("Range", f"bytes={offset}-")
        try:
            with urllib.request.urlopen(request, timeout=90) as response:
                mode = "ab" if offset and response.status == 206 else "wb"
                if mode == "ab" and not response.headers.get("Content-Range", "").startswith(f"bytes {offset}-"):
                    raise ValueError("Unexpected partial download range.")
                with partial.open(mode) as stream:
                    while data := response.read(128 * 1024):
                        stream.write(data)
            break
        except (OSError, EOFError):
            if attempt == 7:
                raise
            print(f"{target.name}: connection interrupted, retrying", flush=True)
            time.sleep(min(15, attempt * 2 + 2))
    if checksum(partial) != spec["sha256"]:
        partial.unlink()
        raise ValueError(f"{target.name}: SHA-256 verification failed; run the installer again.")
    partial.replace(target)
    print(f"{target.name}: downloaded and verified", flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("manifest", type=Path)
    parser.add_argument("directory", type=Path)
    args = parser.parse_args()
    root = args.directory.resolve()
    for spec in json.loads(args.manifest.read_text(encoding="utf-8-sig")).values():
        download(spec, root)
