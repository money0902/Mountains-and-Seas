# -*- coding: utf-8 -*-
"""
山海经录 · 物品图标与 HUD 小素材生成器
运行：python Tools/generate_items.py
输出：
  Assets/Resources/Art/Items/<物品编号>.png   （24×24 像素图标，透明底）
  Assets/Resources/Art/UI/slot.png / slot_sel.png / bar_bg.png / bar_fill.png / coin.png / icon_bag.png
风格：16 PPU 像素风、墨色描边，与既有素材一致。
"""
from __future__ import annotations
import os, math
from PIL import Image, ImageDraw
from generate_pixel_art import (
    ROOT, ART, UI, new, rect, px, add_outline, save, shade, tint, C,
    INK, GOLD, GOLD_LIGHT, PARCHMENT, VERMILION, RED_SEAL,
)

ITEMS = os.path.join(ART, "Items")
os.makedirs(ITEMS, exist_ok=True)

WOOD = (150, 106, 64, 255)
WOOD_D = (104, 70, 42, 255)
WOOD_L = (190, 148, 96, 255)
STEEL = (176, 182, 190, 255)
STEEL_L = (222, 226, 232, 255)
STEEL_D = (110, 116, 126, 255)
ROCK = (156, 152, 142, 255)
ROCK_L = (196, 192, 182, 255)
ROCK_D = (108, 104, 98, 255)
GREEN = (94, 148, 76, 255)
GREEN_L = (142, 190, 96, 255)
GREEN_D = (62, 104, 58, 255)
RED = (196, 72, 58, 255)
YELLOW = (236, 192, 86, 255)
WHITE = (240, 236, 224, 255)
BLUE = (96, 150, 190, 255)
PURPLE = (150, 110, 186, 255)
BROWN = (140, 96, 62, 255)
DARK = (70, 56, 48, 255)


def cv():
    return new(24, 24)


def dr(img):
    return ImageDraw.Draw(img)


def finish(img, name):
    add_outline(img, INK, 1)
    save(img, ITEMS, name)


# ------------------------------------------------------------ 基础图形
def log_icon(top, side, end, band=None):
    img = cv(); d = dr(img)
    d.rounded_rectangle([3, 10, 20, 17], radius=2, fill=side)
    d.rectangle([4, 10, 19, 12], fill=top)
    d.ellipse([17, 9, 22, 18], fill=end)
    d.ellipse([19, 12, 20, 15], outline=side, width=1)
    if band:
        d.rectangle([8, 10, 9, 17], fill=band)
        d.rectangle([12, 10, 13, 17], fill=band)
    return img


def rock_icon(base, light, dark, flecks=()):
    img = cv(); d = dr(img)
    d.polygon([(3, 19), (5, 11), (10, 5), (17, 6), (21, 12), (20, 19)], fill=base)
    d.polygon([(6, 17), (8, 11), (12, 7), (16, 8), (12, 13), (11, 17)], fill=light)
    d.line([(3, 19), (20, 19)], fill=dark, width=2)
    d.line([(13, 9), (15, 14)], fill=dark)
    for fx, fy, fc in flecks:
        d.rectangle([fx, fy, fx + 1, fy + 1], fill=fc)
    return img


def ore_icon(color, color_l):
    return rock_icon((128, 124, 118, 255), (168, 164, 156, 255), (88, 84, 80, 255),
                     [(8, 12, color), (13, 9, color_l), (15, 15, color), (10, 16, color_l), (17, 12, color_l)])


def bar_icon(color, shine, shadow):
    img = cv(); d = dr(img)
    d.polygon([(4, 15), (7, 9), (18, 9), (21, 15), (20, 19), (5, 19)], fill=color)
    d.polygon([(7, 10), (17, 10), (15, 13), (6, 13)], fill=shine)
    d.rectangle([5, 17, 20, 19], fill=shadow)
    d.line([(5, 19), (20, 19)], fill=shadow, width=2)
    return img


def gem_icon(color, shine, cut=True):
    img = cv(); d = dr(img)
    if cut:
        d.polygon([(12, 3), (20, 9), (16, 20), (8, 20), (4, 9)], fill=color)
        d.polygon([(12, 3), (15, 9), (12, 14), (9, 9)], fill=shine)
        d.line([(4, 9), (20, 9)], fill=shade(color))
    else:
        d.ellipse([4, 5, 20, 20], fill=color)
        d.ellipse([8, 7, 13, 12], fill=shine)
    return img


def drop_icon(color, shine):
    img = cv(); d = dr(img)
    d.polygon([(12, 3), (18, 13), (17, 18), (12, 21), (7, 18), (6, 13)], fill=color)
    d.ellipse([8, 11, 13, 17], fill=shine)
    return img


def wisp_icon(color, shine):
    img = cv(); d = dr(img)
    d.ellipse([6, 9, 18, 21], fill=color)
    d.ellipse([9, 12, 14, 17], fill=shine)
    d.polygon([(10, 9), (12, 3), (15, 9)], fill=color)
    d.polygon([(15, 10), (20, 6), (18, 12)], fill=color)
    return img


def herb_icon(stem, leaf, flower=None, flower2=None):
    img = cv(); d = dr(img)
    d.line([(12, 21), (12, 9)], fill=stem, width=2)
    d.line([(12, 15), (6, 10)], fill=stem)
    d.line([(12, 13), (18, 8)], fill=stem)
    d.ellipse([3, 7, 9, 12], fill=leaf)
    d.ellipse([15, 5, 21, 10], fill=leaf)
    if flower:
        for fx, fy in [(12, 4), (9, 6), (15, 6), (12, 8), (10, 8)]:
            d.point((fx, fy), fill=flower)
        d.rectangle([10, 4, 14, 7], fill=flower)
        if flower2:
            px(d, 12, 5, flower2); px(d, 11, 6, flower2)
    return img


def mushroom_icon(cap, dot, cap_l=None):
    img = cv(); d = dr(img)
    d.rectangle([10, 13, 14, 21], fill=WHITE)
    d.rectangle([10, 13, 11, 21], fill=(214, 206, 190, 255))
    d.pieslice([3, 4, 21, 19], 180, 360, fill=cap)
    d.pieslice([5, 6, 19, 17], 180, 360, fill=cap_l or tint(cap, 0.18))
    px(d, 8, 10, dot); px(d, 14, 9, dot); px(d, 16, 12, dot); px(d, 11, 11, dot)
    d.rectangle([3, 12, 21, 13], fill=shade(cap))
    return img


