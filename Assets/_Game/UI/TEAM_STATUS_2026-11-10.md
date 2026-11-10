# 團隊整合檢查（2026-11-10）

檢查基準：GitHub `main` 的 `40093e2144f6a073609cd2c47fcb8980b6a21e72`。遠端只有 main，沒有開啟中的 PR 或其他工作分支。以下僅代表已上傳內容，不代表隊友本機的進度。

| 分工 | GitHub 已交付 | 整合判定 |
|---|---|---|
| A 玩家 | 移動、跳躍、衝刺、彈刀、血量、Player.prefab；最新 0bf472a 加入 WeaponMount | 已接入 Main／Test_D 共四個玩家位置，保留來源 Prefab 連結 |
| B 武器 | Weapons 目前只有 .gitkeep | 尚無可接入的武器、大招或選武器 Prefab |
| C Boss | 狀態機、兩階段扇形彈幕、彈反硬直與測試程式草稿 | 編譯及執行期阻礙尚未排除，尚無 Boss Prefab；未見二階段刀招 |
| D 整合 | 流程、HUD、正式場景、測試場景、環境美術 | A 的 Prefab 接線可獨立完成；正式戰鬥仍需 B／C 交付 |

## C 需要修正的具體項目

1. **專案無法編譯**：`BossController.cs:175` 與 `TestSceneInitializer.cs:70` 使用 `damageInfo.damage`，共用結構的欄位是 `amount`。Unity 6000.6.6f1 實際編譯回報兩個 CS1061。
2. **正式場景被測試初始化介入**：`TestSceneInitializer.AutoInitialize` 的 AfterSceneLoad 沒有限定 `Test_C`。Main 標題尚未啟用戰鬥物件時，會自動建立測試玩家及 Boss。應先檢查作用中的場景名稱，且支援新 Input System。
3. **缺少 Boss Prefab／發射點引用**：測試初始化雖建立 FirePoint，卻未賦值給 BossController 的序列化欄位，ShootSpreadBullets 因 null 直接返回。請在 Unity 配好 Prefab，連同 .meta 交付；這次新增的四支 .cs 也尚未上傳 Unity 產生的 .meta。
4. **HUD／勝敗事件未接**：初始血量、受傷、階段切換與死亡應分別呼叫 `RaiseBossHealthChanged`、`RaiseBossPhaseChanged`、`RaiseBossDied`；目前事件為註解，死亡事件名稱亦與共用 API 不同。
5. **一擊致死會先進入二階段**：TakeDamage 先檢查半血再檢查歸零。應先處理死亡，並避免過場中重複受傷重啟二階段協程。
6. **成功彈反仍刪除子彈**：BossBullet 在呼叫玩家 TakeDamage 後無條件 Destroy；玩家在此呼叫內同步 OnParried。應像 A 的 TestProjectile 一樣，彈反成功後保留子彈，且不允許紅色彈或已反彈子彈再次反彈。
7. **子彈生命週期未歸屬關卡**：Spawn 建立場景根物件。應掛在 Boss 所在關卡下，確保重試／返回標題會清掉舊彈。反彈彈與 Boss 的 Rigidbody2D 接觸也需實測。
8. **Test_C 不是有效場景**：`.unity` 內容實際是 TestSceneInitializer 的 C# 程式。請用 Unity 重建有效場景並提交 Unity 產生的 .meta；測試按鍵目前使用不相容的舊 `Input.GetKeyDown`，而「2 切二階段」的說明與實際觸發硬直不符。

依使用者決定，本次只整合 A，未修改 C 的來源。上列修正交由 C 完成。D 的正式場景仍保留「未選武器／未接 Boss 時不可開始」的檢查。

## A 接入驗證與限制

- Main／Test_D 的走廊與戰鬥共四個位置，均通過 Prefab 來源、Player 標籤、WeaponMount 偏移與縮放檢查。
- 使用 A 最新提交 `0bf472a` 加上本次 D 修改的獨立工作副本，Unity 6000.6.6f1 建置 Windows x64 Test_D 成功，獨立 Player **67 項斷言通過**。新增四項檢查涵蓋實際落地、A 鍵移動／轉向、掛點跟隨與 Space 起跳；其餘涵蓋 HUD、扣血、勝敗、暫停、重試與 Prefab 交接。
- 已實際開啟預覽，確認走廊與戰鬥的玩家顯示正常。A 的來源 Prefab、程式及測試場景未修改。
- **這不是目前 main 的整體通過結果**：獨立副本基準尚不含 C 的新程式。目前 main 的兩個 CS1061 已另外用 Unity 確認；需 C 修正後才能在完整專案重跑整合測試。
