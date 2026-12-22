# -*- coding: utf-8 -*-
"""v0.3 补充素材：桂树（桂枝采集点）与 4 个异兽掉落物图标。运行：python Tools/generate_v03_extra.py"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image, ImageDraw
from generate_pixel_art import ART, PIXEL, new, rect, px, add_outline, save

ITEMS = os.path.join(ART, "Items")
PROPS = os.path.join(PIXEL, "Props")


def C(h, a=255):
    h = h.lstrip('#')
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def draw_osmanthus():
    """桂树：深绿树冠缀满金色桂花（招摇村药田旁，桂枝采集点）。"""
    img = new(36, 56); d = ImageDraw.Draw(img)
    trunk = (110, 78, 54, 255); trunk_d = (82, 58, 40, 255)
    rect(d, 15, 30, 20, 53, trunk)
    rect(d, 19, 30, 21, 53, trunk_d)
    d.line([(17, 52), (11, 55)], fill=trunk_d, width=2)
    d.line([(19, 52), (25, 55)], fill=trunk_d, width=2)
    d.line([(17, 38), (11, 32)], fill=trunk_d, width=2)
    for x, y, rx, ry, c in [(18, 20, 15, 13, (56, 104, 66, 255)), (8, 22, 8, 9, (48, 92, 60, 255)),
                            (28, 22, 8, 9, (48, 92, 60, 255)), (13, 12, 9, 8, (74, 126, 80, 255)),
                            (24, 12, 9, 8, (74, 126, 80, 255)), (18, 7, 9, 7, (88, 142, 90, 255))]:
        d.ellipse([x - rx, y - ry, x + rx, y + ry], fill=c)
    for x, y in [(7, 12), (13, 7), (18, 4), (24, 8), (30, 14), (11, 20), (17, 16), (23, 19),
                 (28, 22), (15, 26), (21, 25), (6, 19), (32, 19)]:
        d.ellipse([x, y, x + 2, y + 2], fill=(240, 200, 96, 255))
    for x, y in [(9, 10), (20, 10), (26, 16), (14, 22), (29, 18)]:
        px(d, x, y, (250, 226, 150, 255))
    return add_outline(img)


def icon_xingxingguo():
    """狌狌果：赤红野果，带青叶。"""
    im = Image.new('RGBA', (32, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.ellipse([7, 11, 23, 27], fill=C('#B8483A'))
    d.ellipse([10, 13, 20, 24], fill=C('#D8674E'))
    d.ellipse([11, 14, 15, 18], fill=C('#F09A7A'))
    d.line([(16, 12), (16, 6)], fill=C('#6E4A2E'), width=2)
    d.polygon([(16, 7), (24, 4), (22, 10), (16, 11)], fill=C('#5E8A4E'))
    d.line([(17, 7), (22, 6)], fill=C('#8AB26E'), width=1)
    d.ellipse([5, 14, 8, 17], fill=C('#B8483A'))  # 小果
    return add_outline(im)


def icon_lushu_mane():
    """鹿蜀鬃：赤白相间的鬃毛一束。"""
    im = Image.new('RGBA', (32, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    for x0, col, tip in ((9, '#B8433A', '#F2E2D0'), (14, '#D05A42', '#FBF0E2'), (19, '#B8433A', '#F2E2D0')):
        d.polygon([(x0 - 3, 27), (x0 + 3, 27), (x0 + 2, 12), (x0 - 1, 4), (x0 - 2, 13)], fill=C(col))
        d.polygon([(x0 - 1, 4), (x0 + 2, 12), (x0 - 1, 12), (x0 - 2, 13)], fill=C(tip))
    d.rectangle([6, 24, 22, 27], fill=C('#C89A4E'))
    d.rectangle([6, 24, 22, 25], fill=C('#E8C878'))
    return add_outline(im)


def icon_xuangui_shell():
    """旋龟甲：灰绿六边甲片。"""
    im = Image.new('RGBA', (32, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.polygon([(16, 4), (27, 10), (27, 22), (16, 28), (5, 22), (5, 10)], fill=C('#5E7A6E'))
    d.polygon([(16, 7), (24, 11), (24, 21), (16, 25), (8, 21), (8, 11)], fill=C('#7E9A8C'))
    d.polygon([(16, 11), (20, 13), (20, 19), (16, 21), (12, 19), (12, 13)], fill=C('#9EB8A8'))
    d.line([(16, 7), (16, 25)], fill=C('#4E6A5E'), width=1)
    d.line([(8, 11), (24, 21)], fill=C('#6A8A7C'), width=1)
    d.line([(24, 11), (8, 21)], fill=C('#6A8A7C'), width=1)
    return add_outline(im)


def icon_fox_tail():
    """九尾狐灵尾：莹莹生光的灵尾。"""
    im = Image.new('RGBA', (32, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    for x, y, rx, ry, col in ((9, 23, 6, 6, '#B88AA8'), (13, 19, 6, 6, '#D8A8C0'),
                              (17, 15, 6, 6, '#F0C8D8'), (21, 11, 5, 5, '#FBE8EC'),
                              (24, 8, 3, 3, '#FFF8EE')):
        d.ellipse([x - rx, y - ry, x + rx, y + ry], fill=C(col))
    d.line([(8, 24), (14, 22)], fill=C('#F2D48E'), width=1)
    for x, y in ((27, 5), (17, 7), (25, 17), (5, 15)):
        px(d, x, y, C('#F8DE9A'))
    return add_outline(im)


if __name__ == "__main__":
    save(draw_osmanthus(), PROPS, "osmanthus")
    save(icon_xingxingguo(), ITEMS, "CONS_XINGXINGGUO")
    save(icon_lushu_mane(), ITEMS, "MAT_LUSHU_MANE")
    save(icon_xuangui_shell(), ITEMS, "MAT_XUANGUI_SHELL")
    save(icon_fox_tail(), ITEMS, "MAT_FOX_TAIL")
    print("v0.3 extra art ok: osmanthus + 4 item icons")