def pouch_icon(seedcolor, seed2=None):
    img = cv(); d = dr(img)
    d.rounded_rectangle([5, 8, 19, 21], radius=3, fill=(214, 192, 150, 255))
    d.rectangle([6, 8, 18, 10], fill=(184, 160, 118, 255))
    d.rectangle([5, 11, 19, 12], fill=BROWN)
    d.polygon([(8, 5), (16, 5), (18, 8), (6, 8)], fill=(226, 208, 170, 255))
    for sx, sy in [(9, 15), (13, 16), (16, 14), (11, 18)]:
        d.point((sx, sy), fill=seedcolor)
        if seed2:
            d.point((sx + 1, sy + 1), fill=seed2)
    return img


def round_crop(color, leaf=GREEN, shine=None, size=8, dots=None):
    img = cv(); d = dr(img)
    cx, cy, r = 12, 14, size
    d.ellipse([cx - r, cy - r + 1, cx + r, cy + r], fill=color)
    d.ellipse([cx - r + 3, cy - r + 2, cx - 1, cy - 1], fill=shine or tint(color, 0.3))
    d.ellipse([cx - 2, 3, cx + 2, 8], fill=leaf)
    d.ellipse([cx + 1, 4, cx + 6, 8], fill=leaf)
    if dots:
        for dx, dy in [(-3, 0), (2, 2), (0, 4), (-1, -2)]:
            px(d, cx + dx, cy + dy, dots)
    return img


def fish_icon(color, belly, fin=None):
    img = cv(); d = dr(img)
    d.ellipse([4, 8, 18, 17], fill=color)
    d.ellipse([7, 13, 16, 17], fill=belly)
    d.polygon([(17, 12), (22, 7), (22, 18)], fill=fin or shade(color))
    d.polygon([(10, 8), (13, 5), (15, 8)], fill=fin or shade(color))
    px(d, 8, 11, INK)
    px(d, 9, 12, (255, 255, 255, 255))
    return img


def bowl_icon(food, rim=(180, 140, 96, 255)):
    img = cv(); d = dr(img)
    d.ellipse([3, 10, 21, 20], fill=rim)
    d.pieslice([3, 8, 21, 22], 0, 180, fill=rim)
    d.rectangle([3, 12, 21, 14], fill=shade(rim))
    d.ellipse([4, 8, 20, 14], fill=food)
    d.arc([5, 6, 10, 10], 200, 330, fill=(255, 255, 255, 210))
    d.arc([10, 4, 14, 9], 200, 330, fill=(255, 255, 255, 200))
    return img


def bottle_icon(liquid, liquid_l, cap=(140, 100, 64, 255)):
    img = cv(); d = dr(img)
    d.rounded_rectangle([8, 8, 16, 21], radius=2, fill=(206, 224, 228, 255))
    d.rectangle([10, 4, 14, 8], fill=(206, 224, 228, 255))
    d.rectangle([10, 3, 14, 4], fill=cap)
    d.rounded_rectangle([9, 11, 15, 20], radius=1, fill=liquid)
    d.line([10, 12, 10, 18], fill=liquid_l)
    return img


def scroll_icon(paper=(242, 232, 208, 255), tie=RED_SEAL, mark=INK):
    img = cv(); d = dr(img)
    d.rounded_rectangle([4, 6, 20, 19], radius=1, fill=paper)
    d.rectangle([4, 6, 20, 8], fill=(220, 206, 176, 255))
    d.rectangle([4, 17, 20, 19], fill=(220, 206, 176, 255))
    for y in (10, 12, 14):
        d.line([(9, y), (17, y)], fill=mark)
    d.rectangle([10, 5, 12, 10], fill=tie)
    return img


# ------------------------------------------------------------ 各类物品
def draw_tools():
    # 斧
    img = cv(); d = dr(img)
    d.line([(6, 21), (15, 7)], fill=WOOD, width=3)
    d.line([(6, 21), (15, 7)], fill=WOOD_L, width=1)
    d.polygon([(12, 3), (20, 5), (20, 12), (14, 10), (11, 7)], fill=STEEL)
    d.polygon([(18, 5), (20, 5), (20, 12), (18, 11)], fill=STEEL_L)
    finish(img, "TOOL_AXE")
    # 镐
    img = cv(); d = dr(img)
    d.line([(7, 21), (14, 8)], fill=WOOD, width=3)
    d.line([(7, 21), (14, 8)], fill=WOOD_L, width=1)
    d.polygon([(3, 10), (10, 4), (18, 4), (22, 9), (20, 11), (17, 7), (11, 7), (5, 12)], fill=STEEL)
    d.line([(11, 4), (18, 4)], fill=STEEL_L, width=1)
    finish(img, "TOOL_PICK")
    # 镰刀
    img = cv(); d = dr(img)
    d.line([(16, 21), (12, 8)], fill=WOOD, width=3)
    d.line([(16, 21), (12, 8)], fill=WOOD_L, width=1)
    d.polygon([(12, 3), (4, 6), (2, 13), (6, 17), (6, 11), (9, 8), (13, 7)], fill=STEEL)
    d.line([(5, 8), (3, 12)], fill=STEEL_L)
    finish(img, "TOOL_SCYTHE")
    # 锄头
    img = cv(); d = dr(img)
    d.line([(6, 21), (15, 7)], fill=WOOD, width=3)
    d.line([(6, 21), (15, 7)], fill=WOOD_L, width=1)
    d.polygon([(12, 3), (21, 6), (21, 11), (17, 8), (13, 7)], fill=STEEL)
    finish(img, "TOOL_HOE")
    # 水壶
    img = cv(); d = dr(img)
    d.rounded_rectangle([7, 10, 19, 20], radius=2, fill=(112, 150, 176, 255))
    d.rectangle([8, 11, 18, 13], fill=(160, 194, 214, 255))
    d.line([(7, 15), (3, 10)], fill=(112, 150, 176, 255), width=2)
    d.line([(3, 10), (2, 8)], fill=(160, 194, 214, 255), width=2)
    d.arc([15, 9, 22, 17], 270, 90, fill=(82, 114, 138, 255), width=2)
    finish(img, "TOOL_CAN")
    # 鱼竿
    img = cv(); d = dr(img)
    d.line([(3, 21), (18, 4)], fill=WOOD, width=2)
    d.line([(18, 4), (20, 17)], fill=(225, 225, 225, 255))
    d.ellipse([18, 16, 22, 20], outline=STEEL, width=1)
    finish(img, "TOOL_ROD")
    # 桃木剑
    img = cv(); d = dr(img)
    d.polygon([(11, 2), (15, 5), (13, 15), (10, 15)], fill=(206, 130, 110, 255))
    d.line([(11, 3), (10, 14)], fill=(236, 170, 146, 255))
    d.rectangle([7, 15, 17, 17], fill=(150, 96, 64, 255))
    d.rectangle([11, 17, 13, 21], fill=WOOD_D)
    finish(img, "WEAPON_SWORD")


