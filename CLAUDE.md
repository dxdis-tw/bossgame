# CLAUDE.md

## 回答語言
- 一律使用繁體中文回答。

## 使用者與團隊
- 4 人學生團隊，**全員都是 Unity / Git 新手**，時程約 1 個月（2026-10-20 開始）。
- 解說要一步一步、講清楚按哪個按鈕；截圖問題時先說明畫面是什麼。
- 分工（詳見 `TEAM_RULES.md`）：
  - **A 玩家**：本機使用者（GitHub：dxdis-tw，repo 擁有者）
  - **B 武器**：yangknight-O（2026-11-10 上傳武器圖片確認）
  - **C Boss**：leonyu0929
  - **D 整合**：steven8537777（已交付 Main/Test_D 場景、HUD、手繪風背景，說明見 `UI/INTEGRATION_D.md`）

## 遊戲概要
- 2D **橫向卷軸** Boss 戰（單一 Boss、兩階段）。
- 流程：標題 → 走廊選武器（大刀／武士刀／弓）→ Boss 戰 → 勝／敗。
- 機制：彈刀、衝刺兼閃避（有無敵幀）、對敵傷害累積滿可放大招。
- Boss：一階段用槍，二階段槍＋刀。
- 優先順序：彈刀手感 > Boss 招式 > 第二把武器 > 大招 > 第三把武器 > 美術。先用方塊做，最後一週再換圖。

## 環境
- **Unity 6000.6.6f1**（Universal 2D 範本、URP）。全員版本必須一致。
- 輸入：**新版 Input System**，使用 project-wide actions（`Assets/Settings/InputSystem_Actions.inputactions`），程式用 `InputSystem.actions.FindAction("Player/Move")`。**不要用舊的 `Input.GetKey`**。
- 物理：Rigidbody2D 用 `linearVelocity`（Unity 6 API，不是 `velocity`）。
- 編輯器：VS Code + C# Dev Kit + Unity 擴充，已裝 .NET SDK 10。
- Git：用 **GitHub Desktop**，系統**沒有另外安裝 Git**（暫時不裝）。命令列要用 GitHub Desktop 內建的：
  `$env:LOCALAPPDATA\GitHubDesktop\app-*\resources\app\git\cmd\git.exe`
  - 這個 git **沒有 GitHub 登入憑證**：`fetch`/`pull`/`push` 會失敗，只能做本機操作（status、log、diff、commit）。上傳下載請使用者在 GitHub Desktop 按。
  - 本機忽略清單 `.git/info/exclude` 已排除 `.vscode/`、`*.slnx`、`Test_C.unity.meta`（只影響本機，不影響隊友）。
- Shell 是 Windows PowerShell 5.1。
- 使用者電腦**只裝了微軟注音**（沒有英文鍵盤）。注音按 Shift 會切成中文模式，之後 A/D/空白鍵被輸入法吃掉 → 遊戲「按 Shift 衝刺後完全動不了」。已在 `PlayerController` 用 `Keyboard.current.SetIMEEnabled(false)` 在遊戲中關閉輸入法（`disableImeWhilePlaying`，OnDisable 還原）。
- Test_A「卡住」另一個常見原因：**被子彈打死**（死亡會停用移動/衝刺/彈刀）。已加 `Player/Testing/TestAHelper.cs`（只在 Test_A 自動出現：左上角顯示血量、死亡 1.5 秒後自動重來、按 R 重來），`PlayerAnimator` 死亡時往前倒下。
- `ProjectSettings` 的 **Run In Background = 關**：Unity 不是最前面的視窗時遊戲會停住（子彈不動），不是 bug。
- Claude 可用 PowerShell `PrintWindow` 擷取 Unity 視窗畫面到 scratchpad 來看狀況（使用者同意過）。
- 同層還有 `../practice`：使用者的**練習專案**（跟著 B 站教學學 Unity/C#），有自己的 CLAUDE.md，不在 Git 裡。做 bossgame 時不要動它。
- 隊友在 GitHub 上裝了 ChatGPT Codex Connector（只開放 bossgame）。Codex 在雲端改的 `.cs` 不會有 `.meta`，要提醒用 Unity 開過再 commit。

