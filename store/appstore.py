"""Builds the App Store screenshots: python store/appstore.py

store/raw_ios/<device>_<lang>/  in-game captures (PreviewCapture: -previewScale 3 -previewLang en|tr)
store/source/premium.png        background art (falls back to background.jpg)
store/appstore/<lang>/          output, iPhone 6.9" 1320x2868 and iPad 13" 2064x2752
"""
import pathlib

from PIL import Image, ImageDraw, ImageFilter

from graphics import cover, font, rounded

ROOT = pathlib.Path(__file__).parent
CREAM = (255, 248, 232)
COCOA = (74, 40, 24)
DEVICES = {"iphone": (1320, 2868), "ipad": (2064, 2752)}

# capture name, then (headline, subline) per language
SHOTS = [
    ("3_farm", ("Grow Fresh Produce", "Plant wheat, berries and coffee"),
     ("Taze Ürünler Yetiştir", "Buğday, çilek ve kahve hasat et")),
    ("5_cafe", ("Welcome Your Regulars", "Serve their favorite dishes"),
     ("Müdavimlerini Ağırla", "Favori yemeklerini servis et")),
    ("7_MenuButton", ("Cook 9 Cozy Recipes", "From warm bread to lemonade"),
     ("9 Sıcak Tarif Pişir", "Ekmekten çilekli tarta kadar")),
    ("2_shop", ("Grow Your Little Farm", "New plots, water and storage"),
     ("Çiftliğini Büyüt", "Yeni tarlalar, sulama ve depo")),
    ("7_BookButton", ("Build Friendships", "Learn favorites for bigger tips"),
     ("Dostluk Kur", "Favorileri öğren, bahşişi artır")),
    ("7_Quests", ("Daily Rewards", "Quests with coins and gems"),
     ("Günlük Ödüller", "Görevleri bitir, altın ve elmas al")),
]


def centered(canvas, y, value, size, max_width, fill, halo):
    """One line of text with a soft halo, shrunk until it fits."""
    face = font(size)
    probe = ImageDraw.Draw(canvas)
    while probe.textlength(value, font=face) > max_width:
        size -= 2
        face = font(size)
    xy = (canvas.width // 2, y)
    # Blur only the alpha: blurring RGBA would pull the transparent black into a grey rim.
    mask = Image.new("L", canvas.size, 0)
    ImageDraw.Draw(mask).text(xy, value, font=face, fill=halo[3], anchor="mm", stroke_width=size // 8, stroke_fill=halo[3])
    layer = Image.new("RGBA", canvas.size, halo[:3] + (0,))
    layer.putalpha(mask.filter(ImageFilter.GaussianBlur(size // 7)))
    canvas.alpha_composite(layer)
    ImageDraw.Draw(canvas).text(xy, value, font=face, fill=fill, anchor="mm")


def compose(raw, headline, subline, art, size):
    width, height = size
    canvas = cover(art, width, height).convert("RGBA")

    # Cream wash behind the words, fading out before the device.
    wash = Image.new("L", (1, height), 0)
    for y in range(height):
        wash.putpixel((0, y), int(215 * max(0.0, 1 - y / (height * 0.30))))
    top_light = Image.new("RGBA", size, CREAM + (0,))
    top_light.putalpha(wash.resize(size))
    canvas.alpha_composite(top_light)

    centered(canvas, int(height * 0.067), headline, int(height * 0.043), int(width * 0.90), COCOA, CREAM + (230,))
    centered(canvas, int(height * 0.117), subline, int(height * 0.022), int(width * 0.86), (126, 78, 46), CREAM + (220,))

    top = int(height * 0.16)
    bezel = round(width * 0.016)
    scale = min(width * 0.84 / raw.width, (height - top - height * 0.035 - 2 * bezel) / raw.height)
    game = raw.resize((round(raw.width * scale), round(raw.height * scale)), Image.LANCZOS).convert("RGBA")
    left = (width - game.width) // 2
    radius = round(game.width * 0.085)
    outer = (game.width + 2 * bezel, game.height + 2 * bezel)

    glow = Image.new("RGBA", size, (0, 0, 0, 0))
    ImageDraw.Draw(glow).rounded_rectangle(
        (left - bezel, top + bezel * 2, left - bezel + outer[0], top + outer[1] + bezel * 2),
        radius + bezel, fill=(60, 32, 12, 150))
    canvas.alpha_composite(glow.filter(ImageFilter.GaussianBlur(width // 30)))

    frame = Image.new("RGBA", outer, (46, 28, 20, 255))
    canvas.paste(frame, (left - bezel, top), rounded(outer, radius + bezel))
    canvas.paste(game, (left, top + bezel), rounded(game.size, radius))
    return canvas.convert("RGB")


def main():
    premium = ROOT / "source" / "premium.png"
    art = Image.open(premium if premium.exists() else ROOT / "source" / "background.jpg").convert("RGB")
    for lang, column in (("en", 1), ("tr", 2)):
        out = ROOT / "appstore" / lang
        out.mkdir(parents=True, exist_ok=True)
        for device, size in DEVICES.items():
            for index, shot in enumerate(SHOTS, 1):
                raw = Image.open(ROOT / "raw_ios" / f"{device}_{lang}" / f"{shot[0]}.png").convert("RGB")
                compose(raw, *shot[column], art, size).save(out / f"{device}-{index}.png")
        print("written to", out)


if __name__ == "__main__":
    main()