def draw_mats():
    finish(log_icon(WOOD_L, WOOD, (214, 180, 126, 255)), "MAT_WOOD")
    finish(rock_icon(ROCK, ROCK_L, ROCK_D, [(8, 12, ROCK_L), (14, 9, ROCK_D)]), "MAT_STONE")
    img = cv(); d = dr(img)
    for x0, x1 in [(5, 8), (10, 14), (15, 19)]:
        d.line([(x0, 21), (x1, 4)], fill=GREEN, width=2)
    d.line([(6, 12), (18, 14)], fill=(190, 160, 104, 255), width=2)
    d.line([(10, 21), (14, 5)], fill=GREEN_L)
    finish(img, "MAT_FIBER")
    finish(drop_icon((222, 168, 72, 255), (250, 216, 130, 255)), "MAT_SAP")
    finish(log_icon((130, 106, 92, 255), (88, 70, 60, 255), (176, 150, 130, 255), band=(70, 70, 76, 255)), "MAT_HARDWOOD")
    img = cv(); d = dr(img)
    for x in (7, 11, 15, 19):
        d.rectangle([x, 3, x + 2, 21], fill=GREEN)
        d.rectangle([x, 3, x, 21], fill=GREEN_L)
        for y in (7, 13, 18):
            d.line([(x - 1, y), (x + 3, y)], fill=GREEN_D)
    finish(img, "MAT_BAMBOO")
    finish(log_icon((126, 150, 146, 255), (84, 108, 106, 255), (176, 198, 190, 255)), "MAT_QINGTAN")
    img = cv(); d = dr(img)
    d.polygon([(7, 12), (12, 7), (17, 12), (15, 19), (9, 19)], fill=(232, 168, 66, 255))
    d.ellipse([10, 11, 14, 15], fill=(255, 214, 130, 255))
    d.line([(12, 7), (12, 4)], fill=GREEN_D)
    d.ellipse([12, 3, 17, 6], fill=GREEN)
    finish(img, "MAT_SONGZHI")
    finish(log_icon((206, 188, 150, 255), (150, 132, 100, 255), (240, 228, 196, 255), band=(196, 150, 90, 255)), "MAT_MIGU_WOOD")
    finish(rock_icon((118, 140, 160, 255), (164, 186, 200, 255), (76, 96, 116, 255), [(9, 11, (150, 214, 226, 255)), (14, 13, (196, 232, 240, 255))]), "MAT_QINGQIU_STONE")
    img = cv(); d = dr(img)
    d.rounded_rectangle([6, 10, 18, 21], radius=3, fill=(226, 214, 190, 255))
    d.rectangle([8, 7, 16, 10], fill=(196, 178, 144, 255))
    d.ellipse([8, 5, 16, 9], fill=(250, 246, 232, 255))
    d.ellipse([10, 4, 14, 7], fill=(255, 255, 246, 255))
    finish(img, "MAT_YUGAO")
    finish(wisp_icon((120, 190, 120, 255), (220, 250, 200, 255)), "MAT_SPIRIT")
    finish(drop_icon((60, 52, 72, 255), (130, 124, 160, 255)), "MAT_INK_ESSENCE")


def draw_minerals():
    finish(ore_icon((208, 108, 58, 255), (246, 160, 100, 255)), "MIN_COPPER")
    finish(ore_icon((98, 96, 112, 255), (160, 160, 180, 255)), "MIN_IRON")
    finish(ore_icon((52, 50, 50, 255), (120, 120, 124, 255)), "MIN_COAL")
    finish(ore_icon((228, 232, 236, 255), (255, 255, 255, 255)), "MIN_QUARTZ")
    finish(ore_icon((232, 186, 68, 255), (255, 232, 140, 255)), "MIN_GOLD")
    finish(gem_icon((232, 240, 232, 255), (255, 255, 255, 255)), "MIN_WHITE_JADE")
    finish(ore_icon((190, 54, 46, 255), (236, 110, 96, 255)), "MIN_CINNABAR")
    finish(ore_icon((52, 96, 168, 255), (104, 160, 224, 255)), "MIN_AZURITE")
    finish(gem_icon((206, 204, 222, 255), (244, 242, 252, 255), cut=False), "MIN_MICA")
    finish(gem_icon((236, 176, 130, 255), (252, 220, 190, 255), cut=False), "MIN_CHALCEDONY")
    img = cv(); d = dr(img)
    d.ellipse([3, 5, 21, 21], fill=(132, 128, 122, 255))
    d.pieslice([3, 5, 21, 21], 180, 320, fill=(180, 176, 168, 255))
    d.line([(7, 10), (11, 14), (10, 18)], fill=INK)
    d.line([(11, 14), (16, 12), (18, 15)], fill=INK)
    d.ellipse([9, 11, 15, 17], fill=(150, 112, 190, 255))
    d.point((11, 13), fill=(226, 200, 250, 255))
    finish(img, "MIN_GEODE")
    finish(bar_icon((204, 122, 68, 255), (246, 176, 116, 255), (140, 78, 40, 255)), "MIN_COPPER_BAR")
    finish(bar_icon((124, 128, 140, 255), (196, 200, 212, 255), (78, 82, 92, 255)), "MIN_IRON_BAR")
    finish(bar_icon((228, 238, 232, 255), (255, 255, 255, 255), (170, 186, 178, 255)), "MIN_JADE_BAR")
    img = cv(); d = dr(img)
    cols = [(240, 92, 82, 255), (246, 190, 80, 255), (120, 206, 128, 255), (110, 170, 236, 255), (196, 140, 232, 255)]
    cx, cy = 12, 13
    for i, c in enumerate(cols):
        a = -math.pi / 2 + i * math.tau / 5
        x = cx + math.cos(a) * 6; y = cy + math.sin(a) * 6
        d.polygon([(cx, cy), (x, y - 2), (x + 2, y + 1), (x - 1, y + 3)], fill=c)
    d.ellipse([10, 11, 14, 15], fill=(255, 255, 240, 255))
    finish(img, "MIN_FIVE_JADE")


