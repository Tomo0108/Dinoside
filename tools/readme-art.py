"""Export the README icon and logo. Needs Pillow and assets/**/madoufmg.ttf.

Run from anywhere: python tools/readme-art.py
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "docs" / "assets"
OUT.mkdir(parents=True, exist_ok=True)


def icon():
    # The 32 px frame is the original large sprite, one dot per pixel.
    ico = Image.open(ROOT / "art" / "Dinoside.ico").ico
    sprite = ico.getimage((32, 32)).convert("RGBA")
    sprite.resize((192, 192), Image.NEAREST).save(OUT / "icon.png", optimize=True)


def glyph(font, letter, size):
    cell = Image.new("1", (size * 3, size * 2), 0)
    draw = ImageDraw.Draw(cell)
    draw.fontmode = "1"  # no antialiasing: keep the original dots
    draw.text((size, size // 2), letter, font=font, fill=1)
    left, _, right, _ = cell.getbbox()
    return cell.crop((left, 0, right, cell.height)).convert("L")


def logo(name, colour, scale=8, size=16, gap=2):
    font = ImageFont.truetype(str(next((ROOT / "assets").rglob("madoufmg.ttf"))), size)
    # The half-width forms are monospaced; set them proportionally instead.
    letters = [glyph(font, c, size) for c in "Dinoside"]
    width = sum(g.width for g in letters) + gap * (len(letters) - 1)
    mask = Image.new("L", (width, size * 2), 0)
    x = 0
    for g in letters:
        mask.paste(g, (x, 0))
        x += g.width + gap
    mask = mask.crop(mask.getbbox())
    art = Image.new("RGBA", mask.size, (0, 0, 0, 0))
    art.paste(Image.new("RGBA", mask.size, colour), (0, 0), mask)
    art = art.resize((art.width * scale, art.height * scale), Image.NEAREST)
    art.save(OUT / name, optimize=True)
    print(name, mask.size, art.size)


icon()
logo("logo-light.png", (81, 48, 37, 255))    # footprint brown, for light pages
logo("logo-dark.png", (255, 216, 146, 255))  # sunlit sand, for dark pages
