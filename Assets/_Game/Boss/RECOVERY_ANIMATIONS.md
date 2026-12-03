# 交接：Boss 攻擊的收尾動作（射擊重生 8 格＋刀砍收尾 4 格）

> **2026-12-02 更新：射擊已接入正式場景，採用 10 格版。** 下方的射擊 8 格是舊方案，不必再生圖或照舊表改程式。第 4 格瞄準，第 5 格配合子彈射出的瞬間呈現後座，第 6 格回彈。還有下一發就回到第 4 格，最後一發才接第 7～10 格收手。刀砍與跳砍不在這次更新範圍。

> **2026-12-03 A 確認：這份交接的工作全部完成，不用再找人做。** D 在 12-02 晚上（`2420b38`）也做了刀砍收尾：補了 `Boss_Slash_07c～07f`（站起 → 收刀 → 待機），像受擊的 `Boss_Slash_08` 不再使用；刀砍、跳砍、射擊都改成每秒 24 格（中間補 `_NNb` 圖）。下面的內容留作紀錄。

寫給：接手這份工作的隊友。A 整理（2026-12-01）。有問題在群組問 A。
最後一節「附錄：技術細節」是給你的 Claude（或會寫程式的人）看的，前面照著做就好。

## 一句話說明

Boss 射擊、刀砍打完之後，現在會**停在某一格不動，再一下子跳回待機**。要用 ChatGPT 生新圖，讓 Boss 打完會「放下手／收刀，站回待機」。

## 你要做的事

| 步驟 | 內容 | |
|---|---|---|
| 1 | 用 GitHub Desktop 下載最新版 | 必做 |
| 2 | 用 ChatGPT 生 2 張圖：射擊 8 格、刀砍收尾 4 格 | 必做（主要工作） |
| 3 | 把圖放進專案、上傳，在群組跟 A 說 | 必做 |
| 4 | 自己把圖接進 Unity、改程式（請你的 Claude 照附錄做） | 可選，**先在群組跟 A 講好** |

期限：請跟 A 確認（全隊 12-11 交件，越早越好，接進遊戲後還要調）。

## 背景：現在哪裡怪

| 招式 | 現在打完的樣子 | 這次要做的 |
|---|---|---|
| 扇形彈、連射、彈幕、狙擊（都用射擊動畫） | 停在射擊最後一格：手伸著，手前面**畫著**一顆紅球。紅球是畫在圖上的，所以會**定在空中不動** 0.8～2.6 秒，然後 Boss 突然跳回待機 | **重生射擊 8 格**：不畫紅球，最後把手放下 |
| 突進斬、近身快斬（都用刀砍動畫） | 停在「弓步、刀伸在前面」那格 0.5～0.75 秒，然後突然跳回待機 | **新生刀砍收尾 4 格**：收刀、站起來 |
| 跳砍 | 已經有收尾（刀插進地面 → 起身拔刀 → 待機） | 不用改 |

## 已經決定的事（不用再討論）

- 射擊**不畫紅球、紅光、火花**：子彈是程式生的（射出時手邊會自己冒一小團火花），圖上的紅球是多餘的，還會定在空中
- 射擊是**空手**（跟 C 原本的設計一樣），不拿槍
- 射擊 8 格，**收尾直接畫在裡面**（最後 4 格就是放下手、站回待機）
- 刀砍收尾 4 格：收刀、站起來
- 跳砍、後跳不用改
- Boss 出招的節奏不改（每招多長、子彈什麼時候射出都一樣）

## 步驟 1：下載最新版

1. 打開 GitHub Desktop，按上方的 **Fetch origin**
2. 如果按鈕變成 **Pull origin**，再按一次
3. 確認有這兩個檔案（用檔案總管看：GitHub Desktop 上方選單 **Repository → Show in Explorer**，再進 `Assets` → `_Game` → `Boss`）：
   - `RECOVERY_ANIMATIONS.md`（就是這份文件）
   - `Reference~\Boss_ReferenceSheet_WhiteBG.png`（生圖用的參考圖：C 的原始動作表，白底）

