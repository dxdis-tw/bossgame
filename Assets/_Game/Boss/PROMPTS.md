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
- **12-03 起二階段不用這 8 張了**：拿著劍時改用下面的 DuelMelee 姿勢。一階段用 Test_A 按 3 叫跳砍時，還是這 8 張

## 二階段舊招拿劍的姿勢 DuelMelee（2026-12-03，16 格，Codex 生）

**為什麼要新圖**：12-03 D 把二階段改成「拿劍決鬥」：Boss 本體的圖藏起來，改顯示 `Resources/DuelTrial/DuelPoses.png`（沒畫劍），再由程式疊一把劍 `OathBlade.png`。同一天使用者決定把 A 12-01 的舊招（突進斬、近身快斬、跳砍、後跳接突進斬）加回二階段，並說「圖要重生、要一直握著刀」。舊圖的劍是畫在圖上的，跟 D 的劍不一樣，所以照 D 的做法重生：**圖上不畫劍，握劍的手畫成空拳，劍由 `DuelSwordRig` 疊上去**。同一天也把劍翻面成刀刃朝下（`DuelSwordRig.PlaceBlade` 多鏡像一次）。

**成品**：
- 圖：`Resources/DuelTrial/DuelMeleePoses.png`
  - 1536×1024，4×4 格
  - 每格 384×256，比 D 的 256 寬：弓步、衝刺伸出去的手和斗篷才不會被裁掉
  - 中心點在格子正中間、靴底第 223 列；PPU 100
  - `.meta` 照弓的大招圖的寫法：單張 Sprite、不壓縮、沒 mipmap、新 GUID
- 程式：
  - `DuelSwordRig`：`Pose.CutWindup`～`Pose.SlamReady`、`Grips`
  - `BossController.Melee.cs`：把動畫的格數換成姿勢和劍的角度

| 格 | 姿勢 | 用在 | 握拳（格內像素） | 劍的角度 |
|---|---|---|---|---|
| 1 | 低身蓄力，拳頭在頭後 | 突進斬蓄力（一閃在這裡） | (144, 105) | 71→230 |
| 2 | 往前衝 | 突進斬衝刺中 | (127, 122) | 260 |
| 3 | 揮到胸前 | 揮刀中（兩招共用） | (220, 122) | 140 |
| 4 | 弓步、手臂伸直 | 砍到＋砍完停住 | (247, 136) | 80→62 |
| 5 | 站起收刀 | 收刀，接 D 的 Guard | (177, 148) | 62→71 |
| 6 | 拳頭舉過頭 | 近身快斬舉刀（一閃在這裡） | (183, 43) | 71→220 |
| 7 | 往後跳 | 後跳中 | (222, 110) | 110 |
| 8 | 落地蹲低 | 後跳起跳前、落地 | (220, 157) | 80 |
| 9 | 深蹲 | 跳砍蹲（紅光提早時閃在這裡） | (207, 167) | 75 |
| 10 | 蹬地 | 起跳前半 | (217, 131) | 170 |
| 11 | 空中上升 | 起跳後半 | (229, 92) | 200 |
| 12 | 頂點，拳頭舉過頭 | 頂點（紅光在這裡） | (152, 57) | 235→215 |
| 13 | 往下劈 | 往下砸 | (207, 160) | 140→40 |
| 14 | 落地深蹲 | 插地：地面以下的劍身剪掉 | (217, 202) | 20 |
| 15 | 起身 | 拔刀（劍還埋在地裡） | (212, 175) | 35 |
| 16 | 站好 | 收招結束，接 Guard | (182, 143) | 71 |

- 角度：0 = 刀尖朝下、90 = 朝前、180 = 朝上、超過 180 = 往後
- `Grips` 的換算：((x − 192) ÷ 100, (223 − y) ÷ 100)
- 揮刀的時候（刀砍格 8～12、跳砍 11～14），劍尖有紅白拖尾，取代舊圖上畫的紅色刀光
- 遠程招式（扇形、彈幕、狙擊）不用新圖，用 D 的 Cast／Close

### 怎麼生（Codex，12-03 第一次用）

1. 參考圖：把 D 的 `DuelPoses.png` 透明處清成白色（深色角色放在透明背景上，AI 看不清楚），放進 `C:\Users\NICK\Desktop\project\codex-art`
2. Claude 在 PowerShell 跑兩次，第一張是格 1～8，第二張是格 9～16。提示詞要用單引號，不然 PowerShell 會把 `$imagegen` 當成變數：
   `& "$env:LOCALAPPDATA\Programs\OpenAI\Codex\bin\codex.exe" exec --skip-git-repo-check -C <codex-art> -i <參考圖> -o <回覆存檔> '<提示詞>'`
