# -*- coding: utf-8 -*-
"""v0.4 补充素材：15 个新物品图标（12 道灶台料理 + 果干包 / 护心镜 / 雕花木箱）。
运行：python Tools/generate_v04_extra.py
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image, ImageDraw
from generate_pixel_art import ART, new, px, add_outline, save

ITEMS = os.path.join(ART, "Items")


def C(h, a=255):
    h = h.lstrip('#')
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def cv():
    return Image.new('RGBA', (32, 32), (0, 0, 0, 0))


def finish(im, name):
    add_outline(im, (43, 34, 28, 255), 1)
    save(im, ITEMS, name)


def steam(d, pts, col=(245, 245, 240, 220)):
    for (x, y0, y1) in pts:
        d.arc([x - 3, y0, x + 3, y1], 250, 90, fill=col)
        d.arc([x, y0 - 4, x + 6, y1 - 4], 250, 90, fill=col)


def bowl(d, rim, body, shade, y=14):
    d.pieslice([4, y - 2, 28, y + 14], 0, 180, fill=C(body))
    d.pieslice([6, y + 1, 26, y + 12], 0, 180, fill=C(shade))
    d.ellipse([4, y - 5, 28, y + 3], fill=C(rim))
    d.rectangle([11, 27, 21, 29], fill=C(shade))


def icon_maifan():
    """田埂麦饭：粗陶碗盛着新麦与野韭同焖的麦饭。"""
    im = cv(); d = ImageDraw.Draw(im)
    bowl(d, '#E8E0CE', '#D8C8A8', '#B8A480', y=15)
    d.ellipse([7, 8, 25, 18], fill=C('#C8985A'))
    d.ellipse([9, 7, 23, 16], fill=C('#E0B878'))
    d.ellipse([11, 8, 17, 12], fill=C('#F2D49A'))
    for x, y in ((10, 10), (13, 12), (16, 9), (19, 12), (21, 10), (12, 14), (18, 14)):
        px(d, x, y, C('#6E9A52'))
    for x, y in ((15, 11), (20, 8), (11, 12)):
        px(d, x, y, C('#F8E6B8'))
    steam(d, [(12, 1, 8), (19, 0, 7)], (255, 255, 250, 210))
    finish(im, "FD_MAIFAN")


def icon_migutea():
    """迷谷引路茶：青瓷杯里一盏泛着幽光的迷谷花茶。"""
    im = cv(); d = ImageDraw.Draw(im)
    d.ellipse([4, 23, 28, 29], fill=C('#D8E4DC'))
    d.rectangle([9, 14, 23, 26], fill=C('#C8DCD4'))
    d.ellipse([9, 23, 23, 27], fill=C('#A8C0B8'))
    d.rectangle([10, 13, 22, 20], fill=C('#B8D0C8'))
    d.ellipse([9, 10, 23, 17], fill=C('#D8ECE6'))
    d.ellipse([11, 11, 21, 16], fill=C('#7ED0C0'))
    d.ellipse([13, 12, 18, 15], fill=C('#C8F4E8'))
    for x, y in ((15, 9), (18, 10), (16, 7)):
        px(d, x, y, C('#F2D48E'))
    d.line([(15, 9), (17, 5)], fill=C('#8A6A3A'))
    d.line([(17, 5), (20, 6)], fill=C('#6E9A52'))
    px(d, 8, 8, C('#F8E6A8')); px(d, 24, 6, C('#F8E6A8')); px(d, 25, 12, C('#C8F4E8'))
    finish(im, "FD_MIGUTEA")


def icon_bamboo():
    """山野竹筒饭：青竹筒里焖熟的麦饭，带着竹香。"""
    im = cv(); d = ImageDraw.Draw(im)
    d.rounded_rectangle([5, 12, 23, 22], radius=3, fill=C('#6E9A4E'))
    d.rectangle([6, 14, 22, 15], fill=C('#8ABA68'))
    for x in (10, 15, 20):
        d.line([(x, 12), (x, 22)], fill=C('#4E7038'))
    d.ellipse([19, 11, 28, 23], fill=C('#D8E0A8'))
    d.ellipse([21, 13, 28, 21], fill=C('#E8E0B8'))
    for x, y in ((23, 15), (25, 17), (24, 19), (26, 15), (22, 18)):
        px(d, x, y, C('#C8985A'))
    d.ellipse([3, 11, 9, 23], fill=C('#5E8A44'))
    d.ellipse([4, 13, 8, 21], fill=C('#4E7038'))
    d.line([(12, 11), (10, 6)], fill=C('#4E7038'))
    d.line([(14, 11), (17, 5)], fill=C('#4E7038'))
    d.polygon([(17, 5), (24, 3), (21, 9), (16, 9)], fill=C('#7AAA5E'))
    steam(d, [(8, 2, 9), (14, 1, 8)], (255, 255, 250, 200))
    finish(im, "FD_BAMBOO")


def icon_taosu():
    """白玉桃酥：桃形酥点，莹白透粉。"""
    im = cv(); d = ImageDraw.Draw(im)
    d.ellipse([5, 13, 27, 29], fill=C('#E8DCC0'))
    d.ellipse([6, 11, 26, 27], fill=C('#FAF4E4'))
    d.ellipse([11, 11, 23, 25], fill=C('#F8E8D8'))
    d.ellipse([15, 12, 24, 22], fill=C('#F2B8B0'))
    d.ellipse([17, 13, 21, 17], fill=C('#F8D8D0'))
    d.line([(16, 10), (16, 20)], fill=C('#E0C8A8'))
    d.line([(13, 15), (16, 12)], fill=C('#F0D8C0'))
    d.polygon([(16, 10), (25, 5), (23, 12), (16, 13)], fill=C('#5E8A4E'))
    d.line([(17, 10), (23, 7)], fill=C('#8AB26E'))
    d.line([(16, 9), (16, 13)], fill=C('#6E4A2E'))
    px(d, 10, 20, C('#E8D0A8')); px(d, 21, 23, C('#E8D0A8')); px(d, 14, 23, C('#E8D0A8'))
    finish(im, "FD_TAOSU")


def icon_moondew():
    """青丘月露：映着月色的淡蓝一盏甘露。"""
    im = cv(); d = ImageDraw.Draw(im)
    d.polygon([(9, 9), (23, 9), (21, 27), (11, 27)], fill=C('#D8EEF8'))
    d.polygon([(10, 15), (22, 15), (20, 26), (12, 26)], fill=C('#8CC8E8'))
    d.polygon([(11, 17), (21, 17), (19, 25), (13, 25)], fill=C('#B0E0F2'))
    d.ellipse([9, 8, 23, 13], fill=C('#E8F6FC'))
    d.ellipse([10, 9, 22, 12], fill=C('#C8E8F8'))
    d.ellipse([16, 10, 21, 16], fill=C('#F8E6A0'))
    d.ellipse([18, 9, 23, 15], fill=C('#C8E8F8'))
    d.ellipse([10, 27, 22, 30], fill=C('#B8D8E8'))
    for x, y in ((7, 6), (25, 5), (26, 11), (6, 13)):
        px(d, x, y, C('#F8F0C8'))
    px(d, 14, 19, C('#F8FCFE')); px(d, 17, 22, C('#F8FCFE'))
    finish(im, "FD_MOONDEW")


def icon_berryjelly():
    """花圃野莓冻：透亮的莓红果冻，缀着野莓与小花瓣。"""
    im = cv(); d = ImageDraw.Draw(im)
    d.ellipse([3, 24, 29, 30], fill=C('#F2ECE0'))
    d.ellipse([5, 25, 27, 29], fill=C('#E0D6C0'))
    d.pieslice([7, 10, 25, 28], 180, 360, fill=C('#D86A8A'))
    d.rectangle([7, 19, 25, 25], fill=C('#D86A8A'))
    d.ellipse([7, 22, 25, 27], fill=C('#D86A8A'))
    d.pieslice([9, 12, 23, 26], 180, 360, fill=C('#EE9EB6'))
    d.rectangle([9, 19, 23, 23], fill=C('#EE9EB6'))
    d.ellipse([9, 21, 23, 25], fill=C('#EE9EB6'))
    d.arc([10, 10, 22, 22], 200, 290, fill=C('#FBDCE4'))
    for x, y in ((12, 22), (18, 23), (15, 25)):
        d.ellipse([x - 2, y - 2, x + 2, y + 2], fill=C('#B83A50'))
        px(d, x - 1, y - 1, C('#E88CA0'))
    d.ellipse([14, 8, 19, 12], fill=C('#FFF8F0'))
    px(d, 16, 9, C('#F2C85A')); px(d, 15, 10, C('#F2C85A')); px(d, 17, 10, C('#F2C85A'))
    finish(im, "FD_BERRYJELLY")


def icon_bogutea():
    """博古双芝茶：古铜色茶盏里煎着两朵灵芝。"""
    im = cv(); d = ImageDraw.Draw(im)
    bowl(d, '#C8A45E', '#7A5A44', '#5A4030', y=15)
    d.ellipse([7, 11, 25, 18], fill=C('#8A684E'))
    d.ellipse([9, 12, 23, 17], fill=C('#C88A3E'))
    d.ellipse([11, 13, 18, 16], fill=C('#E8B45A'))
    # 两朵灵芝
    d.rectangle([12, 8, 14, 13], fill=C('#E8DCC0'))
    d.ellipse([8, 4, 16, 10], fill=C('#F2E8D0'))
    d.ellipse([10, 5, 15, 8], fill=C('#D8B878'))
    d.rectangle([19, 10, 21, 14], fill=C('#E0D0B0'))
    d.ellipse([17, 7, 25, 12], fill=C('#E8D8A8'))
    d.ellipse([19, 8, 24, 11], fill=C('#C89A4E'))
    steam(d, [(10, 0, 5), (22, 1, 6)], (255, 250, 235, 200))
    finish(im, "FD_BOGUTEA")


def icon_chizhitang():
    """回春赤芝汤：清汤里煨着赤芝与嫩笋。"""
    im = cv(); d = ImageDraw.Draw(im)
    bowl(d, '#C8DCC8', '#E0ECE0', '#B8CCB8', y=15)
    d.ellipse([7, 11, 25, 18], fill=C('#D8E8D8'))
    d.ellipse([8, 12, 24, 17], fill=C('#B84A3A'))
    # 赤芝
    d.ellipse([10, 9, 19, 16], fill=C('#D8503E'))
    d.ellipse([12, 10, 17, 13], fill=C('#F08A6A'))
    d.rectangle([14, 14, 15, 16], fill=C('#F2D8B0'))
    # 嫩笋
    d.polygon([(19, 13), (23, 9), (24, 15)], fill=C('#F2E6B0'))
    d.line([(21, 11), (22, 14)], fill=C('#C8B070'))
    px(d, 10, 16, C('#6E9A52')); px(d, 21, 16, C('#6E9A52'))
    steam(d, [(12, 1, 8), (20, 0, 7)], (255, 250, 240, 210))
    finish(im, "FD_CHIZHITANG")


def icon_quanxian():
    """山海全鲜锅：一锅沸着鱼虾桂枝的全鲜。"""
    im = cv(); d = ImageDraw.Draw(im)
    d.rectangle([3, 16, 6, 20], fill=C('#4A3E36'))
    d.rectangle([26, 16, 29, 20], fill=C('#4A3E36'))
    d.polygon([(5, 17), (27, 17), (24, 28), (8, 28)], fill=C('#5A4A40'))
    d.polygon([(7, 19), (25, 19), (23, 26), (9, 26)], fill=C('#6E5A4E'))
    d.ellipse([5, 13, 27, 20], fill=C('#8A7464'))
    d.ellipse([7, 14, 25, 19], fill=C('#E8B45A'))
    d.ellipse([9, 15, 18, 18], fill=C('#F2CC7A'))
    # 鱼
    d.ellipse([10, 11, 20, 17], fill=C('#7AA8C8'))
    d.polygon([(19, 14), (25, 10), (25, 18)], fill=C('#6A98B8'))
    d.ellipse([11, 12, 16, 15], fill=C('#B8D8E8'))
    px(d, 12, 13, C('#2B221C'))
    # 虾
    d.arc([16, 15, 24, 21], 180, 360, fill=C('#E87A62'))
    d.arc([17, 16, 23, 20], 180, 360, fill=C('#F8A890'))
    # 桂枝
    d.line([(8, 16), (13, 15)], fill=C('#8A5A2E'))
    px(d, 9, 15, C('#F2D48E')); px(d, 11, 16, C('#F2D48E'))
    steam(d, [(10, 1, 9), (16, 0, 8), (22, 1, 9)], (255, 252, 246, 210))
    finish(im, "FD_QUANXIAN")


def icon_fruittea():
    """老街果片茶：琥珀色的果茶里浮着果片。"""
    im = cv(); d = ImageDraw.Draw(im)
    d.ellipse([18, 15, 27, 24], outline=C('#C8A878'), width=2)
    d.rounded_rectangle([8, 9, 22, 28], radius=2, fill=C('#E0ECEC'))
    d.rounded_rectangle([9, 13, 21, 27], radius=2, fill=C('#D8B070'))
    d.rounded_rectangle([10, 15, 20, 27], radius=2, fill=C('#E8A84E'))
    d.ellipse([9, 8, 21, 13], fill=C('#F0F4F2'))
    d.ellipse([10, 9, 20, 12], fill=C('#F2C060'))
    # 果片
    d.ellipse([14, 9, 22, 17], fill=C('#F8D878'))
    d.ellipse([15, 10, 21, 16], fill=C('#F2B040'))
    d.line([(18, 10), (18, 16)], fill=C('#F8D878'))
    d.line([(15, 13), (21, 13)], fill=C('#F8D878'))
    d.ellipse([11, 20, 15, 24], fill=C('#C83A4A'))
    px(d, 11, 20, C('#F08A96'))
    px(d, 15, 18, C('#FBF0D0')); px(d, 18, 24, C('#FBF0D0'))
    finish(im, "FD_FRUITTEA")


def icon_stardrink():
    """星果特饮：狌狌果调成的酸甜饮子，杯口缀一片星果。"""
    im = cv(); d = ImageDraw.Draw(im)
    d.line([(20, 12), (25, 3)], fill=C('#F2D48E'))
    d.line([(21, 12), (26, 4)], fill=C('#D8B060'))
    d.polygon([(9, 10), (23, 10), (21, 28), (11, 28)], fill=C('#E8F2F4'))
    d.polygon([(10, 15), (22, 15), (20, 27), (12, 27)], fill=C('#D85A62'))
    d.polygon([(11, 15), (21, 15), (19, 21), (13, 21)], fill=C('#F08A8E'))
    d.ellipse([9, 8, 23, 13], fill=C('#F4F8F8'))
    d.ellipse([10, 9, 22, 12], fill=C('#E87A80'))
    # 星果
    cx, cy, r = 15, 17, 6
    pts = []
    import math
    for i in range(10):
        rr = r if i % 2 == 0 else r * 0.45
        a = -math.pi / 2 + i * math.pi / 5
        pts.append((cx + rr * math.cos(a), cy + rr * math.sin(a)))
    d.polygon(pts, fill=C('#F8E07A'))
    d.ellipse([cx - 1, cy - 1, cx + 1, cy + 1], fill=C('#E8A84E'))
    for x, y in ((16, 23), (13, 24), (18, 20)):
        px(d, x, y, C('#FCE8E8'))
    for x, y in ((6, 6), (26, 12), (5, 24)):
        px(d, x, y, C('#F8E6A8')); px(d, x + 1, y, C('#FFF4D0'))
    finish(im, "FD_STARDRINK")


def icon_gaiwan():
    """百果盖碗茶：一盖碗里尝尽山野百果。"""
    im = cv(); d = ImageDraw.Draw(im)
    d.ellipse([3, 23, 29, 30], fill=C('#E8ECF0'))
    d.ellipse([5, 24, 27, 29], fill=C('#D0D8E0'))
    d.pieslice([7, 12, 25, 28], 0, 180, fill=C('#F2F4F2'))
    d.pieslice([9, 15, 23, 27], 0, 180, fill=C('#D8E0E8'))
    d.rectangle([7, 15, 25, 18], fill=C('#F2F4F2'))
    d.ellipse([7, 12, 25, 18], fill=C('#DCE8F0'))
    d.ellipse([8, 13, 24, 17], fill=C('#7A9AC8'))
    d.ellipse([10, 14, 22, 17], fill=C('#E8B45A'))
    # 百果
    d.ellipse([11, 12, 15, 16], fill=C('#D84A5E'))
    d.ellipse([16, 11, 20, 15], fill=C('#F0A040'))
    d.ellipse([20, 12, 24, 16], fill=C('#8A5AA8'))
    px(d, 11, 12, C('#F8A0B0')); px(d, 16, 11, C('#F8D080'))
    # 盖
    d.ellipse([9, 5, 23, 12], fill=C('#F8FAFA'))
    d.ellipse([11, 6, 21, 10], fill=C('#E0E8EE'))
    d.ellipse([14, 3, 18, 7], fill=C('#7A9AC8'))
    d.arc([9, 5, 23, 12], 190, 300, fill=C('#B8C8D8'))
    steam(d, [(6, 2, 8), (26, 1, 7)], (255, 255, 250, 190))
    finish(im, "FD_GAIWAN")


def icon_fruitdry():
    """拾穗果干包：粗布小包，塞满晒干的野莓与沙棠果片。"""
    im = cv(); d = ImageDraw.Draw(im)
    d.rounded_rectangle([6, 13, 26, 29], radius=4, fill=C('#C8A878'))
    d.rounded_rectangle([8, 20, 24, 28], radius=3, fill=C('#B08E60'))
    d.rounded_rectangle([8, 13, 24, 20], radius=2, fill=C('#D8BC90'))
    d.rectangle([7, 12, 25, 15], fill=C('#8A5A3A'))
    d.line([(9, 13), (11, 21)], fill=C('#8A5A3A'))
    d.line([(23, 13), (21, 21)], fill=C('#8A5A3A'))
    d.ellipse([12, 12, 14, 14], fill=C('#8A5A3A'))
    # 果干
    d.ellipse([8, 6, 14, 13], fill=C('#B83A4A'))
    d.ellipse([12, 4, 17, 11], fill=C('#E06A52'))
    d.ellipse([16, 5, 22, 12], fill=C('#C84A4A'))
    d.ellipse([20, 7, 25, 13], fill=C('#F0A040'))
    px(d, 9, 7, C('#F08A96')); px(d, 13, 5, C('#F8B49A')); px(d, 18, 7, C('#F49A96'))
    px(d, 17, 17, C('#E8D4B0')); px(d, 19, 17, C('#E8D4B0'))
    # 麦穗
    d.line([(4, 28), (4, 19)], fill=C('#B89A4E'))
    for y in (20, 23, 26):
        px(d, 3, y, C('#E8C868')); px(d, 5, y, C('#E8C868'))
    finish(im, "CONS_FRUITDRY")


def icon_guard():
    """赤铜护心镜：赤铜镜心嵌松脂，镜背刻护心纹。"""
    im = cv(); d = ImageDraw.Draw(im)
    d.line([(16, 4), (10, 2)], fill=C('#B83A30')); d.line([(16, 4), (22, 2)], fill=C('#B83A30'))
    d.ellipse([18, 24, 24, 30], fill=C('#C83A30'))
    d.line([(20, 27), (21, 30)], fill=C('#8A2620'))
    d.ellipse([5, 5, 27, 27], fill=C('#B86A40'))
    d.ellipse([6, 6, 26, 26], fill=C('#D88A56'))
    d.ellipse([9, 9, 23, 23], fill=C('#E8A870'))
    d.ellipse([11, 11, 21, 21], fill=C('#C87A4A'))
    # 护心纹
    d.polygon([(16, 11), (20, 16), (16, 21), (12, 16)], fill=C('#F2D0A0'))
    d.ellipse([15, 14, 18, 18], fill=C('#C83A30'))
    px(d, 16, 15, C('#F8A090'))
    for x, y in ((8, 12), (24, 12), (8, 20), (24, 20)):
        px(d, x, y, C('#F8E0B8'))
    finish(im, "CONS_GUARD")


def icon_chest2():
    """雕花木箱：柏木大箱，铜角雕花，24 格储物。"""
    im = cv(); d = ImageDraw.Draw(im)
    d.rectangle([5, 27, 9, 29], fill=C('#5A3A22')); d.rectangle([23, 27, 27, 29], fill=C('#5A3A22'))
    d.rectangle([4, 13, 28, 27], fill=C('#9A6A44'))
    d.rectangle([4, 22, 28, 27], fill=C('#82562F'))
    d.pieslice([4, 5, 28, 21], 180, 360, fill=C('#B8845A'))
    d.rectangle([4, 12, 28, 15], fill=C('#B8845A'))
    d.rectangle([4, 12, 28, 13], fill=C('#D8A878'))
    d.rectangle([5, 15, 27, 16], fill=C('#5A3A22'))
    # 铜角
    for x in (4, 26):
        d.rectangle([x, 9, x + 2, 27], fill=C('#C8A45E'))
    d.rectangle([4, 25, 28, 27], fill=C('#A8844A'))
    # 雕花
    d.polygon([(16, 17), (21, 21), (16, 25), (11, 21)], fill=C('#E8C87A'))
    d.polygon([(16, 19), (19, 21), (16, 23), (13, 21)], fill=C('#B8845A'))
    for dx in (-6, 6):
        d.ellipse([16 + dx - 2, 19, 16 + dx + 2, 23], fill=C('#D8B060'))
        px(d, 16 + dx, 21, C('#8A5A2A'))
    # 铜锁
    d.rounded_rectangle([13, 13, 19, 19], radius=1, fill=C('#E0BE74'))
    d.ellipse([15, 15, 17, 17], fill=C('#5A3A22'))
    px(d, 16, 17, C('#5A3A22'))
    finish(im, "CRAFT_CHEST2")


ICONS = [icon_maifan, icon_migutea, icon_bamboo, icon_taosu, icon_moondew, icon_berryjelly,
         icon_bogutea, icon_chizhitang, icon_quanxian, icon_fruittea, icon_stardrink, icon_gaiwan,
         icon_fruitdry, icon_guard, icon_chest2]

if __name__ == "__main__":
    for fn in ICONS:
        fn()
    print("v04 icons ok:", len(ICONS))
