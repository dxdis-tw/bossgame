"""把 Boss 射擊動畫第 6～8 張畫在圖上的子彈拿掉（真的子彈由程式發射，畫上的會「停在手上／空中」）。
第 5 張保留：子彈在拳頭上集氣，下一刻（0.4 秒）程式才發射真的子彈。
做法：拳頭右邊（x > XCUT）全部清掉；拳頭範圍內亮紅、亮白的光清掉，被光蓋住的拳頭用第 4 張（手伸直、沒有光）同位置補回。
用法：python3 clean_shoot.py <Sprites 資料夾> <輸出資料夾>
"""
import sys
import numpy as np, cv2
from PIL import Image
src, dst = sys.argv[1], sys.argv[2]
XFIST, XCUT, Y0, Y1 = 188, 218, 30, 110      # 拳頭範圍（320x200 圖的像素）
def load(i): return np.asarray(Image.open(f'{src}/Boss_Shoot_0{i}.png').convert('RGBA')).astype(np.float32)
def glow(a):
    r, g, b, al = a[..., 0], a[..., 1], a[..., 2], a[..., 3]
    luma = (r + g + b) / 3
    return (al > 8) & (((luma > 110) & (r > g + 45) & (r > 100)) | (luma > 185))
ref = load(4)
ref_ok = (ref[..., 3] > 200) & ~glow(ref)
for i in (6, 7, 8):
    a = load(i)
    zone = np.zeros(a.shape[:2], bool); zone[Y0:Y1, XFIST:] = True
    m = glow(a) & zone
    m = (cv2.dilate(m.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0) & zone
    halo = (a[..., 3] < 235) & (a[..., 0] > a[..., 1] + 20) & zone
    m |= halo
    m[:, XCUT:] = True                                     # 拳頭右邊全部清掉（飛出去的子彈、光痕）
    out = a.copy(); out[m, 3] = 0
    fill = m & ref_ok; fill[:, XCUT:] = False
    out[fill] = ref[fill]
    Image.fromarray(np.clip(out, 0, 255).astype(np.uint8)).save(f'{dst}/Boss_Shoot_0{i}.png')
    print('cleaned', i, int(m.sum()), 'px removed,', int(fill.sum()), 'filled')
