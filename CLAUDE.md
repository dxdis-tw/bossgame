# CLAUDE.md

## 回答語言
- 一律使用繁體中文回答，**包含**長篇技術說明、「寫給：誰」那一行、要轉給隊友的訊息。程式碼、檔名、按鈕名稱、指令保持原文。
- 2026-11-10 曾有兩次整段回答變成英文，使用者得提醒「中文回答」。送出回覆前先確認是繁體中文。

## 使用者與團隊
- 4 人學生團隊，**全員都是 Unity / Git 新手**，2026-10-20 開始，**全隊最終期限 2026-12-11**（11-11 從原本約 11/20 延後）。
- 解說要一步一步、講清楚按哪個按鈕；截圖問題時先說明畫面是什麼。
- 分工（詳見 `TEAM_RULES.md`）：

| 代號 | 負責 | GitHub | 資料夾 |
|---|---|---|---|
| A | 玩家（角色圖、動作手感、彈刀判定、`WeaponMount` 掛點）＋**弓**（11-11 起） | dxdis-tw（repo 擁有者） | `Assets/_Game/Player/`、`Assets/_Game/Weapons/Bow/` |
| B | 武士刀、大劍（**含武器動畫**：平常漂浮在身後、攻擊時顯現、揮砍、刀光）、**彈刀動畫**（11-17 確定）、大招、選武器 | yangknight-O | `Assets/_Game/Weapons/`（`Bow/` 除外） |
| C | Boss | leonyu0929 | `Assets/_Game/Boss/` |
| D | 整合、UI、正式場景 | steven8537777 | `Core/`、`UI/`、`Scenes/` |

- 這份 CLAUDE.md 主要由 **A 的電腦**維護。隊友的 Claude 讀到時，「給 Claude 的規則」裡標明 A 的部分不適用，請以自己負責的資料夾為準。

## 遊戲概要與時程
- 2D **橫向卷軸** Boss 戰（單一 Boss、兩階段）。流程：標題 → 走廊選武器（大刀／武士刀／弓）→ Boss 戰 → 勝／敗。
- 機制：彈刀、衝刺兼閃避（有無敵幀）、對敵傷害累積滿可放大招。Boss 一階段用槍，二階段槍＋刀。
- 優先順序：彈刀手感 > Boss 招式 > 第二把武器 > 大招 > 第三把武器 > 美術。

| 期間 | 目標 |
|---|---|
| 第 1 週 | 學 Unity 基礎；灰盒原型 |
| 第 2 週 | MVP：彈刀、Boss 一階段 2~3 招、血條、勝敗畫面，能完整打一場 |
| 11/10～11/23 | 補完功能：B 武器攻擊＋大招、C Boss Prefab＋二階段、D 整合 |
| 11/24～11/30 | 能完整從標題打到勝敗；**11/30 功能凍結**（建議日，待全隊確認） |
| 12/1～12/7 | 換美術、音效、打擊感、平衡 |
| 12/8～12/11 | 修 bug、出 Build、交件 |

- 上表 11/10 之後是 Claude 依新期限提的**建議時程**，要等全隊在群組討論決定。
- 「功能凍結」= 過了那天不再加新功能，只修 bug、換美術、調難度（使用者 11-11 不知道這個詞，跟他講要白話）。

## 環境
- **Unity 6000.6.6f1**（Universal 2D 範本、URP）。全員版本必須一致。
- 輸入：**新版 Input System**，project-wide actions（`Assets/Settings/InputSystem_Actions.inputactions`），程式用 `InputSystem.actions.FindAction("Player/Move")`。**不要用舊的 `Input.GetKey`**（Active Input Handling 只開新版，舊 API 會報錯）。
- **搖桿**（11-20，使用者用 **PS 手把**）：共用檔有左搖桿移動、✕ 跳、**R1 攻擊**（11-20 A 把共用檔 Attack 的手把鍵從 □ 改成 R1；□ 現在沒有功能）、L3 衝刺；D 的 OPTIONS 暫停和選單（十字鍵＋✕）、B 的走廊撿武器也支援（**11-20 A 代改 B 的 `CorridorWeaponSelection.cs` 兩行：手把鍵 □ → △、提示 `[F / X]` → `[F / △]`**（使用者不要 Xbox 的 Y）；因為 □ 也是攻擊鍵，拿弓在武器台旁按 □ 會一邊撿一邊射；提示的 X 是 Xbox 名稱，PS 玩家會誤按 ✕。使用者說可以改，上傳時在群組跟 B 講）。A 在**自己的元件**另外加了 **L1 彈刀**（`Player.prefab` 的 `parryAction` 第二個綁定）、**○ 衝刺**（`PlayerDash.gamepadDashAction`）、**十字鍵移動**（`PlayerController.dpadMoveAction`，左搖桿沒推時才用）。B 的 `UchigatanaParryVisual` 收刀站姿原本只認滑鼠左鍵結束 → **11-20 A 代改成共用的 Player/Attack**（改 3 行，滑鼠左鍵、手把 R1、鍵盤 Enter 都會結束；使用者說手把歸 A，改完通知 B）。確認 Unity 讀到手把：Window → Analysis → Input Debugger → Devices 要有 `DualShock4GamepadHID`／`DualSenseGamepadHID`
  - **搖桿回彈保護（12-03）**：使用者「面向左時搖桿快速往右撥，還是面向左」→ 原因推測是**回彈**：撥出去再放開時，搖桿彈回中間衝過頭到反方向一下，Move 的左搖桿沒設 deadzone processor（用 Unity 預設 0.125），轉身規則是 `|x| > 0.01` 就轉 → 又轉回去。`PlayerController.FilterStickSnapback`：推超過 0.5 之後 `stickSnapbackWindow` 0.1 秒內、反方向又小於 `stickSnapbackMaxInput` 0.6 的輸入當作 0（真實時間，不受頓幀影響；鍵盤、十字鍵是 ±1 不受影響）。TestAHelper 在擋掉時記「[手把測試] 搖桿回彈已忽略：讀到左右 -0.xx」→ 使用者試過後用 `Select-String '\[手把測試\]' Logs/Editor.log` 確認是不是真的回彈（沒有這行還是會轉回去 → 原因是別的，例如撥太快一格都沒讀到）
  - 使用者的手把：**PS5 原廠 DualSense**（VID 054C、PID 0CE6），USB 和藍牙同時連著，Unity 認得（`DualSenseGamepadHID`）
  - **11-20「L1 不能彈刀」的真正原因：`Test_A` 的角色手上拿著弓**（11-17 用選單放的；拿弓不能彈刀，連右鍵也不行），**不是手把問題**。用 `TestAHelper` 的手把測試紀錄查出來的（「允許彈刀：False」）。→ Test_A 加了 △／Q 收起弓
  - 查的過程中請使用者把 Steam → 設定 → 控制器 → 顯示進階設定 →「支援 PlayStation 控制器」一度改成停用，**之後改回「已啟用」並驗證過：Steam 不會干擾**（「已啟用」時 Unity 照樣收到 R1、△、L1、✕、○、十字鍵，紀錄裡也沒有多出鍵盤／滑鼠按鍵，Steam 沒把手把鍵翻譯掉）。**維持「已啟用」，不用再動**。**使用者的 Steam 一直開著跑 Wallpaper Engine，不要叫他關 Steam**
  - 使用者要的配置：✕ 跳、○ 衝刺、L1 彈刀、**R1 攻擊**、**R2 大招**（12-03）、**△ 撿武器**、十字鍵移動，**□ 不要有功能**（11-20 都做了，手把測試紀錄確認每個鍵都收得到、收起弓後 L1 會開始彈刀）。R1 放在共用檔的 Player/Attack（取代 □），B 的刀、大劍用 Player/Attack 就自動是 R1；弓原本另外加的 R1（`gamepadAttackAction`）已刪掉
  - **12-03 R2 大招**（使用者「大招手柄按鍵是R2」）：大招按鍵不在共用檔，是 B 的 `Weapons/Prefabs/Uchigatana.prefab` → `UchigatanaComboAttack` 的 Tuning → `Ultimate Action`（`tuning.ultimateAction`，原本只有鍵盤 R）→ Claude 用 PowerShell 加第二個綁定 `<Gamepad>/rightTrigger`（+8 行，照 `Player.prefab` 彈刀鍵加 L1 的做法；這個 Prefab 是 CRLF、行尾沒有空格，照原樣）。B 程式裡的預設值還是只有 R（Prefab 有存就以 Prefab 為準；Inspector 對元件按 Reset 才會掉）。R2 原本整個專案沒人用（D 的 `HitFeedback` 只拿來偵測「玩家在用手把」）。**目前只有打刀有大招**，弓、大劍做大招時也用 R2。`TEAM_RULES.md` 的手把配置也加了 R2。大招條靠打中的傷害累積（`GameEvents.PlayerDamageDealt`，100）；D 試玩選單的「Boss 扣血」不會累積，測試要真的砍
- 物理：Rigidbody2D 用 `linearVelocity`（不是 `velocity`）。
- 專案設定：**Enter Play Mode Options 開啟、Domain Reload 關閉**（static 變數會殘留到下一次 Play）；**Run In Background 關閉**。
- 編輯器：VS Code + C# Dev Kit + Unity 擴充，.NET SDK 10。Shell 是 Windows PowerShell 5.1。
- Git：用 **GitHub Desktop**，系統沒另外裝 Git。命令列用內建的 `$env:LOCALAPPDATA\GitHubDesktop\app-*\resources\app\git\cmd\git.exe`
  - **命令列可以 Push（12-14 才發現）**：以前以為沒有登入憑證，12-14 試了才知道內建 git 的 `credential.helper=manager`（Git Credential Manager）有存 GitHub 的登入，`git push origin main` 成功（`3d9d5c4`）。做法：先設 `$env:GIT_TERMINAL_PROMPT='0'`、`$env:GCM_INTERACTIVE='never'`，清掉 `GIT_ASKPASS`、`VSCODE_GIT_ASKPASS_*`（VS Code 的登入框），再 push → 沒憑證時直接失敗、不跳登入視窗。Fetch 用同一個憑證，應該也可以（還沒試）。**規則不變**：Push 前先列出檔案和 commit 訊息、等使用者同意（12-14 是使用者先說「做完自己推到github上」）；Fetch 前先說明要查什麼
  - 本機忽略清單 `.git/info/exclude`：`.vscode/`、`*.slnx`、`Test_C.unity.meta`、`AGENTS.md`（只影響本機）。
- **交接給 Codex**（12-10）：Claude 用量用完時，使用者自己開 Codex（VS Code 的 OpenAI 官方擴充功能「Codex – OpenAI's coding agent」，或終端機打 `codex`；兩個共用 `~/.codex` 的登入和設定，額度都算使用者的 Plus）。專案根目錄的 `AGENTS.md`（Codex 會自動讀，只在本機、不上傳）叫它先讀 `CLAUDE.md`、照規則做、做完把改了什麼補進 `CLAUDE.md`。**Claude 快用完時**，使用者說「準備交接給 Codex」→ 把「下次對話從這裡開始」更新到最新。Claude 接回來時，先看 `CLAUDE.md` 和 `git status` 有沒有 Codex 改過的東西
- GitHub App：已裝 **ChatGPT Codex Connector** 和 **Claude**（都只開放 bossgame）。repo 裡**沒有** `.github/workflows/` 也沒有 API 金鑰，隊友用 Claude 改 GitHub 用的是他們自己的額度。
- **Codex CLI**（12-03 裝在 A 的電腦；**12-04 改登入使用者自己的 ChatGPT Plus 帳號**，原本是全隊共用的付費帳號）。**角色（12-04 使用者定）：第二審查員＋畫圖**。審查：Claude 改完程式、編譯 0 錯誤後，把 diff 用 UTF-8（先設 `$OutputEncoding`）送進 `codex exec --sandbox read-only`，請它只回報問題和建議的改法；Codex 可以提改法，**採不採用由 Claude 決定**，逐條對照程式驗證後跟使用者說採用／不採用和理由。畫圖：Claude 用 `codex exec` 叫它畫，工作資料夾 `C:\Users\NICK\Desktop\project\codex-art`（專案外面，只放畫圖的參考圖），圖存在 `C:\Users\NICK\.codex\generated_images\`。用法和提示詞範例見 `Boss/PROMPTS.md` 的 DuelMelee 一節。**每張圖都算使用者自己帳號的額度**（不再用全隊的），Codex 會自己重畫一次（多用一張），提示詞要加「只畫一次」。換帳號的方法：背景跑 `codex login` → 瀏覽器登入新帳號（頁面停在舊帳號就用無痕視窗開它印出的網址）；確認：`codex login status`，帳號和方案從 `~/.codex/auth.json` 的 id_token 解出 email、`chatgpt_plan_type`（只印這兩個，不印金鑰）
- Unity 紀錄檔：`Logs/Editor.log`（專案內）。Claude 可用 PowerShell `PrintWindow` 擷取 Unity 視窗到 scratchpad 看狀況（使用者同意過）。
- 同層 `../practice` 是使用者的**練習專案**（不在 Git 裡），做 bossgame 時不要動。

## 專案結構與共用約定
- 自己的東西都放 `Assets/_Game/`：`Core/`、`Player/`、`Weapons/`、`Boss/`、`UI/`、`Scenes/`（正式場景只有 D 改）、`Scenes/Test/Test_X.unity`（各自測試場景）、`Art/`、`Audio/`。空資料夾用 `.gitkeep` 保留。
- `Core/` 共用程式（D 負責）：
  - `DamageInfo`（amount, source, canBeParried）
  - `IDamageable.TakeDamage(DamageInfo)`：會受傷的東西實作
  - `IParryable.OnParried(GameObject parrier)`：可被彈刀的攻擊實作；`DamageInfo.source` 要設成實作它的物件
  - `GameEvents`：static events（PlayerDamageDealt、PlayerParried、PlayerHealthChanged、BossHealthChanged、BossPhaseChanged、PlayerDied、BossDied、UltimateChargeChanged），用 `RaiseXxx()` 發出
- 彈刀流程：子彈打到玩家 → `PlayerHealth.TakeDamage` → 彈刀窗口開著且 `canBeParried` → `PlayerParry.OnParrySuccess` → 呼叫 `source` 的 `OnParried(玩家)`。**沒有彈刀判定盒**。
- D 的整合說明：`Assets/_Game/UI/INTEGRATION_D.md`、`UI/TEAM_STATUS_2026-11-10.md`。

## 玩家（A）
### 程式
- `PlayerController`：移動、跳躍、coyote time、jump buffer、`FacingDirection`（1 右／-1 左，翻轉根物件 localScale.x）。左右鍵同按時**後按的優先**。遊戲中自動關閉輸入法（`disableImeWhilePlaying`）。真的起跳時發出 `Jumped` 事件（動畫用）。往下掉時重力 × `fallGravityMultiplier`；**頂點懸停**（11-11 加）：真的起跳（`airborneFromJump`）、沒短跳（`!jumpWasCut`）、`|vy| < jumpHangSpeedThreshold` 時重力 × `jumpHangGravityMultiplier`，優先於下落加重。都用加速度做，**不改 `gravityScale`**，因為 `PlayerDash` 會存／設 0／還原重力。
- `PlayerDash`（Left Shift／L3 = 共用的 Sprint action，加上自己的 `gamepadDashAction` ○；無敵幀；**12-03 起可以連續衝刺**（使用者「dash 之後會有短暫的僵直，要能連續衝刺」）：冷卻 0.5 → 0、衝刺中按的會記住並直接接下一下（`dashQueued`，整段 `IsDashing` 都是 true、中間不停）、還不能衝時先按的保留 `dashBuffer` 0.15 秒、衝完不再把速度歸零（直接換成跑步速度）、連衝往反方向會轉身（`PlayerController.Face`）。**使用者決定：每一下都無敵（一直連衝就一直無敵）、空中也無限連衝（`maxAirDashes` -1，可以一直橫著飛）**，Claude 有先說明這兩個的影響；`IsInvincible` 改成用計時器算）、`PlayerParry`（滑鼠右鍵＋搖桿 L1，彈刀窗口、揮空硬直；**連續彈刀**（12-01 D 加，`189b1d6`：`chainAfterSuccess`、`chainBuffer`、`ParryCount`，見隊友狀態）；**揮空硬直中可以轉向**（12-01 使用者「彈刀時也要能轉向」：`PlayerController.CanTurnWhileLocked`，只有這個硬直會打開，衝刺、B 的攻擊中維持原方向）；**12-01 拿掉測試用的青色變色**：`Player.prefab` 的 `spriteToFlash` 清空、`parryColor` 改白。以前彈刀時角色乘上青色 → 紅色被吃掉看起來變綠；拿打刀時 B 的彈刀動畫會藏起原圖，只有動畫比彈刀窗口早結束時才露出來，所以使用者說「有時候」變綠）、`PlayerHealth`（衝刺無敵 → 彈刀 → 受傷無敵 → 扣血，死亡停用操作；**12-07 D 改**：受傷無敵中，同一輪連射（`DamageInfo.burst` 相同）的後幾發照樣扣血；12-14 加 `IsHurtInvincible`＝受傷無敵中，Boss 的投技不抓剛被打到的玩家；`Die` 先放開被投技抓住的玩家、再發死亡事件；`CancelHurtFlash` 停掉受傷閃紅）。`PlayerGrabbed`（12-14，Boss 二階段的投技抓住玩家時才加上去、放開就刪掉：過場鎖、關物理、暫停 `WeaponMount` 底下的武器程式和 `PlayerAnimator`，Visual 由 Boss 每一格擺；見隊友狀態 12-14 那段）。
- **過場鎖**（12-06，Boss 二階段轉場的過場演出用，見隊友狀態 12-06 那段）：`PlayerController.CinematicLock`。`LockForCinematic(owner)`／`UnlockCinematic(owner)`＝誰鎖誰解，鎖的元件被刪掉就自動解開（Unity 的 null 判斷），不會卡住。鎖住時 `CanMove` 的讀取一律 false（寫入照常記在 `canMove`，衝刺、彈刀、B 的刀不會打架）、左右速度歸零、不讀左右、按跳不算；`PlayerDash` 按衝刺不算、連衝不接下一下。**注意**：`CanMove` 讀到的值不一定等於上次寫入的值，不要寫「先讀 `CanMove` 存起來、之後還原」（過場中讀到 false，還原後就一直不能動）。12-06 查過全專案沒有這種寫法（`BowUltimate` 是「讀到 true 才接手、結束設回 true」，沒問題）
- `PlayerAnimator`：依狀態換圖＋程式動作，**不用 Animator**，動子物件 `Visual`；遊戲執行時也把 `WeaponMount` 移到目前這張圖的手上（見下方「武器跟著手」）。
  - 跳躍 5 段（參考九日／空洞騎士／死亡細胞，**按下立刻離地、不先蹲**）：Takeoff（收到 `Jumped` 後 0.1 秒）→ Jump（上升）→ Apex（|vy| < `apexSpeed`）→ Fall → Land（著地後 0.12 秒）
  - **11-11 使用者覺得換圖感太明顯**（一秒換 6 次圖；蹬地、落地各只 0.1 秒像閃一下；每張 AI 圖的斗篷、辮子方向都不同）→ 加了 `useTakeoffSprite`／`useApexSprite`／`useFallSprite`／`useLandSprite`，**預設都關＝整個空中只用新版 Jump 一張圖**（使用者試過上升 → 下落兩張還是怪，決定只用一張），其他靠拉伸、前傾、落地壓扁。圖都還在，勾起來就恢復。對齊沒問題（scratchpad 疊圖檢查過）
  - 狀態優先序：Death > Dash > Parry > Aim（拉弓，11-17）> 空中（Takeoff > Apex／Jump／Fall）> Land > Run > Idle
  - 缺圖：Takeoff→Jump；沒 Apex 就直接分上升／下落；Fall→Apex→Jump；Land 沒圖就只壓扁；其他→Idle
  - **11-11 使用者決定不要換圖淡化**：`crossfadeDuration` 預設和 Prefab 都改 0（Test_A 的覆寫也拿掉了）。缺 Dash／Parry／Death 圖時，在空中借 Jump、在地上借 Idle（以前一律借 Idle，空中衝刺會突然站直）
  - （淡化功能還在，`crossfadeDuration` > 0 才會作用）換圖**交叉淡化**：遊戲執行時在 Visual 底下建子物件 `Crossfade Ghost`（sortingOrder 11，夾在角色 10 和 B 的武器 12 中間），顯示舊圖並淡掉，顏色跟著主圖。Dash／Parry／Death 和跑步兩張輪流**不淡化**（要立刻看得出來／會糊）
  - 動作：呼吸、跑步彈跳＋前傾＋Run/Run2 交替（`runStepRate` 8）、起跳拉長、空中依速度拉長＋前傾、落地壓扁、衝刺拉長前傾、彈刀放大、死亡往前倒
- 手感預設值：parryWindow 0.2、whiffStun 0.3、dash 速度 20／時間 0.15／無敵 0.2／冷卻 0（12-03 以前 0.5）／空中次數 -1＝無限（以前 1）／dashBuffer 0.15、受傷無敵 0.6、jumpForce 14、gravityScale 3、fallGravityMultiplier 1.5、jumpHangGravityMultiplier 0.5、jumpHangSpeedThreshold 1、apexSpeed 2.5、maxHealth 100。
- **`Player/REFERENCES.md`**：看過的參考影片重點（2026-11-11：B 站「以空洞骑士为例 跳跃系统全解锁」= 平台跳躍 14 技巧）＋「我們有沒有做」＋可以加的功能（頂點懸停、下落速度上限、灰塵粒子）。看參考影片的方法：yt-dlp 下載 → ffmpeg 拆圖（**不要用背景截螢幕，會被 Windows Defender 當惡意程式擋**）。使用者 11-11 同意安裝了 winget 的 yt-dlp（附帶 Deno、yt-dlp.FFmpeg）和 Gyan.FFmpeg，路徑在 `%LOCALAPPDATA%\Microsoft\WinGet\Packages\`（目前 shell 的 PATH 可能還沒更新，要用完整路徑）。
- **`Player/TUNING.md`**：給使用者看的「可以調的數值表」（每個 Inspector 欄位、現在的值、調大調小的效果、怎麼改在 Prefab 上）。**新增或改了欄位、預設值時要一起更新。**

### Player.prefab 結構
```
Player（scale 1；Rigidbody2D、BoxCollider2D 0.8×1.2、PlayerController/Dash/Parry/Health/Animator）
  ├ Visual（SpriteRenderer，sortingOrder 10，腳底對齊碰撞框底 y = -0.6）
  └ WeaponMount（0.65, 0.2，scale 1；B 的武器掛這裡）