def draw_forage():
    img = cv(); d = dr(img)
    d.ellipse([4, 9, 20, 21], fill=GREEN_D)
    d.ellipse([6, 10, 15, 18], fill=GREEN)
    for bx, by in [(8, 12), (13, 11), (16, 15), (11, 16), (7, 16)]:
        d.ellipse([bx - 2, by - 2, bx + 2, by + 2], fill=RED)
        px(d, bx - 1, by - 1, (240, 140, 126, 255))
    finish(img, "FRG_BERRY")
    finish(herb_icon(GREEN, GREEN_L, flower=YELLOW), "FRG_DANDELION")
    img = cv(); d = dr(img)
    for lx, ly, dx in [(12, 21, 0), (10, 21, -2), (14, 21, 2)]:
        d.line([(lx, ly), (lx + dx, 10)], fill=GREEN, width=1)
        d.ellipse([lx + dx - 3, 5, lx + dx + 3, 13], fill=GREEN_L)
        d.line([(lx + dx, 7), (lx + dx, 12)], fill=GREEN_D)
    finish(img, "FRG_PLANTIAN")
    finish(mushroom_icon((150, 106, 70, 255), (222, 198, 160, 255)), "FRG_MUSHROOM_B")
    finish(mushroom_icon((196, 68, 56, 255), (250, 240, 220, 255)), "FRG_MUSHROOM_R")
    img = cv(); d = dr(img)
    d.polygon([(9, 20), (8, 10), (12, 4), (16, 10), (15, 20)], fill=(224, 206, 150, 255))
    d.polygon([(10, 20), (10, 11), (12, 7), (12, 20)], fill=(244, 230, 184, 255))
    d.line([(9, 20), (8, 15), (5, 13)], fill=(176, 150, 96, 255), width=2)
    d.polygon([(12, 20), (17, 14), (20, 9)], fill=GREEN)
    d.polygon([(12, 20), (7, 15), (4, 10)], fill=GREEN_D)
    finish(img, "FRG_SHOOT")
    img = cv(); d = dr(img)
    d.line([(12, 21), (12, 6)], fill=GREEN_D)
    for i in range(5):
        y = 18 - i * 3
        d.line([(12, y), (5 + (i % 2), y - 3)], fill=GREEN, width=2)
        d.line([(12, y), (19 - (i % 2), y - 3)], fill=GREEN_L, width=2)
    d.ellipse([10, 3, 14, 7], fill=GREEN_L)
    finish(img, "FRG_FERN")
    img = cv(); d = dr(img)
    for x0, x1 in [(8, 6), (12, 12), (16, 18)]:
        d.line([(x0, 21), (x1, 4)], fill=GREEN, width=2)
        d.line([(x0, 21), (x1, 4)], fill=GREEN_L, width=1)
        d.polygon([(x1 - 2, 4), (x1 + 2, 4), (x1 + 1, 9), (x1 - 1, 9)], fill=(240, 236, 214, 255))
    finish(img, "FRG_LEEK")
    finish(herb_icon(GREEN_D, (150, 190, 110, 255), flower=(248, 236, 170, 255), flower2=YELLOW), "FRG_ZHUYU")
    img = cv(); d = dr(img)
    d.line([(5, 20), (15, 9)], fill=(170, 130, 86, 255), width=2)
    d.line([(15, 9), (19, 5)], fill=(206, 180, 130, 255), width=2)
    for bx, by in [(8, 14), (12, 12), (16, 8)]:
        d.ellipse([bx - 3, by - 2, bx + 1, by + 2], fill=GREEN_L)
    d.ellipse([15, 3, 20, 8], fill=(250, 236, 170, 255))
    px(d, 17, 5, (255, 255, 230, 255))
    finish(img, "FRG_MIGU")
    finish(round_crop((232, 128, 68, 255), GREEN, (250, 180, 120, 255), 8), "FRG_SHATANG")
    finish(herb_icon((74, 124, 140, 255), (120, 186, 200, 255), flower=(196, 236, 246, 255)), "FRG_PINCAO")
    finish(herb_icon((104, 88, 130, 255), (168, 140, 196, 255), flower=(244, 176, 220, 255)), "FRG_XUNCAO")
    finish(mushroom_icon((178, 52, 52, 255), (240, 200, 170, 255), (206, 76, 70, 255)), "FRG_RED_ZHII")
    finish(mushroom_icon((232, 226, 210, 255), (200, 190, 170, 255), (246, 242, 232, 255)), "FRG_WHITE_ZHII")
    finish(herb_icon((70, 150, 130, 255), (130, 214, 190, 255), flower=(190, 246, 230, 255)), "FRG_YAOCAO")
    finish(herb_icon((150, 58, 46, 255), (212, 96, 74, 255), flower=(250, 150, 110, 255)), "FRG_ZHUCAO")