`Reference~` 這種名字結尾有 `~` 的資料夾，**Unity 的 Project 視窗看不到**（Unity 故意不讀它），一定要用檔案總管開。

## 步驟 2：用 ChatGPT 生圖

1. ChatGPT 開一個**新對話**
2. 上傳參考圖 `Boss_ReferenceSheet_WhiteBG.png`
3. 貼上下面「射擊的提示詞」→ 生出來後照「生完先檢查」看一遍 → 不滿意就照「不滿意時」的表格回 → 滿意就下載
4. **在同一個對話裡**貼上「刀砍收尾的提示詞」→ 一樣檢查 → 下載

同一個對話生，兩張的畫風比較一致。

### 射擊 8 格：每一格畫什麼

| 格 | 姿勢 | 遊戲裡什麼時候出現 |
|---|---|---|
| 1 | 準備：跟待機差不多，身體轉向前，手還在身側 | 出招一開始 |
| 2 | 手抬到胸前 | 舉手 |
| 3 | 手伸直、掌心朝前瞄準，腳站穩 | 瞄準；連射、彈幕兩發之間也回到這格 |
| 4 | 後座：手往上彈、肩膀往後，斗篷、圍巾往後甩 | 每一發子彈射出的那一刻 |
| 5 | 手還伸著、肩膀放鬆 | 最後一發射完，停一下 |
| 6 | 手收回胸前 | 收尾 |
| 7 | 手放下到身側 | 收尾 |
| 8 | 站回待機（跟待機第 1 格一樣的姿勢） | 收尾最後，接回待機 |

### 刀砍收尾 4 格：每一格畫什麼

接在刀砍動畫第 7 格（弓步、刀伸在前面）後面：

| 格 | 姿勢 |
|---|---|
| 1 | 還是弓步、刀伸在前面，刀開始往下放（沒有紅色刀光） |
| 2 | 從弓步站起來，刀往下甩到身側 |
| 3 | 快站直了，刀收進腰間的斗篷底下 |
| 4 | 站回待機，看不到刀（跟待機第 1 格一樣的姿勢） |

### 射擊的提示詞

```
Image 1 is the sprite sheet of the boss in my 2D side-scrolling game (rows: Idle, Shoot, Slash, Stagger, Death). Redraw the "Shoot" animation for this exact same character as 8 NEW frames.

Keep EXACTLY the same character design and art style as image 1: small chibi proportions, dark hood with gold trim, white hair, dark face mask, red scarf, tattered dark cloak with gold edging, dark armour and boots, the same painterly pixel-art look, colours and level of detail. Empty hands: no gun, and the sword stays hidden under the cloak like in the Idle row.

IMPORTANT: unlike the Shoot row in image 1, draw NO energy ball, NO glow, NO projectile, NO sparks and NO magic effect in any frame. The game adds the glowing bullets itself; the sprite only shows the body pose.

Layout: 8 frames in a grid of 2 rows x 4 columns, read left to right, top row first (frames 1-4 on the top row, frames 5-8 on the bottom row). One character per cell, evenly spaced, not overlapping. The character stands on the ground in every frame: the same size and the feet on the same baseline in all 8 cells.

1. READY: almost the same as Idle frame 1, the body turning slightly forward, the shooting arm still down at the side.
2. RAISE: the shooting arm rising, the hand coming up to chest height, elbow bent.
3. AIM: the arm stretched straight forward at chest height, palm open toward the target, feet planted apart.
4. FIRE: the same arm kicked up and back by the recoil, shoulders pushed back, cloak and scarf flicking backward.
5. HOLD: the arm still stretched forward, shoulders relaxing.
6. RETURN: the arm bending, the hand pulled back toward the chest.
7. LOWER: the arm lowered to the side, feet still apart.
8. IDLE: back in the idle stance, the same pose as Idle frame 1.

Strict side view facing RIGHT in all 8 frames, like image 1. Landscape 1536x1024 canvas. Genuinely transparent background (real alpha PNG), no ground line, no shadow, no text, no labels, no frame numbers, no frame borders.
```

