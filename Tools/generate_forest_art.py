# -*- coding: utf-8 -*-
"""
山海经录 · 青丘林（森林地图）素材生成器
运行：python Tools/generate_forest_art.py
输出：
  Assets/Resources/Art/Pixel/Ground/forest_ground.png   （768×512 像素 = 48×32 世界单位）
  Assets/Resources/Art/Pixel/Props/  树/树桩/倒木/蘑菇/蕨草/遗迹石柱/石台/花
  Assets/Resources/Art/UI/title_forest.png
风格与 generate_world_art.py 保持一致（16 PPU 像素风、墨色描边）。
"""
from __future__ import annotations
import os, math, random
from PIL import Image, ImageDraw, ImageFilter

from generate_pixel_art import ROOT, PIXEL, UI, add_outline, new, rect, px, save, shade, tint, INK, GOLD, GOLD_LIGHT
from generate_world_art import (
    draw_path, draw_flower, draw_grass_tuft, draw_tree_oak, draw_tree_pine, draw_bush,
    PATH, PATH_D, PATH_L, STONE, STONE_D, STONE_L, WATER, WATER_D, WATER_L, SAND,
    WOOD, WOOD_D, WOOD_L, FONT_TITLE, FONT_SONG, fnt, text_layer,
)

FW, FH = 1408, 896   # 88×56 世界单位（16 像素/单位），中心 = 世界 (0,0)
F_GRASS = (84, 130, 70, 255)
F_GRASS_D = (70, 112, 58, 255)
F_GRASS_L = (102, 150, 80, 255)
F_GRASS_Y = (124, 168, 92, 255)
F_MOSS = (62, 104, 62, 255)
F_LEAF = (150, 110, 66, 255)
F_LEAF_D = (118, 82, 50, 255)
F_LEAF_R = (158, 86, 58, 255)


