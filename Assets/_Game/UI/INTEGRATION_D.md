# D 整合交付

適用 Unity **6000.6.6f1**。本次範圍：`Core/`、`UI/`、正式 `Scenes/Main.unity` 與 `Scenes/Test/Test_D.unity`。

## 先看成果

1. 在 Unity Hub 加入這個專案並用 6000.6.6f1 開啟。
2. Unity 上方選單選 **BossGame → D Integration → Open Test D**。
3. 按 Play，再按 **ENTER THE CORRIDOR**，進走廊後**一路往右走**，走進右邊發光的出口就會轉場進入競技場（2026-11-17 起取代原本的 ENTER ARENA 按鈕）。
4. 按右上 **TEST TOOLS** 展開測試面板，檢查玩家扣血、Boss 扣血、二階段、大招滿格／消耗、勝利、失敗；再按一次可收合。
5. **Esc / 手把 Start** 暫停；可以繼續、重試、返回標題。失去視窗焦點也會自動暫停。

6. **TEST TOOLS → C BOSS** 會重新開一場 C 實際 Boss 程式的戰鬥；BOSS -100／PHASE 2／WIN 會呼叫 C 的受傷邏輯。Boss 暫用 D 方塊外觀、玩家已接 A 的女劍客。最新 C 程式已通過 28 項驗收，詳見 [最新團隊驗收](TEAM_STATUS_2026-11-10.md)。

玩家沿用 A 的移動、跳躍、衝刺、彈刀與血量程式，操作見畫面下方。Test_D 的 UI 模擬模式受傷無敵時間為 0；C BOSS 模式與正式 Main 使用 0.6 秒。

`Main` 是正式整合場景：標題 → 選武器走廊 → 戰鬥 → 勝敗選單。同一場景內重建關卡，無須變更全隊的 Build Settings。走廊沒有彈出視窗：三座武器台間距 6（x = -6、0、6），玩家從 x = -10 出發，右邊的 `ArenaGate`（x = 10.8）是競技場出口。尚未指定 Boss Prefab 時出口顯示 THE ARENA GATE IS SEALED、沒選武器時顯示 CHOOSE A WEAPON FIRST，玩家會被右邊的牆擋住；可以通過時出口光柱變亮，上方顯示 THE ARENA 和往右擺動的箭頭。走廊中想回標題，按 Esc 暫停再選 BACK TO TITLE。11-24 起 Main 的 `GameFlow → Boss Prefab` 已接上 C 的 `Boss/Boss.prefab`：生成在 `BattleTemplate/BossSpawn`（6.5, -1.9），讓 Boss 腳底踩在地板上；C 的圖預設面向右，`GameFlowController` 生成後會依玩家位置設定 Flip X，讓 Boss 面向玩家。Test_D 仍維持空的 Boss Prefab（用 TEST TOOLS → C BOSS 測 C 的程式）。Test_D 可單獨驗證 D 的流程，但不代表 B 的武器或 C 的 Boss 已完成。

## 本次功能