```
- **2026-11-11 B 的決定：武器平常漂浮在角色身後，攻擊時才顯現（參考《鳴潮》）。武器的動畫（漂浮、跟隨、顯現、攻擊、刀光）全部由 B 做。** A 只提供 `WeaponMount`（固定 0.65, 0.2、跟著角色翻面）；B 需要的話，可以把 `HandPixels` 量好的每張圖手的位置給他。下面的「腰間／手」功能保持**關閉**，B 確定用不到再刪。漂浮預覽：`下載/刀預覽_漂浮在身後.png`（scratchpad `preview_sword.ps1 -Mode float`）。**這是 B 的工作，A 不用替他規劃或追問細節**（使用者 11-11 指示）。
- （較早，**預設關閉、B 改成漂浮後用不到**）武器掛點跟著腰間／手：PlayerAnimator.weaponFollowsBody（預設 false，關閉時 WeaponMount 每格回到 Prefab 位置）、WeaponInHand、waistPoints／handPoints（位置表在 WandererSpriteSetup.cs 的 WaistPixels／HandPixels，像素、左上原點、key = 檔名結尾；角度 0 = 刀尖朝上、負 = 往前倒）。確定沒用可刪。HandPixels 仍照常量（B 要手的位置時可以給）。
  - **Prefab 上存的 WeaponMount 一定維持 (0.65, 0.2)**：D 的 Core/Editor/DIntegrationTools.cs 在編輯器檢查這個值，不對會丟例外；D 的執行中測試只檢查掛點在面向那一側、lossyScale 大小 1。
- 換圖只改 `Visual`，**不要拉伸根物件**。D 已把這個 Prefab 接進 Main／Test_D（保留 Prefab 連結）。

### 美術：流浪女劍客（ChatGPT 生圖）
- 造型：灰斗篷、兜帽、長辮子、暗紅圍巾、空手（武器由 B 掛）。風格配合 D 的手繪水粉背景。
- 提示詞與 AI 素材來源紀錄：`Player/Art/Wanderer/PROMPTS.md`。
- 每個動作一張關鍵姿勢，檔名 `Wanderer_<動作>.png`（Idle、Run、Run2、Takeoff、Jump、Apex、Fall、Land、Dash、Parry、Death、Shoot）。
- **新圖的檢查清單**（11-17 累積）：透明 → **亮度**跟 Idle（79）／Run（85）差不多（太亮就每個通道乘倍率調暗，見 Jump）→ **臉的大小**（眼睛到下巴約 70 像素，被畫小就填 `PoseScale`，見 Shoot）→ 最上面那段有沒有比兜帽高的東西（弓尖、辮子 → 填 `HeadCenterXOverride`，見 Shoot、Dash）→ 在 scratchpad 用跟遊戲一樣的 PPU／pivot 疊圖模擬，確認大小、頭的位置、程式的傾斜拉伸效果
- 匯入流程：使用者把圖下載到「下載」→ Claude 檢查透明（PNG color type 6、四角 alpha 0）→ 比對頭的大小（兜帽寬度跟其他張差不多）→ **複製**到 `Player/Art/Wanderer/` 並改名 → **Claude 量前手的像素位置、加進 `HandPixels`**（給 B 備用；用 scratchpad 的 `tools/mark_hands.ps1` 在手上畫十字、裁切拼圖檢查；腳本裡的座標表要跟著改）。**不用再量腰**（腰間功能已不會用）→ 使用者**先點一下 Unity 讓它讀完（產生 .meta）** → 選單 **BossGame → A → 整理角色圖並套用到玩家** → Test_A 試玩。
- 整理工具 `Player/Editor/WandererSpriteSetup.cs`：Pivot x 用**頭部中心**（角色最上面 12%）；y 地上姿勢用最低點（腳底），**空中姿勢（Jump／Apex／Fall）用頭頂對齊站立時的頭頂**（空中最低點常是斗篷尖）；用 Idle 身高算共用 PPU（身高 1.5 單位）；依檔名結尾自動放進 `PlayerAnimator`。改了對齊規則或加新圖後要重按選單。
- AI 生圖經驗：要「左右腳對調」會失敗，改要 **passing pose（收腳姿勢）** 才成功；換姿勢時上傳站立圖當參考，在同一個對話裡畫最一致。

| 圖 | 狀態 | 下載資料夾原檔 |
|---|---|---|
| Idle | ✅ | 灰袍紅巾側身遊俠.png |
| Run | ✅ | 奔跑中的荒野斗篷旅者.png |
| Run2 | ✅ | 奔襲中的流浪女劍士.png |
| Jump | ✅ **11-11 換新版**（手 890,482 / -140）：舊版抱膝跳外形差太多，使用者覺得怪；Play 中把 Jump Sprite 換成 Fall 試過「**好很多**」→ 重生「普通跳躍、腳微彎」（PROMPTS.md 步驟 5），已覆蓋 `Wanderer_Jump.png`（舊版在 commit 316d0bc）。疊圖檢查跟 Fall 外形很接近。使用者已按整理選單（pivot 0.5559, -0.0136）。**現在整個空中只用這張**（`useFallSprite` 關）。**11-17 調暗**：使用者覺得跳起來變亮，量到亮度 105（Idle 79、Run 85、Run2 92）→ RGB 各乘 0.795／0.827／0.807 對齊 Idle＋Run＋Run2 平均（亮度 85），透明度不變所以 pivot 不用重算。量亮度／調色的腳本換對話就沒了：做法是 alpha > 200 的像素取平均，再每個通道乘倍率 | 躍起的流浪女劍士.png（新版，調暗前的原檔）、躍起的披風女劍士.png（舊） |
| Fall | ✅（斗篷往下垂、沒往上飄，可接受） | 墜落中的流浪女劍士.png |
| Land | ✅（手 935,650 / -120、腰 760,655 / 105） | 落地蹲姿的遊俠劍士.png |
| Takeoff | ✅（手 830,322 / -30）。使用者自己重生、覺得比較好的版本（透明背景）；第一版「躍起瞬間的披風旅者.png」是白底、Claude 去背過，已被取代 | 躍起瞬間的旅者少女.png |
| Apex | ✅（手 960,597 / -120） | 凌空跃起的女剑客.png |
| Parry | **11-17 確定由 B 做彈刀動畫**（11-11 暫定 → 11-17 中途一度說要收回給 A → 同天改回給 B 定案）。A 的彈刀判定（`PlayerParry`）不變；B 可讀 `PlayerParry.IsParrying`／`GameEvents.PlayerParried`。B 若生了彈刀圖要給 A 接進 `PlayerAnimator.parrySprite`，或要手的位置，再配合。A 收回那段時間留下的東西（**給 B 參考，不強制，A 不用替他規劃**）：PROMPTS.md 步驟 7 的打刀／大劍彈刀提示詞；A 電腦「下載」裡的 `參考圖_Uchigatana.png`、`參考圖_Greatsword.png`；當時想的做法是刀畫進圖裡、兩把各一張，依 `EquippedWeapon.displayName`（UCHIGATANA／GREATSWORD）選圖，彈刀時藏起漂浮武器 | |
| Dash | ✅ **11-17 已複製進專案**（使用者弓做完有空就生了）：透明、亮度 81.5 不用調、臉的大小跟 Idle 一樣不用放大；辮子跟兜帽一樣高 → `HeadCenterXOverride` 1060；手 (440, 625) / 100。scratchpad 模擬：程式的衝刺前傾 10° 會讓後腳浮起來 → `dashLeanAngle` 改 0（Prefab 和預設值），拉長 15% 保留。使用者已按整理選單、試過回報 OK | 疾行中的荒原斗士.png |
| Death | 可砍（現在站立圖往前倒 85° 堪用）；美術週有空再生（PROMPTS.md 還沒有這張的 `<POSE>`，要新寫） | |
| Shoot | ✅ **11-17 已複製進專案**（拉弓姿勢、弓畫在圖裡、沒有箭，PROMPTS.md 步驟 6）。亮度 85.8 不用調；角色被畫小（約 86%）→ `WandererSpriteSetup.PoseScale` 放大 1.16；弓尖比兜帽高 → `HeadCenterXOverride` 540；搭箭 `ShootNockPixels` (573, 340)。scratchpad 模擬過：大小、頭的位置跟 Idle 對得上，箭架在握弓的手上 → 箭長改 0.8。另修 `BowWeapon` 箭的拉動方向（剛拉時在前、拉滿時箭尾在手上）。使用者已按整理選單、試射回報「還行」。**11-17 箭加重力功能**（使用者問「箭是不是要有重力」），但**使用者決定先設 0（直線）**，程式預設和 Prefab 都是 0；想要時改 `BowWeapon.arrowGravity`（建議 5（Arrow 是 Kinematic，在 `FixedUpdate` 自己加速並把箭頭轉向飛行方向；0 = 直線），弱箭約 11 單位落地、拉滿約 20 單位 → 蓄力也等於射程 | 全副武裝的荒野弓手.png |
| Hurt（可選） | 想做「受傷姿勢」時再生，`PlayerAnimator` 也要加狀態 | |

### 走廊練習室（A，2026-12-15）
- 使用者希望從選武器走廊往左進房試武器與大招，並能按按鈕，讓木樁發射打中不扣血的黃彈、紅彈。A 的 `PlayerController.Start` 只在正式走廊接上 `Player/CorridorPracticeRoom.cs`，不改隊友的場景、核心、HUD、選武器、Boss 子彈檔案。練習室使用走廊的地板、牆與鏡像調色的背景，在走廊左方 32 格，開戰仍由 GameFlow 換場、重設快照。
- `Main` 選好武器後往左走，藍光門進練習室。房內往右走到黃光門回武器台，可換武器再進去。進房暫停走廊選武器元件，保留玩家與武器，回程再開。暫停直接回標題也會還原鏡頭。空手只顯示先選武器的提示。
- **12-15 下午 Claude：木樁改成砲台＋一鍵充能**（使用者：「訓練台要加個按鍵可以一鍵充能，然後木樁改成砲台」，砲台圖是使用者自己用 ChatGPT 生的）。`PracticeDummy.cs` 改名改寫成 `Player/PracticeTurret.cs`（`.meta` 一起改名、GUID 不變；沒有 Prefab／場景引用，執行時 AddComponent）
- `PracticeTurret`：`IDamageable` 和 Kinematic 觸發框，不會死，受擊左右震、閃亮、顯示單次傷害。間隔達 3 秒後下一擊重新統計命中數與總傷害。大招由原武器累積，避免重複計算
  - 會轉向玩家那一側：美術子物件 `Turret Art` 的 scale.x 用 0.2 秒從 1 翻到 -1（像轉盤），玩家離砲台中間 0.35 以內不轉；判定框跟著砲管那側偏移（從底座中間算：後 0.7、前 1.05、高 1.55，尖頂不算）
  - 轉向中先不開火：預警的光收起來，轉好後在新的砲口從頭亮 0.35 秒（玩家一直穿過砲台的話就一直不開火）
- 右上角按 `START FIRE` 或 F／手把 △，0.6 秒後先發黃彈，接著每 1.5 秒交替黃、紅彈，朝玩家所在側水平飛行。開火前 0.35 秒砲口亮下一發的顏色（黃＝可以彈、紅＝不能彈），開火有閃光和後座；子彈從砲口出來（離地約 1.11，跟 Boss 的子彈一樣高）。沿用 `BossBullet.Spawn`，傷害 0、速度 9，可練彈刀／格擋／閃避。命中仍有受擊回饋。再按一次 `STOP FIRE` 或 F／△、離開練習室時清掉練習彈與特效。只在練習室使用，沒有改正式戰鬥傷害
  - 砲口的光借 A 的 `BowUltimate/BowUlt_Glow` 和 `BowUltimateFx.SpriteMaterial`（URP Sprite-Unlit-Default，不受 2D 燈光影響；Main 有 2D 燈光，主角和砲台本體用的 `Sprite-Lit-Default` 會受光）
  - **黃彈被彈回來打到砲台會碎成新月**、砲台震一下（不算命中、不算傷害；`PracticeTurret.CatchReturnedShots`）。原因：C 的 `BossBullet` 被彈回後只會打原本的 Boss，練習彈沒有 Boss，不收掉會直接穿過砲台和牆。碎掉的特效借 D 的 `BossBulletMoonfire.Break()`（`internal`），**D 改名前要先跟 A 講**
- **一鍵充能**：射擊鍵正下方的 `CHARGE SUPER [ U / L2 ]` 按鈕、鍵盤 U（跟 Test_A 的「大招條加滿」同一個鍵）、手把 L2（遊戲裡原本沒有用途）
  - 做法：`GameEvents.RaisePlayerDamageDealt(大招條上限)`，走武器平常累積的同一條路，弓、打刀、大劍各自把自己的大招條加滿再通知 HUD，**沒改 B 的檔案**；施放大招中武器本來就不收，按了沒反應
  - 大招條滿了按鈕變金色 `SUPER READY`、不能按。只在練習室裡、沒在換房淡入淡出、沒暫停時有用；開戰時 GameFlow 會歸零，不會帶進 Boss 戰。成功加滿時播 `SoundManager.PlayClick`
- `Player/PracticeRoomHud.cs` 使用 `BossGame Canvas/HUD` 與 `Arena Gate Prompt`，D 改名時需同步調整。點房裡的按鈕（射擊、充能）時，房間元件在 B 的武器讀取左鍵前呼叫 `Player/Attack.Reset()`，避免按鈕也觸發攻擊，沒有改共用按鍵；只在攻擊鍵是這一下才按下去時（`WasPressedThisFrame`）才清，手把 R1／鍵盤 Enter 早就按著在拉弓時不清（不然箭會被提早放掉）。房內右門的字在 LateUpdate 更新成 THE ARMORY，驗證要等該格畫完。按鈕位置（右上角錨點）：射擊 (-252, -77)、充能 (-252, -139)，都是 244×52；右上角的暫停圖章在 x -110～-34，不會疊到
- 砲台圖：使用者 12-15 用 ChatGPT 生的（「下載」的 `ChatGPT Image Dec 15, 2026, 03_52_50 PM.png`，1374×1145，真的透明、亮度 85.3，跟主角差不多）。Claude 清掉透明度 < 32 的雜點、裁切、2×2 平均縮成一半（先乘透明度再平均）→ `Resources/PracticeTurret.png`（632×568；原圖砲台約 1120 像素高，遊戲裡 1080p 只有約 135 像素，縮一半邊緣比較不會閃）
  - 量的位置（新圖像素、左上原點）：尖頂 y 3、底座底 y 562、底座中間 x 255、砲口中心 (624, 198)，寫在 `PracticeTurret` 最上面的常數，**換圖要重量**。遊戲裡含尖頂高 1.7 單位、顏色乘 0.88（被打時閃回原色）
  - 疊圖預覽（背景 `UI/Art/HandPainted/ArmoryCorridor.png` 翻面、乘 (.48, .59, .64)，鏡頭 orthographic size 6.8）確認過大小跟主角差不多、在偏藍的石牆上看得清楚
  - Claude 原本請 Codex 畫（提示詞在 `codex-art/_prompt_turret.txt`），但 Codex 回報額度到上限（16:00 恢復），沒畫成、沒用掉額度；之後使用者自己傳了這張圖
- **Codex 審查 7 項（中 4、低 3），採用 4、不採用 3**，改完命令列編譯 0 錯誤（警告還是那 25 個，都在 B、C、D 的檔案），沒有送第二輪：
  - 採用（中）：玩家在開火前一刻穿過砲台，預警的光亮在舊的那邊、子彈從另一邊出來 → 轉向中先不開火、轉好後從頭預警
  - 採用（中）：按著手把 R1／鍵盤 Enter 拉弓時用滑鼠點房裡的按鈕，`Attack.Reset()` 會把弓提早放掉 → 只在攻擊鍵是這一下才按下去時才清
  - 採用（中）：彈回去的黃彈穿過砲台和牆 → 在 A 的砲台這邊收掉（Codex 建議改 C 的 `BossBullet`，沒改）
  - 採用（低）：開火那一格掉幀很嚴重時閃光整個看不到 → 計時先往前推再開火
  - 不採用（中）：觸控螢幕點按鈕會順便揮刀。這是 PC 遊戲（滑鼠鍵盤、手把），D 的選單也沒處理觸控
  - 不採用（低）：施放大招中（大招條已經扣成 0）充能按鈕看起來可以按，按了沒反應。不會出錯，施放完再按就好；要準確判斷得讀 B 的打刀、大劍內部狀態
  - 不採用（低，**C 的檔案，沒改**）：`BossBullet.lastFireTime`（避免三連發爆音的計時）是 static，Domain Reload 關著時會留到下一次 Play，新的一次 Play 前 N 秒（N＝上一次最後開火的秒數）**子彈發射音都不會響**。正式 Boss 戰也一樣，只在編輯器（出 Build 不會）。要修是在 `BossBullet.cs` 加 `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` 把它設回 -100，要先問 C
- （舊的）木樁圖為內建 imagegen 一次生成，透明原圖在 `Assets/_Game/Player/Resources/PracticeDummy.png`，**12-15 下午起沒在用了**（Resources 裡的檔案一定會被打包進 Build），要不要刪等使用者決定。完整提示詞如下。
  > 只畫一次。用途是原創 2D 橫向動作遊戲的單張透明去背 sprite。畫一尊古老練功木樁，單一物件，完全正面平視，整體直立，厚實的直木柱、較窄的圓木頭、短而粗的橫木雙臂、結實對稱的木架底座，底邊水平。用麻繩緊密纏繞軀幹，胸前有醒目的圓形稻草靶心，兩圈褪色象牙白與暗朱紅的同心圓，中間是大紅點。肩上綁兩條短暗紅破布，古銅色鐵箍、舊刀痕與琥珀木紋。輪廓簡潔，寬度是高度的約 70%，遊戲中縮到 150 像素仍然清楚。手繪歐洲中古奇幻，細膩不透明水粉筆觸，深褐色輪廓、左上暖金柔光，背光側暗而帶冷色，低飽和度，適合昏暗橄欖灰石拱廊。直幅，主體置中佔畫面高度 90%，全身完整，四周透明邊距。不畫背景、不畫地面與投影，無人物、無臉孔、無文字、無介面、無武器，真正透明背景。

### 測試工具（都在 `Player/`）
- `Testing/TestShooter`（扇形彈幕：`bulletsPerShot` 3、`spreadAngle` 30、`fireInterval` 1）、`Testing/TestProjectile`（黃色可彈、紅色不可彈）。
- `Testing/TestAHelper`：只在 Test_A 自動出現，左上角顯示血量、死亡 1.5 秒後自動重來、**按 T 重來**（12-03 從 R 改成 T：R 是大招鍵；重來時也會清掉大招條等 `GameEvents` 的快照）；**按 U：弓的大招條直接加滿**、左上角顯示大招條（12-03 加，Test_A 沒有 D 的 HUD）；**按 B 叫出 C 的 Boss**（11-17 加；**12-01 改成編輯器裡叫出 C 的正式 `Boss.prefab`（有動畫），位置 (5, -1.7)**，找不到才用紅色方塊＋C 的 `BossController`；會關掉射擊台；12-13 起也在地板兩端（x = ±10）加看不見的牆，Boss 才不會後跳、脫身到地板外面；左上角顯示 Boss 血量）；**按 2：Boss 直接扣到剩一半血進二階段**（12-01 加，測近戰新招用）；**按 3：Boss 馬上跳砍**（12-01 加，看新的跳砍動畫；呼叫 `BossController.ForceAttack`，進二階段的紅光演出中按沒反應）；**按 4／5／6：Boss 馬上突進斬／近身快斬／後跳**（12-03 舊招加回二階段時加的；二階段拿著劍時是新姿勢，一階段是舊圖）；**按 7／8／9：D 的上挑斬／拱門落劍／銀線**（12-03 加，呼叫 D 的 `PreviewRisingCut` 等，只在二階段 Boss 站著待機時有反應）；**按 1：Boss 馬上放雷射**（原本的狙擊，一、二階段都可以）、**按 G／H：Boss 馬上翻身倒射／炸地騰躍**（12-13 加，被逼到牆邊時的脫身招式；12-14 起二階段也有，二階段的 H＝裂地騰躍＋投技；12-14 下午起一階段的 H 也是裂地騰躍＋投技（裂隙短，手掌左右各 3 格）；進二階段的轉場中按沒反應，見隊友狀態 12-13、12-14 那三段）、**按 0：換難度** Easy → Normal → Hard → Hell（12-04 加，Test_A 沒有標題畫面；左上角顯示目前難度）；**按 I：無敵開關**（12-01 使用者說「很難測試」加的：不改 `PlayerHealth`，被打到照常判定，TestAHelper 發現少血就補滿、左上角顯示「被打到了 -25」，看得出有沒有躲掉）。**11-20 加「手把測試」**：左上角顯示 Unity 讀到的手把（型號、是不是被當成「一般搖桿」）、剛按的手把鍵（PS 名稱）、彈刀按鍵實際對應到哪些鍵；按 L1 時記錄彈刀有沒有收到。Console／`Logs/Editor.log` 都有「[手把測試]」開頭的紀錄，Claude 用 `Select-String '\[手把測試\]'` 讀，不用使用者描述。**△ 或鍵盤 Q：收起／拿出弓**（Test_A 的角色手上有弓，拿弓不能彈刀；要測彈刀先收起）。
- **11-17：`Player.prefab` 根物件加了 Tag「Player」**。C 的 `BossController` 用 `FindGameObjectWithTag("Player")` 找玩家；以前只有 D 在 Main／Test_D 的場景覆寫裡補 Tag，Test_A 沒有 → Boss 找不到玩家。
- **測弓打真 Boss 用 Test_A 按 B**：`Main`、`Test_D` 有選武器但 `bossPrefab` 都是空的（C 的 Prefab 還沒進來，進不了戰鬥）。等 C 交 Prefab、D 接進 Main 後，才能在 Main 完整打一場。
- `Editor/TestSceneBuilder`：選單 **BossGame → A → 建立 Test_A 測試場景**。
- 跟 C 的真 Boss 試打（不拿武器）：開 Test_D → Play → 進走廊 → 進場 → 右上 TEST TOOLS → C BOSS（Test_D 是 D 的場景，離開時按 **Don't Save**）。**拿弓打 Boss 用 Test_A 按 B**。
- **D 的試玩選單**（12-01 起，Main／Test_D 的 Play 中）：上方 **BossGame → D 試玩（Play 中）**：拿打刀／拿弓直接進戰鬥、Boss 扣 12／24 血、Boss 直接打倒（看勝利舞）、讓 Boss 射扇形彈、**讓 Boss 連射 3 發（全黃、測連續彈刀）**、玩家不會死（開／關）、彈刀成功特效、玩家被打中 10 血、自動測連續彈刀。「Boss 扣血」不會累積大招（大招要真的砍）。點選單時 Game 視窗會失去焦點，選完再點一下 Game 畫面

## 弓（A，11-11 起；11-17 完成第一版並上傳）
- 計畫檔：`~/.claude/plans/wobbly-pondering-wand.md`。檔案都在 `Assets/_Game/Weapons/Bow/`：`BowWeapon.cs`（掛在 `Bow.prefab`）、`Arrow.cs`（程式生成的箭）、`Arrow.png`、`Testing/TestTargetDummy.cs`（靶子）、`Editor/BowTestSetup.cs`（選單 **BossGame → A → 在 Test_A 放弓和靶子**）
- **使用者決定的玩法**：
  - **不漂浮、只在射箭時出現**：角色換成拉弓圖 `Wanderer_Shoot.png`（弓畫在圖裡、**沒有箭**），搭在弦上的箭由 `BowWeapon` 畫在 Visual 底下（剛拉時在前、越拉越後、拉滿時箭尾在手上，拉滿時箭變亮放大）
  - **按住左鍵（Player/Attack）蓄力、放開射**：點一下弱箭 5 傷害／箭速 16，拉滿 0.8 秒強箭 20／30；拉弓時移速 ×0.4（`PlayerController.SpeedMultiplier`）；射完冷卻 0.25 秒、拉弓姿勢再留 0.12 秒；放箭有後座（`PlayerAnimator.PlayShotRecoil`）
  - **往面向的方向水平射**；箭長 0.8；**重力先設 0**（`arrowGravity`，功能做好了，5 左右會有拋物線）
  - **拿弓不能彈刀**：`PlayerParry.AllowParry`（不用 `enabled`，因為 D 的暫停會開關它），`BowWeapon.OnEnable` 設 false、`OnDisable` 設回 true
  - 拉弓中衝刺、硬直、死亡會取消；剛按下時滑鼠在 UI 上不會開始拉
- 箭打到 `IDamageable` → `TakeDamage`＋`GameEvents.RaisePlayerDamageDealt`（Boss 自己不發，大招靠這個累積）；穿過子彈（`IParryable`）和別的箭；撞地插住 1 秒；最多飛 3 秒
- **12-01 箭加拖尾**（使用者說箭不明顯）：`Arrow.AddTrail`（TrailRenderer 掛在箭尾的子物件，材質用箭的 SpriteRenderer 的 sharedMaterial，出 Build 一定有；命中時拖尾脫離箭、留在原地淡掉）；`BowWeapon` 的「箭的拖尾」欄位：淡藍白（**刻意避開 Boss 子彈的紅、黃**），拉越滿越長、越粗、越亮（時間 0.08→0.12、寬 0.05→0.12、亮度 ×0.6→1）。`TUNING.md` 已更新
- `Bow.prefab`：B 的 `EquippedWeapon` **保留但取消勾選**（不會漂浮，但走廊還讀得到 displayName「BOW」）；原本的 Visual 弓圖關掉（B 的武器台展示仍會用它的 sprite）
- 數值表在 `Player/TUNING.md` 的「Bow Weapon」一節
- **弓的大招「幻想崩壞箭」（12-03 A 做，使用者決定自己接；靈感 Fate 英靈衛宮的幻想崩壞）**。計畫檔 `~/.claude/plans/boss-snappy-mitten-of-0ae0f096-a38e-48e2-9fb4-b1f8d6384b05.md`。檔案：`Weapons/Bow/BowUltimate.cs`（`BowUltimateSettings` 數值＋大招本體）、`UltimateArrow.cs`（射出去的箭）、`BowUltimateFx.cs`（程式畫的特效、程式產生的聲音）；`BowWeapon.Awake` 在執行時加上 `BowUltimate`（**沒改 `Bow.prefab`**），數值在 Bow Weapon 的 **Ultimate** 欄位（`TUNING.md` 有表）
  - **大招條**：以前拿弓時完全不會累積（只有 B 的打刀會把傷害換成大招條，HUD 一直 `--`）→ 現在弓自己管：射中造成多少傷害就累積多少（1:1，滿 100，拉滿的箭 20 → 5 發），`GameEvents.RaiseUltimateChargeChanged` 發給 D 的 HUD；開新的一場接著用 `GameEvents.UltimateCharge`（D 會先歸零）；大招自己的傷害不累積。D 的自動測試「沒有武器時 `PlayerDamageDealt` 不會變成大招條」不受影響（只有拿弓時才有人接）
  - **按鍵**：鍵盤 R、手把 R2（跟打刀一樣，程式裡建的 `InputAction`，不在共用檔）。條件：條滿、在地上、`CanMove`、沒在衝刺。拉弓到一半也可以放
  - **流程（使用者 12-03 選的：施放中無敵、插進去 0.3 秒自動爆、總傷害 90）**：出現 0.12（螺旋劍一閃、憑空出現在弦上；**12-03 第二輪使用者：「不需要虛影實體，憑空出現也合理」→ 拿掉原本的投影 0.35（光線描外框）＋成形 0.1（淡入）**）→ 拉弓 0.4（劍開始轉）→ 拉滿停頓 0.1 → 放箭（後座、往後退、弦上爆光）→ 收勢 0.25；這 0.87 秒鎖移動＋無敵（`PlayerHealth.ExtraInvincible`，12-03 加）、一般的弓不能拉（`BowWeapon.UltimateCasting`）。箭速 34、最多飛 0.9 秒、雙螺旋拖尾、碰到子彈就打散 → 插進 Boss 扣 20 → 0.3 秒裂開發光 → 爆炸半徑 2.4 扣 70（不打玩家）、清子彈、閃白、震動＋推近、爆炸聲。撞牆／地或飛滿 0.9 秒原地爆
  - **放箭前被打斷（D 的暫停會關掉元件、Test_A 按 Q 收弓、死掉）→ 大招條退還**。不改 `Time.timeScale`（D 的暫停、頓幀、勝利慢動作都靠它）。特效掛在玩家的上一層（Main 的戰鬥場地，重來時一起刪）
  - **劍的樣子（12-03 第二輪，使用者給了參考圖：Fate 的螺旋劍）**：`BowUltimateFx.SwordFrame` 程式畫，400×100 像素＝長 1 單位：金色柄頭（藍寶石）→ 深藍握把（三道金箍）→ 米金色護手（往劍尖彎的兩翼、藍色鑲嵌）→ 銀色螺旋劍身（10 圈、劍尖那邊 2 倍密，亮面＋暗面＋凹槽）。**第三輪（使用者：「投影出來的光太亮，完全看不到螺旋劍」）**：原因是出現時的白光畫在劍前面、劍後面的光暈是亮藍色（跟銀色劍身一樣亮）→ 白光、光環改畫在角色和劍後面（`BaseOrder - 2`）並調淡；光暈改成深藍色 `BowUltimateFx.AuraColor`；劍加深色描邊 `BowUltimateFx.SwordOutline`（8 張圖的外形疊起來往外擴 3 像素）。前後順序：弦上＝光暈 9 → 角色 10 → 描邊 11 → 劍 12；飛行＝光暈 13 → 拖尾 14、15 → 描邊 16 → 劍 17。scratchpad 預覽比對過亮、暗背景都看得清楚。**第四輪（使用者：「變成全黑的」）**：以為是圖被 Unity 清掉 → 改成不會被清、每次 Play 重做，**沒用**。**第五輪（12-03 晚上）**：檢查程式查出畫的時候拿錯圖，當時以為是執行時做圖造成的 → **所有大招的圖改成 PNG**（保留，但不是解法）：`Weapons/Bow/Resources/BowUltimate/`（`BowUlt_Sword_0～7`、`BowUlt_SwordOutline`、`BowUlt_Glow`、`BowUlt_Ring`、`BowUlt_Spark`、`BowUlt_White`；`.meta` 是 Claude 照 Boss 圖的範本寫的：Sprite、PPU 400／64／128／32／4、pivot 正中間、FullRect、不壓縮、沒 mipmap、Bilinear、Clamp），`BowUltimateFx` 用 `Resources.Load<Sprite>` 讀（拿掉了每次 Play 刪掉重做）。**要改劍的樣子：改 `Weapons/Bow/Tools~/build_ultimate_art.ps1` 裡的 `SwordPixel` 重跑**（`& 路徑` 直接執行，不用開 Unity；蓋掉 PNG、`.meta` 不動；劍尖位置改了要一起改 `BowUltimateFx.SwordTipX`）。產生的 PNG 跟原本程式畫的逐像素比對過一樣（最大差 1）。使用者在 Main 試：還是黑。**第六輪（12-03 晚上）**：真正原因是材質——SpriteRenderer 共用舊版 `Sprites/Default`、連在一起畫時會沿用前一個的圖（見「踩過的坑」）→ `BowUltimateFx` 的材質拆成 `SpriteMaterial`（URP `Sprite-Unlit-Default`，`Spawn`、`MakeChildRenderer` 用）和 `TrailMaterial`（`Sprites/Default`，`MakeTrail` 用）→ **使用者在 Main 確認看得到銀色的劍**。8 張螺旋紋位置不同的圖輪流換＝在轉：拉弓時 0→每秒 3 圈、飛行 6 圈、插進 Boss 後 12 圈（在鑽）。`BowUltimate.Start` 先 `WarmUp` 讀好圖、做好聲音
  - 子彈判斷照 `Arrow`：有 `IParryable`、沒有 `IDamageable`，**而且不在 `BossController` 底下**（Boss 的刀砍來源 `BossSlashAttack` 是 Boss 的子物件，不能刪）
  - 材質 `Sprites/Default`（Always Included，Build 安全）；聲音有 D 的 `SoundManager` 就走 `SoundManager.Play(clip)`（吃音量設定），Test_A 自己播
- **12-07 照參考影片重做大招的演出**（使用者「截圖這段影片再重做一次弓的大招，想要畫圖就用 Codex」，YouTube `mJEHsbFDrT0`；截圖在「下載\弓大招參考_mJEHsbFDrT0\」sheet_01～10）。**玩法不變**：無敵、插進去 0.3 秒自動爆、總傷害 90、R／R2、放箭前被打斷退還、不改 `Time.timeScale`。只借演出順序和鏡頭；給 Codex 的提示詞沒寫作品、角色、招式的名字。**使用者 12-07 下午在 Unity 試過**（「試過了」、要上傳；紀錄檔 0 錯誤，新圖、shader 匯入正常）
  - 流程（影片 → 遊戲的對照表在 `Weapons/Bow/PROMPTS.md`）：
    1. 按下：暗場＋鏡頭推近（新檔 `BowUltimateStage.cs`：跟著鏡頭的黑色暗角 sprite，sortingOrder 3，只蓋背景；每格呼叫 D 的 `CameraShake.Punch` 維持推近，Test_A 沒有）
    2. 聚光 0.35：背後轉動的紅色法陣、光點往手上聚、光球
    3. 成劍 0.25：天上落下紅光，劍從柄頭長出來（`BowUltimateFx.SwordReveal`：`Sprite.Create` 切同一張圖的左邊一段）
    4. 拉弓化箭 0.4：劍拉長變細（`arrowThickness`）
    5. 拉滿 0.2：星芒、紅色電光（LineRenderer）、劍尖前面側面的法陣
    6. 放箭：鏡頭彈回、暗場交給箭；收勢 0.25。**按下到能動 0.87 → 1.45 秒**
    7. 箭：劍尖白光、細長白線、一路留下漩渦環 → 插進 Boss：命中的光＋天上一道光照下來 → 爆炸：光柱、Codex 的 6 格火球、餘燼（畫面是傷害範圍的 `explosionVisualScale` 1.5 倍）→ 暗場亮回來
  - 欄位：拿掉 `appearTime`、`holdTime`；新增 `gatherTime`、`forgeTime`、`fullDrawTime`、`castDarkness`、`castZoom`、`swordLength`、`arrowThickness`、`castColor`、`explosionVisualScale`、`explosionDuration`。原本的欄位預設值都沒改（避開「改了預設值，Unity 還是舊數字」）。`Bow.prefab` 沒存大招的欄位，用程式預設值。`TUNING.md` 已更新
  - 圖：
    - Codex 畫 2 張：法陣、爆炸 6 格。**用掉使用者帳號 2 張**
    - 原圖在 `Weapons/Bow/Reference~/`，`Tools~/build_ultimate_fx.ps1` 整理成 `Resources/BowUltimate/BowUlt_Sigil.png`、`BowUlt_Burst_0～5.png`
    - 同一個腳本用程式畫 `BowUlt_Star`、`BowUlt_Beam`、`BowUlt_Shade`
    - `.meta` 是腳本照 `BowUlt_Glow.png.meta` 寫的
    - 提示詞、重畫方法在 `Weapons/Bow/PROMPTS.md`
  - **發光的畫法**：
    - 新 shader `Resources/BowUltimate/BowUltimateAdditive.shader`（照 D 的 `MoonlightCut.shader`，Blend One One，黑色＝看不見）
    - **每張貼圖一個材質**（`BowUltimateFx.LightMaterialFor`），避開 12-03 的「畫成別張圖」
    - 黑底的圖讀不到 shader（或顯示卡不支援）時不畫
  - **D 的暫停、勝利舞會把場上的元件關掉**（`GameFlowController.SuspendStage`，時間也停）。Unity 的 `enabled = false` **不會停掉協程**，所以三樣東西各自處理：
    - 特效（`BowUltimateFx`）直接收掉
    - 箭先藏起來、插住後的倒數停住
    - 暗場已經在亮回來就收掉，還在用就先藏起來
    - 不處理的話，大招打死 Boss 時，12 秒的勝利舞會一直定著爆炸的光
  - 命令列編譯 0 錯誤。**Codex 審查 9 項，採用 5 項**：
    - 施放途中出錯照被打斷收拾（`CastRoutine` 包住 `CastSteps`）；箭生出來才算射出去
    - 暫停、勝利舞時暗場和箭的處理
    - 暗場的保險時間照設定算
    - shader 顯示卡不支援時改走備用
    - 換圖時材質一律照應該用的設定
  - **不採用 4 項**：
    - 換武器後延遲的傷害替新武器累積：戰鬥中不能換武器；要改得動 `Core/GameEvents`
    - 程式做的材質在編輯器重新編譯後沒清：只在編輯器、很小，12-03 就這樣
    - 拉弓時間設 0：欄位最小 0.01，最後一格一定拉滿
    - 爆炸一次生約 70 個物件：一次大招一次，12-03 也差不多
  - **Codex 第二輪（只看修正）3 項**：
    - 採用 1 項：箭恢復時只打開暫停時關掉的 Renderer
    - 不採用：箭生到一半出錯的回復機制（`Spawn` 只建物件、指定已讀好的圖，實際上不會出錯）
    - 不採用：插住後 0.3 秒內暫停，裂縫細光會消失（倒數和其他光都會接續，影響很小）
    - 它也確認：在 `OnDisable`／`OnEnable` 裡 `Destroy(gameObject)`，在暫停、離開 Play、換場景、自己時間到都不會出錯（6000.6.6f1 沒實測）
## 給 Claude 的規則
- **使用者是 A 時**：只改 `Assets/_Game/Player/`、`Assets/_Game/Weapons/Bow/`（弓，11-11 起）和 `Scenes/Test/Test_A.unity`。`Weapons/art/Bow.png` 雖然是弓的圖但**留在 B 的資料夾**（B 的 `WeaponSelectionSetup.cs` 讀這個路徑，只當走廊武器台展示圖）。其他人的資料夾一律不改；真的需要時先說明原因，請使用者跟負責人確認（例：C 同意後，A 代刪了 C 的 `BossStandaloneContracts.cs`）。
- 改 Prefab／場景這類 Unity YAML 檔時，**用 PowerShell 精確取代那一行**，不要用 Edit 工具（Edit 會吃掉 `m_Name: ` 這種行尾空格，多出無關的修改，跟隊友合併時可能衝突）。
- Claude 改程式前，先請使用者**停止 Play**（Play 中重新編譯會讓 D 的 HUD 噴 NullReferenceException，見「踩過的坑」）。
- 遵守 `TEAM_RULES.md`；改 `Core/`、`Assets/Settings/`、`ProjectSettings/`、`Packages/`、`.gitignore`、`.github/` 前先提醒要問全隊。
- **例外：手把（控制器）按鍵全權由 A 決定**（11-20 使用者說「控制器全權交給我、鍵鼠才不能改」）：共用 `Assets/Settings/InputSystem_Actions.inputactions` 裡的 `<Gamepad>` 綁定可以直接改，改完在群組通知；**鍵盤、滑鼠的綁定不能改**。
- 新增檔案後要等 Unity 產生 `.meta` 再 commit，兩者一起上傳。不要提交 `.csproj`、`.sln`、`.slnx`、`Library/`。
- `ProjectSettings/SceneTemplateSettings.json`：B 在 11-10 已上傳（內容跟 A 本機相同），現在是 repo 裡的檔案。之後它若在本機出現修改，先不要勾，問全隊。
- **Push 前先列出要勾的檔案與 commit 訊息，經使用者同意。** 使用者在 GitHub Desktop 操作：Commit → Fetch → (Pull) → Push。
- 查看使用者電腦上的東西前，先說明要查什麼（唯讀）；刪除檔案前先問。
- 程式註解用繁體中文，Inspector 欄位加 `[Tooltip]` 中文說明。

## 踩過的坑（遇到時先查這裡）
| 症狀 | 原因與解法 |
|---|---|
| 按 Shift 衝刺後完全不能動 | 使用者電腦只裝微軟注音，Shift 切成中文模式吃掉按鍵。已在程式關閉輸入法；仍發生時按一次 Shift 切回英文 |
| Test_A 角色突然不能動 | 被子彈打死（死亡會停用操作）。現在有 TestAHelper 顯示血量並自動重來 |
| 切到其他視窗時遊戲停住 | Run In Background 關閉，正常現象。切回後先點一下 Game 畫面 |
| Play 中改的數值停止後消失 | Play 模式的修改不會保存。要永久改：停止後**雙擊 Prefab 進去改**並 Ctrl+S |
| 改了數值但正式場景沒變 | 改到場景的覆寫（欄位旁有藍線），只影響那個場景。要改 Prefab |
| Pull 失敗：untracked working tree files would be overwritten | 本機 Unity 自動產生的隊友 `.meta` 擋住隊友上傳的正式版。把本機那些 `.meta` 移到備份，**先不要切回 Unity**，直接 Pull |
| 上傳的圖片沒有 `.meta` | 放進新圖後還沒點 Unity 讓它讀取就 Commit 了。先點 Unity 讀完再上傳 |
| ChatGPT 生的圖是白底（PNG color type 2、四角不透明） | 不用叫使用者重生（重生姿勢會變）。Claude 用 **`Player/Art/Wanderer/Tools~/remove_white_bg.ps1 -InPath <原圖> -OutPath <輸出到 scratchpad> -MinHole 10`**：從邊緣淹掉白底＋去掉被圍住的白塊＋邊緣 color-to-alpha 避免白邊；再放大檢查頭髮、斗篷邊、眼白 |
| 用背景程式連續截整個螢幕 | **會被 Windows Defender 判定為惡意程式擋下**，不要用、也不要想辦法繞過。看影片改用 yt-dlp 下載＋ffmpeg 拆圖 |
| 全專案編譯錯誤 CS0101／CS0111 | 有人重複定義了 `Core/` 的型別（例：C 的範例檔）。找出重複的檔案，請負責人刪除 |
| Unity 跳出「場景在外部被修改」 | Claude 改了場景檔，按 **Reload** |
| Play 中出現 `NullReferenceException … GameHud.RefreshMeters (GameHud.cs:291)` | **Play 中 Claude 改了程式、Unity 中途重新編譯**（Editor.log 在錯誤前有 `Reloading assemblies`），D 的 HUD 在 Awake 建的東西不見了。不是遊戲 bug：停止 Play 再 Play 即可。建議使用者設 **Edit → Preferences → General → Script Changes While Playing → Recompile After Finished Playing**（個人設定，不影響隊友）。Claude 改程式前最好先請使用者停止 Play |
| Shift + 空白鍵讓視窗放大縮小 | Unity 編輯器快捷鍵。全螢幕測試改用 Game 分頁的 **Play Maximized** |
| Unity 出現 Unity Version Control 登入分頁 | 不要登入、不要建 workspace（我們用 GitHub），關掉分頁即可 |
| 遊戲沒聲音（12-01 D 加了音樂音效之後） | **Windows 的預設輸出被 PS5 手把搶走**：DualSense 用 USB 接上時會變成「喇叭 (DualSense Wireless Controller)」並被設成預設，Unity 的聲音從手把的小喇叭出來；電腦的「Speakers (Realtek(R) Audio)」當時還被靜音（50%）。Unity 這邊都正常（Game 視窗沒靜音、`SoundManager` 音量是預設值、Main 有 AudioListener）。解法：工作列喇叭圖示 → 音量滑桿右邊的「>」→ 選 Realtek → 取消靜音。根治：設定 → 系統 → 音效 → 點 DualSense 那個輸出裝置 → 音訊「不允許」（手把按鍵不受影響）。查法：scratchpad 用 Core Audio COM 唯讀列出每個輸出裝置的音量／靜音和各程式的音量（Unity 的 session 顯示 playing 就代表有在播）。注意：`SoundManager` 只在有 `GameFlowController` 的場景（Main、Test_D）才會建立，**Test_A 本來就沒有音樂音效** |
| Console 紅色驚嘆號：`Mismatched state in DefaultScenario, was Stopping but expected Idle`（`Debug:LogAssertion`） | **Unity 編輯器內建的 Play 模式狀態檢查**（堆疊是 `Unity.PlayMode.Editor.DefaultScenario.OnEnable`），不是我們的程式。發生在「Pull 隊友的新程式／Claude 改程式 → Unity 重新編譯、重新載入」的時候剛好停止 Play。不影響遊戲和 Build（12-01 查過：之後沒有任何例外、編譯錯誤）。按 Console 的 **Clear** 即可；如果 ▶ 按了沒反應才需要重開 Unity |
| 隊友在 GitHub 網頁或雲端（Codex／Claude）新增檔案 | 不會有 `.meta`，而且網頁不能傳資料夾。請他們在自己電腦用 Unity 加入再用 GitHub Desktop 上傳 |
| 程式加的 SpriteRenderer 畫出來是**別張圖**（例：螺旋劍變成黑色剪影、柔光變成空心的環） | 12-03 弓的大招「螺旋劍全黑」。**原因：好幾個 SpriteRenderer 共用同一個舊版內建 `Sprites/Default` 材質、畫的順序又連在一起時，後面的會沿用前一個的圖**（這個專案：Unity 6＋URP、SRP Batcher 開著）。證據：劍身量到 (10,17,40)＝「描邊疊兩層」的顏色（劍有畫，但用描邊的圖）；柔光的剖面跟前一個畫的光環一模一樣；排在角色（別種材質）後面第一個畫的就正確。**解法：SpriteRenderer 用 URP 的 `Universal Render Pipeline/2D/Sprite-Unlit-Default`**（遊戲其他 sprite 同一套；`Renderer2D.asset` 的 Default Unlit Material 就是它，出 Build 一定有），見 `BowUltimateFx.SpriteMaterial`。`Sprites/Default` 只拿來做拖尾、粒子（沒有每個物件不同的圖；D 的 `HitFeedback`、C 的子彈拖尾都這樣用，沒問題）。走錯的兩輪：第四輪以為「圖被 Unity 清掉」（加 `DontSave`＋每次 Play 重做），第五輪以為「執行時做的圖」（改成 PNG），都沒用。查法：檢查程式存 Renderer 狀態＋從顯示卡讀出的圖＋當下遊戲截圖，放大量顏色、量剖面 |
| 改了程式裡的預設值（例：Boss 的 `jumpLockTime`），Play 時叫出來的 Boss 還是舊數字 | Unity 重新編譯時會把**記憶體裡載入中的物件**（包括 `Boss.prefab`）的欄位原樣保留，Prefab 檔裡沒寫的欄位就不會換成新預設值。不一定每次發生（看編譯當下 Prefab 有沒有載入）；12-01 第五輪使用者說「感覺跟之前一樣」很可能就是這個。查法：dll 時間晚於改檔、Prefab 沒寫那個欄位，但 Inspector 是舊值。**解法：把數值直接寫進 Prefab 檔**（PowerShell 插入一行；Unity 偵測到檔案改了會重新讀。Prefab 有寫的欄位以 Prefab 為準，之後改這個欄位要改 Prefab），或對 Prefab 按右鍵 → Reimport、或重開 Unity |
| GitHub Desktop 跳出「Untrusted server」（`alive.github.com`、憑證無效） | 12-13 使用者截圖問。**按 Cancel，不要按「Add certificate」**（按了等於信任一張來路不明的憑證）。`alive.github.com` 是 GitHub 的即時通知服務，不是 Fetch／Pull／Push 用的連線。常見原因：電腦時間不對、學校或公共 Wi-Fi 攔截加密連線、防毒軟體的 HTTPS 掃描。先按 Fetch 看能不能正常連；在公共網路先不要 Push。原因還沒查（使用者沒回在哪個網路）。12-13 19:39、21:40 的 Pull 都成功（跟這個警告誰先誰後不確定） |

## 隊友狀態（最後檢查：2026-12-13 晚上：使用者 19:39、21:40 Pull B 的 4 筆（fast-forward 到 `6bab343`），本機跟 GitHub 一致；12-10 的臺座和 `CLAUDE.md` 已上傳 `1372a2b`。12-14 凌晨 Claude 把 12-13 的跳過轉場、一階段脫身招式和 12-14 的二階段脫身招式＋投技（見下面第二段）一起 Commit，用命令列 Push 成功（`3d9d5c4`，40 個檔案；`CLAUDE.md` 補記錄另外再傳一筆 `691a300`）。Push 時 GitHub 上還是 `6bab343`＝到那時隊友沒有新的上傳。12-14 下午的修改（下一段）還沒上傳）
- **12-14 下午 A：投技一、二階段都有、平常也會出；摔地不翻滾、玩家自己爬起來**（使用者：「投技在版邊或平常都使得出來」「然後一階段也要是投技，只是裂隙的範圍變小」「投技摔到地上時，角色會再多翻一次，不用再多翻一次」「然後摔到地板上後角色自己再爬起來，爬起來後boss才繼續攻擊」；命令列編譯 0 錯誤；**使用者還沒試、還沒上傳**）
  - **一階段也是投技**：12-13 的炸地騰躍（腳下爆炸，半徑 1.9、扣 20）拿掉，一、二階段都是裂地騰躍＋投技（程式裡的名字還是 `BossState.BlastJump`）
    - 一階段的裂隙短：從手掌往左右各 3 格（`phase1RiftHalfWidth`，碰到牆就停），紅框也是這個範圍；二階段還是牆到牆
    - 玩家（碰撞框的中間）要在裂隙上面才會掉進去，兩端各內縮 0.1（`RiftEdgeInset`，常數）
    - 一階段多一種躲法：退到紅框外面
    - 一階段手上沒劍（劍還插在地上）：用同一套投技圖（`DuelThrowPoses`，畫的就是同一個角色），劈天空是空手往上劈、沒有拖尾；做完或被打斷時換回 Boss 本體的圖（`DuelSwordRig.EndThrowUnarmed`）
    - 投技扣血兩階段一樣 35（`riftThrowDamage`）。一階段要輕一點得另外加欄位，使用者還沒說
    - 爆炸的程式（`BlastHitAt`）和欄位 `blastWindup`、`blastRadius`、`blastDamage`、`blastShake` 刪了；手掌壓地改用 `riftWindup` 0.6（以前一階段 0.55）
  - **什麼時候出**（以前：一階段只在被逼到角落時出；二階段平常要在舊招裡抽到 `riftJumpWeight`）：
    - 被逼到角落：跟以前一樣，翻身倒射和裂地騰躍輪流；裂地騰躍冷卻中改出翻身倒射
    - 平常：裂地騰躍的冷卻（`riftJumpCooldown` 8 秒）和脫身的共用冷卻（`escapeCooldown` 4 秒）都好了以後，每次選招有 30% 出（`riftJumpChance`）。一階段只在玩家 3 格內（`backstepTriggerDistance`，原本會後跳的距離；裂隙短，玩家離太遠沒意義）；二階段不管遠近（銀線該出的時候不出）。Codex 提醒：實際出現的比例比 30% 低（冷卻）
    - `riftJumpWeight` 拿掉了；`StartPhaseTwoAttack` 不再限定「玩家貼近」才試脫身（被逼到角落的判斷本來就要玩家貼近）
    - 平常出招時，玩家可能背對著牆（玩家另一邊落不下）：Boss 背後有 4 格以上就改往後飛；被逼到角落時背後沒空間，不會改。這個判斷在起飛那一刻做，跟落點用同一個時間的玩家位置
  - **丟出去不翻滾**：以前丟出去時在空中翻一圈（360°）、彈 1.3 高 → 現在躺著被甩出去、彈 0.6（`RiftTossBounce`，常數）
  - **玩家自己爬起來**（`PlayerGrabbed.GetUp`）：落地後躺 `riftGetUpTime` 0.35 秒 → 撐起來蹲著（Land 圖，`riftRiseTime` 的前 6 成）→ 站好（Idle 圖，後 4 成）→ 放開、能動。`riftRiseTime` 0.38。Boss 擺起身的姿勢等玩家站好（保險：最多多等 1 秒），之後才收招 `escapeLandRecovery` 0.45（乘難度）、回待機、出下一招。以前是 Boss 算時間，躺完就直接放開（一下子站起來）
    - 被抓到能動：約 2.6 秒（以前約 2.3）
  - **檔案**（都是改，沒有新檔、沒有新 `.meta`）：
    - A 的：`Boss/BossController.Escape.cs`、`Boss/DuelSwordRig.Escape.cs`（`ShowThrow` 在劍還沒拔出來時不動插著的劍、加 `EndThrowUnarmed`）、`Boss/RiftTear.cs`（警告的旗標每次 Play 重設）、`Player/PlayerGrabbed.cs`（`GetUp`）、`Player/Testing/TestAHelper.cs`（說明文字）
    - C 的 `Boss/BossController.cs`：`StartPhaseTwoAttack` 的條件、`PickPhase2Attack` 拿掉裂地騰躍的兩行、註解
    - `Boss/PROMPTS.md`：一階段也用投技的 8 格、第 8 格也用在等玩家爬起來
  - D 的 `-check-rotation` 可能更長：二階段每次選招都可能先出裂地騰躍（冷卻 8 秒）。沒實際跑過
  - Inspector 表已改成現在的樣子（見下一段的表）
  - **Codex 審查 7 項（中 4、低 3），採用 3、部分採用 1、不採用 3**，改完命令列編譯 0 錯誤（警告還是那 26 個，都在 B、D 的檔案），沒有送第二輪：
    - 採用（中）：爬起來的第一格位置和角度會跳一下、放開時會閃一下被抓前的圖 → 從躺著的位置、角度慢慢轉過去；放開前先換成站好的圖
    - 部分採用（中）：往哪邊飛和落點用的是不同時間的玩家位置 → 「平常出招時改往後飛」的判斷移到起飛那一刻，跟落點用同一個位置。往哪邊飛還是在出招時決定（12-13 的設計：玩家衝刺穿過 Boss 也飛出角落）
    - 採用（中）：`Rift Capture Window` 調很長時，Boss 已經決定滑翔了還會抓人 → 浮著等的時間照收人的時間算；開始滑翔就不再抓
    - 不採用（中）：爬起來途中 Boss 被打斷（進二階段、死掉）會馬上放開。被抓著的時候 Boss 不會被打到硬直，實際上只剩進二階段的轉場和死掉，兩個都馬上接過場；讓玩家繼續爬會跟轉場的過場鎖打架。只有 Test_A 的測試鍵會在別的時候打斷
    - 採用（低）：`RiftTear` 找不到 shader 的警告旗標在 Domain Reload 關著時不會重設 → 每次 Play 重設
    - 不採用（低）：D 的 `HitFeedback` 閃白抄的是被藏起來的 Boss 原圖。D 的二階段姿勢本來就這樣（D 的程式）
    - 不採用（低）：D 的暫停中如果有別的程式改了 Boss 的狀態，玩家的程式會被打開。正式流程沒有這種呼叫
  - **試法**：
    1. 先停止 Play → 點一下 Unity（讀新程式）→ Console 不能有紅字
    2. 一階段：Test_A ▶ → Q（收弓）→ B（叫 Boss）→ I（無敵）→ 走到 Boss 旁邊（3 格內）→ H：紅框只有手掌左右各 3 格。站在紅框裡 → 被抓、投技；再按 H、退到紅框外 → 沒事
    3. 看摔地：丟出去躺著飛、不翻滾 → 躺一下 → 撐起來 → 站好才能動 → Boss 之後才出下一招
    4. 平常出：貼著 Boss、不按 H，等它自己出（一階段要在 3 格內；冷卻 8 秒）
    5. 二階段：按 2 → 按住 Space 0.8 秒跳過轉場 → H：整片地板。也站遠一點等它自己出
    6. Main 試一次
- **12-14 A：Boss 二階段也有脫身招式，炸地騰躍改成「裂地騰躍」＋投技**（使用者：「二階段也要有這些動作，甚至變更快更有威脅，炸地翻騰變成全部地板的，然後炸地的特效可以變成配合C做的空間裂隙，如果掉進了空間裂隙，會中boss的投技」「投技大概像是玩家掉進去空間裂隙後，上面突然開一個空間裂隙，玩家掉下來，並剛好被空中的boss給遇到且使用投技」「做完自己推到github上」；**使用者還沒試**；12-14 已上傳 `3d9d5c4`）
  - **空間裂隙其實是 D 做的**（`Boss/DuelSpaceRift.cs`＋`Resources/DuelTrial/SpaceRift.shader`，D 的拱門落劍、上挑斬在用），不是 C。A 借 D 的 shader 自己畫（新檔 `RiftTear.cs`），D 的這兩個檔沒改
  - **二階段的翻身倒射**（Test_A 二階段按 G）：跟一階段一樣，但蹲、跳、停、掉下來都快 1/4（`phase2EscapeTimeScale` 0.75），往下射 5 發、扇形 50°（一階段 3 發、30°）。Boss 本體顯示一階段的 `Boss_Escape` 圖，劍疊在握劍的手上、畫在身體後面（`DuelSwordRig.FollowEscape`）
  - **裂地騰躍**（二階段的炸地騰躍；Test_A 二階段按 H；12-14 下午起一階段也是，裂隙短，見上一段）：
    1. 手掌壓地 0.6 秒（`riftWindup`，不加快）：整片地板紅框，裂縫從手掌往兩邊的牆衝過去；裂開前 0.35 秒手上閃紅光
    2. 整片地板（牆到牆）裂開，用 D 的空間裂隙的畫法：裂開後 0.3 秒內（`riftCaptureWindow`）站在地上的玩家掉進去（往下沉、看不到）
    3. Boss 被炸到空中。沒抓到人：跟一階段一樣滑翔、落在玩家另一邊
    4. 抓到人＝**投技**（抓到後約 2.6 秒玩家不能動；12-14 下午加了自己爬起來，以前約 2.3）：Boss 往上劈開天空 → 天上開一道裂隙、玩家掉下來 → 被 Boss 抓住腳 → 甩一圈砸在地上（扣 35，不能彈、不能擋）→ 丟出去 2.4 格（12-14 下午起躺著飛、不翻滾）→ 躺一下、自己爬起來（撐起來蹲著 → 站好），站好才放開
    - **躲法**：看到紅光就跳（在空中不會掉進去；太早跳會在 0.3 秒內落地被抓）；或一直衝刺，連衝蓋住裂開後的 0.3 秒（衝刺中、衝刺無敵中不會掉進去；只衝一下，衝完還在 0.3 秒內就會被抓）。剛被打到的受傷無敵中、弓的大招施放中、過場鎖住時也不會
    - **什麼時候出**：~~被逼到角落時（跟一階段一樣；冷卻中改出翻身倒射）；平常選舊招時也會抽到（`riftJumpWeight` 0.2，約佔舊招的 1/6、二階段出招的 8%）~~ → 12-14 下午改：被逼到角落、或平常每次選招 30%（`riftJumpChance`），見上一段。冷卻 8 秒（`riftJumpCooldown`）。不碰 D 的輪替計數
    - 時間（Normal）：出招到地板裂開 0.6 秒；沒抓到的話出招後約 1.3 秒落地、再收招 0.45 秒；抓到的話投技本身約 2.3 秒（12-14 下午起含玩家自己爬起來；以前約 2 秒），玩家站好之後 Boss 收招 0.45 秒
  - **被抓住時玩家那邊**（新檔 `Player/PlayerGrabbed.cs`，抓住時才加到玩家身上、放開就刪掉）：
    - 過場鎖（`LockForCinematic`）；關物理（`simulated = false`：子彈、雷射、月光波都打不到）
    - 關掉 `WeaponMount` 底下開著的程式（B 的打刀、大劍、彈刀動畫、弓；跟 D 的暫停一樣的做法，關掉時它們自己還原）和 `PlayerAnimator`；其他 Renderer（B 的武器）藏起來
    - Visual 由 Boss 每一格擺位置、角度、透明度；沉進地板、從天上掉出來時，用 SpriteMask 把裂隙另一邊的身體藏起來
    - 放開：全部還原、站在地上
    - 保險：Boss 換招、被打到硬直、死掉時馬上放開（`TransitionToState` → `ReleaseRiftGrab`）；Boss 被刪掉、繫線物件（放在 Boss 的預告裡）被清掉、或 Boss 0.6 秒沒擺玩家，下一格自己放開；玩家死掉時 `PlayerHealth.Die` 先放開再發死亡事件
  - **新圖**：Codex 畫 1 張（投技 8 格，用掉使用者帳號 1 張）→ `Boss/Resources/DuelTrial/DuelThrowPoses.png`（4×2 格、每格 384×256）。提示詞、切圖、每格量的位置見 `Boss/PROMPTS.md`「二階段投技 DuelThrow」
  - **檔案**：
    - 新檔：`Boss/RiftTear.cs`、`Boss/DuelSwordRig.Escape.cs`、`Player/PlayerGrabbed.cs`（3 個 `.meta` 是 Claude 照 Unity 的格式寫的）、`Boss/Resources/DuelTrial/DuelThrowPoses.png`＋`.meta`（照 `DuelMeleePoses.png.meta` 抄）、`Boss/Tools~/build_duel_throw.ps1`、`Boss/Reference~/DuelThrow_Sheet_Codex.png`
    - 改 A 的：`Boss/BossController.Escape.cs`、`Player/PlayerHealth.cs`（加 `IsHurtInvincible`、`CancelHurtFlash`；`Die` 先放開被抓的玩家）、`Player/Testing/TestAHelper.cs`（說明文字）、`Boss/PROMPTS.md`
    - 改 C 的 `Boss/BossController.cs`：`StartPhaseTwoAttack` 被逼到角落先脫身、`PickPhase2Attack` 加裂地騰躍（近、遠兩邊）、`TransitionToState` 加 1 行 `ReleaseRiftGrab()`、`ForceAttack` 的註解
  - **A 用到 D 的東西（D 改名前要先跟 A 講）**：
    - `DuelSwordRig.Escape.cs` 是 D 的 `DuelSwordRig` 的另一個 partial 檔（D 的 `DuelSwordRig.cs` 沒改），讀 D 的 private 欄位 `root`、`original`、`actor`、`glove`、`blade`、`trackedHand`、`facing`，呼叫 `PlaceBlade`、`Held`、`Trail`、`InHand`、`Hand`
    - `RiftTear.cs` 用 D 的 `Resources/DuelTrial/SpaceRift.shader` 的參數（`_Shape`、`_Details`、`_SceneUV`、`_Backdrop`、`_SceneTint`），找背景的寫法照抄 `DuelSpaceRift`（找名字是「Arena Backdrop」的物件）
  - **B 要知道**：被抓住時 B 的武器程式會被關掉再打開（跟 D 的暫停一樣），它們的 `OnDisable`／`OnEnable` 要能還原。大劍按住格擋也會被抓（地板裂開時站在地上就抓），投技的傷害用一般的 `DamageInfo`（不是 `DamageInfo.BossAttack`），格擋不會減
  - **Inspector**（12-14 下午改成現在的樣子）：`Boss.prefab` → Boss Controller，接在 12-13 的 `Phase 1 Escape 脫身`、`翻身倒射 VaultShot` 下面（`Boss.prefab` 沒改，用的是程式預設值；改了數值要寫進 Prefab，見踩過的坑）：

| 欄位 | 預設 | 作用 |
|---|---|---|
| **裂地騰躍：炸飛、滑翔、落地**（12-14 下午從 12-13 的「炸地騰躍 BlastJump」留下來的，一、二階段共用） | | |
| `Blast Rise Time` | 0.32 | 地板裂開時被炸到最高點的秒數 |
| `Blast Height` | 3.6 | 炸飛多高（Boss 中心比站著時高多少） |
| `Blast Glide Time` | 0.28 | 沒抓到人時在最高點附近滑翔幾秒 |
| `Blast Fall Time` | 0.28 | 沒抓到人時滑翔完掉到地上幾秒 |
| `Blast Palm Offset` | (0, -0.72) | 壓在地上的手掌（紅光閃在這裡、裂縫從這裡開） |
| **二階段的脫身招式** | | |
| `Phase 2 Escape Time Scale` | 0.75 | 二階段兩招的秒數倍率（越小越快）。手掌壓地（`Rift Windup`）、投技、落地收招不乘 |
| `Phase 2 Vault Bullets` | 5 | 二階段翻身倒射往下射幾發（全黃） |
| `Phase 2 Vault Spread` | 50 | 扇形角度 |
| **裂地騰躍 RiftJump**（一、二階段都有） | | |
| `Rift Jump Chance` | 0.3 | 平常（沒被逼到角落）冷卻好了以後，每次選招出裂地騰躍的機率。一階段只在玩家 3 格內；二階段不管遠近。0＝只在被逼到角落時出（12-14 下午取代 `Rift Jump Weight`） |
| `Rift Jump Cooldown` | 8 | 兩次裂地騰躍至少隔幾秒（被逼到角落時，冷卻中改出翻身倒射） |
| `Phase 1 Rift Half Width` | 3 | 一階段的裂隙從手掌往左右各開多長（碰到牆就停）。二階段牆到牆 |
| `Rift Windup` | 0.6 | 手掌壓地到地板裂開（紅光在裂開前 0.35 秒） |
| `Rift Capture Window` | 0.3 | 裂開後幾秒內站在地上會掉進去 |
| `Rift Capture Height` | 0.35 | 腳離地板多高以內算站在地上 |
| `Rift Rupture Shake` | 0.45 | 地板裂開時鏡頭晃多大 |
| `Rift Floor Width` | 0.42 | 地板裂隙張多寬（D 自己的招最寬 0.48） |
| `Rift Sky Gap` | 1.7 | 天上的裂隙開在 Boss 伸手的地方上面多高（畫面頂端放不下會低一點） |
| `Rift Sky Length` | 2.4 | 天上的裂隙多長 |
| `Rift Drop Time` | 0.22 | 玩家從天上掉到 Boss 手上 |
| `Rift Catch Pause` | 0.1 | 抓住後停一下 |
| `Rift Whirl Time` | 0.36 | 甩一圈往下砸 |
| `Rift Throw Damage` | 35 | 砸地扣多少血 |
| `Rift Slam Shake` | 0.6 | 砸地時鏡頭晃多大 |
| `Rift Slam Hold` | 0.32 | 砸地後停幾秒 |
| `Rift Toss Distance` | 2.4 | 丟出去多遠（離牆至少 1.9） |
| `Rift Toss Time` | 0.34 | 丟出去飛幾秒 |
| `Rift Get Up Time` | 0.35 | 被丟到地上後躺幾秒才開始爬起來 |
| `Rift Rise Time` | 0.38 | 玩家自己爬起來（撐起來蹲著 → 站好）要幾秒。站好才能動，Boss 也等站好之後再收招 `Escape Land Recovery` 秒、出下一招（12-14 下午加） |

  - D 的 `-check-rotation`（`PhaseTwoRotationTests`）可能會變長：舊招多一個選項、被逼到角落會先脫身（都不碰 D 的計數，D 的招本身的順序不變）。沒實際跑過
  - 命令列編譯 0 錯誤（警告還是 B、D 檔案裡那 25 個）
  - **Codex 審查 12 項（高 2、中 5、低 5），採用 9、部分採用 2、不採用 1**，改完命令列編譯 0 錯誤，沒有送第二輪：
    - 採用（高）：被抓的時候玩家死掉（被摔死、或 D 試玩選單直接扣血），會在 D 的敗北流程暫停場景之後才放開 → `PlayerHealth.Die` 先放開再發死亡事件
    - 部分採用（高）：Boss 換招、死掉時要等預告裡的繫線被刪掉（Destroy 到那一格最後才生效）才放開 → `TransitionToState` 馬上放開（`ReleaseRiftGrab`，C 的檔加 1 行）；巢狀的 `Tether` 元件拿掉，繫線只剩保險。不採用：`PlayerGrabbed` 被單獨刪掉時全部還原（沒有程式會單獨刪它，只有玩家本身被刪時才會走到，那時打開動畫、武器反而會在刪除途中跑 `OnEnable`）、中斷時另找有地面的落點（在空中放開會自己掉下來，在地板下面會拉回地上）
    - 採用（中）：暫停中（D 關掉 Boss、玩家的程式，協程照跑）裂隙還會抓人 → 暫停中不抓
    - 採用（中）：裂開那一格剛起跳的玩家還是被抓（`IsGrounded` 要到下一個物理步才變 false）→ 往上的速度大於 0.5 就不抓
    - 部分採用（中）：砸地那一格 Boss 的圖可能還在半空 → 等一個物理步、Boss 真的落地再砸。不採用：抓人的手和玩家的腳差 0.29（腳是橫躺身體厚度的中間，手在靴子下面一點、貼著地板；把腳降下去身體會插進地板）
    - 採用（中）：受傷閃紅被投技每一格的顏色蓋掉、放開後閃紅可能把透明寫回去 → 投技只改透明度（砸地時看得到閃紅）、放開時停掉閃紅（`PlayerHealth.CancelHurtFlash`）
    - 不採用（中）：被抓前射出去的箭剛好在被抓之後打中 Boss，弓的大招條不會加。Boss 裂開後馬上往上飛，只有很短的時間打得到；要改得讓弓的程式在被抓時開著，可能邊被抓邊拉弓
    - 採用（低）：二階段翻身倒射扇形開，最外側那發可能往上飛、黃光在抱膝時還飄著 → 中間那發至少往下「半個扇形＋5°」（一階段還是 20°）、離開倒立那格就收掉黃光
    - 採用（低）：`Blast Height` 調很高時天上的裂隙會在畫面外 → 劈天空時 Boss 往下降到放得下
    - 採用（低）：投技圖第一次讀不到就一直不讀（Domain Reload 關著）、圖太小會出錯、沒圖時直接扣血會被大劍格擋減傷 → 每次 Play 重讀、檢查圖的大小、投技的傷害改成格擋不會減（見上面「B 要知道」）
    - 採用（低）：地板裂隙闔上和抓人在截止那一格判斷不一樣 → 一樣
    - 採用（低、Codex 也說不確定）：巢狀的 `Tether` 元件出 Build 時可能掛不上 → 拿掉（見第二項）
  - **試法**：
    1. 先停止 Play → 點一下 Unity（讀新程式、新圖）→ Console 不能有紅字
    2. Test_A ▶ → Q（收弓）→ B（叫 Boss）→ I（無敵）→ 2（進二階段）→ 右下角出現提示後按住 Space 0.8 秒跳過轉場
    3. 走到 Boss 旁邊按 H：站著不動 → 被抓、投技；再按 H，看到紅光就跳 → 躲掉；再按 H，紅光後連按衝刺 → 躲掉
    4. 按 G：二階段的翻身倒射（5 發）
    5. 把 Boss 往牆邊逼：會自己出脫身招式
    6. Main：拿打刀進戰鬥 → 二階段被抓一次：放開後刀、彈刀、攻擊都要正常；被抓時按暫停再繼續
- **12-13 A：Boss 一階段的脫身招式「翻身倒射」「炸地騰躍」**（使用者：「如果是近戰，因為boss一階段只會後跳所以很容易一直在邊界，看要不要加幾個帥氣的射擊動作讓他合理的離開邊界」「如果要畫圖用codex」；使用者 12-13 深夜在 Test_A 試過（紀錄：I、B、H、G、H、G、H、H，0 錯誤），接著要二階段也有 → 見上一段 12-14）
  - **什麼時候出**：一階段玩家在 3 格內（`backstepTriggerDistance`），而且 Boss 背後離牆不到 2 格（`escapeCornerRoom`），玩家另一邊也有空間 → 先出脫身招式，優先於後跳。兩招輪流（第一次隨機），共用冷卻 4 秒；冷卻中照原本的後跳或射擊。~~二階段不出~~ → **12-14 起二階段也出**（更快、炸地騰躍換成裂地騰躍，見上一段）；進二階段的轉場中（還沒拔劍）不出，Test_A 按 G／H 不理會
  - **翻身倒射 VaultShot**（約 1.6 秒）：
    1. 蹲 0.28 秒（身體微紅）
    2. 0.3 秒跳過玩家頭頂（最高點在起跳點和落點正中間，比站著高 3.2）
    3. 頭下腳上停 0.3 秒：手上黃光，0.15 秒後往下對玩家射 3 發黃色扇形（30°，可以彈）
    4. 抱膝翻滾掉下去 0.28 秒，落地收招 0.45 秒
  - **炸地騰躍 BlastJump**（約 1.9 秒；**12-14 下午拿掉**：一階段也改成裂地騰躍＋投技，見最上面那段；下面留作紀錄）：
    1. 手掌壓地 0.55 秒：腳下紅框，爆炸前 0.35 秒手上紅光
    2. 腳下爆炸：半徑 1.9、扣 20、不能彈。紅光後 0.15～0.35 秒衝刺（衝刺無敵只有 0.2 秒，看到紅光馬上按會太早，跟跳砍一樣）、看到紅光就跳、或退出紅框都躲得掉。鏡頭震動、重斬聲
    3. 被炸飛 0.32 秒（比站著高 3.6）→ 滑翔 0.28 秒 → 抱膝掉下 0.28 秒 → 落地收招 0.45 秒
  - **往哪邊飛**：出招那一刻就決定，往玩家那邊、飛出角落。玩家看到紅光衝刺穿過 Boss、停在 Boss 和牆中間，也不會改成往牆那邊飛
  - **落點**：玩家另一邊 3 格；至少飛 4 格、最多 8 格，不超出場地
  - 落地面向玩家，背後有空間了，之後照原本的後跳
  - 收招乘難度倍率（`Rec`）；預告（紅框、黃光、紅光）每一級都一樣，跟其他招一樣
  - 炸地的傷害來源是 Boss 本體（跟雷射、拱門落劍一樣）：B 的完美格擋不會讓 Boss 硬直
  - **檔案**：
    - 新檔：
      - `Boss/BossController.Escape.cs`：兩招的程式全部在這裡
      - `Boss/Sprites/Boss_Escape_01～08.png`＋`.meta`：`.meta` 是 Claude 照 `Boss_JumpSlam_01.png.meta` 寫、換新 GUID
      - `Boss/Animations/Boss_Escape.anim`＋`.meta`
      - `Boss/Tools~/build_escape.ps1`：切圖工具
      - `Boss/Reference~/Escape_Sheet_Codex.png`：Codex 的原圖
    - 改 C 的：
      - `Boss/BossController.cs`：列舉加 `VaultShot`、`BlastJump`；`TransitionToState` 加兩行；`ChoosePhaseOneAttack` 先試脫身；`ForceAttack` 二階段擋掉 G／H；`LandOnGround` 改（見下面）
      - `Boss/Animations/Boss.controller`：加 `Escape` 狀態，PowerShell 插入 29 行，CRLF、行尾空格照原樣
    - 改 A 的：`Player/Testing/TestAHelper.cs`（G／H；按 B 叫 Boss 時在地板兩端加看不見的牆）
    - `Boss/PROMPTS.md` 加一節「一階段脫身招式 Escape」：提示詞、格數表、手掌位置、切圖方法
  - **圖**：Codex 畫 1 張（2×4 格，8 個姿勢），只畫一次，用掉使用者帳號 1 張。切成 360×360、縮放 0.44、腳底對齊待機。格 6、7 Codex 畫成正面（提示詞寫側面），看起來還可以
  - **`LandOnGround` 的修改**（C 的函式，影響所有招式）：
    - 原本：被打斷（硬直、死亡、進二階段）時，把半空中的 Boss 直接放回地面
    - 問題：空中的招式每個物理步都用 `MovePosition` 排好下一步。在物理步以外被打斷時（例：這一格扣血到半血進二階段），下一步已經排好了。直接設位置不保證會取消它（Unity 附的 API 文件沒寫），Boss 可能在下一個物理步被拉回空中，D 的轉場前 5 秒倒下、爬起來的動畫就浮在空中
    - 改法：
      - 用物理的位置（`body.position`）判斷在不在空中、決定落點。以前用 `transform`，開了插值會慢一格：剛離地時判斷不到、空中快速移動時落點往回拉一點
      - 放回地面後，再排一次「站在地上這裡」蓋掉（同一個物理步裡最後一次 `MovePosition` 算數）；沒有排好的移動時就是原地不動
    - 副作用：排完最後一步馬上換招時，停在最後一步的前一步。後跳落地馬上接下一招就是這樣，差不到 0.01 格（後跳越接近落點移動越少）；上挑斬、開場兩刀衝刺中被彈開時，停的位置比以前早一步
    - 這個問題（被拉回空中）沒有實際看到過，是 Claude 讀程式推斷的
  - **Inspector**：`Boss.prefab` → Boss Controller，最下面三組：
    - `Phase 1 Escape 脫身`：`Escape Corner Room` 2（0＝被逼到角落時不出脫身招式；12-14 下午起平常的裂地騰躍另外看 `Rift Jump Chance`）、`Escape Cooldown` 4、`Escape Land Beyond` 3、`Escape Land Recovery` 0.45
    - `翻身倒射 VaultShot`：蹲、上升、高度、停留、開槍時間、發數、扇形角度、下落、手掌位置 `Vault Palm Offset` (-0.1, -1)
    - `炸地騰躍 BlastJump`：蓄力、半徑、傷害、震動、上升、高度、滑翔、下落、手掌位置 `Blast Palm Offset` (0, -0.72)（12-14 下午：蓄力、半徑、傷害、震動刪了，剩下的改名「裂地騰躍：炸飛、滑翔、落地」，見 12-14 那段的表）
    - `Boss.prefab` 沒改，用的是程式預設值；改了數值要寫進 Prefab（見踩過的坑）
  - 命令列編譯 0 錯誤，警告還是那 25 個（都在 D、B 的檔案）
  - **Codex 審查 6 項（中 3、低 3），採用 3 項、部分採用 2 項、1 項不用改**，改完命令列編譯 0 錯誤，沒有送第二輪：
    - 部分採用（中）：`LandOnGround` 會蓋掉後跳正常的最後一步，而且用插值後的位置判斷 → 改用物理位置判斷、決定落點；後跳不另外等一步（差不到 0.01 格）
    - 採用（中）：Test_A 沒有牆，Boss 會落到地板外、站在半空（原本的後跳也會）→ `TestAHelper` 叫 Boss 時在地板兩端加看不見的牆
    - 採用（中）：二階段按 G／H 會打斷 Boss 正在做的招（開場兩刀、上挑斬、硬直）→ `ForceAttack` 先擋掉；`CanEscapeNow` 也看 `isPhase2`
    - 部分採用（低）：太靠邊強制出招時，最高點往前飄 0.3 格可能超出邊界 → 飄移不超過落點。同一項提到「蓄力時玩家往場內跑很遠，Boss 最多飛 8 格，可能落在玩家這一邊」→ 不改：很少發生，Boss 一樣離開了角落
    - 採用（低）：「看到紅光就衝刺」不對（紅光在爆炸前 0.35 秒，衝刺無敵只有 0.2 秒）→ 註解、說明改成「紅光後 0.15～0.35 秒衝刺，或看到紅光就跳、退出紅框」
    - 不用改（低）：`BossController.Escape.cs.meta` 還沒有 → Unity 匯入時產生，上傳要一起勾
  - **試法**：
    - 直接看招：Test_A ▶ → Q（收弓）→ B（叫 Boss）→ I（無敵）→ 走到 Boss 旁邊（3 格內）→ G（翻身倒射）／H（炸地騰躍）。不在角落也會出，翻過玩家落在另一邊（玩家離太遠時最多飛 8 格，落不到另一邊）
    - 自然出招：Main 最準（場地兩邊有看不見的牆）。一階段貼著 Boss 把它往牆邊逼，它後跳到牆邊之後再貼近，就會脫身
    - Test_A：按 B 叫 Boss 時，地板兩端（x = ±10）會加看不見的牆（以前沒有牆，Boss 把出生點左右各 8 格當邊界，右邊界在地板外面），往左右哪邊逼都可以
    - 要看的：姿勢圖大小和腳的位置、黃光和紅光是不是在手掌上、子彈從手掌出來、紅框寬度、落地、難度（0 換難度）
    - 空中被打斷：按 G，Boss 跳起來之後馬上按 2（直接扣到一半血進二階段；TestAHelper 在每格更新裡扣血，正好是 `LandOnGround` 修改要處理的情況）→ 轉場倒下、爬起來時 Boss 要在地上，不能浮在空中
  - **上傳**：12-14 跟二階段的脫身招式一起上傳了（`3d9d5c4`）。當時列的（共 27 個）：
    - `Assets/_Game/Boss/`：`BossController.Escape.cs`＋`.meta`（Unity 產生）、`BossController.cs`、`Animations/Boss.controller`、`Animations/Boss_Escape.anim`＋`.meta`、`Sprites/Boss_Escape_01～08.png`＋`.meta`（16 個）、`Tools~/build_escape.ps1`、`Reference~/Escape_Sheet_Codex.png`、`PROMPTS.md`
    - `Assets/_Game/Player/Testing/TestAHelper.cs`、`CLAUDE.md`
    - Unity 匯入新圖時如果改寫了 `.meta`（C 的 `BossSpriteImporter`），照 Unity 改的上傳
    - 群組：跟 C 講（改了 `BossController.cs`、`Boss.controller`）；跟 D 講（一階段多兩招、`LandOnGround` 改了，所有空中被打斷的情況都會經過）
- **12-10～12-13 B 的 4 筆（`927e482`～`6bab343`）：大劍做出來了**（程式裡叫 Longsword，Prefab 還是 `Greatsword.prefab`）。C、D 沒有新上傳。12-13 Claude 看過 diff（大劍本身的程式沒細看），跟 A 的跳過轉場沒衝突，整個專案命令列編譯 0 錯誤。使用者還沒回報試過
  - `927e482`（12-10 19:15）「大劍」：新檔 `Weapons/LongswordComboAttack.cs`、`MeleeStrike.cs`、`Resources/LongswordCombo/`（圖、`Longsword_Timing.json`）；改 `Greatsword.prefab`、`CorridorWeaponSelection.cs`、`UchigatanaComboAttack.cs`（-49 行）、`Weapons/art/Greatsword.png`；專案最外層加 `Previews/LongswordCombo/`（Unity 不會讀）
  - `29870ec`（12-13 19:12）「長劍大招」：新檔 `Weapons/LongswordUltimate.cs`、`Resources/LongswordUltimate/`
  - `cb1dcb0`（12-13 19:35）「正常閃避」：**衝刺中（`IsDashing` 或衝刺無敵）子彈直接穿過、不會消失**（以前打到衝刺中的玩家，子彈會不見）。改 C 的 `BossBullet.cs`，**A 的 `PlayerHealth.cs`（加 `IgnoresProjectileHits`）、`Testing/TestProjectile.cs`**
  - `6bab343`（12-13 21:24）「長劍格擋」：**拿大劍時彈刀鍵（右鍵／L1）改成按住格擋**：移動速度 ×0.5；擋著時可彈的（黃）攻擊不扣血、紅彈和 Boss 的招式只扣 20%；剛按下 0.15 秒內（`PlayerParry.perfectGuardWindow`）被 Boss 的招式打到＝完美格擋（不扣血、發 `PlayerParried`）。改了 D 的 `Core/DamageInfo.cs`（加 `GuardHitKind`、`DamageInfo.BossAttack()`）、C／D 的 Boss 7 個檔（招式改用 `DamageInfo.BossAttack`；`BossController.Duel.cs` 只改 1 行），**A 的 `PlayerController.cs`（`HorizontalMoveSpeed`）、`PlayerDash.cs`、`PlayerHealth.cs`、`PlayerParry.cs`（`UseHeldGuard`／`ReleaseHeldGuard`／`IsGuarding`／`IsPerfectGuardActive`）、`TestProjectile.cs`**，B 的 `EquippedWeapon.cs`（`equippedScale`）
  - **B 的程式現在也用到 A 的這些（改名前要先跟 B 講）**：`PlayerParry.UseHeldGuard`／`ReleaseHeldGuard`／`IsGuarding`／`IsPerfectGuardActive`、`PlayerController.HorizontalMoveSpeed`、`PlayerHealth.IgnoresProjectileHits`
  - A 的 `Player/TUNING.md` 還沒加 B 新增的 `perfectGuardWindow` 欄位
  - 格擋要玩家能動（`CanMove`）才有作用，二階段轉場的過場鎖住時擋不了
- **12-09 晚上～12-10 D 的 3 筆（`d45e732`～`0fbf8aa`）：只改勝利舞**。沒動 A 的檔案，B、C 沒有新上傳。換姿勢的地方插入手繪特寫（「二階段風格」的 3 張：`Art/Resources/Cutscenes/VictoryFootwork.png`、`VictorySalute.png`、`VictoryTurn.png`）、新檔 `UI/VictoryDanceInsert.cs`＋`UI/Resources/VictoryDanceInsert.shader`、改 `UI/VictoryCutscene.cs`、全身鏡頭拉寬。使用者 12-10 15:25 Pull（fast-forward）；紀錄檔沒有錯誤。程式沒細看，使用者還沒回報看過
- **12-07 晚上～12-08 D 的 5 筆（`4d52fac`～`a562f1c`）**。B、C 沒有新上傳。**沒動 A 的檔案**。D 是接在 `927ebab`（轉場換回昨晚的版本）後面做的：**沒有把他 12-07 的轉場改回去**，只在轉場的 `BossController.Duel.cs`、`DuelMoonlight.cs` 換了音效。使用者 12-09 12:03 Pull（fast-forward、沒衝突，沒先讓 Claude 看）；Unity 編譯 0 錯誤，新圖、音效匯入沒改寫檔案；之後在 Main 打倒過一次 Boss（紀錄檔有「Boss 擊敗！」），還沒回報感覺
  - **Boss 新音效**（`4d52fac`、`84eba21`，12-07 20:41、20:55；D 用網頁版 Claude 做的，commit 時間是 UTC）：
    - 11 個音效：月光火球發射／碎裂／被彈開、Boss 揮刀、重斬、雷射充能、雷射開火、月光大斬、拔劍
    - 用 Python 合成（`Audio/Tools~/make_boss_sfx.py`、`make_moonfire_sfx_v2.py`），來源寫在 `Audio/SOURCES.md`
    - `Core/SoundManager.cs` 加 6 個名字：`BossSlash`、`BossSlashHeavy`、`BossSwordDraw`、`BossMoonSlash`、`LaserCharge`、`LaserFire`
    - C 的 `BossBullet.cs`：火球有音檔就用新的；發射音量 0.25 → 0.5、打中 0.55 → 0.75（Prefab 沒存這兩欄，用程式預設值）
    - **A 12-04 的雷射**（C 的 `BossController.SnipeRoutine`、`BossBullet.PlayLaserSound`）：
      - 開始瞄準時播充能聲，約 0.95 秒＝`laserTrackTime` 0.85＋`laserLockTime` 0.1，剛好接開火聲（改這兩欄聲音會對不上）
      - 開火改播 `sfx_laser_fire`，經過 `SoundManager`（最後音量還是 `laserSoundVolume` 0.5，吃音效音量設定）
      - ⚠️ **Test_A 沒有 `SoundManager`，雷射現在完全沒聲音**（以前開火聲是 `PlayLaserSound` 自己播的，Test_A 聽得到）。Main 正常。要修是在 `PlayLaserSound` 加判斷（C 的檔案、D 改的，先問）
    - `SlashHitAt` 打中時播揮刀聲（跳砍播重斬）：只有 A 12-01 代做的突進斬、近身快斬、跳砍用它，以前這三招沒聲音，不會重複
    - D 的開場兩刀、拔劍（`BossController.Duel.cs`）、上挑斬（`BossController.RisingCut.cs`）、月光大斬（`DuelMoonlight.cs`）：不再借玩家打刀的聲音
  - **暫停鍵改成圖章**（`76e6e47`，12-07 21:36）：戰鬥中右上角的文字按鈕「II PAUSE / ESC」換成 `UI/Art/DuelMenus/PauseSeal.png`，滑鼠移上去才出現「Pause · Esc」（`UI/GameHud.cs` 的 `MakePauseButton`、新欄位 `pauseSeal`、`GameHud.prefab`、`Core/Editor/DIntegrationTools.cs`）。沒動 A 12-04 加的標題難度列
  - **勝利舞**：`2aa9c55`（12-07 21:26）6 張圖修掉腫起來的手；`a562f1c`（12-08 14:45）跳過畫壞的格（`VictoryCutscene.cs` 的 `SourceAtTick`）：31 段共 148 格（720 格的約 2 成）不播，用前後 8 格內的好格拉長補時間，長度還是 12 秒、節拍對齊。Claude 算過不會讀到不存在的格
  - **二階段轉場比較工具不能用了**：上面兩個轉場檔加了音效，跟兩個版本都對不上 → 工具會說「被改過」、不換。轉場已定案，用不到；真的要再比較，工具要改成保留 D 的音效
- **12-07 14:40 A 把二階段轉場換回昨晚的版本（`33a2f6d`）上傳了**（`927ebab`，經過見待辦「上傳」）：下面「12-07 D 的 6 筆」裡的「二階段轉場又改了」「D 改了 A 的過場演出」，和 D 13:57 的 `2e5d9e4`，GitHub 上現在都沒有了（歷史紀錄還在：D 最新的轉場在 `d4a5633`，比較工具換得回來）。D 12-07 的連射每發扣血、月光火球、勝利舞、下面 3 筆的另外兩筆都照舊
- **12-07 下午 D 的 3 筆**（使用者 14:31～14:40 上傳時合併進來）：
  - `2e5d9e4`（13:57）「拔劍只留畫好的關鍵姿勢」：拔劍中間會把身體扭彎的過渡圖跳過，只播第 0、14、46 格各 0.075 秒，再從第 53 格 1.4 倍速播完（`DuelSwordRig.DrawFrameAt` 取代 `DrawSourceSeconds`；改 `BossController.Duel.cs`、`DuelSwordRig.Moon.cs`、`PhaseTwoTrialProbe.cs`）。**被 A 換回昨晚的轉場蓋掉了**（這 3 個檔案衝突，使用者選昨晚的）
  - `d4a5633`（13:58）月光火球的場地效果（熱浪扭曲、新月碎片）：`Core/GameFlowController.cs`（+7 行）、新檔 `UI/MoonfireArena.cs`、`UI/MoonfireFlight.cs`、`UI/Resources/Moonfire/`（`ArenaHeatWake.shader`、`BloodMoon`／`CrescentBreak`／`MoonlitGold.png`）。沒用到轉場的程式
  - `0979a05`（14:33）Boss 戰配樂換成黑暗合唱風：一階段 Juhani Junkala〈Epic Boss Battle〉（CC0）、二階段 Matthew Pablo〈Blackmoor Colossus〉（CC-BY 3.0，要標作者，`Audio/SOURCES.md` 有寫）；`bgm_battle`／`bgm_battle2` 從 MP3 換成 OGG，程式沒改
- **12-07 D 的 6 筆（`f98460d`～`69bdff5`，12-06 23:09～12-07 03:13）**。B、C 沒有新上傳。使用者 12:21 Pull（沒先讓 Claude 看）→ Unity 自己重開、編譯 5 分 32 秒 **0 錯誤**；新圖、shader 匯入沒錯誤，也沒改寫任何檔案（`git status` 乾淨）。**使用者還沒在 Unity 看過**
  - **二階段轉場又改了**（`f98460d`、`2c34221`、`94383fc`：`BossController.Duel.cs`、`DuelAwakeningFx.cs`、`DuelMoonlight.cs`、`DuelSwordRig.Moon.cs`、`DuelSwordRig.cs`、`AwakeningMotion.png`）：
    - 爬起來動畫：204 格 6.8 秒 → 137 格 4.6 秒（`RecoveryFrames`；`RiseStartFrame` 24＝開始爬起來、`NoticeFrame` 34、`ReachFrame` 107）。**不是重畫**（12-07 Claude 逐格比對）：新圖第 0～107 格跟舊圖的某一格完全一樣——第 0～20 格（倒下、趴平）同速，之後從舊圖第 22～203 格抽格（約快 2.2 倍）；第 108～136 格是新畫的「從往前撲收回來、蹲低」（舊版撲完直接瞬移、出現時換成 `Pose.Reach`）。顯示比例：第 0～107 格 PPU 110（舊版全部 125 → **Boss 大約大 14%**），蹲低那段慢慢換回 125
    - 拔劍加快：2.2 秒 → 約 1.2 秒（`DrawSourceSeconds`：前 46 格 2.2 倍速、之後 1.4 倍速；`DrawDuration`）；拔劍時劍畫在身體前面
    - 月光大斬：前 1.83 秒照原本（第 55 格劍舉到最高）→ 劍在頭上多停一下、往後拉 → 第 98 格停 0.25 秒 → 出手 `StrikeTime` 4.52 秒（以前 3.6）。黃光一樣是出手前 1/3 秒；`ControlsTime`＝出手前 1.02 秒；`SaluteFrameAt` 把秒數換成格數；只播到第 145 格（`SalutePlayedFrames`）
    - **鏡頭改成一個運鏡**：前 0.8 秒推近到「Boss＋劍」的特寫（`closeSize`／`closeCenter` 開始時算一次，瞬移不會扯鏡頭），之後一路慢慢拉回，剛好在 `ControlsTime`（玩家能動）回到戰鬥畫面。`awakening.Begin` 多一個參數 `shotDuration`（整段秒數，含 A 的兩個停格 `ShotHoldTime`）。以前的 `BattleView`、`Lift`、`Lead` 刪了
    - 瞬移出現時用爬起來動畫的最後一格（握劍），不再用 `Pose.Reach`
    - 重打（Fight Again）：`f98460d` 加了「第二次以後播短版」，`94383fc` 又拿掉 → **每次都播完整版**（含 A 的兩張特寫）
    - Claude 照程式算：整段比 12-06 晚上短約 2.5 秒（爬起來 −2.2、拔劍 −1.0、月光大斬 +0.7）；含 A 的停格，從開始爬起來到玩家能動約 13 秒（以前約 15.5）；能動之後約 1 秒月光波出手（跟以前一樣）
  - **D 改了 A 的過場演出**（`DuelCinematic.cs`、`BossController.Cinematic.cs`；功能都在、Inspector 欄位沒變）：
    - 第一個停格跟著新動畫：`HoldAt` 改成 `RiseStartFrame / MotionFps`＝0.8 秒（以前寫死 1.3 秒＝舊圖第 39 格）。第二個停格 `OathAt` 1.85 秒沒改（新動畫第 55 格還是劍舉到最高）
    - 加 `ProneHold`／`OathHold`／`ShotHoldTime`（兩個停格的秒數），D 的鏡頭用 `ShotHoldTime` 算運鏡長度
    - 玩家解鎖改看 `DuelMoonlight.CounterplayOpen`（月光大斬時間 ≥ `ControlsTime`）
    - 月光變淡：照在 Boss 身上 .42 → .26、拔劍時的大片光 .5 → .31
    - 劍的光柱、劍的月光、照在 Boss 身上的光、大片光改畫在 Boss **後面**（`actor.sortingOrder - 1`，逆光，讓手和腳看得清楚）；拔出來的劍身的光還是 8
    - `BeginTransitionCinematic` 改在三段動畫圖讀完之後、`awakening.Begin` 之前呼叫；D 加的註解是英文
  - **連射每發都扣血**（`2c34221`）：`Core/DamageInfo` 加 `internal object burst`；C 的 `BossController.BurstRoutine` 同一輪 3 發給同一個 token（`BossBullet.Burst`）；**A 的 `PlayerHealth`**：受傷無敵（0.6 秒）中，只有同一輪連射的後幾發還會扣血。連射 3 發、間隔 0.2 秒、每發 15 → **全中扣 45（以前 15）**。只有一階段的連射（`BossState.BurstAttack`）有 token，扇形、彈幕、雷射、二階段不變
  - **Boss 子彈換成月光火球**（`69bdff5`，C 同意）：黃＝金色水滴（`MoonlitGold.png`）、紅＝血月尖箭頭（`BloodMoon.png`）、打中碎成新月（`CrescentBreak.png`），都在 `Boss/Resources/Moonfire/`（每張 1536×1024＝3×2 格，黑底＋疊加發光）；新檔 `Boss/BossBulletMoonfire.cs`（只管畫面）、`MoonfireBullet.shader`；`BossBullet.cs` 只加了建立元件、套外觀、刪掉前碎裂（碰撞、傷害不變）；找不到圖就維持原本的樣子。從手心長出來、尾巴只露出飛過的那段、被彈開變淡藍色
    - **D 用網頁版的 Claude 做的**（commit 有 `claude.ai/code` 的連結、時間是 UTC：12-06 19:13 UTC＝12-07 03:13），`.meta` 是手寫的；A 的 Unity 12-07 匯入沒問題、沒改寫。**可能還沒人在 Unity 看過**
    - ⚠️ 黃、紅兩種子彈**共用同一個材質**（`fireMaterial`）但圖不同＝12-03 弓的大招「畫成別張圖」那種情況（見踩過的坑）。差別是 D 的 shader 有 `"DisableBatching"="True"`，可能不會發生。試的時候看一階段扇形（黃紅混在一起）：紅彈要是紅色箭頭；紅彈變成金色水滴就是這個問題，改法是黃、紅各用一個材質（C／D 的檔案，先跟 D 講）
  - **勝利舞**（`7d71b06`、`4811efc`）：10 秒 → **12 秒**（60 fps、720 格，圖 5 張 → 6 張，新的 `WandererVictory6.png`，每張約 10 MB）、顏色對齊主角、修掉換格時多出來的手和靴子；`VictoryGroove.wav` 加長；檢查腳本 `Art/Cutscenes~/check_victory_contours.py`
  - D 的測試：`PhaseTwoTrialProbe`（重打那項改成「完整版也要在 13 秒內握到劍」）、`PhaseTwoRotationTests`（+93、+49 行，沒細看）
  - **D 的程式現在用到 A 的過場演出（改名前要先跟 D 講）**：`DuelCinematic.ShotHoldTime`、`BossController` 的 `BeginTransitionCinematic`、`AwakeningClock`、`SaluteClock`（12-07 14:40 轉場換回昨晚的版本後，GitHub 上沒有 `ShotHoldTime` 了；另外三個是 A 12-06 加在 D 的 `BossController.Duel.cs` 裡的呼叫，還在）
- **12-06 19:31～21:13 D 的 6 筆（`282425f`～`860b712`）：二階段轉場重做＋新招「月光大斬」**（41 個檔案，全在 `Boss/` 和 D 的 `UI/Testing/`）。**沒動 A 的檔案**，也沒動 A 12-04 改的 `BossController.cs`、`BossBullet.cs`、`BossDifficulty.cs`、`GameHud.cs`、`TitleMenuButton.cs`、`TestAHelper.cs`，和 12-03 的 `BossController.Melee.cs`。使用者 21:25 Pull（沒先讓 Claude 看）→ Claude 命令列編譯遊戲＋編輯器 0 錯誤；Unity 21:27 自己編譯過，紀錄檔 0 錯誤。**使用者還沒在 Unity 看過**
  - **轉場新流程**（`Phase2TransitionRoutine`，`BossController.Duel.cs`）：
    1. Boss 倒下：`BossAnimatorController` 的 Phase2Transition 改播 Death 動畫，以前是 Stagger
    2. 手繪「沒拿劍、爬起來」動畫（`AwakeningMotion.png`、`DuelSwordRig.ShowAwakening`），中途 `NoticeSword` 注意到劍
    3. **A 12-03 的瞬移到劍旁邊（`BlinkToSword`）保留**，但拿掉了瞬移時的剪影材質（`SetBlinkMaterial` 的兩行）
    4. 握住 0.35 秒
    5. **手繪拔劍動畫取代 A 12-03 的慢慢拔劍**（`SwordDrawMotion.png`、`ShowDraw`）：`SwordPullTime`、`HoldHilt`、Reach→PullA→PullB→PullC、最後一甩 22→83° 都刪了
    6. **新招 `MoonSalute` 月光大斬**（`MoonSaluteMotion.png`）：轉身面向玩家 → 揮刀前 10 格手上閃**黃光** → 一道月光波往場地邊緣掃過去
    7. 之後跟原本一樣：Call → Cast → 開場兩刀
    - 整段 Boss 還在 Phase2Transition，打不到（`TakeDamage` 直接 return；碰撞框沒關，箭和刀還是碰得到它）
    - **整段約 16 秒**（12-06 Claude 照程式算，動畫 30 fps：爬起來 204 格 6.8 秒 → 瞬移 0.44 → 握住 0.35 → 拔劍 66 格 2.2 → 月光大斬 150 格約 5～5.4 → 收勢 0.85）；A 12-03 的版本約 3.3 秒。D 的測試等「拿劍待機」的時限也從 15～18 秒改成 27 秒
    - 月光大斬**只在轉場最後出現一次**（`MoonSalute()` 只有這裡呼叫），不在之後的出招輪替裡；二階段的招式（開場兩刀、上挑斬、拱門、銀線、A 加回去的舊招）都沒改。鏡頭：爬起來時拉得比以前近，月光大斬第 2.6～3.3 秒拉回正常大小；黃光在月光大斬第 3.27 秒、月光波 3.6 秒出手
    - 插在地上的直劍、劍翻面（`PlaceBlade`）、`EdgeUp` 都沒動
  - **月光波**（`DuelMoonlight.cs`、`DuelMoonwaveContact.cs`、`DuelSwordRig.Moon.cs`）：
    - 只有最亮的前緣有判定；碰到玩家扣 24
    - **可以彈**，彈到就消失
    - **也可以用攻擊打碎**：`TakeDamage` 只收玩家本人或玩家子物件（B 的刀）、A 的 `Arrow`、`UltimateArrow` 打來的傷害
    - **D 的程式用到 A 的東西**：`PlayerHealth`（`TakeDamage`、`IsDead`、它的 Collider2D）、`Arrow`、`UltimateArrow` 兩個類別名稱。改名前要先跟 D 講
    - 箭、刀碰得到它（D 的 `MoonwaveResponseProbe` 有一項就是拿弓射碎它）。以前打碎它會累積大招條（弱箭 +5、拉滿 +20）→ 12-06 改成不累積（見下一點）。大招箭打到它的細節沒細看（轉場中 Boss 打不到，這時放大招本來就白費）
    - **轉場中打 Boss 也會累積大招條 → 12-06 修好**（使用者「全部改一改」；**已上傳 `33a2f6d`**，使用者還沒回報大招條試過沒）：以前弓（`Arrow`、`UltimateArrow`）和 B 的打刀（`UchigatanaComboAttack.DealDamage`）打到 `IDamageable` 就發 `PlayerDamageDealt`，不管有沒有真的扣血；轉場 16 秒一直打就能把大招條集滿。現在**打 Boss 或 Boss 底下的東西（`GetComponentInParent<BossController>()`，月光波也是）只算 Boss 真的少掉的血**：`TakeDamage` 前後比對 `GameEvents.BossHealth.Current`（Boss 的 `Start` 會寫入；D 的 GameFlow 先清再生 Boss）。不在 Boss 底下的（Test_A 的練習靶、B 的 `UchigatanaComboValidation` 測試靶）照舊，傷害 0 也照發。弓共用 `Arrow.DealDamage`（`UltimateArrow` 的插入、爆炸也用）。**B 的檔案是 A 代改**（`DealDamage` 裡加 6 行，CRLF 保留；B 的測試用反射叫 `DealDamage`，名稱沒動）→ 上傳時要在群組跟 B 講；B 的程式現在用到 C 的 `BossController`（類別名稱）和 D 的 `GameEvents.BossHealth`。命令列編譯 0 錯誤（一次約 7 分鐘）；Codex 審查 2 項：採用「不在 Boss 底下時傷害 0 也照發」，不採用「Test_A 按 T 那一格的命中不算」（T 本來就把大招條歸零；舊寫法反而會把那一下帶進下一輪）
  - **其他**：
    - `DuelSwordRig` 的 `followingReaction`／`nativeHand` 改成 `trackedHand`（硬直、死亡時劍跟著手，行為一樣）
    - `BladeFloor.shader` 小改、新 `MoonlightCut.shader`
    - 新圖都在 `Boss/Resources/DuelTrial/`（`AwakeningMotion.png` 7.7 MB、`MoonSaluteMotion.png` 8.5 MB、`SwordDrawMotion.png` 3.7 MB 等）；`Boss/Reference~/MoonTurnMotion.png` 是參考圖
    - D 的測試：新 `MoonwaveResponseProbe`、`PhaseTwoTrialProbe` 改 100 行（沒細看）、另外 5 個測試各改 1 行
  - **12-06 深夜 A 在 D 的轉場上加了「過場演出」**（**已上傳 `33a2f6d`**（12-06 22:41）；12-07 D 跟著他的新動畫改了一些，見上面 12-07 那段；使用者還沒回報看過的感覺）：
    - 使用者給了參考影片 `MPXPSX93sFY` 的 2:21～3:10（《血源詛咒》Ludwig 的二階段轉場），說：「截圖、優化目前的二階段轉場，可以重畫，重畫用 Codex」
    - 參考影片的截圖：每 0.5 秒一張、12 張拼一頁、標了時間。複製一份到使用者的「下載\Ludwig轉場參考_2m21-3m10\」，scratchpad 的那份換對話就沒了
    - 只借鏡頭語言：暗場、光先到、兩個特寫、舉劍、回到戰鬥馬上出招。人物、劍都是我們的
    - 新檔：
      - `Boss/DuelCinematic.cs`：演出本體，掛在 D 的「Sword awakening」上
      - `Boss/BossController.Cinematic.cs`：Inspector 欄位，加上 3 個小函式
      - `Boss/DuelSwordRig.Cinematic.cs`：讀、改 Boss 身體和手套的顏色
      - `Boss/Resources/DuelTrial/CutinAwaken.png`、`CutinOath.png`＋`.meta`：`.meta` 是 Claude 照 `MoonBladeAura.png.meta` 寫的；圖由 Codex 畫，各 1 張，用掉使用者帳號 2 張；提示詞在 `Boss/PROMPTS.md` 最後一節
    - 改 D 的 `BossController.Duel.cs` 5 行：
      - 建好 `DuelAwakeningFx` 後呼叫 `BeginTransitionCinematic`
      - 爬起來的迴圈兩處改用 `AwakeningClock(...)`
      - `MoonSalute` 兩處改用 `SaluteClock(...)`
      - 取消勾 `Transition Cinematic` 就完全照 D 原本的
    - 改 A 的：`PlayerController` 的過場鎖（見「玩家」一節）、`PlayerDash`
    - 流程（停格的位置是照 D 的動畫量的）：
      1. 開場：黑邊 0.6 秒滑進來、場景 1 秒暗到 0.72、玩家鎖住。暗場 `Cinematic darkness` 的 sortingOrder 是 3，在背景之上、Boss 之下；Boss 自己用顏色變暗
      2. 爬起來動畫開始爬起來之前停 0.8 秒（`moonlightCallTime`；12-06 是舊圖第 39 格 1.3 秒，12-07 起是 D 新圖的第 24 格 0.8 秒 `RiseStartFrame`）：插著的劍光柱變高、光點從劍飄向 Boss、月光照亮 Boss。0.9 秒時響 D 的劍鳴聲
      3. 特寫「倒地睜眼」1.6 秒。淡出時 Boss 接著爬起來
      4. D 的爬起來、瞬移、握劍、拔劍照原樣。劍離開石頭（D 的 `Beat.Release`）時月光爆開、場景亮一點
      5. 舉劍動畫第 55 格（1.85 秒，劍舉到最高）停 1 秒，放特寫「舉劍敬禮」1.6 秒
      6. 月光波出手前 1.02 秒（12-07 起看 D 的 `CounterplayOpen`；12-06 是鏡頭開始拉回 `BattleView` > 0）：黑邊退掉、場景變亮、**玩家解鎖**
    - 時間：比 D 原本的多約 3 秒（12-06：16 秒變約 19 秒，到拿劍待機約 23 秒；D 的測試期限是 27 秒）。12-07 D 把他的部分縮短約 2.5 秒
    - Inspector：`Boss.prefab` → Boss Controller →「二階段轉場的過場演出（12-06 A）」
      - `Transition Cinematic`、`Lock Player In Transition`
      - `Transition Darkness` 0.72、`Moonlight Call Time` 0.8
      - `Cutin Time` 1.6：0 = 不放特寫；大於 0 但小於 0.8 會當作 0.8
      - `Boss.prefab` 沒改，用的是程式預設值；之後改了要寫進 Prefab（見踩過的坑）
    - 黑邊和特寫是場景最上層的 Screen Space Overlay 畫布「Phase-two cinematic (A)」：
      - sortingOrder 1：在 D 的 HUD（0）之上、打擊回饋（50）之下
      - D 暫停時跟著藏起來（`OnDisable`）
      - 放最上層是照 Codex 的提醒：Unity 手冊說這種畫布不在最上層可能畫不出來
    - 出錯時：讀不到資源，Console 會有錯誤，轉場照 D 原本的跑（`BeginTransitionCinematic` 的 try/catch）
    - **A 的演出用到 D 的這些東西，D 改名前要先跟 A 講**：
      - `DuelAwakeningFx.Current`／`Beat`、`DuelMoonlight.CounterplayOpen`（12-07 D 從 `BattleView` 換過來）、`DuelSwordRig.RiseStartFrame`／`MotionFps`（12-07 D 加的）
      - `DuelSwordRig` 的 `plantedGrip`、`Hand`、`Tip`、`InHand`、`Ring`、`actor`、`glove`
      - `Resources/DuelTrial/` 的 `MoonlightCut`、`MoonBladeAura`、`MoonMotes`
    - 命令列編譯 0 錯誤
    - **Codex 審查 8 項**：
      - 採用 6 項：先建好畫面再鎖玩家＋出錯接住、鎖改成誰鎖誰解、畫布放最上層、顏色還原成原本的、過場中按跳和衝刺不算、特寫太短自動拉長
      - 部分採用 1 項：重複進入轉場。扣血那條路第 977 行本來就擋住，只靠「誰鎖誰解」防
      - **沒做 1 項，要使用者決定**：B 的打刀在攻擊途中按攻擊會排下一段（`UchigatanaComboAttack.cs` 第 225 行沒看 `CanMove`）。轉場剛好在連段中開始、玩家一直按的話，過場開頭會繼續揮刀（不會移動、不會累積大招）。改法是一行（`&& !player.CinematicLock`），但這是 B 的檔案
    - 已知限制：
      - 玩家不會變暗
      - 沒有字幕（跳過鍵 12-13 加了，見下一段）
      - D 的 `PhaseTwoTrialProbe`（只在 `PHASE_TWO_TRIAL` 出 Build 時編譯）的時間可能要調 → 12-07 D 自己改了
  - **12-13 A：二階段轉場可以跳過**（使用者「把boss的二階段改成可以跳過」；Claude 理解成「跳過轉場的過場」，回覆時有講；使用者試過審查前的版本，見下面；**12-14 已上傳 `3d9d5c4`**）：
    - 只改 A 的兩個檔：`Boss/BossController.Cinematic.cs`（新欄位、`SkipTransition`、`StartCombatAfterSkip`）、`Boss/DuelCinematic.cs`（按鍵、提示、全黑淡出）。**D 的 `BossController.Duel.cs` 沒改**；沒有新檔、沒有新的 `.meta`。換行照原檔（`BossController.Cinematic.cs` 是 LF、`DuelCinematic.cs` 是 CRLF，都沒有 BOM）
    - 玩法：
      1. 過場開始 0.5 秒後，下方黑邊右邊出現「Hold Space / × to skip」。樣子照 D 勝利舞的「Press any key to skip」：字型 `GameHud.titleOptionFont`（Spectral，沒有 ✕ 這個字，所以用乘號 ×），Test_A 沒有 HUD 就用 Unity 內建字型
      2. **提示出現後重新按下** Space 或手把 ×（`<Gamepad>/buttonSouth`），按住 0.8 秒（提示下面的細線會填滿），中途放開就重來。每次重新按下都從 0 算，按下的那一格不算時間（卡頓時短按不會一下子被算成按滿）
      3. 畫面全黑，0.35 秒亮回來（不受暫停、頓幀影響）
      4. Boss 拿著劍站在劍旁邊（D 的瞬移落點）、面向玩家；玩家馬上能動
      5. 停 0.8 秒（`SkipSettleTime`）→ 開場兩刀。**月光大斬（月光波）不出**
      - 玩家解鎖（鏡頭開始拉回）之後就不能跳過，提示也消失
    - 為什麼要重新按、要按住：轉場開始時玩家通常正在連按跳。過場中按跳本來就不算（過場鎖），解鎖那一刻 Space 還按著也不會跳（跳只看「剛按下」）
    - 鍵盤 Space 是程式裡建的 `InputAction`，沒改共用的 `InputSystem_Actions`（隊規：鍵盤滑鼠綁定不能改）
    - Inspector：`Boss.prefab` → Boss Controller →「二階段轉場的過場演出（12-06 A）」最下面兩欄。要先勾 `Transition Cinematic` **和 `Lock Player In Transition`** 才有（沒鎖玩家時 Space／× 是跳躍，按住跳會不小心跳過）。`Boss.prefab` 沒改，用的是程式預設值
      - `Transition Skippable`：勾＝可以跳過
      - `Transition Skip Hold` 0.8：要按住幾秒，0＝一按就跳過（按下、放開在同一格也算）
    - 跳過時 `SkipTransition` 做的事：
      1. 停掉 D 的轉場協程
      2. 收掉瞬移特效、人顯示回來、插值換回 Interpolate（瞬移時 D 暫時改成 None）
      3. 還沒握到劍：瞬間站到劍旁邊、`Equip`
      4. `ClearStone`（整把劍露出來）
      5. `awakening.Finish()`：刪掉整個轉場物件（月光、月光波、過場演出都在上面）。D 的 `DuelAwakeningFx` 被刪掉時會把鏡頭還原成戰鬥畫面、重新打開鏡頭震動
      6. Guard 姿勢 69°（D 的轉場最後也是這個）
      - 停的 0.8 秒 Boss 還在 `Phase2Transition`（打不到、不累積大招），跟原本轉場的結尾一樣
      - 二階段音樂在轉場一開始（`BossPhaseChanged(2)`）就換了，跳過不影響。已經在播的音效（例：拔劍刮石頭聲）會播完
    - **A 的跳過用到 D 的這些東西（D 改名前要先跟 A 講）**：
      - `GameHud.titleOptionFont`、`DuelAwakeningFx.Finish`、`RisingBlinkEffect.Clear`
      - `DuelSwordRig` 的 `Equip`／`ClearStone`／`HideForBlink`／`Held`
      - D 轉場裡瞬移落點的算法（`plantedGrip.x - 方向 × 0.219 × 縮放`，在 `BeginTransitionCinematic` 照抄一份）：D 改了這裡，跳過的落點也要跟著改
    - 命令列編譯 0 錯誤；25 個警告都在 D（`BossController.Duel.cs`、`GameHud.cs`、`CBossIntegrationTests.cs`）和 B（大劍）的檔案，這兩個檔沒有
    - **Codex 審查 6 項（2 中、4 低），採用 2 項**，改完命令列編譯 0 錯誤，沒有送第二輪：
      - 採用：按住計時每次重新按下從 0 算、按下的那一格不算時間（Codex 的「中」：卡頓的那一格很長時，短按會被算成按滿；同一格放開又按下會保留舊進度）
      - 採用：沒勾 `Lock Player In Transition` 就不能跳過（Codex 的「低」：沒鎖玩家時，按住跳會不小心跳過）
      - 不採用：鏡頭開始拉回的那一格還能跳過（「中」）。那一格玩家還沒解鎖（解鎖在同一格的後面），結果跟早一格跳過一樣，沒有壞掉的狀態
      - 不採用：Codex 也提到提示還沒淡入的那一格就能開始按（「中」那項的一部分）。提示 0.35 秒就淡入完，比按住的 0.8 秒短，跳過之前一定看得到提示和細線
      - 不採用：跳過後馬上暫停，黑幕會蓋住暫停選單一下（「低」）。黑幕用真實時間 0.35 秒淡完，之後全透明、不擋滑鼠（沒有 GraphicRaycaster、`raycastTarget` false），時間恢復就刪掉
      - 不採用：停的 0.8 秒剛好到期那一格按暫停，開場兩刀會在暫停那一格開始（「低」）。D 的轉場結尾、Boss 其他招式的協程都是這樣，暫停中時間停住、繼續後接著跑
      - 不採用：握劍那 0.35 秒內跳過，音樂還會被壓低一下、拔劍聲會播完（「低」）。壓低最多 0.52 秒自己恢復（大部分被黑幕蓋住）；要改得動 D 的 `Core/SoundManager.cs`
    - 使用者 12-13 22:08 左右在 Test_A 試過兩輪（紀錄：I → B → 2 → Space；T 重來 → B → 2 → Space；0 錯誤），之後說「看起來沒有問題」。**試的是審查前的版本**：Unity 編譯好的程式停在 22:07:50，22:11 存的審查修正 Unity 還沒編譯過（使用者之後沒再點回 Unity）。下次點回 Unity 時會跟脫身招式一起編譯
    - 試法：Test_A ▶ → Q（收弓）→ B（叫 Boss）→ I（無敵）→ 2（進二階段）→ 右下角出現提示後按住 Space／× 0.8 秒。在爬起來、特寫、瞬移、拔劍、舉劍各試一次；過場中按暫停再繼續；Main 也試一次
- **12-04 D `50e59f6`（11:36）「Resample the ten-second victory dance at 60 fps」**：勝利舞 48 → 60 fps、圖 4 張 → 5 張（`Art/Resources/Cutscenes/WandererVictory`～`WandererVictory5.png`，每張 3840×3520＝12×10 格、每格 320×352，各約 10 MB；匯入設定跟原本一樣，上限 4096 不會被縮小），長度還是 10 秒；`UI/VictoryCutscene.cs` 改 9 行（時間改用 `Time.unscaledTimeAsDouble`）。沒動 A 的檔案、跟 `bd037c6` 沒重疊，合併 0 衝突，合併後命令列編譯 0 錯誤。使用者 12-04 中午在 Main 看到的勝利舞是改之前的版本
- **12-04 A 改了 C、D 的檔案（已上傳 `bd037c6`；要在群組跟 C、D 講，訊息 12-04 寫好了）**，內容見待辦 ★：C 的 `BossController.cs`（狙擊 → 雷射、難度、砍完接彈幕）、`BossBullet.cs`（加 `PlayLaserSound`）；D 的 `GameHud.cs`（`BuildTitle` 加難度列、`LinkMenuLoop`）、`TitleMenuButton.cs`（`onHorizontal`、覆寫 `OnMove`）。影響：D 的 `-check-rotation` 會變長（Normal 的二階段也會砍完接 5 發扇形，估計約 40 → 44 秒，上限 52）；C 的 `-cBossTests` 在 Normal 下應該不受影響（空檔、收招不變，開場兩刀後不接）
- **12-03 14:27～19:14 D 的 12 筆（`b880c0c`～`dc7e97d`）：Boss 二階段的新內容**（撿劍開場＋兩刀、劍的覺醒演出、上挑斬（可彈、瞬移到玩家前）、拱門三波落劍、銀線、空間裂縫、雷光拖尾；`df23481` 接進 Main 的戰鬥；`dc7e97d` 修 Boss 開場和 Editor 裡重複 Play）。新檔都在 `Boss/`（`BossController.Duel.cs`、`.RisingCut.cs`、`.Archfall.cs`、`.SilverThread.cs` 等 partial class，`Boss/Resources/DuelTrial/` 的 shader、圖、音效）、`UI/Testing/`（探針、測試）、`Core/Editor/PhaseTwoTrialBuild.cs`；改了 `BossController.cs`（192 行）、`BossBullet.cs`（1 行）、`Core/SoundManager.cs`、D 的兩個自動測試。**沒動 A 的檔案**。使用者 12-03 20:32 Commit 後 Fetch → 直接 Pull＋Push（沒先讓 Claude 看），合併 0 衝突；合併後 Claude 命令列編譯遊戲＋編輯器程式 **0 錯誤**。還沒在 Unity 裡看過這些新招
  - **12-03 Claude 讀程式整理的二階段（現在的樣子）**：一階段沒變。**D 刪了 `PickPhase2Attack` 和選招比例欄位，二階段不再出 12-01 A 代做的突進斬、近身快斬、跳砍、後跳，也不再射子彈**（程式還在；Test_A 按 3 仍可強制跳砍）。流程：戰鬥一開始 Boss 旁 2.8 格地上插一把劍（`PlantDuelSword`）→ 半血 150：清掉子彈、走去拔劍演出（`Phase2TransitionRoutine`，**這段 Boss 無敵**：`TakeDamage` 直接 return，箭／弓的大招打了白費）→ `DuelOpening`：雷光衝刺斬 22（可彈）→ 停 `phase2IdleDelay` → 第二刀 20（可彈）→ 刀痕留著、0.82 秒後引爆 18（**不能彈**，高度地面上 0.54～1.0，跳或離開那條線）→ 之後 `ChooseDuelAttack` 輪流 **上挑斬 `RisingCut`**（消失 → 瞬移到玩家面向那側 1.45 格 → 黃光 → 0.25 秒後上挑 16，可彈；石頭裂開只是特效）↔ **拱門落劍 `Archfall`**（背景 4 個拱門，玩家旁邊一個安全、其他 3 個依序各掉 3 把，第一把約 1.18 秒，18、**不能彈**）。血 ≤ 75（25%）：**銀線 `SilverThread`**（橫過場地、對著玩家胸口跟 0.83 秒後鎖定、1.48 秒斷開、斷前 0.24 秒黃光，28、可彈；之後每 2 招一次）。可彈的被彈到 Boss 硬直 `slashParryStagger` 1.5 秒。`DuelAftercut` 有定義但沒人用。D 的 `PhaseTwoQuickstart` 等是 `PHASE_TWO_TRIAL` 定義才編譯的出 Build 測試工具，Editor 裡用不到。看法：Test_A ▶ → B → 2（拱門是 Main 背景畫的，Test_A 沒有背景，要看拱門用 Main）
  - **12-03 晚上 A 改了二階段（使用者決定「直接加回去」；改到 D 的 `DuelSwordRig.cs`、`BossController.Duel.cs`，要在群組跟 D 講）**：
    - **舊招加回來**：`BossController.StartPhaseTwoAttack`：銀線該出就出；否則 `legacyAttackChance` 0.5 出舊招（`PickPhase2Attack`、`closeRange` 和 8 個比例照 12-01 從 `d264551` 抄回來：近身快斬、後跳接突進斬、跳砍、突進斬、彈幕、5 發扇形、狙擊），其餘出 D 的招。**舊招不碰 D 的計數**，D 的三招本身順序不變 → D 的 `PhaseTwoRotationTests`（只在 `-check-rotation` 跑）預期的順序還是對的，只是比較久（期限 52 秒，估計約 40 秒）。`Boss.prefab` 沒改（新欄位用程式預設值）
    - **劍翻面（刀刃朝下）**：`DuelSwordRig.PlaceBlade` 的 `scale.x` 先取絕對值再乘 -1。**不能直接乘 -1**：`Equip()` 拔劍時會把插在地上時（已經鏡像過）的縮放記成 `baseBladeScale`，第一版負負得正，拔出來又翻回原樣（使用者截圖發現；Claude 的疊劍預覽沒模擬到這步）。`OathBlade.png` 的刀刃畫在圖的右側（亮邊、凸的那邊），D 原本的角度拿起來是刀刃朝上、刀尖下垂。所有拿劍的動作都跟著翻（包括 D 的招、插在地上的劍、硬直／死亡）；上挑斬會變成刀背在前（使用者選「全部」）；拱門落劍是另外切的圖，沒動
    - **舊招的新姿勢**：16 格 `Resources/DuelTrial/DuelMeleePoses.png`（Codex 生、每格 384×256、圖上沒畫劍）＋`DuelSwordRig` 新的 `Pose.CutWindup`～`SlamReady`＋新檔 `BossController.Melee.cs`（動畫格數 → 姿勢＋劍角度）。跳砍插地時用 `DuelSwordRig.SinkBlade` 把地面以下的劍身剪掉；揮刀時劍尖有拖尾（`DuelSwordRig.Trail`）；一閃改閃在新姿勢的拳頭上（`CueOffset`）；後跳有姿勢。找不到新圖時舊招先用 Guard（Console 有警告）。細節和重生方法見 `Boss/PROMPTS.md` 的 DuelMelee 一節
    - 命令列編譯遊戲＋編輯器程式 0 錯誤；使用者在 Test_A 確認「刀刃朝下了」（第一版拔劍後又翻回去，已修）
    - **12-03 再改（使用者：「上挑斬擊時劍刃要朝上」「劍直直插下去、Boss 瞬移到劍旁邊、慢慢拔起來」）**：
      - 上挑斬刀刃朝上：`DuelSwordRig.EdgeUp`（不鏡像＝D 原本的方向，往上揮時刀刃在前）。`BlinkInFront` 消失時換、`RisingCutRoutine` 收刀（recover）時換回；`SyncDuelPresentation` 換招式一律換回
      - 二階段轉場（`Phase2TransitionRoutine`）（**12-06 D 重做了：第 4～6 步換成手繪拔劍動畫，見最上面 12-06 那段**）：
        1. 劍直直插在地上：建構子 `PlaceBlade(plantedGrip, 0)`，D 原本斜 61°；握點高度不變（0.388），露出劍柄和一小截劍身
        2. 劍柄發光 0.3 秒
        3. 瞬移到劍旁邊：`BlinkToSword`，借上挑斬的 `RisingBlinkEffect`。`SetBlinkMaterial`／`HideForBlink` 加了 `includeBlade` 參數，插著的劍不受影響
        4. 出現時已經蹲下握住劍柄（Reach），停 0.35 秒
        5. 慢慢往上拉 `SwordPullTime` 1.1 秒：Reach → PullA → PullB → PullC，劍保持直的；`HoldHilt` 把身體左右挪，讓拳頭一直在劍的正上方
        6. 最後一甩拔出：22 → 45 → 66 → 83°，每格 0.07 秒，劍尖離開地面時 `ClearStone`＋`Release`
        7. 之後跟 D 原本一樣
      - 小問題：Boss 在劍的右邊（面向左）時，握住那一刻劍的鏡像會換邊，劍柄上的紅色流蘇會跳到另一邊
      - D 的 `PhaseTwoTrialProbe` 檢查「走過去拔劍」，會失敗（只在 `PHASE_TWO_TRIAL` 出 Build 時編譯），要跟 D 講
      - 命令列編譯 0 錯誤，**使用者還沒試**
- **12-01 深夜～12-02 D 的 10 筆（`189b1d6`～`2420b38`）**：12-03 Claude 用 `git archive` 匯出到 scratchpad、命令列編譯（遊戲程式＋編輯器程式）**0 錯誤**；D 接在 `f0ef347` 後面做、沒動 `CLAUDE.md` → **Pull 不會被擋**（注意：GitHub Desktop 會在背景自動 Fetch，查之前清單可能剛好變多，要重新列）
  - **改了 A 的檔案**（commit 說明有列）：`PlayerParry.cs` **連續彈刀**：`chainAfterSuccess`（預設勾）= 窗口裡彈到東西後再按，馬上開新窗口（以前窗口裡再按沒反應；現在彈到後再按、之後沒東西打來就吃揮空硬直）；`chainBuffer` 0.15 = 窗口裡還沒彈到就先按，彈到那一刻自動接，新窗口 = 0.2 + 提早的秒數；`ParryCount` 每開一次窗口 +1（B 的彈刀動畫用來重播）。Claude 看過邏輯 OK（只在窗口裡換掉協程，不會卡在硬直）。`TUNING.md` 加了這兩欄；`BowWeapon.cs` 拉弓／放箭音效（`SoundManager.PlayEffect`，Test_A 沒有 SoundManager 也不會出錯）
  - **D 的程式用到 A 的東西（改名前要先跟 D 講）**：`PlayerAnimator.visual`（勝利舞時藏起角色的圖，`forceRenderingOff`）、`PlayerParry.ParryCount`；12-06 起還有 `PlayerHealth`（`TakeDamage`、`IsDead`）、`Arrow`、`UltimateArrow`（月光波用來判斷是誰打的）；12-07 起還有 A 的過場演出（`DuelCinematic.ShotHoldTime`、`BeginTransitionCinematic`、`AwakeningClock`、`SaluteClock`），D 也改了 A 的 `PlayerHealth`（連射每發都扣血）
  - **Boss：A 交接文件的工作 D 做完了**：射擊換 10 格新圖（張開手掌、沒有紅球；第 4 格瞄準、第 5 格後座，最後一發才播 7～10 收手）；刀砍補收尾 `Slash_07c～07f`（站起 → 收刀 → 待機），**像受擊的 `Slash_08` 不在動畫裡了**（12-01 第七輪的要求保留）；跳砍補中間格、時間數值沒改；三段攻擊動畫改 24 fps（中間補 `_NNb` 圖），`BossController` 改成 `PoseFrames`／`SetPose` 照時間換格；`firePointOffset` (0.66, 0.42) 已寫進 `Boss.prefab`。`RECOVERY_ANIMATIONS.md` 最上面 D 寫「射擊已接入；刀砍與跳砍不在這次範圍」，但之後的 `2420b38` 也做了刀砍收尾 → 12-03 Pull 後已在文件最上面補一段「全部完成」（D 那段保留）
  - D 自己的：Boss 倒下 → 慢動作＋死亡動畫 → 勝利舞（主角在場上跳 10 秒）→ 勝利視窗（**「死亡動畫看不到」解決了**）；`Core/HitFeedback.cs`（頓幀：彈刀、受傷、重擊時時間變 2% 一下；Boss 閃白、火花、傷害數字、**手把震動**、彈刀畫面閃白＋鏡頭推近；只在 Main／Test_D）；打刀、弓的音效；標題、暫停、結算畫面重做；試玩選單 **BossGame → D 試玩**；`ProjectSettings` 把 Main 設成建置／預設開場場景
  - 沒變：D 的自動測試還是檢查「彈回去扣 22.5」（C 的新子彈只扣 15）
- **12-01 C `4e2a501`（16:36）`BossBullet.cs` 大改**（+684 行：黃／紅子彈顏色、音效、也能用 Prefab 生子彈；`Spawn` 參數沒變）：**彈回去打中 Boss 改成只扣原本傷害，不再 ×1.5、不再讓 Boss 硬直 2 秒**（D 的自動測試會失敗）。12-01 Claude 寫了群組訊息草稿問 C 是不是故意的。`66a3039`（17:42）C 改了 D 的 `Main.unity`（151 行，沒動 Boss 的數值）
- **12-01 B `4ceffe6`（17:11）「大招plus」**：`UchigatanaComboAttack.cs`、`Uchigatana.prefab`、大招特效圖、`Previews/`。只動 B 的檔案
- **12-01 16:01 B `bb5609e`「大招」（12-01 21:37 已 Pull）**：打刀大招改成四連斬（`UchigatanaComboAttack.cs`、`Resources/UchigatanaCombo/ultimate_fx.png`／`ultimate_poses.png`、`Editor/UchigatanaComboValidation.cs`），另外在專案最外層加了 `Previews/UchigatanaFourSlash/`（預覽 GIF、時間表 JSON、README，Unity 不會讀）。**只動 B 的檔案，跟 A 本機還沒上傳的 4 個檔案沒有重疊**，可以直接 Pull
- **12-01 D（在 `d/camera-shake` 分支做、合併進 main）**：`f490338` 鏡頭小震動 `Core/CameraShake.cs`（彈刀、受傷、打中 Boss、二階段、勝敗；GameFlow 開場自動掛到 Main Camera）；`e16d04e` 音樂音效 `Core/SoundManager.cs`；`b66e3e8` 15 個音檔在 `Audio/Resources/Sounds/`（來源 `Audio/SOURCES.md`，Pixabay、Kenney）。只動 D 的資料夾，跟 A 的 `d4adec7`（箭打不到 Boss 的修正、拖尾、彈刀不變綠）沒衝突，合併後編譯 0 錯誤。這次使用者 Fetch 後直接 Pull＋Push（沒先讓 Claude 看），結果沒問題
- **12-01 C 的 Boss 由 A 代改**（C 同意）：`de4f4bb`（重切圖、新招式）→ `d4adec7`（修正箭打不到 Boss）。細節見待辦
- **11-21 00:36 B `f1c2358`「彈反動畫優化」**：匯入程式的 PPU 改成跟 `.meta` 一致（Ready 668／Slash 492／Sheathe 550／Finish 546）→ **大小問題解決**；揮刀圖固定播 0.06 秒（不再等彈刀判定結束）；四張彈刀圖寬度縮成 82%（`PoseWidthScale`，高度不變，角色會變瘦）；A 代改的「R1 結束收刀站姿」有保留。11-23 使用者同意後，Claude 丟掉 A 本機那 4 個被 Unity 改掉的 `.meta`，再本機 fast-forward 合併（不用連網，因為已 Fetch），4 個 `.meta` 現在乾淨。**C、D 到 11-23 都沒有新 commit**（C 的 Boss Prefab 還沒進來）。
- 11-17 16:11 之後到 11-20 只有 B 的一筆 `476ec76`。
- **B 的彈刀動畫（`476ec76`，11-17 18:30「彈刀動作（暫時）」，只有打刀、大劍還沒有）**：`Weapons/UchigatanaParryVisual.cs`＋`Weapons/Resources/UchigatanaParry/` 4 張圖（Ready 0.045 秒 → Slash 到彈刀結束 → Sheathe 0.18 秒 → Finish：站著不動最多停 3 秒）＋`Editor/UchigatanaParryFrameImporter.cs`（每張圖手動設 PPU、pivot）。`Uchigatana.prefab` 的 `EquippedWeapon.useUchigatanaParryVisual` 打勾時才會加上去。做法：在 Visual 底下建疊加的 SpriteRenderer，播放時用 `forceRenderingOff` 藏起 Visual、Crossfade Ghost、漂浮武器，結束再還原。
  - **B 的程式用到 A 的東西（改名前要先跟 B 講）**：`PlayerAnimator.visual`、`PlayerController.IsGrounded`／`MoveInput`／`CanMove`（11-24 A 代改時加的）、`PlayerHealth.IsDead`、`PlayerParry.IsParrying`／`AllowParry`／`ParryCount`（12-01 D 加的、寫進 B 的 `UchigatanaParryVisual`）
  - **11-20 Claude 檢查**（**大小問題 11-21 B 已修好、11-23 已合併，以下留作紀錄**）：透明 OK、亮度 81.5～85.8 OK；**大小要看是哪個 PPU**：B 上傳的 `.meta` 是 Ready 680／Slash 550／Sheathe 550／Finish 550，**這組大小是對的**（Finish 約 1.48 單位 ≈ Idle 1.50）；但 B 的 `UchigatanaParryFrameImporter.cs` 寫死 870／700／700／800，**別人電腦的 Unity 匯入時會用程式的數字蓋掉 `.meta` → 圖變小**（Finish 只有 Idle 的 68%），只有 B 自己電腦是對的。A 電腦上這 4 個 `.meta` 已經被蓋成程式的數字：**不要上傳**，也不用還原（還原後 Unity 重新匯入又會被蓋）。**B 修好匯入程式後要 Pull 他的修正時**：Pull 和「對這 4 個 `.meta` 按右鍵 → Discard changes」（先問使用者）**兩件都做完再切回 Unity**（讓 Unity 先編譯 B 的新匯入程式、再用新數字重新匯入圖）。B 只上傳 `.cs` 的話 Pull 不會被擋，Pull 完再 Discard；B 連 `.meta` 也上傳的話 Pull 會被「本機有修改」擋住，就先 Discard 再 Pull。**不 Discard 的話這 4 個 `.meta` 會一直停在錯的數字**（改程式不會自動重新匯入）。其他隊友要注意的只有「不要把這 4 個 `.meta` 上傳」（會把錯的數字傳上去蓋掉 B 的）；11-20 使用者覺得 Pull 步驟不用寫給全隊。改匯入程式的數字不會讓 Unity 自動重新匯入，B 自己要對 `UchigatanaParry` 資料夾按右鍵 → Reimport 才看得到效果。11-20 已把詳細改法（檔案、行號 19／23／27／31、Reimport、確認 .meta 沒變）寫給使用者轉給 B11-20 請使用者告訴 B：把匯入程式的 PPU 改成跟 `.meta` 一樣，或刪掉匯入程式。（Claude 之前用程式的數字做疊圖 `下載/彈刀疊圖比較.png`、說「B 畫小了」，不準確）小問題：Finish 停住時被打不會閃紅（Visual 被藏起來）；彈刀中和收刀時角色還能移動（彈刀窗口不鎖移動），固定的弓步／蹲姿圖會「滑」過去；空中彈刀也是地上的弓步圖；Finish 原本只認滑鼠左鍵結束 → 11-20 A 代改成 Player/Attack（見「環境」）；只有打刀、大劍還沒有。11-20 整理給使用者轉給 B
- **B**：11-17 武器選擇（武器**漂浮在玩家身後**）；11-24 **打刀攻擊** `Weapons/UchigatanaComboAttack.cs`（7 段連擊＋刀光、R 鍵大招、打中發 `PlayerDamageDealt` 累積大招）；12-01 大招改四連斬（`bb5609e`）；**12-10～12-13 大劍（Longsword）：連擊、大招、按住格擋**（見最上面 12-13 那段）。B 11-24 的「攤販修改」順手動了 C 的 31 個 Boss 圖 `.meta`，只是 Unity 自動加的 WebGL 設定，無害
- **C**：11-24 交了 Boss Prefab（`Boss/Boss.prefab`、`Boss/Animations/` 5 段動畫、`Editor/BossPrefabBuilder.cs`）。**12-01 起由 A 代改**（C 同意），見待辦
- **D**：Main／Test_D、HUD、標題、走廊、暫停、勝敗、手繪背景都完成；11-17 走廊往右走進出口就開戰；11-24 Main 接上 C 的 Boss（`fc26e01`，BossSpawn y -1.9＝Boss 腳底在中心下方 0.8）；12-01 鏡頭震動、音樂音效
- **場景**：`Main` **可以從標題完整打到勝敗**（11-24 起）。`Test_D` 的 TEST TOOLS → C BOSS 仍是 D 的橘色方塊＋C 的程式（沒動畫）。要看 B 的打刀彈刀動畫：開 `Main` → 走廊選打刀（F）→ 右鍵（D 的場景，離開按 Don't Save）
- **要看隊友新東西**：請使用者按 **Fetch origin**（先別 Pull），或 Claude 先說明、再自己用命令列 Fetch（12-14 起應該可以，見「環境」的 Git）→ Claude 用 `git log HEAD..origin/main --stat` 看。
- **隊友改了 A 搬走或也在改的檔案時**：`git diff HEAD origin/main -- <路徑>` 看隊友改了什麼 → 抄進自己的檔案 → 自己新增的段落不要放在隊友也有改的位置（例如都加在檔案最後）→ 用 `git merge-file` 在 scratchpad 模擬三方合併確認 0 衝突 → 才讓使用者 Commit → Pull → Push（11-17 Bow.prefab 就是這樣合併成功的）。

## 待辦
> **下次對話從這裡開始**（2026-12-10 交接給 Codex、12-13 Claude 接回來；接手的是 Codex 或 Claude 都先看這段）
>
> **12-15 晚上接手｜Test_A 的場地與手動出招**
> - 依使用者截圖停用 Test_A 的 Shooter 與 TestTargetDummy，連同碰撞、射擊和靶子文字一起關閉。已核對兩個場景物件為停用，尚未重新試玩。
> - Test_A 的 Main Camera 已掛 D 的 SoundManager，沿用正式 Boss 攻擊音效。Unity Play Mode 已驗證 B 叫出 Boss 後按 3，蓄力和開火依序請求並載入 sfx_laser_charge、sfx_laser_fire。尚未由使用者試聽。
> - **12-15 晚上 Claude：Test_A 接上 Main 的音樂和鏡頭震動**（使用者「把test A接上main裡有的音效與音樂等」）。音效本來就走攝影機上的 SoundManager（彈刀、受傷、打中 Boss、Boss 招式、武器、雷射）。音樂：SoundManager 沒有 GameFlowController 不會換曲，`TestAHelper` 自己播（沒叫 Boss＝`bgm_menu`、Boss 出生發 `BossPhaseChanged(1)`＝`bgm_battle`、進二階段＝`bgm_battle2`、Boss 倒下／玩家死＝音樂淡掉＋勝利／失敗音效），兩個音源交叉淡化 0.8 秒（照 SoundManager）、音量吃遊戲設定的音樂／音效音量；勝負音效掛在 TestAHelper 自己身上（自動重來刪掉攝影機時不會斷）。鏡頭震動：`TestAHelper` 在 Main Camera 沒有 `CameraShake` 時加上（Main 是 D 的 GameFlowController 加的）。**沒接的**：D 的 `HitFeedback`（頓幀、Boss 閃白、傷害數字、手把震動）要 GameFlowController 判斷「戰鬥中」才作用；二階段拔劍時音樂壓低一下（`SoundManager.DuckForSwordDraw`，只在 GameFlow 的戰鬥狀態有效）；勝利舞。只改 `Player/Testing/TestAHelper.cs`。命令列編譯 0 錯誤；Codex 額度用完（12-16 03:04 恢復）沒審查。使用者還沒試、還沒上傳
> - Play 時載入 Main 的 BattleArcade 背景和石台。B 叫出 C 的 Boss，預設原地面向玩家；M 切換自動出招，T 重來會恢復手動。沿用 Claude 留下的 TestAArena 和 Boss 待機支援。
> - 左上角依階段列出招式。上排和右側數字鍵盤都可用。一階段 1～6 是攻擊，7 或 P 進入含月光大斬的轉場。二階段 1～9 直接按，第 10～14 招先按 0 再按個位數，依序為開場兩刀、上挑斬、拱門落劍、銀線、殘影追斬。等當前招式收完再選下一招。
> - 靶子的大招累積數字改放右上角，避免蓋住左上的按鍵。走廊練習砲台與 U／L2 一鍵充能已包含在 cf394f1。
> - 驗證：在 Unity 的 Game 視窗看到手繪拱廊、石台和一階段第 5 招。另在暫存副本用 Unity Play Mode 走實際鍵盤處理，確認 B 叫出後 4 秒內位置不變、一階段 6 招加轉場與二階段 14 招全部進入對應狀態且各自回到待機。最終 C# 編譯 0 錯誤。使用者尚未回報完整試玩結果。
>
> **最新現況（12-15 下午，Claude 接手 Codex 的練習室）**
> - 使用者：「訓練台要加個按鍵可以一鍵充能，然後木樁改成砲台」→ 木樁換成砲台（使用者自己用 ChatGPT 生的圖）、加一鍵充能（U／L2／畫面按鈕）。內容見「玩家」一節的「走廊練習室」
> - 命令列編譯 0 錯誤；Codex 審查 7 項，採用 4、不採用 3（見「走廊練習室」）。**使用者還沒在 Unity 試、還沒上傳**。Unity 15:52 剛好在 Claude 改到一半時編譯過一次（Console 有 `PracticeDummy could not be found` 的紅字），之後 Unity 自己重新編譯成功了、也匯入了砲台圖（16:04 產生 `PracticeTurret.png.meta`）；審查後的修改 Unity 還沒編譯
> - **12-15 16:26 使用者自己 Commit＋Push 了**（`cf394f1`「新增訓練室」，14 個檔案；**舊木樁圖 `PracticeDummy.png`＋`.meta` 也一起傳上去了**，Claude 原本建議先不傳。要刪的話要再傳一筆刪除）。上傳前使用者有沒有在 Unity 試過，沒說
> - （上傳前列的清單）上傳時要勾：`Player/PracticeTurret.cs`＋`.meta`（從 `PracticeDummy.cs` 改名）、`Player/Resources/PracticeTurret.png`＋`.meta`、`Player/CorridorPracticeRoom.cs`、`Player/PracticeRoomHud.cs`、`TEAM_RULES.md`（手把配置補一句練習室的鍵）、`CLAUDE.md`，加上 Codex 上午的 `PlayerController.cs`、`CorridorPracticeRoom.cs.meta`、`PracticeRoomHud.cs.meta`、`Resources.meta`。舊的 `Resources/PracticeDummy.png`＋`.meta` 要不要刪，等使用者決定
> - 群組要講：練習室多了 U／L2（一鍵充能），L2 原本沒人用；正式戰鬥沒變。跟 D 講：練習砲台借了 `BossBulletMoonfire.Break()`。跟 C 講（可選）：`BossBullet.lastFireTime` 在編輯器裡會讓下一次 Play 一開始沒有發射音（見「走廊練習室」的審查結果）
>
> **最新現況（12-15，Codex）**
> - 左側練習室、木樁與可開關的零傷害黃紅彈已完成，詳見「走廊練習室」。使用者尚未回報親自試過最終版。未 Commit、未 Push。
> - Codex 已用 Unity Main Play、實際滑鼠點 START FIRE 和模擬手把驗證。黃、紅彈各擊中一次，HP 都是 100，黃彈被打刀彈回，△ 可停射及再開，回走廊會清彈。打刀、大劍、弓實際打滿大招並按 R2，各造成 90 傷害。三次回走廊、換武器、暫停再繼續、從暫停回標題、重新進場後帶著練習累積的能量開戰歸零皆通過（Editor.log 最後一輪 `[RoomTest] PASS`）。沒有另測實體手把或出 Build。
> - 前一輪入口檢查在 LateUpdate 前讀到 THE ARENA，改到影格結束讀取後是 THE ARMORY，畫面也已確認。已停止 Play 並移除所有臨時測試碼，`TestSceneBuilder.cs` 與測試前逐位元組相同。
>
> **最新現況（12-14 下午）**：
> - 使用者接著要：「投技在版邊或平常都使得出來」「一階段也要是投技，只是裂隙的範圍變小」「摔到地上時角色會再多翻一次，不用」「摔到地板上後角色自己再爬起來，爬起來後 boss 才繼續攻擊」→ 做好、命令列編譯 0 錯誤、Codex 審查 7 項（採用 3、部分採用 1、不採用 3）。**使用者還沒試、還沒上傳**（6 個程式＋`Boss/PROMPTS.md`＋`CLAUDE.md`；沒有新檔）。內容、試法見隊友狀態最上面那段
> - 上傳前要先問使用者（這次沒說「做完自己推」）
> - 群組要補講：C＝`BossController.cs` 的選招又改了（裂地騰躍平常也會出）；D＝`-check-rotation` 可能更長、`DuelSwordRig.Escape.cs` 多一個 `EndThrowUnarmed`
>
> **最新現況（12-14）**：
> - **Boss 二階段也有脫身招式，炸地騰躍改成「裂地騰躍」＋投技**（使用者 12-14：「二階段也要有這些動作，甚至變更快更有威脅，炸地翻騰變成全部地板的…掉進了空間裂隙，會中boss的投技」）：做好、命令列編譯 0 錯誤、Codex 審查 12 項（採用 9、部分採用 2、不採用 1）。**Unity 還沒匯入、使用者還沒試**。內容、試法見隊友狀態最上面那段
> - 使用者說「做完自己推到github上」→ Claude 用命令列把 12-13 的跳過轉場、一階段脫身招式和 12-14 的這些一起 Commit 在 main 上（沒開分支，全隊都直接傳 main），**用命令列 Push 成功（`3d9d5c4`，40 個檔案）**。原本以為命令列沒有登入憑證，結果可以（見「環境」的 Git）
> - 使用者點回 Unity 前先確認沒在 Play。Unity 會匯入 `DuelThrowPoses.png` 和 3 個新程式（`.meta` Claude 先照 Unity 的格式寫好了）；匯入後 GitHub Desktop 如果出現 `.meta` 的修改，是 Unity 改寫的，照 Unity 的上傳
> - 群組要講（12-14 寫了草稿，問使用者貼了沒）：C＝改了 `BossController.cs`（選招、`TransitionToState` 1 行）、`Boss.controller`；D＝借 `SpaceRift.shader`、`DuelSwordRig` 多一個 partial 檔讀 private 欄位、`-check-rotation` 可能變長；B＝被抓時武器程式會關掉再打開、格擋擋不了投技
> - 空間裂隙是 **D** 做的（使用者以為是 C），回覆時有講
>
> **最新現況（12-13）**：
> - Claude 接回來時 `git status` 乾淨：Codex 12-10 改的臺座和 `CLAUDE.md` 使用者已上傳（`1372a2b`）
> - B 12-10～12-13 傳了**大劍**（連擊、大招、按住格擋）和「衝刺時子彈直接穿過」，**改了 A 的** `PlayerController`、`PlayerDash`、`PlayerHealth`、`PlayerParry`、`TestProjectile`（見隊友狀態最上面）。使用者 19:39、21:40 Pull 了
> - **二階段轉場可以跳過**（使用者「把boss的二階段改成可以跳過」）：12-13 做好、編譯 0 錯誤，使用者試過說「看起來沒有問題」（試的是 Codex 審查前的版本，見隊友狀態），12-14 跟脫身招式一起上傳（`3d9d5c4`）。內容見隊友狀態「12-06 深夜 A 在 D 的轉場上加了過場演出」下面的 12-13 那段。檔案在 `Boss/`，群組要跟 C、D 講
> - **Boss 一階段脫身招式**（使用者：被近戰逼到邊界只會後跳，要加帥氣的射擊動作離開邊界、畫圖用 Codex）：12-13 做好、命令列編譯 0 錯誤；使用者 12-13 深夜在 Test_A 試過（按 H、G 好幾次，0 錯誤），接著要二階段也有（見上面 12-14）；12-14 一起上傳（`3d9d5c4`）。內容、試法見隊友狀態 12-13 那段
> - 原本的全隊期限是 12-11；12-13 B 還在傳新功能，期限有沒有延後沒確認
> - 還在等使用者回答：GitHub Desktop 跳出的憑證警告（見踩過的坑）是在哪個網路出現的
>
> **最新現況（12-10）**：
> - ⚠️ **全隊期限 2026-12-11（12-10 寫的時候是明天）**：現在是「修 bug、出 Build、交件」階段，**不要再加新功能**，只修使用者回報的問題
> - 上次 Pull 到 `0fbf8aa`。本機目前有 `Main.unity` 的臺座修改和 `CLAUDE.md` 的交接紀錄，尚未上傳。（12-13：已上傳 `1372a2b`）
> - **12-10 Codex：武器臺移進走廊背景的壁龕**（使用者回覆 D 已同意）：只改 `Assets/_Game/Scenes/Main.unity` 的 `CorridorTemplate`。先停用三個臺座的 `BoxCollider2D`，再把臺座和 `WeaponSlot` 移到三個石拱門中央（x = -7.9、0、7.9），臺座稍縮小，Sorting Order -25，選武器仍按 F／△。使用者試玩截圖指出臺座底部貼在後牆石沿，應與主角腳下的地板齊平。依走廊地板碰撞框頂面 y = -2.7、臺座圖的透明留白與縮放，將三座臺座和 `WeaponSlot` 一起下移 0.48 單位（臺座 Transform y = -2.38，掛點 y = -1.38）；已核算臺座可見底緣約 y = -2.70。使用者再試時畫面仍舊，查到 Unity 的 `Temp/__Backupscenes/0.backup` 裡三組臺座座標都是舊 y = -1.9，三組武器掛點都是舊 y = -0.9，磁碟上的 `Main.unity` 有正確新值；記錄中 Unity 匯入檔案後仍從 Play 備份載入。請停止 Play，在 Project 視窗開一次 `Test_A` 再雙擊 `Main`，若提示儲存先取消，避免舊場景蓋回檔案。已從 Unity 紀錄確認使用者切到 Test_A 再重新載入 Main，之後進入過 Play。使用者希望顏色跟之前一樣，已把三座臺座的 Sprite Renderer Color 恢復成白色（使用原圖色彩），高度等場景座標維持修正值，顏色這版尚待重載試玩。
> - **12-10 Codex：確認大招條跨階段繼承**：正式 `Main` 的 Boss 轉場只發出 `GameEvents.RaiseBossPhaseChanged(2)`，弓和打刀的蓄力與 HUD 快照保留，過場黑邊和特寫可以暫時蓋住 HUD。只在開新一場或實際施放大招時清空，施放大招打到半血時看到 0% 是已消耗。用實際 `GameEvents.cs` 和 `MeterSnapshot.cs` 跑命令列測試，0%、60%、100% 都保留，開新一場歸零。遊戲程式無需修改，Unity 實際試玩待確認。
> - A 自己的東西都完成並上傳了：弓、弓的大招（12-07 重做版）、手把配置、連續衝刺、二階段轉場（用 12-06 晚上的版本＋A 的過場演出）、雷射、難度選擇
> - 12-09～12-10 Pull 進來的都是 D 的：Boss 音效、暫停鍵圖章、勝利舞修圖和特寫（見隊友狀態最上面兩段），都沒動 A 的檔案，Unity 編譯 0 錯誤
> - 已知小問題（不影響正式遊戲，使用者沒要求修）：Test_A 裡雷射沒聲音（D 12-07 改的，`BossBullet.PlayLaserSound`，C 的檔案）
> - 還在等使用者回答的（不急，問到再更新）：群組訊息有沒有貼（給 D：轉場換回昨晚的版本；給 B：改了 `UchigatanaComboAttack.cs`；給 C、D：雷射＋難度）；連射全中扣 45 會不會太痛；月光火球紅彈是不是紅色箭頭（大劍做不做：12-13 B 做了）
> - **出 Build** 是 D 的工作（正式場景、`ProjectSettings` 歸 D）；使用者要幫忙時，先確認 D 那邊的做法，不要自己改 `ProjectSettings/`
>
> **現況**：
> - **`Main` 可以從標題完整打到勝敗**：Boss 倒下後慢動作 → 死亡動畫 → 勝利舞 → 勝利視窗。A 排定的都完成（跳躍、弓、拉弓／衝刺圖、PS 手把、箭拖尾）。B：打刀攻擊＋大招有了；大劍 12-10～12-13 做了（連擊、大招、按住格擋）。C 的 Boss 12-01 由 A 代改（C 同意），12-02 D 把 Boss 攻擊動畫改成 24 fps＋收尾（A 交接文件要找人做的事，D 做完了）。D 12-01～12-02：鏡頭震動、音樂音效、打擊手感（頓幀、閃白、傷害數字、手把震動）、勝利舞、標題／暫停／結算重做、試玩選單、**連續彈刀（改了 A 的 `PlayerParry`）**，見隊友狀態
> - **GitHub**：12-01 的都已上傳（`bda0119`、`de25b04`、`c598bad`、`f0ef347`）；12-03 已 Pull D 的 10 筆（到 `2420b38`）；**12-03 20:32 上傳 `d264551`**「弓的大招「幻想崩壞箭」＋打刀大招手把 R2＋搖桿回彈保護」（44 個檔案：弓的大招 3 支程式＋特效圖、`BowWeapon`、`PlayerHealth`、`PlayerController`、`TestAHelper`、`TUNING.md`、B 的 `Uchigatana.prefab`、`TEAM_RULES.md`、`RECOVERY_ANIMATIONS.md`、`CLAUDE.md`；暫時的檢查程式上傳前已刪），同時合併 D 的 12 筆（`102c160`），已 Push；**12-04 12:10 上傳 `bd037c6`**「Boss 狙擊改雷射＋難度選擇（標題畫面）＋二階段砍完接彈幕」（10 個檔案），同時合併 D 的 `50e59f6`（`d82ace9`），已 Push；**12-06 21:25 Pull D 的 6 筆**（fast-forward 到 `860b712`，二階段轉場重做＋月光大斬）；**12-06 22:41 上傳 `33a2f6d`**「二階段轉場加過場演出；轉場中打 Boss 不累積大招」（18 個檔案）；**12-07 12:21 Pull D 的 6 筆**（fast-forward 到 `69bdff5`，見隊友狀態 12-07）
> - **上傳**：**連續衝刺**已上傳（`af870ad`「連續衝刺：拿掉衝刺後的僵直和冷卻」：`Player/PlayerDash.cs`、`Player/PlayerController.cs`、`Player/Player.prefab`、`Player/TUNING.md`；使用者試過說「衝刺很好」）。**二階段舊招加回去**（12-03 晚上，見隊友狀態 D 那一段）**使用者說「先傳上去」，已上傳 `8e41591`**（14 個檔案＋`CLAUDE.md`）。**12-04 中午上傳 `bd037c6`**：★ 的 7 個檔案（`Boss/BossController.cs`、`Boss/BossBullet.cs`、新檔 `Boss/BossDifficulty.cs`＋`.meta`、`UI/GameHud.cs`、`UI/TitleMenuButton.cs`、`Player/Testing/TestAHelper.cs`），加上 `Boss/Tools~/preview_duel_blade.ps1`（疊劍預覽工具）、`Boss/PROMPTS.md`、`CLAUDE.md`。**12-06 22:41 上傳 `33a2f6d`**（18 個檔案）：大招條只算 Boss 真的少掉的血（`Weapons/Bow/Arrow.cs`、`UltimateArrow.cs`、B 的 `Weapons/UchigatanaComboAttack.cs`）＋過場演出（新檔 `Boss/DuelCinematic.cs`、`Boss/BossController.Cinematic.cs`、`Boss/DuelSwordRig.Cinematic.cs` 和它們的 `.meta`、`Boss/Resources/DuelTrial/CutinAwaken.png`、`CutinOath.png`＋`.meta`；改了 D 的 `Boss/BossController.Duel.cs`、A 的 `Player/PlayerController.cs`、`Player/PlayerDash.cs`、`Boss/PROMPTS.md`）＋`CLAUDE.md`。**12-07 14:40 上傳 `927ebab`**（弓的大招重做＋二階段轉場換回昨晚的版本）：
>   - Claude 列了兩批（① 弓 34 個、② 轉場 9 個，建議 ② 先跟 D 講好再傳），使用者放在同一個 commit `e83ec8f`（43 個檔案）
>   - Pull 時跟 D 13:57 的 `2e5d9e4`（拔劍修正）在 `BossController.Duel.cs`、`DuelSwordRig.Moon.cs`、`PhaseTwoTrialProbe.cs` 衝突 → 使用者選「還是用昨晚的」→ Claude `git checkout --ours`＋`git add` 這 3 個（9 個轉場檔都＝`33a2f6d`）、平常和 `PHASE_TWO_TRIAL` 兩種設定命令列編譯 0 錯誤 → 使用者完成合併 `b712f4b`
>   - Push 被擋（Newer commits on remote：D 14:33 又傳了配樂 `0979a05`）→ Fetch、Pull 自動合併 `927ebab`（沒衝突，配樂沒改程式）→ Push 成功
>   - 12-07～12-10 整理的 `CLAUDE.md`：12-13 前已上傳（`1372a2b`）
>   - 當時列的兩批（留作紀錄）：
>   - ① **弓的大招重做**（使用者試過、要上傳；34 個檔案）：改了 `Weapons/Bow/BowUltimate.cs`、`BowUltimateFx.cs`、`UltimateArrow.cs`、`Player/TUNING.md`、`CLAUDE.md`；新檔 `Weapons/Bow/BowUltimateStage.cs`、`Resources/BowUltimate/BowUltimateAdditive.shader`、`BowUlt_Sigil.png`、`BowUlt_Burst_0～5.png`、`BowUlt_Star.png`、`BowUlt_Beam.png`、`BowUlt_Shade.png`、`Weapons/Bow/PROMPTS.md`（都有 `.meta`，Unity 都讀過了）、`Weapons/Bow/Reference~/` 2 張 Codex 原圖、`Weapons/Bow/Tools~/build_ultimate_fx.ps1`
>   - ② **二階段轉場換回昨晚的版本**（使用者 12-07 下午說「轉場可以上傳」，Claude 理解成要傳現在電腦上的昨晚版本）：9 個檔案＝「二階段轉場比較」換的那些（見「工具」）。會把 GitHub 上 D 12-07 的轉場修改換回去 → Claude 建議先跟 D 講好再傳、跟 ① 分開 Commit（D 要退回也比較好退）
>   - `8e41591` 的內容：
>     - 程式：`Boss/BossController.cs`、`.Duel.cs`、`.RisingCut.cs`、`Boss/DuelSwordRig.cs`、新檔 `Boss/BossController.Melee.cs`＋`.meta`（Unity 產生的）、`Player/Testing/TestAHelper.cs`（按 4～9）
>     - 圖：`Boss/Resources/DuelTrial/DuelMeleePoses.png`＋`.meta`（Claude 寫的）、`Boss/Reference~/DuelMelee_SheetA_Codex.png`、`DuelMelee_SheetB_Codex.png`
>     - 其他：`Boss/PROMPTS.md`、`Boss/Tools~/build_duel_melee.ps1`
>     - 上挑斬刀刃朝上、轉場瞬移＋慢慢拔劍是上傳前最後改的，**使用者還沒試**
> - **弓的大招「幻想崩壞箭」完成**：能放、能打，**螺旋劍看得到了**（12-03 晚上第六輪：原因是共用的 `Sprites/Default` 材質，改用 URP 的 Sprite-Unlit-Default；使用者在 Main 確認，截圖是銀色的劍，大招把 Boss 打進二階段、之後打倒 Boss）。細節見「弓」一節
>
> **接手後先做**
> ◇ ✅ **12-07 弓的大招照參考影片重做：使用者下午試過，14:40 已上傳 `927ebab`**（內容見「弓」一節最後）。下面是當時的試法：
>   - 先停止 Play → 點一下 Unity 讓它編譯、匯入新圖（會產生 `BowUltimateStage.cs.meta`、`BowUltimateAdditive.shader.meta`、`PROMPTS.md.meta`）→ Console 不能有紅字
>   - Test_A ▶ → **U**（大招條滿）→ **R** 或手把 R2：看暗場、法陣、成劍、化箭、拉滿、放箭。按 **B** 叫 Boss → U → R：看飛行、插進去、天上的光、爆炸（Boss 300 → 210）
>   - 施放中按 Q 收弓：大招條要退還、暗場要亮回來
>   - Main（鏡頭推近、震動、聲音只在這裡有）：BossGame → D 試玩 → 拿弓直接進戰鬥 → 拉滿射 Boss 5 發 → R2。**再試一次用大招打死 Boss**（看勝利舞時畫面上沒有定住的暗場或爆炸的光）、施放中按暫停再繼續
>   - 要調照 `Player/TUNING.md` 的 Ultimate 表（太慢：Gather Time、Forge Time 設 0；爆炸太大：Explosion Visual Scale）；法陣、火球的樣子不喜歡 → 改 `Weapons/Bow/PROMPTS.md` 的提示詞請 Codex 重畫（每張用掉使用者 1 張額度）
>   - 使用者說「試過了」→ Claude 列了上傳清單 → 已上傳（經過見上面「上傳」）
> ◆ **12-06 D 重做的二階段轉場＋新招「月光大斬」，使用者還沒看**（內容見隊友狀態 12-06 那段；12-07 D 又改了鏡頭和時間，見隊友狀態 12-07）：
>   - **12-07 使用者比較了「昨晚的轉場」和「D 今天的轉場」，選了昨晚的，14:40 已上傳（`927ebab`）**（工具見「工具」的「二階段轉場比較」）。換回去的：D 12-07 的爬起來動畫變快、一個運鏡、拔劍加快、13:57 的拔劍修正（`2e5d9e4`）、月光大斬的時間、D 改的 A 的過場演出（停格跟著新動畫、月光變淡、光改在 Boss 後面）、D 的兩個測試。D 12-07 其他的（月光火球、場地效果、連射每發扣血、勝利舞、新配樂）都在。**還要做**：問使用者群組跟 D 講了沒（12-07 Claude 寫了訊息草稿）；D 之後再改這 9 個檔案的話，雙方 Pull 時會衝突（解法照 12-07 這次）。12-07 晚上 D 接著昨晚的版本加了音效（沒把轉場改回去），12-09 Pull 沒衝突
>   - **12-07 D 的新東西也一起試**：
>     - 一階段的**連射**：3 發全中現在扣 45（以前 15）。Test_A ▶ → Q → B（不要按 I）→ 等 Boss 直線連射 3 發；太痛的話要不要請 D 改回，使用者決定（`PlayerHealth` 是 A 的檔案）
>     - **月光火球子彈**：一階段扇形黃紅混在一起時，紅彈要是紅色箭頭（變成金色水滴＝共用材質的問題，見隊友狀態 12-07）
>     - **勝利舞** 12 秒版（Main 打倒 Boss，或 D 試玩選單「Boss 直接打倒」）
>   - 試法：Test_A ▶ → Q 收弓 → B 叫 Boss → I 無敵 → 2。會看到：倒下 → 爬起來 → 瞬移到劍旁 → 拔劍 → 轉身揮出月光波；揮刀前手上**黃光**＝可以彈
>   - 試彈刀、衝刺躲，再拿弓射月光波（D 寫成箭可以打碎它）
>   - **12-06 修好「轉場中打 Boss、打碎月光波也會累積大招條」**（弓＋B 的打刀，見隊友狀態 12-06 那段），使用者還沒試。試法：弓＝Test_A ▶ → B → I → 2 → 轉場中一直射 Boss，左上角大招條不動；轉場結束後射中才會加。打刀＝Main ▶ → BossGame → D 試玩 → 拿打刀直接進戰鬥 →「Boss 扣 24 血」按 7 次進二階段 → 轉場中一直砍，HUD 大招條不動。已上傳 `33a2f6d`；問使用者群組跟 B 講了沒（改了 B 的 `UchigatanaComboAttack.cs`）
>   - 覺得不對要先跟 D 講（是 D 的程式）
>   - **12-06 深夜 A 加的過場演出（參考 Ludwig）跟 D 的轉場一起看**（見隊友狀態 12-06 那段）：
>     - 試法同上（Test_A ▶ → Q → B → I → 2），會多看到黑邊、變暗、劍先發光、兩張特寫；鏡頭拉回時玩家才能動
>     - 要調：`Boss.prefab` → Boss Controller 的「二階段轉場的過場演出（12-06 A）」欄位；不喜歡就取消勾 `Transition Cinematic`，回到 D 原本的
>     - **要使用者決定**：B 的打刀連段那一行要不要改（見隊友狀態）
>     - 已上傳 `33a2f6d`；D 12-07 已經接著改（見隊友狀態 12-07），D 有看到。改了 B 的檔案的話要跟 B 講
> ★ **雷射＋難度＋二階段砍完接彈幕（12-04 做完、編譯 0 錯誤、Codex 審查過、使用者試過說「不錯」；已上傳 `bd037c6`）**。使用者要求（12-03 深夜）：狙擊改雷射（不能彈、只能閃、射一瞬間、要有紅光）、二階段攻擊完有時馬上接彈幕、難度選擇器（最難「攻擊一直放」）。計畫檔 `~/.claude/plans/twinkling-inventing-wirth-of-1c3313b0-adee-4680-9635-5de663c2ffa0.md`（研究筆記 `boss-laser-difficulty.md`）。使用者 12-04 定的：
>   - **難度**：標題畫面 Start 和 Quit 中間一列「◀ Normal ▶」（點一下＝下一級、←→／十字鍵左右切換、↑↓ 三列循環）。Easy／Normal／Hard／Hell，每次 Play 從 Normal 開始（新檔 `Boss/BossDifficulty.cs`，`SubsystemRegistration` 重設；沒動 `Core/`）。`BossController` 的 Difficulty 欄位（Inspector 可調）＝招式之間的空檔倍率／收招倍率／二階段砍完接彈幕：Easy 1.5／1.3／不接；Normal 1／1（＝原本）／25% 接 5 發扇形；Hard 0.6／0.7／40% 接 3 波彈幕；Hell 0（不停）／0.4／70% 接 3 波彈幕。D 的招（開場兩刀、上挑斬、拱門、銀線）內部時間不變；預告（紅線、紅光、黃光）每一級都一樣
>   - **接彈幕**（`TryFollowUp`）：只接在近身快斬、突進斬、跳砍、上挑斬之後；玩家 2.5 格內先後跳再射（`afterBackstep`，落地還是太近就不射）、背後是牆不接；不經過 D 的輪替計數
>   - **雷射**（原本的狙擊：`SnipeRoutine`、`FireLaser`、`LaserLength`）：紅線跟著玩家 0.85 秒 → 停住閃 0.1 秒 → 開火；開火前 0.35 秒手上閃紅光；不能彈，只能抓紅光衝刺躲；扣 20、粗 0.35、只在開火那一刻判定、碰到牆或地面就停；聲音 `BossBullet.PlayLaserSound`（紅色子彈的聲音降調）。`snipe*` 欄位刪了，列舉值 `BossState.SnipeAttack` 沒改名（D 和動畫程式有用到）
>   - **改到的檔案**：C 的 `Boss/BossController.cs`、`Boss/BossBullet.cs`（C 同意 A 代改）；D 的 `UI/GameHud.cs`、`UI/TitleMenuButton.cs`（使用者決定改、做完通知 D）；新檔 `Boss/BossDifficulty.cs`；`Player/Testing/TestAHelper.cs`（1＝雷射、0＝換難度）
>   - **Codex 第一次審查**：5 項採用 4 項（雷射找牆改用跟判定一樣粗的圓、後跳落地重查距離、Test_A 強制出招時清掉排好的射擊、3 波彈幕最後 0.4 秒也乘收招倍率）；不採用「Normal 不要接彈幕」（使用者已決定 Normal 25%；是 Claude 的審查指示寫成「Normal 跟修改前完全一樣」才被提出來）。Codex 的 diff 順手拿掉「發射點一開始就卡在牆裡時，那面牆不算」，Claude 保留（不然 Boss 貼牆時雷射長度 0、整招打不出去）
>   - **試玩**（12-04 中午）：Unity 11:56 編譯了最新版（含 Codex 修正）。紀錄檔：Test_A 按了 I、B、1（雷射 5 次）、3、2、5；Main 拿打刀打倒 Boss（同一次 Play 有兩次「Boss 擊敗！」，應該是打了兩場：程式擋住同一隻 Boss 不會死兩次）；**0 錯誤、0 例外**。使用者回「不錯」。標題選項的字型 `UI/Fonts/Spectral-Regular.ttf` 有 ◀ ▶（查字型檔確認，見「工具」；它沒有 ◄ ►）。紀錄看不到標題有沒有切換難度（Main 沒有 TestAHelper）
>   - ✅ **已上傳** `bd037c6`（12-04 12:10，10 個檔案；同時合併 D 的 `50e59f6` → `d82ace9`，已 Push）。**還要做**：問使用者群組訊息貼了沒（12-04 寫好了：給 C＝狙擊改雷射、難度、砍完接彈幕、`-cBossTests` 沒跑過；給 D＝標題加難度、改了 `GameHud`／`TitleMenuButton`、`-check-rotation` 估計約 40 → 44 秒、沒實際跑過）
>   - 注意：Hell 收招 ×0.4 會切掉部分收刀動畫（刻意的）；紅線停住的 0.1 秒剛好跳起來也可能躲掉（要更嚴格就把 `laserLockTime` 改 0.05）
> 0. **二階段舊招加回去＋劍翻面＋新姿勢**（12-03 晚上，見隊友狀態 D 那一段）：請使用者先點 Unity 讓它讀新圖、產生 `BossController.Melee.cs.meta` → Test_A ▶ → Q 收弓 → B → 2 → 看拔劍、開場兩刀、待機時刀刃朝下 → 等它自己出招（舊招和 D 的招都會出）→ 按 3／4／5／6 個別看跳砍、突進斬、快斬、後跳（I＝無敵）→ Main 看拱門落劍。要調：比例 `legacyAttackChance`（Boss.prefab 的 Inspector）、劍的角度在 `BossController.Melee.cs`、握點在 `DuelSwordRig.Grips`。使用者試過刀刃朝下 OK，12-03 晚上說「先傳上去」已上傳（見上面「上傳」）。**還要做**：問使用者試上挑斬刀刃朝上（Test_A 二階段待機按 7）；轉場 12-06 被 D 重做了（慢慢拔劍、`SwordPullTime` 已刪），改看上面 ◆ 的新轉場；群組跟 D、C 講（12-03 寫了草稿，問使用者貼了沒）
> 1. ✅ **螺旋劍看得到了**（12-03 晚上第六輪修好、使用者在 Main 確認；檢查程式已刪）。剩下：`Logs/BowUltimateCheck`（檢查時存的截圖，Logs 不會上傳）12-03 問過使用者要不要刪，看回答
> 2. ✅ **搖桿回彈**：12-03 晚上使用者說試過了（沒回報問題）。另外**連續衝刺**（12-03 晚上改的，見「玩家」一節 `PlayerDash`）：✅ 使用者試過說「衝刺很好」，已上傳 `af870ad`；群組要講（每下無敵、空中無限會影響 Boss 的難度，C、D 設計招式時要知道）
> 3. **弓的大招整體試玩**（劍看得到之後）：Test_A ▶ → **U**（左上角大招條 READY）→ **R** 或手把 R2；按 B 叫 Boss 再 U → R，Boss 血 300 → 210；施放中按 Q 收弓，大招條要退還；**T 重來**（以前是 R）。Main：選單 BossGame → D 試玩 → 拿弓直接進戰鬥 → 拉滿射 Boss 5 發 → HUD 的 SUPER READY → R2（鏡頭震動、頓幀、聲音要在 Main 才有）。要調就照 `TUNING.md` 的 Ultimate 表
> 4. ✅ **上傳**：12-03 已上傳（`d264551`，合併 `102c160`）。**群組訊息**：12-03 Claude 寫好了（三段：弓的大招 R／R2、總傷害 90；手把 R2＝大招、改了 B 的 `Uchigatana.prefab`；SpriteRenderer 不要共用 `Sprites/Default` 的經驗），問使用者貼了沒
> 5. ✅ **R2 大招**：12-03 已上傳（`d264551`），12-03 晚上使用者說試過了（沒回報問題）。以下是當時的紀錄：試法：開 Main → ▶ → **BossGame → D 試玩（Play 中）→ 拿打刀直接進戰鬥** → R1 砍 Boss 約 8 刀到大招條 READY → 按 R2 放四連斬（Inspector 確認：`Uchigatana.prefab` → Uchigatana Combo Attack → Tuning → Ultimate Action 有 R 和 Right Trigger）。OK 就上傳上面 4 個檔案，群組貼 12-03 寫的訊息：「手把配置更新：R2＝大招。打刀大招加了手把 R2（`Uchigatana.prefab` 的 Ultimate Action 多一個 Right Trigger），鍵盤 R 沒動；`TEAM_RULES.md` 的手把配置也改了。以後弓、大劍的大招也用 R2。」
> 6. **12-03 Pull 進來、還沒在 Unity 看過的**（問使用者感覺）：D 的**連續彈刀**（D 試玩選單 →「讓 Boss 連射 3 發（全黃、測連續彈刀）」→ 跟著子彈連按右鍵／L1；不喜歡就 `Player.prefab` → Player Parry 取消勾 Chain After Success）；**Boss 新動畫**（Test_A 按 B → 2）；**勝利舞**（Main 打倒 Boss，或選單「Boss 直接打倒」）。還有 12-01 的**彈刀揮空硬直中轉向**（Test_A：Q 收弓 → 右鍵／L1 對空揮 → 馬上按反方向，要能轉身但不會走）
> 7. **（12-03 晚上舊招加回二階段了，姿勢換成新圖，見第 0 項；試過第 0 項再問這項）** 問使用者：突進斬、近身快斬的**黃光彈刀時機**（一閃後 0.15～0.35 秒按）、二階段**近戰比例**（12-01 改完後使用者還沒回報）。要調照待辦「12-01 Boss 二階段近戰」的欄位；**改了的數值要寫進 `Boss.prefab`**（見踩過的坑）
> 8. **C 的新 `BossBullet.cs`（`4e2a501`）**：彈回去打中 Boss 只扣原本傷害（一般 15、狙擊 20；以前 ×1.5 = 22.5／30），也不再讓 Boss 硬直 2 秒 → Boss 300 血要彈 20 發（以前 14 發）；D 的自動測試還是檢查「彈回去扣 22.5」（12-03 確認 D 沒改）。問使用者：群組訊息（12-01 草稿：Boss 改了什麼＋問 C 是不是故意的）有沒有貼、C 怎麼回。是 C 的檔案，C 說是漏掉的、或同意了才改回
> 9. 問使用者群組結果：~~大劍要做還是砍~~（12-10～12-13 B 做了）、B 彈刀動畫的小問題有沒有講（弓的大招已確定 A 做）
> 10. **Boss 全紅子彈**（使用者 12-03 問「會不會連續放紅色彈」；**D 12-03 的改動後二階段不射子彈了，只剩一階段的扇形、連射、狙擊**）：會。每發各自擲骰子：一階段扇形每發 30% 紅、連射 50%（3 發全紅 12.5%）、二階段 5 發扇形 50%、彈幕 70%；狙擊一定黃（**12-04 起狙擊改成雷射：不是子彈、不能彈，只能抓紅光衝刺躲**）。被打到後有 0.6 秒無敵，同一招最多扣 15（彈幕最多 30；**12-07 起連射例外：3 發全中扣 45**，見隊友狀態 12-07）。使用者擔心全紅躲不掉、想加「原地閃避」→ Claude 分析：扇形往 Boss 方向衝刺穿過（約 0.5 秒可以按）、連射用跳的；原地閃避如果一樣 0.2 秒無敵，時機反而比較難抓。建議先試現在的躲法，不夠再改成「每一招至少一發黃色」（只改 `BossController.cs`）。**使用者還沒決定**，接著改做弓的大招
>
> **12-06 做了什麼**：使用者 Pull 了 D 的 6 筆之後問「隊友做了什麼」→ Claude 看 D 的改動（轉場重做＋月光大斬，見隊友狀態）、確認沒動 A 的東西、編譯 0 錯誤 → 使用者說要交接 → 整理 `CLAUDE.md` → 新對話使用者問「D 是不是只動到二階段轉場」→ Claude 讀程式確認：是（月光大斬只在轉場出現一次），轉場約 3.3 → 16 秒；發現轉場中打 Boss 會累積大招條 → 使用者「全部改一改」→ 弓＋B 的打刀改成只算 Boss 真的少掉的血（編譯 0 錯誤、Codex 審查 2 項採用 1 項）。本機還沒上傳：`CLAUDE.md`＋那 3 個程式。深夜（另一個對話）：
> - 使用者給參考影片（Ludwig 二階段轉場 2:21～3:10），要截圖、優化轉場、重畫用 Codex
> - Claude 下載那一段、每 0.5 秒拆一張拼成 9 頁，跟 D 的轉場比較
> - Codex 畫 2 張特寫（各一次）、寫過場演出、命令列編譯 0 錯誤
> - Codex 審查 8 項：採用 6、部分 1、1 項在 B 的檔案待使用者決定
> - 使用者 22:41 全部上傳（`33a2f6d`，含 `CLAUDE.md`）
>
> **12-07 做了什麼**：使用者 12:21 Pull D 的 6 筆 → 問「隊友做了什麼」→ Claude 看 D 的改動（轉場又改、改了 A 的過場演出和 `PlayerHealth`、月光火球、勝利舞，見隊友狀態 12-07）、等 Unity 重開編譯（5 分 32 秒，0 錯誤、匯入沒改寫檔案）、整理 `CLAUDE.md`。使用者想比較轉場 → 做了「二階段轉場比較」工具（見「工具」），逐格比對 D 的爬起來動畫（是抽格、不是重畫）。下午：使用者給參考影片 `mJEHsbFDrT0`、要重做弓的大招、畫圖用 Codex → 截圖拼成 10 頁、跟遊戲逐段對照（表在 `Weapons/Bow/PROMPTS.md`） → Codex 畫法陣、爆炸 6 格（2 張）→ 寫腳本整理、改 4 支程式 → 命令列編譯 0 錯誤 → Codex 審查（9 項採用 5）→ 修正 → Codex 第二輪（3 項採用 1）→ 最後編譯 0 錯誤（見「弓」一節）。之後使用者在 Unity 試過（「試過了 幫我列上傳清單」「轉場可以上傳」）→ Claude 查：紀錄檔 0 錯誤、新檔 `.meta` 都有、`Assets/_Game` 的 GUID 沒重複、GitHub 沒有新的（13:52 自動 Fetch）；發現轉場比較少換 D 的 `PhaseTwoTrialProbe.cs`（`#if PHASE_TWO_TRIAL` 裡用到 D 12-07 新加的 `DrawSourceSeconds`、`RiseStartFrame`、`ReachFrame`、`SalutePlayedFrames`，只傳 8 個的話 D 的試玩 Build 會編譯失敗）→ 工具改成 9 個、「D 今天」固定 `69bdff5`、把它也換成昨晚的 → 加 `PHASE_TWO_TRIAL` 命令列編譯 0 錯誤 → 列兩個 commit 的清單 → 使用者兩批放同一個 commit，Pull 時跟 D 13:57 的拔劍修正衝突 → 使用者選「還是用昨晚的」→ Claude 解衝突、兩種設定編譯 0 錯誤 → 合併後 Push 被擋（D 14:33 的新配樂）→ Fetch、Pull 自動合併 → 14:40 上傳 `927ebab`（見「上傳」）
>
> **12-09 做了什麼**：Unity 開起來跳「Scene Backup Detected」（上次 Unity 沒正常關）→ Claude 建議按 Delete（`Assets/_Recovery` 沒出現＝按了 Delete）。使用者 12:03 Pull D 的 5 筆 → 問「隊友做了什麼」→ Claude 看 D 的改動（Boss 音效、暫停鍵、勝利舞，見隊友狀態）、確認沒動 A 的檔案、Unity 編譯 0 錯誤 → 整理 `CLAUDE.md`
>
> **12-10 做了什麼**：使用者 15:25 Pull D 的 3 筆（勝利舞特寫）→ 說「跟 codex 交接一下」→ Claude 看了檔案清單（沒動 A 的、紀錄檔沒錯誤），更新「下次對話從這裡開始」和隊友狀態
>
> **12-13 做了什麼**（Claude 接回來）：
> - 使用者截圖問 GitHub Desktop 的「Untrusted server」→ Claude 回答按 Cancel（見踩過的坑）
> - 使用者「把boss的二階段改成可以跳過」→ Claude 理解成跳過轉場的過場
>   - 讀 D 的轉場程式，在 A 的兩個檔加跳過（見隊友狀態 12-06 A 過場演出下面的 12-13 那段）
>   - 命令列編譯 0 錯誤，先回覆使用者試法
>   - 使用者 22:08 左右在 Test_A 試了兩輪（審查前的版本，0 錯誤），之後說「看起來沒有問題」
>   - Codex 審查 6 項，採用 2 項、改完編譯 0 錯誤
> - 順便整理 B 12-10～12-13 的 4 筆（大劍、格擋，改了 A 的玩家程式）
> - 使用者「如果是近戰，因為boss一階段只會後跳所以很容易一直在邊界，看要不要加幾個帥氣的射擊動作讓他合理的離開邊界」「如果要畫圖用codex」→ 一階段脫身招式（見隊友狀態最上面）
>   - 讀一階段的選招、後跳、Main 的牆（看不見，所以不做蹬牆）→ 設計兩招：翻身倒射（翻過玩家、倒立往下射黃色扇形）、炸地騰躍（炸地、被炸飛過玩家）
>   - Codex 畫 1 張（8 個姿勢，用掉使用者帳號 1 張）→ 寫切圖工具、切成 8 張、手寫 `.meta`、做 `.anim`、`Boss.controller` 加狀態
>   - 寫 `BossController.Escape.cs`、改 C 的 `BossController.cs`、A 的 `TestAHelper`（G／H）→ 命令列編譯 0 錯誤
>   - 自己檢查改了 2 處：方向在出招時就決定、至少飛 4 格；`LandOnGround` 蓋掉空中已經排好的移動
>   - Codex 審查 6 項，採用 3、部分採用 2、1 項不用改（採用的包括 Test_A 叫 Boss 時加牆）→ 編譯 0 錯誤
>   - 查 Unity 紀錄檔：Unity 編譯好的程式停在 22:07:50，跳過轉場的審查修正和脫身招式都還沒被 Unity 讀到
>
> **12-14 做了什麼**（接 12-13 深夜的對話）：
> - 使用者在 Test_A 試了一階段脫身招式（23:54 Unity 編譯，紀錄：I、B、H、G…，0 錯誤）→ 要二階段也有、更快更兇、炸地改成整片地板的空間裂隙、掉進去中投技
> - Claude 讀 D 的空間裂隙（`DuelSpaceRift`、`SpaceRift.shader`）、`DuelSwordRig`、D 的暫停（`SuspendStage`）→ 設計：二階段翻身倒射加快加發數；裂地騰躍＝牆到牆裂開、站在地上掉進去、從天上的裂隙掉下來被抓、甩一圈砸地、丟出去
> - Codex 畫 1 張（投技 8 格，用掉使用者帳號 1 張）→ 切圖工具 `build_duel_throw.ps1`、量拳頭和抓人的手
> - 寫 `RiftTear.cs`、`PlayerGrabbed.cs`、`DuelSwordRig.Escape.cs`，改 `BossController.Escape.cs`、C 的 `BossController.cs`、`PlayerHealth.cs`、`TestAHelper.cs` → 命令列編譯 0 錯誤
> - 使用者中途說「做完自己推到github上」
> - Codex 審查 12 項：採用 9、部分採用 2、不採用 1（見隊友狀態 12-14）→ 修正、編譯 0 錯誤
> - 補 `Boss/PROMPTS.md`「二階段投技 DuelThrow」、3 個新程式的 `.meta`、這份 `CLAUDE.md` → 命令列 Commit、Push 成功（`3d9d5c4`；原本以為命令列沒有登入憑證）→ `CLAUDE.md` 補記錄上傳結果，另外再傳一筆（`691a300`）
> - 下午：使用者「投技在版邊或平常都使得出來」「一階段也要是投技，只是裂隙的範圍變小」→ 做到一半又說「摔到地上時角色會再多翻一次，不用再多翻一次」「摔到地板上後角色自己再爬起來，爬起來後boss才繼續攻擊」→ 一階段的爆炸換成短裂隙＋投技、平常 30% 出、丟出去不翻滾、`PlayerGrabbed.GetUp`、Boss 等玩家站好 → 命令列編譯 0 錯誤 → Codex 審查 7 項：採用 3、部分採用 1、不採用 3 → 修正、編譯 0 錯誤 → 更新 `CLAUDE.md`。還沒 Commit
>
> **12-04 做了什麼**：上午（接 12-03 深夜的對話）：使用者提了上面 ★ 的 Boss 要求 → Claude 讀程式、整理成計畫檔；Codex CLI 改登入使用者自己的 ChatGPT Plus 帳號（做法見「環境」的 Codex CLI）；「在等你選擇」通知 12-03 深夜做好（見下面 12-03 晚上那段）。下午（新對話）：確認 Codex 不用 API 金鑰、跟全隊共用的帳號沒關係了；使用者定 Codex 的角色（第二審查員＋畫圖）；問 4 件事定案後做完 ★ → 編譯 0 錯誤 → 第一次 Codex 審查（採用 4／5 項）→ 使用者試玩說「不錯」→ 寫群組訊息、列上傳清單 → 使用者 Commit `bd037c6` → Fetch 時剛好有 D 的 `50e59f6`（勝利舞 60 fps）→ Pull 自動合併成 `d82ace9` → Push → 請 Claude 看 D 改了什麼（沒重疊、0 衝突、編譯 0 錯誤，見隊友狀態）
>
> **12-03 做了什麼**：使用者 Fetch → Claude 看 D 的 10 筆（一開始只看到 1 筆：GitHub Desktop 在背景自動 Fetch，清單中途變多）→ 匯出到 scratchpad 編譯（遊戲＋編輯器程式 0 錯誤）、拼 Boss 新圖對照、讀 D 改 A 的 `PlayerParry`（連續彈刀，邏輯 OK）→ 使用者 Pull。用時間表解釋連續彈刀（以前窗口裡再按會被吃掉；現在彈到後可以馬上開新窗口）。使用者說「大招手柄按鍵是R2」→ 加在 B 的 `Uchigatana.prefab`、`TEAM_RULES.md` 手把配置加 R2；交接文件最上面補「全部完成」
> - 晚上（另一個對話）：Claude Code 設定「做完事提醒」（使用者個人設定 `~/.claude/settings.json` 的 Stop hook → `~/.claude/hooks/notify-done.ps1`，右下角跳通知，不在專案裡）。**同晚再加「在等你選擇」通知**（使用者「有要我選擇的事就跳通知」）：PreToolUse（matcher `AskUserQuestion|ExitPlanMode`）＋PermissionRequest（全部工具）→ `~/.claude/hooks/notify-choice.ps1`（UTF-8 BOM；stdin 讀位元組再用 UTF-8 解碼，通知顯示題目或「要你允許：執行指令（說明）」；提示音 Reminder、停留約 25 秒；權限確認遇到 AskUserQuestion／ExitPlanMode 就跳過，避免重複）。實測選項框會跳（使用者確認）；權限確認框只用測試資料跑過。沒跳時看 `~/.claude/hooks/notify-choice-last.txt` 有沒有更新（有更新 = hook 有跑、是 Windows 擋掉）；討論接 Codex 幫忙畫圖 → 全隊共用一個 ChatGPT 帳號（額度一起扣、要驗證碼）→ 建議維持「使用者在 ChatGPT 網頁畫、Claude 檢查匯入」；Boss 全紅子彈分析（第 10 項）；**弓的大招**四輪：第一版（投影描外框、淡入）→ 第二輪照參考圖改螺旋劍＋會轉、拿掉投影＋加搖桿回彈保護 → 第三輪光暈改深藍＋描邊（使用者說光太亮看不到劍）→ 第四輪修「圖被 Unity 清掉」（使用者說全黑）→ 還是看不到，加檢查程式 → 第五輪使用者跑了檢查，查出畫的時候拿錯圖，以為是執行時做圖 → 圖全部改成 PNG（`Resources/BowUltimate`）→ 使用者在 Main 試還是黑 → 第六輪查出真正原因是共用的 `Sprites/Default` 材質 → SpriteRenderer 改用 URP 的 Sprite-Unlit-Default → **成功**（使用者在 Main 試，劍是銀色的）→ 刪掉檢查程式，列上傳清單給使用者
>
> **12-01 做了什麼**：
> - 白天：比較全隊進度 → 使用者請 A 幫 C（C 同意）→ 重切 Boss 圖、一階段加狙擊／連射／後跳、二階段突進斬（`de4f4bb`）；拿掉彈刀變綠的測試用青色、箭加拖尾、修「箭打不到 Boss」（`d4adec7`）；查 Console 的 `DefaultScenario` 警告（Unity 內建、無害）、「沒聲音」（PS5 手把搶走預設輸出，見踩過的坑）。手把加測試鍵做了又拿掉（使用者說不用）
> - 晚上（`bda0119`）：二階段加跳砍、近身快斬 → 使用者試玩後連改五輪（一閃改成固定在砍到前 0.35 秒；二階段近戰為主；跳砍用 ChatGPT 生 8 格新動畫；跳砍改成紅光、不能彈；跳砍加快、空中不追蹤不減速），使用者說「速度感有出來」、自己把頂點停留調成 0.1。Test_A 加 3（馬上跳砍）、I（無敵）。查出「改了程式預設值，Unity 還是舊數字」的坑。上傳前發現 C 改了子彈，模擬合併編譯 OK 才 Pull
> - 交接前：彈刀揮空的硬直中可以轉向（`de25b04`）；深夜：Boss 第七輪（`c598bad`：彈幕往面向的方向水平射、不追玩家；收招不像受擊）、收尾動作交接文件（`f0ef347`，12-02 D 做完）
>
> **工具**（scratchpad 的換對話就沒了，存在專案裡的有這些，都在 `Player/Art/Wanderer/Tools~/`，存成 UTF-8 BOM，可以直接 `& 路徑 -參數` 執行）：
> - `remove_white_bg.ps1 -InPath 原圖 -OutPath 輸出 -MinHole 10`：白底去背
> - `measure_color.ps1 -Paths @(圖1, 圖2…)`：量角色的亮度、對比、飽和、平均 RGB（alpha > 200 的像素）
> - `color_gain.ps1 -InPath 原圖 -OutPath 輸出 -GainR r -GainG g -GainB b`：每個通道乘倍率（調暗用，倍率 = 目標平均 ÷ 這張平均）
> - `slash_glow.ps1 -Frame Slash|Sheathe -InPath 加光前的圖 -OutPath 輸出 -Distance 0.2`：打刀彈刀圖的刀光：從圖上拿掉 → 重做成白光＋柔光 → 沿著刀往外推 `-Distance` 單位，畫布往右加寬 256（加光前的圖在「下載」：`彈刀_Slash_加光前.png`、`彈刀_Sheathe_加光前.png`；刀光、刀身的位置和刀的角度是照 11-24 那兩張量的，換圖要重量；寬度不是 1536 會拒絕）
> - 疊圖預覽、量手、量臉的腳本沒存（每次需求不同），照「新圖的檢查清單」重寫；注意 PowerShell 5.1 讀不帶 BOM 的中文腳本會壞，要用 `[ScriptBlock]::Create((Get-Content -Raw -Encoding UTF8 檔案))`；`Measure` 是內建別名，函式不要取這個名字；`[string]$Out` 參數會跟 `$out` 變數撞名（不分大小寫；12-01 又踩到：`$X` 跟迴圈的 `$x` 是同一個變數 → 無限迴圈）
> - **看隊友上傳了什麼**（12-03）：請使用者按 Fetch origin → `git log --reverse HEAD..origin/main --stat`（GitHub Desktop 會在背景自動 Fetch，清單可能中途變多，看完再列一次）→ `git archive --format=tar -o <scratchpad>\x.tar origin/main Assets/_Game` → `tar -xf`（PowerShell 管線會弄壞二進位，一定要 `-o` 寫檔；中文檔名的 `.txt` 會解不開，不影響）→ 編譯檢查（下一條）、圖用 System.Drawing 拼前後對照
> - **不開 Unity 檢查編譯**（12-01）：Unity 產生的 `Assembly-CSharp.csproj` 逐一列檔案，新檔要等 Unity 重新產生才在清單裡 → 複製到 scratchpad，把 `Assets\`、`Library\`、`Packages\`、`Temp\` 開頭的相對路徑改成絕對路徑、補上清單裡缺的 `Assets/_Game/**/*.cs`（排除 `Editor` 資料夾）→ `dotnet build 複製的.csproj -o scratchpad`。不要直接在專案資料夾 build。**編輯器程式**（12-03）：複製 `Assembly-CSharp-Editor.csproj`，`<HintPath>Library\…` 改成絕對路徑、Compile 換成 `…\**\Editor\**\*.cs`、`<ProjectReference Include="Assembly-CSharp.csproj" />` 換成 `<Reference>` 指到剛編好的 `Assembly-CSharp.dll`、拿掉 `Unity.2D.Welcome.csproj` → `dotnet build`。檢查**還沒 Pull 的版本**：Compile 改成 glob 指到匯出的資料夾（排除 `Editor`、`*~`）。檢查 **D 的試玩 Build 才編譯的程式**（`#if PHASE_TWO_TRIAL`：`PhaseTwoTrialProbe.cs`、`PhaseTwoQuickstart.cs`、`BossController.cs`／`.Duel.cs` 各一段；12-07）：複製的 csproj 裡 `</DefineConstants>` 前面加 `;PHASE_TWO_TRIAL`
> - **弓的大招的圖**（存在專案裡，`Weapons/Bow/Tools~/`）：`build_ultimate_art.ps1`（螺旋劍、描邊、柔光、光環、火花，12-03）、`build_ultimate_fx.ps1`（星芒、光束、暗場；整理 Codex 的法陣和爆炸 6 格，12-07）。用法在 `Weapons/Bow/PROMPTS.md`
> - **擷取 Unity 視窗**：PowerShell 先呼叫 user32 的 `SetProcessDPIAware()` 再 `GetWindowRect`＋`PrintWindow`（不然螢幕縮放會讓視窗大小變小、只截到左上角）。只截一張，不要連續截
> - **查 Windows 聲音**：C# Core Audio COM（`IMMDeviceEnumerator`、`IAudioEndpointVolume`、`IAudioSessionManager2`）唯讀列出預設輸出、各裝置音量／靜音、各程式的音量（只呼叫 Get 系列）
> - **影片的一段拆成有時間的拼圖**（12-06，看參考影片用）：
>   1. yt-dlp 用 `--download-sections "*2:21-3:10" --force-keyframes-at-cuts` 只下載那一段
>   2. ffmpeg 的濾鏡寫進文字檔、用 `-/vf 檔案` 讀，避開 PowerShell 的引號問題：`fps=2`、`drawtext` 的時間 `%{pts\:hms\:141}`（141 = 開始秒數）、`tile=4x3`
>   3. yt-dlp、ffmpeg 的路徑在 `%LOCALAPPDATA%\Microsoft\WinGet\Packages\`
> - **查字型裡有沒有某個字**（12-04，例：標題的 ◀ ▶）：PowerShell `Add-Type -AssemblyName PresentationCore` → `$gt = New-Object System.Windows.Media.GlyphTypeface (New-Object Uri 字型檔完整路徑)` → `$gt.CharacterToGlyphMap.ContainsKey(0x25C0)`。D 的標題選項用 `UI/Fonts/Spectral-Regular.ttf`（`GameHud.prefab` 的 `titleOptionFont`），內文 `Rajdhani-Medium.ttf`（`bodyFont`）
> - **Boss 圖重切**：原圖 `Boss/Sprites/Boss_OriginalSheet.png`（透明）→ 遮掉 Shoot 標籤 → alpha ≥ 32 的 8 連通區塊，面積 ≥ 3000 的是一個人、小塊分給水平最近的人 → 依對齊規則貼進 320×200（細節見待辦「12-01 A 代改 C 的 Boss」）
> - **Boss 跳砍切圖** `Boss/Tools~/build_jumpslam.ps1`（存在專案裡）：ChatGPT 生的 2 排 × 4 格圖 → 8 張 320×360（濾光暈、面積平均縮放、後腳／頭自動對齊）＋預覽圖。用法在 `Boss/PROMPTS.md`
> - **Boss 脫身招式切圖** `Boss/Tools~/build_escape.ps1`（12-13，存在專案裡）：Codex 的 2×4 格圖 → 8 張 360×360。人物用相連區塊找（不照格子切）、地上／起跳／空中三種對齊、預覽疊待機。用法在 `Boss/PROMPTS.md` 的 Escape 一節
> - **二階段舊招的姿勢圖**（12-03，存在專案裡）：`Boss/Tools~/build_duel_melee.ps1`（Codex 的兩張 2×4 圖 → `DuelMeleePoses.png`）、`Boss/Tools~/preview_duel_blade.ps1`（照遊戲的算法把 D 的劍疊到姿勢上，調握點、劍的角度用）。用法在 `Boss/PROMPTS.md` 的 DuelMelee 一節
> - **二階段轉場比較**（12-07，使用者「想一直換來換去看差別」）：`C:\Users\NICK\Desktop\project\轉場比較\`（bossgame 外面、不在 Git 裡）。**12-09 起不能用了**：D 12-07 晚上在 9 個檔案裡的 `BossController.Duel.cs`、`DuelMoonlight.cs` 加了音效，兩個版本都對不上，工具會說「被改過」、不換（轉場已定案，用不到）
>   - 雙擊「換成昨晚的轉場.cmd」「換成D今天的轉場.cmd」「查看現在是哪一版.cmd」→ 跑同資料夾的 `switch_transition.ps1`（UTF-8 BOM）
>   - 用 GitHub Desktop 的 git `restore --worktree` 換 9 個檔案：D 的 7 個轉場檔（`BossController.Duel.cs`、`DuelAwakeningFx.cs`、`DuelCinematic.cs`、`DuelMoonlight.cs`、`DuelSwordRig.Moon.cs`、`DuelSwordRig.cs`、`AwakeningMotion.png`）＋D 的 `PhaseTwoRotationTests.cs`（用到 D 12-07 加的 `RiseStartFrame`／`ReachFrame`，不跟著換會編譯失敗）＋D 的 `UI/Testing/PhaseTwoTrialProbe.cs`（12-07 下午補：整個檔案在 `#if PHASE_TWO_TRIAL` 裡，Unity 平常不編譯、看不出來，但 D 出試玩 Build 時會編譯失敗）。昨晚＝`33a2f6d`、D 今天＝**固定 `d4a5633`**（12-07 下午從 `HEAD` 改成固定：昨晚的版本傳上去之後 `HEAD` 就是昨晚的版本；先固定 `69bdff5`，D 13:57 傳了拔劍修正後改成 `d4a5633`）；不動 Git 紀錄
>   - 已經是那個版本就不換；有檔案被改過（兩個版本都不是）就不換、叫使用者截圖給 Claude
>   - 換完 Unity 重新編譯約 1 分鐘；圖會直接從 Unity 自己的暫存拿出來（紀錄檔寫 `local cache`，沒有「Importing」那一行）
>   - 12-07 14:40 起 GitHub 上是昨晚的版本：換成 D 今天的版本時，GitHub Desktop 會多出 9 個修改，**不要勾、不要上傳**（看完換回昨晚的）。**有沒 Commit 的轉場檔案時先不要 Pull**。D 之後再改轉場的話，昨晚的版本可能跟 D 的新程式編譯不過；D 改了這 9 個以外、用到轉場新名字的檔案，要加進工具（查法：Grep D 新加的名字，`#if` 裡的也要算）