## 專案結構與共用約定
- 自己的東西都放 `Assets/_Game/`：`Core/`（D）、`Player/`（A）、`Weapons/`（B）、`Boss/`（C）、`UI/`（D）、`Scenes/`（正式場景只有 D 改）、`Scenes/Test/Test_X.unity`（各自測試場景）、`Art/`、`Audio/`。
- 空資料夾用 `.gitkeep` 保留（Unity 會忽略點開頭的檔案）。
- `Core/` 的共用程式：
  - `DamageInfo`（amount, source, canBeParried）
  - `IDamageable.TakeDamage(DamageInfo)`：所有會受傷的東西實作
  - `IParryable.OnParried(GameObject parrier)`：可被彈刀的攻擊（如子彈）實作；`DamageInfo.source` 要設成實作它的物件
  - `GameEvents`：static C# events（PlayerDamageDealt、PlayerParried、PlayerHealthChanged、BossHealthChanged、BossPhaseChanged、PlayerDied、BossDied），用 `RaiseXxx()` 發出，`OnEnable`/`OnDisable` 訂閱與取消
- 玩家（A）已完成：`PlayerController`（移動、跳躍、coyote time、jump buffer）、`PlayerDash`（Left Shift = Sprint action，無敵幀）、`PlayerParry`（滑鼠右鍵，彈刀窗口、揮空硬直）、`PlayerHealth`（衝刺無敵 → 彈刀 → 受傷無敵 → 扣血）。
- 測試工具：`Player/Testing/TestShooter`、`TestProjectile`（程式生成子彈，黃色可彈、紅色不可彈），也是 C 寫 Boss 子彈的範例。
- 編輯器工具：`Player/Editor/TestSceneBuilder.cs` → 選單 **BossGame → A → 建立 Test_A 測試場景**，複製 `Assets/Scenes/SampleScene.unity`（有 Main Camera + Global Light 2D）後自動放地板、玩家、射擊台；方塊圖 `Player/Testing/TestSquare.png` 由它產生。
- 目前手感數值（程式預設）：parryWindow 0.2、whiffStun 0.3、dash 速度 20／時間 0.15／無敵 0.2／冷卻 0.5、受傷無敵 0.6、jumpForce 14 + gravityScale 3。彈刀窗口使用者決定**先維持 0.2**（2026-11-09），之後可再調。
- `TestShooter` 已加扇形彈幕：`bulletsPerShot`（預設 3）、`spreadAngle`（預設 30）、`fireInterval` 預設改 1。

## 規則（給 Claude）
- **本機使用者是 A**：只改 `Assets/_Game/Player/` 和 `Assets/_Game/Scenes/Test/Test_A.unity`。其他人的資料夾（`Weapons/`、`Boss/`、`UI/`、`Core/`、其他人的測試場景、正式場景）**一律不改**；真的需要時，先說明原因並請使用者跟負責人確認。
- 遵守 `TEAM_RULES.md` 的資料夾分工；改 `Core/`、`Assets/Settings/`、`ProjectSettings/`、`Packages/`、`.gitignore` 前先提醒使用者要問全隊。
- 新增 `.cs` 後要等 Unity 產生 `.meta` 再 commit；`.cs` 和 `.meta` 一起上傳。
- 不要提交 `.csproj`、`.sln`、`.slnx`、`Library/` 等自動產生的檔案。
- **Push 前先列出要上傳的檔案與 commit 訊息，經使用者同意才 push。**
- 查看使用者電腦上的東西（程序、紀錄檔、Git 狀態等）前，先說明要查什麼（唯讀）。
- 程式註解用繁體中文，Inspector 欄位加 `[Tooltip]` 中文說明，方便新手調整。

## 目前進度與待辦（更新：2026-10-20）
已完成：
- [x] 規則檔（README、TEAM_RULES）已上傳；已 Pull 到 C 的 `Test_C.unity`
- [x] 玩家程式、測試射擊台、Test_A 場景建立工具都寫好，Unity 編譯無錯誤
- [x] 用選單建好 `Test_A` 場景，使用者已開始試玩

