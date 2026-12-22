# -*- coding: utf-8 -*-
"""
山海经录 · 像素素材生成器
运行：python Tools/generate_pixel_art.py
输出：Assets/Resources/Art/Pixel/... 与 Assets/Resources/Art/UI/...
所有素材均为程序绘制，可随时重新生成。
"""
from __future__ import annotations
import os, math, random
from PIL import Image, ImageDraw, ImageFilter, ImageChops, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
ART = os.path.join(ROOT, "Assets", "Resources", "Art")
PIXEL = os.path.join(ART, "Pixel")
UI = os.path.join(ART, "UI")
for sub in ["Player", "NPC", "Props", "Ground"]:
    os.makedirs(os.path.join(PIXEL, sub), exist_ok=True)
os.makedirs(UI, exist_ok=True)

# ---------------------------------------------------------------- palette
INK = (43, 34, 28, 255)
INK_SOFT = (74, 59, 47, 255)
INK_LIGHT = (112, 94, 76, 255)
PARCHMENT = (239, 227, 200, 255)
PARCHMENT_DARK = (214, 196, 162, 255)
GOLD = (185, 145, 74, 255)
GOLD_LIGHT = (222, 186, 112, 255)
VERMILION = (163, 58, 43, 255)
RED_SEAL = (168, 48, 38, 255)

SKIN = [(242, 201, 160, 255), (214, 155, 108, 255), (168, 107, 69, 255)]
SKIN_SHADE = [(222, 172, 128, 255), (188, 128, 84, 255), (140, 84, 50, 255)]
SKIN_LIGHT = [(255, 226, 194, 255), (236, 184, 142, 255), (194, 136, 94, 255)]

HAIR = [
    (43, 43, 51, 255),      # 0 墨黑
    (107, 66, 38, 255),     # 1 栗棕
    (232, 197, 106, 255),   # 2 麦金
    (192, 74, 58, 255),     # 3 朱红
    (127, 183, 217, 255),   # 4 霜蓝
    (138, 107, 181, 255),   # 5 紫藤
    (95, 158, 110, 255),    # 6 青苔
    (232, 230, 223, 255),   # 7 雪白
]
HAIR_NAMES = ["墨黑", "栗棕", "麦金", "朱红", "霜蓝", "紫藤", "青苔", "雪白"]

OUTFIT = [
    (62, 90, 138, 255),     # 0 靛青
    (184, 69, 47, 255),     # 1 朱砂
    (63, 138, 122, 255),    # 2 竹青
    (122, 63, 99, 255),     # 3 梅紫
    (201, 154, 63, 255),    # 4 秋香
    (79, 122, 69, 255),     # 5 松绿
    (232, 226, 212, 255),   # 6 素白
    (58, 58, 68, 255),      # 7 玄墨
]
OUTFIT_NAMES = ["靛青", "朱砂", "竹青", "梅紫", "秋香", "松绿", "素白", "玄墨"]


def C(color, a=255):
    return (color[0], color[1], color[2], a)


def shade(color, f=0.75):
    return (max(0, min(255, int(color[0] * f))),
            max(0, min(255, int(color[1] * f))),
            max(0, min(255, int(color[2] * f))), 255)


def tint(color, f=0.35):
    return (max(0, min(255, int(color[0] + (255 - color[0]) * f))),
            max(0, min(255, int(color[1] + (255 - color[1]) * f))),
            max(0, min(255, int(color[2] + (255 - color[2]) * f))), 255)


