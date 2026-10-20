# BossGame

2D Boss 戰遊戲。走廊選武器（大刀／武士刀／弓）→ 兩階段 Boss 戰，有彈刀、衝刺閃避、大招。

## 環境
- **Unity 6000.6.6f1**（版本號必須完全一樣，不要升級）
- 範本：Universal 2D
- 輸入使用新版 Input System（`Assets/Settings/InputSystem_Actions.inputactions`）

## 分工與資料夾
> 詳細的「誰能改哪些檔案」規則請看 **[TEAM_RULES.md](TEAM_RULES.md)**。

所有我們自己的東西都放在 `Assets/_Game/` 底下：

| 資料夾 | 負責人 | 內容 |
|---|---|---|
| `Core/` | D | 共用程式（DamageInfo、IDamageable、GameEvents），**改之前先在群組講** |
| `Player/` | A | 玩家移動、衝刺、彈刀、血量 |
| `Weapons/` | B | 三把武器、大招、走廊選武器 |
| `Boss/` | C | Boss 狀態機、招式、子彈 |
| `UI/` | D | 血條、大招條、選單 |
| `Scenes/` | D | 正式場景（只有 D 能改） |
| `Scenes/Test/` | 各自 | 每人一個測試場景，例如 `Test_A.unity`，只動自己的 |
| `Art/`、`Audio/` | 共用 | 圖片、音效素材 |

## 共用規則
- **傷害**：會受傷的東西實作 `IDamageable`，攻擊時呼叫 `TakeDamage(new DamageInfo(傷害, gameObject, 能否彈刀))`。
- **事件**：系統之間用 `GameEvents` 溝通，例如造成傷害時呼叫 `GameEvents.RaisePlayerDamageDealt(傷害)`。
  監聽要在 `OnEnable` 加、`OnDisable` 移除。
- 做好的東西做成 **Prefab** 交給 D 放進正式場景。

## Git 規則（GitHub Desktop）
1. **開工前**：Fetch → Pull
2. **做完一小段**：寫清楚的 commit 訊息 → Commit → Push
3. 不要改別人資料夾裡的檔案；真的要改，先在群組講
4. `.meta` 檔一定要跟著一起 commit
5. Push 前它說要先 Pull，就先 Pull 再 Push