3. 圖存在 `C:\Users\NICK\.codex\generated_images\<編號>\`。Codex 在 Windows 上是唯讀模式，不能自己存進資料夾。12-03 的原圖已複製到 `Reference~/DuelMelee_SheetA_Codex.png`、`Reference~/DuelMelee_SheetB_Codex.png`
4. **額度**：兩次 Codex 都自己多畫了一次，共用掉 4 張。它的理由是背景有霧、人物太大，但其實：
   - 背景是透明的：alpha 0 的像素還留著顏色，看起來才像霧
   - 人物大小切圖工具會自己縮
   - 下次提示詞最後加一句 `Generate the image only once; do not make a second attempt.`

第一張（格 1～8）：

```
$imagegen Image 1 is the pose sheet of the boss in my 2D side-scrolling game (15 poses on a 4x4 grid). In these poses the boss holds NO sword: the game draws the sword as a separate sprite inside his clenched sword hand. Draw 8 NEW poses for this exact same character, for his sword attacks.

Keep EXACTLY the same character design and art style as image 1: small chibi proportions, dark hood with gold trim, white hair, dark face mask, red scarf, long tattered dark cloak with gold embroidery and red lining, dark armour, dark boots, the same painterly look, colours, line weight and level of detail. Same body size as in image 1.

VERY IMPORTANT: draw NO sword, NO blade, NO hilt and NO weapon at all. The sword hand is an empty clenched fist, as if it were gripping a sword hilt. No slash trails, no glow, no effects.

Layout: 8 frames in a grid of 2 rows x 4 columns, read left to right, top row first. One character per cell, evenly spaced, not overlapping, each one centred in its cell, the same size in all 8 frames. Strict side view facing RIGHT in all frames, like image 1.

1. WIND-UP: low forward-leaning stance, knees bent, the sword fist pulled up and back behind the rear shoulder, the other hand reaching forward for balance.
2. DASH: lunging forward fast, body leaning far forward, legs in a long running stride, the sword fist still held back behind the shoulder, cloak and scarf streaming back.
3. SWING: mid-swing, the sword arm sweeping forward and down from above the shoulder, the fist in front of the chest at shoulder height, torso twisting forward.
4. STRIKE: deep forward lunge, front knee bent, the sword arm fully extended straight forward at chest height, the other arm back.
5. RECOVER: standing up from the lunge, the sword fist coming back to the chest, a ready stance like the guard pose in image 1.
6. OVERHEAD: standing, the sword fist raised high above the head, ready to chop down.
7. BACKSTEP: hopping backward (to the LEFT), both feet off the ground, body leaning back, the sword fist held forward in front of the chest, cloak flowing forward.
8. LANDING: landing from the backstep in a low crouch, knees bent, the sword fist forward at waist height.

Landscape 1536x1024 canvas. Genuinely transparent background (real alpha PNG), no ground line, no shadow, no text, no labels, no frame numbers, no borders.
```

第二張（格 9～16）：

```
$imagegen Image 1 is the pose sheet of the boss in my 2D side-scrolling game (15 poses on a 4x4 grid). In these poses the boss holds NO sword: the game draws the sword as a separate sprite inside his clenched sword hand. Draw 8 NEW poses for this exact same character: a JUMP SLAM (he crouches, leaps high and chops straight down onto the ground below him).

Keep EXACTLY the same character design and art style as image 1: small chibi proportions, dark hood with gold trim, white hair, dark face mask, red scarf, long tattered dark cloak with gold embroidery and red lining, dark armour, dark boots, the same painterly look, colours, line weight and level of detail. Same body size as in image 1.

VERY IMPORTANT: draw NO sword, NO blade, NO hilt and NO weapon at all. The sword hand is an empty clenched fist, as if it were gripping a sword hilt. No slash trails, no glow, no dust, no effects.

Layout: 8 frames in a grid of 2 rows x 4 columns, read left to right, top row first. One character per cell, evenly spaced, not overlapping, the same size in all 8 frames. Draw every frame in place, centred in its cell: do not move the character up or down between cells. Strict side view facing RIGHT in all frames, like image 1.