- 玩家／Boss 血條、Boss 階段、大招條；滿蓄力顯示 READY。
- 標題、走廊、暫停、勝利、失敗、重試與返回標題。
- `GameHud.prefab`：執行時建立可縮放的 Canvas，不需要逐一接 UI 元件。
- UI 重新啟用時從共用快照取得最新數值；未收到資料顯示 `--`。
- 暫停與結算會凍結時間、停用 Player action map，以及關卡內原本啟用的行為元件，包含 A 的獨立彈刀輸入。恢復時只重啟先前啟用的元件。
- 重試重新建立關卡、玩家、武器與 Boss，清除上一場的死亡／子彈／血條／階段／大招狀態。先收到的勝敗結果為準。
- 保留現有 GameEvents 的方法簽名；新增事件與快照供 UI 使用。
- 鏡頭小震動（`Core/CameraShake.cs`，12-01）：`GameFlowController` 會自動掛到 Main Camera，聽 GameEvents 震動：彈刀成功、玩家受傷、打中 Boss（依傷害大小）、Boss 進二階段、Boss 死亡、玩家死亡。暫停時不晃，換關卡時停止。各事件震多大可以在 Play 中選 Main Camera 調（停止後會還原，要永久改請改程式裡的預設值）。其他人想自己加震動：`CameraShake.Shake(0.4f);`（0～1）。
- 勝利演出（12-01）：Boss 倒下後不會馬上跳出 DUEL WON，先放慢一下（30% 速度，0.6 秒內回到正常），讓 C 的死亡動畫播完，約 1.6 秒後才跳出勝利視窗。這段時間不能暫停、玩家被打死也不算輸，剩下的 Boss 子彈會清掉，戰鬥音樂淡出。時間在 Main 的 **GameFlow** 物件上調：`Victory Delay`、`Victory Slow Motion Scale`、`Victory Slow Motion Time`（C 的 Boss 死亡約 1.5 秒後會自己消失，消失時就直接跳出視窗）。
- 勝利舞（12-01，A 提議要 CG、使用者決定做「主角跳舞」）：Boss 倒下的演出之後，全螢幕播勝利舞影片（`Art/Resources/Cutscenes/victory_dance.mp4`，約 5.6 秒，由 `UI/VictoryCutscene.cs` 播放），播完或按任意鍵（滑鼠、手把也可以）跳過才跳出勝利視窗。**影片是使用者用 AI 影片工具生的**（12-01 晚上換上，左上角的「AI」是工具加的標示）：主角在競技場跳舞、旋轉，最後舉拳；D 把它裁成 16:9（從右邊裁，AI 標示和倒地的 Boss 都保留）、最後一格多停 0.6 秒、音樂拉大聲並在最後淡出、轉成 Unity 友善的編碼，指令在 `Art/Cutscenes~/prepare_ai_video.sh`（之後生新版本可以照著做）。影片自帶音樂，音量跟玩家的音樂音量；播放時戰鬥整個停住、背景音樂淡掉。不想播時把 **GameFlow** 的 `Play Victory Cutscene` 取消勾選，或刪掉影片檔。`Art/Cutscenes~/` 裡的 `victory_dance.py`、`dance_music.py` 是之前程式做的暫代版（換圖跳舞＋合成音樂），留著備用（`~` 結尾的資料夾 Unity 不會匯入）。自動測試會關掉勝利舞。
- 武器音效（12-01，使用者同意 D 代改 A、B 的檔案，各加一兩行）：A 的 `Weapons/Bow/BowWeapon.cs` 開始拉弓播 `sfx_bow_draw`、放箭播 `sfx_bow_shoot`（拉越滿越大聲）；B 的 `Weapons/UchigatanaComboAttack.cs` 普攻每一刀（第 4 格出刀那一下）播 `sfx_sword_swing`，第 5 刀和大招每一刀播 `sfx_sword_heavy`。都用 `SoundManager.PlayEffect(名稱)`：音量照 `SoundManager` 的表、每次音高稍微不同；場景裡沒有 SoundManager（例如 Test_A）時什麼都不做。之後大劍做好可以直接用 `SoundManager.PlayEffect(SoundManager.SwordHeavy)`。音檔來源記在 `Audio/SOURCES.md`。
- 打擊手感（12-01，`Core/HitFeedback.cs`，GameFlow 開場自動加上，只聽 GameEvents）：**頓幀**（打中 Boss 停 0.035～0.07 秒、彈刀 0.09、玩家被打 0.06；暫停、換狀態、勝利時 GameFlow 會先呼叫 `HitFeedback.CancelHitStop()` 還原時間）、**Boss 被打閃白**（在 Boss 身上加一個白色剪影子物件 `Hit Flash (D)`，用 `Core/Resources/BossGameSpriteSilhouette.shader`，不改 Boss 的程式和材質）、**打中火花**＋打中點白光、**傷害數字**（重擊 ≥ 18 金色、比較大）、**手把震動**（最近 15 秒有用手把才震）、**彈刀成功演出**（全畫面閃白＋`CameraShake.Punch` 鏡頭往內推）。打中 Boss 的鏡頭震動調大成 0.32～0.5。每一項都能在 **GameFlow** 物件的 Hit Feedback 元件上單獨關掉、調數字。自動測試會關掉頓幀和手把震動。
- Boss 射擊動畫（12-01，使用者要 D 修，C 的檔案）：`Boss/Sprites/Boss_Shoot_06～08.png` 原本畫了飛出去的子彈，真的子彈由程式在 0.4 秒射出，動畫停在第 8 張時畫上的子彈就「停在空中」→ 把第 6～8 張畫的子彈清掉（第 5 張保留當集氣），腳本 `Boss/Tools~/clean_shoot.py`。
- 連續彈刀（12-01，使用者要 D 修，改 A 的 `Player/PlayerParry.cs`、B 的 `Weapons/UchigatanaParryVisual.cs`）：Boss 連射 3 發間隔 0.2 秒，跟彈刀窗口一樣長，以前要等這次窗口結束才能再按，第 2、3 發常常彈不掉。現在**彈到東西之後馬上可以再按**（開一個新的 0.2 秒窗口）；窗口裡還沒彈到就先按的，0.15 秒內彈到東西時自動接下一個窗口（提早了多久就多給多久，不然連射的下一發會剛好卡在窗口結束那一格）。**沒彈到還是會揮空硬直 0.3 秒**，亂按一樣會被罰。欄位 `Chain After Success`（取消勾 = 以前的做法）、`Chain Buffer`，寫在 A 的 `Player/TUNING.md`。A 的 `PlayerParry` 多一個 `ParryCount`（每開一次窗口 +1），B 的打刀彈刀動畫靠它在連續彈刀時每一下都重播揮刀（接續的那幾下不再往前踏）。試玩選單多了「讓 Boss 連射 3 發（全黃）」、「玩家不會死（開／關）」和「自動測連續彈刀」（`UI/Testing/DParryChainTest.cs`：在走廊對玩家射 3 發間隔 0.2 秒的黃色子彈，用虛擬滑鼠照幾種節奏按右鍵，Console 列出每種節奏彈掉幾發）。

