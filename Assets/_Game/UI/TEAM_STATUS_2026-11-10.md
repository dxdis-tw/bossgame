# 團隊整合檢查（2026-11-10 最新驗收）

驗收基準：GitHub main `8064f22fa696c9e1a7934119bcc6dba4ab4a9689`，包含 C 在本次驗收期間上傳的 BossController／BossBullet 修正。以完整專案程式碼建置 Windows Test_D；D 的 **78 項**與 C 的 **28 項**自動驗收全部通過。

驗收後同步 B 的 `c13f865`：僅新增五張尚未引用的武器圖片，沒有變更已驗收的程式或場景。

| 分工 | 已交付／本次推進 | 尚缺項目 |
|---|---|---|
| A 玩家 | 新版 Player.prefab、女劍客 Idle 圖、PlayerAnimator；D 已回復四個場景實例的顏色／材質，並補全域光 | 目前只有 Idle 圖，其他姿勢由 A 的程式借圖與變形 |
| B 武器 | 已上傳 Arrow、Bow、Greatsword、Saya、Uchigatana 五張 PNG | 圖片匯入 .meta、武器／選武器／大招 Prefab 與程式 |
| C Boss | 28 項實戰驗收通過，包含實際彈反、反擊、血量、二階段、死亡事件與子彈清場 | Boss Prefab、有效 Test_C、四支程式的 .meta；目前二階段仍是彈幕，未見刀招 |
| D 整合 | 女劍客正式場景接線、全域光、C BOSS 試玩入口、可重跑的 C 驗收；78 項 UI／流程驗收通過 | B／C 完成交付後接入正式 Main |

## C 實際執行結果：28 項通過

使用 A 的玩家 Prefab、C 的 BossController／BossBullet、D 的場景／HUD 執行。C 尚未交付 Prefab，因此測試外觀與碰撞體由 D 提供；通過結果不等於正式 Boss Prefab 已驗收。

- Test_D 標題沒有被 C 的測試初始化建立 Boss 或假玩家。
- Boss 初始 300 HP、FirePoint 自動建立、一階段三發／二階段五發實際子彈。
- 實際子彈命中 A 玩家扣 15 HP；致命子彈觸發 D 的失敗畫面。
- Boss 受傷更新血條、半血只觸發一次二階段、HUD 顯示 PHASE II。
- 右鍵經 Input System 開啟 A 的彈刀窗口；黃色彈反後玩家不扣血、成功事件發出、子彈保留並反向。
- 反彈子彈與 Boss 實際碰撞，造成 22.5 HP 傷害；沒有未定義 Tag 的執行錯誤。
- 暫停凍結子彈；Boss 死亡顯示勝利；一擊致死不先進二階段。
- 重試重建 Boss 與玩家、血量與階段重設；返回標題清除 Boss 與全部子彈。

較早版本實測的「彈反後誤刪子彈」與「PlayerBullet Tag 未定義」已由 C 的新提交修正，最新驗收不再失敗。本次沒有代改 C 的來源。

## 正式整合仍需交付

1. **C 的 Boss Prefab**：附正確 Sprite、Rigidbody2D、Collider、BossController、FirePoint，連同 Unity 產生的 .meta。D 可再接到 Main 的 GameFlow → Boss Prefab。
2. **有效 Test_C 場景**：目前 `Test_C.unity` 仍是 C# 文字，不是 Unity 場景；需 C 在 Unity 建立並交付。
3. **C 四支程式的 .meta**：BossBullet.cs、BossController.cs、TestInteractiveController.cs、TestSceneInitializer.cs 尚未上傳 .meta。本機自動產生的版本未代 C 提交。
4. **B 的武器與選武器系統**：Main 保留缺少武器／Boss Prefab 時不可進入空戰鬥的檢查。CHARGE／USE ULT 仍是 D 的 UI 模擬，不代表 B 的大招已完成。

## 手動試跑

先使用 **BossGame → D Integration → Build Windows Preview** 建置，開啟 `Builds/DIntegrationPreview/BossGame-D.exe`。進入戰鬥後展開 **TEST TOOLS → C BOSS**，就會換成 C 的實際 Boss；也可使用 `-cBossPreview` 參數直接進場。

- A/D 移動、空白跳躍、Left Shift 衝刺、滑鼠右鍵彈刀，Esc 暫停。
- C BOSS 模式的 BOSS -100、PHASE 2、WIN 呼叫實際 Boss 受傷邏輯；B 尚未交付武器，因此可用測試按鈕扣 Boss 血。
- Boss 外觀仍是 D 測試方塊；玩家已使用 A 的女劍客，保留 Prefab 連結。
- 已實際檢視走廊、女劍客原色、Boss 血條、二階段彈幕、低血量、失敗及重試畫面。

## 重跑驗收

- `DIntegrationTools.IntegrateAndTest`：更新玩家場景接線、檢查 Main／Test_D、建置預覽，再執行 78 項 D 驗收。
- 建置後執行 `DIntegrationTools.RunBossTests`：對同一份預覽執行 28 項 C 驗收。
- 兩者可使用 Unity `-batchmode -nographics -quit -projectPath ... -executeMethod ... -dResultsFile ... -logFile ...`；成功或失敗報告都會保存。
- 也可直接啟動預覽：`-batchmode -nographics -cBossTests -dResultsFile "<ASCII 結果路徑>" -logFile -`。

本次未修改 A／B／C 的來源資產或全隊 ProjectSettings；Unity 產生的 D 測試程式 .meta 隨修改提交。