# ---------------------------------------------------------------- 地面
def draw_forest_ground():
    """青丘林地面（88×56 世界单位）：像素 (704,448) 对应世界 (0,0)。"""
    img = Image.new("RGBA", (FW, FH), F_GRASS)
    d = ImageDraw.Draw(img)
    rnd = random.Random(20261222)

    def fx(x):
        return int(704 + x * 16)

    def fy(y):
        return int(448 - y * 16)

    # 大块深浅草地 / 苔藓
    for _ in range(110):
        x = rnd.randrange(FW); y = rnd.randrange(FH)
        rx = rnd.randrange(26, 120); ry = rnd.randrange(14, 60)
        d.ellipse([x - rx, y - ry, x + rx, y + ry],
                  fill=rnd.choice([F_GRASS_D, F_MOSS, (92, 138, 76, 255), (78, 122, 66, 255)]))

    # 细碎草叶噪点
    for _ in range(7600):
        x = rnd.randrange(FW); y = rnd.randrange(FH)
        c = rnd.choice([F_GRASS_D, F_GRASS_L, F_GRASS_Y, (60, 100, 56, 255), F_MOSS])
        w = rnd.choice([1, 1, 1, 2, 2, 3]); h = rnd.choice([1, 1, 2])
        d.rectangle([x, y, x + w - 1, y + h - 1], fill=c)

    # 落叶
    for _ in range(760):
        x = rnd.randrange(FW); y = rnd.randrange(FH)
        c = rnd.choice([F_LEAF, F_LEAF_D, F_LEAF_R, (176, 132, 78, 255), (134, 96, 60, 255)])
        d.rectangle([x, y, x + rnd.choice([1, 2, 2, 3]), y + 1], fill=c)

    PATH_COL = dict(base=(176, 146, 100, 255), edge=(140, 112, 76, 255), light=(204, 178, 130, 255))
    # 主路：西侧入口 (-42,-9.5) → 中央石圈 (0,0.9) → 东北古树空地 (20,14)
    draw_path(d, [(0, fy(-9.5)), (fx(-36), fy(-9.4)), (fx(-28), fy(-8.2)), (fx(-20), fy(-5.6)),
                  (fx(-12), fy(-2.6)), (fx(-5), fy(0.0)), (fx(0), fy(0.9))], 30, seed=21, **PATH_COL)
    draw_path(d, [(fx(2), fy(1.0)), (fx(6), fy(4.0)), (fx(11), fy(7.4)), (fx(16), fy(10.4)),
                  (fx(20), fy(13.6))], 24, seed=22, **PATH_COL)
    # 中央 → 西北池塘畔 (-24,18)
    draw_path(d, [(fx(-2), fy(2.4)), (fx(-7), fy(6.4)), (fx(-14), fy(10.4)), (fx(-20), fy(14.4)),
                  (fx(-24), fy(16.2))], 20, seed=23, **PATH_COL)
    # 中央 → 东南迷谷林 (22,-14)
    draw_path(d, [(fx(3), fy(-0.6)), (fx(10), fy(-4.4)), (fx(16), fy(-9.0)), (fx(21), fy(-13.0))], 22, seed=24, **PATH_COL)
    # 中央 → 南溪石滩 (0,-20)
    draw_path(d, [(fx(0), fy(-1.0)), (fx(-1), fy(-7.0)), (fx(0.6), fy(-13.0)), (fx(0), fy(-18.4))], 22, seed=25, **PATH_COL)
    # 中央 → 西南狐祠 (-26,-14)
    draw_path(d, [(fx(-4), fy(-1.6)), (fx(-11), fy(-5.4)), (fx(-19), fy(-10.4)), (fx(-25), fy(-13.4))], 20, seed=26, **PATH_COL)

    def clearing(cx, cy, rx, ry, inner=(120, 132, 98, 255)):
        d.ellipse([cx - rx - 14, cy - ry - 10, cx + rx + 14, cy + ry + 10], fill=(96, 120, 78, 255))
        d.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=inner)

    # ---------------- 中央石圈遗迹 (0, 0.9) ----------------
    cx, cy = fx(0), fy(0.9)
    d.ellipse([cx - 128, cy - 86, cx + 128, cy + 86], fill=(96, 120, 78, 255))
    d.ellipse([cx - 112, cy - 74, cx + 112, cy + 74], fill=(120, 132, 98, 255))
    d.ellipse([cx - 92, cy - 60, cx + 92, cy + 60], fill=STONE_D)
    d.ellipse([cx - 84, cy - 54, cx + 84, cy + 54], fill=STONE)
    for _ in range(360):
        a = rnd.random() * math.tau; r = math.sqrt(rnd.random())
        x = cx + math.cos(a) * r * 80; y = cy + math.sin(a) * r * 50
        d.rounded_rectangle([x, y, x + rnd.choice([3, 4, 5, 6]), y + rnd.choice([2, 3, 4])], radius=1,
                            fill=rnd.choice([STONE_L, STONE, STONE_D]))
    for _ in range(54):
        a = rnd.random() * math.tau; r = 0.45 + 0.55 * rnd.random()
        x = cx + math.cos(a) * r * 78; y = cy + math.sin(a) * r * 48
        d.ellipse([x, y, x + rnd.choice([4, 6, 8]), y + rnd.choice([2, 3, 4])], fill=(92, 136, 82, 255))
    d.ellipse([cx - 92, cy - 60, cx + 92, cy + 60], outline=(110, 104, 90, 255), width=2)

    # ---------------- 东北古树空地 (20,14) ----------------
    sx, sy = fx(20), fy(14)
    clearing(sx, sy, 100, 66)
    for _ in range(100):
        a = rnd.random() * math.tau; r = math.sqrt(rnd.random())
        x = sx + math.cos(a) * r * 88; y = sy + math.sin(a) * r * 54
        d.rectangle([x, y, x + rnd.choice([2, 3]), y + 1], fill=rnd.choice([STONE_L, STONE, (118, 138, 92, 255)]))

    # ---------------- 西北池塘 (-24,18) ----------------
    px_, py_ = fx(-24), fy(18)
    d.ellipse([px_ - 146, py_ - 100, px_ + 146, py_ + 100], fill=(70, 108, 64, 255))
    d.ellipse([px_ - 134, py_ - 88, px_ + 134, py_ + 88], fill=SAND)
    d.ellipse([px_ - 122, py_ - 78, px_ + 122, py_ + 78], fill=WATER_D)
    d.ellipse([px_ - 112, py_ - 70, px_ + 112, py_ + 70], fill=(64, 124, 132, 255))
    d.ellipse([px_ - 96, py_ - 54, px_ + 82, py_ + 26], fill=(86, 150, 156, 255))
    for _ in range(34):
        x = rnd.randint(px_ - 96, px_ + 84); y = rnd.randint(py_ - 54, py_ + 52)
        w = rnd.randint(8, 26)
        d.arc([x, y, x + w, y + 6], 200, 340, fill=WATER_L)
    for lx, ly in [(px_ - 58, py_ - 12), (px_ + 34, py_ + 12), (px_ - 10, py_ + 34), (px_ + 62, py_ - 30)]:
        d.ellipse([lx - 11, ly - 6, lx + 11, ly + 6], fill=(72, 126, 80, 255))
        d.line([(lx, ly), (lx + 6, ly - 5)], fill=(100, 160, 96, 255))
        px(d, lx + 3, ly - 3, (232, 190, 210, 255))
    for rx_, ry_ in [(px_ - 138, py_ + 26), (px_ - 124, py_ + 44), (px_ + 128, py_ - 22), (px_ + 136, py_ - 40),
                     (px_ - 86, py_ - 84), (px_ + 74, py_ - 86), (px_ - 50, py_ + 86), (px_ + 98, py_ + 76)]:
        d.line([(rx_, ry_), (rx_ - 1, ry_ - 16)], fill=(88, 130, 66, 255))
        d.ellipse([rx_ - 2, ry_ - 20, rx_ + 1, ry_ - 15], fill=(146, 116, 64, 255))

    # ---------------- 东南迷谷林 (22,-14) ----------------
    mx, my = fx(22), fy(-14)
    d.ellipse([mx - 210, my - 140, mx + 210, my + 140], fill=(72, 116, 80, 255))
    d.ellipse([mx - 190, my - 124, mx + 190, my + 124], fill=(84, 128, 92, 255))
    for _ in range(130):
        a = rnd.random() * math.tau; r = math.sqrt(rnd.random())
        x = mx + math.cos(a) * r * 176; y = my + math.sin(a) * r * 112
        d.ellipse([x, y, x + rnd.choice([6, 10, 14]), y + rnd.choice([3, 4, 6])], fill=rnd.choice([(96, 144, 108, 255), (70, 110, 86, 255)]))
    for _ in range(40):
        a = rnd.random() * math.tau; r = math.sqrt(rnd.random())
        x = mx + math.cos(a) * r * 170; y = my + math.sin(a) * r * 106
        px(d, x, y, (190, 230, 210, 255)); px(d, x + 2, y + 1, (150, 206, 190, 255))

    # ---------------- 南溪石滩 (0,-20) ----------------
    bx, by = fx(0), fy(-20)
    d.ellipse([bx - 176, by - 80, bx + 176, by + 80], fill=(132, 132, 106, 255))
    d.ellipse([bx - 160, by - 68, bx + 160, by + 68], fill=(176, 166, 140, 255))
    for _ in range(180):
        a = rnd.random() * math.tau; r = math.sqrt(rnd.random())
        x = bx + math.cos(a) * r * 152; y = by + math.sin(a) * r * 62
        rr = rnd.choice([3, 4, 5, 6])
        d.ellipse([x, y, x + rr, y + rr * 0.7], fill=rnd.choice([(206, 198, 176, 255), (150, 146, 132, 255), (188, 176, 150, 255)]))
    # 溪流（世界 y≈-20.6…-21.6，x -10…18）
    draw_path(d, [(fx(-11), fy(-20.4)), (fx(-5), fy(-20.7)), (fx(2), fy(-20.5)), (fx(9), fy(-20.9)),
                  (fx(14), fy(-21.4)), (fx(19), fy(-21.8))], 40,
              base=(84, 150, 168, 255), edge=(52, 100, 112, 255), light=(150, 206, 214, 255), seed=27)
    for _ in range(30):
        x = rnd.randint(fx(-9), fx(17)); y = rnd.randint(fy(-20.0), fy(-21.6))
        w = rnd.randint(8, 20)
        d.arc([x, y, x + w, y + 5], 200, 340, fill=(178, 222, 228, 255))
    for rx_, ry_ in [(fx(-8), fy(-22.2)), (fx(6), fy(-22.4)), (fx(15), fy(-22.6))]:
        d.line([(rx_, ry_), (rx_ - 1, ry_ - 12)], fill=(88, 130, 66, 255))
        d.ellipse([rx_ - 2, ry_ - 16, rx_ + 1, ry_ - 11], fill=(146, 116, 64, 255))

    # ---------------- 西南狐祠 (-26,-14) ----------------
    kx, ky = fx(-26), fy(-14)
    clearing(kx, ky, 92, 66, (128, 130, 102, 255))
    for i in range(5):
        d.arc([kx - 92 + i * 8, ky - 66 + i * 5, kx + 92 - i * 8, ky + 66 - i * 5], 0, 360, fill=(146, 142, 112, 255))
    # 石板参道
    for i in range(6):
        yy_ = ky + 58 - i * 16
        d.rounded_rectangle([kx - 16 + (i % 2) * 3, yy_, kx + 16 + (i % 2) * 3, yy_ + 9], radius=2, fill=STONE_L)

    # ---------------- 小花与草簇 ----------------
    flower_colors = [(232, 230, 223, 255), (188, 150, 214, 255), (232, 197, 106, 255), (214, 122, 152, 255)]
    for _ in range(150):
        x = rnd.randrange(14, FW - 14); y = rnd.randrange(14, FH - 14)
        if ((x - px_) / 132.0) ** 2 + ((y - py_) / 82.0) ** 2 < 1.0:
            continue
        if ((x - cx) ** 2 + (y - cy) ** 2) < 66 * 66:
            continue
        c = rnd.choice(flower_colors)
        d.rectangle([x, y, x, y + 2], fill=(72, 112, 64, 255))
        d.rectangle([x - 1, y - 1, x + 1, y - 1], fill=c)
        px(d, x, y - 2, c)
    for _ in range(520):
        x = rnd.randrange(FW); y = rnd.randrange(FH)
        d.line([x, y, x - 1, y - 4], fill=F_GRASS_D)
        d.line([x, y, x + 2, y - 3], fill=(98, 146, 80, 255))

    # 四周林下阴影
    shade_img = Image.new("RGBA", (FW, FH), (0, 0, 0, 0))
    sd = ImageDraw.Draw(shade_img)
    for i in range(46):
        a = i / 45.0
        inset = int(a * 78)
        alpha = int((1 - a) ** 2 * 46)
        if alpha <= 0:
            continue
        sd.rectangle([inset, inset, FW - 1 - inset, FH - 1 - inset], outline=(18, 34, 24, alpha), width=2)
    shade_img = shade_img.filter(ImageFilter.GaussianBlur(9))
    img = Image.alpha_composite(img, shade_img)

    save(img, os.path.join(PIXEL, "Ground"), "forest_ground")