## A：玩家

Main 與 Test_D 的 `CorridorTemplate`／`BattleTemplate` 已改用 A 交付的 `Player/Player.prefab` 實例，保留 Prefab 連結及原有 `WeaponMount`。之後 A 的元件／美術更新會沿用到關卡，無須另複製一套玩家。

D 只在場景實例指定出生位置、Player 標籤、無光照材質與顏色；Test_D 另將受傷無敵設為 0。A 的來源 Prefab 和程式未修改。玩家血量仍透過原有 `RaisePlayerHealthChanged`／`RaisePlayerDied` 回報。

**BossGame → D Integration → Integrate Player Prefab** 可將舊 D 場景中的獨立方塊替換為 A 的 Prefab；重複執行會保留已連接的玩家。驗證會檢查 Prefab 來源、Player 標籤、武器掛點世界偏移 (0.65, 0.2) 及縮放 1。

## B：走廊、武器、大招

1. 將選武器機制做成 Prefab，D 指定到 Main 的 `GameFlow → Weapon Selection Prefab`。
2. 選擇完成後傳入**武器 Prefab 資產**，不要傳入走廊裡的實例：

```csharp
GameFlowController flow = FindAnyObjectByType<GameFlowController>();
flow.SelectWeapon(selectedWeaponPrefab);
// 玩家選好後往右走進走廊出口就會開戰；若要用自己的確認按鈕，也可以直接呼叫：
flow.BeginBattle();
```

3. 開始戰鬥時，D 會把武器產生在新玩家的 `WeaponMount` 下；Prefab 的本地原點以掛點為基準。重試保留所選 Prefab，產生全新實例。
4. **大招蓄力與消耗由 B 管理**。在武器啟用／蓄力改變／消耗後發出：

```csharp
GameEvents.RaiseUltimateChargeChanged(currentCharge, maximumCharge);
```

現有 `PlayerDamageDealt` 仍可用來累積蓄力；D 的 UI 不再自行累加一次，也不提供大招按鍵或傷害邏輯。

走廊範本提供 `WeaponSelectionSpawn` 及 `WeaponSlot1`～`WeaponSlot3`。Selector 產生於前者；位置可由 D 在正式場景調整。B 自己的元件不要 `DontDestroyOnLoad`，避免重試留下舊物件。

## C：Boss

1. 將 Boss 做成 Prefab，D 指定到 Main 的 `GameFlow → Boss Prefab`。
2. 以 Prefab 原點對齊 `BattleTemplate/BossSpawn`。
3. 啟用時回報初始血量與階段；之後隨數值更新回報：

```csharp
GameEvents.RaiseBossHealthChanged(currentHealth, maximumHealth);
GameEvents.RaiseBossPhaseChanged(1); // 二階段時傳 2
GameEvents.RaiseBossDied();         // 血量歸零後發一次
```

Boss 子彈與招式產生的物件應掛在 Boss 或關卡底下，才能在重試時一併清除。D 不代寫 Boss 招式或傷害行為。

## 共用事件與快照

`GameEvents.PlayerHealth`、`BossHealth`、`UltimateCharge` 為 `MeterSnapshot`，提供 `HasValue`、`Current`、`Maximum`、`Normalized`；階段由 `BossPhase` 取得。

血條事件會把負數、超出上限、NaN／Infinity 轉為可顯示的範圍，避免破壞 UI。`ResetSessionState()` 只供 D 在新一輪清除快照，保留訂閱；進入 Play Mode 時另清除所有 static 事件訂閱，支援停用 Domain Reload 的設定。