1. CROUCH: deep crouch before the jump, knees deeply bent, the sword fist low at the rear hip.
2. TAKE-OFF: springing up, legs pushing off and stretching, the sword fist lifting in front of the chest.
3. RISING: in the air, knees tucked up, the sword fist raised above the head.
4. APEX: top of the jump, body upright, the sword fist held high behind the head as if holding a blade up and back, cloak and scarf floating upward.
5. CHOP: falling, body leaning forward, the sword arm swung straight down in front of the body, the fist at knee height.
6. IMPACT: landed in a deep crouch, the sword arm extended down in front, the fist just above the ground in front of the feet, as if the blade were stuck in the ground.
7. PULL OUT: rising from the crouch, the sword fist still low in front of the body.
8. READY: standing in the guard pose of image 1, the sword fist at the chest.

Landscape 1536x1024 canvas. Genuinely transparent background (real alpha PNG), no ground line, no shadow, no text, no labels, no frame numbers, no borders.
```

### 切圖、量握拳

```
& Assets\_Game\Boss\Tools~\build_duel_melee.ps1 -SheetA <第一張> -SheetB <第二張> -PosesPath Assets\_Game\Boss\Resources\DuelTrial\DuelPoses.png -OutSheet <先輸出到 scratchpad> -PreviewPath <預覽圖>
```

- **縮放**：每張用站姿（格 5、16）縮到跟 D 的 Guard 一樣高（168 像素）。12-03 是 0.585、0.625
- **水平**：頭（白頭髮）對齊 D 的 Guard 的頭。D 的姿勢也是頭固定，腿和斗篷往兩邊伸；12-03 一開始用後腳對齊，弓步的手會被裁掉、蹲姿把斗篷尖當成腳
- **垂直**：地上的格靴底對齊第 223 列；空中的格（7、11、12、13）頭對齊
- alpha 32 以下的淡霧會濾掉；某格要微調水平位置用 `-XShift "格:像素"`
- **換了姿勢要重量握拳，再挑角度**：
  1. 放大加格線讀座標
  2. 疊劍預覽（照 `DuelSwordRig.PlaceBlade` 的比例畫：劍 PPU 221、拔出石頭後寬 ×1.34、長 ×1.07、鏡像＝刀刃朝下）：
     `& Assets\_Game\Boss\Tools~\preview_duel_blade.ps1 -Spec "格:x:y:角度;格:x:y:角度" -Out <scratchpad>\blade.png`
     上挑斬那種刀刃朝上的加 `-EdgeUp`；第一格固定放 D 的 Guard 當對照
  3. 改 `DuelSwordRig.Grips` 和 `BossController.Melee.cs` 的角度

## 二階段轉場的特寫插畫 Cutin（2026-12-06，2 張，Codex 生）

**為什麼要新圖**：使用者給了參考影片（YouTube `MPXPSX93sFY` 的 2:21～3:10，《血源詛咒》Ludwig 的二階段轉場），要「優化目前的二階段轉場，可以重畫，重畫用 Codex」。參考影片裡有兩個特寫鏡頭：倒地時睜開眼睛、舉劍到臉前。只借這個鏡頭語言，人物、劍都是我們自己的 Boss。演出程式是 `DuelCinematic.cs`（A 寫的），兩張圖在轉場時蓋滿黑邊中間那一條，各約 1.6 秒。

**成品**：
- `Resources/DuelTrial/CutinAwaken.png`：倒地、紅眼剛睜開、月光從右邊照過來。Boss 趴平後放
- `Resources/DuelTrial/CutinOath.png`：舉劍敬禮，劍身發青綠色月光。劍舉到最高時放
- 都是 1536×1024、不透明（PNG color type 2）
- `.meta` 照 `MoonBladeAura.png.meta` 抄、換新 GUID：Default 貼圖、不壓縮、沒 mipmap、Clamp、不縮放成 2 的次方。程式用 `Resources.Load<Texture2D>` 讀、放在 RawImage 上
- **只會露出中間那一條**：16:9 的畫面扣掉上下黑邊（各 11%），只看得到圖的 y 185～839（剛出現）到 203～821（推近到最後）。左右幾乎全露。換圖時重要的東西（眼睛、護手、劍身）要放在中間三分之二的高度
- 換圖：同名 PNG 直接蓋掉（`.meta` 不動）。其他長寬比也可以，程式照圖的比例算裁切

### 怎麼生（Codex）

1. 參考圖 `C:\Users\NICK\Desktop\project\codex-art\ref_boss_and_sword.png`：左邊是 Boss 參考表（白底），右邊是放大的 `OathBlade.png`
2. 提示詞存成檔案（`_prompt_cutin_awaken.txt`、`_prompt_cutin_oath.txt`），Claude 在 PowerShell 跑：
   `& "$env:LOCALAPPDATA\Programs\OpenAI\Codex\bin\codex.exe" exec --skip-git-repo-check -C <codex-art> -i <參考圖> -o <回覆存檔> (Get-Content -Raw -Encoding UTF8 <提示詞檔>)`
3. 圖存在 `C:\Users\NICK\.codex\generated_images\<編號>\`，Claude 複製進 `Resources/DuelTrial/` 並改名
4. **額度**：這次加了「只畫一次」，兩張各畫一次，共用掉使用者帳號 2 張

倒地睜眼（`CutinAwaken.png`）：

```
$imagegen Image 1 shows the boss of my 2D side-scrolling game: on the left his sprite sheet, on the right his sword. Paint ONE cinematic close-up illustration of this same character, used as a full-screen cut-in during his phase-two awakening scene.
Character (keep exactly the same design as image 1): dark hood with gold trim, messy white hair, dark cloth mask over the nose and mouth, red eyes, red scarf, dark cloak with gold embroidery, dark leather gloves. Same colours and the same painterly digital-painting look as the sprites, but drawn large and detailed, with semi-realistic proportions for the face (not chibi).
Scene: he has collapsed and lies face down on a dark stone floor; his head is turned toward the viewer and we see it from very close, at floor level. The hood, the white hair strands and one eye fill the left half of the frame. That eye is just opening: the red iris catches a faint light and looks toward the right side of the frame. A cold teal-green moonlight comes in from the right edge of the frame (from his glowing sword, which is NOT visible in this shot): it rims the white hair, the edge of the hood and the scarf, and softly lights the stone floor. Everything else is deep, almost black shadow. A few tiny teal light motes drift in the air. Quiet, melancholic mood.
Composition: landscape 1536x1024. The top sixth and the bottom sixth will be cropped by black letterbox bars in the game, so keep every important element inside the middle two-thirds of the height. No text, no letters, no logo, no signature, no border, no frame, no UI. Opaque image (not transparent).