def draw_seeds_crops():
    real = [
        ("RADISH", (232, 232, 224, 255), (250, 246, 238, 255), (200, 100, 90, 255)),
        ("POTATO", (206, 172, 112, 255), (228, 200, 150, 255), (150, 120, 80, 255)),
        ("GREENS", (96, 160, 84, 255), (150, 200, 110, 255), (70, 120, 60, 255)),
        ("CORN", (236, 200, 90, 255), (250, 232, 150, 255), (170, 140, 50, 255)),
        ("TOMATO", (214, 70, 56, 255), (240, 110, 96, 255), (150, 40, 34, 255)),
        ("PUMPKIN", (228, 130, 50, 255), (246, 168, 84, 255), (160, 86, 30, 255)),
        ("STRAWBERRY", (214, 62, 72, 255), (240, 110, 110, 255), (150, 36, 44, 255)),
        ("WHEAT", (222, 190, 104, 255), (246, 224, 150, 255), (160, 130, 66, 255)),
        ("SUNFLOWER", (242, 198, 66, 255), (255, 228, 120, 255), (150, 104, 40, 255)),
        ("BLUEBERRY", (76, 104, 186, 255), (130, 160, 230, 255), (44, 62, 126, 255)),
    ]
    for name, c, cl, cd in real:
        finish(pouch_icon(c, cd), "SD_" + name)
        if name in ("RADISH",):
            finish(round_crop(c, GREEN, cl, 8), "CRP_" + name)
        elif name in ("POTATO",):
            finish(round_crop(c, GREEN, cl, 8, dots=cd), "CRP_" + name)
        elif name in ("GREENS",):
            img = cv(); d = dr(img)
            d.ellipse([4, 8, 14, 20], fill=c); d.ellipse([10, 8, 20, 20], fill=(116, 176, 96, 255))
            d.ellipse([8, 6, 15, 16], fill=cl); d.line([(12, 10), (12, 19)], fill=cd)
            finish(img, "CRP_" + name)
        elif name == "CORN":
            img = cv(); d = dr(img)
            d.ellipse([7, 4, 17, 21], fill=c)
            for yy in range(7, 19, 3):
                d.line([(9, yy), (15, yy)], fill=cl)
                d.line([(12, yy), (12, yy + 1)], fill=cl)
            d.polygon([(7, 12), (3, 8), (5, 19), (8, 21)], fill=GREEN)
            d.polygon([(17, 12), (21, 8), (19, 19), (16, 21)], fill=GREEN_D)
            finish(img, "CRP_" + name)
        elif name in ("TOMATO", "STRAWBERRY"):
            finish(round_crop(c, GREEN, cl, 8, dots=cd if name == "STRAWBERRY" else None), "CRP_" + name)
        elif name == "PUMPKIN":
            img = cv(); d = dr(img)
            d.ellipse([3, 8, 21, 21], fill=c)
            d.ellipse([7, 8, 12, 21], outline=cd); d.ellipse([12, 8, 17, 21], outline=cd)
            d.rectangle([11, 4, 13, 8], fill=GREEN_D)
            d.arc([10, 2, 16, 7], 180, 330, fill=GREEN)
            finish(img, "CRP_" + name)
        elif name == "WHEAT":
            img = cv(); d = dr(img)
            for x in (8, 12, 16):
                d.line([(x, 21), (x - 1, 8)], fill=cd, width=1)
                for y in (6, 9, 12):
                    d.ellipse([x - 2, y, x + 1, y + 3], fill=c)
                    px(d, x, y + 1, cl)
            finish(img, "CRP_" + name)
        elif name == "SUNFLOWER":
            img = cv(); d = dr(img)
            d.line([(12, 21), (12, 12)], fill=GREEN, width=2)
            d.ellipse([6, 6, 12, 11], fill=GREEN)
            for i in range(8):
                a = i * math.pi / 4
                px(d, 12 + int(math.cos(a) * 6), 10 + int(math.sin(a) * 6), c)
                px(d, 12 + int(math.cos(a) * 5), 10 + int(math.sin(a) * 5), cl)
            d.ellipse([9, 7, 15, 13], fill=(120, 82, 46, 255))
            finish(img, "CRP_" + name)
        else:  # BLUEBERRY
            img = cv(); d = dr(img)
            for bx, by in [(9, 13), (15, 12), (12, 17), (17, 17)]:
                d.ellipse([bx - 3, by - 3, bx + 3, by + 3], fill=c)
                px(d, bx - 1, by - 2, cl); px(d, bx, by + 1, cd)
            d.ellipse([10, 5, 15, 9], fill=GREEN)
            finish(img, "CRP_" + name)
    # 灵植
    spirit = [
        ("ZHUYU", (250, 230, 150, 255), (170, 130, 80, 255)),
        ("YAO", (150, 226, 210, 255), (90, 150, 160, 255)),
        ("ZHU", (236, 120, 96, 255), (160, 60, 46, 255)),
        ("SHATANG", (246, 160, 100, 255), (170, 100, 56, 255)),
    ]
    for name, c, cd in spirit:
        img = pouch_icon(c, cd)
        d = dr(img)
        d.ellipse([8, 13, 16, 20], outline=(200, 170, 110, 255))
        finish(img, "SD_" + name)
        finish(round_crop(c, (120, 190, 140, 255), (255, 250, 220, 255), 8, dots=(255, 255, 230, 255)), "CRP_" + {"ZHUYU": "ZHUYU", "YAO": "YAOCAO", "ZHU": "ZHUCAO", "SHATANG": "SHATANG"}[name])


def draw_fish():
    data = [
        ("FSH_CRUCIAN", (130, 148, 132, 255), (206, 214, 190, 255)),
        ("FSH_CARP", (214, 126, 78, 255), (244, 196, 140, 255)),
        ("FSH_GRASS", (128, 150, 100, 255), (208, 214, 160, 255)),
        ("FSH_SHRIMP", (236, 146, 110, 255), (250, 196, 166, 255)),
        ("FSH_CRAB", (206, 84, 58, 255), (244, 156, 126, 255)),
        ("FSH_WENYAO", (96, 160, 220, 255), (196, 230, 250, 255)),
        ("FSH_CHIRU", (206, 96, 104, 255), (246, 170, 170, 255)),
        ("FSH_LU", (120, 126, 176, 255), (190, 196, 236, 255)),
        ("FSH_HELUO", (150, 108, 168, 255), (214, 180, 230, 255)),
        ("FSH_ZHEN", (90, 150, 160, 255), (170, 220, 226, 255)),
        ("FSH_HUA", (180, 166, 124, 255), (228, 220, 184, 255)),
    ]
    for name, c, b in data:
        if name == "FSH_SHRIMP":
            img = cv(); d = dr(img)
            d.arc([4, 6, 20, 20], 30, 300, fill=c, width=4)
            d.line([(4, 8), (2, 12)], fill=b)
            d.line([(5, 11), (2, 15)], fill=b)
            d.polygon([(19, 12), (23, 10), (23, 16)], fill=c)
            px(d, 15, 8, INK)
            finish(img, name)
        elif name == "FSH_CRAB":
            img = cv(); d = dr(img)
            d.ellipse([5, 9, 19, 17], fill=c); d.ellipse([8, 10, 14, 13], fill=b)
            for sx in (-1, 1):
                d.line([(12 + sx * 5, 15), (12 + sx * 9, 19)], fill=c)
                d.line([(12 + sx * 5, 11), (12 + sx * 9, 7)], fill=c)
                d.ellipse([12 + sx * 8 - 2, 4, 12 + sx * 8 + 2, 8], fill=b)
            px(d, 10, 11, INK); px(d, 14, 11, INK)
            finish(img, name)
        elif name == "FSH_WENYAO":
            img = cv(); d = dr(img)
            d.ellipse([4, 10, 17, 17], fill=c); d.ellipse([7, 13, 15, 17], fill=b)
            d.polygon([(16, 13), (22, 8), (22, 18)], fill=b)
            d.polygon([(8, 10), (11, 3), (14, 10)], fill=(230, 240, 250, 255))
            d.polygon([(10, 10), (11, 4), (12, 10)], fill=b)
            px(d, 7, 12, INK)
            finish(img, name)
        else:
            img = fish_icon(c, b)
            if name == "FSH_CHIRU":
                d = dr(img); d.line([(10, 8), (12, 5)], fill=RED); d.line([(13, 8), (15, 5)], fill=RED)
            finish(img, name)


