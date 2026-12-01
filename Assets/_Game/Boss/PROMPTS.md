# Boss — ChatGPT 生圖提示詞

Boss 的原始動作表 `Sprites/Boss_OriginalSheet.png` 是 C 做的。2026-12-01 起 A 代改 Boss（C 同意），新加的圖記錄在這裡。

## 跳砍 JumpSlam（2026-12-01，8 格）

**為什麼要新圖**：12-01 使用者試玩說跳砍「應該要往下砍而不是往前砍」。跳砍沒有自己的動畫，只能借刀砍動畫：第 4 格刀舉過頭、第 5 格起是橫向的大刀光（往前揮）。

**還沒有新圖時的暫時做法（12-01）**：空中一直停在刀砍第 4 格（刀舉過頭），落地那一刻才播第 5 格刀光，再加地面衝擊波。新圖做好後換成下面 8 格。

**12-01 已匯入（第一次就成功）**：原檔 `下載/兜帽劍士跳躍斬擊圖集.png`（1536×1024、2 排 × 4 格、透明，8 格都照提示詞畫）。細節見最後「12-01 匯入結果」。

**為什麼是 8 格**：使用者 12-01 說其他動作（待機、射擊、刀砍、死亡）都是 8 格，跳砍也要多一點（第一版提示詞只有 3 格：空中舉刀、往下劈、落地）。

每一格在遊戲裡什麼時候出現：

| 格 | 姿勢 | 遊戲裡的時機 |
|---|---|---|
| 1 | 蹲低準備跳 | 起跳前蹲 0.35 秒（地上的框已經出現） |
| 2 | 蹬地起跳 | 往上跳的前半 |
| 3 | 空中、刀往上舉 | 往上跳的後半 |
| 4 | 跳到最高、刀舉過頭 | 在玩家頭上跟著玩家＋停住；**一閃在這一格握刀的手上** |
| 5 | 開始往下揮 | 往下掉的前半（很快，約 0.06 秒） |
| 6 | 往下劈、直的刀光 | 往下掉的後半 |
| 7 | 落地、刀砍進地面 | 砸到地上那一刻（判定、鏡頭震動、衝擊波） |
| 8 | 起身、把刀拔出來 | 收招 |

### 怎麼生

1. ChatGPT 開一個新對話
2. 上傳 `下載/參考圖_Boss_動作表.png`（C 的原始動作表，透明處清成白色）
3. 貼上下面的提示詞
4. 存到「下載」，跟 Claude 說檔名

```
Image 1 is the sprite sheet of the boss in my 2D side-scrolling game (rows: Idle, Shoot, Slash, Stagger, Death; 8 frames per row). Draw a NEW 8-frame animation for this exact same character: "Jump Slam".

Keep EXACTLY the same character design and art style as image 1: small chibi proportions, dark hood with gold trim, white hair, dark face mask, red scarf, tattered dark cloak with gold edging, dark armour and boots, the same thin curved sword, the same painterly pixel-art look, colours and level of detail. Use the Slash row as the reference for the sword and for the glowing red crescent trail.

The boss crouches, leaps high and chops STRAIGHT DOWN onto the ground below it: a vertical downward cut, NOT a forward horizontal slash.

Layout: 8 frames in a grid of 2 rows x 4 columns, read left to right, top row first (frames 1-4 on the top row, frames 5-8 on the bottom row). One character per cell, evenly spaced, not overlapping. Draw every frame in place, centred in its cell: do not move the character up or down between cells (the game moves the character).

1. CROUCH: crouching low before the jump, knees deeply bent, both hands gripping the sword hilt at the hip, blade pointing back.
2. TAKE-OFF: springing up, legs pushing off and stretching, arms starting to lift the sword.
3. RISING: in the air, knees tucked up, both hands lifting the sword above the head, cloak trailing downward.
4. AIR: top of the jump, body upright, both hands holding the sword high above the head, blade pointing up and back, ready to strike down. Cloak and scarf float upward.
5. SWING: still in the air, arms starting to swing the sword forward and down over the head; the glowing red trail begins above the head.
6. CHOP: falling, both arms swinging the sword straight DOWN in front of the body, the blade pointing at the ground. A glowing red crescent trail runs VERTICALLY in front of the body, from above the head down to below the feet.
7. IMPACT: landed in a deep crouch, the blade struck down into the ground just in front of the feet, the end of the red trail at the blade, a small burst of grey dust and red sparks where the blade hits the ground.
8. RECOVER: rising from the crouch, pulling the sword out of the ground, returning toward a ready stance.

Strict side view facing RIGHT in all 8 frames, like image 1. The character is the same size in all 8 frames. Landscape 1536x1024 canvas. Genuinely transparent background (real alpha PNG), no ground line, no shadow, no text, no labels, no frame numbers, no frame borders.
```