### 刀砍收尾的提示詞

```
Now draw a NEW short 4-frame "Slash Recovery" animation for the same boss from image 1: right after a sword slash, the boss puts the sword away and returns to its idle stance.

Keep EXACTLY the same character design and art style as image 1 (same as the Shoot frames you just drew), with the same thin curved sword as in the Slash row.

Layout: 4 frames in ONE row, read left to right, across the middle of the canvas. One character per cell, evenly spaced, not overlapping. The character stands on the ground in every frame: the same size and the feet on the same baseline in all 4 cells.

The animation continues from Slash frame 7 (the Slash row, 7th frame):
1. The same low lunge as Slash frame 7, holding the sword forward, the blade starting to lower. No red trail.
2. Rising out of the lunge, flicking the sword down and back beside the body, the cloak settling.
3. Almost upright, sliding the sword away under the cloak at the hip.
4. Back in the idle stance with the sword completely hidden under the cloak, the same pose as Idle frame 1.

Strict side view facing RIGHT in all 4 frames, like image 1. Landscape 1536x1024 canvas. Genuinely transparent background (real alpha PNG), no ground line, no shadow, no text, no labels, no frame numbers, no frame borders.
```

如果刀砍收尾是**開新對話**生的：先重新上傳參考圖，再把提示詞第一段換成 `Image 1 is the sprite sheet of the boss in my 2D side-scrolling game (rows: Idle, Shoot, Slash, Stagger, Death). Draw a NEW short 4-frame "Slash Recovery" animation for this exact same character: right after a sword slash, the boss puts the sword away and returns to its idle stance.`

### 生完先檢查

- [ ] 射擊是 8 格（2 排 × 4 格），刀砍收尾是 4 格（1 排），一格一個人、沒有疊在一起
- [ ] 射擊**每一格都沒有**紅球、紅光、火花，手上也沒有槍或刀
- [ ] 刀砍收尾沒有紅色刀光；第 3、4 格看不到刀
- [ ] 每一格都面向右邊、大小一樣、腳站在同一條線上
- [ ] 跟參考圖是同一個人（兜帽、白頭髮、紅圍巾、破破的斗篷）
- [ ] 背景**不是畫出來的灰白格子**（白底可以，之後可以去背）

射擊第 8 格、刀砍收尾第 4 格（站回待機）畫得不太像待機也沒關係，接進遊戲時可以不用那一格。

### 不滿意時（在同一個對話裡回 ChatGPT）

| 問題 | 回 ChatGPT |
|---|---|
| 某一格不對（例：射擊第 4 格） | `Redo only frame 4 of the Shoot frames. Keep the other frames exactly the same.` |
| 射擊又畫了紅球、紅光、火花 | `Remove every energy ball, glow, spark and projectile. The sprite only shows the body pose.` |
| 射擊手裡多了槍或刀 | `Empty hands in every frame. The sword stays hidden under the cloak.` |
| 刀砍收尾又畫了紅色刀光 | `No red trail in any frame: the slash is already over.` |
| 刀砍收尾第 3、4 格還看得到刀 | `In frames 3 and 4 the sword is completely hidden under the cloak, like in the Idle row.` |
| 角色有高有低、大小不一 | `All characters are the same size and stand on the same baseline, feet at the same height in every cell.` |
| 射擊 8 格一起生，品質太差 | 分兩次：先說 `Draw only frames 1-4, in one row.`，滿意後再說 `Now draw frames 5-8 in one row, same character size as the previous image.`（這樣會變成 2 張圖，都交出來） |
| 背景畫成灰白格子 | `Make the background genuinely transparent (real alpha channel). Do not paint a checkerboard.` |
| 角色跟原本的不像 | 開新對話重來，比在同一個對話裡一直改有效 |