## 建置與驗證

- **BossGame → D Integration → Build Windows Preview**：只建置 Test_D，輸出 `Builds/DIntegrationPreview/BossGame-D.exe`。
- **Build Windows Game**：只建置 Main，輸出 `Builds/BossGame/BossGame.exe`。正式交付前先接好 B／C 的 Prefab。
- **Create Missing Assets** 只建立缺少的初始資產，不覆寫已編輯的場景或 Prefab。`.meta` 由 Unity 產生並跟資產一起提交。
- 建置程式明確指定場景清單，不改 `ProjectSettings/EditorBuildSettings.asset`。

實際 Windows Player 自動驗證（先建置 Test_D，執行測試後退出）：

```text
Unity.exe -batchmode -nographics -quit -projectPath "<專案絕對路徑>" -executeMethod DIntegrationTools.RunTests -dResultsFile "<結果檔絕對路徑>" -logFile "<紀錄檔絕對路徑>"
```

涵蓋 UI 按鈕接線、A 的實際受傷／死亡事件、血條邊界、UI 晚啟用、暫停／恢復、勝敗互斥、連續重試、返回標題清理與正式場景未接妥時的阻擋。自動測試與模擬按鈕只由 Test_D 啟動。

UI 使用專案內附的 Bellefair 標題字型與 Rajdhani 介面字型（OFL），以及 AI 生成的競技場背景；不需要額外下載。來源、授權與完整提示詞見 Art/ART_SOURCES.md。介面維持英文。

## 驗收紀錄（2026-11-10）

- Unity 6000.6.6f1 的 Windows x64 一般版建置成功，獨立 Player **63 項整合斷言通過**。
- 已用滑鼠操作 Test_D：開始、進入戰鬥、玩家／Boss 扣血、第二階段、大招蓄滿與消耗、暫停／繼續、勝利／失敗、兩種結算後重試、返回標題、離開遊戲。
- 已檢視上述視窗模式畫面：文字與按鈕可見，血條比例及數字一致；重試後玩家／Boss 回滿血、階段回到 1、大招歸零。
- Esc 與手把 Start 各有三項 Input System 輸入測試：按下暫停、持續按住不重複切換、放開後再次按下恢復。測試會建立並清除虛擬裝置，經過實際遊戲 Update；未使用實體手把。
- B／C 交付的武器及 Boss 仍需依上方介面接入 Main，再驗收正式戰鬥。Test_D 的事件模擬不代表武器或 Boss 玩法已完成。

## 視覺整合（2026-11-10）

- 標題改用石造競技場插畫、襯線標題與金色主按鈕；操作提示使用獨立按鍵標記。
- HUD 以青綠區分玩家血量，暖金表示 Boss 與大招；扣血保留短暫延遲條，滿蓄力有柔和明暗提示，數字仍即時更新。
- 暫停與勝敗使用一致的細框面板、漸層遮罩及淡入；焦點框同時支援滑鼠、鍵盤與手把導航。所有 UI 動畫使用 unscaled time，暫停時仍可操作。
- Main／Test_D 依走廊、戰鬥使用不同遠景，裝飾地板與展示台統一材質；保留原碰撞、玩家與團隊 Prefab 掛點。
- Apply Visual Theme 僅更新 D 的裝飾節點與視覺引用；不會重建玩法物件。使用前會提示儲存目前場景。
- 所有字型、圖片與 Unity 產生的 .meta 均隨專案提供；GameHud.prefab 直接引用，離線建置可使用。
- 視覺改版後再次通過 63 項整合斷言；Test_D 與正式 Main 的 Windows x64 建置均成功。實際檢視標題完整兩行、走廊、HUD、暫停、勝敗與重試；正式 Main 的未接妥入口保持停用且沒有測試控制列。

## 手繪風格素材套組（2026-11-10）

補齊五件環境素材：標題、戰鬥拱廊、選武器走廊、可重複石造平台、透明展示台。詳見 UI/Art/HandPainted/README.md。Main 與 Test_D 使用各自合適的背景，地面與展示台保留原碰撞、玩家位置和武器掛點。原 ArenaBackdrop.png 已無引用並從專案移除；White.png 是場景底座與測試物件仍在使用的純白基礎 Sprite，予以保留。

本次套組已完成實機畫面驗收，正式版與測試版建置成功，63 項整合斷言通過。走廊卡片移至上方，保留三個展示台與角色活動區的可見範圍。

## A Prefab 接入（2026-11-10）

