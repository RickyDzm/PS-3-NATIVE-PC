#!/usr/bin/env python3
"""Generate a 1344x756 cinematic game banner via local SD WebUI Forge API.

Usage:
  1. Start Forge API:
     cd "D:\\2. Kerjaan AI\\AI\\webui"
     "..\\system\\python\\python.exe" launch.py --api --skip-install
  2. Run:
     python launcher-template/tools/gen_banner.py --prompt "cinematic ..." --out "path/to/banner.jpg"
"""

import argparse
import base64
import io
import json
import sys
import urllib.request
from pathlib import Path

API_DEFAULT = "http://127.0.0.1:7860"
NEGATIVE_DEFAULT = (
    "text, logo, watermark, typography, letters, ui, hud, border, frame, "
    "blurry, lowres, deformed, ugly, bad anatomy, cropped, signature"
)


def post_json(url: str, payload: dict) -> dict:
    data = json.dumps(payload).encode("utf-8")
    req = urllib.request.Request(
        url,
        data=data,
        headers={"Content-Type": "application/json"},
        method="POST",
    )
    with urllib.request.urlopen(req, timeout=300) as resp:
        return json.loads(resp.read().decode("utf-8"))


def apply_left_gradient(img_bytes: bytes, out_path: Path) -> None:
    try:
        from PIL import Image, ImageDraw
    except ImportError:
        out_path.write_bytes(img_bytes)
        return

    img = Image.open(io.BytesIO(img_bytes)).convert("RGBA")
    w, h = img.size
    overlay = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(overlay)
    fade_w = int(w * 0.62)
    for x in range(fade_w):
        t = 1.0 - (x / float(fade_w))
        alpha = int(225 * (t ** 1.5))
        draw.line([(x, 0), (x, h)], fill=(12, 15, 20, alpha))
    combined = Image.alpha_composite(img, overlay).convert("RGB")
    out_path.parent.mkdir(parents=True, exist_ok=True)
    combined.save(out_path, format="JPEG", quality=92, optimize=True)


def main() -> int:
    ap = argparse.ArgumentParser(description="Generate PS3 Native banner via SD WebUI Forge")
    ap.add_argument("--prompt", required=True, help="Scene prompt (keep left side dark/open)")
    ap.add_argument("--negative", default=NEGATIVE_DEFAULT, help="Negative prompt")
    ap.add_argument("--out", required=True, help="Output JPG path")
    ap.add_argument("--api", default=API_DEFAULT, help="SD WebUI Forge API base URL")
    ap.add_argument("--width", type=int, default=1344)
    ap.add_argument("--height", type=int, default=756)
    ap.add_argument("--steps", type=int, default=28)
    ap.add_argument("--cfg", type=float, default=5.5)
    ap.add_argument("--seed", type=int, default=-1)
    ap.add_argument("--no-gradient", action="store_true")
    args = ap.parse_args()

    payload = {
        "prompt": args.prompt,
        "negative_prompt": args.negative,
        "width": args.width,
        "height": args.height,
        "steps": args.steps,
        "cfg_scale": args.cfg,
        "sampler_name": "DPM++ 2M Karras",
        "seed": args.seed,
        "batch_size": 1,
    }
    url = args.api.rstrip("/") + "/sdapi/v1/txt2img"
    print(f"Generating {args.width}x{args.height} via {url} ...")
    res = post_json(url, payload)
    if not res.get("images"):
        print("ERROR: No image returned from API.", file=sys.stderr)
        return 1

    img_bytes = base64.b64decode(res["images"][0].split(",", 1)[-1])
    out_path = Path(args.out)
    out_path.parent.mkdir(parents=True, exist_ok=True)
    if args.no_gradient:
        out_path.write_bytes(img_bytes)
    else:
        apply_left_gradient(img_bytes, out_path)
    print(f"OK saved banner -> {out_path}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
