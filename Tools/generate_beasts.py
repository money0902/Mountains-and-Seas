# -*- coding: utf-8 -*-
"""生成 v0.3 异兽素材：9 兽立绘 + 四向像素小人 + 丽麂水泽/堂庭山道地面图。"""
import os
from PIL import Image, ImageDraw, ImageFont

RES = r"D:/unity/Mountains-and-Seas/Mountains-and-Seas/Assets/Resources/Art"
os.makedirs(os.path.join(RES, "Pixel", "Beasts"), exist_ok=True)
os.makedirs(os.path.join(RES, "Beasts"), exist_ok=True)
os.makedirs(os.path.join(RES, "Pixel", "Ground"), exist_ok=True)

# ---------------------------------------------------------------- 基础调色
def C(h):
    return tuple(int(h[i:i+2], 16) for i in (1, 3, 5))

INK      = C('#2B221C')
OUTLINE  = C('#1A140F')

# ---------------------------------------------------------------- 兽小人绘制
# 画布 26x26，脚底在 y=24。dir: down / up / side（side 由 flip 处理，只画朝右）
def new_grid():
    return Image.new('RGBA', (26, 26), (0, 0, 0, 0))

def px(g, x, y, col):
    if 0 <= x < 26 and 0 <= y < 26:
        g.putpixel((x, y), col + (255,) if len(col) == 3 else col)

def rect(g, x0, y0, x1, y1, col):
    for yy in range(y0, y1 + 1):
        for xx in range(x0, x1 + 1):
            px(g, xx, yy, col)

def outline_block(g, x0, y0, x1, y1, fill, line=OUTLINE):
    rect(g, x0, y0, x1, y1, fill)
    for xx in range(x0, x1 + 1):
        px(g, xx, y0, line); px(g, xx, y1, line)
    for yy in range(y0, y1 + 1):
        px(g, x0, yy, line); px(g, x1, yy, line)

def shadow_oval(g, cx=12, cy=24, w=8):
    for i in range(w):
        px(g, cx - i, cy, (0, 0, 0, 70)); px(g, cx + i, cy, (0, 0, 0, 70))
        px(g, cx - i, cy + 1, (0, 0, 0, 45)); px(g, cx + i, cy + 1, (0, 0, 0, 45))

def eyes(g, x0, x1, y, col=(20, 16, 12)):
    px(g, x0, y, col); px(g, x1, y, col)

# ---- 狌狌：白耳猿猴，伏行 ----
def shixing(dir):
    g = new_grid()
    FUR, LIGHT, EAR = C('#8A6A46'), C('#A8865E'), C('#F2EDE4')
    if dir == 'down':
        outline_block(g, 7, 6, 18, 22, FUR)              # 身体
        rect(g, 9, 8, 16, 13, LIGHT)                     # 脸
        outline_block(g, 4, 6, 6, 9, EAR)                # 白耳
        outline_block(g, 19, 6, 21, 9, EAR)
        eyes(g, 10, 15, 10)
        rect(g, 8, 14, 17, 21, LIGHT)                    # 胸腹
        rect(g, 5, 18, 8, 23, FUR); rect(g, 17, 18, 20, 23, FUR)   # 前肢伏行
    elif dir == 'up':
        outline_block(g, 7, 6, 18, 22, FUR)
        outline_block(g, 4, 6, 6, 9, EAR); outline_block(g, 19, 6, 21, 9, EAR)
        rect(g, 9, 8, 16, 14, LIGHT)
        rect(g, 8, 15, 17, 21, LIGHT)
        rect(g, 5, 18, 8, 23, FUR); rect(g, 17, 18, 20, 23, FUR)
    else:
        outline_block(g, 8, 7, 18, 22, FUR)
        outline_block(g, 5, 7, 7, 10, EAR)
        rect(g, 14, 9, 18, 14, LIGHT); eyes(g, 16, 16, 11)
        rect(g, 9, 15, 17, 21, LIGHT)
        rect(g, 6, 19, 9, 23, FUR); rect(g, 17, 19, 20, 23, FUR)
    shadow_oval(g)
    return g