Generate the image only once; do not make a second attempt. Do not create or edit any files yourself; just report where the generated image was saved.
```

舉劍敬禮（`CutinOath.png`）：

```
$imagegen Image 1 shows the boss of my 2D side-scrolling game: on the left his sprite sheet, on the right his sword (a long, slightly curved single-edged sabre with a gold crossguard with two small curved quillons, a red-wrapped grip and a red ribbon tied to the pommel). Paint ONE cinematic close-up illustration of this same character, used as a full-screen cut-in at the climax of his phase-two awakening.
Character (keep exactly the same design as image 1): dark hood with gold trim, messy white hair, dark cloth mask over the nose and mouth, red eyes, red scarf, dark cloak with gold embroidery, dark leather gloves. Same colours and the same painterly digital-painting look as the sprites, but drawn large and detailed, with semi-realistic proportions for the face (not chibi).
Scene: a sword salute. He stands upright and holds the sabre vertically right in front of his face with one gloved fist: the gold crossguard is at the height of his chin, the blade rises straight up past his face and out of the top of the frame, and his eye looks forward past the blade with calm resolve. The whole blade is awakening with a cold teal-green moonlight: a translucent, softly swirling glow surrounds the steel, brightest along the edge, and small teal light motes rise along it. This moonlight is the main light of the shot: it lights one side of his face, the white hair, the mask and the gold crossguard. The background is deep, almost black darkness. Place the face and the hilt slightly left of centre and the glowing blade just right of the face; the blade may run off the top edge.
Composition: landscape 1536x1024. The top sixth and the bottom sixth will be cropped by black letterbox bars in the game, so keep every important element inside the middle two-thirds of the height. No text, no letters, no logo, no signature, no border, no frame, no UI. Opaque image (not transparent).

