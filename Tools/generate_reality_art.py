# -*- coding: utf-8 -*-
"""
山海经录 · 现实世界（青禾农场 / 临川市）与室内素材生成器
运行：python Tools/generate_reality_art.py
输出：
  Pixel/Ground/farm_ground.png   （1536×960 = 96×60 世界单位）
  Pixel/Ground/city_ground.png   （1792×1024 = 112×64 世界单位）
  Pixel/Ground/room_<id>.png     （352×208 = 22×13 世界单位的室内地板与墙）
  Pixel/Props/ ...               （归庐、谷仓、工具棚、店铺门面、牌坊、室内家具等）
  UI/title_farm.png / title_city.png
风格与既有生成器一致：16 PPU 像素风、墨色描边。
"""
from __future__ import annotations
import os, math, random
from PIL import Image, ImageDraw

from generate_pixel_art import (
    ROOT, PIXEL, UI, new, rect, px, add_outline, save, shade, tint,
    INK, GOLD, GOLD_LIGHT, PARCHMENT, PARCHMENT_DARK, VERMILION, RED_SEAL,
)
from generate_world_art import (
    draw_path, draw_tree_oak, draw_tree_pine, draw_flower, draw_grass_tuft,
    fnt, FONT_HEI, FONT_TITLE, text_layer,
    PATH, PATH_D, PATH_L, STONE, STONE_D, STONE_L, WATER, WATER_D, WATER_L, SAND,
    SOIL, SOIL_D, WOOD, WOOD_D, WOOD_L, GRASS, GRASS_D, GRASS_L,
)

# ============================================================ 农场地面
FW, FH = 1536, 960          # 96×60 世界单位
F_GRASS = (118, 160, 86, 255)
F_GRASS_D = (100, 142, 72, 255)
F_GRASS_L = (142, 182, 100, 255)
F_GRASS_Y = (162, 194, 112, 255)
F_SOIL = (146, 98, 64, 255)
F_SOIL_D = (116, 76, 50, 255)
F_SOIL_L = (170, 120, 80, 255)
YARD = (196, 188, 170, 255)


def wfx(x):
    return int(768 + x * 16)


def wfy(y):
    return int(480 - y * 16)


