"""勝利 CG：主角走出競技場（10 秒，1920x1080，30fps）。D 的 GameFlowController 在 Boss 倒下後播放。
輸出放到 Art/Resources/Cutscenes/victory_cg.mp4（要 Python、numpy、opencv、Pillow、ffmpeg）。
用法：python3 victory_cg.py stills 0.8 2.5 ...   → 輸出關鍵畫面 PNG
      python3 victory_cg.py render out.mp4      → 整支影片
"""
import math, subprocess, sys
import numpy as np, cv2
from PIL import Image, ImageDraw, ImageFont

from pathlib import Path
G = str(Path(__file__).resolve().parents[2]) + '/'   # Assets/_Game/
W, H, FPS, DUR = 1920, 1080, 30, 10.0
K = 4.0 / 3.0                      # 世界解析度 = 1920 單位 × K（給鏡頭推近用）
WW, WH = int(W * K), int(H * K)
BAR = 132                          # 上下黑邊
GOLD = np.array([205, 170, 104], np.float32) / 255
WARM = np.array([1.0, 0.80, 0.55], np.float32)

rng = np.random.default_rng(7)


def ease(x):
    x = min(max(x, 0.0), 1.0)
    return x * x * (3 - 2 * x)


def clamp01(x):
    return min(max(x, 0.0), 1.0)


def load_rgba(path):
    return np.asarray(Image.open(path).convert('RGBA')).astype(np.float32) / 255


def load_rgb(path, size):
    im = Image.open(path).convert('RGB').resize(size, Image.LANCZOS)
    return np.asarray(im).astype(np.float32) / 255


def crop(im):
    ys, xs = np.where(im[..., 3] > 0.02)
    return im[ys.min():ys.max() + 1, xs.min():xs.max() + 1].copy()


def head_x(im):
    """頭部中心 x（最上面 12% 的平均），跟 A 的 WandererSpriteSetup 一樣，換圖時頭不會左右跳。"""
    a = im[..., 3]
    top = max(1, int(a.shape[0] * 0.12))
    ys, xs = np.where(a[:top] > 0.5)
    return float(xs.mean())


def premul(im):
    out = im.copy()
    out[..., :3] *= out[..., 3:4]
    return out


def resize(im, scale):
    h, w = im.shape[:2]
    nw, nh = max(1, int(round(w * scale))), max(1, int(round(h * scale)))
    return cv2.resize(im, (nw, nh), interpolation=cv2.INTER_AREA if scale < 1 else cv2.INTER_CUBIC)


def over(dst, src_pm, x, y, alpha=1.0):
    """把預乘 alpha 的 src 疊到 dst（float RGB）上，左上角 (x, y) 可以是小數以外的整數。"""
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


def rim(im_pm, shift, color, strength):
    """右邊緣的暖色輪廓光（光從前方/右邊來）。"""
    a = im_pm[..., 3]
    shifted = np.zeros_like(a)
    shifted[:, :-shift] = a[:, shift:]
    edge = np.clip(a - shifted, 0, 1)
    edge = cv2.GaussianBlur(edge, (0, 0), max(0.6, shift * 0.25)) * a
    out = im_pm.copy()
    out[..., :3] += edge[..., None] * color * strength
    return out


