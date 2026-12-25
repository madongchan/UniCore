"""Recorder가 쓴 프레임(1600x720)을 800x360 GIF로 묶습니다. 필요: Pillow"""
import sys
from pathlib import Path

from PIL import Image

frames = [Image.open(p).convert("RGB").resize((800, 360), Image.LANCZOS)
          for p in sorted(Path(sys.argv[1]).glob("f*.png"))]

# 여러 장면에서 뽑은 팔레트 하나를 모든 프레임에 써야 색이 깜빡이지 않습니다.
sample = Image.new("RGB", (800, 360 * 8))
for i in range(8):
    sample.paste(frames[i * len(frames) // 8 + len(frames) // 16], (0, 360 * i))
palette = sample.quantize(colors=255, method=Image.MEDIANCUT)
indexed = [f.quantize(palette=palette, dither=Image.NONE) for f in frames]
indexed[0].save(sys.argv[2], save_all=True, append_images=indexed[1:], duration=40, loop=0, optimize=False)
print(len(indexed), "frames,", Path(sys.argv[2]).stat().st_size, "bytes")