# ---------------------------------------------------------------- 道具
def draw_tree_ancient():
    img = new(42, 66)
    d = ImageDraw.Draw(img)
    # 粗树干
    rect(d, 16, 36, 25, 62, WOOD)
    rect(d, 16, 36, 18, 62, WOOD_L)
    rect(d, 23, 36, 25, 62, WOOD_D)
    d.line([16, 62, 11, 65], fill=WOOD_D, width=2)
    d.line([25, 62, 30, 65], fill=WOOD_D, width=2)
    # 树瘤与藤蔓
    rect(d, 20, 44, 22, 47, WOOD_D)
    d.line([21, 38, 21, 56], fill=(92, 132, 74, 255))
    d.line([22, 40, 23, 52], fill=(104, 146, 82, 255))
    # 巨大树冠
    blobs = [(21, 26, 20, 15), (9, 24, 10, 11), (33, 24, 10, 11), (13, 14, 11, 9), (28, 14, 12, 9), (21, 8, 11, 8)]
    for x, y, rx, ry in blobs:
        d.ellipse([x - rx, y - ry, x + rx, y + ry], fill=(52, 98, 62, 255))
    for x, y, rx, ry in [(17, 22, 12, 10), (28, 21, 10, 10), (21, 12, 10, 8)]:
        d.ellipse([x - rx, y - ry, x + rx, y + ry], fill=(70, 122, 76, 255))
    for x, y in [(10, 15), (17, 8), (26, 12), (32, 19), (13, 26), (24, 27), (37, 27)]:
        d.ellipse([x, y, x + 4, y + 3], fill=(104, 158, 94, 255))
    for x, y in [(6, 29), (34, 31), (19, 33)]:
        d.ellipse([x, y, x + 4, y + 2], fill=(40, 78, 52, 255))
    return add_outline(img)


