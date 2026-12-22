# -*- coding: utf-8 -*-
"""
山海经录 · 场景与 UI 素材生成器
运行：python Tools/generate_world_art.py
依赖：Pillow
"""
from __future__ import annotations
import os, math, random
from PIL import Image, ImageDraw, ImageFilter, ImageChops, ImageFont
from generate_pixel_art import (
    ROOT, PIXEL, UI, INK, INK_SOFT, INK_LIGHT, PARCHMENT, PARCHMENT_DARK,
    GOLD, GOLD_LIGHT, VERMILION, RED_SEAL, new, rect, px, add_outline, save,
    shade, tint, C,
)

W, H = 1536, 896   # 96×56 世界单位（16 像素/单位），中心 = 世界 (0,0)
GRASS = (107, 158, 74, 255)
GRASS_D = (93, 143, 64, 255)
GRASS_L = (124, 174, 87, 255)
GRASS_Y = (143, 191, 98, 255)
PATH = (201, 163, 106, 255)
PATH_D = (169, 133, 82, 255)
PATH_L = (219, 186, 128, 255)
STONE = (185, 178, 160, 255)
STONE_D = (150, 142, 126, 255)
STONE_L = (212, 206, 188, 255)
WATER = (77, 143, 163, 255)
WATER_D = (46, 93, 107, 255)
WATER_L = (122, 184, 196, 255)
SAND = (216, 196, 142, 255)
SOIL = (138, 90, 58, 255)
SOIL_D = (111, 69, 44, 255)
WOOD = (122, 84, 54, 255)
WOOD_D = (86, 58, 38, 255)
WOOD_L = (158, 114, 74, 255)

FONT_TITLE = "C:/Windows/Fonts/STXINGKA.TTF"
FONT_KAI = "C:/Windows/Fonts/simkai.ttf"
FONT_SONG = "C:/Windows/Fonts/simsun.ttc"
FONT_HEI = "C:/Windows/Fonts/simhei.ttf"


def fnt(path, size):
    try:
        return ImageFont.truetype(path, size)
    except Exception:
        return ImageFont.load_default()