# ---- 灌灌：斑鸠小鸟 ----
def guanguan(dir):
    g = new_grid()
    BODY, WING, BEAK = C('#9A8468'), C('#6E5A44'), C('#D9A24A')
    if dir == 'down':
        outline_block(g, 8, 10, 17, 20, BODY)
        outline_block(g, 9, 6, 15, 11, BODY)             # 头
        eyes(g, 10, 14, 8)
        rect(g, 11, 9, 12, 10, BEAK)
        rect(g, 6, 12, 9, 18, WING); rect(g, 16, 12, 19, 18, WING)
        rect(g, 10, 20, 11, 23, BEAK); rect(g, 14, 20, 15, 23, BEAK)
        rect(g, 5, 11, 6, 13, BODY)                      # 尾
    elif dir == 'up':
        outline_block(g, 8, 10, 17, 20, BODY)
        outline_block(g, 9, 6, 15, 11, BODY)
        rect(g, 6, 12, 9, 18, WING); rect(g, 16, 12, 19, 18, WING)
        rect(g, 10, 20, 11, 23, BEAK); rect(g, 14, 20, 15, 23, BEAK)
    else:
        outline_block(g, 8, 10, 18, 20, BODY)
        outline_block(g, 13, 6, 19, 11, BODY)
        eyes(g, 16, 16, 8)
        rect(g, 19, 8, 20, 9, BEAK)
        rect(g, 9, 12, 13, 18, WING)
        rect(g, 5, 11, 7, 13, BODY)
        rect(g, 10, 20, 11, 23, BEAK); rect(g, 15, 20, 16, 23, BEAK)
    shadow_oval(g, w=6)
    return g

# ---- 赤鱬：人面鱼 ----
def chiru(dir):
    g = new_grid()
    FISH, FIN, FACE = C('#C46A4A'), C('#8A3E2C'), C('#F2D8B8')
    if dir == 'down':
        outline_block(g, 6, 12, 19, 21, FISH)            # 鱼身
        outline_block(g, 9, 6, 16, 13, FACE)             # 人面
        eyes(g, 10, 15, 9)
        rect(g, 12, 11, 13, 12, C('#B0563C'))
        rect(g, 3, 14, 6, 18, FIN)                       # 尾
        rect(g, 11, 3, 14, 6, FIN)                       # 背鳍
        rect(g, 8, 21, 9, 23, FIN); rect(g, 16, 21, 17, 23, FIN)
    elif dir == 'up':
        outline_block(g, 6, 12, 19, 21, FISH)
        rect(g, 3, 14, 6, 18, FIN)
        rect(g, 11, 3, 14, 6, FIN)
        rect(g, 8, 21, 9, 23, FIN); rect(g, 16, 21, 17, 23, FIN)
        rect(g, 9, 9, 16, 13, FACE)
    else:
        outline_block(g, 7, 12, 19, 21, FISH)
        outline_block(g, 12, 6, 19, 13, FACE)
        eyes(g, 15, 15, 9)
        rect(g, 20, 9, 21, 10, C('#B0563C'))
        rect(g, 4, 14, 7, 18, FIN)
        rect(g, 11, 3, 14, 6, FIN)
        rect(g, 8, 21, 9, 23, FIN); rect(g, 16, 21, 17, 23, FIN)
    shadow_oval(g, w=7)
    return g

# ---- 白猿：通体雪白长臂 ----
def baiyuan(dir):
    g = new_grid()
    FUR, FACE = C('#EDE7DC'), C('#D8CFC0')
    if dir == 'down':
        outline_block(g, 7, 5, 18, 22, FUR)
        rect(g, 9, 8, 16, 13, FACE)
        eyes(g, 10, 15, 10)
        rect(g, 8, 14, 17, 21, FACE)
        rect(g, 3, 14, 6, 21, FUR); rect(g, 19, 14, 22, 21, FUR)   # 长臂
        rect(g, 8, 22, 11, 24, FUR); rect(g, 14, 22, 17, 24, FUR)
    elif dir == 'up':
        outline_block(g, 7, 5, 18, 22, FUR)
        rect(g, 9, 8, 16, 14, FACE)
        rect(g, 3, 14, 6, 21, FUR); rect(g, 19, 14, 22, 21, FUR)
        rect(g, 8, 22, 11, 24, FUR); rect(g, 14, 22, 17, 24, FUR)
    else:
        outline_block(g, 8, 5, 18, 22, FUR)
        rect(g, 13, 8, 18, 13, FACE); eyes(g, 15, 15, 10)
        rect(g, 3, 14, 7, 21, FUR)
        rect(g, 9, 22, 12, 24, FUR); rect(g, 15, 22, 18, 24, FUR)
    shadow_oval(g)
    return g