Generate the image only once; do not make a second attempt. Do not create or edit any files yourself; just report where the generated image was saved.
```

## 一階段脫身招式 Escape（2026-12-13，8 格，Codex 生）

**為什麼要新圖**：使用者 12-13：「如果是近戰，因為 boss 一階段只會後跳，所以很容易一直在邊界，看要不要加幾個帥氣的射擊動作讓他合理的離開邊界」「如果要畫圖用 codex」。一階段 Boss 被逼到牆邊時後跳跳不開（`CanBackstep`：背後貼牆就不跳），只能原地射擊。新招讓它翻過玩家頭頂、落在另一邊，程式是 `BossController.Escape.cs`（A 寫的）。Main 的左右牆看不見（`Left Boundary`／`Right Boundary` 的 SpriteRenderer 關著），所以不做「蹬牆」，兩招都是往玩家那邊飛過去。

**成品**：
- 圖：`Sprites/Boss_Escape_01.png`～`_08.png`
  - 360×360，比刀砍的 320×200 大：翻身、炸飛時手腳伸得很開
  - 中心點在圖的正中間、腳底在中心下方 80 像素，跟其他 Boss 圖一樣（`feetOffset` 0.8）；PPU 100、Point
  - `.meta` 照 `Boss_JumpSlam_01.png.meta` 抄、換新 GUID（C 的 `BossSpriteImporter` 匯入時也會套一樣的設定）
- 動畫：`Animations/Boss_Escape.anim`（照 `Boss_JumpSlam.anim` 做，24 fps、一格一個姿勢），`Boss.controller` 加了 `Escape` 狀態。程式用 `HoldFrame("Escape", 格)` 換格，不會自己播
- 原圖：`Reference~/Escape_Sheet_Codex.png`

| 格 | 姿勢 | 用在 |
|---|---|---|
| 1 | 深蹲 | 翻身倒射：起跳前蹲（身體微微發紅） |
| 2 | 往前上方蹬地 | 翻身倒射：起跳 |
| 3 | 頭下腳上、手掌朝下 | 翻身倒射：最高點（黃光、子彈從手掌出來） |
| 4 | 空中抱膝 | 兩招：翻滾、往下掉 |
| 5 | 三點著地 | 兩招：落地 |
| 6 | 手掌壓地（正面） | 炸地騰躍：蓄力（紅框、紅光） |
| 7 | 直直往上飛（正面） | 炸地騰躍：被炸飛 |
| 8 | 往前滑翔 | 炸地騰躍：最高點附近 |

- 12-14 起炸地騰躍改成「裂地騰躍＋投技」（12-14 下午起一階段也是，不再爆炸），格 6～8 照樣用在壓地、被炸飛、滑翔。抓到人之後換成下面「二階段投技 DuelThrow」的 8 格

- 格 6、7 Codex 畫成正面（提示詞寫側面），看起來還可以就沒重畫
- 手掌位置（程式欄位，可以在 `Boss.prefab` 的 Inspector 改）：
  - 格 3：圖內 (170, 280) → `vaultPalmOffset` (-0.10, -1.00)
  - 格 6：圖內 (180, 252) → `blastPalmOffset` (0, -0.72)
  - 換算：((x − 180) ÷ 100, (180 − y) ÷ 100)，x 往面向那邊
- 換圖：同名 PNG 直接蓋掉（`.meta` 不動）；手掌的位置變了要重量、改上面兩個欄位

### 怎麼生（Codex）

1. 參考圖 `C:\Users\NICK\Desktop\project\codex-art\ref_boss_sheet_white.png`：`Reference~/Boss_ReferenceSheet_WhiteBG.png` 的複本（一階段的原圖表，白底）
2. 提示詞存成檔案（`codex-art\_prompt_escape.txt`），Claude 在 PowerShell 跑：
   `& "$env:LOCALAPPDATA\Programs\OpenAI\Codex\bin\codex.exe" exec --skip-git-repo-check -C <codex-art> -i <參考圖> -o <回覆存檔> (Get-Content -Raw -Encoding UTF8 <提示詞檔>)`
3. 圖存在 `C:\Users\NICK\.codex\generated_images\<編號>\`（12-13：1536×1024、真的透明）
4. **額度**：有加「只畫一次」，這次只畫了一次，用掉使用者帳號 1 張

```
$imagegen Image 1 is the sprite sheet of the boss in my 2D side-scrolling game (rows: Idle, Shoot, Slash, Stagger, Death). He is a hooded spell-caster who shoots magic bolts from his OPEN PALM (see the Shoot row). Draw 8 NEW poses for this exact same character: acrobatic escape moves he uses to jump over the player when he is cornered at the edge of the arena.

Keep EXACTLY the same character design and art style as image 1: small chibi proportions, dark hood with gold trim, white hair, dark face mask, red scarf, long tattered dark cloak with gold embroidery and red lining, dark armour, dark boots, the same painterly look, colours, line weight and level of detail. Same body size as in image 1.

VERY IMPORTANT: draw NO weapon (no sword, no blade), NO magic effects, NO glow, NO energy balls, NO dust and NO motion lines. Both hands are empty; the casting hand is an OPEN PALM with the fingers spread. The game adds all the effects separately.

Layout: 8 frames in a grid of 2 rows x 4 columns, read left to right, top row first. One character per cell, evenly spaced, not overlapping, each one centred in its cell, the same size in all 8 frames. Side view facing RIGHT in all frames, like image 1.