def draw_farm_ground():
    img = Image.new("RGBA", (FW, FH), F_GRASS)
    d = ImageDraw.Draw(img)
    rnd = random.Random(20261223)

    for _ in range(90):
        x = rnd.randrange(FW); y = rnd.randrange(FH)
        rx = rnd.randrange(30, 130); ry = rnd.randrange(16, 64)
        d.ellipse([x - rx, y - ry, x + rx, y + ry],
                  fill=rnd.choice([F_GRASS_D, F_GRASS_L, (110, 152, 80, 255), (128, 170, 92, 255)]))
    for _ in range(7000):
        x = rnd.randrange(FW); y = rnd.randrange(FH)
        c = rnd.choice([F_GRASS_D, F_GRASS_L, F_GRASS_Y, (96, 136, 70, 255)])
        w = rnd.choice([1, 1, 1, 2, 2, 3]); h = rnd.choice([1, 1, 2])
        d.rectangle([x, y, x + w - 1, y + h - 1], fill=c)

    # 北坡林地：更深的草色与落叶
    for _ in range(70):
        x = rnd.randrange(0, FW); y = rnd.randrange(0, wfy(19.5))
        rx = rnd.randrange(20, 80); ry = rnd.randrange(10, 36)
        d.ellipse([x - rx, y - ry, x + rx, y + ry], fill=rnd.choice([(96, 136, 74, 255), (88, 128, 70, 255), (104, 146, 80, 255)]))
    for _ in range(360):
        x = rnd.randrange(0, FW); y = rnd.randrange(0, wfy(19.5))
        d.rectangle([x, y, x + rnd.choice([1, 2, 3]), y + 1],
                    fill=rnd.choice([(150, 116, 70, 255), (120, 90, 56, 255), (176, 140, 86, 255)]))

    # 归庐前院石板
    x0, y0, x1, y1 = wfx(-42.5), wfy(18.8), wfx(-25.5), wfy(11.6)
    d.rounded_rectangle([x0 - 4, y0 - 4, x1 + 4, y1 + 4], radius=14, fill=(160, 152, 136, 255))
    d.rounded_rectangle([x0, y0, x1, y1], radius=10, fill=YARD)
    yy = y0 + 8
    while yy < y1 - 6:
        xx = x0 + 8 + ((yy // 24) % 2) * 14
        while xx < x1 - 10:
            d.rectangle([xx, yy, xx + 26, yy + 16], outline=(170, 162, 144, 255))
            xx += 36
        yy += 24

    # 前院小菜畦
    for i, bx in enumerate([-41.6, -39.6]):
        x = wfx(bx); y = wfy(13.2)
        d.rectangle([x - 10, y - 22, x + 10, y + 22], fill=F_SOIL_D)
        for ry_ in range(-18, 22, 8):
            d.line([(x - 8, y + ry_), (x + 8, y + ry_)], fill=F_SOIL, width=3)
            px(d, x - 4, y + ry_ - 2, (110, 170, 90, 255)); px(d, x + 3, y + ry_ - 2, (150, 200, 110, 255))

    # 乡道（南侧）
    draw_path(d, [(wfx(-48), wfy(-25.5)), (wfx(-20), wfy(-25.4)), (wfx(10), wfy(-25.6)), (wfx(48), wfy(-25.5))], 44,
              base=(182, 172, 156, 255), edge=(132, 124, 112, 255), light=(208, 198, 180, 255), seed=31)
    # 乡道中心虚线
    for x in range(wfx(-46), wfx(47), 56):
        d.rectangle([x, wfy(-25.5) - 1, x + 26, wfy(-25.5) + 1], fill=(238, 226, 184, 255))

    # 土路：乡道 → 归庐前院；前院 → 农田西门；乡道 → 公交站
    draw_path(d, [(wfx(-34), wfy(-25.5)), (wfx(-34), wfy(-8)), (wfx(-34), wfy(11.6))], 26, seed=32)
    draw_path(d, [(wfx(-33.5), wfy(11.8)), (wfx(-24), wfy(10.4)), (wfx(-15), wfy(8.2)), (wfx(-6), wfy(5.6))], 22, seed=33)
    draw_path(d, [(wfx(10), wfy(-23.4)), (wfx(10), wfy(-25.6))], 22, seed=34)

    # 待垦农田：世界 (-6…38, -12…14) → 像素 (672…1376, 256…672)
    fx0, fy0, fx1, fy1 = wfx(-6), wfy(14), wfx(38), wfy(-12)
    d.rectangle([fx0 - 6, fy0 - 6, fx1 + 6, fy1 + 6], fill=(104, 82, 58, 255))
    d.rectangle([fx0, fy0, fx1, fy1], fill=F_SOIL_D)
    for _ in range(420):
        x = rnd.randrange(fx0 + 4, fx1 - 6); y = rnd.randrange(fy0 + 4, fy1 - 6)
        d.ellipse([x, y, x + rnd.randrange(6, 22), y + rnd.randrange(3, 9)],
                  fill=rnd.choice([F_SOIL, (128, 86, 56, 255), (106, 70, 46, 255)]))
    # 2×2 世界单位的田块网格（32 像素）
    for gx in range(fx0, fx1 + 1, 32):
        d.line([(gx, fy0), (gx, fy1)], fill=(110, 76, 50, 255))
    for gy in range(fy0, fy1 + 1, 32):
        d.line([(fx0, gy), (fx1, gy)], fill=(110, 76, 50, 255))
    # 田埂高光
    d.rectangle([fx0, fy0, fx1, fy0 + 2], fill=F_SOIL_L)
    d.rectangle([fx0, fy0, fx0 + 2, fy1], fill=F_SOIL_L)
    # 田间小路（井台到西门）
    draw_path(d, [(fx0, wfy(5.6)), (wfx(8), wfy(4.6)), (wfx(16), wfy(2.2))], 16, base=(176, 140, 94, 255), edge=(132, 100, 66, 255), light=(202, 170, 122, 255), seed=35)

    # 西南竹塘：中心 (-41.8,-17.0) rx 5.3 ry 3.25（西移，避开 x=-34 的土路）
    pxc, pyc, prx, pry = wfx(-41.8), wfy(-17.0), 85, 52
    # 竹林地面暗影
    for _ in range(26):
        a = rnd.random() * math.tau; r = rnd.uniform(0.9, 1.8)
        gx = pxc + math.cos(a) * prx * r; gy = pyc + math.sin(a) * pry * r
        d.ellipse([gx - 26, gy - 14, gx + 26, gy + 14], fill=(92, 132, 76, 255))
    d.ellipse([pxc - prx - 10, pyc - pry - 8, pxc + prx + 10, pyc + pry + 8], fill=SAND)
    d.ellipse([pxc - prx, pyc - pry, pxc + prx, pyc + pry], fill=WATER_D)
    d.ellipse([pxc - prx + 6, pyc - pry + 5, pxc + prx - 6, pyc + pry - 5], fill=WATER)
    d.ellipse([pxc - prx + 20, pyc - pry + 12, pxc + prx - 34, pyc + pry - 34], fill=(104, 168, 184, 255))
    for _ in range(22):
        x = rnd.randint(pxc - prx + 16, pxc + prx - 40); y = rnd.randint(pyc - pry + 14, pyc + pry - 20)
        w = rnd.randint(8, 26)
        d.arc([x, y, x + w, y + 6], 200, 340, fill=WATER_L)
    for lx, ly in [(pxc - 34, pyc + 2), (pxc + 24, pyc + 12), (pxc - 4, pyc + 22)]:
        d.ellipse([lx - 9, ly - 5, lx + 9, ly + 5], fill=(74, 132, 84, 255))
        d.line([(lx, ly), (lx + 5, ly - 4)], fill=(108, 168, 100, 255))
    for rx_, ry_ in [(pxc - 86, pyc - 20), (pxc - 74, pyc + 24), (pxc + 78, pyc - 14), (pxc + 88, pyc + 18)]:
        d.line([(rx_, ry_), (rx_ - 1, ry_ - 16)], fill=(86, 130, 68, 255))
        d.ellipse([rx_ - 2, ry_ - 20, rx_ + 1, ry_ - 15], fill=(148, 116, 62, 255))

    # 林地散石与草地细节
    for _ in range(90):
        x = rnd.randrange(20, FW - 20); y = rnd.randrange(20, FH - 20)
        d.rectangle([x, y, x, y + 2], fill=F_GRASS_D)
        d.point((x + 2, y - 1), fill=F_GRASS_L)

    # 花
    fcols = [(232, 197, 106, 255), (232, 230, 223, 255), (214, 122, 152, 255), (170, 120, 196, 255)]
    for _ in range(70):
        x = rnd.randrange(20, FW - 20); y = rnd.randrange(20, FH - 20)
        if fx0 - 10 < x < fx1 + 10 and fy0 - 10 < y < fy1 + 10:
            continue
        c = rnd.choice(fcols)
        d.rectangle([x, y, x, y + 2], fill=(84, 126, 68, 255))
        d.rectangle([x - 1, y - 1, x + 1, y - 1], fill=c)
        px(d, x, y - 2, c)

    save(img, os.path.join(PIXEL, "Ground"), "farm_ground")


# ============================================================ 城市地面
CW, CH = 1792, 1024         # 112×64 世界单位


def wcx(x):
    return int(896 + x * 16)


def wcy(y):
    return int(512 - y * 16)


def draw_city_ground():
    img = Image.new("RGBA", (CW, CH), (152, 148, 142, 255))
    d = ImageDraw.Draw(img)
    rnd = random.Random(20261224)

    # 全市石板铺装（32 像素砖）
    for gy in range(0, CH, 32):
        for gx in range(0, CW, 32):
            off = 16 if (gy // 32) % 2 else 0
            tone = rnd.choice([(148, 144, 138, 255), (156, 152, 146, 255), (142, 138, 132, 255)])
            d.rectangle([gx + off, gy, gx + off + 30, gy + 30], fill=tone)
    for gy in range(0, CH + 1, 32):
        d.line([(0, gy), (CW, gy)], fill=(118, 114, 108, 255))
    for gx in range(0, CW + 1, 32):
        d.line([(gx, 0), (gx, CH)], fill=(118, 114, 108, 255))
    for _ in range(900):
        x = rnd.randrange(CW); y = rnd.randrange(CH)
        d.point((x, y), fill=rnd.choice([(168, 164, 156, 255), (128, 124, 118, 255)]))

    # 主街：世界 y∈[-4.5,4.5]，x∈[-54,54] → 更亮的青石长条板
    sy0, sy1 = wcy(4.5), wcy(-4.5)
    d.rectangle([wcx(-54), sy0, wcx(54), sy1], fill=(184, 178, 164, 255))
    for gy in range(sy0, sy1 + 1, 36):
        d.line([(wcx(-54), gy), (wcx(54), gy)], fill=(150, 144, 132, 255))
    xx = wcx(-54)
    row = 0
    while xx < wcx(54):
        d.line([(xx, sy0), (xx, sy1)], fill=(152, 146, 134, 255))
        xx += 48 + (row % 2) * 12
        row += 1
    # 街沿（人行道）
    for (a, b) in [(-7.0, -4.5), (4.5, 7.0)]:
        d.rectangle([wcx(-54), wcy(b), wcx(54), wcy(a)], fill=(162, 156, 146, 255))
        d.rectangle([wcx(-54), wcy(b), wcx(54), wcy(b) + 2], fill=(112, 106, 98, 255))
        d.rectangle([wcx(-54), wcy(a) - 2, wcx(54), wcy(a)], fill=(112, 106, 98, 255))
        for gx in range(wcx(-54), wcx(54), 40):
            d.line([(gx, wcy(b) + 2), (gx, wcy(a) - 2)], fill=(146, 140, 130, 255))

    # 街心广场：中心 (20,0) 半径 7
    pcx, pcy, pr = wcx(20), wcy(0), 112
    d.ellipse([pcx - pr - 8, pcy - pr - 8, pcx + pr + 8, pcy + pr + 8], fill=(150, 142, 128, 255))
    d.ellipse([pcx - pr, pcy - pr, pcx + pr, pcy + pr], fill=(198, 186, 162, 255))
    d.ellipse([pcx - pr + 14, pcy - pr + 14, pcx + pr - 14, pcy + pr - 14], fill=(184, 172, 148, 255))
    for i in range(8):
        a = i * math.pi / 4
        d.line([(pcx + math.cos(a) * 22, pcy + math.sin(a) * 22),
                (pcx + math.cos(a) * (pr - 16), pcy + math.sin(a) * (pr - 16))], fill=(152, 130, 100, 255), width=3)
    d.ellipse([pcx - 24, pcy - 24, pcx + 24, pcy + 24], fill=(196, 168, 120, 255), outline=(140, 112, 76, 255), width=3)

    # 南北支巷：x≈-26 与 x≈36，自街沿向南北延伸
    for ax in (-26, 36):
        for (y0, y1) in [(-32, -7.0), (7.0, 32)]:
            x0, x1 = wcx(ax - 1.6), wcx(ax + 1.6)
            ya, yb = wcy(y1), wcy(y0)
            d.rectangle([x0, ya, x1, yb], fill=(172, 166, 154, 255))
            for gy in range(ya, yb, 40):
                d.line([(x0, gy), (x1, gy)], fill=(140, 134, 124, 255))
            d.line([(x0, ya), (x0, yb)], fill=(116, 110, 102, 255), width=2)
            d.line([(x1, ya), (x1, yb)], fill=(116, 110, 102, 255), width=2)

    # 西口牌坊前小广场（x -55…-46）
    d.rectangle([wcx(-55), wcy(6.0), wcx(-46), wcy(-6.0)], fill=(186, 180, 166, 255))
    for gy in range(wcy(6.0), wcy(-6.0), 40):
        d.line([(wcx(-55), gy), (wcx(-46), gy)], fill=(152, 146, 134, 255))

    # 东口城门前广场
    d.rectangle([wcx(46), wcy(6.0), wcx(54), wcy(-6.0)], fill=(180, 172, 156, 255))

    save(img, os.path.join(PIXEL, "Ground"), "city_ground")


# ============================================================ 室内地板（22×13 = 352×208）
ROOM_THEMES = {
    "home": ((172, 134, 92, 255), (120, 88, 58, 255), (214, 196, 164, 255), (120, 90, 64, 255)),
    "grocery": ((196, 172, 128, 255), (150, 124, 84, 255), (214, 196, 164, 255), (128, 100, 70, 255)),
    "smith": ((116, 112, 110, 255), (82, 78, 78, 255), (120, 104, 88, 255), (70, 62, 58, 255)),
    "carpenter": ((190, 152, 104, 255), (140, 104, 66, 255), (204, 182, 148, 255), (118, 86, 58, 255)),
    "curio": ((142, 118, 102, 255), (96, 76, 66, 255), (188, 168, 140, 255), (98, 76, 60, 255)),
    "herb": ((176, 180, 156, 255), (124, 130, 108, 255), (212, 206, 180, 255), (104, 108, 86, 255)),
    "tavern": ((194, 150, 108, 255), (142, 102, 68, 255), (216, 190, 152, 255), (124, 88, 60, 255)),
}


def draw_room_floor(rid):
    floor, floor_d, wall, wall_d = ROOM_THEMES[rid]
    W_, H_ = 352, 208
    img = Image.new("RGBA", (W_, H_), floor)
    d = ImageDraw.Draw(img)
    rnd = random.Random(hash(rid) & 0xffff)

    # 地板木纹 / 砖缝
    if rid in ("smith", "herb"):
        for gy in range(0, H_, 22):
            d.line([(0, gy), (W_, gy)], fill=floor_d)
        for gx in range(0, W_, 44):
            d.line([(gx, 0), (gx, H_)], fill=floor_d)
    else:
        for gx in range(0, W_, 28):
            d.line([(gx, 0), (gx, H_)], fill=floor_d)
        for gx in range(0, W_, 28):
            for gy in range(0, H_, 60):
                d.line([(gx, gy + 30), (gx + 28, gy + 30)], fill=floor_d)
    for _ in range(420):
        x = rnd.randrange(W_); y = rnd.randrange(H_)
        d.point((x, y), fill=shade(floor, 0.92))
    for _ in range(120):
        x = rnd.randrange(W_); y = rnd.randrange(H_)
        d.point((x, y), fill=tint(floor, 0.12))

    # 顶部墙裙（后墙）
    wall_h = 62
    d.rectangle([0, 0, W_, wall_h], fill=wall)
    d.rectangle([0, 0, W_, 12], fill=shade(wall, 0.8))
    d.rectangle([0, wall_h - 10, W_, wall_h], fill=wall_d)
    d.rectangle([0, wall_h - 4, W_, wall_h], fill=shade(wall_d, 0.72))
    for gx in range(0, W_, 24):
        d.line([(gx, 12), (gx, wall_h - 10)], fill=wall_d)
    d.line([(0, 26), (W_, 26)], fill=shade(wall, 0.86))
    # 后墙小窗
    for wx_ in (70, 270):
        d.rectangle([wx_, 15, wx_ + 52, 44], fill=(70, 84, 100, 255))
        d.rectangle([wx_ + 3, 18, wx_ + 49, 41], fill=(150, 186, 202, 255))
        d.line([(wx_ + 26, 15), (wx_ + 26, 44)], fill=(90, 74, 56, 255), width=2)
        d.line([(wx_, 30), (wx_ + 52, 30)], fill=(90, 74, 56, 255), width=2)
        d.rectangle([wx_ - 4, 44, wx_ + 56, 48], fill=(110, 80, 56, 255))
    # 侧墙阴影
    d.rectangle([0, 0, 8, H_], fill=shade(wall, 0.7))
    d.rectangle([W_ - 8, 0, W_, H_], fill=shade(wall, 0.7))
    # 底边门槛（中间留门口）
    d.rectangle([0, H_ - 10, 140, H_], fill=shade(wall, 0.62))
    d.rectangle([W_ - 140, H_ - 10, W_, H_], fill=shade(wall, 0.62))
    d.rectangle([140, H_ - 10, W_ - 140, H_ - 4], fill=(92, 70, 50, 255))
    d.rectangle([140, H_ - 10, 146, H_], fill=(70, 52, 38, 255))
    d.rectangle([W_ - 146, H_ - 10, W_ - 140, H_], fill=(70, 52, 38, 255))
    save(img, os.path.join(PIXEL, "Ground"), "room_" + rid)


# ============================================================ 道具
def txt(d, cx, cy, s, size, fill, stroke=None):
    f = fnt(FONT_HEI, size)
    d.text((cx, cy), s, font=f, fill=fill, anchor="mm", stroke_width=1, stroke_fill=stroke or shade(fill, 0.45))


def draw_house_farm():
    """归庐：青瓦白墙的老宅（192×128 = 12×8 单位），门在底部中央。"""
    img = new(192, 128); d = ImageDraw.Draw(img)
    wall = (236, 228, 208, 255); wall_d = (206, 196, 172, 255)
    roof = (72, 86, 104, 255); roof_d = (48, 58, 74, 255); roof_l = (104, 120, 140, 255)
    wood = (104, 72, 46, 255)
    # 墙
    rect(d, 10, 54, 182, 124, wall)
    rect(d, 10, 54, 16, 124, wall_d)
    rect(d, 176, 54, 182, 124, wall_d)
    rect(d, 10, 112, 182, 124, (176, 164, 142, 255))   # 石基
    for x in range(12, 180, 14):
        rect(d, x, 116, x + 8, 122, (198, 186, 162, 255))
    # 瓦顶（歇山式）
    d.polygon([(4, 58), (38, 18), (154, 18), (188, 58)], fill=roof)
    d.polygon([(38, 18), (154, 18), (146, 28), (46, 28)], fill=roof_l)
    d.line([(4, 58), (38, 18), (154, 18), (188, 58)], fill=roof_d, width=3)
    d.line([(20, 58), (46, 26)], fill=roof_d, width=2)
    d.line([(172, 58), (146, 26)], fill=roof_d, width=2)
    for y in range(30, 58, 7):
        d.line([(34 - (y - 18) // 2, y), (158 + (y - 18) // 2, y)], fill=roof_d)
    # 正脊
    rect(d, 34, 15, 158, 20, roof_d)
    rect(d, 34, 15, 158, 17, roof_l)
    # 翘角
    d.polygon([(2, 54), (10, 56), (10, 62), (0, 62)], fill=roof_d)
    d.polygon([(190, 54), (182, 56), (182, 62), (192, 62)], fill=roof_d)
    # 门（双扇）
    rect(d, 76, 78, 116, 124, wood)
    rect(d, 79, 82, 95, 124, (132, 94, 60, 255))
    rect(d, 97, 82, 113, 124, (132, 94, 60, 255))
    d.line([(96, 82), (96, 124)], fill=wood, width=2)
    px(d, 91, 102, GOLD); px(d, 101, 102, GOLD)
    # 门楣与匾
    rect(d, 72, 72, 120, 78, (92, 64, 42, 255))
    rect(d, 78, 60, 114, 76, (54, 40, 30, 255))
    rect(d, 80, 62, 112, 74, (74, 56, 42, 255))
    txt(d, 96, 68, "归庐", 11, (238, 214, 150, 255), (30, 22, 16, 255))
    # 灯笼
    for lx in (66, 126):
        rect(d, lx, 62, lx + 2, 72, (70, 50, 34, 255))
        d.ellipse([lx - 5, 72, lx + 7, 86], fill=(206, 70, 52, 255))
        d.ellipse([lx - 3, 74, lx + 5, 82], fill=(248, 168, 96, 255))
        rect(d, lx - 2, 85, lx + 4, 88, GOLD)
    # 窗
    for wx_ in (26, 142):
        rect(d, wx_, 70, wx_ + 28, 96, (72, 54, 40, 255))
        rect(d, wx_ + 2, 72, wx_ + 26, 94, (146, 182, 194, 255))
        d.line([(wx_ + 14, 72), (wx_ + 14, 94)], fill=(72, 54, 40, 255), width=2)
        d.line([(wx_ + 2, 83), (wx_ + 26, 83)], fill=(72, 54, 40, 255), width=2)
        rect(d, wx_ - 2, 94, wx_ + 30, 98, (104, 72, 46, 255))
    # 石阶
    rect(d, 70, 124, 122, 128, (168, 162, 150, 255))
    rect(d, 64, 126, 128, 130, (150, 144, 132, 255))
    return add_outline(img)


def draw_barn():
    img = new(128, 112); d = ImageDraw.Draw(img)
    red = (176, 78, 58, 255); red_d = (128, 54, 40, 255); red_l = (208, 108, 82, 255)
    roof = (92, 78, 70, 255); roof_d = (62, 52, 46, 255)
    rect(d, 10, 44, 118, 108, red)
    for x in range(10, 120, 12):
        d.line([(x, 44), (x, 108)], fill=red_d)
    d.polygon([(4, 48), (30, 14), (98, 14), (124, 48)], fill=roof)
    d.polygon([(30, 14), (98, 14), (92, 24), (36, 24)], fill=(126, 110, 98, 255))
    d.line([(4, 48), (30, 14), (98, 14), (124, 48)], fill=roof_d, width=3)
    for y in range(26, 48, 7):
        d.line([(26 - (y - 14) // 2, y), (102 + (y - 14) // 2, y)], fill=roof_d)
    # 谷仓大门
    rect(d, 42, 62, 86, 108, (96, 62, 40, 255))
    rect(d, 45, 66, 63, 108, (206, 168, 108, 255)); rect(d, 65, 66, 83, 108, (192, 152, 96, 255))
    d.line([(45, 66), (83, 108)], fill=(150, 112, 68, 255), width=2)
    d.line([(83, 66), (45, 108)], fill=(150, 112, 68, 255), width=2)
    d.line([(64, 62), (64, 108)], fill=(86, 56, 36, 255), width=2)
    # 窗与干草
    rect(d, 86, 58, 100, 72, (70, 54, 40, 255))
    rect(d, 88, 60, 98, 70, (232, 196, 104, 255))
    px(d, 92, 64, (176, 130, 60, 255)); px(d, 95, 66, (176, 130, 60, 255))
    return add_outline(img)


def draw_shed():
    img = new(88, 76); d = ImageDraw.Draw(img)
    wood = (150, 116, 78, 255); wood_d = (104, 78, 52, 255); roof = (108, 100, 92, 255)
    rect(d, 8, 30, 80, 74, wood)
    for x in range(8, 82, 10):
        d.line([(x, 30), (x, 74)], fill=wood_d)
    d.polygon([(4, 34), (16, 10), (74, 6), (84, 30)], fill=roof)
    d.line([(4, 34), (16, 10), (74, 6), (84, 30)], fill=(70, 64, 58, 255), width=2)
    rect(d, 34, 44, 54, 74, (92, 66, 44, 255))
    rect(d, 37, 48, 45, 74, (122, 92, 62, 255)); rect(d, 47, 48, 51, 74, (104, 76, 50, 255))
    # 工具
    d.line([(60, 74), (66, 40)], fill=WOOD_D, width=2)
    d.ellipse([62, 36, 70, 44], fill=(150, 156, 164, 255))
    d.line([(16, 74), (14, 46)], fill=WOOD_D, width=2)
    d.rectangle([10, 42, 18, 48], fill=(150, 156, 164, 255))
    return add_outline(img)


def draw_well_old():
    img = new(40, 40); d = ImageDraw.Draw(img)
    d.ellipse([3, 22, 37, 38], fill=STONE_D)
    rect(d, 4, 26, 36, 34, STONE)
    d.ellipse([5, 21, 35, 31], fill=STONE_L)
    d.ellipse([8, 23, 32, 29], fill=(32, 30, 28, 255))
    d.ellipse([11, 24, 29, 28], fill=(52, 96, 112, 255))
    for x in range(8, 34, 7):
        d.line([(x, 29), (x, 36)], fill=STONE_D)
    rect(d, 7, 8, 10, 28, WOOD_D); rect(d, 30, 8, 33, 28, WOOD_D)
    d.line([(7, 10), (33, 10)], fill=WOOD, width=3)
    d.polygon([(2, 10), (20, 2), (38, 10)], fill=(120, 80, 50, 255))
    d.line([(2, 10), (20, 2), (38, 10)], fill=(78, 50, 32, 255), width=2)
    rect(d, 17, 12, 23, 20, WOOD_L)
    d.line([(18, 12), (18, 10)], fill=INK); d.line([(22, 12), (22, 10)], fill=INK)
    d.ellipse([6, 30, 14, 34], fill=(96, 140, 82, 255))
    return add_outline(img)


def draw_well_ruin():
    """归墟古井：更大、更古老，井水泛蓝光（48×64）。"""
    img = new(48, 64); d = ImageDraw.Draw(img)
    d.ellipse([3, 40, 45, 62], fill=(104, 100, 96, 255))
    rect(d, 4, 44, 44, 58, (142, 136, 124, 255))
    d.ellipse([5, 38, 43, 52], fill=(176, 170, 154, 255))
    d.ellipse([9, 40, 39, 49], fill=(20, 28, 36, 255))
    d.ellipse([12, 41, 36, 48], fill=(52, 110, 156, 255))
    d.ellipse([17, 42, 28, 46], fill=(122, 196, 226, 255))
    for x in (10, 19, 28, 37):
        d.line([(x, 48), (x, 57)], fill=(96, 90, 84, 255))
    for x, y in [(8, 52), (22, 56), (34, 50), (14, 46)]:
        d.rectangle([x, y, x + 5, y + 2], fill=(92, 138, 92, 255))
    # 两根石柱 + 横梁（比普通井更高）
    for px_ in (8, 36):
        rect(d, px_, 12, px_ + 5, 46, (158, 152, 140, 255))
        rect(d, px_, 12, px_ + 1, 46, (196, 190, 176, 255))
        rect(d, px_ - 2, 10, px_ + 7, 14, (128, 122, 114, 255))
    rect(d, 4, 6, 44, 12, (120, 114, 106, 255))
    rect(d, 4, 6, 44, 8, (168, 162, 150, 255))
    rect(d, 18, 3, 30, 7, (72, 92, 110, 255))
    d.line([(24, 12), (24, 30)], fill=(90, 74, 54, 255), width=1)
    rect(d, 19, 30, 27, 38, WOOD)
    rect(d, 20, 31, 26, 33, WOOD_L)
    # 符文光点
    for x, y in [(20, 16), (27, 18), (23, 20)]:
        px(d, x, y, (140, 214, 232, 255))
    return add_outline(img)


def draw_stele():
    img = new(24, 42); d = ImageDraw.Draw(img)
    rect(d, 4, 36, 20, 41, (128, 122, 112, 255))
    d.polygon([(6, 36), (6, 12), (12, 4), (18, 12), (18, 36)], fill=(156, 150, 138, 255))
    d.polygon([(6, 36), (6, 12), (12, 4), (12, 36)], fill=(188, 182, 168, 255))
    for y in (14, 20, 26):
        d.line([(10, y), (15, y)], fill=(96, 90, 82, 255))
    px(d, 12, 30, RED_SEAL); px(d, 13, 31, RED_SEAL)
    d.rectangle([4, 34, 20, 37], fill=(92, 132, 88, 255))
    return add_outline(img)


def draw_haystack():
    img = new(40, 36); d = ImageDraw.Draw(img)
    hay = (226, 188, 96, 255); hay_l = (246, 216, 132, 255); hay_d = (172, 134, 62, 255)
    d.ellipse([3, 10, 37, 34], fill=hay)
    d.pieslice([5, 4, 35, 30], 180, 360, fill=hay_l)
    for y in (14, 20, 26):
        d.arc([4, y - 6, 36, y + 6], 200, 340, fill=hay_d)
    for x in (12, 20, 28):
        d.line([(x, 8), (x - 2, 32)], fill=hay_d)
    return add_outline(img)


def draw_granary():
    img = new(96, 92); d = ImageDraw.Draw(img)
    rect(d, 14, 74, 82, 90, STONE_D)
    rect(d, 18, 70, 78, 76, STONE)
    rect(d, 16, 34, 80, 72, (168, 126, 82, 255))
    for x in range(18, 80, 12):
        d.line([(x, 34), (x, 72)], fill=(122, 88, 56, 255))
    rect(d, 16, 48, 80, 52, (108, 78, 50, 255))
    d.polygon([(10, 38), (48, 6), (86, 38)], fill=(150, 96, 62, 255))
    d.polygon([(48, 6), (86, 38), (78, 38), (48, 14)], fill=(182, 122, 80, 255))
    d.line([(10, 38), (48, 6), (86, 38)], fill=(96, 60, 38, 255), width=3)
    for y in range(16, 38, 7):
        d.line([(48 - (y - 6) * 1.2, y), (48 + (y - 6) * 1.2, y)], fill=(108, 68, 42, 255))
    rect(d, 40, 54, 56, 78, (96, 64, 42, 255))
    rect(d, 43, 58, 53, 78, (128, 92, 60, 255))
    d.ellipse([44, 30, 52, 38], fill=(232, 196, 104, 255))
    return add_outline(img)


def draw_bamboo():
    img = new(28, 58); d = ImageDraw.Draw(img)
    for i, (x, top) in enumerate([(8, 10), (14, 4), (20, 14), (11, 22), (17, 24)]):
        c = (104, 164, 88, 255) if i % 2 == 0 else (132, 190, 104, 255)
        d.line([(x, 56), (x + (i - 2), top)], fill=c, width=2)
        d.line([(x + 1, 56), (x + 1 + (i - 2), top)], fill=(72, 128, 70, 255))
        for y in range(top + 8, 56, 12):
            d.line([(x - 2, y), (x + 2, y)], fill=(64, 110, 64, 255))
        # 叶
        for ly in (top + 2, top + 8):
            d.line([(x, ly), (x - 5, ly - 3)], fill=(96, 158, 84, 255))
            d.line([(x, ly), (x + 5, ly - 4)], fill=(122, 182, 96, 255))
    return add_outline(img)


def draw_migu_tree():
    """迷谷树：树干苍白、树冠泛幽蓝，是青丘林迷谷木与迷谷枝的来源。"""
    img = new(48, 74); d = ImageDraw.Draw(img)
    trunk = (206, 190, 156, 255); trunk_d = (150, 134, 104, 255)
    rect(d, 20, 42, 29, 70, trunk)
    rect(d, 20, 42, 22, 70, (236, 222, 190, 255))
    rect(d, 27, 42, 29, 70, trunk_d)
    d.line([(20, 70), (14, 73)], fill=trunk_d, width=2)
    d.line([(29, 70), (35, 73)], fill=trunk_d, width=2)
    d.line([(24, 52), (17, 46)], fill=trunk_d, width=2)
    for x, y, rx, ry, c in [(24, 28, 18, 14, (74, 128, 126, 255)), (12, 28, 11, 11, (66, 114, 116, 255)),
                             (36, 28, 11, 11, (66, 114, 116, 255)), (18, 17, 12, 10, (92, 150, 146, 255)),
                             (31, 18, 12, 10, (92, 150, 146, 255)), (24, 10, 12, 9, (110, 170, 162, 255))]:
        d.ellipse([x - rx, y - ry, x + rx, y + ry], fill=c)
    for x, y in [(14, 12), (24, 6), (34, 14), (9, 24), (39, 24), (22, 22), (29, 28)]:
        d.ellipse([x, y, x + 4, y + 3], fill=(176, 226, 208, 255))
    # 垂下的迷谷枝花
    for x, y in [(12, 38), (34, 40), (22, 40)]:
        d.line([(x, y), (x, y + 5)], fill=(150, 134, 104, 255))
        px(d, x - 1, y + 5, (232, 244, 214, 255)); px(d, x + 1, y + 6, (232, 244, 214, 255))
    return add_outline(img)


def draw_shrine_fox():
    img = new(64, 72); d = ImageDraw.Draw(img)
    wood = (164, 86, 62, 255); wood_d = (112, 56, 40, 255)
    stone = (170, 164, 152, 255); stone_d = (124, 118, 110, 255)
    # 石基
    rect(d, 4, 62, 60, 70, stone_d); rect(d, 8, 56, 56, 64, stone)
    # 祠身
    rect(d, 14, 30, 50, 58, wood)
    for x in (20, 30, 40):
        rect(d, x, 30, x + 2, 58, wood_d)
    rect(d, 22, 36, 42, 54, (56, 38, 30, 255))
    # 狐像（白狐坐像，红围巾）
    d.polygon([(28, 52), (24, 40), (30, 44), (34, 44), (38, 40), (36, 52)], fill=(238, 232, 220, 255))
    px(d, 29, 46, INK); px(d, 34, 46, INK)
    d.ellipse([27, 41, 37, 45], fill=(238, 232, 220, 255))
    d.polygon([(28, 40), (29, 34), (32, 38)], fill=(238, 232, 220, 255))
    d.polygon([(36, 40), (35, 34), (32, 38)], fill=(238, 232, 220, 255))
    rect(d, 28, 49, 36, 51, (196, 60, 48, 255))
    # 屋顶
    d.polygon([(4, 32), (32, 8), (60, 32)], fill=(96, 104, 118, 255))
    d.polygon([(32, 8), (60, 32), (52, 32), (32, 14)], fill=(130, 140, 156, 255))
    d.line([(4, 32), (32, 8), (60, 32)], fill=(62, 68, 80, 255), width=3)
    rect(d, 28, 4, 36, 10, (74, 82, 96, 255))
    # 红绳与纸垂
    for x in (18, 32, 46):
        d.line([(x, 34), (x, 42)], fill=(226, 214, 190, 255))
        px(d, x, 42, (238, 228, 208, 255))
    return add_outline(img)


def draw_stone_lamp():
    img = new(24, 44); d = ImageDraw.Draw(img)
    rect(d, 6, 36, 18, 42, STONE_D); rect(d, 9, 22, 15, 36, STONE)
    rect(d, 4, 18, 20, 23, STONE_D); rect(d, 6, 14, 18, 19, STONE_L)
    rect(d, 8, 8, 16, 15, (66, 60, 54, 255)); rect(d, 9, 9, 15, 14, (240, 196, 110, 255))
    px(d, 12, 11, (255, 236, 180, 255))
    d.polygon([(3, 9), (12, 2), (21, 9)], fill=STONE_D)
    return add_outline(img)


def draw_hut_forest():
    img = new(104, 88); d = ImageDraw.Draw(img)
    wood = (140, 104, 68, 255); wood_d = (96, 68, 44, 255); wood_l = (176, 140, 96, 255)
    rect(d, 10, 42, 94, 86, wood)
    for x in range(12, 94, 12):
        d.line([(x, 42), (x, 86)], fill=wood_d)
    rect(d, 10, 76, 94, 86, wood_d)
    # 苔屋顶
    d.polygon([(2, 46), (26, 16), (78, 16), (102, 46)], fill=(84, 96, 76, 255))
    for x, y, rx, ry in [(26, 30, 16, 8), (50, 24, 18, 8), (74, 30, 16, 8), (38, 38, 18, 7), (66, 38, 18, 7)]:
        d.ellipse([x - rx, y - ry, x + rx, y + ry], fill=(104, 126, 88, 255))
    d.line([(2, 46), (26, 16), (78, 16), (102, 46)], fill=(52, 62, 48, 255), width=3)
    # 门与窗
    rect(d, 40, 58, 62, 86, (72, 50, 34, 255)); rect(d, 43, 61, 59, 86, (112, 80, 52, 255))
    px(d, 54, 74, GOLD)
    rect(d, 16, 56, 32, 72, (58, 46, 36, 255)); rect(d, 18, 58, 30, 70, (232, 196, 110, 255))
    d.line([(24, 58), (24, 70)], fill=(72, 54, 40, 255), width=2)
    # 烟囱+干柴
    rect(d, 78, 14, 88, 38, (140, 134, 126, 255)); rect(d, 76, 12, 90, 16, (108, 102, 96, 255))
    for i, yy in enumerate((80, 83)):
        d.line([(68 + i * 2, yy), (94, yy)], fill=WOOD_L, width=3)
    return add_outline(img)


def draw_bus_stop():
    img = new(72, 64); d = ImageDraw.Draw(img)
    wood = (120, 92, 62, 255); roof = (64, 100, 120, 255); roof_l = (96, 144, 164, 255)
    rect(d, 8, 8, 64, 14, roof); rect(d, 8, 8, 64, 10, roof_l)
    rect(d, 12, 14, 15, 60, wood); rect(d, 57, 14, 60, 60, wood)
    d.polygon([(4, 10), (36, 2), (68, 10)], fill=roof)
    # 站牌
    rect(d, 32, 16, 40, 56, (226, 226, 220, 255))
    rect(d, 33, 18, 39, 30, (64, 130, 168, 255))
    for y in (34, 38, 42, 46):
        d.line([(34, y), (38, y)], fill=INK)
    # 长椅
    rect(d, 18, 44, 56, 48, (168, 126, 82, 255)); rect(d, 18, 48, 56, 50, (120, 86, 56, 255))
    rect(d, 20, 50, 23, 58, (96, 68, 44, 255)); rect(d, 51, 50, 54, 58, (96, 68, 44, 255))
    return add_outline(img)


def draw_lamp_post():
    img = new(16, 72); d = ImageDraw.Draw(img)
    rect(d, 6, 16, 10, 70, (72, 76, 84, 255)); rect(d, 6, 16, 7, 70, (110, 116, 126, 255))
    rect(d, 4, 66, 12, 71, (58, 62, 68, 255))
    d.line([(8, 16), (8, 8)], fill=(72, 76, 84, 255), width=2)
    rect(d, 4, 6, 12, 8, (72, 76, 84, 255))
    d.ellipse([3, 8, 13, 18], fill=(250, 224, 150, 255))
    d.ellipse([5, 10, 11, 16], fill=(255, 246, 208, 255))
    return add_outline(img)


def draw_bench():
    img = new(40, 24); d = ImageDraw.Draw(img)
    rect(d, 2, 8, 38, 12, (170, 126, 80, 255)); rect(d, 2, 8, 38, 9, (204, 162, 108, 255))
    rect(d, 4, 14, 36, 18, (150, 108, 68, 255))
    rect(d, 5, 18, 8, 23, (96, 70, 46, 255)); rect(d, 32, 18, 35, 23, (96, 70, 46, 255))
    rect(d, 6, 4, 34, 8, (170, 126, 80, 255)); rect(d, 6, 4, 34, 5, (204, 162, 108, 255))
    return add_outline(img)


def draw_notice_board():
    img = new(48, 44); d = ImageDraw.Draw(img)
    wood = (132, 94, 60, 255); wood_d = (88, 60, 38, 255)
    rect(d, 20, 26, 28, 42, wood_d)
    rect(d, 3, 6, 45, 30, wood_d); rect(d, 6, 9, 42, 27, (186, 148, 100, 255))
    d.polygon([(1, 8), (24, 1), (47, 8)], fill=(86, 76, 68, 255))
    # 公告纸
    rect(d, 9, 11, 22, 24, (244, 236, 214, 255))
    for y in (14, 17, 20):
        d.line([(11, y), (20, y)], fill=(120, 104, 84, 255))
    rect(d, 26, 12, 39, 22, (232, 220, 194, 255))
    for y in (15, 18):
        d.line([(28, y), (37, y)], fill=(120, 104, 84, 255))
    px(d, 36, 20, RED_SEAL)
    return add_outline(img)


def draw_flower_bed():
    img = new(44, 22); d = ImageDraw.Draw(img)
    rect(d, 2, 10, 42, 20, (156, 150, 140, 255)); rect(d, 4, 8, 40, 12, (190, 184, 170, 255))
    for x, c in [(8, (214, 122, 152, 255)), (16, (232, 197, 106, 255)), (24, (214, 84, 66, 255)),
                 (32, (232, 230, 223, 255)), (38, (170, 120, 196, 255))]:
        d.line([(x, 10), (x, 6)], fill=(84, 130, 70, 255))
        d.ellipse([x - 3, 2, x + 3, 8], fill=c)
        px(d, x, 5, (255, 244, 200, 255))
    return add_outline(img)


def draw_archway():
    """东门老街牌坊（144×120）。"""
    img = new(144, 120); d = ImageDraw.Draw(img)
    red = (156, 62, 48, 255); red_d = (108, 40, 32, 255); stone = (176, 170, 158, 255)
    roof = (66, 84, 100, 255); roof_d = (42, 56, 70, 255)
    # 石基
    for x in (18, 114):
        rect(d, x, 100, x + 14, 116, stone)
        rect(d, x - 2, 96, x + 16, 102, (204, 198, 184, 255))
    # 立柱
    for x in (22, 118):
        rect(d, x, 30, x + 6, 102, red); rect(d, x, 30, x + 1, 102, (196, 96, 76, 255))
    # 横梁（两道）
    rect(d, 8, 34, 136, 44, red); rect(d, 8, 34, 136, 36, (196, 96, 76, 255))
    rect(d, 14, 56, 130, 64, red_d)
    # 匾额
    rect(d, 46, 38, 98, 58, (46, 38, 32, 255)); rect(d, 49, 41, 95, 55, (72, 56, 42, 255))
    txt(d, 72, 48, "东门老街", 12, (240, 214, 150, 255), (28, 20, 14, 255))
    # 主楼顶（重檐）
    d.polygon([(6, 34), (24, 14), (120, 14), (138, 34)], fill=roof)
    for y in (20, 26, 32):
        d.line([(24 - (y - 14), y), (120 + (y - 14), y)], fill=roof_d)
    d.line([(6, 34), (24, 14), (120, 14), (138, 34)], fill=roof_d, width=3)
    rect(d, 20, 10, 124, 16, roof_d); rect(d, 20, 10, 124, 12, (100, 116, 134, 255))
    d.polygon([(0, 32), (8, 34), (8, 40), (0, 40)], fill=roof_d)
    d.polygon([(144, 32), (136, 34), (136, 40), (144, 40)], fill=roof_d)
    # 灯笼
    for lx in (44, 100):
        d.line([(lx, 64), (lx, 72)], fill=INK)
        d.ellipse([lx - 6, 72, lx + 6, 88], fill=(206, 70, 52, 255))
        d.ellipse([lx - 3, 75, lx + 3, 85], fill=(248, 170, 98, 255))
        rect(d, lx - 2, 88, lx + 2, 91, GOLD)
    return add_outline(img)


def draw_city_gate():
    """临川老城门与照壁（160×128），东端收尾。"""
    img = new(160, 128); d = ImageDraw.Draw(img)
    brick = (150, 138, 122, 255); brick_d = (108, 98, 86, 255); brick_l = (184, 172, 154, 255)
    # 城墙
    rect(d, 10, 62, 150, 124, brick)
    for y in range(68, 124, 10):
        d.line([(10, y), (150, y)], fill=brick_d)
        for x in range(10 + ((y // 10) % 2) * 10, 150, 20):
            d.line([(x, y), (x, y + 10)], fill=brick_d)
    # 垛口
    for x in range(8, 148, 16):
        rect(d, x, 54, x + 9, 64, brick); rect(d, x, 54, x + 9, 56, brick_l)
    # 城门洞
    d.pieslice([58, 74, 102, 150], 180, 360, fill=(52, 42, 36, 255))
    rect(d, 58, 100, 102, 124, (52, 42, 36, 255))
    d.arc([58, 74, 102, 150], 180, 360, fill=(88, 78, 68, 255), width=3)
    # 城楼
    rect(d, 40, 30, 120, 56, (156, 70, 54, 255))
    for x in range(48, 120, 12):
        rect(d, x, 34, x + 6, 52, (110, 40, 32, 255))
    rect(d, 44, 20, 116, 32, (214, 196, 162, 255))
    d.polygon([(30, 24), (52, 6), (108, 6), (130, 24)], fill=(66, 84, 100, 255))
    d.line([(30, 24), (52, 6), (108, 6), (130, 24)], fill=(42, 56, 70, 255), width=3)
    for y in (10, 15, 20):
        d.line([(52 - (y - 6), y), (108 + (y - 6), y)], fill=(42, 56, 70, 255))
    rect(d, 66, 14, 94, 26, (46, 38, 32, 255))
    txt(d, 80, 20, "临川", 10, (240, 214, 150, 255), (28, 20, 14, 255))
    # 照壁
    rect(d, 136, 82, 152, 124, brick_l); rect(d, 139, 88, 149, 118, (170, 160, 146, 255))
    return add_outline(img)


def draw_town_house(w=96, h=92, wall=(226, 208, 186, 255), roof=(112, 76, 60, 255), seed=1):
    rnd = random.Random(seed)
    img = new(w, h); d = ImageDraw.Draw(img)
    wall_d = shade(wall, 0.82); roof_d = shade(roof, 0.72)
    rect(d, 6, 38, w - 6, h - 4, wall)
    rect(d, 6, 38, 10, h - 4, wall_d)
    rect(d, w - 10, 38, w - 6, h - 4, wall_d)
    # 两层楼
    d.polygon([(2, 40), (w // 2, 8), (w - 2, 40)], fill=roof)
    d.line([(2, 40), (w // 2, 8), (w - 2, 40)], fill=roof_d, width=3)
    for y in range(16, 40, 6):
        d.line([(w // 2 - (y - 8) * 1.2, y), (w // 2 + (y - 8) * 1.2, y)], fill=roof_d)
    rect(d, 6, 38, w - 6, 42, wall_d)
    # 窗
    for wy in (48, 72):
        for wx in (14, w - 30):
            rect(d, wx, wy, wx + 16, wy + 12, (70, 56, 44, 255))
            rect(d, wx + 2, wy + 2, wx + 14, wy + 10, (146, 180, 194, 255))
            if wy == 72:
                rect(d, wx - 2, wy + 12, wx + 18, wy + 15, (120, 88, 60, 255))
    # 门
    rect(d, w // 2 - 10, h - 28, w // 2 + 10, h - 4, (96, 66, 42, 255))
    rect(d, w // 2 - 8, h - 26, w // 2 + 8, h - 4, (136, 98, 64, 255))
    d.line([(w // 2, h - 26), (w // 2, h - 4)], fill=(96, 66, 42, 255), width=2)
    px(d, w // 2 - 3, h - 15, GOLD); px(d, w // 2 + 4, h - 15, GOLD)
    return add_outline(img)


SHOP_SPECS = {
    # id: (wall, roof, awning1, awning2, sign_bg, sign_fg, text)
    "grocery": ((232, 214, 178, 255), (106, 84, 66, 255), (184, 66, 50, 255), (238, 228, 204, 255), (60, 46, 34, 255), (244, 216, 150, 255), "拾穗杂货"),
    "smith": ((158, 150, 142, 255), (64, 62, 66, 255), (92, 94, 100, 255), (196, 190, 180, 255), (40, 40, 44, 255), (246, 170, 90, 255), "临川铁匠"),
    "carpenter": ((214, 182, 136, 255), (132, 90, 56, 255), (150, 104, 62, 255), (226, 204, 164, 255), (76, 52, 34, 255), (246, 220, 160, 255), "临川木工"),
    "curio": ((206, 196, 178, 255), (84, 70, 82, 255), (108, 72, 88, 255), (228, 214, 190, 255), (44, 34, 40, 255), (238, 206, 130, 255), "博古斋"),
    "herb": ((216, 222, 198, 255), (72, 104, 84, 255), (86, 128, 96, 255), (228, 232, 208, 255), (38, 58, 46, 255), (236, 232, 170, 255), "回春堂"),
    "tavern": ((228, 200, 160, 255), (142, 68, 50, 255), (186, 72, 52, 255), (240, 222, 186, 255), (70, 36, 28, 255), (250, 214, 140, 255), "山海食肆"),
}


def draw_shopfront(shop_id, north=False):
    wall, roof, awn1, awn2, sign_bg, sign_fg, text = SHOP_SPECS[shop_id]
    w, h = 144, 96
    img = new(w, h); d = ImageDraw.Draw(img)
    wall_d = shade(wall, 0.82); roof_d = shade(roof, 0.72); roof_l = tint(roof, 0.16)
    # 墙
    rect(d, 6, 40, w - 6, h - 3, wall)
    rect(d, 6, 40, 10, h - 3, wall_d); rect(d, w - 10, 40, w - 6, h - 3, wall_d)
    rect(d, 6, 88, w - 6, 94, shade(wall, 0.7))
    # 屋顶
    d.polygon([(2, 42), (22, 14), (w - 22, 14), (w - 2, 42)], fill=roof)
    d.polygon([(22, 14), (w - 22, 14), (w - 30, 22), (30, 22)], fill=roof_l)
    d.line([(2, 42), (22, 14), (w - 22, 14), (w - 2, 42)], fill=roof_d, width=3)
    for y in range(24, 42, 6):
        d.line([(20 - (y - 14) // 2, y), (w - 20 + (y - 14) // 2, y)], fill=roof_d)
    rect(d, 18, 11, w - 18, 16, roof_d)
    # 遮阳棚
    for i, x in enumerate(range(8, w - 8, 16)):
        c = awn1 if i % 2 == 0 else awn2
        d.polygon([(x, 42), (x + 16, 42), (x + 13, 54), (x + 3, 54)], fill=c)
    d.line([(8, 42), (w - 8, 42)], fill=INK, width=2)
    # 门（底部中央）
    rect(d, w // 2 - 16, 58, w // 2 + 16, 94, (86, 60, 40, 255))
    rect(d, w // 2 - 13, 61, w // 2 - 1, 94, (126, 92, 60, 255))
    rect(d, w // 2 + 1, 61, w // 2 + 13, 94, (116, 82, 54, 255))
    d.line([(w // 2, 61), (w // 2, 94)], fill=(86, 60, 40, 255), width=2)
    px(d, w // 2 - 5, 78, GOLD); px(d, w // 2 + 6, 78, GOLD)
    # 橱窗
    for wx_ in (14, w - 40):
        rect(d, wx_, 62, wx_ + 26, 86, (66, 50, 38, 255))
        rect(d, wx_ + 2, 64, wx_ + 24, 84, (128, 158, 172, 255))
        d.line([(wx_ + 13, 64), (wx_ + 13, 84)], fill=(66, 50, 38, 255), width=2)
        d.line([(wx_ + 2, 74), (wx_ + 24, 74)], fill=(66, 50, 38, 255), width=2)
        # 陈列
        d.ellipse([wx_ + 5, 77, wx_ + 10, 82], fill=(216, 180, 110, 255))
        d.ellipse([wx_ + 16, 78, wx_ + 21, 83], fill=(190, 90, 70, 255))
    # 门口灯笼
    for lx in (w // 2 - 24, w // 2 + 24):
        d.line([(lx, 54), (lx, 60)], fill=INK)
        d.ellipse([lx - 4, 60, lx + 4, 72], fill=(208, 72, 54, 255))
        d.ellipse([lx - 2, 62, lx + 2, 70], fill=(248, 172, 100, 255))
    if north:
        img = img.transpose(Image.FLIP_TOP_BOTTOM)
        d = ImageDraw.Draw(img)
        # 翻转后：门在上半部（y 2..38），墙 38..56，屋顶 54..82
        sign_y = 40
    else:
        sign_y = 66
    # 招牌（始终正着画）
    sw = len(text) * 13 + 16
    rect(d, w // 2 - sw // 2, sign_y - 8, w // 2 + sw // 2, sign_y + 8, (40, 32, 26, 255))
    rect(d, w // 2 - sw // 2 + 2, sign_y - 6, w // 2 + sw // 2 - 2, sign_y + 6, sign_bg)
    txt(d, w // 2, sign_y, text, 12, sign_fg, (24, 18, 14, 255))
    return add_outline(img)


# ------------------------------------------------------------ 室内家具
def draw_counter():
    img = new(104, 42); d = ImageDraw.Draw(img)
    wood = (146, 104, 66, 255); wood_l = (190, 146, 96, 255); wood_d = (96, 66, 42, 255)
    rect(d, 2, 16, 102, 40, wood)
    rect(d, 2, 12, 102, 18, wood_l); rect(d, 2, 12, 102, 13, (222, 188, 136, 255))
    for x in range(10, 100, 18):
        rect(d, x, 20, x + 12, 36, shade(wood, 0.86))
    rect(d, 2, 36, 102, 40, wood_d)
    # 台面小物
    d.ellipse([10, 4, 22, 13], fill=(232, 206, 150, 255)); d.ellipse([12, 5, 20, 11], fill=(246, 228, 182, 255))
    rect(d, 76, 4, 94, 12, (206, 200, 184, 255)); rect(d, 78, 5, 92, 10, (244, 240, 226, 255))
    return add_outline(img)


def draw_bed():
    img = new(72, 58); d = ImageDraw.Draw(img)
    wood = (126, 88, 58, 255); wood_d = (88, 60, 40, 255)
    rect(d, 4, 8, 68, 54, wood)
    rect(d, 8, 14, 64, 50, (232, 226, 208, 255))
    rect(d, 8, 14, 64, 28, (206, 220, 226, 255))      # 被子
    rect(d, 10, 12, 30, 24, (246, 242, 230, 255))     # 枕头
    rect(d, 40, 16, 62, 20, (176, 76, 62, 255))
    for y in (30, 38, 46):
        d.line([(10, y), (62, y)], fill=(214, 206, 186, 255))
    rect(d, 4, 4, 68, 10, wood_d)
    return add_outline(img)


def draw_desk_book():
    img = new(76, 58); d = ImageDraw.Draw(img)
    wood = (140, 98, 62, 255); wood_l = (182, 140, 92, 255); wood_d = (92, 62, 40, 255)
    rect(d, 4, 18, 72, 26, wood_l); rect(d, 4, 24, 72, 28, wood_d)
    rect(d, 8, 26, 14, 56, wood); rect(d, 62, 26, 68, 56, wood)
    rect(d, 40, 26, 52, 34, wood_d); rect(d, 43, 28, 49, 32, (206, 170, 100, 255))
    # 摊开的《山海经录》
    d.polygon([(22, 18), (38, 15), (38, 23), (22, 25)], fill=(244, 236, 214, 255))
    d.polygon([(38, 15), (54, 18), (54, 25), (38, 23)], fill=(232, 222, 198, 255))
    d.line([(38, 15), (38, 23)], fill=(120, 96, 66, 255))
    for y in (18, 20):
        d.line([(25, y), (35, y - 1)], fill=(120, 104, 84, 255))
        d.line([(41, y - 1), (51, y)], fill=(120, 104, 84, 255))
    rect(d, 22, 24, 54, 26, (110, 80, 98, 255))
    # 光晕
    px(d, 34, 13, (150, 214, 232, 255)); px(d, 40, 11, (190, 236, 244, 255))
    return add_outline(img)


def draw_bookcase():
    img = new(52, 76); d = ImageDraw.Draw(img)
    wood = (118, 82, 54, 255); wood_d = (80, 54, 36, 255)
    rect(d, 4, 4, 48, 74, wood)
    for sy in (8, 28, 48):
        rect(d, 7, sy, 45, sy + 17, wood_d)
        x = 9
        rnd = random.Random(sy)
        while x < 41:
            w_ = rnd.choice([4, 5, 6])
            c = rnd.choice([(176, 70, 56, 255), (86, 120, 150, 255), (206, 170, 96, 255), (110, 140, 110, 255), (150, 110, 150, 255)])
            rect(d, x, sy + 3, x + w_ - 1, sy + 16, c)
            d.line([(x, sy + 6), (x + w_ - 1, sy + 6)], fill=shade(c, 0.8))
            x += w_ + 1
    rect(d, 4, 4, 48, 7, (150, 110, 74, 255))
    return add_outline(img)


def draw_cabinet():
    img = new(44, 52); d = ImageDraw.Draw(img)
    wood = (130, 92, 60, 255); wood_d = (88, 60, 40, 255)
    rect(d, 3, 4, 41, 50, wood)
    rect(d, 3, 4, 41, 8, (168, 126, 84, 255))
    rect(d, 6, 10, 38, 26, wood_d); rect(d, 8, 12, 36, 24, (146, 106, 70, 255))
    rect(d, 6, 28, 38, 47, wood_d); rect(d, 8, 30, 20, 45, (146, 106, 70, 255)); rect(d, 22, 30, 36, 45, (146, 106, 70, 255))
    px(d, 17, 21, GOLD); px(d, 27, 37, GOLD); px(d, 31, 37, GOLD)
    return add_outline(img)


def draw_shelf(kind):
    w, h = 80, 64
    img = new(w, h); d = ImageDraw.Draw(img)
    wood = (120, 84, 56, 255); wood_d = (78, 52, 34, 255)
    rect(d, 3, 6, w - 3, h - 2, wood)
    rect(d, 3, 2, w - 3, 8, (158, 116, 76, 255))
    for sy in (22, 42):
        rect(d, 6, sy, w - 6, sy + 3, wood_d)
    rnd = random.Random(kind)
    if kind == "goods":
        for row, y in enumerate((10, 28, 46)):
            for i in range(5):
                x = 9 + i * 13
                c = rnd.choice([(206, 170, 100, 255), (190, 110, 84, 255), (120, 160, 110, 255), (150, 120, 170, 255)])
                d.rectangle([x, y + 4, x + 9, y + 14], fill=c)
                d.rectangle([x, y + 4, x + 9, y + 6], fill=shade(c, 1.15) if False else tint(c, 0.2))
    elif kind == "medicine":
        for y in (10, 30):
            for i in range(5):
                x = 8 + i * 13
                d.rectangle([x, y, x + 10, y + 8], fill=(170, 136, 96, 255))
                px(d, x + 4, y + 3, GOLD); px(d, x + 5, y + 3, GOLD)
        rect(d, 6, 42, w - 6, 60, (96, 68, 46, 255))
        for i in range(4):
            x = 10 + i * 16
            d.rectangle([x, 44, x + 12, 58], fill=(150, 116, 82, 255)); px(d, x + 6, 51, GOLD)
    elif kind == "scroll":
        for row, y in enumerate((12, 32, 50)):
            for i in range(7):
                x = 8 + i * 9
                d.line([(x, y), (x + 2, y + 12)], fill=rnd.choice([(232, 222, 196, 255), (214, 196, 160, 255)]), width=3)
                px(d, x + 1, y + 4, rnd.choice([RED_SEAL, (70, 100, 120, 255), GOLD]))
        rect(d, 6, 28, w - 6, 31, wood_d); rect(d, 6, 46, w - 6, 49, wood_d)
    else:  # jars / barrels
        for row, y in enumerate((10, 30)):
            for i in range(4):
                x = 10 + i * 16
                c = rnd.choice([(196, 152, 104, 255), (150, 170, 160, 255), (206, 120, 90, 255)])
                d.ellipse([x, y + 1, x + 12, y + 15], fill=c)
                d.rectangle([x + 3, y, x + 9, y + 3], fill=shade(c, 0.8))
                d.rectangle([x + 2, y + 8, x + 10, y + 9], fill=tint(c, 0.25))
        rect(d, 6, 27, w - 6, 30, wood_d)
        rect(d, 8, 44, w - 8, 60, (110, 80, 56, 255))
        for i in range(3):
            x = 14 + i * 20
            d.rectangle([x, 46, x + 12, 58], fill=(156, 180, 190, 255)); d.line([(x + 6, 46), (x + 6, 58)], fill=INK)
    return add_outline(img)


def draw_furnace():
    img = new(76, 68); d = ImageDraw.Draw(img)
    stone = (118, 112, 108, 255); stone_d = (80, 76, 74, 255)
    rect(d, 6, 20, 70, 64, stone)
    for y in range(26, 64, 10):
        d.line([(6, y), (70, y)], fill=stone_d)
    for x in range(14, 70, 16):
        d.line([(x, 20), (x, 64)], fill=stone_d)
    d.pieslice([20, 34, 56, 72], 180, 360, fill=(50, 36, 30, 255))
    rect(d, 20, 52, 56, 64, (50, 36, 30, 255))
    d.ellipse([26, 48, 50, 64], fill=(232, 110, 50, 255))
    d.ellipse([31, 52, 45, 62], fill=(255, 200, 90, 255))
    for sx, sy in [(30, 42), (40, 38), (48, 44)]:
        px(d, sx, sy, (255, 170, 80, 255)); px(d, sx, sy - 2, (255, 220, 150, 255))
    rect(d, 2, 14, 74, 22, (86, 80, 78, 255)); rect(d, 2, 14, 74, 16, (150, 144, 140, 255))
    # 烟囱
    rect(d, 52, 2, 64, 18, stone_d); rect(d, 50, 0, 66, 4, (64, 60, 58, 255))
    # 铁砧
    rect(d, 58, 56, 72, 62, (84, 88, 96, 255))
    return add_outline(img)


def draw_workbench():
    img = new(80, 52); d = ImageDraw.Draw(img)
    wood = (152, 110, 68, 255); wood_l = (196, 152, 100, 255); wood_d = (100, 70, 44, 255)
    rect(d, 3, 14, 77, 24, wood_l); rect(d, 3, 22, 77, 26, wood_d)
    for x in (8, 68):
        rect(d, x, 24, x + 5, 50, wood_d)
    rect(d, 8, 38, 72, 42, wood)
    # 工具
    d.line([(14, 14), (30, 6)], fill=(150, 156, 164, 255), width=3)
    rect(d, 10, 10, 18, 14, WOOD)
    rect(d, 40, 4, 62, 12, (176, 140, 96, 255)); d.line([(42, 6), (60, 6)], fill=wood_d)
    d.rectangle([66, 6, 74, 14], fill=(150, 156, 164, 255))
    return add_outline(img)


def draw_steamer():
    img = new(64, 56); d = ImageDraw.Draw(img)
    rect(d, 6, 34, 58, 52, (120, 86, 58, 255)); rect(d, 8, 32, 56, 36, (158, 116, 76, 255))
    for i, y in enumerate((22, 12)):
        d.rounded_rectangle([12, y, 52, y + 10], radius=3, fill=(214, 188, 132, 255))
        d.line([(12, y + 5), (52, y + 5)], fill=(168, 138, 86, 255))
        d.line([(20, y + 1), (20, y + 9)], fill=(168, 138, 86, 255))
        d.line([(32, y + 1), (32, y + 9)], fill=(168, 138, 86, 255))
        d.line([(44, y + 1), (44, y + 9)], fill=(168, 138, 86, 255))
    d.arc([16, 2, 26, 12], 200, 320, fill=(240, 240, 236, 255))
    d.arc([36, 0, 46, 10], 200, 320, fill=(240, 240, 236, 255))
    d.ellipse([26, 4, 38, 12], fill=(236, 232, 222, 255))
    return add_outline(img)


def draw_table_tea():
    img = new(64, 44); d = ImageDraw.Draw(img)
    wood = (146, 104, 66, 255); wood_l = (190, 148, 98, 255); wood_d = (94, 64, 42, 255)
    d.ellipse([4, 10, 60, 34], fill=wood_l)
    d.ellipse([7, 12, 57, 31], fill=wood)
    rect(d, 29, 26, 35, 42, wood_d)
    d.ellipse([10, 34, 22, 42], fill=wood_d); d.ellipse([42, 34, 54, 42], fill=wood_d)
    # 碗筷
    d.ellipse([18, 14, 30, 22], fill=(240, 236, 224, 255)); d.ellipse([21, 16, 27, 20], fill=(206, 130, 90, 255))
    d.ellipse([36, 16, 48, 24], fill=(240, 236, 224, 255)); d.ellipse([39, 18, 45, 22], fill=(120, 170, 110, 255))
    d.line([(16, 26), (30, 22)], fill=(90, 64, 42, 255)); d.line([(34, 26), (48, 23)], fill=(90, 64, 42, 255))
    return add_outline(img)


def draw_herb_plot():
    img = new(72, 44); d = ImageDraw.Draw(img)
    d.rectangle([2, 6, 70, 42], fill=(112, 76, 50, 255), outline=(86, 58, 38, 255))
    for row in range(3):
        y = 12 + row * 11
        d.line([(4, y + 4), (68, y + 4)], fill=(146, 98, 64, 255), width=2)
        for x in range(8, 66, 9):
            d.line([(x, y + 4), (x, y)], fill=(74, 130, 72, 255))
            d.ellipse([x - 3, y - 6, x + 3, y], fill=(124, 178, 96, 255))
            px(d, x, y - 4, (236, 232, 170, 255) if row != 1 else (240, 150, 110, 255))
    return add_outline(img)


def generate_props():
    props = {
        "house_farm": draw_house_farm(),
        "barn": draw_barn(),
        "shed": draw_shed(),
        "well_old": draw_well_old(),
        "well_ruin": draw_well_ruin(),
        "stele": draw_stele(),
        "haystack": draw_haystack(),
        "granary": draw_granary(),
        "bamboo": draw_bamboo(),
        "migu_tree": draw_migu_tree(),
        "shrine_fox": draw_shrine_fox(),
        "stone_lamp": draw_stone_lamp(),
        "hut_forest": draw_hut_forest(),
        "bus_stop": draw_bus_stop(),
        "lamp_post": draw_lamp_post(),
        "bench": draw_bench(),
        "notice_board": draw_notice_board(),
        "flower_bed": draw_flower_bed(),
        "archway": draw_archway(),
        "city_gate": draw_city_gate(),
        "house_town_a": draw_town_house(96, 92, (228, 212, 190, 255), (110, 78, 62, 255), 1),
        "house_town_b": draw_town_house(96, 92, (206, 204, 196, 255), (72, 92, 108, 255), 2),
        "house_town_c": draw_town_house(80, 84, (224, 200, 164, 255), (128, 72, 58, 255), 3),
        "counter": draw_counter(),
        "bed": draw_bed(),
        "desk_book": draw_desk_book(),
        "bookcase": draw_bookcase(),
        "cabinet": draw_cabinet(),
        "shelf_goods": draw_shelf("goods"),
        "shelf_medicine": draw_shelf("medicine"),
        "shelf_scroll": draw_shelf("scroll"),
        "shelf_jars": draw_shelf("jars"),
        "furnace": draw_furnace(),
        "workbench": draw_workbench(),
        "steamer": draw_steamer(),
        "table_tea": draw_table_tea(),
        "herb_plot": draw_herb_plot(),
    }
    for sid in SHOP_SPECS:
        props["shop_" + sid] = draw_shopfront(sid, north=False)
        props["shop_" + sid + "_n"] = draw_shopfront(sid, north=True)
    for name, img in props.items():
        save(img, os.path.join(PIXEL, "Props"), name)


# ============================================================ 标题
def make_title(name, text):
    img = new(760, 130)
    f = fnt(FONT_TITLE, 60)
    img = Image.alpha_composite(img, text_layer((760, 130), text, f, (43, 34, 28, 255), (380, 60),
                                                shadow=(185, 145, 74, 90), shadow_off=(3, 3), grain=True))
    d = ImageDraw.Draw(img)
    d.line([170, 104, 590, 104], fill=(185, 145, 74, 160), width=2)
    save(img, UI, name)


if __name__ == "__main__":
    draw_farm_ground()
    draw_city_ground()
    for rid in ROOM_THEMES:
        draw_room_floor(rid)
    generate_props()
    make_title("title_farm", "青禾坳 · 青禾农场")
    make_title("title_city", "临川市 · 东门老街")
    print("reality art generated")