def draw_food():
    finish(round_crop((224, 176, 96, 255), (200, 150, 76, 255), (244, 214, 146, 255), 8), "CONS_BREAD")
    finish(bottle_icon((130, 190, 220, 255), (200, 232, 246, 255), cap=BLUE), "CONS_SPRING")
    img = cv(); d = dr(img)
    d.ellipse([4, 12, 20, 21], fill=(160, 200, 170, 255))
    d.rectangle([5, 13, 19, 15], fill=(206, 232, 214, 255))
    d.rectangle([6, 10, 18, 13], fill=(220, 236, 216, 255))
    d.arc([5, 8, 19, 13], 180, 360, fill=(120, 160, 124, 255))
    d.arc([8, 4, 12, 9], 200, 330, fill=(255, 255, 255, 200))
    d.arc([12, 3, 16, 8], 200, 330, fill=(255, 255, 255, 190))
    finish(img, "CONS_PINCHA")
    finish(bottle_icon((196, 72, 58, 255), (246, 140, 120, 255), cap=(150, 70, 50, 255)), "CONS_CHIZHI")
    img = cv(); d = dr(img)
    d.rounded_rectangle([6, 10, 18, 21], radius=3, fill=(170, 132, 96, 255))
    d.rectangle([8, 7, 16, 10], fill=(206, 170, 130, 255))
    d.ellipse([8, 4, 16, 9], fill=(238, 228, 202, 255))
    d.rectangle([9, 13, 15, 18], fill=(226, 64, 54, 255))
    d.line([(12, 13), (12, 18)], fill=(246, 230, 200, 255))
    finish(img, "CONS_HUANSHEN")
    finish(bowl_icon((238, 226, 186, 255)), "FD_ZHOU")
    img = cv(); d = dr(img)
    d.rounded_rectangle([5, 10, 19, 20], radius=3, fill=(232, 196, 128, 255))
    d.rectangle([5, 13, 19, 15], fill=(150, 104, 70, 255))
    d.ellipse([8, 6, 16, 11], fill=(250, 232, 186, 255))
    d.ellipse([10, 4, 14, 8], fill=(200, 60, 66, 255))
    finish(img, "FD_GAO")
    finish(bowl_icon((236, 168, 96, 255)), "FD_TANG")
    finish(bowl_icon((176, 142, 106, 255)), "FD_SOUP")
    finish(bowl_icon((206, 216, 196, 255)), "FD_STEW")
    img = cv(); d = dr(img)
    d.ellipse([3, 12, 21, 22], fill=(236, 232, 220, 255))
    d.ellipse([5, 13, 19, 19], fill=(244, 242, 236, 255))
    for i, (sx, sy) in enumerate([(7, 14), (11, 13), (14, 14)]):
        d.polygon([(sx, sy), (sx + 4, sy - 2), (sx + 5, sy + 2), (sx + 1, sy + 4)], fill=(236, 140, 120, 255))
        d.line([(sx + 1, sy + 1), (sx + 3, sy + 1)], fill=(250, 200, 184, 255))
    d.ellipse([15, 14, 19, 17], fill=GREEN)
    finish(img, "FD_SASHIMI")
    img = cv(); d = dr(img)
    d.ellipse([3, 11, 21, 22], fill=(206, 190, 160, 255))
    d.ellipse([5, 12, 19, 20], fill=(176, 142, 96, 255))
    for gx, gy in [(8, 14), (12, 13), (15, 15), (10, 16), (13, 17)]:
        d.ellipse([gx - 2, gy - 1, gx + 2, gy + 2], fill=GREEN)
        d.line([(gx - 1, gy), (gx + 2, gy - 2)], fill=GREEN_L)
    px(d, 16, 14, (240, 220, 140, 255))
    finish(img, "FD_FERN")
    img = cv(); d = dr(img)
    d.pieslice([3, 7, 21, 21], 180, 360, fill=(214, 156, 90, 255))
    d.ellipse([5, 10, 19, 18], fill=(232, 186, 118, 255))
    d.line([(8, 12), (12, 15)], fill=(180, 120, 70, 255))
    d.line([(16, 11), (12, 15)], fill=(180, 120, 70, 255))
    d.line([(12, 8), (13, 12)], fill=(180, 120, 70, 255))
    finish(img, "FD_PIE")


