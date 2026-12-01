"""Local anime segmentation and eye detection for the desktop pet."""
import argparse
import base64
from contextlib import redirect_stdout, redirect_stderr
import json
import uuid
from pathlib import Path
import sys
import traceback
import xml.etree.ElementTree as ET

import cv2
import numpy as np
import onnxruntime as ort
from PIL import Image, ImageOps


ROOT = Path(__file__).resolve().parent


def session(name):
    options = ort.SessionOptions()
    options.intra_op_num_threads = 4
    options.inter_op_num_threads = 1
    return ort.InferenceSession(str(ROOT / "models" / name), options,
                                providers=["CPUExecutionProvider"])


def segment(image):
    model = session("isnetis.onnx")
    size = model.get_inputs()[0].shape[-1]
    size = size if isinstance(size, int) else 1024
    height, width = image.shape[:2]
    scale = size / max(width, height)
    w, h = max(1, round(width * scale)), max(1, round(height * scale))
    x, y = (size - w) // 2, (size - h) // 2
    canvas = np.zeros((size, size, 3), np.float32)
    canvas[y:y+h, x:x+w] = cv2.resize(image, (w, h)) / 255.0
    tensor = canvas.transpose(2, 0, 1)[None]
    mask = model.run(None, {model.get_inputs()[0].name: tensor})[0].squeeze()
    mask = cv2.resize(mask[y:y+h, x:x+w], (width, height))
    mask = np.clip((mask - 0.02) / 0.96, 0, 1)
    # Keep the main character, removing detached interface elements and shadows.
    count, labels, stats, _ = cv2.connectedComponentsWithStats((mask > 0.35).astype(np.uint8), 8)
    if count <= 1:
        raise ValueError("没有找到清晰的主体人物，请换一张角色较完整的图片。")
    main = 1 + np.argmax(stats[1:, cv2.CC_STAT_AREA])
    main_area = stats[main, cv2.CC_STAT_AREA]
    mx, my, mw, mh = stats[main, :4]
    keep = np.zeros_like(mask, np.uint8)
    for index in range(1, count):
        x, y, w, h, area = stats[index]
        nearby = mx - mw*0.08 < x + w/2 < mx + mw*1.08 and my - mh*0.08 < y + h/2 < my + mh*1.08
        accessory = main_area*0.005 <= area <= main_area*0.08 and nearby
        if index == main or accessory:
            keep[labels == index] = 1
    keep = cv2.dilate(keep, np.ones((5, 5), np.uint8))
    return mask * keep


def detect_eyes(image):
    model = session("eyes.onnx")
    height, width = image.shape[:2]
    shape = model.get_inputs()[0].shape
    h = shape[-2] if isinstance(shape[-2], int) else 1024
    w = shape[-1] if isinstance(shape[-1], int) else 1024
    tensor = cv2.resize(image, (w, h)).astype(np.float32).transpose(2, 0, 1)[None] / 255
    prediction = model.run(None, {model.get_inputs()[0].name: tensor})[0][0]
    if prediction.shape[0] <= 10:
        prediction = prediction.T
    candidates = prediction[prediction[:, 4] > 0.35]
    boxes, scores = [], []
    for row in candidates:
        cx, cy, bw, bh = row[:4]
        boxes.append([float((cx - bw/2) * width/w), float((cy - bh/2) * height/h),
                      float(bw * width/w), float(bh * height/h)])
        scores.append(float(row[4]))
    indices = cv2.dnn.NMSBoxes(boxes, scores, 0.35, 0.3)
    detections = [(boxes[int(i)], scores[int(i)]) for i in np.asarray(indices).reshape(-1)]
    best, best_score = None, 0
    for a, sa in detections:
        for b, sb in detections:
            ac = (a[0] + a[2]/2, a[1] + a[3]/2)
            bc = (b[0] + b[2]/2, b[1] + b[3]/2)
            dx = bc[0] - ac[0]
            if dx < max(a[2], b[2]) * 0.8 or dx > width * 0.55:
                continue
            if abs(ac[1] - bc[1]) > max(a[3], b[3]) * 0.8:
                continue
            if min(a[2], b[2]) / max(a[2], b[2]) < 0.4:
                continue
            score = sa * sb * np.sqrt(a[2] * a[3] * b[2] * b[3])
            if score > best_score:
                best_score, best = score, [(a, sa), (b, sb)]
    return best or []


