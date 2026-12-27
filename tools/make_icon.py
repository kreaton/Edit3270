"""Draws the Edit 3270 icon: a dark terminal screen with "32" in green and "70" in turquoise, in the
IBM 3270 font that comes with the app. Writes Edit3270/Assets/app.ico (every Windows size),
Edit3270/Assets/app.icns (for the Mac, with the wider margin icons have there) and tools/app-512.png. Needs Python with Pillow:  python tools/make_icon.py"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

S = 1024  # master canvas; each size is resampled from it
ROOT = Path(__file__).resolve().parent.parent
FRAME, SCREEN = (74, 84, 80), (5, 12, 8)
GREEN, TURQUOISE = (36, 216, 48), (88, 240, 240)


def draw():
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((32, 32, S - 32, S - 32), radius=190, fill=FRAME)
    d.rounded_rectangle((84, 84, S - 84, S - 84), radius=140, fill=SCREEN)
    font = ImageFont.truetype(str(ROOT / "Edit3270" / "Assets" / "3270-Regular.ttf"), 520)
    for text, y, colour in (("32", 330, GREEN), ("70", 694, TURQUOISE)):
        d.text((S / 2, y), text, font=font, fill=colour, anchor="mm", stroke_width=14, stroke_fill=colour)
    return img


if __name__ == "__main__":
    master = draw()
    master.resize((512, 512), Image.LANCZOS).save(ROOT / "tools" / "app-512.png")
    sizes = [16, 20, 24, 32, 40, 48, 64, 96, 128, 256]
    frames = [master.resize((n, n), Image.LANCZOS) for n in sizes]
    frames[-1].save(ROOT / "Edit3270" / "Assets" / "app.ico", sizes=[(n, n) for n in sizes],
                    append_images=frames[:-1])
    mac = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    mac.paste(master.resize((880, 880), Image.LANCZOS), (72, 72))
    mac.save(ROOT / "Edit3270" / "Assets" / "app.icns")
    print("Wrote app.ico, app.icns and tools/app-512.png")