### 不滿意時（在同一個對話裡說）

| 問題 | 回 ChatGPT |
|---|---|
| 某一格不對（例：第 6 格） | `Redo only frame 6. Keep the other 7 frames exactly the same.` |
| 格數不對、排成一長排、擠在一起 | `Use exactly 8 frames in a grid of 2 rows x 4 columns, one character per cell, evenly spaced.` |
| 8 格一起生，品質太差 | 分兩次：先說 `Draw only frames 1-4, in one row.`，滿意後再說 `Now draw frames 5-8 in one row, same character size as the previous image.` |
| 刀光又變成往前揮 | `In frame 6 the red trail must be vertical: from above the head straight down to the ground in front of the feet.` |
| 背景不透明（白底或畫了灰白格子） | `Make the background genuinely transparent (real alpha channel). Do not paint a checkerboard.`（或交給 Claude 用 `Player/Art/Wanderer/Tools~/remove_white_bg.ps1` 去背） |
| 角色跟原本的不像 | 開新對話重來，比在同一個對話裡一直改有效 |

有幾格不完美也可以先拿來：匯入時可以跳過壞掉的格（例如第 5 格不好，往下掉時就只用第 6 格）。

### 匯入時 Claude 要做

1. 檢查透明（PNG color type 6、四角 alpha 0）
2. 切成 8 張（一格一個角色；刀光、灰塵算同一格），縮放到跟現在的 Boss 一樣大（用兜帽寬度、臉的大小跟 `Boss_Idle_01.png` 比）
3. 每張放進 320×200（放不下就加高）：地上的格（1、2、7、8）照「腳底在中心下方 80 像素」對齊，空中的格（3～6）對齊頭。存成 `Sprites/Boss_JumpSlam_01～08.png`。`BossSpriteImporter` 會自動設 PPU 100、Point，pivot 實際上是圖片中心
4. 建 `Animations/Boss_JumpSlam.anim`＋`Boss.controller` 的 `JumpSlam` 狀態。C 的 `BossPrefabBuilder` 也會重設 Prefab 的碰撞框、Rigidbody，要用它的話先確認 Prefab 這些值跟它設的一樣
5. `BossController.JumpSlamRoutine` 照上面的表換格（`HoldJumpFrame(格)`）；量第 4 格握刀的手，改 `jumpHandOffset`（一閃的位置）
6. 在 scratchpad 疊圖比對大小，再請使用者在 Test_A 試（Q 收弓 → B 叫 Boss → 2 進二階段）

**重生某幾格時**：圖檔名、`.meta`、動畫都不用動，只要重跑切圖工具蓋掉 PNG（同檔名，GUID 不變）：
`& Assets\_Game\Boss\Tools~\build_jumpslam.ps1 -SheetPath <新圖> -IdlePath Assets\_Game\Boss\Sprites\Boss_Idle_01.png -OutDir <先輸出到 scratchpad 檢查> -PreviewPath <預覽圖> -Scale 0.67`
（2 排 × 4 格的圖才適用；對齊點是程式自動找的：靴子＝最下面的深色像素、頭＝白頭髮那一塊，換圖後要看預覽確認）

### 12-01 匯入結果

- 光暈：不透明度 31 以下的淡霧濾掉（跟 C 的原圖一樣），8 格之間沒有東西跨格
- 縮放 **0.67**：站姿（第 2、8 格）身高約 249 像素 → 待機 167 像素。兜帽比待機大約 1.1～1.2 倍（AI 畫得比較 Q），臉差不多大，遊戲裡看不太出來
- 畫布 **320×360**（舉刀、直的刀光放不下 320×200），pivot 是圖片中心
  - 地上的格（1、2、7、8）：**後腳**（左邊那隻靴子，面向右）對齊待機的後腳，腳底在中心下方 80 像素（跟 C 的刀砍動畫一樣用後腳）
  - 空中的格（3～6）：頭（白頭髮）對齊第 2 格的頭
- 一閃的位置 `jumpHandOffset` = (0.45, 0.88)：第 4 格兩個拳頭的中心（畫布 205, 92）
- `.meta` 是手寫的（照 `Boss_Slash_08.png.meta`，新的 GUID），`Boss.controller` 加了 `JumpSlam` 狀態（`&1102005`，複製 Death 狀態的格式）
- 程式時間表：蹲第 1 格 → 起跳前 30% 第 2 格、之後第 3 格 → 在頭上跟著＋鎖定第 4 格（一閃）→ 往下砸前 0.08 秒第 5 格 → 往下掉第 6 格 → 落地第 7 格停 `jumpImpactHold` 0.45 秒 → 第 8 格到收招結束（`jumpSlamRecovery` 1 秒）