def draw_curios():
    finish(scroll_icon(), "CURI_PAGE")
    img = cv(); d = dr(img)
    d.ellipse([6, 8, 18, 21], fill=(196, 150, 106, 255))
    d.ellipse([9, 11, 15, 16], fill=(120, 84, 56, 255))
    d.ellipse([10, 3, 14, 8], fill=(196, 150, 106, 255))
    for hx in (8, 12, 16):
        px(d, hx, 6 if hx != 12 else 9, INK)
    finish(img, "CURI_XUN")
    img = cv(); d = dr(img)
    d.ellipse([4, 10, 20, 17], fill=(92, 130, 118, 255))
    d.rectangle([7, 8, 17, 11], fill=(122, 164, 148, 255))
    d.ellipse([6, 6, 10, 10], fill=(92, 130, 118, 255)); d.ellipse([14, 6, 18, 10], fill=(92, 130, 118, 255))
    d.rectangle([6, 16, 8, 21], fill=(70, 102, 92, 255)); d.rectangle([16, 16, 18, 21], fill=(70, 102, 92, 255)); d.rectangle([11, 16, 13, 21], fill=(70, 102, 92, 255))
    d.line([(7, 12), (17, 12)], fill=(190, 214, 190, 255))
    finish(img, "CURI_DING")
    img = cv(); d = dr(img)
    d.pieslice([4, 4, 20, 22], 180, 360, fill=(214, 190, 140, 255))
    d.pieslice([7, 7, 17, 19], 180, 360, fill=(176, 148, 100, 255))
    d.line([(12, 8), (12, 15)], fill=INK); d.line([(8, 11), (16, 11)], fill=INK)
    d.arc([1, 14, 8, 21], 90, 270, fill=(214, 190, 140, 255), width=2)
    d.arc([16, 14, 23, 21], 270, 90, fill=(214, 190, 140, 255), width=2)
    finish(img, "CURI_JIA")
    img = cv(); d = dr(img)
    d.ellipse([4, 4, 20, 20], fill=(150, 196, 176, 255))
    d.ellipse([8, 8, 16, 16], fill=(88, 136, 116, 255))
    d.arc([4, 4, 20, 20], 200, 330, fill=(212, 240, 224, 255), width=2)
    px(d, 12, 6, (240, 250, 230, 255))
    finish(img, "CURI_BI")
    finish(scroll_icon((232, 220, 190, 255), tie=(70, 90, 120, 255), mark=(90, 70, 50, 255)), "CURI_RUB")
    img = cv(); d = dr(img)
    d.ellipse([5, 6, 19, 20], fill=(54, 58, 70, 255))
    d.ellipse([8, 8, 15, 14], fill=(110, 120, 150, 255))
    d.ellipse([14, 14, 18, 18], fill=(80, 86, 104, 255))
    finish(img, "CURI_CHESS")
    img = cv(); d = dr(img)
    d.polygon([(4, 8), (14, 4), (21, 10), (18, 18), (6, 19)], fill=(150, 146, 136, 255))
    d.line([(7, 11), (11, 9)], fill=(108, 104, 96, 255)); d.line([(10, 15), (15, 13)], fill=(108, 104, 96, 255))
    finish(img, "CURI_DRUM")
    img = cv(); d = dr(img)
    for i, x in enumerate((5, 9, 13, 17)):
        d.rectangle([x, 5, x + 3, 20], fill=(206, 178, 120, 255))
        d.rectangle([x, 5, x, 20], fill=(232, 208, 152, 255))
        d.line([(x, 9), (x + 3, 9)], fill=(140, 110, 70, 255)); d.line([(x, 15), (x + 3, 15)], fill=(140, 110, 70, 255))
    d.line([(3, 7), (21, 7)], fill=(140, 110, 70, 255), width=2)
    finish(img, "CURI_BAMBOO")
    img = cv(); d = dr(img)
    d.rounded_rectangle([7, 4, 17, 20], radius=2, fill=(170, 206, 186, 255))
    d.rectangle([9, 6, 15, 18], fill=(120, 162, 140, 255))
    d.ellipse([9, 3, 15, 7], fill=(204, 232, 216, 255))
    d.rectangle([9, 12, 15, 13], fill=(196, 232, 212, 255))
    finish(img, "CURI_ZONG")
    img = cv(); d = dr(img)
    d.ellipse([6, 6, 18, 18], fill=(140, 196, 170, 255))
    d.ellipse([9, 9, 15, 15], fill=(226, 242, 232, 255))
    d.ellipse([11, 11, 13, 13], fill=(140, 196, 170, 255))
    d.line([(12, 3), (12, 6)], fill=(196, 60, 50, 255), width=2)
    d.rectangle([10, 19, 14, 20], fill=(196, 60, 50, 255))
    finish(img, "CURI_PENDANT")
    img = cv(); d = dr(img)
    d.rounded_rectangle([5, 3, 18, 21], radius=2, fill=(176, 130, 86, 255))
    d.rounded_rectangle([7, 5, 16, 19], radius=1, fill=(214, 176, 126, 255))
    d.line([(10, 8), (14, 8)], fill=INK); d.line([(12, 8), (12, 14)], fill=INK); d.line([(10, 14), (14, 14)], fill=INK)
    finish(img, "CURI_TALLY")
    img = cv(); d = dr(img)
    d.line([(6, 20), (16, 5)], fill=(236, 228, 208, 255), width=4)
    d.line([(6, 20), (16, 5)], fill=(206, 196, 172, 255), width=1)
    d.ellipse([14, 3, 20, 9], fill=(236, 228, 208, 255)); px(d, 16, 5, INK); px(d, 18, 6, INK)
    d.line([(6, 20), (3, 21)], fill=(206, 196, 172, 255))
    finish(img, "CURI_BONE")
    img = cv(); d = dr(img)
    d.polygon([(8, 4), (16, 4), (19, 13), (16, 19), (8, 19), (5, 13)], fill=(196, 156, 76, 255))
    d.rectangle([8, 8, 16, 9], fill=(122, 92, 44, 255))
    d.rectangle([10, 2, 14, 5], fill=(140, 106, 52, 255))
    d.ellipse([10, 19, 14, 22], fill=(122, 92, 44, 255))
    d.line([(12, 11), (12, 16)], fill=(122, 92, 44, 255))
    finish(img, "CURI_BELL")
    img = cv(); d = dr(img)
    d.line([(7, 21), (15, 8)], fill=(150, 104, 62, 255), width=2)
    d.line([(14, 9), (18, 4)], fill=(214, 190, 150, 255), width=2)
    d.ellipse([12, 3, 21, 12], fill=(246, 238, 216, 255))
    d.polygon([(14, 11), (19, 10), (17, 17), (12, 15)], fill=(214, 176, 120, 255))
    finish(img, "CURI_BRUSH")
    img = cv(); d = dr(img)
    d.ellipse([4, 4, 20, 20], fill=(150, 172, 160, 255))
    d.ellipse([6, 6, 18, 18], fill=(196, 222, 208, 255))
    d.ellipse([8, 8, 16, 16], fill=(232, 246, 238, 255))
    d.arc([9, 9, 15, 15], 40, 200, fill=(150, 172, 160, 255))
    d.line([(12, 20), (12, 22)], fill=(106, 130, 116, 255))
    finish(img, "CURI_MIRROR")


def draw_quests():
    # 书灵信物·云笺
    img = cv(); d = dr(img)
    d.polygon([(6, 3), (18, 3), (18, 17), (12, 21), (6, 17)], fill=(232, 220, 196, 255))
    d.polygon([(9, 5), (15, 5), (15, 15), (12, 18), (9, 15)], fill=(120, 170, 206, 255))
    d.line([(12, 6), (12, 14)], fill=(238, 246, 250, 255))
    d.rectangle([11, 2, 13, 5], fill=RED_SEAL)
    finish(img, "QST_BOOKMARK")
    # 墨蝶残翼
    img = cv(); d = dr(img)
    d.polygon([(12, 12), (4, 4), (5, 13), (10, 16)], fill=(58, 50, 72, 255))
    d.polygon([(12, 12), (20, 6), (19, 14), (14, 17)], fill=(86, 76, 110, 255))
    d.line([(12, 6), (12, 20)], fill=(40, 34, 48, 255), width=2)
    px(d, 7, 8, (150, 140, 190, 255)); px(d, 16, 10, (170, 160, 210, 255))
    finish(img, "QST_WING")
    # 归墟井水
    img = cv(); d = dr(img)
    d.rounded_rectangle([8, 8, 16, 21], radius=2, fill=(206, 224, 228, 255))
    d.rectangle([10, 4, 14, 8], fill=(206, 224, 228, 255)); d.rectangle([10, 3, 14, 4], fill=(120, 96, 60, 255))
    d.rounded_rectangle([9, 11, 15, 20], radius=1, fill=(80, 130, 170, 255))
    px(d, 11, 13, (180, 220, 240, 255)); px(d, 13, 15, (220, 240, 250, 255))
    finish(img, "QST_WELL")
    # 青丘狐的谢礼
    img = cv(); d = dr(img)
    d.rectangle([4, 10, 20, 20], fill=(206, 160, 100, 255))
    d.rectangle([4, 8, 20, 11], fill=(232, 196, 130, 255))
    d.rectangle([11, 8, 13, 20], fill=(196, 70, 60, 255))
    d.polygon([(12, 8), (8, 4), (12, 6), (16, 4)], fill=(196, 70, 60, 255))
    finish(img, "QST_FOX")
    # 山精核
    img = cv(); d = dr(img)
    d.ellipse([5, 5, 19, 19], fill=(110, 180, 140, 255))
    d.ellipse([8, 8, 16, 16], fill=(190, 236, 206, 255))
    d.ellipse([10, 10, 13, 13], fill=(250, 255, 240, 255))
    d.arc([3, 3, 21, 21], 200, 300, fill=(210, 246, 222, 255), width=1)
    finish(img, "QST_SPIRIT_CORE")
    finish(scroll_icon((236, 222, 188, 255), tie=(196, 60, 50, 255), mark=(120, 96, 66, 255)), "QST_MAP_ZHAOYAO")
    img = scroll_icon((226, 232, 214, 255), tie=(70, 130, 100, 255), mark=(96, 104, 80, 255))
    finish(img, "QST_MAP_QINGQIU")
    # 录师手札
    img = cv(); d = dr(img)
    d.polygon([(4, 5), (18, 4), (20, 19), (6, 20)], fill=(96, 110, 150, 255))
    d.polygon([(6, 6), (17, 5), (18, 17), (8, 18)], fill=(238, 228, 204, 255))
    for y in (8, 11, 14):
        d.line([(9, y), (16, y - 1)], fill=(120, 104, 84, 255))
    finish(img, "QST_NOTEBOOK")
    # 归庐钥匙
    img = cv(); d = dr(img)
    d.ellipse([4, 6, 14, 16], outline=(206, 170, 90, 255), width=3)
    d.line([(13, 14), (20, 21)], fill=(206, 170, 90, 255), width=3)
    d.line([(17, 19), (20, 16)], fill=(232, 200, 120, 255), width=2)
    d.line([(15, 17), (18, 14)], fill=(232, 200, 120, 255), width=1)
    finish(img, "QST_HOME_KEY")
    # 临川公交卡
    img = cv(); d = dr(img)
    d.rounded_rectangle([3, 7, 21, 18], radius=2, fill=(86, 140, 176, 255))
    d.rectangle([3, 10, 21, 12], fill=(232, 236, 226, 255))
    d.rectangle([5, 13, 10, 16], fill=(232, 200, 120, 255))
    finish(img, "QST_BUS_CARD")