def iris_region(image, box):
    height, width = image.shape[:2]
    x, y, w, h = box
    x0, y0 = max(0, int(x)), max(0, int(y))
    x1, y1 = min(width, int(x+w)), min(height, int(y+h))
    patch = image[y0:y1, x0:x1]
    ph, pw = patch.shape[:2]
    hsv = cv2.cvtColor(patch, cv2.COLOR_RGB2HSV)
    yy, xx = np.mgrid[:ph, :pw]
    inside = ((xx-pw/2)/(pw*0.43))**2 + ((yy-ph*0.57)/(ph*0.43))**2 < 1
    colored = (hsv[:, :, 1] > 35) & (hsv[:, :, 2] < 240)
    dark = hsv[:, :, 2] < 90
    mask = ((colored | dark) & inside).astype(np.uint8)
    count, labels, stats, centers = cv2.connectedComponentsWithStats(mask, 8)
    if count > 1:
        ranking = []
        for i in range(1, count):
            cx, cy = centers[i]
            score = stats[i, cv2.CC_STAT_AREA] / (1 + abs(cx - pw/2)/pw * 5)
            ranking.append((score, i))
        index = max(ranking)[1]
        bx, by, bw, bh, area = stats[index]
        if area >= pw * ph * 0.035 and bh > ph * 0.2:
            cx = x0 + bx + bw/2
            cy = y0 + by + bh/2
            rx = min(w * 0.36, max(bw * 0.53, w * 0.20))
            ry = min(h * 0.43, max(bh * 0.53, h * 0.28))
            return [cx, cy, rx, ry]
    return [x + w*0.5, y + h*0.57, w*0.27, h*0.36]


