# CLAUDE.md

## 回答語言
- 一律使用繁體中文回答。

## 使用者與團隊
- 4 人學生團隊，**全員都是 Unity / Git 新手**，時程約 1 個月（2026-10-20 開始）。
- 解說要一步一步、講清楚按哪個按鈕；截圖問題時先說明畫面是什麼。
- 分工（詳見 `TEAM_RULES.md`）：
  - **A 玩家**：本機使用者（GitHub：dxdis-tw，repo 擁有者）
  - **B 武器**：未記錄
  - **C Boss**：leonyu0929
  - **D 整合**：未記錄
  - 其他成員帳號：yangknight-O、steven8537777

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
- Git：用 **GitHub Desktop**，系統**沒有另外安裝 Git**。命令列要用 GitHub Desktop 內建的：
  `$env:LOCALAPPDATA\GitHubDesktop\app-*\resources\app\git\cmd\git.exe`
- Shell 是 Windows PowerShell 5.1。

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

## 規則（給 Claude）
- **本機使用者是 A**：只改 `Assets/_Game/Player/` 和 `Assets/_Game/Scenes/Test/Test_A.unity`。其他人的資料夾（`Weapons/`、`Boss/`、`UI/`、`Core/`、其他人的測試場景、正式場景）**一律不改**；真的需要時，先說明原因並請使用者跟負責人確認。
- 遵守 `TEAM_RULES.md` 的資料夾分工；改 `Core/`、`Assets/Settings/`、`ProjectSettings/`、`Packages/`、`.gitignore` 前先提醒使用者要問全隊。
- 新增 `.cs` 後要等 Unity 產生 `.meta` 再 commit；`.cs` 和 `.meta` 一起上傳。
- 不要提交 `.csproj`、`.sln`、`.slnx`、`Library/` 等自動產生的檔案。
- **Push 前先列出要上傳的檔案與 commit 訊息，經使用者同意才 push。**
- 查看使用者電腦上的東西（程序、紀錄檔、Git 狀態等）前，先說明要查什麼（唯讀）。
- 程式註解用繁體中文，Inspector 欄位加 `[Tooltip]` 中文說明，方便新手調整。

## 目前待辦（2026-10-20）
- [ ] `.gitignore` 加上 `.vscode/` 和 `*.slnx`（需全隊同意）
- [ ] C（leonyu0929）上傳 `Test_C.unity` 時漏了 `.meta`；請 C 補上傳。本機不要提交 `Test_C.unity` 的變更與本機產生的 `Test_C.unity.meta`
- [ ] A：在 Unity 建 `Test_A` 場景（地板、玩家、TestShooter）並測試
- [ ] A：commit 玩家程式（Player/ 全部 .cs+.meta、Core/IParryable.cs+.meta、Test_A.unity+.meta）並 push
- [ ] 通知 D：`Core/` 新增了 `IParryable.cs`；通知 C：子彈可參考 `TestProjectile.cs`

## 時程
| 週 | 目標 |
|---|---|
| 第 1 週 | 學 Unity 基礎；灰盒原型（玩家能動/衝刺、刀打木樁、Boss 射子彈） |
| 第 2 週 | MVP：彈刀、Boss 一階段 2~3 招、血條、勝敗畫面，能完整打一場 |
| 第 3 週 | 二階段、大招、走廊選武器＋大刀/弓、標題畫面。週末功能凍結 |
| 第 4 週 | 換美術、音效、打擊感、平衡、修 bug、出 Build |