1. CROUCH: a deep crouch just before jumping: knees deeply bent, body coiled low and leaning forward, both open hands low beside the knees, head tilted up, looking forward and up.
2. LEAP: springing up off the ground at a steep angle (up and to the right): body stretched in a long diagonal line, the front knee drawn up high, the rear leg straight with the boot just leaving the ground, both arms swept back, cloak and scarf streaming down behind.
3. UPSIDE-DOWN SHOT: high in the air in the middle of a forward somersault, completely UPSIDE DOWN: the head at the bottom of the cell and the boots at the top. One arm is stretched straight DOWN past the head toward the ground with the OPEN PALM facing the ground, as if firing a spell at an enemy directly below; the other arm is held out to the side for balance. The cloak and scarf hang down toward the ground.
4. TUCK: a tight tucked ball in mid-air during the somersault: knees pulled to the chest, arms wrapped around the shins, the hood tucked in, the cloak wrapped around the whole body.
5. LANDING: a low three-point landing: deep crouch with one knee bent sharply, the other leg extended back, one open hand pressed flat on the ground in front of the boots, the other arm stretched back and up, the cloak flaring out behind.
6. GROUND BLAST: crouched low with the legs wide apart, leaning forward, one arm thrust straight DOWN in front of the body with the OPEN PALM slammed toward the ground just in front of the boots (casting an explosion into the ground), the other arm pulled back behind; the cloak and scarf blown upward.
7. LAUNCH: blasted straight up into the air like a rocket: body straight and vertical, legs together with the boots pointing at the ground, both arms held straight down along the sides, the cloak and scarf whipping downward below the boots.
8. GLIDE: flying forward high through the air: body almost horizontal and leaning forward (head to the right), one knee bent, both arms swept back, the cloak spread wide behind like wings.

Landscape 1536x1024 canvas. Genuinely transparent background (real alpha PNG), no ground line, no shadow, no text, no labels, no frame numbers, no borders.

