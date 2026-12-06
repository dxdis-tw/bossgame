"""Check the transparent backgrounds of the baked victory dance for blended limb trails."""
from pathlib import Path
import sys

import numpy as np
from PIL import Image, ImageFilter


def check(folder):
    worst = (0.0, 0)
    for page in range(6):
        name = "WandererVictory" + (str(page + 1) if page else "")
        with Image.open(folder / (name + ".png")) as sheet:
            alpha = sheet.getchannel("A")
        width, height = alpha.width // 12, alpha.height // 10
        for cell in range(120):
            x, y = cell % 12 * width, cell // 12 * height
            tile = alpha.crop((x, y, x + width, y + height))
            pixels = np.asarray(tile)
            # Soft ink edges have opaque neighbours. A faded second boot extends well past them.
            near_ink = np.asarray(tile.filter(ImageFilter.MaxFilter(5))) >= 235
            isolated = (pixels > 24) & (pixels < 230) & ~near_ink
            opaque = np.count_nonzero(pixels >= 235)
            if not opaque:
                raise ValueError(f"{name}, cell {cell} has no painted figure")
            fraction = np.count_nonzero(isolated) / opaque
            worst = max(worst, (fraction, page * 120 + cell))
    return worst


if __name__ == "__main__":
    default = Path(__file__).resolve().parents[1] / "Resources" / "Cutscenes"
    ratio, frame = check(Path(sys.argv[1]) if len(sys.argv) > 1 else default)
    print(f"Largest detached translucent area: {ratio:.2%} of the figure, frame {frame}")
    sys.exit(1 if ratio > 0.0075 else 0)
