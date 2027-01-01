"""Builds the en-US Play Store graphics: python store/graphics.py

store/source/  Gemini art (icon, feature, background)
store/raw/     in-game screenshots, 1080x1920, English
store/en-US/   output: icon, feature graphic, phone screenshots
"""
import pathlib

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = pathlib.Path(__file__).parent
FONTS = ROOT.parent / "unity/Assets/Resources/Fonts"
OUT = ROOT / "en-US"

CREAM = (255, 246, 224)
INK = (74, 40, 24)

# output name, raw screenshot, headline, subline
SHOTS = [
    ("1_grow", "8_english", "Grow Your Farm", "Plant, water and harvest"),
    ("2_cafe", "12_en_cafe", "Run a Cozy Cafe", "Cook and serve your regulars"),
    ("3_upgrade", "11_en_shop", "Make It Yours", "New plots, tables and decor"),
    ("4_friends", "13_en_book", "Meet the Neighbors", "Every guest has a story"),
]


def font(size, name="BalooExtraBold"):
    return ImageFont.truetype(str(FONTS / f"{name}.ttf"), size)


def cover(image, width, height):
    scale = max(width / image.width, height / image.height)
    image = image.resize((round(image.width * scale), round(image.height * scale)), Image.LANCZOS)
    left, top = (image.width - width) // 2, (image.height - height) // 2
    return image.crop((left, top, left + width, top + height))


def rounded(size, radius):
    mask = Image.new("L", (size[0] * 4, size[1] * 4), 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, mask.width - 1, mask.height - 1), radius * 4, fill=255)
    return mask.resize(size, Image.LANCZOS)


def shadow(canvas, box, radius, blur, alpha):
    layer = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    ImageDraw.Draw(layer).rounded_rectangle(box, radius, fill=(40, 20, 8, alpha))
    canvas.alpha_composite(layer.filter(ImageFilter.GaussianBlur(blur)))


def text(draw, xy, value, size, max_width, fill, stroke, stroke_fill, anchor="mm", name="BalooExtraBold"):
    face = font(size, name)
    while draw.textlength(value, font=face) + 2 * stroke > max_width:
        size -= 2
        face = font(size, name)
    draw.text(xy, value, font=face, fill=fill, stroke_width=stroke, stroke_fill=stroke_fill, anchor=anchor)


def screenshot(raw, headline, subline, background):
    canvas = cover(background, 1080, 1920).convert("RGBA")
    draw = ImageDraw.Draw(canvas)
    text(draw, (540, 142), headline, 108, 1000, CREAM, 10, INK)
    text(draw, (540, 268), subline, 52, 960, CREAM, 6, INK)

    width, height = 864, 1536
    left, top = (1080 - width) // 2, 344
    shadow(canvas, (left - 14, top + 6, left + width + 14, top + height + 40), 70, 30, 150)
    ImageDraw.Draw(canvas).rounded_rectangle(
        (left - 14, top - 14, left + width + 14, top + height + 14), 68, fill=CREAM)
    game = raw.resize((width, height), Image.LANCZOS).convert("RGBA")
    canvas.paste(game, (left, top), rounded(game.size, 56))
    return canvas.convert("RGB")


def feature(art):
    canvas = cover(art, 1024, 500).convert("RGBA")
    # Soft light behind the title so it reads on any phone.
    glow = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    ImageDraw.Draw(glow).ellipse((-140, -40, 520, 330), fill=(255, 240, 205, 150))
    canvas.alpha_composite(glow.filter(ImageFilter.GaussianBlur(60)))
    draw = ImageDraw.Draw(canvas)
    text(draw, (235, 105), "Berry Acre", 104, 430, CREAM, 10, INK)
    text(draw, (235, 196), "Farm Cooking Game", 56, 420, (255, 206, 84), 7, INK)
    return canvas.convert("RGB")


def main():
    OUT.mkdir(exist_ok=True)
    source = ROOT / "source"
    Image.open(source / "icon.jpg").convert("RGBA").resize((512, 512), Image.LANCZOS).save(OUT / "icon-512.png")
    feature(Image.open(source / "feature.jpg").convert("RGB")).save(OUT / "feature-1024x500.png")
    background = Image.open(source / "background.jpg").convert("RGB")
    for name, raw, headline, subline in SHOTS:
        shot = Image.open(ROOT / "raw" / f"{raw}.png").convert("RGB")
        screenshot(shot, headline, subline, background).save(OUT / f"phone-{name}.png")
    print("written to", OUT)


if __name__ == "__main__":
    main()
