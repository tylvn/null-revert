"""Generate Steam Workshop preview images for Null Revert from the supplied Null card art."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
CARD = Path(r"C:\Users\xlium\.workbuddy-ai\clipboard-images\clipboard-2026-12-30T19-44-23-723Z-20f30764.webp")
OUT = ROOT / "workshop"
(OUT / "previews").mkdir(parents=True, exist_ok=True)

FONT_EN_BOLD = r"C:\Windows\Fonts\bahnschrift.ttf"
FONT_EN_HEAVY = r"C:\Windows\Fonts\impact.ttf"
FONT_CN_BOLD = r"C:\Windows\Fonts\msyhbd.ttc"
FONT_MONO = r"C:\Windows\Fonts\consolab.ttf"


def font(path, size):
    return ImageFont.truetype(path, size)


def gradient_bg(size):
    w, h = size
    img = Image.new("RGB", size)
    px = img.load()
    for y in range(h):
        ty = y / h
        for x in range(w):
            tx = x / w
            # dark indigo -> deep magenta -> teal corner glow
            r = int(14 + 42 * (1 - tx) * ty + 18 * tx * (1 - ty))
            g = int(18 + 12 * ty + 38 * tx * (1 - ty))
            b = int(38 + 48 * (1 - tx) * (1 - ty) + 26 * ty)
            px[x, y] = (min(r, 255), min(g, 255), min(b, 255))
    return img


def glow_layer(size, center, radius, color, alpha=90):
    layer = Image.new("RGBA", size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    x, y = center
    d.ellipse((x - radius, y - radius, x + radius, y + radius), fill=(*color, alpha))
    return layer.filter(ImageFilter.GaussianBlur(radius // 2))


def rounded_panel(draw, box, radius, fill, outline=None, width=2):
    draw.rounded_rectangle(box, radius=radius, fill=fill, outline=outline, width=width)


def draw_centered(draw, xy, text, fnt, fill, anchor="mm", stroke_width=0, stroke_fill=None):
    draw.text(xy, text, font=fnt, fill=fill, anchor=anchor,
              stroke_width=stroke_width, stroke_fill=stroke_fill)


def make_main():
    W, H = 1024, 1024
    img = gradient_bg((W, H)).convert("RGBA")
    img = Image.alpha_composite(img, glow_layer((W, H), (280, 540), 320, (124, 40, 168), 110))
    img = Image.alpha_composite(img, glow_layer((W, H), (860, 230), 260, (30, 180, 200), 80))

    d = ImageDraw.Draw(img)
    # outer teal frame echoing Null's card border
    rounded_panel(d, (20, 20, W - 20, H - 20), 28, (10, 14, 28, 130), (66, 214, 222, 210), 4)
    rounded_panel(d, (32, 32, W - 32, H - 32), 22, None, (28, 96, 122, 150), 2)

    # card art with soft glow/shadow
    card_w, card_h = 430, 536
    card_x, card_y = 62, 276
    card = Image.open(CARD).convert("RGBA").resize((card_w, card_h), Image.Resampling.LANCZOS)
    shadow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sd = ImageDraw.Draw(shadow)
    sd.rounded_rectangle((card_x, card_y, card_x + card_w, card_y + card_h), radius=24, fill=(0, 0, 0, 190))
    shadow = shadow.filter(ImageFilter.GaussianBlur(24))
    img = Image.alpha_composite(img, shadow)
    card_glow = glow_layer((W, H), (card_x + card_w // 2, card_y + card_h // 2), 240, (60, 210, 220), 65)
    img = Image.alpha_composite(img, card_glow)
    img.alpha_composite(card, (card_x, card_y))
    d = ImageDraw.Draw(img)

    # right column
    rx = 536
    right = W - 56
    d.text((rx, 118), "SLAY THE SPIRE 2  /  DEFECT", font=font(FONT_EN_BOLD, 24),
           fill=(110, 226, 232, 255))

    draw_centered(d, (rx, 215), "NULL", font(FONT_EN_HEAVY, 102),
                  (248, 250, 255, 255), anchor="lm", stroke_width=2, stroke_fill=(30, 150, 170, 255))
    draw_centered(d, (rx, 292), "REVERT", font(FONT_EN_HEAVY, 94),
                  (110, 232, 238, 255), anchor="lm", stroke_width=2, stroke_fill=(20, 80, 110, 255))
    d.text((rx, 332), "空值回调", font=font(FONT_CN_BOLD, 46), fill=(240, 200, 255, 255))

    d.line((rx, 404, right, 404), fill=(74, 196, 210, 180), width=3)

    # stat comparison cards
    def stat_box(y, label_en, label_cn, old, new, accent):
        rounded_panel(d, (rx, y, right, y + 116), 18, (14, 20, 40, 225), (*accent, 210), 3)
        d.text((rx + 18, y + 12), label_en, font=font(FONT_EN_BOLD, 21), fill=(160, 184, 206, 255))
        d.text((rx + 150, y + 11), label_cn, font=font(FONT_CN_BOLD, 21), fill=(160, 184, 206, 255))
        d.text((rx + 18, y + 52), old, font=font(FONT_EN_BOLD, 34), fill=(232, 120, 132, 255))
        d.text((rx + 156, y + 56), "→", font=font(FONT_CN_BOLD, 30), fill=(180, 206, 224, 255))
        d.text((rx + 206, y + 44), new, font=font(FONT_EN_HEAVY, 46), fill=(*accent, 255))

    stat_box(432, "BASE", "未升级", "1 Weak", "2 Weak", (108, 236, 232))
    stat_box(570, "UPGRADED", "升级后", "2 Weak", "3 Weak", (214, 148, 255))

    rounded_panel(d, (rx, 718, right, 818), 16, (18, 26, 48, 210), (80, 118, 150, 160), 2)
    d.text((rx + 18, 732), "In-place patch · No new card ID", font=font(FONT_EN_BOLD, 21),
           fill=(224, 232, 244, 255))
    d.text((rx + 18, 766), "All 17 languages · Standalone", font=font(FONT_EN_BOLD, 21),
           fill=(224, 232, 244, 255))

    d.text((rx, 880), "v0.115.0  ·  by Xia", font=font(FONT_MONO, 22), fill=(130, 162, 188, 255))
    d.line((70, 944, W - 70, 944), fill=(66, 150, 175, 120), width=2)
    draw_centered(d, (W // 2, 974), "NULL  ·  10 DMG  ·  2 WEAK  ·  CHANNEL 1 DARK",
                  font(FONT_EN_BOLD, 20), (168, 206, 220, 255))

    img.convert("RGB").save(OUT / "image.png", optimize=True)


def make_extra_preview():
    """Second preview: clean before/after comparison graphic."""
    W, H = 1280, 720
    img = gradient_bg((W, H)).convert("RGBA")
    img = Image.alpha_composite(img, glow_layer((W, H), (340, 360), 300, (140, 40, 170), 80))
    d = ImageDraw.Draw(img)
    rounded_panel(d, (18, 18, W - 18, H - 18), 26, (10, 14, 28, 120), (66, 214, 222, 200), 4)

    draw_centered(d, (W // 2, 96), "NULL REVERT · 空值回调", font(FONT_CN_BOLD, 54),
                  (245, 250, 255, 255))
    draw_centered(d, (W // 2, 152), "Vanilla vs Reverted  ·  原版 vs 回调", font(FONT_EN_BOLD, 26),
                  (112, 222, 230, 255))

    # two columns
    rounded_panel(d, (70, 210, 590, 640), 22, (30, 16, 40, 220), (220, 110, 130, 200), 3)
    rounded_panel(d, (690, 210, 1210, 640), 22, (12, 30, 48, 220), (92, 226, 226, 220), 3)
    draw_centered(d, (330, 260), "VANILLA  /  原版", font(FONT_EN_BOLD, 34), (240, 150, 160, 255))
    draw_centered(d, (950, 260), "REVERTED  /  回调后", font(FONT_EN_BOLD, 34), (118, 236, 232, 255))

    rows = [("Deal damage", "10 / 13+", "10 / 13+", False),
            ("Apply Weak", "1 / 2+", "2 / 3+", True),
            ("Channel Dark", "1", "1", False)]
    for i, (label, left, right, changed) in enumerate(rows):
        y = 330 + i * 96
        draw_centered(d, (330, y), label, font(FONT_EN_BOLD, 26), (200, 205, 220, 255))
        draw_centered(d, (330, y + 42), left, font(FONT_EN_HEAVY, 46),
                      (240, 140, 150, 255) if changed else (190, 200, 215, 255))
        draw_centered(d, (950, y), label, font(FONT_EN_BOLD, 26), (200, 205, 220, 255))
        draw_centered(d, (950, y + 42), right, font(FONT_EN_HEAVY, 46),
                      (108, 240, 234, 255) if changed else (190, 200, 215, 255))
        if changed:
            d.line((330, 190, 330, 610), fill=(0, 0, 0, 0), width=0)

    draw_centered(d, (640, 430), "→", font(FONT_CN_BOLD, 92), (250, 250, 255, 255))
    draw_centered(d, (W // 2, 682), "Directly patches the original card · No duplicate cards · All 17 languages",
                  font(FONT_EN_BOLD, 22), (160, 198, 216, 255))
    img.convert("RGB").save(OUT / "previews" / "01-before-after.png", optimize=True)


if __name__ == "__main__":
    make_main()
    make_extra_preview()
    for p in [OUT / "image.png", OUT / "previews" / "01-before-after.png"]:
        print(p.name, p.stat().st_size, "bytes")
