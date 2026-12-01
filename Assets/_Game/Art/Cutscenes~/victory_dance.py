"""勝利舞：Boss 倒下後主角跳 10 秒的舞（1920x1080、30fps、120 BPM＝5 小節）。
D 的 GameFlowController 在 Boss 倒下後播放（UI/VictoryCutscene.cs）。
用現有的主角姿勢圖（A 的 Wanderer_*.png）、D 的手繪背景、C 的 Boss 死亡圖；配樂用 dance_music.py 合成。
用法：python3 victory_dance.py stills 1.0 4.6 ...   → 輸出關鍵畫面 PNG
      python3 victory_dance.py render out.mp4 music.wav → 整支影片（含音樂）
需要 Python、numpy、opencv、Pillow、ffmpeg。
"""
import math, os, subprocess, sys
from pathlib import Path
import numpy as np, cv2
from PIL import Image, ImageDraw, ImageFont

G = str(Path(__file__).resolve().parents[2]) + '/'      # Assets/_Game/
W, H, FPS, DUR = 1920, 1080, 30, 10.0
B = 0.5                                                  # 一拍 0.5 秒（120 BPM）
FLOOR_TOP, FEET, CX = 800, 806, 960
CHAR_H = 480.0                                           # 站立時身高（像素）
rng = np.random.default_rng(11)
WARM = np.array([1.0, 0.82, 0.58], np.float32)


def ease(x):
    x = min(max(x, 0.0), 1.0)
    return x * x * (3 - 2 * x)


def ease_out(x):
    x = min(max(x, 0.0), 1.0)
    return 1 - (1 - x) ** 3


def load_rgba(path):
    return np.asarray(Image.open(path).convert('RGBA')).astype(np.float32) / 255


def load_rgb(path, size):
    return np.asarray(Image.open(path).convert('RGB').resize(size, Image.LANCZOS)).astype(np.float32) / 255


def crop(im):
    ys, xs = np.where(im[..., 3] > 0.02)
    return im[ys.min():ys.max() + 1, xs.min():xs.max() + 1].copy()


def premul(im):
    out = im.copy()
    out[..., :3] *= out[..., 3:4]
    return out


def head_x(im):
    """頭部中心 x（最上面 12%），跟 A 的 WandererSpriteSetup 一樣；轉身、換圖時以頭為中心。"""
    a = im[..., 3]
    top = max(1, int(a.shape[0] * 0.12))
    ys, xs = np.where(a[:top] > 0.5)
    return float(xs.mean())