# ---- 鹿蜀：白首虎纹赤尾马 ----
def lushu(dir):
    g = new_grid()
    BODY, STRIPE, MANE, TAIL = C('#B0703C'), C('#4A342A'), C('#F2EDE4'), C('#C0342C')
    if dir == 'down':
        outline_block(g, 7, 12, 18, 23, BODY)            # 躯干
        outline_block(g, 9, 4, 16, 12, BODY)             # 颈头
        outline_block(g, 10, 3, 16, 8, MANE)             # 白首
        eyes(g, 11, 15, 6)
        for yy in (14, 17, 20):
            rect(g, 8, yy, 9, yy + 1, STRIPE); rect(g, 15, yy, 17, yy + 1, STRIPE)
        rect(g, 7, 23, 9, 25, BODY); rect(g, 12, 23, 14, 25, BODY); rect(g, 16, 23, 18, 25, BODY)
        rect(g, 20, 10, 22, 21, TAIL)                    # 赤尾
    elif dir == 'up':
        outline_block(g, 7, 12, 18, 23, BODY)
        outline_block(g, 10, 3, 16, 8, MANE)
        for yy in (14, 17, 20):
            rect(g, 8, yy, 9, yy + 1, STRIPE); rect(g, 15, yy, 17, yy + 1, STRIPE)
        rect(g, 7, 23, 9, 25, BODY); rect(g, 12, 23, 14, 25, BODY); rect(g, 16, 23, 18, 25, BODY)
        rect(g, 20, 10, 22, 21, TAIL)
    else:
        outline_block(g, 5, 12, 20, 23, BODY)
        outline_block(g, 15, 3, 21, 9, MANE)
        eyes(g, 18, 18, 6)
        for xx in (8, 12, 16):
            rect(g, xx, 13, xx + 1, 15, STRIPE)
        rect(g, 6, 23, 8, 25, BODY); rect(g, 11, 23, 13, 25, BODY); rect(g, 16, 23, 18, 25, BODY)
        rect(g, 3, 10, 5, 20, TAIL)
    shadow_oval(g, w=8)
    return g

# ---- 旋龟：鸟首蛇尾玄龟 ----
def xuangui(dir):
    g = new_grid()
    SHELL, PLATE, BIRD, SNAKE = C('#3C5A50'), C('#5E7E72'), C('#C8A85A'), C('#8A7A48')
    if dir == 'down':
        outline_block(g, 6, 12, 19, 22, SHELL)           # 龟壳
        rect(g, 8, 14, 17, 20, PLATE)
        outline_block(g, 9, 5, 16, 12, BIRD)             # 鸟首
        eyes(g, 10, 15, 8)
        rect(g, 11, 10, 12, 11, C('#8A6A2A'))
        rect(g, 20, 18, 24, 19, SNAKE); px(g, 24, 17, SNAKE)       # 蛇尾
        rect(g, 7, 22, 9, 24, PLATE); rect(g, 16, 22, 18, 24, PLATE)
    elif dir == 'up':
        outline_block(g, 6, 12, 19, 22, SHELL)
        rect(g, 8, 14, 17, 20, PLATE)
        rect(g, 20, 18, 24, 19, SNAKE)
        rect(g, 7, 22, 9, 24, PLATE); rect(g, 16, 22, 18, 24, PLATE)
    else:
        outline_block(g, 6, 12, 19, 22, SHELL)
        rect(g, 8, 14, 17, 20, PLATE)
        outline_block(g, 14, 5, 21, 12, BIRD)
        eyes(g, 18, 18, 8)
        rect(g, 2, 18, 6, 19, SNAKE); px(g, 2, 17, SNAKE)
        rect(g, 7, 22, 9, 24, PLATE); rect(g, 16, 22, 18, 24, PLATE)
    shadow_oval(g, w=8)
    return g

