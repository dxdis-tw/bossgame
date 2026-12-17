# 勝利舞姿勢圖（2026-12-15）

Boss 倒下後的勝利舞改成「照節拍擺 16 個誇張的姿勢」，姿勢之間各插一張過渡幀（共 24 張）。以前是 720 格的逐格動畫（`Resources/Cutscenes/WandererVictory`～`WandererVictory6.png`），現在只用一張圖集 `Resources/Cutscenes/VictoryPoses.png`，程式在 `UI/VictoryCutscene.cs`。

## 怎麼做的

1. **參考**：使用者給的影片 https://youtu.be/AQx_KMoCgJU 每 1 秒截一張（yt-dlp 下載＋ffmpeg `fps=1:round=up`），挑出 16 個姿勢。**截圖有版權，不放專案**，留在使用者電腦的「下載\勝利舞參考_AQx_KMoCgJU\」。
2. **木頭人姿勢圖**：照截圖量關節位置，寫成 `Tools/poses.ps1`（站姿身高＝100），`Tools/render_guide.ps1` 畫成 `PoseGuide_A.png`、`PoseGuide_B.png`（橘＝她的右手右腳、藍＝左手左腳）。
3. **過渡幀的木頭人**（同一天使用者要「多加點過渡幀」）：`Tools/inbetweens.ps1` 照舞步順序，把前後兩個姿勢的每根骨頭角度、長度各取一半（鏡像的姿勢先左右翻過來再算），算出 24 個中間姿勢；手臂折回去的 3 個（I08、I10、I22）在檔案最後手動調過。畫法：`render_guide.ps1 -ExtraScript Tools/inbetweens.ps1 -Keys I01,I02,…` → `PoseGuide_C.png`～`PoseGuide_E.png`。
4. **Codex 畫圖**（`codex exec`，`$imagegen`）：附 `Ref_Heroine.png`（舊勝利舞的主角兩格，放大、淺灰底）＋木頭人姿勢圖，提示詞在 `Prompt_SheetA.txt`～`Prompt_SheetE.txt`。提示詞**不寫作品、角色、舞蹈的名字**，也不附動畫截圖，只給我們自己的圖和木頭人。畫第二張以後多附 `Codex_SheetA.png`，讓人物大小、畫風一致。過渡幀用 `Tools/run_codex_sheet.ps1 -Sheet C`（三張可以同時跑）。**共用掉使用者帳號 5 張**（定格 2 張、過渡幀 3 張），原圖是 `Codex_SheetA.png`～`Codex_SheetE.png`（1536×1024、4×2 格）。
5. **整理**：
   - A、C、D、E 是真的透明，背景有一層很淡的霧（alpha < 32），切圖時濾掉。
   - B **不是真的透明**（整張 alpha 約 200 的白底）→ 先把 alpha 全設 255 當白底圖 → `Player/Art/Wanderer/Tools~/remove_white_bg.ps1 -MinHole 100000000`（**不要清被圍住的白洞，不然牙齒、眼白會被清掉**）→ `Tools/clean_specks.ps1`（從透明區往內清「亮而無色」的白底殘留，可以穿過半透明的邊）→ 切圖後 `Tools/clean_lower_holes.ps1 -MinLight 200`（只在身體下半部清腿和斗篷之間被圍住的白點）。
   - `Tools/find_figures.ps1`：用相連的不透明區塊找出每個人、各存一張（A1～E8）。
   - 亮度對齊 A（角色平均亮度約 81）：`Player/Art/Wanderer/Tools~/color_gain.ps1`，倍率 R/G/B：B 0.877/0.868/0.845、C 0.882/0.871/0.845、D 0.906/0.895/0.870、E 0.937/0.927/0.912（亮度用同資料夾的 `measure_color.ps1` 量）。
   - `Tools/build_pose_atlas.ps1 -Cols 8 -Scales 'C=0.96'`：排成 8×5 圖集（3328×2480），每格 416×496；腳底中心放在格子正中間、腳底（至少 8 個不透明像素的最低一行）離格子底部 8 px。C 那張畫大了約 4%，縮成 0.96 倍；其他不縮放。

## 圖集

第 0～15 格（最上面兩排）是定格姿勢：