待辦：
- [x] A：調手感（彈刀窗口先維持 0.2）
- [x] A：玩家程式、`Player.prefab`、`Test_A.unity`、測試工具都已 push（2026-11-09）
- [ ] `ProjectSettings/SceneTemplateSettings.json`（Unity 自動產生）未提交，等全隊決定要不要上傳
- [ ] 通知 D：`Core/` 新增 `IParryable.cs`；通知 C：子彈可參考 `TestProjectile.cs`；通知 B：面向用 `PlayerController.FacingDirection`（1 右、-1 左）
- [ ] C（leonyu0929）的 `Test_C.unity` 是在 **GitHub 網頁建立的空檔案**（沒有 `.meta`）。請 C 在 Unity 裡重建場景並連 `.meta` 一起上傳。在那之前，本機 Unity 可能會自動改動 `Test_C.unity` → 不要提交，必要時 Discard
- [ ] （可選）全隊同意後，把 `.vscode/`、`*.slnx` 加進共用 `.gitignore`
- [x] `Player.prefab` 已加子物件 `WeaponMount`（已 push，commit 0bf472a）
- [ ] 人物美術（計畫：`C:\Users\NICK\.claude\plans\reflective-mixing-lantern.md`）
  - [x] Prefab 改結構（2026-11-10，未 push）：根物件 scale 1、BoxCollider2D size (0.8, 1.2)；圖移到子物件 `Visual`（SpriteRenderer，暫時 scale 0.8×1.2 顯示方塊）；`WeaponMount` (0.65, 0.2) scale 1。換圖只改 `Visual`，不要再拉伸根物件
  - 改用 **ChatGPT 生圖**，角色「披斗篷的流浪**女**劍客」（長辮子、空手）。每個動作一張關鍵姿勢，動作感用程式補，**不用 Animator**
  - [x] 提示詞：`Player/Art/Wanderer/PROMPTS.md`（也是 AI 素材來源紀錄）
  - [x] `PlayerAnimator.cs`：依狀態換圖（Idle/Run/Jump/Fall/Dash/Parry/Death，缺圖 Fall→Jump、其他→Idle）＋程式動作（呼吸、跑步晃動前傾、跳躍拉長、落地壓扁、衝刺拉長、彈刀放大），只動 `Visual`。尚未掛到 Prefab
  - [x] 編輯器工具 `Player/Editor/WandererSpriteSetup.cs`：選單 **BossGame → A → 整理角色圖並套用到玩家**。pivot 設腳底中央、用 Idle 身高算共用 PPU（身高 1.5 單位）；並自動套到 `Player.prefab`（Visual 換圖、scale 1、腳底對齊碰撞框底、sortingOrder 10、掛 `PlayerAnimator` 並依檔名結尾放入各姿勢圖）。新姿勢放進資料夾後再按一次即可
  - [x] `Wanderer_Idle.png`（1254×1254，真透明）已從下載資料夾「灰袍紅巾側身遊俠.png」複製進來（2026-11-10）
  - [ ] 使用者在 Unity 執行整理工具、在 Test_A 確認大小與顏色
  - [x] `Wanderer_Run.png`（下載「奔跑中的荒野斗篷旅者.png」，1254×1254 真透明，跟 Idle 一致）已複製進來（2026-11-10）
  - [x] 跑步換腳：`PlayerAnimator.runSprite2`，跑步時每踏一步（`runStepRate`）在 Run／Run2 間切換；整理工具認得 `_Run2` 結尾。PROMPTS.md「步驟 3」是換腳提示詞（上傳 Run 圖當參考）
  - [x] `Wanderer_Run2.png`（下載「奔襲中的流浪女劍士.png」，收腳姿勢）。直接要 AI「左右腳對調」會失敗（「反向奔跑的流浪女劍士.png」沒換腳，未採用），改要 passing pose 成功
  - [x] 整理工具的 pivot x 改用**頭部中心**（角色最上面 12%），不用整張圖中心（斗篷寬度不同會左右抖：Run 609 vs Run2 507，頭部 768 vs 766）
  - [x] 使用者試出 `runStepRate` = **8**（每秒 8 步），已改進 Player.prefab 和程式預設值，移除 Test_A 的場景覆寫
  - [x] `Wanderer_Jump.png`（下載「躍起的披風女劍士.png」，膝蓋收起），Fall 先借用 Jump
  - [ ] 生 Dash → Parry，命名 `Wanderer_<動作>.png`