# ---- 山精：石灵 ----
def shanjing(dir):
    g = new_grid()
    ROCK, MOSS, EYE = C('#7A7268'), C('#6A8A4A'), C('#E8D060')
    if dir == 'down':
        outline_block(g, 6, 9, 19, 23, ROCK)
        rect(g, 8, 11, 17, 21, C('#8E867A'))
        px(g, 9, 10, MOSS); px(g, 10, 9, MOSS); px(g, 16, 10, MOSS)
        px(g, 9, 14, EYE); px(g, 16, 14, EYE)
        rect(g, 11, 17, 14, 19, C('#5E584E'))
    elif dir == 'up':
        outline_block(g, 6, 9, 19, 23, ROCK)
        rect(g, 8, 11, 17, 21, C('#8E867A'))
        px(g, 16, 10, MOSS); px(g, 15, 9, MOSS)
        px(g, 9, 14, EYE); px(g, 16, 14, EYE)
    else:
        outline_block(g, 7, 9, 19, 23, ROCK)
        rect(g, 9, 11, 17, 21, C('#8E867A'))
        px(g, 17, 10, MOSS)
        px(g, 15, 14, EYE); px(g, 11, 14, (40, 36, 30))
        rect(g, 12, 17, 15, 19, C('#5E584E'))
    shadow_oval(g, w=8)
    return g

# ---- 墨精：墨色蝶影 ----
def mojing(dir):
    g = new_grid()
    INK2, DEEP = C('#3A3440'), C('#221E2A')
    if dir == 'down':
        outline_block(g, 10, 10, 15, 18, DEEP)           # 躯体
        outline_block(g, 4, 8, 9, 15, INK2)              # 左翼
        outline_block(g, 16, 8, 21, 15, INK2)
        px(g, 12, 12, C('#8A7AA8')); px(g, 13, 12, C('#8A7AA8'))
        rect(g, 11, 5, 12, 10, INK2); rect(g, 13, 5, 14, 10, INK2)   # 触角
        rect(g, 6, 9, 7, 10, C('#6A5A8A')); rect(g, 18, 9, 19, 10, C('#6A5A8A'))
        rect(g, 11, 18, 12, 22, DEEP); rect(g, 13, 18, 14, 22, DEEP)
    elif dir == 'up':
        outline_block(g, 10, 10, 15, 18, DEEP)
        outline_block(g, 4, 8, 9, 15, INK2); outline_block(g, 16, 8, 21, 15, INK2)
        rect(g, 6, 9, 7, 10, C('#6A5A8A')); rect(g, 18, 9, 19, 10, C('#6A5A8A'))
        rect(g, 11, 18, 12, 22, DEEP); rect(g, 13, 18, 14, 22, DEEP)
    else:
        outline_block(g, 8, 10, 16, 18, DEEP)
        outline_block(g, 3, 8, 8, 15, INK2)
        rect(g, 5, 9, 6, 10, C('#6A5A8A'))
        px(g, 14, 12, C('#8A7AA8'))
        rect(g, 10, 5, 11, 10, INK2)
        rect(g, 11, 18, 12, 22, DEEP); rect(g, 13, 18, 14, 22, DEEP)
    shadow_oval(g, w=6)
    return g

# ---- 九尾狐：月下九尾 ----
def jiuweihu(dir):
    g = new_grid()
    FUR, TAILTIP = C('#E8A85A'), C('#F6E8C8')
    if dir == 'down':
        outline_block(g, 8, 13, 17, 22, FUR)             # 身
        outline_block(g, 9, 7, 16, 14, FUR)              # 头
        rect(g, 11, 10, 14, 13, C('#F6E8C8'))            # 脸颊
        eyes(g, 11, 14, 11, C('#B0563C'))
        rect(g, 8, 5, 10, 8, FUR); rect(g, 15, 5, 17, 8, FUR)      # 双耳
        px(g, 9, 6, TAILTIP); px(g, 16, 6, TAILTIP)
        for i, x in enumerate((2, 4, 20, 22)):           # 尾扇
            rect(g, x, 10 + (i % 2) * 2, x + 1, 20 - (i % 2), FUR)
            px(g, x, 10 + (i % 2) * 2, TAILTIP)
        rect(g, 8, 22, 9, 24, FUR); rect(g, 16, 22, 17, 24, FUR)
    elif dir == 'up':
        outline_block(g, 8, 13, 17, 22, FUR)
        outline_block(g, 9, 7, 16, 14, FUR)
        rect(g, 8, 5, 10, 8, FUR); rect(g, 15, 5, 17, 8, FUR)
        for i, x in enumerate((2, 4, 20, 22)):
            rect(g, x, 10 + (i % 2) * 2, x + 1, 20 - (i % 2), FUR)
        rect(g, 8, 22, 9, 24, FUR); rect(g, 16, 22, 17, 24, FUR)
    else:
        outline_block(g, 8, 13, 18, 22, FUR)
        outline_block(g, 13, 7, 20, 14, FUR)
        rect(g, 16, 10, 19, 13, C('#F6E8C8'))
        eyes(g, 17, 17, 11, C('#B0563C'))
        rect(g, 14, 5, 16, 8, FUR); rect(g, 19, 5, 21, 8, FUR)
        for i, x in enumerate((2, 4, 6)):
            rect(g, x, 9 + i, x + 1, 20 - i, FUR)
        rect(g, 9, 22, 10, 24, FUR); rect(g, 16, 22, 17, 24, FUR)
    shadow_oval(g)
    return g