# ------------------------------------------------------------------ ground
def draw_path(d, points, width, base=PATH, edge=PATH_D, light=PATH_L, seed=1):
    rnd = random.Random(seed)
    d.line(points, fill=edge, width=width + 6, joint="curve")
    d.line(points, fill=base, width=width, joint="curve")
    d.line(points, fill=light, width=max(2, width // 4), joint="curve")
    # 碎石
    for i in range(len(points) - 1):
        x0, y0 = points[i]
        x1, y1 = points[i + 1]
        for _ in range(8):
            t = rnd.random()
            x = x0 + (x1 - x0) * t + rnd.randint(-width // 2, width // 2)
            y = y0 + (y1 - y0) * t + rnd.randint(-width // 2, width // 2)
            c = rnd.choice([PATH_D, PATH_L, (188, 154, 100, 255)])
            d.rectangle([x, y, x + rnd.choice([1, 2]), y + 1], fill=c)


def draw_ground():
    """招摇村地面（96×56 世界单位）：像素 (768,448) 对应世界 (0,0)。"""
    img = Image.new("RGBA", (W, H), GRASS)
    d = ImageDraw.Draw(img)
    rnd = random.Random(20261221)

    def vx(x):
        return int(768 + x * 16)

    def vy(y):
        return int(448 - y * 16)

    # 大块草地色差
    for _ in range(90):
        x = rnd.randrange(W); y = rnd.randrange(H)
        rx = rnd.randrange(24, 110); ry = rnd.randrange(14, 60)
        d.ellipse([x - rx, y - ry, x + rx, y + ry],
                  fill=rnd.choice([(100, 150, 70, 255), (116, 166, 80, 255), (102, 153, 72, 255)]))
    # 草叶噪点
    for _ in range(6800):
        x = rnd.randrange(W); y = rnd.randrange(H)
        c = rnd.choice([GRASS_D, GRASS_L, GRASS_Y, (84, 132, 58, 255)])
        w = rnd.choice([1, 1, 1, 2, 2, 3]); h = rnd.choice([1, 1, 2])
        d.rectangle([x, y, x + w - 1, y + h - 1], fill=c)

    # ---------------- 主路：东西贯穿（y≈-1.6）----------------
    pts = [(vx(x), vy(-1.6 + 0.5 * math.sin(x / 9.0))) for x in range(-48, 49, 2)]
    draw_path(d, pts, 34, seed=2)
    # 村中心 → 北侧归墟古井高台
    draw_path(d, [(vx(-4), vy(1.2)), (vx(-12), vy(5.5)), (vx(-22), vy(11.0)), (vx(-33), vy(17.5))], 26, seed=3)
    # 村中心 → 西侧麦田
    draw_path(d, [(vx(-10), vy(-1.4)), (vx(-20), vy(-2.0)), (vx(-27), vy(-2.0)), (vx(-31), vy(-2.0))], 24, seed=4)
    # 广场 → 东侧药田
    draw_path(d, [(vx(10), vy(0.5)), (vx(15), vy(3.5)), (vx(20), vy(6.5))], 20, seed=5)
    # 东侧主路 → 东南林缘采伐点
    draw_path(d, [(vx(36), vy(-2.6)), (vx(34), vy(-9.0)), (vx(31), vy(-16.0)), (vx(29), vy(-20.0))], 20, seed=6)

    # ---------------- 村中心石台（广场）----------------
    cx, cy = vx(0), vy(0)
    d.ellipse([cx - 200, cy - 128, cx + 200, cy + 128], fill=STONE_D)
    d.ellipse([cx - 192, cy - 121, cx + 192, cy + 121], fill=STONE)
    for _ in range(420):
        a = rnd.random() * math.tau
        r = math.sqrt(rnd.random())
        x = cx + math.cos(a) * r * 186
        y = cy + math.sin(a) * r * 116
        w = rnd.choice([3, 4, 5, 6, 8]); h = rnd.choice([2, 3, 4])
        d.rounded_rectangle([x, y, x + w, y + h], radius=1, fill=rnd.choice([STONE_L, STONE, STONE_D]))
    d.ellipse([cx - 200, cy - 128, cx + 200, cy + 128], outline=STONE_D, width=2)

    # ---------------- 西南池塘（中心 (-20.6,-9.9) 约 13.4×8.4）----------------
    pcx, pcy, prx, pry = vx(-20.6), vy(-9.9), 108, 68
    d.ellipse([pcx - prx - 10, pcy - pry - 8, pcx + prx + 10, pcy + pry + 8], fill=SAND)
    d.ellipse([pcx - prx, pcy - pry, pcx + prx, pcy + pry], fill=WATER_D)
    d.ellipse([pcx - prx + 6, pcy - pry + 5, pcx + prx - 6, pcy + pry - 5], fill=WATER)
    d.ellipse([pcx - prx + 22, pcy - pry + 12, pcx + prx - 40, pcy + pry - 36], fill=(92, 160, 176, 255))
    for _ in range(34):
        x = rnd.randint(pcx - prx + 18, pcx + prx - 46); y = rnd.randint(pcy - pry + 14, pcy + pry - 22)
        w = rnd.randint(8, 26)
        d.arc([x, y, x + w, y + 6], 200, 340, fill=WATER_L)
    for lx, ly in [(pcx - 44, pcy + 6), (pcx + 30, pcy + 16), (pcx - 8, pcy + 28), (pcx + 46, pcy - 18)]:
        d.ellipse([lx - 10, ly - 5, lx + 10, ly + 5], fill=(72, 124, 74, 255))
        d.line([(lx, ly), (lx + 5, ly - 4)], fill=(96, 156, 92, 255))
    for rx_, ry_ in [(pcx - 100, pcy - 10), (pcx - 90, pcy + 34), (pcx + 96, pcy - 24), (pcx + 104, pcy + 22),
                     (pcx - 40, pcy - 62), (pcx + 40, pcy - 58)]:
        d.line([(rx_, ry_), (rx_ - 1, ry_ - 16)], fill=(90, 140, 70, 255))
        d.ellipse([rx_ - 2, ry_ - 20, rx_ + 1, ry_ - 15], fill=(150, 116, 60, 255))

    # ---------------- 西北高台（归墟古井，中心 (-33,20)）----------------
    gx, gy = vx(-33), vy(20)
    d.ellipse([gx - 86, gy - 58, gx + 86, gy + 58], fill=(112, 106, 96, 255))
    d.ellipse([gx - 78, gy - 52, gx + 78, gy + 52], fill=STONE)
    for _ in range(160):
        a = rnd.random() * math.tau; r = math.sqrt(rnd.random())
        x = gx + math.cos(a) * r * 72; y = gy + math.sin(a) * r * 46
        d.rounded_rectangle([x, y, x + rnd.choice([4, 6]), y + rnd.choice([3, 4])], radius=1,
                            fill=rnd.choice([STONE_L, STONE, STONE_D]))
    # 台边石阶（东南侧）
    for i in range(4):
        sx0 = gx + 44 + i * 10; sy0 = gy + 26 + i * 8
        d.rectangle([sx0, sy0, sx0 + 28, sy0 + 8], fill=STONE_L if i % 2 == 0 else STONE)
        d.rectangle([sx0, sy0 + 7, sx0 + 28, sy0 + 9], fill=STONE_D)
    # 井台青苔
    for _ in range(24):
        a = rnd.random() * math.tau; r = 0.6 + 0.4 * rnd.random()
        x = gx + math.cos(a) * r * 74; y = gy + math.sin(a) * r * 48
        d.ellipse([x, y, x + 8, y + 4], fill=(96, 140, 88, 255))

    # ---------------- 西侧麦田（-45…-31, -9…5）与晒谷场 ----------------
    wx0, wy0, wx1, wy1 = vx(-45), vy(5.5), vx(-31), vy(-9.0)
    d.rectangle([wx0 - 6, wy0 - 6, wx1 + 6, wy1 + 6], fill=(150, 128, 80, 255))
    d.rectangle([wx0, wy0, wx1, wy1], fill=(214, 178, 88, 255))
    for y in range(wy0 + 2, wy1, 10):
        d.line([(wx0 + 2, y), (wx1 - 2, y)], fill=(190, 152, 68, 255))
        d.line([(wx0 + 2, y + 3), (wx1 - 2, y + 3)], fill=(236, 206, 118, 255))
    for x in range(wx0 + 6, wx1, 14):
        d.line([(x, wy0 + 2), (x, wy1 - 2)], fill=(196, 160, 76, 255))
    # 晒谷场（麦田东南侧）
    sgx, sgy = vx(-37), vy(-12.5)
    d.ellipse([sgx - 66, sgy - 42, sgx + 66, sgy + 42], fill=(176, 158, 124, 255))
    d.ellipse([sgx - 58, sgy - 36, sgx + 58, sgy + 36], fill=(206, 190, 152, 255))
    for _ in range(60):
        x = rnd.randint(sgx - 50, sgx + 50); y = rnd.randint(sgy - 28, sgy + 28)
        px(d, x, y, (228, 208, 140, 255))

    # ---------------- 东侧药田（20…33, 5.5…11）与打谷场（32,-8）----------------
    hx0, hy0, hx1, hy1 = vx(19), vy(11.5), vx(33), vy(5.0)
    d.rectangle([hx0 - 4, hy0 - 4, hx1 + 4, hy1 + 4], fill=(104, 78, 54, 255))
    d.rectangle([hx0, hy0, hx1, hy1], fill=SOIL_D)
    for y in range(hy0 + 6, hy1 - 2, 12):
        d.line([(hx0 + 4, y), (hx1 - 4, y)], fill=SOIL)
        for x in range(hx0 + 8, hx1 - 6, 12):
            d.ellipse([x, y - 5, x + 5, y], fill=(96, 150, 84, 255))
            px(d, x + 2, y - 6, (236, 220, 150, 255))
    # 打谷场
    tgx, tgy = vx(32), vy(-8)
    d.ellipse([tgx - 68, tgy - 44, tgx + 68, tgy + 44], fill=(170, 152, 118, 255))
    d.ellipse([tgx - 60, tgy - 38, tgx + 60, tgy + 38], fill=(208, 190, 148, 255))
    for _ in range(50):
        x = rnd.randint(tgx - 52, tgx + 52); y = rnd.randint(tgy - 30, tgy + 30)
        d.rectangle([x, y, x + 4, y + 1], fill=(226, 190, 104, 255))

    # ---------------- 东南林缘采伐点（30,-20）：草色更深 + 泥地 ----------------
    fgx, fgy = vx(30), vy(-20)
    d.ellipse([fgx - 150, fgy - 100, fgx + 150, fgy + 100], fill=(92, 136, 74, 255))
    d.ellipse([fgx - 60, fgy - 40, fgx + 60, fgy + 40], fill=(128, 106, 76, 255))
    for _ in range(120):
        a = rnd.random() * math.tau; r = math.sqrt(rnd.random())
        x = fgx + math.cos(a) * r * 140; y = fgy + math.sin(a) * r * 92
        d.rectangle([x, y, x + rnd.choice([1, 2, 3]), y + 1], fill=rnd.choice([(150, 120, 80, 255), (170, 140, 90, 255)]))

    # ---------------- 花草点缀 ----------------
    flower_colors = [(214, 122, 152, 255), (232, 197, 106, 255), (232, 230, 223, 255),
                     (170, 120, 196, 255), (214, 84, 66, 255)]
    for _ in range(160):
        x = rnd.randrange(20, W - 20); y = rnd.randrange(20, H - 20)
        if ((x - pcx) / (prx + 8)) ** 2 + ((y - pcy) / (pry + 8)) ** 2 < 1.0:
            continue
        if wx0 <= x <= wx1 and wy0 <= y <= wy1:
            continue
        if hx0 <= x <= hx1 and hy0 <= y <= hy1:
            continue
        c = rnd.choice(flower_colors)
        d.rectangle([x, y, x, y + 2], fill=(79, 122, 69, 255))
        d.rectangle([x - 1, y - 1, x + 1, y - 1], fill=c)
        px(d, x, y - 2, c)
    for _ in range(420):
        x = rnd.randrange(W); y = rnd.randrange(H)
        d.line([x, y, x - 1, y - 3], fill=GRASS_D)
        d.line([x, y, x + 2, y - 2], fill=GRASS_L)

    save(img, os.path.join(PIXEL, "Ground"), "village_ground")


# ------------------------------------------------------------------ props
def draw_house(w, h, roof, wall, door, trim, big=False):
    img = new(w, h)
    d = ImageDraw.Draw(img)
    wall_d = shade(wall, 0.82)
    roof_d = shade(roof, 0.72)
    roof_l = tint(roof, 0.18)
    # 墙
    rect(d, 8, 26, w - 8, h - 4, wall)
    rect(d, 8, 26, 10, h - 4, tint(wall, 0.18))
    rect(d, w - 12, 26, w - 8, h - 4, wall_d)
    rect(d, 8, h - 6, w - 8, h - 4, shade(wall, 0.7))
    # 屋顶
    d.polygon([(2, 30), (w // 2, 4), (w - 2, 30)], fill=roof)
    d.line([(2, 30), (w // 2, 4), (w - 2, 30)], fill=roof_d, width=2)
    d.line([(w // 2, 4), (w // 2, 30)], fill=roof_l, width=1)
    for y in range(12, 30, 5):
        d.line([(w // 2 - (y - 4), y), (w // 2 + (y - 4), y)], fill=roof_d)
    # 烟囱
    rect(d, w - 20, 8, w - 13, 22, wall_d)
    rect(d, w - 21, 7, w - 12, 9, shade(wall, 0.65))
    # 门
    rect(d, w // 2 - 7, h - 22, w // 2 + 6, h - 4, door)
    rect(d, w // 2 - 6, h - 21, w // 2 + 5, h - 5, tint(door, 0.12))
    rect(d, w // 2 + 3, h - 13, w // 2 + 4, h - 12, GOLD)
    # 窗
    for wx in (12, w - 24):
        rect(d, wx, 34, wx + 12, 47, (66, 92, 112, 255))
        rect(d, wx + 1, 35, wx + 11, 46, (134, 182, 198, 255))
        d.line([wx + 6, 34, wx + 6, 47], fill=trim)
        d.line([wx, 40, wx + 12, 40], fill=trim)
        # 花箱
        rect(d, wx - 1, 48, wx + 13, 51, WOOD_D)
        for fx in range(wx + 1, wx + 13, 4):
            px(d, fx, 47, (214, 122, 152, 255))
            px(d, fx + 1, 48, (79, 122, 69, 255))
    # 屋檐阴影
    d.line([(8, 30), (w - 8, 30)], fill=shade(wall, 0.55), width=2)
    if big:
        rect(d, w // 2 - 16, 34, w // 2 + 16, 38, trim)
        for bx in (w // 2 - 12, w // 2 + 8):
            rect(d, bx, 35, bx + 4, 37, (232, 197, 106, 255))
    return add_outline(img)


def draw_tree_oak():
    img = new(32, 48)
    d = ImageDraw.Draw(img)
    # 树干
    rect(d, 14, 28, 18, 45, WOOD)
    rect(d, 14, 28, 15, 45, WOOD_L)
    rect(d, 18, 28, 18, 45, WOOD_D)
    d.line([14, 45, 11, 47], fill=WOOD_D)
    d.line([18, 45, 21, 47], fill=WOOD_D)
    # 树冠
    blobs = [(16, 20, 14, 12), (9, 18, 9, 9), (23, 18, 9, 9), (12, 10, 8, 7), (21, 10, 8, 7)]
    for x, y, rx, ry in blobs:
        d.ellipse([x - rx, y - ry, x + rx, y + ry], fill=(69, 118, 64, 255))
    for x, y, rx, ry in [(13, 17, 9, 8), (21, 16, 8, 8), (16, 11, 7, 6)]:
        d.ellipse([x - rx, y - ry, x + rx, y + ry], fill=(86, 140, 74, 255))
    for x, y in [(10, 13), (15, 8), (21, 11), (24, 17), (12, 21)]:
        d.ellipse([x, y, x + 4, y + 3], fill=(116, 170, 92, 255))
    for x, y in [(8, 22), (26, 22), (16, 25)]:
        d.ellipse([x, y, x + 3, y + 2], fill=(57, 98, 55, 255))
    return add_outline(img)


def draw_tree_pine():
    img = new(32, 56)
    d = ImageDraw.Draw(img)
    rect(d, 14, 40, 18, 54, WOOD)
    rect(d, 14, 40, 15, 54, WOOD_L)
    rect(d, 18, 40, 18, 54, WOOD_D)
    layers = [(16, 42, 14), (16, 33, 12), (16, 24, 10), (16, 15, 8), (16, 7, 6)]
    for cx, cy, r in layers:
        d.polygon([(cx, cy - r - 5), (cx - r, cy + 5), (cx + r, cy + 5)],
                  fill=(54, 96, 66, 255))
        d.polygon([(cx, cy - r - 3), (cx - r + 2, cy + 3), (cx + r - 2, cy + 3)],
                  fill=(70, 118, 78, 255))
        d.line([(cx, cy - r - 3), (cx + r - 2, cy + 3)], fill=(46, 82, 58, 255))
        for i in range(-r + 4, r - 3, 5):
            px(d, cx + i, cy + 1, (104, 150, 92, 255))
    return add_outline(img)


def draw_bush():
    img = new(20, 14)
    d = ImageDraw.Draw(img)
    for x, y, rx, ry in [(7, 7, 6, 5), (13, 7, 6, 5), (10, 5, 6, 4)]:
        d.ellipse([x - rx, y - ry, x + rx, y + ry], fill=(70, 120, 66, 255))
    for x, y in [(4, 5), (9, 3), (14, 5)]:
        d.ellipse([x, y, x + 3, y + 2], fill=(102, 158, 84, 255))
    return add_outline(img)


def draw_rock():
    img = new(16, 12)
    d = ImageDraw.Draw(img)
    d.polygon([(2, 9), (4, 4), (9, 2), (14, 5), (14, 9)], fill=(150, 146, 136, 255))
    d.polygon([(4, 8), (6, 5), (10, 4), (12, 6), (11, 8)], fill=(186, 182, 170, 255))
    d.line([(2, 9), (14, 9)], fill=(112, 108, 100, 255), width=2)
    return add_outline(img)


def draw_well():
    img = new(24, 28)
    d = ImageDraw.Draw(img)
    # 石井
    d.ellipse([2, 16, 22, 27], fill=STONE_D)
    d.rectangle([2, 20, 22, 25], fill=STONE)
    d.ellipse([3, 16, 21, 22], fill=(44, 42, 40, 255))
    d.ellipse([5, 17, 19, 21], fill=(22, 28, 30, 255))
    for x in range(4, 21, 4):
        d.line([x, 21, x, 25], fill=STONE_D)
    # 木架
    rect(d, 5, 6, 6, 20, WOOD_D)
    rect(d, 18, 6, 19, 20, WOOD_D)
    d.line([5, 7, 19, 7], fill=WOOD, width=2)
    d.polygon([(2, 7), (12, 1), (22, 7)], fill=(150, 96, 58, 255))
    d.line([(2, 7), (12, 1), (22, 7)], fill=(100, 64, 38, 255), width=2)
    # 桶
    rect(d, 10, 10, 14, 14, WOOD_L)
    d.line([11, 10, 11, 9], fill=INK)
    d.line([13, 10, 13, 9], fill=INK)
    return add_outline(img)


def draw_fence_h():
    img = new(32, 16)
    d = ImageDraw.Draw(img)
    for x in (3, 15, 27):
        rect(d, x, 3, x + 2, 14, WOOD)
        rect(d, x, 3, x, 14, WOOD_L)
        rect(d, x + 2, 3, x + 2, 14, WOOD_D)
    for y in (6, 11):
        rect(d, 2, y, 30, y + 1, WOOD_L)
        rect(d, 2, y + 2, 30, y + 2, WOOD_D)
    return add_outline(img)


def draw_fence_v():
    img = new(8, 24)
    d = ImageDraw.Draw(img)
    for y in (2, 12, 22):
        rect(d, 3, y, 5, y + 2, WOOD)
    rect(d, 3, 2, 4, 24, WOOD_L)
    rect(d, 5, 2, 5, 24, WOOD_D)
    return add_outline(img)


def draw_lantern():
    img = new(12, 28)
    d = ImageDraw.Draw(img)
    rect(d, 5, 10, 6, 27, WOOD_D)
    rect(d, 4, 8, 7, 10, WOOD)
    rect(d, 2, 2, 9, 9, (70, 48, 34, 255))
    rect(d, 3, 3, 8, 8, (238, 186, 92, 255))
    rect(d, 4, 4, 7, 7, (255, 228, 154, 255))
    px(d, 5, 5, (255, 250, 220, 255))
    d.line([3, 1, 8, 1], fill=INK)
    return add_outline(img)


def draw_sign():
    img = new(20, 26)
    d = ImageDraw.Draw(img)
    rect(d, 9, 8, 11, 25, WOOD_D)
    rect(d, 1, 2, 18, 14, WOOD)
    rect(d, 2, 3, 17, 13, WOOD_L)
    rect(d, 2, 2, 17, 3, WOOD_D)
    for y in (6, 9):
        d.line([5, y, 14, y], fill=WOOD_D)
    d.line([5, 6, 9, 6], fill=(232, 226, 212, 255))
    return add_outline(img)


def draw_stall():
    img = new(48, 40)
    d = ImageDraw.Draw(img)
    # 柜台
    rect(d, 4, 24, 44, 38, WOOD)
    rect(d, 5, 25, 43, 29, WOOD_L)
    rect(d, 4, 34, 44, 38, WOOD_D)
    for x in (6, 18, 30, 42):
        rect(d, x, 29, x + 1, 38, WOOD_D)
    # 遮阳棚
    for i, x in enumerate(range(2, 46, 8)):
        d.polygon([(x, 4), (x + 8, 4), (x + 6, 20), (x + 2, 20)],
                  fill=(168, 48, 38, 255) if i % 2 == 0 else (232, 226, 212, 255))
    d.line([(2, 4), (46, 4)], fill=INK, width=2)
    for x in (4, 44):
        rect(d, x, 4, x + 1, 26, WOOD_D)
    # 货物
    for x, c in [(9, (232, 197, 106, 255)), (16, (214, 122, 152, 255)), (25, (126, 178, 88, 255))]:
        d.ellipse([x, 20, x + 5, 25], fill=c)
    return add_outline(img)


def draw_flower(color):
    img = new(8, 8)
    d = ImageDraw.Draw(img)
    rect(d, 4, 4, 4, 7, (79, 122, 69, 255))
    px(d, 3, 2, color); px(d, 5, 2, color); px(d, 4, 1, color); px(d, 4, 3, color)
    px(d, 4, 2, (255, 240, 190, 255))
    return add_outline(img)


def draw_grass_tuft():
    img = new(8, 8)
    d = ImageDraw.Draw(img)
    for x, y in [(3, 7), (4, 7), (5, 7)]:
        d.line([x, y, x - 1, y - 4], fill=(79, 122, 69, 255))
        d.line([x, y, x + 1, y - 3], fill=(124, 174, 87, 255))
    return img


def draw_shadow():
    img = new(16, 6)
    d = ImageDraw.Draw(img)
    d.ellipse([1, 1, 14, 5], fill=(20, 16, 12, 90))
    return img


def draw_crate():
    img = new(12, 12)
    d = ImageDraw.Draw(img)
    rect(d, 1, 1, 10, 10, WOOD)
    rect(d, 2, 2, 9, 9, WOOD_L)
    d.line([2, 2, 9, 9], fill=WOOD_D)
    d.line([9, 2, 2, 9], fill=WOOD_D)
    rect(d, 1, 1, 10, 2, WOOD_D)
    return add_outline(img)


def draw_barrel():
    img = new(10, 14)
    d = ImageDraw.Draw(img)
    rect(d, 2, 1, 7, 12, WOOD)
    rect(d, 3, 2, 6, 11, WOOD_L)
    d.line([1, 4, 8, 4], fill=(90, 90, 96, 255), width=2)
    d.line([1, 9, 8, 9], fill=(90, 90, 96, 255), width=2)
    d.ellipse([2, 0, 7, 3], fill=WOOD_D)
    return add_outline(img)


def draw_boat():
    img = new(28, 12)
    d = ImageDraw.Draw(img)
    d.polygon([(1, 5), (27, 5), (23, 11), (5, 11)], fill=WOOD)
    d.polygon([(3, 6), (25, 6), (22, 9), (6, 9)], fill=WOOD_L)
    d.line([1, 5, 27, 5], fill=WOOD_D, width=1)
    d.line([14, 5, 14, 1], fill=WOOD_D)
    d.polygon([(14, 1), (14, 5), (20, 4)], fill=(232, 226, 212, 255))
    return add_outline(img)


def draw_windmill():
    img = new(48, 64)
    d = ImageDraw.Draw(img)
    # 塔身
    d.polygon([(17, 26), (31, 26), (36, 62), (12, 62)], fill=(214, 196, 162, 255))
    d.polygon([(17, 26), (24, 26), (26, 62), (12, 62)], fill=(232, 218, 190, 255))
    d.line([(31, 26), (36, 62)], fill=(176, 156, 124, 255), width=2)
    # 门
    rect(d, 21, 48, 27, 62, (92, 62, 40, 255))
    rect(d, 22, 49, 26, 61, (122, 84, 54, 255))
    # 屋顶
    d.polygon([(14, 27), (24, 14), (34, 27)], fill=(168, 72, 58, 255))
    d.line([(14, 27), (24, 14), (34, 27)], fill=(110, 46, 38, 255), width=2)
    # 风车叶
    cx, cy = 24, 22
    for ang in (0, 90, 180, 270):
        a = math.radians(ang + 20)
        x = cx + math.cos(a) * 18
        y = cy + math.sin(a) * 18
        d.line([cx, cy, x, y], fill=WOOD_D, width=2)
        d.polygon([(x, y), (x + math.cos(a + 0.4) * 8, y + math.sin(a + 0.4) * 8),
                   (x + math.cos(a - 0.4) * 8, y + math.sin(a - 0.4) * 8)],
                  fill=(232, 226, 212, 255))
    d.ellipse([cx - 2, cy - 2, cx + 2, cy + 2], fill=WOOD_D)
    return add_outline(img)


def generate_props():
    props = {
        "house_red": draw_house(64, 64, (168, 72, 58, 255), (226, 208, 176, 255), (92, 62, 40, 255), (120, 80, 50, 255)),
        "house_blue": draw_house(64, 64, (62, 90, 138, 255), (232, 226, 212, 255), (70, 48, 34, 255), (120, 80, 50, 255)),
        "house_big": draw_house(80, 72, (122, 63, 99, 255), (214, 196, 162, 255), (92, 62, 40, 255), (120, 80, 50, 255), big=True),
        "tree_oak": draw_tree_oak(),
        "tree_pine": draw_tree_pine(),
        "bush": draw_bush(),
        "rock": draw_rock(),
        "well": draw_well(),
        "fence_h": draw_fence_h(),
        "fence_v": draw_fence_v(),
        "lantern": draw_lantern(),
        "sign": draw_sign(),
        "stall": draw_stall(),
        "flower_red": draw_flower((214, 84, 66, 255)),
        "flower_pink": draw_flower((214, 122, 152, 255)),
        "flower_yellow": draw_flower((232, 197, 106, 255)),
        "grass_tuft": draw_grass_tuft(),
        "shadow": draw_shadow(),
        "crate": draw_crate(),
        "barrel": draw_barrel(),
        "boat": draw_boat(),
        "windmill": draw_windmill(),
    }
    for name, img in props.items():
        save(img, os.path.join(PIXEL, "Props"), name)


# ------------------------------------------------------------------ UI helpers
def load_paper():
    p = os.path.join(ROOT, "Assets", "Jovial Games", "Paper_Texture_Bundle", "1080", "Paper_3.png")
    if os.path.exists(p):
        im = Image.open(p).convert("RGBA")
        return im.resize((1920, 1080), Image.LANCZOS)
    im = Image.new("RGBA", (1920, 1080), PARCHMENT)
    d = ImageDraw.Draw(im)
    rnd = random.Random(1)
    for _ in range(9000):
        x = rnd.randrange(1920); y = rnd.randrange(1080)
        d.point((x, y), fill=(rnd.randint(220, 245), rnd.randint(205, 232), rnd.randint(180, 212), 255))
    return im


def draw_overlay(base, fn):
    """在透明图层上绘制半透明装饰，再合成到不透明底图上，避免把底图抠透明。"""
    layer = new(*base.size)
    fn(ImageDraw.Draw(layer))
    return Image.alpha_composite(base, layer)


def add_paper_grain(img, alpha=26, seed=3):
    rnd = random.Random(seed)
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    for _ in range(img.size[0] * img.size[1] // 40):
        x = rnd.randrange(img.size[0]); y = rnd.randrange(img.size[1])
        c = rnd.choice([(255, 245, 225, alpha), (40, 30, 20, alpha)])
        d.point((x, y), fill=c)
    return Image.alpha_composite(img, layer)


def ink_mountains(w, h, base_y, color, seed=7, scale=1.0):
    layer = new(w, h)
    d = ImageDraw.Draw(layer)
    rnd = random.Random(seed)
    for layer_i in range(3):
        pts = [(0, h)]
        x = 0
        y = base_y + layer_i * 30 * scale
        while x < w + 80:
            step = rnd.randint(60, 160)
            peak = y - rnd.randint(20, 100) * scale
            pts.append((x, y))
            pts.append((x + step // 2, peak))
            x += step
            y = base_y + layer_i * 30 * scale + rnd.randint(-12, 12)
        pts.append((w, h))
        c = (color[0], color[1], color[2], max(8, color[3] - layer_i * 10))
        d.polygon(pts, fill=c)
    return layer


def corner_ornament(d, x, y, sx, sy, color, size=34):
    # 简单的回纹角花
    d.line([(x, y), (x + sx * size, y)], fill=color, width=2)
    d.line([(x, y), (x, y + sy * size)], fill=color, width=2)
    d.line([(x + sx * 8, y + sy * 8), (x + sx * (size - 8), y + sy * 8)], fill=color, width=1)
    d.line([(x + sx * 8, y + sy * 8), (x + sx * 8, y + sy * (size - 8))], fill=color, width=1)
    bx0, bx1 = sorted([x + sx * 14, x + sx * 18])
    by0, by1 = sorted([y + sy * 14, y + sy * 18])
    d.rectangle([bx0, by0, bx1, by1], outline=color, width=1)


def draw_spaced_text(d, center, text, font, fill, spacing=4):
    widths = []
    for ch in text:
        bbox = d.textbbox((0, 0), ch, font=font)
        widths.append(bbox[2] - bbox[0])
    total = sum(widths) + spacing * (len(text) - 1)
    x = center[0] - total / 2
    for ch, w in zip(text, widths):
        d.text((x, center[1]), ch, font=font, fill=fill, anchor="lm")
        x += w + spacing


def text_layer(size, text, font, fill, pos, anchor="mm", shadow=None, shadow_off=(3, 3), grain=True):
    img = new(*size)
    d = ImageDraw.Draw(img)
    if shadow:
        d.text((pos[0] + shadow_off[0], pos[1] + shadow_off[1]), text, font=font, fill=shadow, anchor=anchor)
    d.text(pos, text, font=font, fill=fill, anchor=anchor)
    if grain:
        a = img.getchannel("A")
        noise = Image.effect_noise(size, 42).convert("L").point(lambda v: 255 if v > 128 else 218)
        img.putalpha(ImageChops.multiply(a, noise))
    return img


def make_paper_bg():
    paper = load_paper()
    # 淡淡的远山
    paper = Image.alpha_composite(paper, ink_mountains(1920, 1080, 820, (80, 78, 66, 34), seed=11, scale=1.2))
    # 四角压暗
    vig = make_vignette(110)
    paper = Image.alpha_composite(paper, vig)
    paper = add_paper_grain(paper, 16, 4)
    save(paper, UI, "paper_bg")


def make_intro_bg():
    img = Image.new("RGBA", (1920, 1080), (23, 19, 16, 255))
    d = ImageDraw.Draw(img)
    # 渐变
    for y in range(1080):
        t = y / 1080.0
        c = (int(23 + 18 * t), int(19 + 14 * t), int(16 + 10 * t), 255)
        d.line([0, y, 1920, y], fill=c)
    rnd = random.Random(9)

    def deco(dd):
        # 月
        dd.ellipse([1450, 110, 1670, 330], fill=(232, 220, 186, 30))
        dd.ellipse([1480, 140, 1640, 300], fill=(238, 228, 198, 46))
        dd.ellipse([1500, 160, 1620, 280], fill=(248, 240, 214, 30))
        # 云
        for _ in range(22):
            x = rnd.randrange(-100, 1920); y = rnd.randrange(120, 520)
            w = rnd.randrange(90, 300); h = rnd.randrange(10, 26)
            dd.ellipse([x, y, x + w, y + h], fill=(220, 210, 190, rnd.randint(8, 18)))
        # 星
        for _ in range(110):
            x = rnd.randrange(1920); y = rnd.randrange(40, 520)
            dd.point((x, y), fill=(235, 226, 200, rnd.randint(20, 70)))

    img = draw_overlay(img, deco)
    img = Image.alpha_composite(img, ink_mountains(1920, 1080, 760, (8, 8, 9, 210), seed=5, scale=1.5))
    img = Image.alpha_composite(img, ink_mountains(1920, 1080, 880, (5, 5, 6, 235), seed=6, scale=1.1))
    img = add_paper_grain(img, 14, 8)
    save(img, UI, "intro_bg")


def make_story_bg(night=False, ink=False):
    if night:
        paper = load_paper()
        overlay = Image.new("RGBA", paper.size, (18, 26, 48, 190))
        img = Image.alpha_composite(paper, overlay)
        rnd = random.Random(21)

        def deco(d):
            for _ in range(140):
                x = rnd.randrange(1920); y = rnd.randrange(30, 520)
                d.point((x, y), fill=(230, 226, 200, rnd.randint(30, 110)))
            d.ellipse([1500, 100, 1660, 260], fill=(238, 232, 200, 100))
            d.ellipse([1520, 120, 1640, 240], fill=(250, 244, 216, 70))

        img = draw_overlay(img, deco)
        img = Image.alpha_composite(img, ink_mountains(1920, 1080, 780, (8, 12, 24, 160), seed=13, scale=1.3))
        name = "story_bg_night"
    elif ink:
        img = Image.new("RGBA", (1920, 1080), (28, 24, 21, 255))
        d = ImageDraw.Draw(img)
        for y in range(1080):
            t = y / 1080.0
            d.line([0, y, 1920, y], fill=(int(28 + 12 * t), int(24 + 10 * t), int(21 + 8 * t), 255))

        def deco(d):
            d.ellipse([1380, 140, 1580, 340], fill=(168, 48, 38, 80))
            d.ellipse([1410, 170, 1550, 310], fill=(198, 74, 58, 110))
            d.ellipse([1440, 200, 1520, 280], fill=(230, 120, 90, 50))

        img = draw_overlay(img, deco)
        img = Image.alpha_composite(img, ink_mountains(1920, 1080, 740, (6, 6, 7, 200), seed=17, scale=1.4))
        img = Image.alpha_composite(img, ink_mountains(1920, 1080, 880, (4, 4, 5, 230), seed=18, scale=1.0))
        name = "story_bg_ink"
    else:
        img = load_paper()

        def deco(d):
            # 书页折痕
            d.line([958, 0, 958, 1080], fill=(80, 60, 40, 26), width=6)
            d.line([961, 0, 961, 1080], fill=(255, 248, 230, 40), width=2)
            # 边缘阴影
            for i in range(70):
                a = int(70 * (1 - i / 70.0))
                d.rectangle([i, i, 1919 - i, 1079 - i], outline=(60, 44, 30, a), width=1)
            # 红日
            d.ellipse([1450, 170, 1600, 320], fill=(168, 48, 38, 36))
            d.ellipse([1470, 190, 1580, 300], fill=(198, 74, 58, 42))
            # 角花
            corner_ornament(d, 36, 36, 1, 1, (120, 90, 58, 120))
            corner_ornament(d, 1884, 36, -1, 1, (120, 90, 58, 120))
            corner_ornament(d, 36, 1044, 1, -1, (120, 90, 58, 120))
            corner_ornament(d, 1884, 1044, -1, -1, (120, 90, 58, 120))

        img = draw_overlay(img, deco)
        img = Image.alpha_composite(img, ink_mountains(1920, 1080, 760, (74, 70, 58, 44), seed=31, scale=1.2))
        name = "story_bg"
    img = add_paper_grain(img, 12, 12)
    save(img, UI, name)


def make_vignette(strength=110):
    small = Image.new("RGBA", (192, 108), (0, 0, 0, 0))
    d = ImageDraw.Draw(small)
    d.rectangle([0, 0, 191, 107], fill=(0, 0, 0, strength))
    d.rounded_rectangle([12, 8, 179, 99], radius=18, fill=(0, 0, 0, 0))
    small = small.filter(ImageFilter.GaussianBlur(10))
    return small.resize((1920, 1080), Image.LANCZOS)


def make_village_frame():
    paper = add_paper_grain(load_paper(), 18, 55)
    mask = Image.new("L", (1920, 1080), 255)
    md = ImageDraw.Draw(mask)
    # 中间镂空
    md.rounded_rectangle([86, 64, 1834, 1016], radius=26, fill=0)
    # 撕边
    rnd = random.Random(44)
    for x in range(86, 1835, 7):
        if rnd.random() < 0.5:
            md.rectangle([x, 62, x + rnd.randint(2, 6), 70], fill=0)
        if rnd.random() < 0.5:
            md.rectangle([x, 1010, x + rnd.randint(2, 6), 1018], fill=0)
    for y in range(64, 1017, 7):
        if rnd.random() < 0.5:
            md.rectangle([84, y, 92, y + rnd.randint(2, 6)], fill=0)
        if rnd.random() < 0.5:
            md.rectangle([1828, y, 1836, y + rnd.randint(2, 6)], fill=0)

    def deco(d):
        # 暗边
        d.rounded_rectangle([86, 64, 1834, 1016], radius=26, outline=(43, 34, 28, 235), width=7)
        d.rounded_rectangle([96, 74, 1824, 1006], radius=22, outline=(185, 145, 74, 200), width=2)
        d.rounded_rectangle([80, 58, 1840, 1022], radius=30, outline=(43, 34, 28, 150), width=2)
        # 角花
        for x, y, sx, sy in [(112, 90, 1, 1), (1808, 90, -1, 1), (112, 990, 1, -1), (1808, 990, -1, -1)]:
            corner_ornament(d, x, y, sx, sy, (90, 66, 44, 210), 46)
        # 顶部题签位置装饰
        d.line([620, 44, 1300, 44], fill=(90, 66, 44, 140), width=2)

    frame = draw_overlay(paper, deco)
    frame.putalpha(mask)
    save(frame, UI, "village_frame")


def make_book_cover():
    base = Image.new("RGBA", (960, 640), (25, 31, 52, 255))
    paper = load_paper().resize((960, 640), Image.LANCZOS)
    img = Image.blend(base, paper, 0.10)

    def deco(d):
        # 书脊
        d.rectangle([0, 0, 48, 640], fill=(22, 25, 36, 255))
        d.line([48, 0, 48, 640], fill=(80, 68, 48, 255), width=2)
        for y in (80, 240, 400, 560):
            d.line([12, y, 36, y], fill=(150, 120, 70, 190), width=2)
        # 金色双框
        d.rectangle([62, 28, 932, 612], outline=(185, 145, 74, 235), width=3)
        d.rectangle([74, 40, 920, 600], outline=(185, 145, 74, 150), width=1)
        # 角花
        for x, y, sx, sy in [(92, 58, 1, 1), (868, 58, -1, 1), (92, 582, 1, -1), (868, 582, -1, -1)]:
            corner_ornament(d, x, y, sx, sy, (200, 164, 96, 220), 44)
        # 中央压印圆
        d.ellipse([300, 110, 660, 470], outline=(185, 145, 74, 90), width=2)
        d.ellipse([320, 130, 640, 450], outline=(185, 145, 74, 50), width=1)
        # 底部印章位置
        d.rectangle([790, 520, 880, 580], outline=(168, 48, 38, 140), width=2)

    img = draw_overlay(img, deco)
    img = Image.alpha_composite(img, ink_mountains(960, 640, 470, (160, 170, 170, 24), seed=71, scale=0.7))
    img = add_paper_grain(img, 10, 72)
    save(img, UI, "book_cover")


def make_title_logo():
    img = new(900, 260)
    d = ImageDraw.Draw(img)
    f = fnt(FONT_TITLE, 150)
    # 红色错位 + 墨色主字
    text_layer_img = text_layer((900, 260), "山海经录", f, (43, 34, 28, 255), (420, 108),
                                shadow=(168, 48, 38, 120), shadow_off=(5, 5), grain=True)
    img = Image.alpha_composite(img, text_layer_img)
    d = ImageDraw.Draw(img)
    # 小字
    f2 = fnt(FONT_SONG, 24)
    draw_spaced_text(d, (420, 208), "SHAN HAI JING LU", f2, (70, 54, 40, 210), 5)
    # 金线
    d.line([230, 190, 610, 190], fill=(185, 145, 74, 180), width=2)
    # 印章
    seal = make_seal(74)
    img.alpha_composite(seal, (690, 120))
    save(img, UI, "title_logo")


def make_title_creation():
    img = new(760, 130)
    f = fnt(FONT_TITLE, 84)
    img = Image.alpha_composite(img, text_layer((760, 130), "录师名帖", f, (43, 34, 28, 255), (380, 62),
                                                shadow=(185, 145, 74, 90), shadow_off=(3, 3), grain=True))
    d = ImageDraw.Draw(img)
    d.line([180, 106, 580, 106], fill=(185, 145, 74, 160), width=2)
    save(img, UI, "title_creation")


def make_title_village():
    img = new(760, 130)
    f = fnt(FONT_TITLE, 64)
    img = Image.alpha_composite(img, text_layer((760, 130), "南山卷 · 招摇村", f, (43, 34, 28, 255), (380, 60),
                                                shadow=(185, 145, 74, 90), shadow_off=(3, 3), grain=True))
    d = ImageDraw.Draw(img)
    d.line([190, 104, 570, 104], fill=(185, 145, 74, 160), width=2)
    save(img, UI, "title_village")


def make_seal(size=72):
    img = new(size, size)
    d = ImageDraw.Draw(img)
    rnd = random.Random(5)
    d.rounded_rectangle([3, 3, size - 4, size - 4], radius=6, fill=(168, 48, 38, 235))
    d.rounded_rectangle([7, 7, size - 8, size - 8], radius=4, outline=(232, 210, 180, 200), width=2)
    f = fnt(FONT_HEI, int(size * 0.58))
    d.text((size / 2, size / 2 + 1), "录", font=f, fill=(238, 224, 196, 245), anchor="mm")
    # 做旧
    for _ in range(size * 4):
        x = rnd.randrange(size); y = rnd.randrange(size)
        if rnd.random() < 0.5:
            d.point((x, y), fill=(0, 0, 0, 0))
    return img


def make_panel(name, fill, border, inner=None, size=32, radius=4):
    img = new(size, size)
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([1, 1, size - 2, size - 2], radius=radius, fill=fill, outline=border, width=2)
    if inner:
        d.rounded_rectangle([4, 4, size - 5, size - 5], radius=max(1, radius - 1), outline=inner, width=1)
    # 角落小点
    for x, y in [(5, 5), (size - 6, 5), (5, size - 6), (size - 6, size - 6)]:
        d.point((x, y), fill=inner or border)
    return img


def make_ui():
    make_paper_bg()
    make_intro_bg()
    make_story_bg()
    make_story_bg(night=True)
    make_story_bg(ink=True)
    make_village_frame()
    make_book_cover()
    make_title_logo()
    make_title_creation()
    make_title_village()
    make_seal(72)
    save(make_panel("panel", PARCHMENT, INK, GOLD), UI, "panel")
    save(make_panel("panel_dark", (37, 30, 25, 238), (185, 145, 74, 230), (232, 210, 180, 80)), UI, "panel_dark")
    save(make_panel("panel_story", (244, 233, 208, 246), INK, GOLD, radius=6), UI, "panel_story")
    save(make_panel("btn", (244, 233, 208, 255), INK, GOLD), UI, "btn")
    save(make_panel("btn_primary", (184, 69, 47, 255), (80, 34, 26, 255), (232, 200, 150, 200)), UI, "btn_primary")
    save(make_panel("input", (250, 242, 222, 255), INK, (185, 145, 74, 120), size=24, radius=4), UI, "input")
    save(make_panel("name_plate", (43, 34, 28, 245), (185, 145, 74, 230), (232, 210, 180, 90)), UI, "name_plate")
    # 色板框
    sw = new(20, 20)
    d = ImageDraw.Draw(sw)
    d.rounded_rectangle([1, 1, 18, 18], radius=3, outline=(43, 34, 28, 220), width=2)
    d.rounded_rectangle([4, 4, 15, 15], radius=2, outline=(185, 145, 74, 220), width=1)
    save(sw, UI, "swatch_frame")
    # 预览框
    make_preview_frame()
    # 墨圈
    make_ink_circle()
    # 墨点
    dot = new(8, 8)
    dd = ImageDraw.Draw(dot)
    dd.ellipse([0, 0, 7, 7], fill=(43, 34, 28, 90))
    dd.ellipse([2, 2, 5, 5], fill=(43, 34, 28, 160))
    save(dot, UI, "ink_dot")
    # 分隔线
    div = new(400, 10)
    dd = ImageDraw.Draw(div)
    dd.line([6, 5, 394, 5], fill=(43, 34, 28, 170), width=2)
    dd.line([18, 4, 382, 4], fill=(185, 145, 74, 120), width=1)
    dd.ellipse([0, 2, 6, 8], fill=(43, 34, 28, 170))
    dd.ellipse([394, 2, 399, 8], fill=(43, 34, 28, 170))
    save(div, UI, "divider")
    save(make_vignette(120), UI, "vignette")


def make_preview_frame():
    img = new(400, 600)
    d = ImageDraw.Draw(img)
    # 外框
    d.rounded_rectangle([8, 8, 391, 591], radius=18, fill=(239, 227, 200, 255), outline=(43, 34, 28, 255), width=3)
    d.rounded_rectangle([18, 18, 381, 581], radius=14, outline=(185, 145, 74, 200), width=2)
    # 中间拱窗镂空
    mask = Image.new("L", (400, 600), 255)
    md = ImageDraw.Draw(mask)
    md.rounded_rectangle([42, 58, 357, 496], radius=120, fill=0)
    md.rectangle([42, 330, 357, 496], fill=0)
    img.putalpha(mask)
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([42, 58, 357, 496], radius=120, outline=(43, 34, 28, 230), width=4)
    d.rounded_rectangle([50, 66, 349, 488], radius=112, outline=(185, 145, 74, 190), width=2)
    # 台座
    d.rectangle([54, 500, 345, 522], fill=(214, 196, 162, 255), outline=(43, 34, 28, 230), width=3)
    d.rectangle([74, 522, 325, 536], fill=(201, 181, 146, 255), outline=(43, 34, 28, 230), width=2)
    d.line([54, 508, 345, 508], fill=(185, 145, 74, 160), width=1)
    # 角花
    for x, y, sx, sy in [(26, 26, 1, 1), (373, 26, -1, 1), (26, 573, 1, -1), (373, 573, -1, -1)]:
        corner_ornament(d, x, y, sx, sy, (120, 90, 58, 170), 24)
    save(img, UI, "preview_frame")


def make_ink_circle():
    img = new(256, 256)
    d = ImageDraw.Draw(img)
    rnd = random.Random(33)
    for i in range(3):
        pts = []
        for a in range(0, 361, 4):
            r = 104 + math.sin(math.radians(a * 3 + i * 40)) * 4 + rnd.randint(-2, 2)
            x = 128 + math.cos(math.radians(a)) * r
            y = 128 + math.sin(math.radians(a)) * r
            pts.append((x, y))
        d.line(pts, fill=(43, 34, 28, 26 + i * 8), width=6 - i)
    for _ in range(60):
        a = rnd.random() * math.tau
        r = rnd.uniform(70, 118)
        x = 128 + math.cos(a) * r
        y = 128 + math.sin(a) * r
        rr = rnd.uniform(0.5, 2.5)
        d.ellipse([x - rr, y - rr, x + rr, y + rr], fill=(43, 34, 28, rnd.randint(12, 50)))
    return save(img, UI, "ink_circle")


# ------------------------------------------------------------------ main
if __name__ == "__main__":
    draw_ground()
    generate_props()
    make_ui()
    print("world & ui art generated")
