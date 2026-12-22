# -*- coding: utf-8 -*-
"""
v0.2 新增美术：归庐家具、农田地块与 10 种作物 3 阶段、木箱图标、心形与地图标记。
运行：python Tools/generate_v02_art.py
"""
from __future__ import annotations
import os
from PIL import Image, ImageDraw
from generate_pixel_art import (
    ROOT, ART, PIXEL, UI, new, rect, px, add_outline, save, shade, tint,
    INK, GOLD, GOLD_LIGHT, PARCHMENT, PARCHMENT_DARK, VERMILION, RED_SEAL,
)

PROPS = os.path.join(PIXEL, "Props")
FARM = os.path.join(PIXEL, "Farm")
ITEMS = os.path.join(ART, "Items")
os.makedirs(FARM, exist_ok=True)

WOOD = (140, 98, 62, 255); WOOD_D = (94, 64, 42, 255); WOOD_L = (188, 146, 100, 255)
RED = (176, 68, 54, 255); RED_D = (126, 46, 38, 255)
GREEN = (88, 140, 74, 255); GREEN_L = (136, 182, 96, 255); GREEN_D = (58, 96, 58, 255)
SOIL = (132, 88, 58, 255); SOIL_D = (98, 64, 42, 255); SOIL_L = (158, 110, 72, 255)
SOIL_WET = (96, 66, 46, 255); SOIL_WET_D = (72, 48, 34, 255); SOIL_WET_L = (118, 86, 62, 255)


# ============================================================ 家具
def draw_rug():
    img = new(96, 56); d = ImageDraw.Draw(img)
    rect(d, 2, 4, 94, 52, (150, 72, 60, 255))
    rect(d, 6, 8, 90, 48, (196, 156, 94, 255))
    rect(d, 10, 11, 86, 45, (110, 84, 78, 255))
    rect(d, 14, 14, 82, 42, (168, 92, 72, 255))
    # 云纹
    for cx, cy in ((30, 28), (66, 28), (48, 28)):
        d.ellipse([cx - 12, cy - 7, cx + 12, cy + 7], outline=(220, 190, 130, 255), width=2)
        d.ellipse([cx - 5, cy - 3, cx + 5, cy + 3], fill=(220, 190, 130, 255))
    for x in range(6, 92, 6):
        px(d, x, 2, (210, 174, 108, 255)); px(d, x, 53, (210, 174, 108, 255))
    return add_outline(img, (60, 40, 30, 255))


def draw_chair():
    img = new(26, 34); d = ImageDraw.Draw(img)
    rect(d, 5, 2, 21, 18, WOOD_L)
    rect(d, 8, 5, 18, 13, (214, 176, 124, 255))
    rect(d, 4, 16, 22, 22, WOOD)
    rect(d, 4, 22, 7, 32, WOOD_D); rect(d, 19, 22, 22, 32, WOOD_D)
    rect(d, 4, 2, 7, 18, WOOD_D); rect(d, 19, 2, 22, 18, WOOD_D)
    return add_outline(img)


def draw_stool():
    img = new(22, 22); d = ImageDraw.Draw(img)
    d.ellipse([3, 3, 19, 13], fill=WOOD_L, outline=(90, 62, 42, 255))
    d.ellipse([6, 5, 16, 10], fill=(210, 172, 118, 255))
    rect(d, 5, 10, 8, 20, WOOD_D); rect(d, 14, 10, 17, 20, WOOD_D)
    rect(d, 8, 16, 14, 18, WOOD)
    return add_outline(img)


def draw_screen():
    img = new(62, 76); d = ImageDraw.Draw(img)
    for i, x0 in enumerate((3, 23, 43)):
        rect(d, x0, 6, x0 + 16, 72, (116, 78, 52, 255))
        rect(d, x0 + 2, 9, x0 + 14, 68, (236, 226, 202, 255))
        rect(d, x0 + 2, 62, x0 + 14, 68, (206, 190, 160, 255))
        if i == 1:
            # 墨竹
            d.line([(x0 + 8, 58), (x0 + 7, 22)], fill=(70, 84, 70, 255), width=2)
            for yy, dx in ((24, -4), (32, 4), (40, -4), (48, 4)):
                d.line([(x0 + 7, yy), (x0 + 7 + dx, yy - 4)], fill=(86, 110, 80, 255))
        elif i == 0:
            d.ellipse([x0 + 4, 34, x0 + 12, 48], fill=(196, 86, 70, 255))
            d.line([(x0 + 8, 48), (x0 + 8, 56)], fill=(90, 70, 50, 255))
        else:
            for yy in (28, 38, 48):
                d.line([(x0 + 4, yy), (x0 + 12, yy + 2)], fill=(112, 98, 84, 255))
    rect(d, 2, 3, 60, 8, WOOD_L); rect(d, 2, 70, 60, 74, WOOD_D)
    return add_outline(img)