BEAST_PAINTERS = {
    'shixing': shixing, 'guanguan': guanguan, 'chiru': chiru,
    'baiyuan': baiyuan, 'lushu': lushu, 'xuangui': xuangui,
    'shanjing': shanjing, 'mojing': mojing, 'jiuweihu': jiuweihu,
}

# ---------------------------------------------------------------- 立绘（像素画放大 + 水墨底）
PORTRAIT_BG = {
    'shixing':  ('#4A5A3A', '#2E3A26'),   # 麦田林缘绿
    'guanguan': ('#5A6A44', '#3A4630'),   # 古树空地
    'chiru':    ('#3E5E66', '#28434C'),   # 清池水色
    'baiyuan':  ('#6A6E58', '#4A4E3C'),   # 山道晨雾
    'lushu':    ('#7A6A48', '#565044'),   # 乡道秋草
    'xuangui':  ('#38565E', '#243C44'),   # 泽畔
    'shanjing': ('#55524A', '#3C3A34'),   # 山岩
    'mojing':   ('#3A3444', '#26222E'),   # 墨夜
    'jiuweihu': ('#4A3E58', '#322A40'),   # 狐祠月夜
}

def draw_portrait(key, painter):
    """44x44 像素画 → 放大 4x = 176x176，带山系色底与墨框。"""
    bg1, bg2 = C(PORTRAIT_BG[key][0]), C(PORTRAIT_BG[key][1])
    art = Image.new('RGBA', (44, 44), (0, 0, 0, 0))
    d = ImageDraw.Draw(art)
    # 底：上深下浅的夜色/山色
    for y in range(44):
        k = y / 43.0
        col = tuple(int(bg2[i] + (bg1[i] - bg2[i]) * (1 - k)) for i in range(3))
        d.line([(0, y), (43, y)], fill=col + (255,))
    # 远山 / 月
    d.ellipse([4, 3, 12, 11], fill=C('#F2E8CC') + (255,))
    d.polygon([(0, 34), (10, 22), (20, 34)], fill=C(PORTRAIT_BG[key][1]) + (255,))
    d.polygon([(16, 34), (30, 18), (44, 34)], fill=C(PORTRAIT_BG[key][0]) + (255,))
    d.rectangle([0, 33, 43, 43], fill=C(PORTRAIT_BG[key][1]) + (255,))
    # 兽小人居中放大 1.6 倍贴入
    body = painter('down')
    big = body.resize((26 * 1, 26 * 1), Image.NEAREST)
    art.alpha_composite(big, (9, 12))
    # 墨框
    d.rectangle([0, 0, 43, 0], fill=OUTLINE + (255,)); d.rectangle([0, 43, 43, 43], fill=OUTLINE + (255,))
    d.rectangle([0, 0, 0, 43], fill=OUTLINE + (255,)); d.rectangle([43, 0, 43, 43], fill=OUTLINE + (255,))
    out = art.resize((176, 176), Image.NEAREST)
    out.save(os.path.join(RES, "Beasts", key + ".png"))

# ---------------------------------------------------------------- 写出小人与立绘
DIRS = ('down', 'up', 'side')
for key, painter in BEAST_PAINTERS.items():
    for d in DIRS:
        painter(d).save(os.path.join(RES, "Pixel", "Beasts", f"{key}_{d}.png"))
    draw_portrait(key, painter)
print("beasts:", len(BEAST_PAINTERS) * 4, "png")

