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
| A | 玩家（角色圖、動作手感、`WeaponMount` 掛點）＋**弓**（11-11 起） | dxdis-tw（repo 擁有者） | `Assets/_Game/Player/`、`Assets/_Game/Weapons/Bow/` |
| B | 武士刀、大劍（**含武器動畫**：平常漂浮在身後、攻擊時顯現、揮砍、刀光）、**彈刀動畫（11-11 暫定）**、大招、選武器 | yangknight-O | `Assets/_Game/Weapons/`（`Bow/` 除外） |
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
- 物理：Rigidbody2D 用 `linearVelocity`（不是 `velocity`）。
- 專案設定：**Enter Play Mode Options 開啟、Domain Reload 關閉**（static 變數會殘留到下一次 Play）；**Run In Background 關閉**。
- 編輯器：VS Code + C# Dev Kit + Unity 擴充，.NET SDK 10。Shell 是 Windows PowerShell 5.1。
- Git：用 **GitHub Desktop**，系統沒另外裝 Git。命令列用內建的 `$env:LOCALAPPDATA\GitHubDesktop\app-*\resources\app\git\cmd\git.exe`
  - **沒有 GitHub 登入憑證**：只能做本機操作（status、log、diff、show）。Fetch／Pull／Push 請使用者在 GitHub Desktop 按。
  - 本機忽略清單 `.git/info/exclude`：`.vscode/`、`*.slnx`、`Test_C.unity.meta`（只影響本機）。
- GitHub App：已裝 **ChatGPT Codex Connector** 和 **Claude**（都只開放 bossgame）。repo 裡**沒有** `.github/workflows/` 也沒有 API 金鑰，隊友用 Claude 改 GitHub 用的是他們自己的額度。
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
- `PlayerDash`（Left Shift = Sprint action，無敵幀）、`PlayerParry`（滑鼠右鍵，彈刀窗口、揮空硬直）、`PlayerHealth`（衝刺無敵 → 彈刀 → 受傷無敵 → 扣血，死亡停用操作）。
- `PlayerAnimator`：依狀態換圖＋程式動作，**不用 Animator**，動子物件 `Visual`；遊戲執行時也把 `WeaponMount` 移到目前這張圖的手上（見下方「武器跟著手」）。
  - 跳躍 5 段（參考九日／空洞騎士／死亡細胞，**按下立刻離地、不先蹲**）：Takeoff（收到 `Jumped` 後 0.1 秒）→ Jump（上升）→ Apex（|vy| < `apexSpeed`）→ Fall → Land（著地後 0.12 秒）
  - **11-11 使用者覺得換圖感太明顯**（一秒換 6 次圖；蹬地、落地各只 0.1 秒像閃一下；每張 AI 圖的斗篷、辮子方向都不同）→ 加了 `useTakeoffSprite`／`useApexSprite`／`useFallSprite`／`useLandSprite`，**預設都關＝整個空中只用新版 Jump 一張圖**（使用者試過上升 → 下落兩張還是怪，決定只用一張），其他靠拉伸、前傾、落地壓扁。圖都還在，勾起來就恢復。對齊沒問題（scratchpad 疊圖檢查過）
  - 狀態優先序：Death > Dash > Parry > 空中（Takeoff > Apex／Jump／Fall）> Land > Run > Idle
  - 缺圖：Takeoff→Jump；沒 Apex 就直接分上升／下落；Fall→Apex→Jump；Land 沒圖就只壓扁；其他→Idle
  - **11-11 使用者決定不要換圖淡化**：`crossfadeDuration` 預設和 Prefab 都改 0（Test_A 的覆寫也拿掉了）。缺 Dash／Parry／Death 圖時，在空中借 Jump、在地上借 Idle（以前一律借 Idle，空中衝刺會突然站直）
  - （淡化功能還在，`crossfadeDuration` > 0 才會作用）換圖**交叉淡化**：遊戲執行時在 Visual 底下建子物件 `Crossfade Ghost`（sortingOrder 11，夾在角色 10 和 B 的武器 12 中間），顯示舊圖並淡掉，顏色跟著主圖。Dash／Parry／Death 和跑步兩張輪流**不淡化**（要立刻看得出來／會糊）
  - 動作：呼吸、跑步彈跳＋前傾＋Run/Run2 交替（`runStepRate` 8）、起跳拉長、空中依速度拉長＋前傾、落地壓扁、衝刺拉長前傾、彈刀放大、死亡往前倒