def draw_tree_birch():
    img = new(28, 54)
    d = ImageDraw.Draw(img)
    # 白桦树干
    rect(d, 12, 26, 15, 51, (226, 220, 204, 255))
    rect(d, 15, 26, 16, 51, (190, 184, 168, 255))
    for y in (30, 36, 43, 48):
        rect(d, 12, y, 14, y + 1, (70, 64, 58, 255))
    # 树冠
    for x, y, rx, ry in [(14, 17, 12, 12), (8, 15, 8, 9), (20, 14, 8, 9), (14, 8, 8, 7)]:
        d.ellipse([x - rx, y - ry, x + rx, y + ry], fill=(104, 142, 66, 255))
    for x, y, rx, ry in [(11, 14, 8, 7), (18, 12, 7, 6), (14, 7, 6, 5)]:
        d.ellipse([x - rx, y - ry, x + rx, y + ry], fill=(136, 172, 82, 255))
    for x, y in [(7, 10), (13, 6), (20, 10), (15, 15), (22, 16)]:
        d.ellipse([x, y, x + 3, y + 2], fill=(178, 204, 108, 255))
    return add_outline(img)


def draw_stump():
    img = new(16, 12)
    d = ImageDraw.Draw(img)
    rect(d, 3, 6, 12, 10, WOOD)
    d.line([3, 10, 1, 11], fill=WOOD_D)
    d.line([12, 10, 14, 11], fill=WOOD_D)
    d.ellipse([3, 2, 12, 7], fill=(196, 160, 108, 255))
    d.ellipse([5, 3, 10, 6], outline=WOOD, width=1)
    px(d, 7, 4, WOOD_D)
    # 小蘑菇
    rect(d, 13, 7, 13, 9, (236, 226, 204, 255))
    rect(d, 12, 6, 14, 6, (196, 84, 62, 255))
    return add_outline(img)