Generate the image only once; do not make a second attempt. Do not create or edit any files yourself; just report where the generated image was saved.
```

### 切圖

```
& Assets\_Game\Boss\Tools~\build_escape.ps1 -SheetPath <原圖> -IdlePath Assets\_Game\Boss\Sprites\Boss_Idle_01.png -OutDir <先輸出到 scratchpad> -PreviewPath <預覽圖> -Scale 0.44
```

- 人物用 alpha ≥ 32 的相連區塊找，不照格子切：格 8 的斗篷伸進格 7 的格子裡。小塊（12-13 是格 3 的一截圍巾）併到最近的人
- **縮放**：12-13 是 0.44（格 7 身高 404 像素、待機 170）。Codex 畫的頭髮大小差很多，用頭算不準，改用身高。每格都沒有被畫布裁到
- **對齊**（圖的中心＝Boss 的中心）：
  - 地上的格（1、5、6）：最低的實心列對齊待機的腳底列；腳和撐地的手的中間對齊待機的
  - 起跳的格（2、7）：最低的實心列對齊腳底列；身體重心的 x 對齊待機的
  - 空中的格（3、4、8）：身體重心對齊待機的重心
- 某格要微調水平位置用 `-XShift "格:像素"`；要把原圖上的點換成圖內座標和 Unity 位置用 `-SourcePoints "格,x,y"`
- 預覽圖：待機＋8 格、腳底線、每格後面疊一個淡淡的待機，看大小和腳的位置
- 8 張確認沒問題，再複製到 `Sprites/` 蓋掉同名檔
- **12-14 起二階段也用這 8 張**（Boss 拿著劍）：劍疊在握劍的手上、畫在身體後面，位置和角度在 `DuelSwordRig.Escape.cs` 的 `escapeGrip`（圖內像素）、`escapeAngle`。換了這 8 張圖要一起重量

## 二階段投技 DuelThrow（2026-12-14，8 格，Codex 生）

**為什麼要新圖**：使用者 12-14：「二階段也要有這些動作，甚至變更快更有威脅，炸地翻騰變成全部地板的，然後炸地的特效可以變成配合 C 做的空間裂隙，如果掉進了空間裂隙，會中 boss 的投技。投技大概像是玩家掉進去空間裂隙後，上面突然開一個空間裂隙，玩家掉下來，並剛好被空中的 boss 給遇到且使用投技」。（空間裂隙其實是 D 做的：`DuelSpaceRift.cs`、`Resources/DuelTrial/SpaceRift.shader`。）D 的姿勢圖 `DuelPoses.png` 沒有抓人、甩人的動作，所以請 Codex 畫 8 格。程式是 `BossController.Escape.cs` 的 `RiftThrowRoutine` 和 `DuelSwordRig.Escape.cs`（A 寫的）。

**成品**：
- `Resources/DuelTrial/DuelThrowPoses.png`：1536×512＝4 欄 × 2 排，每格 384×256（跟 `DuelMeleePoses.png` 一樣）
  - 靴底中心在格內 (192, 223)（從下面數 33 像素）、PPU 100
  - 圖上沒畫劍：劍由 `DuelSwordRig.ShowThrow` 疊在握劍的拳頭上。抓人的手另外切一小塊（22×20）畫在玩家前面，看起來是抓著玩家的腳
  - `.meta` 照 `DuelMeleePoses.png.meta` 抄、換新 GUID
  - 程式用 `Resources.Load<Texture2D>("DuelTrial/DuelThrowPoses")` 讀、執行時切（`DuelSwordRig.LoadThrow`）。讀不到時 Console 有警告，掉進裂隙改成直接扣血、不抓人
- 原圖：`Reference~/DuelThrow_Sheet_Codex.png`

| 格 | 姿勢 | 用在 |
|---|---|---|
| 1 | 劈開天空（握劍的拳頭舉過頭） | 在玩家頭上劈開裂隙 |
| 2 | 伸手（抓人的手往上張開） | 等玩家從裂隙掉下來 |
| 3 | 抓住（手在頭上握緊） | 抓住玩家的腳 |
| 4 | 往前甩 | 甩一圈 |
| 5 | 倒立翻身 | 甩一圈（翻過去） |
| 6 | 單膝跪地砸下 | 把玩家砸在地上（扣血） |
| 7 | 起身丟出去 | 把玩家丟出去 |
| 8 | 站好 | 等玩家自己爬起來（12-14 下午加）、收招 |

- **12-14 下午起一階段也用這 8 張**（使用者：「一階段也要是投技，只是裂隙的範圍變小」）：劍還插在地上，手上沒有劍、沒有拖尾（第 1 格是空手往上劈）。做完或被打斷時換回 Boss 本體的圖（`DuelSwordRig.EndThrowUnarmed`）。圖畫的是同一個角色，不用另外畫

每格量好的位置（`DuelSwordRig.Escape.cs`；單位，從靴底中心算、面向右，x 往面向那邊）：

| 格 | 握劍的拳頭 `throwGrips` | 抓人的手 `throwHolds` | 劍的角度 `throwAngles` |
|---|---|---|---|
| 1 | (0.10, 1.83) | (-0.14, 0.62) | 180 |
| 2 | (-0.22, 0.61) | (0.16, 1.78) | 340 |
| 3 | (-0.19, 0.60) | (0.12, 1.66) | 340 |
| 4 | (-0.37, 0.71) | (0.85, 0.69) | 260 |
| 5 | (-0.86, 0.93) | (-0.17, -0.16) | 210 |
| 6 | (-0.65, 0.76) | (0.38, 0.06) | 225 |
| 7 | (-0.24, 0.69) | (0.66, 1.37) | 60 |
| 8 | (-0.22, 0.98) | (0.28, 0.64) | 75 |

- 角度：0＝刀尖朝下、90＝朝前、180＝朝上、超過 180＝往後。格 1 劈開天空時程式讓劍從 100 掃到 190
- 換算：格內像素 (x, y)（左上原點）→ ((x − 192) ÷ 100, (223 − y) ÷ 100)
- 換圖：同名 PNG 直接蓋掉（`.meta` 不動）；拳頭、抓人的手的位置變了要重量、改上面的表

### 怎麼生（Codex）

1. 參考圖 `C:\Users\NICK\Desktop\project\codex-art\ref_duel_poses_white.png`：D 的 `DuelPoses.png`（二階段的姿勢，4×4 格、15 個姿勢）墊白底
2. 提示詞存成檔案（`codex-art\_prompt_throw.txt`），Claude 在 PowerShell 跑：
   `& "$env:LOCALAPPDATA\Programs\OpenAI\Codex\bin\codex.exe" exec --skip-git-repo-check -C <codex-art> -i <參考圖> -o <回覆存檔> (Get-Content -Raw -Encoding UTF8 <提示詞檔>)`
3. 圖存在 `C:\Users\NICK\.codex\generated_images\<編號>\`（12-14：1536×1024、真的透明）
4. **額度**：有加「只畫一次」，只畫了一次，用掉使用者帳號 1 張

```
$imagegen Image 1 is the pose sheet of the boss in my 2D side-scrolling game (15 poses on a 4x4 grid). In these poses the boss holds NO sword: the game draws the sword as a separate sprite inside his clenched sword hand. Draw 8 NEW poses for this exact same character: an aerial GRAB-AND-SLAM throw. The enemy he grabs is NOT drawn: the game draws the enemy separately, held by the ankle in his grabbing hand.

