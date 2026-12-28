"""Icon and television banner of the reader. Usage: python tools/pictures.py   Needs Pillow. Copyright (c) 2026 Denis Miroshnikov, MIT License"""
from PIL import Image, ImageDraw, ImageFont, ImageFilter


def book(d, x, y, w, h):
    """An open book, the right page half turned."""
    m = x + w / 2
    d.rounded_rectangle((x - w * .04, y + h * .06, x + w * 1.04, y + h * 1.06), h * .06, fill=(120, 62, 30))
    d.polygon([(m, y + h * .08), (x, y), (x, y + h * .94), (m, y + h)], fill=(252, 244, 226)); d.polygon([(m, y + h * .08), (x + w, y), (x + w, y + h * .94), (m, y + h)], fill=(240, 222, 186))
    d.polygon([(m, y + h * .08), (m + w * .30, y - h * .12), (m + w * .36, y + h * .70), (m, y + h)], fill=(255, 251, 240)); d.line([(m, y + h * .08), (m, y + h)], fill=(150, 110, 70), width=max(2, int(w * .012)))
    for i in range(4):
        q = y + h * (.24 + .16 * i); d.line([(x + w * .07, q), (x + w * .42, q + h * .045)], fill=(190, 160, 120), width=max(2, int(h * .035)))


S = 4
i = Image.new('RGBA', (192 * S, 192 * S), (0, 0, 0, 0)); d = ImageDraw.Draw(i); d.rounded_rectangle((8 * S, 8 * S, 184 * S, 184 * S), 40 * S, fill=(181, 114, 47)); book(d, 34 * S, 62 * S, 124 * S, 78 * S); i.resize((192, 192), Image.LANCZOS).save('res/mipmap-xxhdpi/icon.png')
i = Image.new('RGB', (320 * S, 180 * S), (84, 58, 40)); d = ImageDraw.Draw(i); book(d, 24 * S, 52 * S, 120 * S, 76 * S); f = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 27 * S); d.text((160 * S, 74 * S), 'Листалка', font=f, fill=(255, 226, 174)); i.resize((320, 180), Image.LANCZOS).save('res/drawable-xhdpi/banner.png')