def draw_log():
    img = new(28, 14)
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([2, 4, 25, 12], radius=3, fill=WOOD)
    d.rounded_rectangle([2, 4, 25, 7], radius=3, fill=WOOD_L)
    d.line([4, 9, 22, 9], fill=WOOD_D)
    d.ellipse([23, 4, 27, 12], fill=(204, 170, 118, 255))
    d.ellipse([24, 6, 26, 10], outline=WOOD, width=1)
    # 苔藓
    d.ellipse([7, 4, 13, 6], fill=(98, 144, 80, 255))
    d.ellipse([15, 4, 18, 5], fill=(112, 158, 88, 255))
    return add_outline(img)


def draw_mushroom(cap, dot):
    img = new(8, 8)
    d = ImageDraw.Draw(img)
    rect(d, 3, 4, 4, 6, (238, 228, 206, 255))
    d.ellipse([1, 2, 6, 4], fill=cap)
    px(d, 2, 2, dot); px(d, 5, 3, dot)
    return add_outline(img)


def draw_fern():
    img = new(12, 10)
    d = ImageDraw.Draw(img)
    g = (84, 134, 78, 255); g2 = (116, 164, 92, 255)
    for x0, x1, y1 in [(6, 1, 2), (6, 3, 1), (6, 6, 0), (6, 9, 1), (6, 11, 2)]:
        d.line([6, 9, x1, y1], fill=g)
    for x, y in [(3, 4), (8, 4), (4, 6), (9, 6), (2, 6)]:
        px(d, x, y, g2)
    return img  # 草簇不加描边，避免太厚重


