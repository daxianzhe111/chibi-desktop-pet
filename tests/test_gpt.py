"""No network or paid calls: verify request contract and paid-result recovery."""
import base64
import importlib.util
import io
import json
import os
from pathlib import Path
import sys
import tempfile
import urllib.error

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "src"))
import pet_gpt

image = Image.new("RGBA", (160, 240))
ImageDraw.Draw(image).ellipse((25, 20, 135, 220), fill=(80, 120, 200, 255))
png = io.BytesIO()
image.save(png, format="PNG")
response_body = json.dumps({"data": [{"b64_json": base64.b64encode(png.getvalue()).decode()}]}).encode()
calls = []
failure = None


class Opener:
    def open(self, request, timeout):
        calls.append(request)
        assert request.full_url == pet_gpt.ENDPOINT
        assert request.get_header("Authorization") == "Bearer unit-test-secret"
        assert timeout == 600
        if failure:
            raise failure
        return io.BytesIO(response_body)


pet_gpt.urllib.request.build_opener = lambda *args: Opener()


def generate(model="gpt-image-2.5-sunburst"):
    os.environ["PET_OPENAI_API_KEY"] = "unit-test-secret"
    return pet_gpt.render_gpt(image, lambda _: None, model, "medium", "half", "保留蓝色服装")


result = generate()
assert result.size == image.size and result.mode == "RGBA"
assert "PET_OPENAI_API_KEY" not in os.environ
body = calls[-1].data
for value in (b'name="image"', b'name="n"\r\n\r\n1', b'name="background"\r\n\r\ntransparent',
              "保留蓝色服装".encode(), b'filename="reference.png"'):
    assert value in body
assert b'input_fidelity' not in body
generate("gpt-image-1.5")
assert b'name="input_fidelity"\r\n\r\nhigh' in calls[-1].data
for status in (400, 401, 403, 429, 500, 302):
    failure = urllib.error.HTTPError(pet_gpt.ENDPOINT, status, "unit-test-secret", {}, io.BytesIO(b"unit-test-secret"))
    before = len(calls)
    try:
        generate()
        raise AssertionError("HTTP error was ignored")
    except RuntimeError as error:
        assert "unit-test-secret" not in str(error)
        assert str(status) in str(error)
    assert len(calls) == before + 1, "Paid request was retried"
failure = urllib.error.URLError("unit-test-secret")
try:
    generate()
    raise AssertionError("Network error was ignored")
except RuntimeError as error:
    assert "unit-test-secret" not in str(error)
failure = None
print("PASS: multipart contract, model options, secret redaction, no retries")

import pet_ai
pet_gpt.render_gpt = lambda *a, **k: image.copy()
pet_ai.detect_eyes = lambda _: (_ for _ in ()).throw(FileNotFoundError("no eye model"))
with tempfile.TemporaryDirectory() as folder:
    root = Path(folder)
    pet_ai.ROOT = root
    original = root / "input.png"
    image.save(original)
    output = root / "job"
    pet_ai.process(original, output, True, True, .3, "half", True, .65, "test", "gpt")
    assert (output / "result.xml").exists() and (output / "character.png").exists()
    assert (output / "warnings.txt").exists()
    archive = Path((output / "generated-path.txt").read_text(encoding="utf-8"))
    assert archive.is_file() and archive.parent == root / "generated"
    assert 'false' in (output / 'result.xml').read_text()
print("PASS: GPT bypasses local diffusion, preserves paid image, manual eyes fallback")