- 手感預設值：parryWindow 0.2、whiffStun 0.3、dash 速度 20／時間 0.15／無敵 0.2／冷卻 0.5、受傷無敵 0.6、jumpForce 14、gravityScale 3、fallGravityMultiplier 1.5、jumpHangGravityMultiplier 0.5、jumpHangSpeedThreshold 1、apexSpeed 2.5、maxHealth 100。
- **`Player/REFERENCES.md`**：看過的參考影片重點（2026-11-11：B 站「以空洞骑士为例 跳跃系统全解锁」= 平台跳躍 14 技巧）＋「我們有沒有做」＋可以加的功能（頂點懸停、下落速度上限、灰塵粒子）。看參考影片的方法：yt-dlp 下載 → ffmpeg 拆圖（**不要用背景截螢幕，會被 Windows Defender 當惡意程式擋**）。使用者 11-11 同意安裝了 winget 的 yt-dlp（附帶 Deno、yt-dlp.FFmpeg）和 Gyan.FFmpeg，路徑在 `%LOCALAPPDATA%\Microsoft\WinGet\Packages\`（目前 shell 的 PATH 可能還沒更新，要用完整路徑）。
- **`Player/TUNING.md`**：給使用者看的「可以調的數值表」（每個 Inspector 欄位、現在的值、調大調小的效果、怎麼改在 Prefab 上）。**新增或改了欄位、預設值時要一起更新。**

### Player.prefab 結構
```
Player（scale 1；Rigidbody2D、BoxCollider2D 0.8×1.2、PlayerController/Dash/Parry/Health/Animator）
  ├ Visual（SpriteRenderer，sortingOrder 10，腳底對齊碰撞框底 y = -0.6）
  └ WeaponMount（0.65, 0.2，scale 1；B 的武器掛這裡）
