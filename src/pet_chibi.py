"""Offline image-to-image chibi rendering on the user's local GPU."""
import os
from pathlib import Path
import secrets

from PIL import Image, ImageOps


def hair_hint(image):
    import numpy as np
    import cv2
    rgba = np.array(image.convert("RGBA"))
    head = rgba[:max(1, round(image.height*0.42))]
    hsv = cv2.cvtColor(head[:, :, :3], cv2.COLOR_RGB2HSV)
    foreground = head[:, :, 3] > 160
    total = max(1, foreground.sum())
    if ((hsv[:, :, 1] < 35) & (hsv[:, :, 2] > 175) & foreground).sum() / total > 0.58:
        return "white hair"
    if ((hsv[:, :, 2] < 70) & foreground).sum() / total > 0.45:
        return "black hair"
    colored = foreground & (hsv[:, :, 1] > 55) & (hsv[:, :, 2] > 45)
    if colored.sum() < total * 0.12:
        return ""
    bins = np.minimum(11, hsv[:, :, 0].astype(int) // 15)
    weights = np.bincount(bins[colored], weights=hsv[:, :, 1][colored], minlength=12)
    colors = ["red", "orange", "blonde", "blonde", "green", "green",
              "turquoise", "blue", "blue", "purple", "purple", "pink"]
    return colors[int(weights.argmax())] + " hair"


def render_chibi(image, strength, progress):
    progress("正在启动本地 Q 版重绘运行库…")
    os.environ["HF_HUB_OFFLINE"] = "1"
    os.environ["TRANSFORMERS_OFFLINE"] = "1"
    import torch
    from diffusers import StableDiffusionImg2ImgPipeline, DPMSolverMultistepScheduler
    from diffusers.pipelines.stable_diffusion.safety_checker import StableDiffusionSafetyChecker
    from transformers import CLIPImageProcessor

    if not torch.cuda.is_available():
        raise RuntimeError("未检测到可用的 NVIDIA 显卡，请检查显卡驱动与本地重绘运行库。")
    root = Path(__file__).resolve().parent / "models" / "chibi"
    checkpoint = root / "FlatpieceCore_A1400.fp16.safetensors"
    config = root / "config"
    if not checkpoint.is_file():
        raise RuntimeError("缺少 Q 版重绘模型，请先完成本地模型安装。")
    progress("正在载入本地 Q 版模型…")
    checker = StableDiffusionSafetyChecker.from_pretrained(
        str(config / "safety_checker"), variant="fp16",
        torch_dtype=torch.float16, local_files_only=True)
    processor = CLIPImageProcessor.from_pretrained(
        str(config / "feature_extractor"), local_files_only=True)
    pipeline = StableDiffusionImg2ImgPipeline.from_single_file(
        str(checkpoint), config=str(config), local_files_only=True,
        torch_dtype=torch.float16, safety_checker=checker, feature_extractor=processor)
    pipeline.scheduler = DPMSolverMultistepScheduler.from_config(
        pipeline.scheduler.config, use_karras_sigmas=True)
    pipeline.to("cuda")
    pipeline.vae.enable_slicing()
    pipeline.set_progress_bar_config(disable=True)
    canvas = Image.new("RGB", (640, 640), "white")
    white = Image.new("RGBA", image.size, "white")
    white.alpha_composite(image.convert("RGBA"))
    fitted = ImageOps.contain(white.convert("RGB"), (560, 576), Image.Resampling.LANCZOS)
    canvas.paste(fitted, ((640-fitted.width)//2, (640-fitted.height)//2))
    prompt = (
        "chibi, chibi, super deformed, oversized cute head, tiny body, short limbs, "
        "full body, solo character, wholesome, fully clothed, big expressive anime eyes, "
        "clean anime lineart, soft cel shading, detailed costume, front view, centered, "
        "feet visible, plain white background, high quality character sticker"
    )
    hint = hair_hint(image)
    if hint:
        prompt = hint + ", " + prompt
    negative = (
        "photograph, photorealistic, tall body, long legs, long neck, realistic proportions, "
        "multiple people, extra limbs, missing limbs, deformed hands, cropped head, "
        "cropped feet, text, watermark, scenery, blurry, low quality"
    )
    steps = 36
    strength = max(0.4, min(0.85, strength))
    effective_steps = max(1, int(steps * strength))

    def on_step(pipe, step, timestep, callback_kwargs):
        progress(f"正在重绘 Q 版形象… {min(99, round((step+1)/effective_steps*100))}%")
        return callback_kwargs

    with torch.inference_mode():
        result = pipeline(
            prompt=prompt, negative_prompt=negative, image=canvas,
            strength=strength, guidance_scale=9.5, num_inference_steps=steps,
            generator=torch.Generator(device="cuda").manual_seed(secrets.randbits(31)),
            callback_on_step_end=on_step)
    if result.nsfw_content_detected and result.nsfw_content_detected[0]:
        raise RuntimeError("这次重绘未通过模型的图像检查，请换一张图片后重试。")
    image = result.images[0].convert("RGBA")
    del result, pipeline, checker
    torch.cuda.empty_cache()
    return image