# ---------------------------------------------------------------- 地面图
def noise(d, w, h, cols, n, seed=7):
    import random
    rnd = random.Random(seed)
    for _ in range(n):
        x, y = rnd.randrange(w), rnd.randrange(h)
        col = cols[rnd.randrange(len(cols))]
        s = rnd.choice((2, 3))
        d.ellipse([x, y, x + s, y + s], fill=col)

def lili_ground():
    """丽麂水泽 72x52 世界单位 → 1152x832。西泽湿地：水洼、芦苇、石滩。"""
    W, H = 1152, 832
    im = Image.new('RGB', (W, H), C('#5A6A4A'))
    d = ImageDraw.Draw(im)
    # 湿草地底
    noise(d, W, H, [C('#61724E'), C('#54643F'), C('#6B7C55'), C('#4E5E3E')], 2600, 3)
    # 水泽大洼（几片）
    def pond(cx, cy, rx, ry, col='#4E7E86'):
        d.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=C(col))
        d.ellipse([cx - rx + 8, cy - ry + 8, cx + rx - 8, cy + ry - 8], fill=C('#5A8E96'))
        d.ellipse([cx - rx + 20, cy - ry + 16, cx + rx - 30, cy + ry - 24], fill=C('#688F98'))
    pond(200, 200, 150, 95); pond(880, 170, 170, 100); pond(560, 430, 130, 80)
    pond(180, 640, 190, 105); pond(900, 660, 150, 92)
    # 溪流：从中部蜿蜒向西
    pts = [(1152, 400), (1000, 420), (860, 400), (720, 440), (560, 430), (420, 470), (260, 460), (0, 480)]
    for i in range(len(pts) - 1):
        d.line([pts[i], pts[i + 1]], fill=C('#5E8E96'), width=26)
    # 芦苇丛
    import random
    rnd = random.Random(11)
    for _ in range(240):
        x, y = rnd.randrange(W), rnd.randrange(H)
        d.line([(x, y), (x + rnd.choice((-1, 0, 1)), y - rnd.randrange(6, 12))], fill=C('#7A8A5A'), width=1)
    # 石滩
    for _ in range(120):
        x, y = rnd.randrange(W), rnd.randrange(H)
        r = rnd.choice((2, 3, 4))
        d.ellipse([x - r, y - r, x + r, y + r], fill=C('#8E8878'))
    # 边缘暗色收边
    d.rectangle([0, 0, W, 6], fill=C('#3C4832')); d.rectangle([0, H - 6, W, H], fill=C('#3C4832'))
    d.rectangle([0, 0, 6, H], fill=C('#3C4832')); d.rectangle([W - 6, 0, W, H], fill=C('#3C4832'))
    im.save(os.path.join(RES, "Pixel", "Ground", "lili_ground.png"))

def tangting_ground():
    """堂庭山道 72x52 → 1152x832。山道：岩土、石阶、灌木、白玉矿点色。"""
    W, H = 1152, 832
    im = Image.new('RGB', (W, H), C('#8A7E62'))
    d = ImageDraw.Draw(im)
    noise(d, W, H, [C('#93876A'), C('#7E7458'), C('#9C9072'), C('#756C50')], 2600, 5)
    # 蜿蜒山道
    pts = [(0, 620), (160, 580), (340, 520), (520, 470), (700, 400), (880, 330), (1040, 260), (1152, 220)]
    for i in range(len(pts) - 1):
        d.line([pts[i], pts[i + 1]], fill=C('#A89874'), width=34)
    # 石阶点缀
    import random
    rnd = random.Random(17)
    for i in range(len(pts) - 1):
        for t in range(6):
            x = pts[i][0] + (pts[i + 1][0] - pts[i][0]) * t // 6
            y = pts[i][1] + (pts[i + 1][1] - pts[i][1]) * t // 6
            d.rectangle([x - 10, y - 4, x + 10, y + 4], outline=C('#8E805C'), width=2)
    # 岩块
    for _ in range(150):
        x, y = rnd.randrange(W), rnd.randrange(H)
        r = rnd.choice((3, 4, 5, 6))
        col = rnd.choice((C('#9A9488'), C('#8A8478'), C('#6E6A60')))
        d.ellipse([x - r, y - r, x + r, y + r], fill=col)
    # 灌木
    for _ in range(200):
        x, y = rnd.randrange(W), rnd.randrange(H)
        d.ellipse([x - 4, y - 3, x + 4, y + 3], fill=C('#5E6E42'))
    # 玉色矿点（呼应"多水玉"）
    for _ in range(26):
        x, y = rnd.randrange(W), rnd.randrange(H)
        d.ellipse([x - 2, y - 2, x + 2, y + 2], fill=C('#BFE0D6'))
    d.rectangle([0, 0, W, 6], fill=C('#5E5644')); d.rectangle([0, H - 6, W, H], fill=C('#5E5644'))
    d.rectangle([0, 0, 6, H], fill=C('#5E5644')); d.rectangle([W - 6, 0, W, H], fill=C('#5E5644'))
    im.save(os.path.join(RES, "Pixel", "Ground", "tangting_ground.png"))