def new(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def rect(d, x0, y0, x1, y1, fill):
    d.rectangle([x0, y0, x1, y1], fill=fill)


def px(d, x, y, fill):
    d.point((x, y), fill=fill)


def add_outline(img, color=INK, thickness=1):
    """给不透明像素外加一圈描边。"""
    out = img
    for _ in range(thickness):
        a = out.getchannel("A")
        dil = a.filter(ImageFilter.MaxFilter(3))
        edge = ImageChops.subtract(dil, a)
        line = Image.new("RGBA", out.size, color)
        line.putalpha(edge)
        out = Image.alpha_composite(line, out)
    return out


def save(img, folder, name):
    path = os.path.join(folder, name + ".png")
    img.save(path)
    return path


# ---------------------------------------------------------------- body
def body_pose(gender, frame, direction):
    """返回 (left_leg, right_leg, left_arm, right_arm) 的矩形。"""
    if direction == 2:  # side
        if frame == 1:
            return ((5, 16, 7, 21), (8, 16, 10, 21), (9, 10, 10, 15), (10, 9, 11, 14))
        if frame == 2:
            return ((7, 16, 9, 21), (6, 16, 8, 21), (9, 11, 10, 16), (10, 10, 11, 15))
        return ((6, 16, 8, 21), (8, 16, 10, 21), (9, 10, 10, 15), (10, 10, 11, 15))
    if frame == 1:
        return ((4, 16, 6, 21), (9, 16, 11, 21), (2, 9, 3, 14), (12, 11, 13, 16))
    if frame == 2:
        return ((6, 16, 8, 21), (8, 16, 10, 21), (2, 11, 3, 16), (12, 9, 13, 14))
    return ((5, 16, 7, 21), (8, 16, 10, 21), (2, 10, 3, 15), (12, 10, 13, 15))


def draw_body(gender, skin, direction, frame):
    img = new(16, 24)
    d = ImageDraw.Draw(img)
    sk, sh, hi = SKIN[skin], SKIN_SHADE[skin], SKIN_LIGHT[skin]
    wide = gender == 0
    left_leg, right_leg, left_arm, right_arm = body_pose(gender, frame, direction)

    if direction == 2:
        # 侧身：头略偏右，露出鼻尖
        rect(d, 5, 2, 11, 8, sk)
        rect(d, 5, 2, 6, 8, hi)
        rect(d, 10, 3, 11, 7, sh)
        px(d, 12, 6, sk)          # 鼻尖
        rect(d, 7, 9, 9, 9, sh)   # 脖子
        rect(d, 6, 10, 10, 15, sk)
        rect(d, 6, 10, 7, 15, hi)
        # 腿
        for (x0, y0, x1, y1) in (left_leg, right_leg):
            rect(d, x0, y0, x1, y1, sk)
            rect(d, x0, y0, x0, y1, hi)
        # 手臂
        for (x0, y0, x1, y1) in (left_arm, right_arm):
            rect(d, x0, y0, x1, y1, sk)
        # 鞋
        rect(d, left_leg[0] - 1, 22, left_leg[2] + 1, 23, (70, 48, 34, 255))
        rect(d, right_leg[0] - 1, 22, right_leg[2] + 1, 23, (70, 48, 34, 255))
        # 五官
        px(d, 9, 6, INK)
        px(d, 9, 7, (154, 82, 68, 255))
        px(d, 7, 7, (232, 148, 132, 180))
        return add_outline(img)

    # 正面 / 背面
    rect(d, 4, 2, 11, 8, sk)
    rect(d, 4, 2, 5, 8, hi)
    rect(d, 10, 3, 11, 8, sh)
    px(d, 3, 5, sk); px(d, 12, 5, sk)  # 耳朵
    rect(d, 7, 9, 8, 9, sh)            # 脖子
    # 躯干
    rect(d, 5, 10, 10, 15, sk)
    rect(d, 5, 10, 6, 15, hi)
    rect(d, 9, 11, 10, 15, sh)
    if wide:
        rect(d, 4, 10, 4, 15, sk)
        rect(d, 11, 10, 11, 15, sk)
    # 腿
    for (x0, y0, x1, y1) in (left_leg, right_leg):
        rect(d, x0, y0, x1, y1, sk)
        rect(d, x0, y0, x0, y1, hi)
        rect(d, x1, y0, x1, y1, sh)
    # 手臂
    for (x0, y0, x1, y1) in (left_arm, right_arm):
        rect(d, x0, y0, x1, y1, sk)
        rect(d, x0, y0, x0, y1, hi)
    # 手
    px(d, left_arm[0], left_arm[3] + 1, sk)
    px(d, right_arm[2], right_arm[3] + 1, sk)
    # 鞋
    rect(d, left_leg[0] - 1, 22, left_leg[2] + 1, 23, (70, 48, 34, 255))
    rect(d, right_leg[0] - 1, 22, right_leg[2] + 1, 23, (70, 48, 34, 255))
    # 五官
    if direction == 0:
        px(d, 6, 6, INK); px(d, 9, 6, INK)
        px(d, 7, 7, (154, 82, 68, 255))
        px(d, 5, 7, (232, 148, 132, 180)); px(d, 10, 7, (232, 148, 132, 180))
    return add_outline(img)


# ---------------------------------------------------------------- hair
def draw_hair(style, color, direction):
    img = new(16, 24)
    d = ImageDraw.Draw(img)
    base = color
    dark = shade(color, 0.72)
    lite = tint(color, 0.32)

    if direction == 2:
        # 侧面
        if style == 0:  # 短发
            rect(d, 4, 0, 12, 3, base)
            rect(d, 4, 0, 11, 1, lite)
            rect(d, 4, 3, 5, 6, base)
            rect(d, 11, 2, 12, 4, base)
            rect(d, 12, 3, 12, 6, dark)
            px(d, 13, 4, base)
        elif style == 1:  # 波波头
            rect(d, 4, 0, 12, 4, base)
            rect(d, 4, 0, 11, 1, lite)
            rect(d, 4, 4, 5, 8, base)
            rect(d, 11, 3, 12, 8, base)
            rect(d, 12, 5, 12, 8, dark)
        elif style == 2:  # 马尾
            rect(d, 4, 0, 12, 3, base)
            rect(d, 4, 0, 11, 1, lite)
            rect(d, 4, 3, 5, 6, base)
            rect(d, 11, 2, 12, 4, base)
            rect(d, 12, 3, 14, 9, base)
            rect(d, 13, 4, 14, 8, dark)
            rect(d, 12, 3, 12, 4, GOLD)
        else:  # 长发
            rect(d, 4, 0, 12, 4, base)
            rect(d, 4, 0, 11, 1, lite)
            rect(d, 3, 3, 4, 13, base)
            rect(d, 11, 3, 13, 14, base)
            rect(d, 12, 5, 13, 13, dark)
        return add_outline(img)

    # 正面 / 背面
    if style == 0:
        rect(d, 3, 0, 12, 3, base)
        rect(d, 4, 0, 10, 1, lite)
        rect(d, 3, 3, 3, 5, base)
        rect(d, 12, 3, 12, 5, base)
        # 碎刘海
        for x, y in [(5, 3), (7, 3), (9, 3), (11, 3), (4, 4), (12, 4)]:
            px(d, x, y, base)
        rect(d, 7, 0, 8, 0, lite)
        if direction == 1:
            rect(d, 4, 2, 11, 8, base)
            rect(d, 4, 2, 5, 8, lite)
            rect(d, 10, 3, 11, 8, dark)
    elif style == 1:
        rect(d, 3, 0, 12, 4, base)
        rect(d, 4, 0, 10, 1, lite)
        rect(d, 3, 4, 4, 8, base)
        rect(d, 11, 4, 12, 8, base)
        rect(d, 3, 7, 4, 8, dark)
        rect(d, 11, 7, 12, 8, dark)
        for x in [5, 7, 9, 11]:
            px(d, x, 4, base)
        if direction == 1:
            rect(d, 4, 2, 11, 9, base)
            rect(d, 4, 2, 5, 9, lite)
            rect(d, 10, 3, 11, 9, dark)
    elif style == 2:
        rect(d, 3, 0, 12, 3, base)
        rect(d, 4, 0, 10, 1, lite)
        rect(d, 3, 3, 3, 6, base)
        rect(d, 12, 3, 12, 5, base)
        rect(d, 13, 4, 14, 10, base)
        rect(d, 13, 7, 14, 10, dark)
        rect(d, 12, 3, 12, 4, GOLD)
        for x in [5, 7, 9, 11]:
            px(d, x, 3, base)
        if direction == 1:
            rect(d, 4, 2, 11, 8, base)
            rect(d, 4, 2, 5, 8, lite)
            rect(d, 10, 3, 11, 8, dark)
            rect(d, 13, 4, 14, 10, base)
    else:
        rect(d, 3, 0, 12, 4, base)
        rect(d, 4, 0, 10, 1, lite)
        rect(d, 2, 4, 3, 13, base)
        rect(d, 12, 4, 13, 13, base)
        rect(d, 2, 9, 3, 13, dark)
        rect(d, 12, 9, 13, 13, dark)
        for x in [5, 7, 9, 11]:
            px(d, x, 4, base)
        if direction == 1:
            rect(d, 3, 2, 12, 14, base)
            rect(d, 3, 2, 4, 14, lite)
            rect(d, 11, 3, 12, 14, dark)
    return add_outline(img)


# ---------------------------------------------------------------- outfit
def draw_outfit(gender, color, direction, frame):
    img = new(16, 24)
    d = ImageDraw.Draw(img)
    base = color
    dark = shade(color, 0.70)
    lite = tint(color, 0.22)
    trim = GOLD if color != GOLD else PARCHMENT
    left_leg, right_leg, left_arm, right_arm = body_pose(gender, frame, direction)
    female = gender == 1

    if direction == 2:
        rect(d, 5, 10, 10, 15, base)
        rect(d, 5, 10, 6, 15, lite)
        rect(d, 9, 10, 10, 15, dark)
        rect(d, 6, 9, 9, 10, trim)
        # 袖
        for (x0, y0, x1, y1) in (left_arm, right_arm):
            rect(d, x0, y0, x1, y1 - 1, base)
            rect(d, x0, y0, x0, y1 - 1, lite)
        # 下装
        if female:
            rect(d, 4, 16, 11, 18, base)
            rect(d, 3, 18, 12, 19, dark)
            rect(d, 4, 16, 5, 18, lite)
            # 小腿与靴
            for (x0, y0, x1, y1) in (left_leg, right_leg):
                rect(d, x0, 19, x1, 21, base)
                rect(d, x0 - 1, 22, x1 + 1, 23, dark)
        else:
            for (x0, y0, x1, y1) in (left_leg, right_leg):
                rect(d, x0, 16, x1, 21, base)
                rect(d, x0, 16, x0, 21, lite)
                rect(d, x1, 16, x1, 21, dark)
                rect(d, x0 - 1, 22, x1 + 1, 23, dark)
        rect(d, 6, 15, 9, 15, trim)
        return add_outline(img)

    # 正面 / 背面
    rect(d, 5, 10, 10, 15, base)
    rect(d, 5, 10, 6, 15, lite)
    rect(d, 9, 10, 10, 15, dark)
    # 袖子
    for (x0, y0, x1, y1) in (left_arm, right_arm):
        rect(d, x0, y0, x1, y1 - 1, base)
        rect(d, x0, y0, x0, y1 - 1, lite)
        rect(d, x1, y0, x1, y1 - 1, dark)
    # 领口 / 腰带
    rect(d, 6, 9, 9, 10, trim)
    rect(d, 5, 14, 10, 15, dark)
    if direction == 1:
        rect(d, 7, 11, 8, 14, dark)  # 背带
    # 下装
    if female:
        # 短裙 / 长裙
        rect(d, 4, 16, 11, 18, base)
        rect(d, 3, 18, 12, 19, dark)
        rect(d, 4, 16, 5, 18, lite)
        for (x0, y0, x1, y1) in (left_leg, right_leg):
            rect(d, x0, 19, x1, 21, base)
            rect(d, x0, 19, x0, 21, lite)
            rect(d, x0 - 1, 22, x1 + 1, 23, dark)
    else:
        for (x0, y0, x1, y1) in (left_leg, right_leg):
            rect(d, x0, 16, x1, 21, base)
            rect(d, x0, 16, x0, 21, lite)
            rect(d, x1, 16, x1, 21, dark)
            rect(d, x0 - 1, 22, x1 + 1, 23, dark)
    # 腰带扣
    px(d, 7, 14, trim); px(d, 8, 14, trim)
    return add_outline(img)


# ---------------------------------------------------------------- player generation
def generate_player():
    for gender in (0, 1):
        for skin in range(3):
            for direction in range(3):
                for frame in range(3):
                    img = draw_body(gender, skin, direction, frame)
                    save(img, os.path.join(PIXEL, "Player"),
                         f"body_g{gender}_s{skin}_{['down','up','side'][direction]}_{frame}")
    for style in range(4):
        for color in range(8):
            for direction in range(3):
                img = draw_hair(style, HAIR[color], direction)
                save(img, os.path.join(PIXEL, "Player"),
                     f"hair_h{style}_c{color}_{['down','up','side'][direction]}")
    for color in range(8):
        for direction in range(3):
            for frame in range(3):
                for gender in (0, 1):
                    img = draw_outfit(gender, OUTFIT[color], direction, frame)
                    save(img, os.path.join(PIXEL, "Player"),
                         f"outfit_g{gender}_c{color}_{['down','up','side'][direction]}_{frame}")


# ---------------------------------------------------------------- NPCs
NPC_DEFS = {
    1: dict(name="RIBBON", skin=0, gender=1, hair=3, hair_color=(150, 205, 232, 255),
            outfit=(62, 90, 138, 255), accent=(201, 154, 63, 255), style="dress",
            hat="ribbon", cape=None),
    2: dict(name="PIGTAILS", skin=0, gender=1, hair=2, hair_color=(226, 132, 72, 255),
            outfit=(52, 47, 55, 255), accent=(168, 48, 38, 255), style="gown",
            hat=None, cape=None),
    3: dict(name="HOODIE", skin=0, gender=0, hair=0, hair_color=(42, 44, 60, 255),
            outfit=(168, 48, 44, 255), accent=(56, 138, 132, 255), style="hoodie",
            hat=None, cape=None),
    4: dict(name="HAT", skin=0, gender=0, hair=0, hair_color=(190, 70, 54, 255),
            outfit=(132, 96, 60, 255), accent=(176, 174, 164, 255), style="coat",
            hat="fedora", cape=None),
    5: dict(name="CLOAK", skin=0, gender=1, hair=3, hair_color=(138, 107, 181, 255),
            outfit=(62, 90, 138, 255), accent=(232, 230, 223, 255), style="cloak",
            hat="witch", cape=(232, 230, 223, 255)),
    6: dict(name="CHECKED", skin=0, gender=0, hair=0, hair_color=(232, 197, 106, 255),
            outfit=(232, 226, 212, 255), accent=(214, 122, 152, 255), style="coat",
            hat="tophat", cape=None),
}


def draw_npc(index, direction):
    cfg = NPC_DEFS[index]
    body = draw_body(cfg["gender"], cfg["skin"], direction, 0)
    outfit = draw_outfit(cfg["gender"], cfg["outfit"], direction, 0)
    hair = draw_hair(cfg["hair"], cfg["hair_color"], direction)
    img = new(16, 24)
    img = Image.alpha_composite(img, body)
    # 衣服细节（覆盖部分身体）
    d = ImageDraw.Draw(outfit)
    base, accent = cfg["outfit"], cfg["accent"]
    dark = shade(base, 0.65)
    style = cfg["style"]
    if style in ("dress", "gown"):
        # 长裙
        if direction == 2:
            rect(d, 3, 16, 12, 21, base)
            rect(d, 2, 19, 13, 22, dark)
            rect(d, 4, 16, 5, 21, tint(base, 0.2))
        else:
            rect(d, 3, 16, 12, 21, base)
            rect(d, 2, 19, 13, 22, dark)
            rect(d, 4, 16, 5, 21, tint(base, 0.2))
            rect(d, 10, 17, 11, 21, shade(base, 0.8))
        rect(d, 6, 9, 9, 10, accent)
        if index == 1:
            rect(d, 3, 17, 12, 18, (232, 230, 223, 255))
            rect(d, 3, 19, 12, 20, (232, 230, 223, 255))
        if index == 2:
            rect(d, 7, 10, 8, 13, accent)
            px(d, 7, 11, GOLD); px(d, 8, 11, GOLD)
    elif style == "hoodie":
        rect(d, 4, 9, 11, 12, base)  # 兜帽
        rect(d, 5, 10, 10, 13, dark)
        rect(d, 6, 11, 9, 12, accent)
        rect(d, 5, 16, 10, 18, (52, 56, 74, 255))  # 短裤
        for x0, x1 in ((5, 7), (8, 10)):
            rect(d, x0, 19, x1, 21, (38, 38, 48, 255))  # 打底裤
            rect(d, x0 - 1, 22, x1 + 1, 23, (168, 48, 44, 255))
        rect(d, 7, 14, 8, 15, accent)
    elif style == "coat":
        rect(d, 4, 10, 11, 20, base)  # 长外套
        rect(d, 5, 11, 10, 19, base)
        rect(d, 7, 11, 8, 20, dark)
        rect(d, 4, 19, 11, 20, dark)
        rect(d, 6, 9, 9, 10, accent)
        if index == 4:
            rect(d, 4, 10, 11, 12, accent)  # 围巾
            rect(d, 5, 12, 6, 14, accent)
            rect(d, 5, 16, 10, 18, (44, 42, 46, 255))
            for x0, x1 in ((5, 7), (8, 10)):
                rect(d, x0, 19, x1, 21, (44, 42, 46, 255))
                rect(d, x0 - 1, 22, x1 + 1, 23, (92, 62, 40, 255))
        else:
            rect(d, 5, 16, 10, 18, accent)
            for x0, x1 in ((5, 7), (8, 10)):
                rect(d, x0, 19, x1, 21, accent)
                rect(d, x0 - 1, 22, x1 + 1, 23, (232, 230, 223, 255))
    elif style == "cloak":
        # 白色披风
        rect(d, 2, 11, 13, 20, (232, 230, 223, 255))
        rect(d, 3, 11, 12, 19, tint(base, 0.2))
        rect(d, 4, 10, 11, 16, base)
        rect(d, 6, 9, 9, 10, (232, 230, 223, 255))
        rect(d, 2, 19, 13, 20, (200, 196, 186, 255))
        for x0, x1 in ((5, 7), (8, 10)):
            rect(d, x0, 19, x1, 21, base)
            rect(d, x0 - 1, 22, x1 + 1, 23, (62, 90, 138, 255))
    img = Image.alpha_composite(img, outfit)
    img = Image.alpha_composite(img, hair)

    # 帽子 / 配饰
    acc = new(16, 24)
    a = ImageDraw.Draw(acc)
    if cfg["hat"] == "ribbon":
        rect(a, 10, 0, 12, 2, (168, 48, 38, 255))
        rect(a, 9, 1, 10, 2, (210, 74, 62, 255))
        rect(a, 12, 1, 13, 2, (210, 74, 62, 255))
        px(a, 11, 1, GOLD)
    elif cfg["hat"] == "fedora":
        rect(a, 2, 1, 13, 3, (34, 32, 38, 255))
        rect(a, 4, 0, 11, 2, (46, 44, 52, 255))
        rect(a, 2, 3, 13, 3, (24, 22, 28, 255))
        rect(a, 3, 4, 12, 4, (24, 22, 28, 255))
        rect(a, 4, 2, 11, 2, (74, 70, 78, 255))
    elif cfg["hat"] == "witch":
        rect(a, 1, 2, 14, 4, (52, 70, 108, 255))
        rect(a, 2, 3, 13, 4, (38, 52, 82, 255))
        rect(a, 6, 0, 10, 3, (62, 90, 138, 255))
        rect(a, 7, 0, 9, 2, (74, 104, 156, 255))
        px(a, 8, 1, GOLD)
    elif cfg["hat"] == "tophat":
        rect(a, 2, 2, 13, 3, (214, 122, 152, 255))
        rect(a, 4, 0, 11, 2, (232, 150, 176, 255))
        rect(a, 2, 3, 13, 3, (190, 96, 128, 255))
        rect(a, 4, 1, 11, 1, (248, 184, 204, 255))
    if index == 5:
        # 法杖
        rect(a, 14, 8, 14, 21, (120, 92, 62, 255))
        rect(a, 13, 5, 15, 8, (90, 190, 220, 255))
        px(a, 14, 4, (180, 235, 250, 255))
        px(a, 13, 6, (150, 220, 245, 255))
    img = Image.alpha_composite(img, acc)
    return add_outline(img)


def generate_npcs():
    for i in range(1, 7):
        for direction in range(3):
            img = draw_npc(i, direction)
            save(img, os.path.join(PIXEL, "NPC"),
                 f"npc{i}_{['down','up','side'][direction]}")


# ---------------------------------------------------------------- preview
if __name__ == "__main__":
    generate_player()
    generate_npcs()
    print("pixel characters generated")