def process(input_path, output, remove, chibi=False, strength=0.30, completion="none", reference=False, reference_strength=0.65, details="", provider="local", gpt_model="gpt-image-2.5-sunburst", gpt_quality="medium"):
    output.mkdir(parents=True, exist_ok=True)
    def progress(message):
        (output / "progress.txt").write_text(message, encoding="utf-8")

    progress("正在读取图片…")
    image = ImageOps.exif_transpose(Image.open(input_path)).convert("RGBA")
    image.thumbnail((1400, 1400), Image.Resampling.LANCZOS)
    gpt_generated = provider == "gpt"
    if gpt_generated:
        from pet_gpt import render_gpt
        image = render_gpt(image, progress, gpt_model, gpt_quality, completion, details)
        # Preserve the paid result even if later local processing fails or is cancelled.
        archive = ROOT / "generated"
        archive.mkdir(exist_ok=True)
        generated_path = archive / ("gpt-" + uuid.uuid4().hex + ".png")
        image.save(generated_path)
        (output / "generated-path.txt").write_text(str(generated_path), encoding="utf-8")
    elif chibi or completion != "none":
        progress("正在提取原图中的主体人物…")
        original = np.array(image)
        opacity = original[:, :, 3:4].astype(np.float32) / 255
        rgb = (original[:, :, :3] * opacity + 255 * (1-opacity)).astype(np.uint8)
        if (opacity < 0.05).mean() < 0.02:
            opacity = segment(rgb)[:, :, None] * opacity
        visible = opacity[:, :, 0] > 0.15
        ys, xs = np.where(visible)
        if len(xs) == 0:
            raise ValueError("未找到可重绘的主体人物。")
        prepared = np.dstack((rgb, np.uint8(opacity[:, :, 0] * 255)))
        prepared = prepared[ys.min():ys.max()+1, xs.min():xs.max()+1]
        from pet_chibi import render_chibi
        image = render_chibi(Image.fromarray(prepared), strength, progress, completion, reference, reference_strength, details, output, redraw=chibi)
        image.save(output / "chibi.png")
    progress("正在抠出人物并细化透明边缘…")
    rgba = np.array(image)
    original_alpha = rgba[:, :, 3].astype(np.float32) / 255
    rgb = (rgba[:, :, :3] * original_alpha[:, :, None] +
           255 * (1-original_alpha[:, :, None])).astype(np.uint8)
    # Already-transparent assets retain their supplied cutout.
    if remove and (original_alpha < 0.05).mean() < 0.02:
        if gpt_generated:
            try:
                alpha = segment(rgb) * original_alpha
            except Exception:
                alpha = original_alpha
                (output / "warnings.txt").write_text("GPT 图像已生成；本地抠图不可用，保留生成图片。", encoding="utf-8")
        else:
            alpha = segment(rgb) * original_alpha
    else:
        alpha = original_alpha
    foreground = alpha > 0.12
    ys, xs = np.where(foreground)
    if len(xs) == 0:
        raise ValueError("图片没有可见的主体。")
    left, top, right, bottom = max(0, xs.min()-2), max(0, ys.min()-2), min(image.width, xs.max()+3), min(image.height, ys.max()+3)
    rgba[:, :, 3] = np.uint8(np.clip(alpha * 255, 0, 255))
    cropped = rgba[top:bottom, left:right].copy()
    Image.fromarray(cropped).save(output / "character.png")
    eye_rgb = (cropped[:, :, :3] * (cropped[:, :, 3:4]/255) +
               255 * (1-cropped[:, :, 3:4]/255)).astype(np.uint8)
    progress("正在识别双眼与虹膜位置…")
    try:
        detected = detect_eyes(eye_rgb)
    except Exception:
        if not gpt_generated:
            raise
        detected = []
        (output / "warnings.txt").write_text("GPT 图像已生成；本地眼睛识别不可用，请手动点选双眼。", encoding="utf-8")
    root = ET.Element("result")
    ET.SubElement(root, "cropX").text = str(left)
    ET.SubElement(root, "cropY").text = str(top)
    ET.SubElement(root, "found").text = "true" if len(detected) == 2 else "false"
    records = []
    for side, (box, confidence) in zip(("left", "right"), detected):
        region = iris_region(eye_rgb, box)
        node = ET.SubElement(root, side)
        for key, value in zip(("x", "y", "rx", "ry"), region):
            ET.SubElement(node, key).text = str(float(value))
        ET.SubElement(node, "confidence").text = str(confidence)
        records.append({"side": side, "box": box, "confidence": confidence, "iris": region})
    ET.ElementTree(root).write(output / "result.xml", encoding="utf-8", xml_declaration=True)
    (output / "detection.json").write_text(json.dumps(records, indent=2), encoding="utf-8")
    progress("桌宠形象已生成")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("input")
    parser.add_argument("output", type=Path)
    parser.add_argument("--keep-background", action="store_true")
    parser.add_argument("--chibi", action="store_true")
    parser.add_argument("--strength", type=float, default=0.30)
    parser.add_argument("--complete", choices=["none", "half", "portrait"], default="none")
    parser.add_argument("--reference", action="store_true")
    parser.add_argument("--reference-strength", type=float, default=0.65)
    parser.add_argument("--details", default="")
    parser.add_argument("--details-b64", default="")
    parser.add_argument("--provider", choices=["local", "gpt"], default="local")
    parser.add_argument("--gpt-model", choices=["gpt-image-2.5-sunburst", "gpt-image-2.5-flare", "gpt-image-1.5"], default="gpt-image-2.5-sunburst")
    parser.add_argument("--gpt-quality", choices=["low", "medium", "high"], default="medium")
    args = parser.parse_args()
    if args.details_b64:
        args.details = base64.b64decode(args.details_b64, validate=True).decode("utf-8")
    try:
        args.output.mkdir(parents=True, exist_ok=True)
        with (args.output / "engine.log").open("w", encoding="utf-8") as log:
            with redirect_stdout(log), redirect_stderr(log):
                process(args.input, args.output, not args.keep_background, args.chibi, args.strength, args.complete, args.reference, args.reference_strength, args.details, args.provider, args.gpt_model, args.gpt_quality)
    except Exception:
        args.output.mkdir(parents=True, exist_ok=True)
        (args.output / "error.txt").write_text(traceback.format_exc(), encoding="utf-8")
        sys.exit(1)
