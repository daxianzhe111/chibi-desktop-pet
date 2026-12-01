"""Offline image-to-image chibi rendering on the user's local GPU."""
import os
from pathlib import Path
import secrets

from PIL import Image, ImageOps, ImageDraw, ImageFilter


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


def completion_canvas(image, mode):
    """Place the visible character above an explicit lower-body outpaint mask."""
    if mode not in ("half", "portrait"):
        raise ValueError("请选择半身或头像补全模式。")
    canvas = Image.new("RGB", (640, 640), "white")
    flat = Image.new("RGBA", image.size, "white")
    flat.alpha_composite(image.convert("RGBA"))
    fitted = ImageOps.contain(flat.convert("RGB"), (480, 330 if mode == "half" else 220), Image.Resampling.LANCZOS)
    x, y = (640 - fitted.width) // 2, 32
    canvas.paste(fitted, (x, y))
    cutoff = y + fitted.height
    mask = Image.new("L", canvas.size, 0)
    ImageDraw.Draw(mask).rectangle((0, cutoff - 14, 639, 639), fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(5))
    # No pixels above this line may be replaced during the completion stage.
    mask.paste(0, (0, 0, 640, max(0, cutoff - 28)))
    return canvas, mask


def checked_image(result):
    if result.nsfw_content_detected and any(result.nsfw_content_detected):
        raise RuntimeError("这次生成未通过模型的图像检查，请换一张图片后重试。")
    return result.images[0].convert("RGB")


def render_chibi(image, strength, progress, completion="none", reference=False,
                 reference_strength=0.65, details="", output=None, redraw=True):
    progress("正在启动本地 Q 版重绘运行库…")
    os.environ["HF_HUB_OFFLINE"] = "1"
    os.environ["TRANSFORMERS_OFFLINE"] = "1"
    root = Path(__file__).resolve().parent / "models" / "chibi"
    checkpoint = root / "FlatpieceCore_A1400.fp16.safetensors"
    config = root / "config"
    if not checkpoint.is_file():
        raise RuntimeError("缺少 Q 版重绘模型，请先完成本地模型安装。")
    reference_root = root.parent / "reference"
    if reference and not all((reference_root / name).is_file() for name in (
        "ip-adapter-plus_sd15.safetensors", "image_encoder/config.json", "image_encoder/model.safetensors")):
        raise RuntimeError("缺少参考图组件。请点击界面的“安装参考图组件”，完成后重试；或关闭参考图约束。")
    import torch
    from diffusers import StableDiffusionImg2ImgPipeline, StableDiffusionInpaintPipeline, DPMSolverMultistepScheduler
    from diffusers.pipelines.stable_diffusion.safety_checker import StableDiffusionSafetyChecker
    from transformers import CLIPImageProcessor

    if not torch.cuda.is_available():
        raise RuntimeError("未检测到可用的 NVIDIA 显卡，请检查显卡驱动与本地重绘运行库。")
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
    adapter_args = {}
    if reference:
        progress("正在提取原角色参考特征…")
        pipeline.load_ip_adapter(str(reference_root), weight_name="ip-adapter-plus_sd15.safetensors",
                                 image_encoder_folder="image_encoder", local_files_only=True)
        pipeline.set_ip_adapter_scale(max(0.1, min(1.0, reference_strength)))
        flat_reference = Image.new("RGBA", image.size, "white")
        flat_reference.alpha_composite(image.convert("RGBA"))
        # Pad instead of center-cropping away character details.
        reference_image = ImageOps.pad(flat_reference.convert("RGB"), (224, 224), color="white")
        with torch.inference_mode():
            embeds = pipeline.prepare_ip_adapter_image_embeds(reference_image, None, "cuda", 1, True)
        adapter_args["ip_adapter_image_embeds"] = embeds
        # Keep the encoder off the GPU during denoising on 8 GB devices.
        encoder = pipeline.image_encoder
        pipeline.register_modules(image_encoder=None)
        del encoder
        torch.cuda.empty_cache()
    original_reference = image.copy()
    if completion != "none":
        progress("第一步：保护原图区域，补全缺失身体…")
        canvas, mask = completion_canvas(image, completion)
        if output is not None:
            canvas.save(output / "completion-input.png")
            mask.save(output / "completion-mask.png")
        inpaint = StableDiffusionInpaintPipeline.from_pipe(pipeline)
        completion_prompt = (
            "solo anime character, full body, standing, complete lower body, two legs, two feet, shoes, "
            "wholesome, fully clothed, opaque lower garments, coherent outfit, plain white background, clean lineart, "
            + hair_hint(original_reference) + ", " + details[:400])
        with torch.inference_mode():
            generated = checked_image(inpaint(
                prompt=completion_prompt,
                negative_prompt="nudity, underwear, bare torso, cropped feet, cropped body, multiple people, extra limbs, missing legs, text, watermark",
                image=canvas, mask_image=mask, strength=1.0, guidance_scale=6.0,
                num_inference_steps=36,
                generator=torch.Generator(device="cuda").manual_seed(secrets.randbits(31)), **adapter_args))
        # The protected region is copied back exactly, including the original face.
        image = Image.composite(generated, canvas, mask).convert("RGBA")
        if output is not None:
            image.save(output / "completed.png")
        del generated, inpaint
        torch.cuda.empty_cache()
    if not redraw:
        del pipeline, checker
        torch.cuda.empty_cache()
        return image
    progress("第二步：参考原角色转换 Q 版…" if completion != "none" else "正在参考原角色转换 Q 版…")
    canvas = Image.new("RGB", (640, 640), "white")
    white = Image.new("RGBA", image.size, "white")
    white.alpha_composite(image.convert("RGBA"))
    fitted = ImageOps.contain(white.convert("RGB"), (560, 576), Image.Resampling.LANCZOS)
    canvas.paste(fitted, ((640-fitted.width)//2, (640-fitted.height)//2))
    prompt = (
        "chibi anime character, cute head, small body, "
        "full body, solo character, wholesome, fully clothed, big expressive anime eyes, "
        "clean anime lineart, soft cel shading, detailed costume, "
        "feet visible, plain white background, high quality character sticker"
    )
    prompt += ", " + details[:400]
    hint = hair_hint(original_reference)
    if hint:
        prompt = hint + ", " + prompt
    negative = (
        "photograph, photorealistic, tall body, long legs, long neck, realistic proportions, "
        "multiple people, extra limbs, missing limbs, deformed hands, cropped head, "
        "cropped feet, text, watermark, scenery, blurry, low quality"
    )
    steps = 36
    strength = max(0.15, min(0.85, strength))
    effective_steps = max(1, int(steps * strength))

    def on_step(pipe, step, timestep, callback_kwargs):
        progress(f"正在重绘 Q 版形象… {min(99, round((step+1)/effective_steps*100))}%")
        return callback_kwargs

    with torch.inference_mode():
        result = pipeline(
            prompt=prompt, negative_prompt=negative, image=canvas,
            strength=strength, guidance_scale=6.0, num_inference_steps=steps,
            generator=torch.Generator(device="cuda").manual_seed(secrets.randbits(31)),
            callback_on_step_end=on_step, **adapter_args)
    image = checked_image(result).convert("RGBA")
    del result, pipeline, checker
    torch.cuda.empty_cache()
    return image