| 格 | 姿勢 | 格 | 姿勢 |
|---|---|---|---|
| 0 | HandsOnHips 插腰 | 8 | Groove 握拳擺臀 |
| 1 | Point 指 | 9 | HandsOnHead 雙手放頭上 |
| 2 | Flamingo 單腳抬膝 | 10 | BowLegged 外八蹲、手肘抬高 |
| 3 | CrouchReach 往前彎腰 | 11 | ArmsSpread 張開雙臂（結尾） |
| 4 | Present 一手插腰一手攤開 | 12 | DanglingBow 彎腰、手垂在兩膝中間 |
| 5 | DoubleFlex 雙手秀肌肉 | 13 | WideSquat 大蹲 |
| 6 | KneeSquat 蹲、手放膝蓋 | 14 | Twist 彎腰扭身 |
| 7 | LeanBack 往後仰、手伸出去 | 15 | TaDa 雙手攤掌 |

第 16～39 格是過渡幀 I01～I24，照舞步順序排（I01、I02 是插腰 → 指，I03 是指 → 反方向指……I23、I24 是彎腰 → 張開雙臂）。過渡幀已經畫成正確的左右方向，程式不會鏡像它們。

站姿身高 456 px，程式用 `pixelsPerUnit = 456 / 主角站立圖的高度`，所以跟遊戲裡的主角一樣高。圖集匯入設定沿用舊勝利舞（Default 最大 4096，不會被縮小）。

## 舞步（`VictoryCutscene.BuildDance`）

配樂 `VictoryGroove.wav` 實際是 **140 BPM**（一拍 0.4286 秒、12 秒＝7 小節，鼓點是從音檔量的；`dance_music.py` 寫的 120 BPM 是加長前的舊版）。每一拍換一個姿勢：

- 第 0 小節（0～1.71 秒，鏡頭推近中）：插腰，每拍點一下
- 第 4 拍起（12-17 使用者拿掉蹲、彎腰類的姿勢之後）：指 → 反方向指 → 單腳小跳（停 2 拍）→ 攤手 → 反方向攤手 → 秀肌肉 → 手放頭上（停 3 拍）→ 後仰 → 反方向後仰 → 握拳擺臂左右擺 4 次 → 指 → 反方向指 → 反方向單腳小跳 → 攤掌（停到最後）
- 第 25.5 拍（10.93 秒，最後的大重音）：小跳張開雙臂，停到鏡頭拉回（12 秒結束）
- 每個定格姿勢前 0.25 拍（約 0.11 秒）先閃過一張過渡幀；第一個（插腰 → 指）大動作兩張，在 0.3、0.15 拍前（`TweenLead`、`TweenLeadFirst`、`TweenLeadSecond`）；手放頭上 → 後仰沒有過渡幀

`mirror`＝左右相反（`SpriteRenderer.flipX`，辮子會換到另一邊肩膀），`hop`＝換姿勢時小跳一下。定格姿勢落下時先壓扁再拉長一點，過渡幀不彈，數值在 `VictoryCutscene` 最上面的常數。

## 要改的時候

- **改舞步順序、時間**：改 `VictoryCutscene.BuildDance`（拍數 × 0.4286 秒＝時間）。換了相鄰的姿勢，那一張過渡幀也要重畫（`Tools/inbetweens.ps1` 的 `$DanceSteps` 一起改）。
- **重畫某個姿勢**：改 `Tools/poses.ps1` 的關節 → `render_guide.ps1` 重畫木頭人 → 改提示詞請 Codex 重畫（每張用掉使用者 1 張額度，提示詞最後要有「只畫一次」）→ 照上面「整理」的步驟重做圖集，蓋掉 `VictoryPoses.png`（`.meta` 不動）。
- 預覽影片（不用開 Unity）：`Tools/render_dance_preview.ps1 -Atlas <VictoryPoses.png> -FrameDir <暫存資料夾> -Fps 60` 照同樣的算法畫格子（舞步表是抄一份的，改了 `BuildDance` 要一起改），再用 ffmpeg 配上 `VictoryGroove.wav`：`ffmpeg -framerate 60 -i <暫存資料夾>\f%03d.png -i VictoryGroove.wav -c:v libx264 -pix_fmt yuv420p -c:a aac -shortest 預覽.mp4`（12-15 輸出到「下載\勝利舞參考_AQx_KMoCgJU\新勝利舞預覽_過渡幀.mp4」）。
- `Tools/` 裡的腳本是在 scratchpad 寫的，裡面寫死的暫存路徑（`C:\Users\steven\AppData\Local\Temp\claude\…`）換電腦或換對話要改。