- [x] 上傳 `CLAUDE.md`（11-23 交接，`aea9685`）
- [x] 確認 Unity 重新匯入後，4 個 `UchigatanaParry/*.png.meta` 沒有再出現在修改清單（11-24：`Editor.log` 有讀過這 4 張圖，`git status` 沒有這 4 個 `.meta`）
- [ ] B 彈刀動畫剩下的小問題（被打不閃紅、彈刀時移動會滑、空中也是弓步圖）確認使用者有沒有跟 B 講
- [x] **打刀彈刀圖的斗篷重生**（11-24）——**最後使用者決定「回去原本那版」＝B 原本的圖和程式（含動畫時間）**：Claude 用 `git checkout HEAD --` 把 `Weapons/Resources/UchigatanaParry/`（4 張圖＋`.meta`）、`UchigatanaParryFrameImporter.cs`、`UchigatanaParryVisual.cs` 還原成 B 的版本，本機對 B 的檔案沒有修改了。使用者生的 4 張新圖還在「下載」，以後想再用可以照 `PROMPTS.md` 步驟 8 重新匯入。以下是改回之前的經過（留作紀錄）：第一次匯入正常（4 個 `.meta` 的 PPU 695／630／730／695 都套用了）。第一次試完說「**刀光再做亮一點、中間不要定格**」→ 刀光改成冷白色＋柔光；`UchigatanaParryVisual`：Sheathe 0.18 → **0.08 秒**（原本是前兩張的 3 倍久，像卡在半路）、**揮空硬直中**（`CanMove` false）一律維持收刀姿勢（以前按著方向鍵會先換回站立圖、原地定住到硬直結束）。第二次試完只說「**刀光離人遠一點**」（沒再提定格）→ 刀光從圖上拿掉（刀身保留、刀身不再發光），重做成白光＋柔光，**沿著刀往刀尖外推 0.2 單位**；畫布往右加寬成 **1792×1024**，匯入程式的 pivot x 改成 762／866 **÷ 1792**（全部用 `Player/Art/Wanderer/Tools~/slash_glow.ps1 -Distance 0.2` 做，加光前的圖存在「下載」；要再遠／近就改 `-Distance` 重跑）。如果使用者說的「定格」其實是最後站著拿刀停最多 3 秒（`FinishDuration`），或揮空硬直本身（A 的 `PlayerParry.whiffStunDuration` 0.3，是玩法規則），再改。改了的檔案：`Weapons/Resources/UchigatanaParry/` 4 張 PNG＋4 個 `.meta`、`Weapons/Editor/UchigatanaParryFrameImporter.cs`（PPU 依臉的大小；pivot 腰部中心＋鞋底，數字見 `PROMPTS.md` 步驟 8 最後）、`Weapons/UchigatanaParryVisual.cs`（`PoseWidthScale` 0.82 → 1、Sheathe 時間、`CanHoldFinish`），加上 A 的 `PROMPTS.md`、`Tools~/slash_glow.ps1`。**下一步**：使用者點 Unity 讓它匯入 → 看 `git diff`：Slash、Sheathe 的 `.meta` 的 `spritePivot` x 要變成 0.4252／0.4833（沒變就請使用者對 `UchigatanaParry` 資料夾按右鍵 → Reimport）→ 開 Main 選打刀、右鍵彈刀試 → OK 再存版本紀錄、上傳，並在群組跟 B 講。原本的經過：使用者說彈刀時斗篷很怪 → 查出是 B 的圖本身：Ready／Slash／Sheathe 的斗篷整片往後橫飛（約站立時的 2～3 倍寬），Finish 又垂下來，0.3 秒內換完，像炸開又瞬間掉回去；斗篷畫法也跟站立圖不同（鋸齒邊、偏黃褐）。透明度、匯入設定都沒問題（跟 `Wanderer_Idle` 一樣）。**使用者說「沒關係直接幫我改」＝同意 A 代改 B 的圖**。做法：使用者在 ChatGPT 照 `PROMPTS.md` 步驟 8 重生 4 張（姿勢參考圖已放「下載」：`參考圖_彈刀1_Ready.png`～`參考圖_彈刀4_Finish.png`，透明處清成白色、去掉 alpha < 40 的雜點）→ Claude 照步驟 8 的清單匯入（蓋掉同名 PNG、重算 `UchigatanaParryFrameImporter.cs` 的 pivot／PPU、看 `PoseWidthScale` 還要不要）。**上傳時要在群組跟 B 講**（改的是 B 的資料夾）；上傳前先 Fetch，確認 B 沒有同時改這幾個檔案
- [x] 上傳這次整理的 `CLAUDE.md`＋`Tools~/measure_color.ps1`、`color_gain.ps1`（`0dc5838`）
- [x] 彈刀動畫：11-17 確定由 B 做（見美術表 Parry 那一行）
- [x] `TEAM_RULES.md` 分工表寫上「彈刀動畫：B」「手把按鍵：A」，第 3 節加手把按鍵的例外和現在的配置（11-20 使用者同意）
- [ ] **群組確認**（使用者還沒回報）：(1) ~~弓的大招由誰做~~ → **12-03 使用者決定 A 自己做，已寫好**（見「弓」一節；要在群組講）；(2) ~~大劍要做還是砍~~ → **12-10～12-13 B 做了**（見隊友狀態）；(3) Boss 死亡動畫：12-02 D 已改好（慢動作＋死亡動畫 → 勝利舞 → 勝利視窗）
- [x] **B 的進度**（12-01）：打刀攻擊（11-24）、大招（12-01 `bb5609e`）有了；大劍 12-10～12-13 做了（連擊、大招、按住格擋）
- [ ] 在 Main 完整打一場調手感（C 的 Boss 11-24 已接進 Main；12-01 使用者打過、弓箭修好）：鍵鼠和手把都試，需要時調 `Player.prefab`／`Bow.prefab` 數值並更新 `TUNING.md`
- [ ] （可選）死亡圖 Death（PROMPTS.md 要先寫 `<POSE>`；照「新圖的檢查清單」）
- [ ] （可選）被打擊退（A 的移動）、受傷姿勢圖 Hurt；彈刀 hitstop D 12-01 已做（`Core/HitFeedback.cs`）
- [ ] （可選）全隊同意後，把 `.vscode/`、`*.slnx` 加進共用 `.gitignore`；在 TEAM_RULES 加上用 AI 雲端改程式的規則
- [x] **提案簡報：11/24 23:59 交件**（期限已過；交件、錄影有沒有完成沒確認）（PDF 5%＋5 分鐘內的錄影 5%，上傳 eCourse2；APA 第 6 版只管引用格式）。Claude Slides artifact https://claude.ai/artifact/DQAU9ERcEzBxxDePftNQuy（「有連結的人都能看」，改了隊友立刻看到）
  - **11-23 改成 5 分鐘版**（version 16，`1795432281-a6a4`）：13 頁＝封面、概要、分工 → **A／B／C／D 各 2 頁**（對照分工表，頁首大字母）→ 時程 → 參考文獻。講稿＝演講者備忘稿，標了誰講、幾秒，共約 850 字（約 4～4.5 分鐘）。進度寫法：B 的刀／大劍攻擊、大招寫「下一步」，不寫「製作中」（不確定 B 開始了沒）
  - 用到的圖：主角站立、跑步、衝刺、拉弓；B 的三把武器圖和打刀彈刀動畫 4 張（11-23 上傳成 artifact 的圖片）；D 的標題、走廊、Boss 戰截圖（11-10）
  - 舊的 27 頁版（書面提案原文在備忘稿）在 version `1795431118-de58`，要找回某頁用 Artifact `files` 的 `{artifact, path, ver}` 從那版複製
  - 待使用者：填姓名／學校／課程／老師（封面、分工頁的金色方括號）；群組確認 11/30 功能凍結（時程頁寫了）；誰講哪段、錄影
  - 要改時用 Artifact `read` 讀回來（scratchpad 的檔案換對話就沒了）。本機沒有 Playwright、Edge 背景截圖也失敗，沒辦法預覽，排版要請使用者看
  - **11-24 最後交的是全英文 Canva 版**（`Boss_Game_Development_Proposal_EN.pdf`，12 頁：封面、概要、分工、A×2、B×2、C×2、D×2、參考文獻，沒有時程頁）。Canva 分享連結是**編輯連結，Claude 讀不到（403）**，要內容請使用者下載 PDF 給 Claude。**全英文報告**；名字：A Yi-Ming Ko、B Che-Chia Yang、C Shu-Hsien Liao、D Tai-Ken Yu。使用者講第 1～5 頁，Claude 寫了約 150 字、1 分 10 秒的英文講稿（第 3 頁分工只帶過「後面各自介紹」，自我介紹移到第 4 頁開頭）。當時提醒過封面和分工頁的名字還留著方括號。交件／錄影是否完成沒確認
