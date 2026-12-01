"""One explicit, non-retrying request to OpenAI's image edits API."""
import base64
import io
import json
import os
from pathlib import Path
import urllib.error
import urllib.request
import uuid

from PIL import Image

MODELS = ("gpt-image-2.5-sunburst", "gpt-image-2.5-flare", "gpt-image-1.5")
ENDPOINT = "https://api.openai.com/v1/images/edits"


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None


def multipart(image, fields):
    boundary = "pet-" + uuid.uuid4().hex
    parts = []
    for name, value in fields.items():
        parts.append(("--%s\r\nContent-Disposition: form-data; name=\"%s\"\r\n\r\n%s\r\n" %
                      (boundary, name, value)).encode("utf-8"))
    parts.append(("--%s\r\nContent-Disposition: form-data; name=\"image\"; filename=\"reference.png\"\r\n"
                  "Content-Type: image/png\r\n\r\n" % boundary).encode("ascii"))
    parts.extend((image, ("\r\n--%s--\r\n" % boundary).encode("ascii")))
    return b"".join(parts), "multipart/form-data; boundary=" + boundary


def render_gpt(image, progress, model=MODELS[0], quality="medium", completion="none", details=""):
    key = os.environ.pop("PET_OPENAI_API_KEY", "").strip()
    if not key or any(c.isspace() for c in key) or not key.isascii():
        raise ValueError("请先在 GPT 设置中填写有效的 OpenAI API Key。")
    if model not in MODELS or quality not in ("low", "medium", "high"):
        raise ValueError("不支持的 GPT 图像模型或画质设置。")
    prompt = (
        "Create one polished chibi anime desktop-pet sprite of the SAME character in the reference image. "
        "Preserve distinctive face, eye color, hairstyle, hair color, accessories, costume colors and motifs. "
        "Use a cute large head and small body, clean outlines, soft cel shading, neutral front or three-quarter pose, "
        "both eyes clearly visible for later eye animation. Show the complete character including the top of the head, "
        "hands, feet and any tail, with generous transparent margins. One character only; transparent background; "
        "no text, labels, extra panels or ground shadow. Wholesome, fully clothed outfit. "
    )
    if completion != "none":
        prompt += "The reference is cropped. Complete the missing body coherently, keeping all visible identity details. "
    else:
        prompt += "Keep the existing outfit and body features visible in the reference. "
    if details.strip():
        prompt += "User's additional visual preferences: " + details[:1000]
    buffer = io.BytesIO()
    image.convert("RGBA").save(buffer, format="PNG")
    fields = {"model": model, "prompt": prompt, "n": "1", "size": "1024x1536",
              "quality": quality, "background": "transparent", "output_format": "png"}
    if model == "gpt-image-1.5":
        fields["input_fidelity"] = "high"
    safety_id = os.environ.pop("PET_OPENAI_SAFETY_ID", "")
    if safety_id and len(safety_id) <= 128 and safety_id.isascii():
        fields["safety_identifier"] = safety_id
    body, content_type = multipart(buffer.getvalue(), fields)
    request = urllib.request.Request(ENDPOINT, data=body, method="POST", headers={
        "Authorization": "Bearer " + key, "Content-Type": content_type})
    progress("正在由 GPT 生成桌宠，可能需要几分钟；本次请求按 API 用量计费…")
    try:
        # Redirects and automatic retries are intentionally disabled.
        with urllib.request.build_opener(NoRedirect()).open(request, timeout=600) as response:
            raw = response.read(80 * 1024 * 1024 + 1)
        if len(raw) > 80 * 1024 * 1024:
            raise RuntimeError("GPT 返回内容过大，未自动重试。")
    except urllib.error.HTTPError as error:
        messages = {
            400: "请求被拒绝，请检查图片、模型参数或内容要求。",
            401: "API Key 无效或已过期，请重新填写。",
            403: "账号无权使用该图像模型，请检查模型权限或组织验证。",
            429: "请求受限或 API 额度不足，请检查 OpenAI 控制台。",
        }
        # Do not copy arbitrary server response bodies into logs or the UI.
        raise RuntimeError("GPT 请求失败（HTTP %d）：%s 未自动重试。" %
                           (error.code, messages.get(error.code, "服务暂时不可用。"))) from None
    except (urllib.error.URLError, TimeoutError, OSError):
        raise RuntimeError("GPT 网络连接中断或超时。请求可能已被服务器处理，请先检查 API 用量；未自动重试。") from None
    try:
        payload = json.loads(raw)
        data = base64.b64decode(payload["data"][0]["b64_json"], validate=True)
        with Image.open(io.BytesIO(data)) as generated:
            if generated.width * generated.height > 16_000_000:
                raise ValueError("Oversized image")
            generated.load()
            result = generated.convert("RGBA")
        if result.width * result.height > 16_000_000 or result.getchannel("A").getextrema()[1] == 0:
            raise ValueError("Empty or oversized image")
    except (ValueError, KeyError, IndexError, TypeError, OSError):
        raise RuntimeError("GPT 未返回可用的图像；未自动重试，请检查本次 API 用量。") from None
    return result
