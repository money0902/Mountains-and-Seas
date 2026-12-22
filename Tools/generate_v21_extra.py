# -*- coding: utf-8 -*-
"""v2.1 补充素材：4 种灵种作物的 3 阶段田间贴图 + 白玉桃图标。运行：python Tools/generate_v21_extra.py"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image, ImageDraw
from generate_pixel_art import ART, new, px, add_outline, save
import generate_v02_art as v02

ITEMS = os.path.join(ART, "Items")
FARM = os.path.join(v02.PIXEL, "Farm")


def C(h, a=255):
    h = h.lstrip('#')
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


# key: (果色, 果高光, 叶色, 叶亮色, 类型) —— 沿用 v02 的 draw_crop
EXTRA_CROPS = {
    "ZHUYU":   ((92, 186, 164, 255), (176, 240, 216, 255), (66, 128, 92, 255), (112, 178, 128, 255), "flower"),
    "YAOCAO":  ((210, 92, 136, 255), (250, 168, 194, 255), (70, 132, 96, 255), (118, 180, 134, 255), "berry"),
    "ZHUCAO":  ((200, 60, 52, 255), (244, 122, 96, 255), (142, 120, 74, 255), (196, 164, 98, 255), "grain"),
    "SHATANG": ((228, 108, 70, 255), (252, 176, 122, 255), (62, 124, 86, 255), (110, 174, 124, 255), "bush"),
}


def icon_baiyutao():
    """白玉桃：莹白透粉的仙桃，配一片青叶。"""
    im = Image.new('RGBA', (32, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.ellipse([6, 12, 25, 28], fill=C('#E8E2D2'))
    d.ellipse([8, 12, 23, 26], fill=C('#F8F4EA'))
    d.ellipse([13, 13, 22, 25], fill=C('#F2C8C0'))
    d.ellipse([10, 14, 15, 19], fill=C('#FFFFFF'))
    d.line([(16, 8), (16, 14)], fill=C('#6E4A2E'), width=2)
    d.polygon([(16, 9), (25, 5), (23, 12), (16, 13)], fill=C('#5E8A4E'))
    d.line([(17, 9), (23, 7)], fill=C('#8AB26E'), width=1)
    d.ellipse([8, 22, 12, 26], fill=C('#EADFD0'))
    for x, y in ((7, 9), (26, 16), (4, 18)):
        px(d, x, y, C('#F8E6A8'))
    return add_outline(im)


if __name__ == "__main__":
    for k, st in EXTRA_CROPS.items():
        v02.CROP_STYLE[k] = st
    for k in EXTRA_CROPS:
        for stage in (0, 1, 2):
            save(v02.draw_crop(k, stage), FARM, "crop_%s_%d" % (k, stage))
    save(icon_baiyutao(), ITEMS, "CONS_BAIYUTAO")
    print("v21 art ok")