- [x] （不需要了：C 的 Boss 11-24 進了 Main；Test_A 按 B 也會叫出正式 Boss）（11-23 提議）`Main` 測試用的暫時 Boss Prefab：紅色方塊＋C 的 `BossController`，放 `Player/Testing/`；Play 中拖進 `Main` 的 GameFlow → Boss Prefab（停止就還原，不改 D 的場景）。在走廊選打刀，就能測彈刀＋B 的彈刀動畫，靠反彈子彈打贏（Boss 300 血、反彈一發 22.5 → 14 發）
- [x] **12-01 Boss 二階段近戰（第二～六輪，A 代改、C 同意；`bda0119` 已上傳）**。第二輪的計畫檔 `~/.claude/plans/boss-concurrent-neumann-of-3db39886-e05f-4380-9c66-4f6926086a5c.md`（之後幾輪改了很多，以這裡為準）。**Boss 現況**（**12-02 起動畫換格由 D 改寫**：射擊 10 格、刀砍／跳砍補中間格、三段都 24 fps；`HoldSlashFrame`／`HoldJumpFrame`／`PlaySlashFrom`／舊的 `SlashRecovery(swingStart…)` 換成 `PoseFrames`／`SetPose`／`RecoilPose`，常數是 clip 裡的格數，例：`SlashWindup 5` = 原畫 `Slash_03`、`SlashFollowThrough 13` = `Slash_07`、`SlashRest 19` = `Idle_01`。**下面寫的「第幾格」是原畫 PNG 編號**；時間、傷害、一閃都沒改）：
  - **一階段**（射手）：扇形彈 3 發、狙擊（紅線瞄準 → 停住閃爍 → 又快又大的子彈，可彈；**12-04 改成雷射**，見待辦 ★）、連射 3 發；玩家 3 格內會後跳，落地接射擊
  - **二階段（近戰為主）**：很近（2.5 格內）＝近身快斬 60／跳砍 25／後跳 15（落地馬上突進斬）；不近＝突進斬 40／跳砍 35／彈幕 8／5 發扇形 9／狙擊 8；不連續同一招、**遠程不連續出**；**硬直完照比例選招**（以前二階段硬直完固定射 5 發：一直彈子彈時 Boss 就一直「硬直 → 射」，是使用者覺得近戰太少的主因）。進二階段的第一招還是 5 發扇形（D 的自動測試要）
  - **刀砍的「一閃」**：三招都先決定砍到的時間，一閃固定在那之前 `parryCueLead` **0.35 秒**（彈刀判定 0.2 秒 → 一閃後 0.15～0.35 秒按都算）。**黃＝可以彈**（突進斬、近身快斬：`slashCanBeParried` true）、**紅＝不能彈、要衝刺躲**（跳砍：`jumpSlamCanBeParried` false，12-01 使用者改的；衝刺無敵 0.2 秒時機一樣）。外觀：一出現就最大（星光 1.6→0.5 倍＋白色中心＋往外擴散的光環）、0.25 秒、sortingOrder 30（畫在玩家前面）；地上框平常 alpha 0.3、一閃時亮一下。位置：突進斬／快斬＝刀砍蓄力格的拳頭 (0.35, 0.28)；跳砍＝跳砍第 4 格的手 (0.45, 0.88)（紅光落在還在蹲的時候才改用蹲姿的手 (-0.03, -0.28)）
  - **突進斬**：蓄力（刀砍第 3 格）＋地上框 0.6 秒 → 0.22 秒衝到玩家前 1.3 → 砍（前方 1.2、半徑 1.2、傷害 25）；被彈開 Boss 硬直 1.5 秒
  - **近身快斬**：蓄力 0.4 秒 → 舉刀（第 4 格）→ 原地砍（前方 1.0、半徑 1.1、傷害 20）
  - **跳砍**（自己的 8 格動畫 `Boss_JumpSlam`，ChatGPT 生、見 `Boss/PROMPTS.md`；切圖工具 `Boss/Tools~/build_jumpslam.ps1`）。**定案數值**（使用者 Play 中調過，說「速度感有出來」）：蹲 0.25（第 1 格，地上紅框跟著玩家）→ 起跳 0.18（第 2→3→4 格，一路追到玩家位置，曲線不會減速到 0）→ 頂點停 0.1（第 4→5 格；**`jumpLockTime` 0.1 寫在 `Boss.prefab`**）→ 砸下 0.08（第 6 格，直的刀光，一開始就有速度）→ 落地：半徑 1.4、傷害 25、`CameraShake.Shake(0.5)`、地面衝擊波 → 刀插地（第 7 格）0.45 → 起身（第 8 格），收招共 1 秒。空中不追蹤（`jumpTrackTime` 0）。紅光在起跳那一刻（招式開始後 0.26 秒）
  - **經過**（每輪使用者說的話）：第二輪試玩「一閃要看到就知道可以彈、近戰太少、跳砍像往前砍」→ 第三輪；「格數多一點」→ 跳砍 8 格；「跳起來落地再快點、變成不能彈的紅光」→ 第四輪；「在上面不用追蹤，直接快速往下打」→ 第五輪；「感覺跟之前一樣」（其實是 Unity 記憶體裡的舊 Prefab，見踩過的坑）→ 問了是「空中還是像停了一下」→ 第六輪（紅光可提早到蹲的時候、起跳不減速、砸下一開始就有速度）→ 使用者自己把頂點停留從 0 調成 0.1 定案
  - **第七輪（12-01 深夜，已上傳 `c598bad`；Unity 編譯 OK，二階段的刀砍收招還沒確認看過）**：使用者「彈幕不要自動追擊，轉到哪裡就射哪裡」「遠處快速斬（＝突進斬）與近戰快斬沒彈反成功就不要用受擊動畫」→
    - **彈幕**：扇形彈（3／5 發）、連射、彈幕（3 波）以前每一波（連射每一發）都重新瞄準玩家，Boss 面向左、子彈還是會往繞到背後的玩家飛。改成出招前 `FacePlayer()` 轉一次，整招都往面向的方向**水平**射（`BulletAim`）。新欄位 `aimBulletsAtPlayer` 預設關，勾起來恢復舊做法。**狙擊不變**（紅線指哪裡就射哪裡）。水平彈的高度 = Boss 中心 +0.3 ≈ 地面上 1.1，站著的玩家（碰撞框高 1.2）頭會被打到
    - **受擊動畫**：查過程式，Boss 只有彈刀成功（`OnSlashParried`）才會進硬直，`Boss.controller` 也沒有自動切換的連線；但刀砍動畫第 8 格（Slash_08，彎腰縮成一團）跟硬直圖（Stagger_02／04）很像，收招時會停在那格（突進斬約 0.7 秒、近身快斬約 0.4 秒）→ 改成收招停在**第 7 格**（刀還伸在前面，`SlashRecovery`），不播第 8 格。砍完馬上檢查 `currentState`，被彈開（已經進硬直）就不做收招。跳砍沒動
    - 如果使用者說的「受擊動畫」其實是出招前的蓄力姿勢（Slash_03，人往後仰、拳頭在前，停 0.6／0.4 秒），再改那裡
  - 程式重點：`BossAnimatorController.HoldFrame`／`PlayFrom`／`PlayClip`；`Boss.controller` 加了 `JumpSlam` 狀態（`&1102005`）；`BossController.ForceAttack`（測試用，Test_A 按 3）；顏色 `CueColor(parryable)`，`CreateGroundMark`／`UpdateGroundMark`／`ParryCueAt`／`HandFlash`／`SlashHitAt` 都有 `parryable` 參數，`OnSlashParried` 看現在是哪一招；`FindWall` 略過 `IDamageable`（Test_A 的靶子是實心碰撞框）
  - D 的自動測試時間不變（開場 1.2 秒 3 發、進二階段 2.0 秒 5 發）