## 步驟 3：把圖交出去

1. 把下載的圖改成英文檔名：`Boss_Shoot_New.png`、`Boss_SlashRecover_New.png`（射擊分兩次生的話：`Boss_Shoot_New_1.png`、`Boss_Shoot_New_2.png`）
2. 用檔案總管複製到 `Assets\_Game\Boss\Reference~\`（跟參考圖同一個資料夾）
3. GitHub Desktop：
   1. 左邊的修改清單**只勾**你剛放進去的圖
   2. 左下角 Summary 填：`Boss 收尾動作原圖（射擊 8 格、刀砍收尾 4 格）`
   3. 按 **Commit to main**
   4. 按上方 **Fetch origin**，變成 **Pull origin** 就再按一次
   5. 按 **Push origin**
4. 在群組跟 A 說「圖放上去了」

為什麼不用聊天軟體直接傳：圖片可能被壓縮，透明背景會不見。放在 `Reference~` 裡 Unity 不會讀，不會影響遊戲。

## 步驟 4（可選）：自己接進 Unity、改程式

- **先在群組跟 A 講好**：A 也在改 Boss 的程式，兩個人同時改 `BossController.cs`，上傳時會衝突
- 請你的 Claude 讀這份文件的「附錄」照做
- 做完照附錄的「測試」試一遍，再照「上傳要勾的檔案」上傳

## 做完的樣子

- **射擊**：手上沒有紅球；子彈從手上射出；每射一發，手會往上彈一下；射完把手放下、站回待機，不會定格、也不會突然跳
- **連射、彈幕**：每一發都有後座；最後一發之後才放下手
- **突進斬、近身快斬**：砍完刀伸在前面停一下，接著收刀站起來，不會突然跳回待機；沒被彈開時，不會出現縮成一團（受擊）的樣子
- **其他**：跳砍和其他招式跟現在一樣，Boss 出招的節奏不變

---

## 附錄：技術細節（給 Claude／會寫程式的人）

### 範圍

這份工作只改 `Assets/_Game/Boss/` 裡下面列到的檔案。Boss 資料夾是 C 的，12-01 起由 A 代改（C 同意）；改程式前先在群組跟 A 講好。專案根目錄的 `CLAUDE.md` 有專案共通資訊和「踩過的坑」，裡面「使用者是 A 時只改 `Player/`」那條是 A 的規則，這份工作照這裡的範圍。

### 現在的程式（A 12-01 的版本）

- `BossAnimatorController.PlayState(state)`：射擊類（`Phase1Attack`、`Phase2Attack`、`UltimateAttack`、`BurstAttack`）從頭整段播 `Shoot`；`SnipeAttack` 先播 `Idle`，`SnipeRoutine` 在停住閃爍時才 `PlayClip("Shoot")`；刀砍類（`Phase2SlashAttack`、`QuickSlash`、`JumpSlam`）由 `BossController` 用 `HoldFrame` 換格
- `BossAnimatorController`：`PlayClip(name)`（從頭播、speed 1）、`HoldFrame(clip, frame)`（停在第幾格，1 起算，speed 0）、`PlayFrom(clip, frame)`。每秒 12 格。用 `"Boss_" + name` 找 clip 長度，Animator 的狀態名就是 `name`
- `Animations/Boss.controller`：狀態 `Idle`／`Shoot`／`Slash`／`Stagger`／`Death`／`JumpSlam`，**沒有任何轉換連線**，全部由程式 `Animator.Play`。clip 都是 12 fps、不循環（`Idle` 循環）
- 子彈：出招後 `shootWindup` 0.4 秒射出，`BossBullet.Spawn` 在 `firePoint` 生子彈（會自己冒一小團火花粒子）。`firePoint` = Boss 中心 + (面向 × `firePointOffset.x`, `firePointOffset.y`)，現在 (0.55, 0.3) 是**舊**射擊圖手的位置
- 刀砍收尾：`SlashRecovery(swingStart, fromFrame, recovery)` 停在刀砍第 7 格到收招結束（第 8 格彎腰縮成一團、像受擊，不用）。砍完會先檢查 `currentState`，被彈開（已經進硬直）就 `yield break`

### 圖的規格

- `Sprites/Boss_<動作>_NN.png`，**320×200 像素**、透明
- 腳底在畫布中心下方 80 像素（從上往下第 180 列）。對齊點是**後腳**（面向右時左邊那隻靴子）：每一段第 1 格的頭跟 `Boss_Idle_01.png` 的頭對齊，之後每格後腳位置不動
- 大小跟 `Boss_Idle_01.png` 一樣（比兜帽寬度、臉的大小）。跳砍那次 ChatGPT 1536×1024、2 排 × 4 格的圖縮 0.67 剛好，這次要重量
- 濾掉 alpha 31 以下的淡霧（跟 C 的原圖一樣）
- 放進 `Sprites/`、檔名 `Boss_` 開頭的 PNG，`Editor/BossSpriteImporter.cs` 會自動設成 Sprite、PPU 100、Point、不壓縮。它設的 pivot (0.5, 0.1) 實際沒生效（沒設 alignment = Custom），**pivot 是圖片中心**，所以對齊全靠畫布裡的位置
- 切圖可以拿 `Tools~/build_jumpslam.ps1`（PowerShell）改一份：它是給跳砍 2 排 × 4 格用的，第 3～6 格當空中的格（對齊頭）、畫布 320×360。這次**每一格都站在地上**（全部用後腳對齊）、畫布 320×200，刀砍收尾是 1 排 × 4 格。白底的圖可以用 `Assets/_Game/Player/Art/Wanderer/Tools~/remove_white_bg.ps1` 去背
- 疊圖檢查：射擊第 1、8 格跟 `Boss_Idle_01.png` 比；刀砍收尾第 1 格接 `Boss_Slash_07.png`、第 4 格跟 `Boss_Idle_01.png` 比。後腳不能跳，差太多就不用那一格

### 射擊（蓋掉舊圖）

- 存成 `Sprites/Boss_Shoot_01.png`～`_08.png`，**直接蓋掉**舊的（同檔名 → GUID 不變，`.meta`、`Animations/Boss_Shoot.anim`、`Boss.prefab` 的引用都不用動）。舊圖在 git 紀錄（commit `de4f4bb`），C 的原始動作表 `Sprites/Boss_OriginalSheet.png` 也還在
- 量新圖第 3、4 格手的位置，改 `firePointOffset`。**要寫進 `Boss.prefab`** 的 BossController 欄位（Prefab 現在沒存這欄；只改程式預設值的話，Unity 重新編譯時可能沿用記憶體裡的舊值，見 `CLAUDE.md`「踩過的坑」）
- 程式：`PlayState` 的射擊類不再整段播 `Shoot`，改由 `BossController` 用 `HoldFrame("Shoot", 格)` 照下表換格：

| 時機 | 格 | 多久 |
|---|---|---|
| 出招一開始 | 1 → 2 | 各 1/12 秒 |
| 瞄準 | 3 | 停到子彈射出（出招後 0.4 秒） |
| 每一發射出 | 4 | 1/12 秒；還有下一發就回第 3 格 |
| 最後一發之後 | 4 → 5 | 第 5 格停 0.15 秒 |
| 收尾 | 6 → 7 → 8 | 各 1/12 秒（第 8 格不像待機就跳過） |
| 收尾結束 | `PlayClip("Idle")` | 等到招式原本的結束時間 |

- 要改：`SpreadRoutine`（扇形彈，一階段 3 發／二階段 5 發）、`BurstRoutine`（連射）、`UltimateAttackRoutine`（彈幕）、`SnipeRoutine`（狙擊：紅線瞄準時站著，停住閃爍的 0.4 秒裡舉手 1→2→3，開槍第 4 格）。`Phase2TransitionRoutine` 接的 5 發扇形也是走 `SpreadRoutine`
- **不能改**：`firstIdleDelay`、`shootWindup`、`phase2TransitionTime`、各招的收招時間。D 的自動測試 `Assets/_Game/UI/Testing/CBossIntegrationTests.cs` 在開戰 1.3 秒檢查有 3 發子彈、進二階段 2.1 秒檢查有 5 發

### 刀砍收尾（新檔）

- `Sprites/Boss_SlashRecover_01.png`～`_04.png`。切回 Unity 會自動產生 `.meta`（沒開 Unity 的話照 `Boss_JumpSlam_01.png.meta` 手寫，換新的 GUID）
- `Animations/Boss_SlashRecover.anim`：4 格、12 fps、不循環（格式照 `Boss_JumpSlam.anim`）
- `Animations/Boss.controller` 加狀態 **`SlashRecover`**（名字要一模一樣，程式用名字播）：格式照 `JumpSlam` 狀態（`&1102005`），用新的 fileID，並加進 Base Layer 的 `m_ChildStates`。在 Unity 裡做也可以：Window → Animation → Animator 打開 `Boss.controller`，把 clip 拖進去，狀態改名成 `SlashRecover`，不要拉任何轉換線
- 程式：`SlashRecovery` 改成「第 7 格停到收招結束前 4/12 秒 → `PlayClip("SlashRecover")`（4 格各 1/12 秒）→ 收招結束 `TransitionToState(BossState.Idle)`」。第 4 格不像待機的話改成結束前 3/12 秒、只播前 3 格。收招總時間不變；被彈開的檢查保留
- 突進斬收招 0.8 秒、近身快斬 0.6 秒（`slashRecovery`、`quickSlashRecovery`），都不改

### 改 Unity 的設定檔（`.prefab`、`.controller`、`.anim`、`.meta`）

這些是文字檔（Unity YAML）。改的時候**只取代要改的那幾行**；不要用會整理行尾空白的編輯器整份存檔（`m_Name: ` 這種行尾的空白被刪掉，會多出一堆無關的修改，跟別人合併時容易衝突）。

### 不要做

- 不要讓 `BossController` 本體實作 `IParryable`：A 的箭碰到有 `IParryable` 的東西會當成子彈穿過去，箭就打不到 Boss（刀砍的彈刀是子物件 `BossSlashAttack` 處理的）
- 不要改 `Boss_OriginalSheet.png`、其他人的資料夾、`Core/`

### 測試

1. 開 `Assets/_Game/Scenes/Test/Test_A.unity`（A 的測試場景，可以開來試；離開時如果問要不要存，按 **Don't Save**）
2. 按 ▶ Play，用鍵盤：
   - **B**：叫出 Boss（一階段：扇形彈、狙擊、連射）
   - **2**：Boss 直接扣到剩一半血，進二階段（5 發扇形、彈幕、突進斬、近身快斬）
   - **I**：無敵開關（被打到不扣血，比較好觀察）
   - **Q**：收起弓（要試彈刀時才需要；手上拿弓不能彈刀）
3. 對照上面「做完的樣子」逐項看。也可以開 `Main` 從標題完整打一場

### 上傳要勾的檔案

- 射擊：`Sprites/Boss_Shoot_01～08.png`（`.meta` 應該沒變）、`Boss.prefab`、`BossController.cs`、`BossAnimatorController.cs`（有改的話）
- 刀砍收尾：`Sprites/Boss_SlashRecover_01～04.png` 和它們的 `.meta`、`Animations/Boss_SlashRecover.anim` 和 `.meta`、`Animations/Boss.controller`
- 不要勾：`.csproj`、`.sln`、`.slnx`、`Library/`
- 上傳前先 **Fetch origin**，有新東西先 **Pull**；Commit → Push 之後在群組說一聲
