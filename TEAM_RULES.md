# 檔案分工規則：誰能改哪些檔案

> 每個人在 GitHub 上都有權限改所有檔案，但**為了避免衝突，請只改自己負責的部分**。
> 要改別人的東西，**先在群組講**，對方同意再改。

---

## 1. 各自負責的資料夾（自己的就放心改）

| 負責人 | 可以自由改的資料夾 | 內容 |
|---|---|---|
| **A** 玩家＋弓 | `Assets/_Game/Player/`<br>`Assets/_Game/Weapons/Bow/`（弓專用，新資料夾） | 移動、跳躍、衝刺、彈刀判定、血量、角色圖與動作、武器掛點 `WeaponMount`、測試射擊台<br>**弓**（攻擊、箭、弓的動畫）<br>**手把按鍵**（2026-11-20 起全權負責，見第 3 節） |
| **B** 武器 | `Assets/_Game/Weapons/`（`Bow/` 除外） | 武士刀、大劍（**含武器動畫**：平常漂浮在身後、攻擊時顯現、揮砍、刀光）、**彈刀動畫**（2026-11-17 起）、大招、走廊選武器 |
| **C** Boss | `Assets/_Game/Boss/` | Boss 狀態機、招式、子彈 |
| **D** 整合 | `Assets/_Game/UI/`<br>`Assets/_Game/Core/`<br>`Assets/_Game/Scenes/`（正式場景） | 血條、選單、共用程式、正式關卡 |
| **每個人** | `Assets/_Game/Scenes/Test/Test_自己代號.unity` | 自己的測試場景，**只動自己那個** |

> 弓改由 A 做（2026-11-11）。現有的 `Weapons/Prefabs/Bow.prefab`、`Weapons/art/Bow.png`、`Arrow.png` 還在 B 的資料夾，要搬進 `Weapons/Bow/` 時**在 Unity 的 Project 視窗裡拖**（才不會弄壞走廊選武器的引用），搬之前先跟 B 講。弓的漂浮、顯現方式跟另外兩把武器一致。

---

## 2. 共用區（可以加東西，改之前先講）

| 位置 | 規則 |
|---|---|
| `Assets/_Game/Art/` | 可以新增圖片。**不要刪除或改名別人放的圖**（會讓引用壞掉） |
| `Assets/_Game/Audio/` | 同上，可以新增音效 |
| `Assets/_Game/Core/` | D 負責。別人需要新增共用介面或事件時，**先在群組講**再加，並告訴 D |
| `README.md`、`TEAM_RULES.md` | 規則有變動時，大家討論後再改 |

---

## 3. 要先問過全隊才能動

這些是整個專案的設定，改錯會影響所有人：

| 位置 | 內容 | 為什麼要小心 |
|---|---|---|
| `Assets/Settings/` | 輸入按鍵設定（InputSystem_Actions）、畫面渲染設定 | 改按鍵會影響所有人的操作 |
| `ProjectSettings/` | Unity 專案設定（圖層、物理、Tag 等） | 在 Unity 裡改 Project Settings 就會改到這裡 |
| `Packages/` | 安裝的套件 | 在 Unity 裡裝新套件就會改到這裡，所有人都要跟著裝 |
| `.gitignore` | 決定哪些檔案不上傳 | 改錯可能把幾 GB 的暫存檔傳上去 |

> 例如：想新增一個「大招」按鍵、新增 Layer、安裝新套件 → **先在群組講**。
>
> **例外：手把按鍵由 A 負責**（2026-11-20 起）。`InputSystem_Actions` 裡的手把（`<Gamepad>`）按鍵 A 可以直接改，改完在群組通知；**鍵盤、滑鼠的按鍵**照樣要先問全隊。
> 現在的手把配置（PS 手把）：✕ 跳、○ 衝刺、L1 彈刀、R1 攻擊、R2 大招、△ 撿武器、左搖桿／十字鍵移動，□ 沒有功能。只在走廊左邊的練習室裡：△ 開關練習彈、L2 大招條一鍵加滿（鍵盤是 F、U）。

---

## 4. 絕對不要手動改

| 檔案 | 說明 |
|---|---|
| `Library/`、`Temp/`、`Logs/`、`UserSettings/` | Unity 自動產生的暫存，不會上傳 |
| `*.csproj`、`*.sln` | Unity 自動產生的程式專案檔，不會上傳 |
| `.meta` 檔 | Unity 自動管理。**不要手動改或刪**，但**一定要跟著一起 Commit** |
| `Assets/Welcome/` | 範本附的歡迎頁，不用管 |

---

## 5. 重要規則

1. **不要在 github.com 網頁上直接改檔案**。一律在自己電腦的 Unity 改，再用 GitHub Desktop 上傳。
2. **搬移、改名、刪除檔案要在 Unity 的 Project 面板做**，不要在檔案總管做（不然 `.meta` 會壞）。
3. **場景檔（.unity）兩個人同時改一定會衝突**，所以正式場景只有 D 改。其他人把東西做成 **Prefab** 交給 D。
4. **每天開工前**：GitHub Desktop 按 Fetch origin → Pull。
5. **做完一小段就上傳**：寫清楚的 Summary → Commit → Push。不要累積好幾天。
6. Push 時如果要求先 Pull，就先 Pull 再 Push。出現 **conflict（衝突）** 時不要亂按，截圖到群組一起處理。

---

## 6. 需要用到別人的東西時

| 情況 | 做法 |
|---|---|
| 要讓 Boss 打玩家 | C 對玩家呼叫 `TakeDamage(new DamageInfo(...))`，不需要改 A 的檔案 |
| 要讓子彈能被彈刀 | C 的子彈實作 `IParryable`，參考 `Player/Testing/TestProjectile.cs` |
| 要讓武器傷害累積大招 | B 呼叫 `GameEvents.RaisePlayerDamageDealt(傷害)` |
| 要顯示血條 | D 監聽 `GameEvents.PlayerHealthChanged`、`BossHealthChanged` |
| 真的需要改別人的程式 | 在群組講，請負責人改，或對方同意後再改 |

> 原則：**透過 `Core/` 裡的共用介面和事件溝通，不要直接改別人的程式。**