- [x] **Boss 攻擊的收尾動作**（**12-02 D 做完了**：射擊 10 格、刀砍收尾 4 格、24 fps，見隊友狀態；以下是當時的紀錄）（12-01 深夜整理成 `Boss/RECOVERY_ANIMATIONS.md`，使用者要**交給隊友做**，所以改寫成交接文件：主體寫給接手的隊友（生圖 → 圖放 `Boss/Reference~/` 上傳 → 群組跟 A 說；自己匯入要先跟 A 講好），附錄是給對方 Claude 的技術規格（圖的規格、射擊／刀砍收尾的換格時間表、`firePointOffset` 寫進 Prefab、不能改的時間、測試、要勾的檔案）。參考圖複製進 `Boss/Reference~/Boss_ReferenceSheet_WhiteBG.png`。文件和參考圖已上傳 `f0ef347`；交給誰、群組有沒有講還不知道；還沒生圖）：Boss 打完一招都停在某一格、招式結束時直接跳回待機。**射擊類（扇形彈、連射、彈幕、狙擊）停在射擊第 8 格：紅球畫在圖上，會定在空中** 0.8～2.6 秒（射擊動畫不循環，`m_LoopTime` 0）；刀砍停在第 7 格。收尾放在原本停住的時間裡、招式總長度不變。**射擊：使用者決定重生 8 格**（使用者指出子彈是程式生的、圖上畫的紅球多餘；舊圖第 4 格起有紅光／紅球）：完全不畫紅球，收尾畫進去（準備 → 舉手 → 瞄準 → 後座 → 手還伸著 → 收回 → 放下 → 待機），匯入時**直接蓋掉 `Boss_Shoot_01～08.png`**（GUID、`.anim` 不動），`firePointOffset` 照新圖的手重量、**寫進 `Boss.prefab`**（Prefab 現在沒存這欄）；程式改成自己換格（每發第 4 格、最後一發後播 5～8）。**刀砍要生 4 格 `SlashRecover`**（1 排 × 4 格）。兩張在同一個 ChatGPT 對話裡接著生，提示詞、匯入步驟、時間表都在那份，還沒生。**跳砍不用**（已經有第 7 格刀插地 → 第 8 格起身拔刀；使用者也說降落攻擊不用）、後跳不用。文件改過兩次：第一版射擊收尾寫「紅光散掉」（使用者說怪）→ 第二版只用舊圖第 1～3 格倒著播 → 使用者決定重生圖
- [x] **12-01 A 代改 C 的 Boss（C 同意）**：使用者在 Main 試打 OK，已上傳（`de4f4bb`，修正 `d4adec7`）。群組有沒有跟 C 講不確定（12-01 對話寫過訊息草稿）：
  - **圖重切**：C 的圖是照固定 192 格切的，每張混到隔壁的人、標籤文字，待機時人會左右滑；原圖 `Boss_OriginalSheet.png` 本身就是透明的（底下有 alpha 1～31 的淡霧，要濾掉）。scratchpad 用連通區塊找出 36 個人（待機/射擊/刀砍/死亡各 8、硬直 4），每張 320×200、腳底在中心下方 80 像素（D 的 BossSpawn -1.9 照這個算，**不用改 D 的場景**）。對齊：待機＝兩腳中間、射擊/刀砍/硬直＝後腳、死亡＝重心，每段第 1 張的頭對齊待機第 1 張。新增 `_08`（硬直 `_04`）5 張＋手寫的 `.meta`，5 個 `.anim` 改成用全部的圖。C 的 `BossSpriteImporter` 設的 pivot (0.5, 0.1) **其實沒生效**（沒設 alignment = Custom），實際 pivot 是圖片中心
  - **`BossController` 重寫**（舊 API 都保留：`TransitionToState`、`TriggerStagger`、`TakeDamage`）：一階段加**狙擊**（紅線瞄準→停住閃爍→快大彈，可彈）、**連射**（3 發直線）；玩家 3 單位內會**後跳**；二階段刀砍改成**突進斬**（閃紅＋地上紅框預告→衝到玩家前 1.3→砍）；Boss 每招前面向玩家、發射點跟著翻面（`firePointOffset` 0.55, 0.3＝射擊圖手的位置）；子彈改掛在 Boss 的上一層（以前掛在 Boss 身上，Boss 一動子彈會跟著動）；射擊先播動畫 0.4 秒才出子彈。`slashCanBeParried` **預設開**（12-01 使用者說可以彈；彈開後 Boss 硬直 `slashParryStagger` 1.5 秒）。**刀砍的攻擊來源是子物件 `BossSlashAttack`（新檔，實作 `IParryable` → 呼叫 `BossController.OnSlashParried`）**。⚠️ 一開始讓 `BossController` 本體實作 `IParryable`，結果 A 的箭（碰到 `IParryable` 就當子彈穿過）**整個打不到 Boss**（使用者回報「弓箭沒傷害」，bug 跟著 `de4f4bb` 上傳過）→ 照 `Core/IParryable.cs` 的規則改成攻擊物件實作；`Arrow.cs` 也改成「`IParryable` 而且本身不是 `IDamageable`」才穿過。**Boss 本體不要實作 `IParryable`**。D 的自動測試時間有對：開場 1.2 秒 3 發、進二階段 2.0 秒 5 發
  - `BossAnimatorController` 加 `PlayClip(string)`；新的狀態 `SnipeAttack`、`BurstAttack`、`Backstep` 加在 enum 最後
  - 命令列 `dotnet build` 0 錯誤，使用者 Main 試打 OK、已上傳
  - 給 D：Boss 死亡時 D 馬上切勝利畫面、時間暫停，所以看不到死亡動畫（要改是 D 的 GameFlow）
- 「腰間／手」武器掛點功能保持關閉，確定沒用可刪（`PlayerAnimator` 那段＋`WandererSpriteSetup` 的 `WaistPixels`）
- 之後可做：學習時讓 Claude 帶讀 `PlayerController.cs`