def radial(shape, cx, cy, rx, ry, power=2.0):
    yy, xx = np.mgrid[0:shape[0], 0:shape[1]].astype(np.float32)
    d = np.sqrt(((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2)
    return np.clip(1 - d, 0, 1) ** power


def camera(world, z, cx, cy):
    """z = 1 時畫面剛好是 1920 單位寬；cx, cy 是 1920 單位座標。"""
    vw, vh = W / z, H / z
    x0 = min(max(cx - vw / 2, 0), W - vw)
    y0 = min(max(cy - vh / 2, 0), H - vh)
    s = z / K
    M = np.float32([[s, 0, -x0 * K * s], [0, s, -y0 * K * s]])
    return cv2.warpAffine(world, M, (W, H), flags=cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)


def sway(im, t, amp, start_frac=0.32, freq=0.55, wave=0.012):
    """斗篷、辮子被風吹：越下面擺動越大。"""
    h, w = im.shape[:2]
    ys = np.arange(h, dtype=np.float32)
    f = np.clip((ys / h - start_frac) / (1 - start_frac), 0, 1) ** 1.6
    dx = amp * f * np.sin(2 * math.pi * freq * t + ys * wave) + amp * 0.35 * f * np.sin(2 * math.pi * freq * 2.3 * t + ys * wave * 2.7)
    mapx = np.tile(np.arange(w, dtype=np.float32), (h, 1)) - dx[:, None]
    mapy = np.tile(ys[:, None], (1, w))
    return cv2.remap(im, mapx, mapy, cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT, borderValue=0)


# ───────────── 素材 ─────────────
idle = crop(load_rgba(G + 'Player/Art/Wanderer/Wanderer_Idle.png'))
run = [crop(load_rgba(G + f'Player/Art/Wanderer/Wanderer_{n}.png')) for n in ('Run', 'Run2')]
corpse = crop(load_rgba(G + 'Boss/Sprites/Boss_Death_08.png'))

# 鏡頭一：戰鬥的競技場（D 的背景＋地板），Boss 倒在前景
bg1 = load_rgb(G + 'UI/Art/HandPainted/BattleArcade.png', (WW, WH))
bg1 = bg1 * np.array([0.60, 0.62, 0.68], np.float32)
bg1 += radial(bg1.shape, 2150 * K, 520 * K, 1500 * K, 1000 * K, 1.6)[..., None] * WARM * 0.20
floor_img = Image.open(G + 'UI/Art/HandPainted/StonePlatform.png').convert('RGB')
fh = int(floor_img.height * WW / floor_img.width)
floor = np.asarray(floor_img.resize((WW, fh), Image.LANCZOS)).astype(np.float32) / 255
FLOOR_TOP = 800
ftop = int(FLOOR_TOP * K)
vis = min(fh, WH - ftop)
bg1[ftop:ftop + vis] = floor[:vis] * np.array([0.50, 0.50, 0.53], np.float32)
bg1[ftop:ftop + vis] += radial((vis, WW), 1300 * K, 0, 1100 * K, 260 * K, 1.5)[..., None] * WARM * 0.10

IDLE_H = 600.0                                  # 鏡頭一主角身高（1920 單位）
s_idle = IDLE_H * K / idle.shape[0]
idle_w = resize(idle, s_idle)
idle_hx = head_x(idle_w)

c_scale = 560 * K / corpse.shape[1]
corpse_w = premul(resize(corpse, c_scale))
corpse_w = cv2.GaussianBlur(corpse_w, (0, 0), 2.2)
corpse_w[..., :3] *= np.array([0.58, 0.52, 0.52], np.float32)

# 鏡頭二：標題畫面的拱門（D 的背景），主角剪影走進拱門外的光
bg2 = load_rgb(G + 'UI/Art/HandPainted/TitleArena.png', (WW, WH))
xs = np.linspace(0, 1, WW, dtype=np.float32)
bg2 *= (0.55 + 0.30 * xs)[None, :, None]
OPEN = (1572.0, 470.0)                          # 拱門開口中心（1920 單位）
STEP_Y = 716.0                                  # 最上面一階
# 光芒：拱門裡亮的天空做放射狀模糊
small = cv2.resize(load_rgb(G + 'UI/Art/HandPainted/TitleArena.png', (640, 360)), (640, 360))
lum = small @ np.array([0.3, 0.55, 0.15], np.float32)
win = radial((360, 640), OPEN[0] / 3, OPEN[1] / 3, 95, 125, 0.6)
mask = np.clip((lum - 0.45) / 0.3, 0, 1) * win
rays = np.zeros_like(mask)
ocx, ocy = OPEN[0] / 3, (OPEN[1] - 40) / 3
for i in range(28):
    sc = 1 + i * 0.075
    M = np.float32([[sc, 0, ocx * (1 - sc)], [0, sc, ocy * (1 - sc)]])
    rays += cv2.warpAffine(mask, M, (640, 360)) * (1 - i / 28) ** 1.4
rays = cv2.GaussianBlur(rays / rays.max(), (0, 0), 2.5)
rays = cv2.resize(rays, (WW, WH), interpolation=cv2.INTER_CUBIC)[..., None] * WARM
glow_core = radial((WH, WW), OPEN[0] * K, (OPEN[1] + 30) * K, 250 * K, 330 * K, 1.4)[..., None] * np.array([1.0, 0.90, 0.72], np.float32)
spill = radial((WH, WW), OPEN[0] * K, 780 * K, 520 * K, 230 * K, 1.8)[..., None] * WARM

WALK_H = 245.0
s_run = WALK_H * K / idle.shape[0]              # 跟站立圖同一個比例（遊戲裡也是共用比例）
run_w = []
for r in run:
    rr = premul(resize(r, s_run))
    rr[..., :3] = rr[..., :3] * 0.10 + np.array([0.035, 0.035, 0.05], np.float32) * rr[..., 3:4]
    rr = rim(rr, 3, np.array([1.0, 0.80, 0.55], np.float32), 0.75)
    run_w.append((rr, head_x(rr)))

# 畫面效果
yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
vignette = np.clip(1 - 0.55 * (((xx - W / 2) / (W * 0.62)) ** 2 + ((yy - H / 2) / (H * 0.62)) ** 2), 0, 1)[..., None]
grain = [rng.normal(0, 0.006, (H // 2, W // 2)).astype(np.float32) for _ in range(6)]
NP = 110
P = dict(x=rng.uniform(0, W, NP), y=rng.uniform(BAR, H - BAR, NP), vx=rng.uniform(4, 18, NP),
         vy=rng.uniform(-28, -8, NP), r=rng.uniform(1.2, 3.6, NP), ph=rng.uniform(0, 6.28, NP), b=rng.uniform(0.25, 0.9, NP))

font = ImageFont.truetype(G + 'UI/Fonts/Bellefair-Regular.ttf', 40)


def text_layer(text, tracking=14):
    widths = [font.getbbox(c)[2] - font.getbbox(c)[0] if c != ' ' else 16 for c in text]
    total = sum(widths) + tracking * (len(text) - 1)
    img = Image.new('L', (W, BAR), 0)
    d = ImageDraw.Draw(img)
    x = (W - total) / 2
    for c, w in zip(text, widths):
        if c != ' ':
            d.text((x - font.getbbox(c)[0], BAR / 2 - 26), c, font=font, fill=255)
        x += w + tracking
    return np.asarray(img).astype(np.float32)[..., None] / 255


caption = text_layer('BEYOND  THE  THRESHOLD')
SHOT2 = 3.4          # 鏡頭二開始（交叉淡化 0.7 秒）
XF = 0.7


def shot1(t):
    world = bg1.copy()
    breath = 1 + 0.006 * math.sin(2 * math.pi * t / 2.4)
    im = sway(idle_w, t, 7 * K)
    if abs(breath - 1) > 1e-4:
        im = cv2.resize(im, (im.shape[1], int(im.shape[0] * breath)), interpolation=cv2.INTER_LINEAR)
    pm = premul(im)
    pm[..., :3] *= np.array([0.80, 0.78, 0.76], np.float32)
    pm = rim(pm, 5, np.array([1.0, 0.76, 0.46], np.float32), 0.6)
    feet = (FLOOR_TOP + 6) * K
    # 倒在身後的 Boss（先畫，在主角後面）
    over(world, corpse_w, 330 * K, (FLOOR_TOP + 10) * K - corpse_w.shape[0])
    over(world, pm, 1180 * K - idle_hx, feet - pm.shape[0])
    z = 1.0 + 0.075 * ease(t / 4.1)
    return camera(world, z, 1000 + 120 * ease(t / 4.1), 560)


def walker(u):
    """鏡頭二主角剪影：u 是鏡頭二的時間。回傳 (圖, 頭中心偏移, x, 腳的 y, 透明度)。"""
    step = 0.30
    idx = int(u / step) % 2
    phase = (u / step) % 1
    x = 1170 + (1585 - 1170) * clamp01(u / 4.7)
    bob = -5 * abs(math.sin(math.pi * phase))
    alpha = 1 - ease((u - 4.05) / 1.0)
    im, hx = run_w[idx]
    return im, hx, x, STEP_Y + 12 + bob, alpha


def shot2(u):
    world = bg2.copy()
    inten = 0.35 + 0.65 * ease(u / 4.6)
    bloom = ease((u - 4.3) / 1.2)
    im, hx, x, feet, alpha = walker(u)
    if alpha > 0.001:
        near = clamp01((x - 1350) / 230)
        over(world, im, x * K - hx, feet * K - im.shape[0], alpha * (1 - 0.25 * near))
    world += rays * (0.30 * inten + 0.45 * bloom)
    world += glow_core * (0.55 * inten + 1.5 * bloom)
    world += spill * (0.18 * inten + 0.4 * bloom)
    z = 1.0 + 0.32 * ease(u / 6.6)
    return camera(world, z, 1290 + 250 * ease(u / 6.6), 560 - 40 * ease(u / 6.6))


def frame(t):
    if t < SHOT2:
        img = shot1(t) * (1 - 0.88 * ease((t - (SHOT2 - 0.4)) / 0.4))
    else:
        img = shot2(t - SHOT2) * (0.12 + 0.88 * ease((t - SHOT2) / 0.55))
    # 灰塵、光點（往上飄）
    layer = np.zeros((H, W), np.float32)
    px = (P['x'] + P['vx'] * t + 14 * np.sin(P['ph'] + t * 0.9)) % W
    py = P['y'] + P['vy'] * t
    py = BAR + (py - BAR) % (H - 2 * BAR)
    flick = P['b'] * (0.65 + 0.35 * np.sin(P['ph'] * 3 + t * 2.3))
    for i in range(NP):
        cv2.circle(layer, (int(px[i]), int(py[i])), int(P['r'][i] + 0.5), float(flick[i]), -1, cv2.LINE_AA)
    layer = cv2.GaussianBlur(layer, (0, 0), 1.6)
    img = img + layer[..., None] * WARM * 0.55
    img = img * vignette
    # 結尾：亮起來 → 轉黑
    u = t - SHOT2
    white = ease((u - 4.5) / 1.1) * (1 - ease((u - 5.7) / 0.5))
    img = img * (1 - 0.30 * white) + np.array([1.0, 0.92, 0.78], np.float32) * 0.30 * white
    fade = ease(t / 0.6) * (1 - ease((t - 9.15) / 0.75))
    img = img * fade
    g = cv2.resize(grain[int(t * FPS) % len(grain)], (W, H), interpolation=cv2.INTER_NEAREST)
    img = img + g[..., None] * fade
    # 黑邊＋字
    img[:BAR] = 0
    img[H - BAR:] = 0
    cap = ease((t - 5.6) / 0.8) * (1 - ease((t - 8.7) / 0.6))
    if cap > 0:
        img[H - BAR:] += caption * GOLD * cap
    return (np.clip(img, 0, 1) * 255 + 0.5).astype(np.uint8)


if __name__ == '__main__':
    if sys.argv[1] == 'stills':
        for ts in sys.argv[2:]:
            Image.fromarray(frame(float(ts))).save(f'still_{ts}.png')
            print('still', ts)
    else:
        out = sys.argv[2]
        tmp = out[:-4] + '.tmp.mp4'
        p = subprocess.Popen(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{W}x{H}',
                              '-r', str(FPS), '-i', '-', '-c:v', 'libx264', '-preset', 'veryfast', '-crf', '22',
                              '-pix_fmt', 'yuv420p', '-movflags', '+faststart', tmp], stdin=subprocess.PIPE)
        n = int(DUR * FPS)
        for i in range(n):
            p.stdin.write(frame(i / FPS).tobytes())
            if i % 30 == 0:
                print('frame', i, flush=True)
        p.stdin.close()
        if p.wait() == 0:
            import os
            os.replace(tmp, out)
            print('done', out)