# ------------------------------------------------------------ HUD 小素材
def draw_hud():
    slot = new(40, 40)
    d = ImageDraw.Draw(slot)
    d.rounded_rectangle([1, 1, 38, 38], radius=6, fill=(250, 242, 222, 235), outline=INK, width=2)
    d.rounded_rectangle([4, 4, 35, 35], radius=4, outline=(185, 145, 74, 140), width=1)
    save(slot, UI, "slot")
    sel = new(40, 40)
    d = ImageDraw.Draw(sel)
    d.rounded_rectangle([1, 1, 38, 38], radius=6, outline=(184, 56, 42, 255), width=3)
    d.rounded_rectangle([5, 5, 34, 34], radius=3, outline=(222, 150, 90, 200), width=1)
    save(sel, UI, "slot_sel")
    bar_bg = new(24, 24)
    d = ImageDraw.Draw(bar_bg)
    d.rounded_rectangle([1, 1, 22, 22], radius=5, fill=(38, 30, 24, 235), outline=(185, 145, 74, 230), width=2)
    save(bar_bg, UI, "bar_bg")
    bar_fill = new(24, 24)
    d = ImageDraw.Draw(bar_fill)
    d.rounded_rectangle([1, 2, 22, 21], radius=4, fill=(112, 164, 92, 255), outline=(74, 118, 66, 255), width=1)
    d.line([4, 5, 19, 5], fill=(168, 208, 128, 255))
    save(bar_fill, UI, "bar_fill")
    coin = new(20, 20)
    d = ImageDraw.Draw(coin)
    d.ellipse([1, 1, 18, 18], fill=(232, 196, 106, 255), outline=INK, width=1)
    d.ellipse([4, 4, 15, 15], outline=(160, 120, 56, 255), width=1)
    d.rectangle([9, 6, 10, 13], fill=(120, 86, 40, 255))
    d.rectangle([6, 9, 13, 10], fill=(120, 86, 40, 255))
    save(coin, UI, "coin")
    save(coin, UI, "icon_coin")
    # 交互提示纸签
    prompt = new(32, 24)
    d = ImageDraw.Draw(prompt)
    d.rounded_rectangle([1, 1, 30, 22], radius=7, fill=(250, 242, 222, 244), outline=(43, 34, 28, 255), width=2)
    save(prompt, UI, "prompt_bg")
    # 获得提示底
    toast = new(32, 24)
    d = ImageDraw.Draw(toast)
    d.rounded_rectangle([1, 1, 30, 22], radius=6, fill=(37, 30, 25, 226), outline=(185, 145, 74, 200), width=1)
    save(toast, UI, "toast_bg")


def draw_recolor_npcs():
    """店主 / 街坊像素小人：用已有 npc1~6 做色相偏移生成 npc7~npc15，尺寸与枢轴规则不变。"""
    npc_dir = os.path.join(ROOT, "Assets", "Resources", "Art", "Pixel", "NPC")
    import colorsys

    def shift(img, dh, ds=1.0, dv=1.0):
        out = img.convert("RGBA")
        px_data = out.load()
        w, h = out.size
        for y in range(h):
            for x in range(w):
                r, g, b, a = px_data[x, y]
                if a == 0:
                    continue
                # 只调整有彩色（非近灰）像素，皮色 / 墨线保持
                mx, mn = max(r, g, b), min(r, g, b)
                if mx - mn < 28:
                    continue
                hh, ss, vv = colorsys.rgb_to_hsv(r / 255.0, g / 255.0, b / 255.0)
                hh = (hh + dh) % 1.0
                ss = max(0.0, min(1.0, ss * ds))
                vv = max(0.0, min(1.0, vv * dv))
                rr, gg, bb = colorsys.hsv_to_rgb(hh, ss, vv)
                px_data[x, y] = (int(rr * 255), int(gg * 255), int(bb * 255), a)
        return out

    # npc7~npc12 = 店主（由 npc1~6 偏移色相得到）；npc13~npc15 = 街坊
    plan = [(1, 7, 0.08, 1.0), (2, 8, 0.5, 0.95), (3, 9, 0.55, 1.0), (4, 10, 0.42, 0.92),
            (5, 11, 0.75, 1.0), (6, 12, 0.12, 0.95), (1, 13, 0.55, 0.9), (2, 14, 0.3, 0.9), (3, 15, 0.85, 0.9)]
    for src, dst, dh, dv in plan:
        for dname in ("down", "up", "side"):
            p = os.path.join(npc_dir, "npc%d_%s.png" % (src, dname))
            if not os.path.exists(p):
                continue
            im = Image.open(p).convert("RGBA")
            shift(im, dh, 1.0, dv).save(os.path.join(npc_dir, "npc%d_%s.png" % (dst, dname)))


if __name__ == "__main__":
    draw_tools(); draw_mats(); draw_minerals(); draw_forage(); draw_seeds_crops()
    draw_fish(); draw_food(); draw_curios(); draw_quests(); draw_hud(); draw_recolor_npcs()
    n = len([f for f in os.listdir(ITEMS) if f.endswith(".png")])
    print("items generated:", n)