Main／Test_D 共四個玩家位置改用 A 的 Player.prefab，保留 WeaponMount 與 Prefab 來源連結。A＋D 獨立副本建置成功，67 項斷言通過，包含新增的落地、移動轉向、掛點跟隨與跳躍測試。已實際檢視走廊及戰鬥畫面。

上述早期 A 驗證使用獨立副本；當時 C 的兩個 CS1061 已由 C 在後續提交修正。最新完整 main 的建置與驗收結果見 [團隊整合檢查](TEAM_STATUS_2026-11-10.md)。

## Boss 決鬥 UI（2026-11-10）

- Boss 血條移到畫面下方，增加襯線名稱、黑鐵框、暗紅填色、四分刻痕與兩階段標記，保留中央戰鬥視野。Boss 名稱可在 GameHud 的 `Boss Display Name` 設定。
- 左上集中玩家米白生命條與分段金色大招條；保留精確數值、扣血延遲條、READY 提示及滿蓄力柔和明暗變化。
- 玩家血量在 25% 以下且仍存活時顯示 CRITICAL、紅色血條與低強度兩側紅暈；回復血量、結算、返回標題會解除。
- 戰鬥開始顯示短暫登場標題，階段增加顯示 PHASE II；`PlayerParried` 事件顯示 PERFECT PARRY。所有提示都使用 unscaled time，且不改動傷害、彈刀時機或蓄力規則。
- 暫停、勝利、失敗改用一致的劍與月桂徽記、金屬角框及大字標題；測試工具預設收合，只存在 Test_D。
- 新增透明徽記與完整 imagegen 提示詞，見 [BossDuel/README.md](Art/BossDuel/README.md)。文字、血量與刻痕仍由 Unity 即時繪製。

早期驗證：A＋D 獨立副本成功建置 Windows x64，**75 項自動斷言通過**，新增檢查涵蓋測試面板收合、階段提示、彈刀回饋、低血量恢復與結算清理。已實際檢視走廊、正常／低血量 HUD、二階段、大招 READY、勝敗、暫停與重試。

## 女劍客與 C 實際 Boss 驗收（2026-11-10）

- Main／Test_D 四個玩家實例移除 D 舊版的青綠染色與 Greybox 材質覆寫，保留 A 的 Visual、原始 Sprite-Lit 材質、動畫與掛點；場景補上白色全域 2D 光。之後 A 更新 Prefab 時繼續繼承。
- D 編輯器工具支援 SpriteRenderer 放在子物件，不再假設位於玩家根節點；重複執行整合仍可正常驗證。
- 以完整 main 程式碼建置 Windows Test_D，**78 項 D 整合斷言通過**，含新角色圖、原色與 PlayerAnimator 接線。這不代表 Main 的 B／C 正式 Prefab 已交付。
- C 本次追加提交 `8064f22` 後，實際戰鬥驗收 **28 項全部通過**：發彈、受傷、二階段、成功彈反、反彈命中 Boss 造成 22.5 傷害、勝敗、暫停與清場。較早測到的彈反誤刪與未定義 Tag 已由 C 修正；本次未代改 C 來源。仍缺 Boss Prefab、有效 Test_C 與 .meta，詳見團隊驗收文件。
- 建置後可用 `DIntegrationTools.RunBossTests` 搭配 `-dResultsFile` 執行 C 驗收，失敗報告同樣會保存；或直接用預覽參數 `-cBossTests -dResultsFile "<ASCII 路徑>"`。手動試跑可用 `-cBossPreview` 直接進入 C 戰鬥。

## 緊湊玩家 HUD（2026-11-10）

- 玩家區固定於左上角留白：生命條寬度 390 → 320、高度 16 → 13，徽記 86 → 64。保留血量數字、扣血延遲與低血量提示。
- 大招條寬度 390 → 210，改用六格斜切槽、細金屬框與獨立百分比讀數；蓄滿改顯示 READY 並點亮側邊。參考格鬥遊戲的緊湊比例，六格僅是視覺刻度，仍使用同一條蓄力值，不增加大招存量機制。
- 斜邊與細微漸層由 Unity UI 網格繪製，沒有新增點陣圖片。
- Windows 預覽建置成功，78 項 D 整合斷言通過。另由遊戲輸出並檢視 1600×900 正常／蓄滿／低血量，以及 854×480 小視窗畫面；這次未使用 computer use。
- Test_D 預覽可使用 `-force-d3d11 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -dHudCapture "<ASCII 資料夾>"` 自動輸出上述四張圖並退出；此入口只存在測試沙盒。