```
- **2026-11-11 B 的決定：武器平常漂浮在角色身後，攻擊時才顯現（參考《鳴潮》）。武器的動畫（漂浮、跟隨、顯現、攻擊、刀光）全部由 B 做。** A 只提供 `WeaponMount`（固定 0.65, 0.2、跟著角色翻面）；B 需要的話，可以把 `HandPixels` 量好的每張圖手的位置給他。下面的「腰間／手」功能保持**關閉**，B 確定用不到再刪。漂浮預覽：`下載/刀預覽_漂浮在身後.png`（scratchpad `preview_sword.ps1 -Mode float`）。**這是 B 的工作，A 不用替他規劃或追問細節**（使用者 11-11 指示）。
- （較早）**武器掛點：平常在腰間、攻擊時在手上**（2026-11-10 使用者看預覽後覺得腰間不錯；拿在手上跑跳很怪、背在背上被兜帽斗篷擋住）。功能做好但**預設關閉**（使用者選擇「開關關著上 main」而不是開 branch）。
  - `PlayerAnimator.weaponFollowsBody`（**預設 false**；舊名 weaponFollowsHand 故意沒用 FormerlySerializedAs，讓 Prefab 裡舊的 `weaponFollowsHand: 1` 被忽略）。關閉時 WeaponMount 每格回到 Prefab 位置，跟以前完全一樣、D 的測試也會過。打開時：遊戲執行時 `WeaponMount` 每格移到目前這張圖的 `waistPoints`（平常）或 `handPoints`（`WeaponInHand == true`），用 `Visual.TransformPoint`（含拉伸／傾斜／翻面），旋轉 = Visual 旋轉 + 該姿勢角度，換圖或腰↔手以 `handFollowSpeed` 30 平滑（腰→手像拔刀）。
  - **`PlayerAnimator.WeaponInHand`** 是給 B 攻擊程式的介面：攻擊開始設 true、結束設 false。
  - 位置表在 `WandererSpriteSetup.cs`：`WaistPixels`（刀柄中間在肚子前，角度 110～115 = 刀鞘往後）、`HandPixels`（前手，Idle -140、Run／Run2／Jump -30、Fall -140）。像素、左上原點、key = 檔名結尾，整理選單換算成 0～1 填入。角度 0 = 刀尖朝上、負 = 往前倒、正 = 往後倒。
  - **Prefab 上存的 WeaponMount 一定維持 (0.65, 0.2)**：D 的 `Core/Editor/DIntegrationTools.cs:210` 在編輯器檢查這個值，不對會丟例外。
  - D 的執行中測試 `UI/Testing/DIntegrationSmokeTests.cs` 原本寫死往左走後掛點在 (-0.65, 0.2)；**D 已在 11-11 放寬**（c6edbcd）：只檢查掛點在面向那一側、lossyScale 大小 1。
  - 預覽工具（scratchpad `tools/`）：`preview_sword.ps1 -Mode grid／final／carry`（合成角色＋刀挑角度）、`make_sheathed.ps1`（用 B 的 `Uchigatana.png` 刀柄＋`Saya.png` 刀鞘 ×0.72 合成 `Uchigatana_Sheathed.png`，畫布和基準點跟原刀圖一樣）、`check_saya.ps1`（證明直接疊刀鞘會露出刀身）、`mark_hands.ps1`。
  - **給 B 的建議**（已給使用者轉傳）：`Uchigatana.prefab` 的 Visual Scale 0.0729（0.104 × 0.7）、Position y 0.381（0.544 × 0.7）、Order 維持 12（腰間在近側，畫在角色前面）；平常 sprite 用 `Uchigatana_Sheathed.png`，攻擊時換回 `Uchigatana.png` 並設 `WeaponInHand`；刪 `EquippedWeapon.LateUpdate`。
- 換圖只改 `Visual`，**不要拉伸根物件**。D 已把這個 Prefab 接進 Main／Test_D（保留 Prefab 連結）。

### 美術：流浪女劍客（ChatGPT 生圖）
- 造型：灰斗篷、兜帽、長辮子、暗紅圍巾、空手（武器由 B 掛）。風格配合 D 的手繪水粉背景。
- 提示詞與 AI 素材來源紀錄：`Player/Art/Wanderer/PROMPTS.md`。
- 每個動作一張關鍵姿勢，檔名 `Wanderer_<動作>.png`（Idle、Run、Run2、Takeoff、Jump、Apex、Fall、Land、Dash、Parry、Death）。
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
| Parry | **11-11 改由 B 負責（暫定）**：彈刀動畫交給 B（使用者覺得 A 事情太多，A 全權負責弓）。A 的彈刀判定（`PlayerParry`）不變；B 可讀 `PlayerParry.IsParrying`／`GameEvents.PlayerParried`。B 若生了彈刀圖要給 A 接進 `PlayerAnimator.parrySprite`，或要手的位置，再配合。（討論過的做法：武器畫進圖裡、刀和大劍各一張，跟攻擊第幾段無關、只看手上的武器） | |
| Dash | ✅ **11-17 已複製進專案**（使用者弓做完有空就生了）：透明、亮度 81.5 不用調、臉的大小跟 Idle 一樣不用放大；辮子跟兜帽一樣高 → `HeadCenterXOverride` 1060；手 (440, 625) / 100。scratchpad 模擬：程式的衝刺前傾 10° 會讓後腳浮起來 → `dashLeanAngle` 改 0（Prefab 和預設值），拉長 15% 保留。使用者已按整理選單、試過回報 OK | 疾行中的荒原斗士.png |
| Death | 可砍（現在站立圖往前倒 85° 堪用）；美術週有空再生（PROMPTS.md 還沒有這張的 `<POSE>`，要新寫） | |
| Shoot | ✅ **11-17 已複製進專案**（拉弓姿勢、弓畫在圖裡、沒有箭，PROMPTS.md 步驟 6）。亮度 85.8 不用調；角色被畫小（約 86%）→ `WandererSpriteSetup.PoseScale` 放大 1.16；弓尖比兜帽高 → `HeadCenterXOverride` 540；搭箭 `ShootNockPixels` (573, 340)。scratchpad 模擬過：大小、頭的位置跟 Idle 對得上，箭架在握弓的手上 → 箭長改 0.8。另修 `BowWeapon` 箭的拉動方向（剛拉時在前、拉滿時箭尾在手上）。使用者已按整理選單、試射回報「還行」。**11-17 箭加重力功能**（使用者問「箭是不是要有重力」），但**使用者決定先設 0（直線）**，程式預設和 Prefab 都是 0；想要時改 `BowWeapon.arrowGravity`（建議 5（Arrow 是 Kinematic，在 `FixedUpdate` 自己加速並把箭頭轉向飛行方向；0 = 直線），弱箭約 11 單位落地、拉滿約 20 單位 → 蓄力也等於射程 | 全副武裝的荒野弓手.png |
| Hurt（可選） | 想做「受傷姿勢」時再生，`PlayerAnimator` 也要加狀態 | |

### 測試工具（都在 `Player/`）
- `Testing/TestShooter`（扇形彈幕：`bulletsPerShot` 3、`spreadAngle` 30、`fireInterval` 1）、`Testing/TestProjectile`（黃色可彈、紅色不可彈）。
- `Testing/TestAHelper`：只在 Test_A 自動出現，左上角顯示血量、死亡 1.5 秒後自動重來、按 R 重來；**按 B 叫出 C 的 Boss**（11-17 加：紅色方塊＋Kinematic Rigidbody2D＋BoxCollider2D＋C 的 `BossController`，做法跟 D 的 C BOSS 按鈕一樣；會關掉射擊台；左上角顯示 Boss 血量）。
- **11-17：`Player.prefab` 根物件加了 Tag「Player」**。C 的 `BossController` 用 `FindGameObjectWithTag("Player")` 找玩家；以前只有 D 在 Main／Test_D 的場景覆寫裡補 Tag，Test_A 沒有 → Boss 找不到玩家。
- **測弓打真 Boss 用 Test_A 按 B**：`Test_D` 的 `weaponSelectionPrefab` 是空的（走廊武器台沒武器、選不了弓）；`Main` 有選武器但 `bossPrefab` 是空的（C 的 Prefab 還沒進來，進不了戰鬥）。等 C 交 Prefab、D 接進 Main 後，才能在 Main 完整打一場。
- `Editor/TestSceneBuilder`：選單 **BossGame → A → 建立 Test_A 測試場景**。
- 跟 C 的真 Boss 試打：開 Test_D → Play → ENTER THE CORRIDOR → ENTER ARENA → 右上 TEST TOOLS → C BOSS（Test_D 是 D 的場景，離開時按 **Don't Save**）。

## 給 Claude 的規則
- **使用者是 A 時**：只改 `Assets/_Game/Player/`、`Assets/_Game/Weapons/Bow/`（弓，11-11 起）和 `Scenes/Test/Test_A.unity`。弓的現有檔案（`Weapons/Prefabs/Bow.prefab`、`Weapons/art/Bow.png`、`Arrow.png`）還在 B 的資料夾，要搬請使用者在 Unity 裡拖、先跟 B 講。弓要跟 B 的武器風格一致（平常漂浮在身後、攻擊時顯現）。其他人的資料夾一律不改；真的需要時先說明原因，請使用者跟負責人確認（例：C 同意後，A 代刪了 C 的 `BossStandaloneContracts.cs`）。
- 遵守 `TEAM_RULES.md`；改 `Core/`、`Assets/Settings/`、`ProjectSettings/`、`Packages/`、`.gitignore`、`.github/` 前先提醒要問全隊。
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
| 隊友在 GitHub 網頁或雲端（Codex／Claude）新增檔案 | 不會有 `.meta`，而且網頁不能傳資料夾。請他們在自己電腦用 Unity 加入再用 GitHub Desktop 上傳 |

## 隊友狀態（最後檢查：2026-11-17 15:50 的 Pull）
- **11-17 15:50 A 上傳 `8a2b6bd`（拉弓圖、Player Tag、Test_A 按 B 叫 Boss…）＋合併 D 的 3 筆**（雲端 Claude）：走廊改成**往右走進出口就開戰**（新 `Core/CorridorArenaGate.cs`、`GameFlowController` 加 56 行、Main／Test_D 有改），拿掉 BEFORE THE FIGHT 視窗；出口提示箭頭改線條擺動。只動 D 的檔案，沒有衝突。
- **Claude 沒辦法自己 Fetch**（repo 是私人的，登入在 GitHub Desktop 裡）。要看隊友新東西：請使用者按 **Fetch origin**（先別 Pull）→ Claude 用 `git log HEAD..origin/main --stat` 看
- **11-17 B 上傳「武器選擇」（9fe1eea）**：`EquippedWeapon` 改成**漂浮在玩家身後**（SmoothDamp 跟隨、上下浮動，新欄位 distanceBehind／hoverHeight／followTime／bobAmplitude／bobFrequency）；`CorridorWeaponSelection` 武器台改用各 Prefab 的 Visual 圖顯示；新工具 `Editor/SheathedWeaponSetup.cs`（選單「套用入鞘打刀」，只動 Uchigatana）＋`art/UchigatanaSheathed.png`。他也改了舊位置的 Bow.prefab（Visual 縮成 0.0971875＋漂浮數值），A 已先抄進 `Weapons/Bow/Bow.prefab` 再上傳，Git 自動合併成功。**仍然沒有攻擊／扣血程式**。
- 合併時的做法（下次遇到「隊友改了 A 搬走的檔案」可照做）：先用 `git diff HEAD origin/main -- <舊路徑>` 看隊友改了什麼 → 抄進新位置的檔案 → 自己新增的段落不要放在隊友也有改的地方（例如都加在檔案最後）→ 用 `git merge-file` 在 scratchpad 模擬三方合併確認 0 衝突 → 才讓使用者 Commit → Pull → Push

## （舊）隊友狀態（2026-11-11 凌晨的 Fetch）
- 11-11 時：C 的 Boss Prefab 還沒進團隊專案；B 從 11-10 17:22 後沒有新 commit，Weapons 資料夾**沒有任何攻擊／扣血程式**（只有選武器、掛武器）；D 已放寬武器掛點測試。
- **C**：Boss 程式與 A 的彈刀相容（D 實測 28 項通過，反彈子彈打 Boss 22.5、子彈打玩家 15）；.meta 與 `Test_C` 已補。**還缺**：Boss Prefab（D 的 Main 因此不能開戰）、二階段刀招。C 有一份獨立專案，內含 Boss 動畫圖和 `BossPrefabBuilder.cs`（路徑要從 `Assets/Boss` 改成 `Assets/_Game/Boss`），已請 C 用 Unity 拖進團隊專案。
- **B**：11-10 17:22 上傳「選武器」：`CorridorWeaponSelection`（走廊靠近武器台按 **F** 裝備，實際生成到玩家的 `WeaponMount` 底下）、`EquippedWeapon`、3 把武器 Prefab（Uchigatana／Greatsword／Bow，**目前只有外觀、沒有攻擊**）、`Editor/WeaponSelectionSetup.cs`；也改了 D 的 Main.unity（接上 `weaponSelectionPrefab`）。
  - **已確認（11-10 使用者在 Main 截圖）**：`EquippedWeapon.LateUpdate` 依 `FacingDirection` 自己再翻轉一次位置和 scale，但 `PlayerController` 已經翻轉玩家根物件 → 往左走時武器跑到背後。修法：刪掉 `LateUpdate` 那段翻轉。這是 B 的檔案，已請使用者轉告 B。
  - **刀浮在角色前方半空**：B 的刀圖 Pivot 在中間、Visual 往上 0.544（刀柄端大約在 WeaponMount 下方 0.23）；問題主要是 A 的 `WeaponMount` 還在灰盒時期的 (0.65, 0.2)，女劍客 Idle 的前手約在 **(0.21, 0.07)**。手的位置每個姿勢都不同。
  - 武器攻擊程式還沒有 → 仍是最大時程風險（3 把武器攻擊、大招、全部武器動畫都還沒做）。
  - 11-11：B 決定武器平常漂浮在身後、攻擊時顯現（參考《鳴潮》），武器動畫全由 B 做。
- **D**：Main／Test_D、HUD、標題、走廊、暫停、勝敗、手繪背景都完成，已接上女劍客；11-10 晚把玩家血條／大招條改精簡（`HudSlantedGraphic`），也（用雲端 Claude）把走廊操作提示移開、不擋 B 的選武器提示。等 C 的 Boss Prefab。

## 待辦
> **下次對話從這裡開始**（2026-11-11 傍晚交接，使用者換對話）
>
> **11-11 做了什麼**
> - 5 段跳躍的圖都齊了：Takeoff（使用者重生的版本）、Apex 已複製、已量手，**使用者已按整理選單（Console「完成 8 張」）**
> - 新功能「**頂點懸停**」（`PlayerController`：跳到頂重力 × 0.5，只在真的起跳、沒短跳時），VS Code 無錯誤，**還沒在 Unity 試**
> - 看了 B 站跳躍教學影片，重點寫在 `Player/REFERENCES.md`；`TUNING.md` 補了懸停的兩個數值
> - 期限改 **12/11**（建議 11/30 功能凍結，待全隊討論）；**弓改由 A 做**，分工表（本檔＋`TEAM_RULES.md`）已更新，資料夾 `Weapons/Bow/`
> - 白底去背工具存進專案：`Player/Art/Wanderer/Tools~/remove_white_bg.ps1`（`~` 結尾 Unity 會忽略，不用 .meta；用法 `-InPath 原圖 -OutPath 輸出 -MinHole 10`）。其他 scratchpad 工具（量手十字、刀預覽）換對話就沒了，需要時重寫
>
> **11-17 更新：全部都上傳了**（14:48 `bfebd20`＋跟 B 的 `9fe1eea` 合併 `7209d69`，沒有衝突）。下面這行是 11-11 的舊清單，已處理完。
> （舊）**本機還沒上傳**：`PlayerAnimator.cs`（跳躍用哪些圖的勾選框）、`Wanderer_Jump.png`（新版普通跳躍）、`PlayerController.cs`、`WandererSpriteSetup.cs`、`Player.prefab`、`PROMPTS.md`、`TUNING.md`、`CLAUDE.md`、`TEAM_RULES.md`、`Wanderer_Takeoff.png`＋meta、`Wanderer_Apex.png`＋meta、`REFERENCES.md`＋meta、`Tools~/remove_white_bg.ps1`。`Test_A.unity` 的覆寫 11-11 已拿掉，現在跟 GitHub 一樣、不會出現在清單。**TEAM_RULES 改了，上傳前請使用者在群組講**（弓改 A、`Weapons/Bow/`）。
>
> **下次的順序**
> 1. 請使用者在 Test_A 試完整 5 段跳躍＋頂點懸停（長按、輕點都試），問感覺 → 需要時調數值（`TUNING.md`）
> 2. 列檔案清單 → 使用者同意後上傳；提醒在群組講分工表、問 B 搬弓的檔案和共用漂浮程式
> 3. （11-11 晚更新）A 只做弓：試射 → 拉弓圖 Shoot → 正式流程測試 → 上傳。彈刀動畫改由 B（暫定）；Dash、Death 圖可砍，美術週有空再說
> 4. 弓（11/30 前）：等 B 回覆後開始
>
> 11-10 深夜：Land 圖、`TUNING.md` 已上傳（`TUNING.md.meta` 後來 11-11 補傳了）。
>
> 更早的交接：5 段跳躍＋下落加速＋空中頭頂對齊＋換圖淡化都做完，使用者試過 OK；Fall 圖已套用；11-10 21:36 已上傳並跟遠端同步（`SceneTemplateSettings.json` 現在是 repo 檔案，本機舊檔備份在 scratchpad）。之後使用者在 Main 截圖確認 B 的刀往左會跑到背後（B 的 bug），也看到刀浮在前方半空 → 做了「武器掛點跟著腰間／手」，**預設關閉**等跟 B 討論，11-10 22:28 已上傳。接下來：問 B 的討論結果；接著生 **Land** 圖（PROMPTS.md 步驟 4 第 2 行），新圖記得量手和腰。

- [x] Pull 後實測 B 的選武器 → 確認往左時刀跑到背後；已給使用者轉給 B 的訊息
- [x] 跟 B 討論武器顯示 → B 決定「漂浮在身後、攻擊時顯現」，動畫全由 B 做
- [x] 上傳 `CLAUDE.md`、`TEAM_RULES.md` 分工表（11-11 01:04）
- [x] 上傳 `Player/TUNING.md.meta`（11-11 補傳）
- [ ] 上傳 11-11 的修改（清單見上方交接）；`Test_A.unity` 的沒作用覆寫可在 GitHub Desktop 按 Discard changes 丟掉（問過使用者再說）
- [ ] 在群組跟全隊討論新時程（12/11 期限、建議 11/30 功能凍結），定案後改上面的時程表
- [x] 5 段跳躍的圖都齊（Takeoff、Apex 11-11 套用）
- [ ] 試完整跳躍＋頂點懸停的手感，需要時調數值
- [ ] （可砍，美術週有空再做）Dash、Death 圖。Parry 圖 11-11 改由 B 負責（暫定）
- [ ] **弓（11-11 晚開始做，計畫在 `~/.claude/plans/wobbly-pondering-wand.md`）**：使用者決定 = **不漂浮、只在射箭時出現（拉弓姿勢圖 `Wanderer_Shoot.png`，弓畫在圖裡、沒有箭）**、**按住左鍵蓄力放開射**（點一下弱箭 5、拉滿 0.8 秒強箭 20）、**往面向水平射**；不碰 B 的刀／大劍。已寫：`Weapons/Bow/BowWeapon.cs`、`Arrow.cs`、`Testing/TestTargetDummy.cs`、`Editor/BowTestSetup.cs`（選單「在 Test_A 放弓和靶子」）；`PlayerController.SpeedMultiplier`；`PlayerAnimator` 加 `State.Aim`／`IsAiming`／`AimCharge`／`PlayShotRecoil()`／`shootSprite`／`shootNock`；`WandererSpriteSetup` 認得 `shoot`、加 `ShootNockPixels`、`HeadCenterXOverride`（弓尖比兜帽高時手動指定頭的位置）；PROMPTS.md 步驟 6。**`Weapons/art/Bow.png` 不搬**（B 的 `WeaponSelectionSetup.cs` 讀這個路徑）。11-11 23:2x：使用者已把 `Bow.prefab`、`Arrow.png` 拖進 `Weapons/Bow/`（WeaponSelection.prefab 仍連著）、Unity 編譯無錯；Claude 已改 Bow.prefab（加 BowWeapon＋arrowSprite、`EquippedWeapon` 取消勾選但保留給走廊顯示 BOW、Visual 的 SpriteRenderer 關掉）。使用者已按選單放弓和靶子（Test_A 有改）。**使用者決定拿弓不能彈刀**：`PlayerParry.AllowParry`（不是 `enabled`，因為 D 的暫停會開關 `PlayerParry.enabled`），`BowWeapon.OnEnable` 設 false、`OnDisable` 設回 true。`TUNING.md` 已加弓的數值表。**11-17 已上傳**（跟 B 合併成功，弓不漂浮、刀和大劍漂浮）。11-17 使用者試射回報「**還行**」（數值先不動）。下一步：生拉弓圖（檢查亮度要跟 Idle／Run 差不多）→ Test_D 正式流程 → 上傳。弓的大招不在這次範圍
- [ ] （舊）**弓（11-11 起 A 負責）**：分工表已更新（CLAUDE.md、TEAM_RULES.md，上傳前在群組講）。下一步：跟 B 確認 (1) 搬 `Bow.prefab`／`Bow.png`／`Arrow.png` 進 `Weapons/Bow/`、(2) B 的漂浮／顯現程式能不能共用，弓才會跟另外兩把一致；然後做弓的攻擊＋箭（打到 Boss 要 `IDamageable.TakeDamage` 並 `GameEvents.RaisePlayerDamageDealt` 累積大招）。**11/30 功能凍結前**完成。可能需要「拉弓」姿勢圖
- [ ] 用真 Boss 試彈刀手感：**使用者 11-11 決定延後**，等 B 的武器攻擊和 C 的 Boss Prefab 都好了，到 Main 實際打；需要時調 Player.prefab 數值，同步更新 `TUNING.md`
- **11-11 攻擊姿勢**：B 的攻擊是「角色拿刀揮砍」→ 角色需要攻擊姿勢圖。**A 不主動接**（使用者覺得事情太多），只問 B 打算怎麼做；建議每把武器先 1 張（換圖越少越順）。B 真的需要 A 幫忙生再看 A 的時間
- 武器動畫、彈刀動畫（11-11 暫定）都由 B 處理，A 不用管。B 來要手的位置再提供；「腰間／手」功能保持關閉，之後確定沒用可刪（`PlayerAnimator` 那段＋`WandererSpriteSetup` 的 `WaistPixels`）
- [ ] （可選，11/30 前）被打擊退（A 的移動）、受傷姿勢圖 Hurt；彈刀 hitstop 屬於 D 的打擊感，要先跟 D 講
- [ ] （可選）全隊同意後，把 `.vscode/`、`*.slnx` 加進共用 `.gitignore`；在 TEAM_RULES 加上用 AI 雲端改程式的規則
- 之後可做：學習時讓 Claude 帶讀 `PlayerController.cs`