def radial(shape, cx, cy, rx, ry, power=2.0):
    yy, xx = np.mgrid[0:shape[0], 0:shape[1]].astype(np.float32)
    d = np.sqrt(((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2)
    return np.clip(1 - d, 0, 1) ** power


def over(dst, layer_pm, alpha=1.0):
    a = layer_pm[..., 3:4] * alpha
    dst *= (1 - a)
    dst += layer_pm[..., :3] * alpha


def over_at(dst, src_pm, x, y, alpha=1.0):
    h, w = src_pm.shape[:2]
    x0, y0 = int(round(x)), int(round(y))
    dx0, dy0 = max(0, -x0), max(0, -y0)
    dx1, dy1 = min(w, dst.shape[1] - x0), min(h, dst.shape[0] - y0)
    if dx1 <= dx0 or dy1 <= dy0:
        return
    s = src_pm[dy0:dy1, dx0:dx1] * alpha
    region = dst[y0 + dy0:y0 + dy1, x0 + dx0:x0 + dx1]
    region *= (1 - s[..., 3:4])
    region += s[..., :3]


def sway(im, t, amp, start_frac=0.35, freq=0.9, wave=0.02):
    """斗篷、辮子隨動作擺動：越下面擺越大。"""
    h, w = im.shape[:2]
    ys = np.arange(h, dtype=np.float32)
    f = np.clip((ys / h - start_frac) / (1 - start_frac), 0, 1) ** 1.6
    dx = amp * f * np.sin(2 * math.pi * freq * t + ys * wave)
    mapx = np.tile(np.arange(w, dtype=np.float32), (h, 1)) - dx[:, None]
    mapy = np.tile(ys[:, None], (1, w))
    return cv2.remap(im, mapx, mapy, cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT, borderValue=0)


# ───────────── 素材 ─────────────
POSES = {}
idle_raw = crop(load_rgba(G + 'Player/Art/Wanderer/Wanderer_Idle.png'))
SCALE = CHAR_H / idle_raw.shape[0]                       # 所有姿勢共用同一個比例（跟遊戲一樣）
for name in ('Idle', 'Run', 'Run2', 'Takeoff', 'Jump', 'Apex', 'Land', 'Dash'):
    im = crop(load_rgba(G + f'Player/Art/Wanderer/Wanderer_{name}.png'))
    h, w = im.shape[:2]
    im = cv2.resize(im, (max(1, round(w * SCALE)), max(1, round(h * SCALE))), interpolation=cv2.INTER_AREA)
    POSES[name] = (im, head_x(im))

bg = load_rgb(G + 'UI/Art/HandPainted/BattleArcade.png', (W, H)) * np.array([0.70, 0.70, 0.74], np.float32)
floor_img = Image.open(G + 'UI/Art/HandPainted/StonePlatform.png').convert('RGB')
fh = int(floor_img.height * W / floor_img.width)
floor = np.asarray(floor_img.resize((W, fh), Image.LANCZOS)).astype(np.float32) / 255
vis = min(fh, H - FLOOR_TOP)
bg[FLOOR_TOP:FLOOR_TOP + vis] = floor[:vis] * np.array([0.58, 0.58, 0.60], np.float32)
spot = radial((H, W), CX, 620, 760, 640, 1.5)[..., None] * WARM
corpse = premul(crop(load_rgba(G + 'Boss/Sprites/Boss_Death_08.png')))
cs = 470 / corpse.shape[1]
corpse = cv2.resize(corpse, (470, max(1, round(corpse.shape[0] * cs))), interpolation=cv2.INTER_CUBIC)
corpse = cv2.GaussianBlur(corpse, (0, 0), 1.2)
corpse[..., :3] *= 0.62
yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
vignette = np.clip(1 - 0.45 * (((xx - W / 2) / (W * 0.62)) ** 2 + ((yy - H / 2) / (H * 0.62)) ** 2), 0, 1)[..., None]
grain = [rng.normal(0, 0.005, (H // 2, W // 2)).astype(np.float32) for _ in range(6)]

# 音符
note_font = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', 76)
NOTE_IMG = []
for ch in ('\u266A', '\u266B'):
    img = Image.new('L', (120, 130), 0)
    ImageDraw.Draw(img).text((18, 10), ch, font=note_font, fill=255)
    a = np.asarray(img).astype(np.float32) / 255
    halo = np.clip(cv2.GaussianBlur(cv2.dilate(a, np.ones((7, 7), np.uint8)), (0, 0), 3) * 0.6, 0, 1)
    alpha = np.maximum(a, halo)[..., None]
    rgb = a[..., None] * np.array([1.0, 0.90, 0.62], np.float32) + (halo * (1 - a))[..., None] * np.array([0.12, 0.08, 0.05], np.float32)
    NOTE_IMG.append(np.concatenate([rgb, alpha], 2))

# 迪斯可光點（從第 2 小節開始）
DISCO = [(np.array(c, np.float32), ph) for c, ph in
         (((1.0, 0.45, 0.62), 0.0), ((0.35, 0.85, 0.95), 2.1), ((1.0, 0.82, 0.35), 4.2))]

# 彩帶：第 19 拍（9 秒）從左右兩邊噴出
CONF_T = 18 * B
NC = 320
side = np.where(rng.random(NC) < 0.5, -1, 1)
CONF = dict(
    x0=np.where(side < 0, rng.uniform(-40, 200, NC), rng.uniform(W - 200, W + 40, NC)),
    y0=rng.uniform(H * 0.55, H * 0.85, NC),
    vx=-side * rng.uniform(200, 1500, NC), vy=-rng.uniform(900, 1500, NC),
    rot=rng.uniform(0, 6.28, NC), vr=rng.uniform(-9, 9, NC),
    w=rng.uniform(10, 18, NC), h=rng.uniform(5, 9, NC),
    col=np.array([(1.0, 0.82, 0.3), (0.85, 0.2, 0.2), (1, 1, 1), (0.35, 0.85, 0.9), (1.0, 0.5, 0.7)], np.float32)[rng.integers(0, 5, NC)],
    flut=rng.uniform(0, 6.28, NC))


def pose_at(t):
    """這一格的舞步：姿勢、面向、轉圈、壓扁拉長、傾斜、位移。"""
    b = t / B
    k = int(b)
    p = b - k
    hit = math.exp(-p * 7)                    # 每拍一下的「踩點」
    name, face, spin, sx, sy, rot, dx, dy = 'Idle', 1, 1.0, 1.0, 1.0, 0.0, 0.0, 0.0
    sx, sy = 1 + 0.045 * hit, 1 - 0.06 * hit
    if b < 4:                                 # 第 1 小節：站著跟拍子左右搖
        rot = 5 * math.sin(math.pi * b)
        dx = 22 * math.sin(math.pi * b)
        dy = 10 * math.sin(math.pi * p)
    elif b < 8:                               # 第 2 小節：左右踏步
        name = 'Run2' if k % 2 == 0 else 'Takeoff'
        face = 1 if k < 6 else -1
        dx = 60 * math.sin(math.pi * (b - 4) / 2)
        dy = 18 * math.sin(math.pi * p)
        rot = 4 * face
    elif b < 12:                              # 第 3 小節：跳、蹲、轉圈跳、蹲
        if b < 8.2 or 10 <= b < 10.2:
            name, sx, sy = 'Land', 1.05, 0.93
        elif b < 8.85:
            u = (b - 8.2) / 0.65
            name, dy, sy, sx = 'Apex', 150 * math.sin(math.pi * u), 1.04, 0.97
        elif 10.2 <= b < 11.0:
            u = (b - 10.2) / 0.8
            name, dy = 'Jump', 175 * math.sin(math.pi * u)
            spin = math.cos(2 * math.pi * u)
        elif b < 9.5 or 11.0 <= b < 11.45:
            u = (b - (8.85 if b < 10 else 11.0)) / 0.6
            name = 'Land'
            sx, sy = 1 + 0.08 * (1 - ease(u)), 1 - 0.12 * (1 - ease(u))
        else:
            dy = 8 * math.sin(math.pi * p)
    elif b < 16:                              # 第 4 小節：原地跑步舞 → 滑步出去、滑回來
        if b < 14:
            hp = (b * 2) % 1
            name = 'Run' if int(b * 2) % 2 == 0 else 'Run2'
            dy = 22 * abs(math.sin(math.pi * hp))
            rot = 5
            sx, sy = 1 + 0.03 * math.exp(-hp * 7), 1 - 0.05 * math.exp(-hp * 7)
        elif b < 15:
            name, dx, rot = 'Dash', 130 * ease_out((b - 14) / 0.55), 0
        else:
            name, face, rot = 'Dash', -1, 0
            dx = 130 * (1 - ease_out((b - 15) / 0.55))
    else:                                     # 第 5 小節：蹲 → 大跳轉兩圈 → 亮相
        if b < 16.5:
            name, sx, sy = 'Land', 1.07, 0.9
        elif b < 18.0:
            u = (b - 16.5) / 1.5
            name, dy = 'Apex', 240 * math.sin(math.pi * u)
            spin = math.cos(4 * math.pi * u)
        else:
            u = (b - 18.0) / 0.5
            name = 'Dash'
            sx, sy = 1 + 0.07 * (1 - ease(u)), 1 - 0.1 * (1 - ease(u))
            sy *= 1 + 0.008 * math.sin(2 * math.pi * (b - 18) / 1.6)
    return name, face, spin, sx, sy, rot, dx, dy


def draw_character(world, t):
    name, face, spin, sx, sy, rot, dx, dy = pose_at(t)
    im, hx = POSES[name]
    moving = abs(dy) > 5 or abs(spin) < 0.99
    im = premul(sway(im, t, 9 if moving else 5))
    h = im.shape[0]
    X, Y = CX + dx, FEET - dy
    # 地上的影子（跳越高越小越淡）
    lift = min(1.0, max(dy, 0) / 240)
    shadow = np.zeros((H, W), np.float32)
    cv2.ellipse(shadow, (int(X), FEET + 4), (int(150 * (1 - 0.45 * lift)), int(22 * (1 - 0.45 * lift))), 0, 0, 360, 1.0, -1, cv2.LINE_AA)
    shadow = cv2.GaussianBlur(shadow, (0, 0), 9) * (0.55 * (1 - 0.6 * lift))
    world *= (1 - shadow[..., None])
    # 轉圈：x 縮放 = cos，負的就是轉到背面（左右翻）
    scx = face * sx * (spin if abs(spin) > 0.06 else math.copysign(0.06, spin))
    c, s = math.cos(math.radians(rot)), math.sin(math.radians(rot))
    A = np.array([[c * scx, -s * sy], [s * scx, c * sy]], np.float32)
    off = np.array([X, Y], np.float32) - A @ np.array([hx, h], np.float32)
    M = np.hstack([A, off[:, None]])
    layer = cv2.warpAffine(im, M, (W, H), flags=cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT, borderValue=0)
    over(world, layer)
    return X, Y - h * sy


def sparkle(layer, x, y, age, seed, life=0.7):
    """跳到最高點時往外散開的四角星。"""
    r = np.random.default_rng(seed)
    for i in range(10):
        ang = i / 10 * 6.28 + r.uniform(-0.25, 0.25)
        dist = 70 + 230 * ease_out(age / life) * r.uniform(0.6, 1)
        px, py = x + math.cos(ang) * dist, y + math.sin(ang) * dist * 0.75
        size = (18 + r.uniform(0, 14)) * (1 - (age / life) ** 2)
        if size <= 1:
            continue
        a = 1 - age / life
        pts = np.array([[px, py - size], [px + size * 0.22, py - size * 0.22], [px + size, py], [px + size * 0.22, py + size * 0.22],
                        [px, py + size], [px - size * 0.22, py + size * 0.22], [px - size, py], [px - size * 0.22, py - size * 0.22]], np.int32)
        cv2.fillPoly(layer, [pts], a, cv2.LINE_AA)


def frame(t):
    b = t / B
    p = b % 1
    world = bg.copy()
    # 每拍背景亮一下＋聚光燈
    world *= 1 + 0.07 * math.exp(-p * 5) * (b < 18.5)
    world += spot * (0.20 + 0.06 * math.exp(-p * 5))
    over_at(world, corpse, 70, FLOOR_TOP + 12 - corpse.shape[0])
    # 迪斯可光點
    disco = min(1.0, max(0.0, (b - 3.6) / 0.6)) * (1 - ease((t - 9.3) / 0.6))
    if disco > 0:
        for col, ph in DISCO:
            x = CX + 760 * math.sin(0.9 * t + ph)
            y = 400 + 150 * math.sin(1.3 * t + ph * 1.7)
            world += radial((H, W), x, y, 260, 200, 2.0)[..., None] * col * 0.22 * disco
    head = draw_character(world, t)
    dy_now = pose_at(t)[7]
    fx = np.zeros((H, W), np.float32)
    # 音符：每拍從頭上冒出一個（亮相前）
    for k in range(int(b) + 1):
        if k >= 18:
            break
        age = t - k * B
        if 0 <= age < 1.4:
            r = np.random.default_rng(100 + k)
            ang = r.uniform(-1, 1)
            nx = head[0] + 60 * ang + 70 * age * ang
            ny = head[1] - 20 - 160 * age
            a = min(1, age / 0.15) * (1 - age / 1.4)
            img = NOTE_IMG[k % 2] * a
            over_at(world, img, nx - 60, ny - 65)
    # 跳到最高點的星星
    for kb, seed in ((8.52, 1), (10.6, 2), (17.25, 3)):
        age = t - kb * B
        if 0 <= age < 0.7:
            sparkle(fx, head[0], head[1] + 110, age, seed)
    glow = cv2.GaussianBlur(fx, (0, 0), 7) * 0.9 + cv2.GaussianBlur(fx, (0, 0), 0.8)
    world += glow[..., None] * np.array([1.0, 0.93, 0.70], np.float32)
    # 彩帶
    age = t - CONF_T
    if age > 0:
        # 有空氣阻力：先往上噴，速度變慢後以固定速度飄下來
        kd, vt = 2.2, 230.0
        decay = (1 - math.exp(-kd * age)) / kd
        x = CONF['x0'] + CONF['vx'] * decay + 30 * np.sin(CONF['flut'] + age * 7)
        y = CONF['y0'] + vt * age + (CONF['vy'] - vt) * decay
        rot = CONF['rot'] + CONF['vr'] * age
        for i in range(NC):
            if not (-40 < x[i] < W + 40 and -40 < y[i] < H + 40):
                continue
            c, s = math.cos(rot[i]), math.sin(rot[i])
            w2, h2 = CONF['w'][i] / 2, CONF['h'][i] / 2 * abs(math.sin(CONF['flut'][i] + age * 11))
            pts = np.array([[-w2, -h2], [w2, -h2], [w2, h2], [-w2, h2]], np.float32) @ np.array([[c, s], [-s, c]], np.float32)
            pts += [x[i], y[i]]
            cv2.fillPoly(world, [pts.astype(np.int32)], tuple(float(v) for v in CONF['col'][i]), cv2.LINE_AA)
    # 鏡頭：每拍輕輕推一下，亮相時推大一點
    bump = 0.010 * math.exp(-p * 6) + (0.012 * math.exp(-p * 4) if int(b) % 4 == 0 else 0)
    bump += 0.05 * math.exp(-max(0.0, t - CONF_T) * 3) * (t >= CONF_T)
    z = 1.15 + bump
    cx = CX + 0.5 * (head[0] - CX)
    cy = max(H / 2 / z, 578 - 0.45 * max(dy_now, 0))
    M = np.float32([[z, 0, W / 2 - z * cx], [0, z, H / 2 - z * cy]])
    img = cv2.warpAffine(world, M, (W, H), flags=cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
    img = img * vignette
    fade = ease(t / 0.3) * (1 - ease((t - 9.45) / 0.5))
    img = img * fade
    gr = cv2.resize(grain[int(t * FPS) % len(grain)], (W, H), interpolation=cv2.INTER_NEAREST)
    img = img + gr[..., None] * fade
    return (np.clip(img, 0, 1) * 255 + 0.5).astype(np.uint8)


if __name__ == '__main__':
    if sys.argv[1] == 'stills':
        for ts in sys.argv[2:]:
            Image.fromarray(frame(float(ts))).save(f'dance_{ts}.png')
            print('still', ts)
    else:
        out, music = sys.argv[2], sys.argv[3]
        tmp = out[:-4] + '.tmp.mp4'
        p = subprocess.Popen(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{W}x{H}',
                              '-r', str(FPS), '-i', '-', '-i', music, '-map', '0:v', '-map', '1:a',
                              '-c:v', 'libx264', '-preset', 'veryfast', '-crf', '22', '-pix_fmt', 'yuv420p',
                              # Unity（Windows Media Foundation）：baseline 沒有 B 幀，時間戳不會被警告；標明 BT.709 色彩才不會偏色
                              '-profile:v', 'baseline', '-level', '4.1',
                              '-color_primaries', 'bt709', '-color_trc', 'bt709', '-colorspace', 'bt709',
                              '-c:a', 'aac', '-b:a', '192k', '-shortest', '-movflags', '+faststart', tmp], stdin=subprocess.PIPE)
        for i in range(int(DUR * FPS)):
            p.stdin.write(frame(i / FPS).tobytes())
            if i % 60 == 0:
                print('frame', i, flush=True)
        p.stdin.close()
        if p.wait() == 0:
            os.replace(tmp, out)
            print('done', out)