Keep EXACTLY the same character design and art style as image 1: small chibi proportions, dark hood with gold trim, white hair, dark face mask, red scarf, long tattered dark cloak with gold embroidery and red lining, dark armour, dark boots, the same painterly look, colours, line weight and level of detail. Same body size as in image 1.

VERY IMPORTANT: draw NO sword, NO blade, NO hilt, NO weapon and NO second character. One hand is the SWORD HAND: an empty clenched fist, as if gripping a sword hilt. The other hand is the GRABBING HAND. No slash trails, no glow, no dust, no effects.

Layout: 8 frames in a grid of 2 rows x 4 columns, read left to right, top row first. One character per cell, evenly spaced, not overlapping, the same size in all 8 frames. Draw every frame centred in its cell. Strict side view facing RIGHT in all frames, like image 1.

1. SKY CUT: high in the air, body stretched upward, the sword fist swung straight up above the head (as if slashing the air above him open), the grabbing hand low beside the hip, cloak and scarf hanging down.
2. REACH: in the air, upright, looking straight up, the grabbing hand stretched straight up above the head with the fingers spread open (ready to catch someone falling onto him), the sword fist low at his side.
3. CATCH: in the air, the grabbing hand clenched tight high above the head (he has just caught an enemy by the ankle), elbow slightly bent, back arched, knees bent, cloak flaring.
4. WHIRL: in the air, the body leaning far forward into a forward spin, the grabbing fist swung straight forward at shoulder height (arm fully extended to the right), the sword fist pulled back behind him, legs swinging up behind.
5. FLIP: in the air, completely UPSIDE DOWN in the middle of a forward somersault (head at the bottom of the cell, boots at the top), the grabbing fist stretched straight down below the head toward the ground, the sword fist held out to the side.
6. SLAM: crashed down onto one knee in a deep crouch, the grabbing arm fully extended forward and down with the fist pressed onto the ground far in front of the knee (slamming the caught enemy flat onto the floor), the sword fist pulled back and up behind, cloak flaring up from the impact.
7. TOSS: rising from the kneel and twisting, the grabbing arm flung forward and up with the hand opening (throwing the enemy away), the sword fist at the hip.
8. RISE: standing up straight in a calm ready stance, the empty grabbing hand lowered beside the body, the sword fist at the chest like the guard pose in image 1.

Landscape 1536x1024 canvas. Genuinely transparent background (real alpha PNG), no ground line, no shadow, no text, no labels, no frame numbers, no borders.

Generate the image only once; do not make a second attempt. Do not create or edit any files yourself; just report where the generated image was saved.
```

### 切圖

腳本沒有 BOM，PowerShell 5.1 要這樣跑（直接 `& 路徑` 中文註解會壞）：

```
$sb = [ScriptBlock]::Create((Get-Content -Raw -Encoding UTF8 Assets\_Game\Boss\Tools~\build_duel_throw.ps1))
& $sb -SheetPath <原圖> -PosesPath Assets\_Game\Boss\Resources\DuelTrial\DuelPoses.png -OutSheet <先輸出到 scratchpad> -PreviewPath <預覽圖> -YShift "5:-20"
```

- **縮放**（`-Scale`，0＝自動）：第 8 格（站好）的身高縮到跟 D 的 Guard 一樣（168 像素）。12-14 自動算出 0.549
- **對齊**：
  - 地上的格（6、7、8）：最低的靴底列對齊第 223 列；白頭髮對齊 Guard 的頭
  - 空中的格（`-AirFrames`，預設 1～5）：身體重心對齊 Guard 的重心（倒立的格 5 頭在下面，用頭對齊會被裁掉）
- 某格要微調：`-XShift "格:像素"`（往右）、`-YShift "格:像素"`（往下，負數往上）。12-14 格 5（倒立）最下面那截被格子下緣裁到，用 `-YShift "5:-20"` 往上推
- 量拳頭、抓人的手：`-Marks "格:x:y;格:x:y"` 在預覽圖上畫十字（格內像素），讀座標後照上面的換算填進 `DuelSwordRig.Escape.cs`
- 確認沒問題，再複製到 `Resources/DuelTrial/DuelThrowPoses.png` 蓋掉
