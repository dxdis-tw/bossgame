# 打刀四連斬大招預覽

四段動作依序是橫斬、斜上挑、直下劈、斜向終結。這裡的圖集、播放表和循環預覽對應 Unity 裡啟用的打刀大招。

角色動作採用現有普攻的橫斬、上挑、下劈與收勢影格，搭配既有打刀斬擊素材銜接最後一刀。逐格對齊前腳，讓它在上挑與下劈時留在相近的位置，再向前踏進終結斬。

| 檔案 | 用途 |
| --- | --- |
| `FourSlash_Preview.gif` | 循環預覽。循環起訖有額外停留，便於看清楚起手和收刀前的姿勢。 |
| `FourSlash_Comparison.png` | 相同比例的刀光對照。上排是四個普攻動作，下排是新版四連斬。 |
| `FourSlash_InGame.png` | 正式戰鬥的 Unity Game 視窗截圖。上排是修正 Prefab 倍率前，下排是修正後。 |
| `FourSlash_Poses.png` | 32 張角色含打刀姿勢，8 欄 × 4 列。 |
| `FourSlash_FX.png` | 32 張刀光格，8 欄 × 4 列，含透明空格。 |
| `FourSlash_Timing.json` | 36 個播放格，40 FPS，動作全長 0.9 秒。每格指定角色格及刀光格。 |

圖集每格 512 × 512，索引從左上角的 0 開始，由左到右、由上到下。對齊現有打刀連擊的 280 PPU 和腳底基準，兩張圖集的 pivot 都在格內左下起算 `(256, 42)`，Unity 正規化 pivot 為 `(0.5, 0.08203125)`。刀光疊在角色圖上方。預覽依遊戲的預設值呈現刀光，寬 2.28 倍、高 1.64 倍，沿出刀方向前移 0.32 個 Unity 單位。

四次視覺重拍落在第 5、11、17、24 格（從 0 起算），分別為 0.125、0.275、0.425、0.600 秒。`fx` 為 `null` 時隱藏刀光。這些時間點供動畫使用。

## 初版生成提示詞

初版角色與武器影格使用 Codex 內建 imagegen 產生。目前採用專案現有動作，搭配重新繪製的金白刀光。

### 四個主姿勢

```text
Use case: stylized-concept. Produce one brand-new transparent 2x2 sprite sheet of four consecutive key poses for a rapid four-hit ULTIMATE animation in an original 2D side-scrolling fantasy game. Reference 1 is the exact character design: same adult female Wanderer, face, rough charcoal gray weathered hood and long cloak with brass clasp, long dark brown braid, muted rust-red scarf, beige wraps, brown boots, same painterly textured gouache and grounded proportions. Reference 2 is the exact held weapon: a slim subtly curved silver uchigatana, bronze disk guard, dark diamond-wrap handle. Reference 3 shows intended ingame character rendering and dynamic stance. Match the character and sword closely. Keep identical clothing details and face/head size across all 4 poses. Orthographic side-view camera and all four look to the RIGHT. Four equal square cells each with one complete, large, uncropped figure (including the blade and the boots), enough dead space between figures to crop into quadrants, feet aligned within each row. TL: low forward lunge with katana extended forward almost horizontally slightly down, flat side-on view. TR: driving diagonal rising pose, body coils toward right, blade reaching far upward/right on diagonal. BL: tall dramatic descending cut into the right side, knees driving down with sword angled steeply down/right at the end of a broad vertical arc. BR: deep planted finishing lunge with fully extended sword to the right at a clean shallow upward angle, feet apart and long cloak unfurling behind. Vary limb and body silhouettes across the four cells. Solid crisp readable isolated character silhouettes. For clean in-engine layering use real transparent alpha throughout, only the characters and the single held sword in every cell, no surrounding haze or lighting bloom, no slash streaks, no particles, no shadows on the ground, no scenery, no blood, no targets, no text, no panel outlines, no props. Highest resolution square canvas possible.
```

### 起手、過渡與收勢

```text
Use case: stylized-concept. Produce one new square 2x2 transparent game sprite sheet containing four animation in-between frames. Image 1 is the already approved four attack poses, use the identical character, similar size and rendering; image 2 is the actual adult Wanderer character and image 3 is her exact uchigatana weapon. Match the matte textured gouache, charcoal gray weathered cloak with hood and bronze clasp, dark brown braid, muted rust scarf, beige wraps and brown boots. Keep the woman facing screen RIGHT in every cell, full head-to-boot and full held sword visible. Put one pose in the center of each square quadrant, with a wide fully transparent central gutter and margin on every side (swords and capes also stay within their individual cells). Upper left: the poised anticipation immediately before a left-to-right horizontal swipe, compact stance with half-bent legs, blade still sheathed at her hip, hands at waist, calm cloth. Upper right: close, strong grounded low rightward step, as a transitional recoil from a horizontal swipe, unsheathed sword tip held LOW to the right, handle close to waist. Lower left: the completion of a powerful vertical chop, lunge with forward knee bent, shoulders and hood leaning toward screen right, arms follow through low below the belt, point of the unsheathed sword directed STEEPLY DOWN in front of her toward the ground, slim complete blade fully visible. Lower right: upright calm recovery, both boots grounded, slowly lowering the drawn blade with tip angled down and right from the hip below chest level, cloak and braid settling. Maintain entirely separate, clean alpha-edged character silhouettes, no bloom or lighting effects, no sword trails, no shadows, no gore, no text or panel edges, no target, no props, no scenery. Highest square resolution possible.
```