def draw_plant_pot():
    img = new(30, 44); d = ImageDraw.Draw(img)
    # 叶
    for (x0, y0, x1, y1, c) in ((15, 22, 5, 6, GREEN), (15, 20, 24, 5, GREEN_L), (15, 18, 15, 3, GREEN_L),
                                (14, 24, 3, 14, GREEN_D), (16, 24, 27, 13, GREEN)):
        d.polygon([(x0, y0), (x1, y1), ((x0 + x1) // 2 + 3, y0 - 3)], fill=c)
    # 盆
    d.polygon([(5, 24), (25, 24), (22, 42), (8, 42)], fill=(176, 96, 72, 255))
    rect(d, 4, 22, 26, 27, (206, 124, 92, 255))
    rect(d, 8, 34, 22, 37, (140, 72, 56, 255))
    return add_outline(img)


def draw_stove():
    img = new(60, 46); d = ImageDraw.Draw(img)
    # 灶台
    rect(d, 5, 18, 55, 42, (176, 168, 152, 255))
    rect(d, 5, 15, 55, 21, (208, 200, 182, 255))
    rect(d, 5, 38, 55, 43, (124, 116, 102, 255))
    rect(d, 12, 26, 26, 37, (64, 54, 48, 255))
    # 灶火
    d.polygon([(15, 36), (19, 29), (23, 36)], fill=(224, 132, 62, 255))
    d.polygon([(18, 36), (19, 32), (21, 36)], fill=(244, 206, 110, 255))
    # 锅
    d.ellipse([30, 6, 54, 20], fill=(70, 66, 64, 255))
    d.ellipse([32, 8, 52, 17], fill=(104, 98, 92, 255))
    d.ellipse([35, 9, 49, 15], fill=(226, 214, 186, 255))
    rect(d, 30, 13, 54, 18, (58, 54, 52, 255))
    # 蒸汽
    px(d, 39, 4, (236, 232, 220, 255)); px(d, 44, 3, (236, 232, 220, 255)); px(d, 42, 6, (236, 232, 220, 255))
    return add_outline(img)


def draw_wall_scroll():
    img = new(36, 64); d = ImageDraw.Draw(img)
    rect(d, 3, 4, 33, 9, WOOD_D); rect(d, 3, 54, 33, 59, WOOD_D)
    rect(d, 6, 8, 30, 56, (238, 230, 208, 255))
    rect(d, 6, 8, 30, 11, (212, 198, 168, 255)); rect(d, 6, 52, 30, 56, (212, 198, 168, 255))
    # 山水：远山 + 日
    d.ellipse([21, 14, 27, 20], fill=(192, 78, 62, 255))
    d.polygon([(8, 44), (16, 27), (21, 36), (25, 30), (30, 44)], fill=(96, 108, 104, 255))
    d.polygon([(8, 46), (14, 36), (19, 42), (24, 36), (30, 46)], fill=(72, 86, 84, 255))
    d.line([(9, 48), (29, 48)], fill=(140, 148, 140, 255))
    for yy in (12, 50):
        d.line([(24, yy), (25, yy + 2)], fill=(160, 60, 48, 255))
    return add_outline(img)


def draw_rice_jar():
    img = new(28, 34); d = ImageDraw.Draw(img)
    d.ellipse([4, 8, 24, 32], fill=(112, 84, 66, 255))
    rect(d, 6, 10, 22, 28, (134, 102, 80, 255))
    d.ellipse([5, 12, 23, 30], fill=(146, 112, 86, 255))
    rect(d, 8, 5, 20, 11, (176, 70, 56, 255))
    d.ellipse([9, 3, 19, 9], fill=(198, 90, 70, 255))
    rect(d, 11, 16, 17, 26, (232, 220, 192, 255))
    d.line([(13, 19), (15, 23)], fill=(90, 70, 56, 255)); d.line([(15, 19), (13, 23)], fill=(90, 70, 56, 255))
    return add_outline(img)


def generate_furniture():
    props = {
        "rug": draw_rug(), "chair": draw_chair(), "stool": draw_stool(), "screen": draw_screen(),
        "plant_pot": draw_plant_pot(), "stove": draw_stove(), "wall_scroll": draw_wall_scroll(),
        "rice_jar": draw_rice_jar(),
    }
    for name, img in props.items():
        save(img, PROPS, name)
    return props


# ============================================================ 农田
def tile(wet=False):
    img = new(16, 16); d = ImageDraw.Draw(img)
    base = SOIL_WET if wet else SOIL
    dark = SOIL_WET_D if wet else SOIL_D
    light = SOIL_WET_L if wet else SOIL_L
    d.rectangle([0, 0, 15, 15], fill=base)
    # 四边略深 + 两道垄沟 + 土粒
    for x in range(16):
        px(d, x, 0, light if not wet else dark); px(d, x, 15, dark)
        if x % 2 == 0:
            px(d, x, 2, dark); px(d, x, 3, dark)
            px(d, x, 7, dark); px(d, x, 8, dark)
            px(d, x, 12, dark); px(d, x, 13, dark)
    for (x, y) in ((3, 1), (9, 1), (13, 4), (5, 6), (11, 9), (2, 11), (8, 14), (14, 13)):
        px(d, x, y, light)
    if wet:
        for (x, y) in ((4, 5), (12, 6), (7, 10), (2, 13), (13, 11)):
            px(d, x, y, (156, 190, 210, 255))
        for (x, y) in ((1, 1), (14, 1), (15, 14)):
            px(d, x, y, dark)
    # 边框微深
    for i in range(16):
        px(d, 0, i, dark); px(d, 15, i, dark)
    return img


CROP_STYLE = {
    # key: (果色, 果高光, 叶色, 叶亮色, 类型)
    "RADISH":   ((214, 86, 104, 255), (246, 150, 160, 255), GREEN, GREEN_L, "root"),
    "POTATO":   ((196, 160, 104, 255), (232, 200, 140, 255), GREEN, GREEN_L, "bush"),
    "GREENS":   ((132, 178, 96, 255), (176, 212, 124, 255), GREEN, GREEN_L, "leaf"),
    "CORN":     ((240, 208, 92, 255), (252, 236, 150, 255), GREEN, GREEN_L, "tall"),
    "TOMATO":   ((214, 72, 56, 255), (246, 118, 92, 255), GREEN, GREEN_L, "vine"),
    "PUMPKIN":  ((232, 132, 48, 255), (250, 176, 88, 255), GREEN, GREEN_L, "ground"),
    "STRAWBERRY": ((222, 64, 70, 255), (250, 126, 122, 255), GREEN, GREEN_L, "berry"),
    "WHEAT":    ((224, 186, 92, 255), (246, 220, 134, 255), (166, 158, 82, 255), (206, 196, 112, 255), "grain"),
    "SUNFLOWER": ((246, 202, 62, 255), (255, 232, 130, 255), GREEN, GREEN_L, "flower"),
    "BLUEBERRY": ((80, 110, 196, 255), (138, 166, 236, 255), GREEN, GREEN_D, "berry"),
}
CROP_KEYS = list(CROP_STYLE.keys())


def draw_crop(key, stage):
    fruit, fruit_l, leaf, leaf_l, kind = CROP_STYLE[key]
    img = new(16, 16); d = ImageDraw.Draw(img)
    stem = (86, 122, 68, 255) if kind not in ("grain",) else (150, 140, 76, 255)

    def leaf_blob(x, y, w, h, c):
        d.ellipse([x, y, x + w, y + h], fill=c)

    if stage == 0:
        # 幼苗：两片子叶
        d.rectangle([7, 11, 8, 14], fill=stem)
        leaf_blob(4, 8, 4, 4, leaf_l); leaf_blob(8, 8, 4, 4, leaf)
        px(d, 7, 7, leaf_l); px(d, 8, 7, leaf)
        # 少量土粒
        px(d, 5, 14, SOIL_D); px(d, 10, 14, SOIL_D)
        return img

    if stage == 1:
        # 成株：株形长高、有叶，未结果
        d.rectangle([7, 7, 8, 14], fill=stem)
        if kind == "tall":
            d.rectangle([7, 4, 8, 14], fill=stem)
            for y in (5, 8, 11):
                d.line([(8, y), (12, y - 2)], fill=leaf_l); d.line([(7, y), (3, y - 2)], fill=leaf)
        elif kind == "grain":
            for x in (4, 7, 10, 13):
                d.line([(x, 14), (x - 1, 6)], fill=stem)
                px(d, x - 1, 6, leaf_l)
        elif kind == "flower":
            d.rectangle([7, 3, 8, 14], fill=stem)
            leaf_blob(3, 8, 5, 4, leaf); leaf_blob(9, 7, 5, 4, leaf_l)
            d.ellipse([6, 1, 9, 4], fill=leaf_l)
        else:
            leaf_blob(3, 7, 5, 5, leaf); leaf_blob(8, 7, 5, 5, leaf_l)
            leaf_blob(5, 4, 6, 5, leaf_l)
            if kind == "bush":
                leaf_blob(2, 10, 4, 4, leaf); leaf_blob(10, 10, 4, 4, leaf)
        return img

    # stage 2 成熟
    if kind == "root":
        # 萝卜：叶丛 + 露出的红色根
        leaf_blob(4, 4, 4, 6, leaf); leaf_blob(8, 4, 4, 6, leaf_l); leaf_blob(6, 2, 4, 5, leaf_l)
        d.ellipse([5, 9, 10, 14], fill=fruit); px(d, 6, 10, fruit_l); px(d, 7, 12, fruit_l)
        px(d, 7, 14, (246, 240, 226, 255))
    elif kind == "bush":
        leaf_blob(2, 6, 6, 6, leaf); leaf_blob(8, 6, 6, 6, leaf_l); leaf_blob(5, 3, 6, 6, leaf_l)
        for (x, y) in ((4, 8), (10, 9), (7, 12)):
            d.ellipse([x, y, x + 3, y + 2], fill=fruit); px(d, x + 1, y, fruit_l)
    elif kind == "leaf":
        for (x, y, w, h, c) in ((2, 8, 5, 6, leaf), (9, 8, 5, 6, leaf), (5, 5, 6, 6, leaf_l), (3, 4, 5, 5, leaf_l), (9, 4, 4, 5, leaf)):
            d.ellipse([x, y, x + w, y + h], fill=c)
        d.line([(8, 6), (8, 13)], fill=leaf_l)
        px(d, 7, 9, (206, 224, 150, 255)); px(d, 9, 7, (206, 224, 150, 255))
    elif kind == "tall":
        d.rectangle([7, 2, 8, 14], fill=stem)
        d.line([(8, 6), (12, 4)], fill=leaf_l); d.line([(7, 9), (3, 7)], fill=leaf); d.line([(8, 11), (12, 9)], fill=leaf_l)
        d.ellipse([9, 4, 12, 10], fill=fruit); px(d, 10, 5, fruit_l); px(d, 10, 7, fruit_l)
        px(d, 10, 2, (250, 230, 150, 255))
    elif kind == "vine":
        d.rectangle([7, 6, 8, 14], fill=stem)
        leaf_blob(2, 6, 5, 4, leaf); leaf_blob(9, 5, 5, 4, leaf_l); leaf_blob(4, 2, 5, 4, leaf_l)
        d.ellipse([3, 9, 7, 13], fill=fruit); px(d, 4, 10, fruit_l)
        d.ellipse([9, 9, 13, 13], fill=fruit); px(d, 10, 10, fruit_l)
        px(d, 8, 6, (70, 110, 60, 255))
    elif kind == "ground":
        leaf_blob(6, 3, 5, 5, leaf); leaf_blob(3, 6, 4, 4, leaf); leaf_blob(10, 6, 4, 4, leaf_l)
        d.ellipse([3, 7, 13, 14], fill=fruit); d.ellipse([5, 8, 9, 12], fill=fruit_l)
        d.line([(8, 8), (8, 13)], fill=shade(fruit, 0.8)); d.line([(11, 9), (11, 13)], fill=shade(fruit, 0.8))
        px(d, 8, 4, (100, 140, 70, 255)); px(d, 9, 3, (120, 160, 80, 255))
    elif kind == "berry":
        leaf_blob(3, 4, 5, 5, leaf); leaf_blob(8, 4, 5, 5, leaf_l); leaf_blob(6, 2, 4, 4, leaf_l)
        # 垂下的果实
        d.rectangle([7, 8, 8, 11], fill=stem)
        for (x, y) in ((3, 9), (9, 10), (6, 11)):
            d.ellipse([x, y, x + 3, y + 4], fill=fruit); px(d, x + 1, y + 1, fruit_l); px(d, x + 2, y + 1, fruit_l)
        # 叶下小果
        d.ellipse([10, 9, 13, 12], fill=fruit)
    elif kind == "grain":
        for x in (3, 6, 9, 12):
            d.line([(x, 14), (x - 1, 4)], fill=stem)
            for y in (4, 6, 8):
                px(d, x - 1, y, fruit); px(d, x, y + 1, fruit_l)
            px(d, x - 1, 3, fruit_l)
    elif kind == "flower":
        d.rectangle([7, 4, 8, 14], fill=stem)
        leaf_blob(3, 8, 5, 4, leaf); leaf_blob(9, 7, 5, 4, leaf_l); leaf_blob(10, 10, 4, 4, leaf)
        # 花盘
        d.ellipse([4, 1, 12, 9], fill=fruit)
        d.ellipse([6, 3, 10, 7], fill=(110, 76, 44, 255))
        for (x, y) in ((5, 2), (10, 2), (4, 5), (11, 5), (7, 1), (8, 8)):
            px(d, x, y, fruit_l)
    return img


def generate_farm():
    save(tile(False), FARM, "tile_tilled")
    save(tile(True), FARM, "tile_wet")
    for key in CROP_KEYS:
        for st in (0, 1, 2):
            save(draw_crop(key, st), FARM, "crop_%s_%d" % (key, st))


# ============================================================ 图标
def draw_item_chest():
    img = new(24, 24); d = ImageDraw.Draw(img)
    rect(d, 3, 8, 21, 20, WOOD)
    rect(d, 3, 6, 21, 10, WOOD_L)
    rect(d, 3, 13, 21, 14, WOOD_D)
    rect(d, 3, 19, 21, 21, WOOD_D)
    rect(d, 5, 8, 7, 20, (190, 150, 96, 255)); rect(d, 17, 8, 19, 20, (190, 150, 96, 255))
    rect(d, 10, 10, 14, 15, (214, 184, 112, 255)); px(d, 12, 12, (70, 52, 38, 255)); px(d, 12, 13, (70, 52, 38, 255))
    return add_outline(img)


def draw_hearts():
    def heart(full):
        img = new(20, 18); d = ImageDraw.Draw(img)
        c = (206, 64, 58, 255) if full else (196, 186, 168, 255)
        hi = (246, 134, 122, 255) if full else (228, 220, 204, 255)
        edge = (110, 34, 30, 255) if full else (120, 108, 92, 255)
        d.ellipse([2, 3, 10, 11], fill=c); d.ellipse([10, 3, 18, 11], fill=c)
        d.polygon([(2, 8), (18, 8), (10, 17)], fill=c)
        px(d, 5, 5, hi); px(d, 6, 5, hi); px(d, 5, 6, hi)
        return add_outline(img, edge)
    save(heart(True), UI, "heart_full")
    save(heart(False), UI, "heart_empty")


def draw_markers():
    import math
    img = new(22, 22); d = ImageDraw.Draw(img)
    d.ellipse([4, 4, 18, 18], fill=(196, 62, 46, 255), outline=(250, 240, 220, 255), width=2)
    d.ellipse([8, 8, 14, 14], fill=(255, 236, 190, 255))
    save(add_outline(img, INK), UI, "marker_player")
    img = new(14, 14); d = ImageDraw.Draw(img)
    d.ellipse([2, 2, 12, 12], fill=(232, 196, 110, 255), outline=INK)
    px(d, 6, 5, (255, 244, 214, 255)); px(d, 7, 5, (255, 244, 214, 255))
    save(img, UI, "marker_poi")


def main():
    generate_furniture()
    generate_farm()
    save(draw_item_chest(), ITEMS, "CRAFT_CHEST")
    draw_hearts()
    draw_markers()
    # 预览图（仅临时目录）
    prev_dir = os.path.join(os.environ.get("TEMP", "/tmp"), "shanhai_preview")
    os.makedirs(prev_dir, exist_ok=True)
    sheet = Image.new("RGBA", (16 * 10 * 3 + 40, 16 * 2 + 80), (118, 160, 86, 255))
    for i, k in enumerate(CROP_KEYS):
        for st in (0, 1, 2):
            c = draw_crop(k, st).resize((48, 48), Image.NEAREST)
            sheet.alpha_composite(c, (i * 48, st * 0))
    # 分行看阶段：重排
    sheet = Image.new("RGBA", (10 * 50 + 10, 3 * 50 + 10), (118, 160, 86, 255))
    for i, k in enumerate(CROP_KEYS):
        for st in (0, 1, 2):
            c = draw_crop(k, st).resize((48, 48), Image.NEAREST)
            sheet.alpha_composite(c, (5 + i * 50, 5 + st * 48))
    sheet.resize((sheet.width * 2, sheet.height * 2), Image.NEAREST).save(os.path.join(prev_dir, "crops_preview.png"))
    fsheet = Image.new("RGBA", (560, 180), (236, 226, 200, 255))
    x = 10
    for nm, im in generate_furniture().items():
        im2 = im.resize((im.width * 2, im.height * 2), Image.NEAREST)
        if x + im2.width > 550:
            break
        fsheet.alpha_composite(im2, (x, 10)); x += im2.width + 12
    fsheet.save(os.path.join(prev_dir, "furn_preview.png"))
    print("v0.2 art done:", len(CROP_KEYS), "crops x3 stages, 8 props, icons")


if __name__ == "__main__":
    main()