def draw_ruin_pillar():
    img = new(16, 36)
    d = ImageDraw.Draw(img)
    # 底座
    rect(d, 2, 31, 13, 34, STONE_D)
    rect(d, 3, 30, 12, 32, STONE)
    # 柱身（断裂顶）
    d.polygon([(5, 12), (10, 8), (11, 30), (4, 30)], fill=STONE)
    d.polygon([(5, 12), (7, 10), (7, 30), (4, 30)], fill=STONE_L)
    d.line([10, 9, 11, 30], fill=STONE_D, width=1)
    # 裂纹
    d.line([8, 16, 9, 21], fill=STONE_D)
    d.line([6, 23, 7, 26], fill=STONE_D)
    # 青苔
    for x, y, w in [(4, 28, 4), (8, 29, 3), (5, 13, 2), (2, 32, 3)]:
        d.rectangle([x, y, x + w, y + 1], fill=(92, 138, 84, 255))
    return add_outline(img)


def draw_ruin_altar():
    img = new(34, 22)
    d = ImageDraw.Draw(img)
    rect(d, 2, 14, 31, 19, STONE_D)
    rect(d, 4, 10, 29, 15, STONE)
    rect(d, 4, 10, 29, 11, STONE_L)
    rect(d, 7, 6, 26, 11, STONE_L)
    rect(d, 7, 6, 26, 10, STONE)
    # 台面纹路与符文
    d.rectangle([10, 7, 23, 9], fill=(104, 132, 124, 255))
    d.line([12, 8, 15, 8], fill=(126, 214, 196, 255))
    d.line([17, 7, 17, 9], fill=(126, 214, 196, 255))
    d.line([19, 8, 22, 8], fill=(126, 214, 196, 255))
    # 青苔
    for x, y, w in [(3, 18, 5), (26, 13, 4), (8, 14, 3)]:
        d.rectangle([x, y, x + w, y + 1], fill=(92, 138, 84, 255))
    return add_outline(img)


def generate_forest_props():
    props = {
        "tree_ancient": draw_tree_ancient(),
        "tree_birch": draw_tree_birch(),
        "stump": draw_stump(),
        "log": draw_log(),
        "mushroom_red": draw_mushroom((196, 74, 58, 255), (246, 232, 212, 255)),
        "mushroom_brown": draw_mushroom((150, 108, 72, 255), (216, 190, 150, 255)),
        "fern": draw_fern(),
        "ruin_pillar": draw_ruin_pillar(),
        "ruin_altar": draw_ruin_altar(),
        "flower_white": draw_flower((238, 236, 226, 255)),
        "flower_purple": draw_flower((182, 140, 210, 255)),
    }
    for name, img in props.items():
        save(img, os.path.join(PIXEL, "Props"), name)


# ---------------------------------------------------------------- 标题
def make_title_forest():
    img = new(760, 130)
    f = fnt(FONT_TITLE, 60)
    img = Image.alpha_composite(img, text_layer((760, 130), "南山卷 · 青丘林", f, (43, 34, 28, 255), (380, 60),
                                                shadow=(185, 145, 74, 90), shadow_off=(3, 3), grain=True))
    d = ImageDraw.Draw(img)
    d.line([170, 104, 590, 104], fill=(185, 145, 74, 160), width=2)
    save(img, UI, "title_forest")


if __name__ == "__main__":
    draw_forest_ground()
    generate_forest_props()
    make_title_forest()
    print("forest art generated")