- [x] D 已移除場景實例對女劍客的青綠染色／Greybox 材質覆寫，工具支援 SpriteRenderer 在子物件（fddca5e）
- [ ] 人物美術要配合 D 的手繪水粉風（灰石、橄欖綠、暗金，低飽和）

隊友狀態（2026-11-10 下午檢查，HEAD c13f865）：
- **C**：已修好編譯錯誤、彈開子彈被刪、PlayerBullet Tag、Test_C 限定、新 Input System、先判死亡、子彈掛 Boss 下、事件。彈刀流程與 A 相容。**還缺**：Boss Prefab（D 的 Main 無法開戰）、4 個 .cs 的 .meta、`Test_C.unity` 內容仍是 C# 程式碼、Start 沒發 `RaiseBossPhaseChanged(1)`、二階段刀招。D 實測 C 的 Boss 28 項通過（反彈子彈命中 Boss 造成 22.5 傷害、子彈打玩家扣 15）。本機產生的 `Boss/*.meta` 不要提交
- 更新（2026-11-10 晚）：C 已上傳 Boss 的 .meta、`Test_C.unity` 已是有效場景，BossBullet 改版後仍與 A 的彈刀相容；**仍無 Boss Prefab**。B 已上傳武器圖的 .meta。
- ⚠️ 2026-11-10 17:00 C 用網頁上傳了 `Boss/BossStandaloneContracts.cs`（重複定義 DamageInfo、IDamageable、IParryable、GameEvents → **全專案 CS0111 編譯錯誤，無法 Play**）和 `Boss/Unity6_Boss_Integrated_Project.zip`（C 的獨立專案，內含 Boss 動畫圖、`BossPrefabBuilder.cs`，路徑寫死 `Assets/Boss` 要改 `Assets/_Game/Boss`）。**C 同意後由 A 代刪**（2026-11-10）：`BossStandaloneContracts.cs`+.meta、zip+.meta，以及沒有對應資料夾的 `Boss/Animations.meta`、`Editor.meta`、`Sprites.meta`。C 之後要用 Unity 把 Sprites、Editor 拖進 `_Game/Boss/`，並把工具路徑改成 `Assets/_Game/Boss`
- **B**：只有 `Weapons/art/` 5 張圖（1024×1536、真透明、風格跟背景和女劍客搭），**沒有任何武器程式** → 目前最大時程風險
- Pull 時若出現「untracked working tree files would be overwritten」：是本機 Unity 自動產生的隊友 .meta 擋住了隊友上傳的正式版。把那些本機 .meta 移走（備份）後**先不要切回 Unity**，直接 Pull。
- **D**：已接好女劍客（原色）。**跟真 Boss 試打**：開 Test_D → Play → ENTER THE CORRIDOR → ENTER ARENA → 右上 TEST TOOLS → C BOSS（Test_D 是 D 的場景，離開時不要存）

A 之後可做（使用者選擇）：
- 學習：先看 B 站教學的 Unity 基礎與 C# 基礎（在 practice 練），再讓 Claude 帶讀 `PlayerController.cs`
- 加強：被打擊退、死亡後重來、彈刀 hitstop（hitstop 屬於 D 的打擊感，需協調）
- 第 4 週：換角色圖與動畫（使用者提供圖片，Claude 可寫匯入設定與 Animator 切換程式）

## 時程
| 週 | 目標 |
|---|---|
| 第 1 週 | 學 Unity 基礎；灰盒原型（玩家能動/衝刺、刀打木樁、Boss 射子彈） |
| 第 2 週 | MVP：彈刀、Boss 一階段 2~3 招、血條、勝敗畫面，能完整打一場 |
| 第 3 週 | 二階段、大招、走廊選武器＋大刀/弓、標題畫面。週末功能凍結 |
| 第 4 週 | 換美術、音效、打擊感、平衡、修 bug、出 Build |