lili_ground(); tangting_ground()

# ---------------------------------------------------------------- 物品图标
def icon_ypei():
    im = Image.new('RGBA', (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.ellipse([9, 10, 23, 24], fill=C('#E8C878'))            # 琥珀珠
    d.ellipse([12, 13, 18, 19], fill=C('#F6E3AC'))
    d.line([(16, 10), (16, 4)], fill=C('#5A7A4A'), width=2)
    d.ellipse([11, 2, 15, 6], fill=C('#6A8A54'))
    d.ellipse([17, 3, 21, 7], fill=C('#6A8A54'))
    im.save(os.path.join(RES, "Items", "MAT_YPEI.png"))

def icon_cassia():
    im = Image.new('RGBA', (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.line([(8, 26), (20, 8)], fill=C('#6E5236'), width=3)   # 桂枝
    for x, y, col in ((10, 14, '#D8B060'), (16, 9, '#E8C878'), (20, 12, '#D8B060')):
        d.ellipse([x - 3, y - 3, x + 3, y + 3], fill=C(col))  # 桂花
    d.line([(14, 18), (22, 14)], fill=C('#5E7A4A'), width=2)
    im.save(os.path.join(RES, "Items", "MAT_CASSIA.png"))

def icon_guanyu():
    im = Image.new('RGBA', (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.polygon([(8, 24), (22, 20), (26, 6), (14, 14)], fill=C('#C8B088'))
    d.polygon([(8, 24), (14, 14), (6, 8)], fill=C('#A89068'))
    d.line([(26, 6), (14, 14)], fill=C('#8A7452'), width=2)
    im.save(os.path.join(RES, "Items", "MAT_GUANYU.png"))

def icon_yanmu():
    im = Image.new('RGBA', (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rectangle([6, 12, 26, 20], fill=C('#8A5E3C'))          # 棪木段
    d.ellipse([24, 12, 26, 20], fill=C('#C89868'))
    d.line([(6, 12), (6, 20)], fill=C('#5E402A'), width=2)
    d.ellipse([10, 14, 14, 18], fill=C('#A87848'))
    im.save(os.path.join(RES, "Items", "MAT_YANMU.png"))

for f in (icon_ypei, icon_cassia, icon_guanyu, icon_yanmu):
    f()
print("icons: 4 png")

# ---------------------------------------------------------------- 标题横幅（与 title_village 同规格）
def make_title(name, text):
    W, H = 760, 130
    im = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # 羊皮纸底
    d.rounded_rectangle([6, 10, W - 6, H - 10], radius=26, fill=(240, 228, 196, 235), outline=(150, 110, 60, 255), width=3)
    import glob
    font_path = None
    for cand in ("C:/Windows/Fonts/simkai.ttf", "C:/Windows/Fonts/msyh.tdc", "C:/Windows/Fonts/msyh.ttc"):
        if os.path.exists(cand):
            font_path = cand; break
    try:
        f = ImageFont.truetype(font_path, 56) if font_path else ImageFont.load_default()
    except Exception:
        f = ImageFont.load_default()
    bbox = d.textbbox((0, 0), text, font=f)
    tw, th = bbox[2] - bbox[0], bbox[3] - bbox[1]
    d.text(((W - tw) / 2 - bbox[0], (H - th) / 2 - bbox[1] - 4), text, font=f, fill=(43, 34, 28, 255))
    d.line([170, 104, 590, 104], fill=(185, 145, 74, 160), width=2)
    im.save(os.path.join(RES, "UI", name + ".png"))

make_title("title_lili", "丽麂水泽 · 招摇之水")
make_title("title_tangting", "堂庭山道")
print("titles: 2 png")
