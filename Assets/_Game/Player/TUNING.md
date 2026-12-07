# 玩家手感數值表（A）

這裡列出玩家身上**可以自己調的數值**、現在是多少、調大調小會怎樣。
數值是 2026-11-10 `Player.prefab` 上存的值。

## 怎麼改（一定要改在 Prefab 上）

1. **先停止 Play**（Play 中改的數值，停止後會全部消失）
2. 在下方 **Project** 視窗找到 `Assets/_Game/Player/Player.prefab`，**雙擊**進去
3. 點左邊 Hierarchy 最上面的 **Player**
4. 右邊 **Inspector** 往下捲，找到下面表格寫的元件（例如 Player Controller），改數字
5. 按 **Ctrl+S** 存檔，再按左上角的 **<** 箭頭離開 Prefab

> 💡 **滑鼠停在欄位名稱上**會跳出中文說明。
> 💡 **想先試再決定**：Play 中直接改數字看效果，覺得好就**把數字記下來**，停止後再照上面步驟改進 Prefab。
> ⚠️ 不要在場景（Main、Test_A）裡點 Player 改。那只會改到那個場景（欄位旁會出現藍線），其他場景不會變。

---

## Player Controller（移動、跳躍）

| Inspector 欄位 | 現在 | 做什麼 | 調大 → / 調小 → |
|---|---|---|---|
| Move Speed | 7 | 左右移動速度 | 跑更快 / 更慢 |
| Jump Force | 14 | 起跳的力道（現在大約跳 3.3 單位高，角色身高 1.5） | 跳更高 / 更矮 |
| Coyote Time | 0.1 | 走出平台邊緣後，還能補跳的寬限時間（秒） | 更寬鬆 / 更嚴格 |
| Jump Buffer Time | 0.1 | 落地前提早按跳，落地時自動跳的緩衝（秒） | 更寬鬆 / 更嚴格 |
| Jump Cut Multiplier | 0.5 | 提早放開空白鍵時，上升速度剩幾成（短按小跳、長按大跳） | 小跳變高（1 = 沒有小跳）/ 小跳更矮 |
| Fall Gravity Multiplier | 1.5 | 往下掉時重力變幾倍 | 掉更快、更不飄 / 更飄（1 = 上升下降一樣快） |
| Jump Hang Gravity Multiplier | 0.5 | **頂點懸停**：跳到最高點附近時重力變幾倍（只有按住跳躍鍵跳到頂才有，短跳、走下平台不會） | 越接近 1 越不停（1 = 關掉）/ 越小在頂點停越久（0 = 會停在空中，太誇張） |
| Jump Hang Speed Threshold | 1 | 上下速度小於這個值算「在最高點附近」 | 懸停範圍更大、停更久 / 更短 |
| Disable Ime While Playing | ✅ | 遊戲中關掉中文輸入法 | **不要關**，關了按 Shift 會被注音吃掉 |
| Dpad Move Action | 搖桿十字鍵 | 另外加的十字鍵移動（只用左右，左搖桿沒推時才用）。A/D、←/→、左搖桿、空白鍵、✕ 在全隊共用的按鍵設定檔，不在這裡改 | — |
| Stick Snapback Window | 0.1 | **搖桿回彈保護**（12-03 加）：快速把左搖桿往一邊撥再放開，搖桿彈回中間時會衝過頭到另一邊一下，角色就轉回去了。往一邊推超過一半之後這麼多秒內，反方向的小幅度輸入當作沒推 | 擋得更久（真的要轉身時會慢一點點）/ 擋得更短（0 = 關掉） |
| Stick Snapback Max Input | 0.6 | 反方向推得比這個幅度（0～1）小才當成回彈 | 回彈擋得更徹底，但轉身要推更多 / 只擋很小的回彈 |

## Rigidbody 2D（物理）

| Inspector 欄位 | 現在 | 做什麼 | 注意 |
|---|---|---|---|
| Gravity Scale | 3 | 整體重力 | 改了會同時影響跳多高、掉多快，通常要跟 Jump Force 一起調。只想讓下落變快就改上面的 Fall Gravity Multiplier |

## Player Dash（衝刺：Left Shift、搖桿 B／PS 的 ○、按下左搖桿）

| Inspector 欄位 | 現在 | 做什麼 | 調大 → / 調小 → |
|---|---|---|---|
| Gamepad Dash Action | 搖桿 B（PS 的 ○） | 另外加的搖桿衝刺鍵。點開按 + 可以加別的鍵，雙擊那一行可以換鍵。左 Shift、按下左搖桿在全隊共用的按鍵設定檔，不在這裡改 | — |
| Dash Speed | 20 | 衝刺速度 | 衝更遠更快 / 更近 |
| Dash Duration | 0.15 | 衝刺持續幾秒（衝刺距離 ≈ 速度 × 時間 = 3 單位） | 衝更遠 / 更近 |
| Invincible Duration | 0.2 | 衝刺的無敵時間（秒），**每一下衝刺都從頭算**（12-03 起每下都無敵：一直連衝就一直無敵） | 更好閃 / 更難閃。建議 ≥ Dash Duration |
| Cooldown | 0 | 衝完要等幾秒才能再衝。12-03 從 0.5 改 0：可以一直連續衝刺 | 不能連衝 / 可以連衝 |
| Max Air Dashes | -1 | 在空中最多衝幾次（落地重置）。**-1 = 無限**（12-03 起；空中一直連衝可以一直橫著飛）、0 = 空中不能衝 | 空中能衝更多次 / 更少次 |
| Dash Buffer | 0.15 | 還不能衝的時候（例如彈刀硬直快結束）先按的衝刺鍵保留幾秒，能衝的那一刻自動衝出去。衝刺中按的不受這個限制，一定會接著衝 | 提早很多按也算 / 要抓準時機按 |

## Player Parry（彈刀：滑鼠右鍵、搖桿 LB／PS 的 L1）

| Inspector 欄位 | 現在 | 做什麼 | 調大 → / 調小 → |
|---|---|---|---|
| Parry Action | 滑鼠右鍵、搖桿 LB（PS 的 L1） | 彈刀按鍵。點開按 + 可以加別的鍵，雙擊那一行可以換鍵 | — |
| Parry Window | 0.2 | 按下後有幾秒算「彈刀中」 | **更簡單** / 更難 |
| Whiff Stun Duration | 0.3 | 沒彈到東西的硬直（秒），不能動 | 亂按懲罰更重 / 更輕 |
| Success Cooldown | 0 | 彈成功後要等幾秒才能再彈 | 不能連彈 / 0 = 可以連續彈 |
| Chain After Success | 勾 | 彈到東西之後可以馬上再按、開新的彈刀窗口（Boss 連射 3 發間隔 0.2 秒，要一發一發彈）。12-01 D 加 | 取消勾 = 要等窗口結束才能再按（以前的做法） |
| Chain Buffer | 0.15 | 窗口裡還沒彈到就先按了下一下，這幾秒內按的會在彈到的那一刻自動接下一個窗口（提早了多久就多給多久）。揮空硬直中按的不算 | 連按更寬鬆 / 0 = 太早按的不算 |
| Sprite To Flash | 空的 | 測試用：彈刀時要變色的圖。**空的 = 不變色**（12-01 拿掉：以前接角色的圖、青色，角色會變綠） | — |
| Parry Color | 白色 | 測試用：彈刀時的顏色（白色 = 不變色） | — |

## Player Health（血量）

| Inspector 欄位 | 現在 | 做什麼 | 調大 → / 調小 → |
|---|---|---|---|
| Max Health | 100 | 最大血量（Boss 子彈一發 15） | 更耐打 / 更脆 |
| Hurt Invincible Duration | 0.6 | 被打後的無敵時間（秒） | 不容易被連續打 / 容易被連打 |
| Hurt Color | 紅色 | 受傷時閃的顏色 | — |

## Player Animator（動畫、動作感）

| 分類 | Inspector 欄位 | 現在 | 做什麼 |
|---|---|---|---|
| 站立：呼吸 | Breath Amount | 0.02 | 呼吸時身體伸縮多少（0.02 = 2%） |
| | Breath Rate | 0.8 | 每秒呼吸幾次 |
| 跑步：晃動 | Run Bob Height | 0.05 | 跑步上下彈跳的高度 |
| | Run Step Rate | 8 | 每秒踏幾步（兩張跑步圖換多快） |
| | Run Lean Angle | 5 | 跑步往前傾幾度 |
| 跳躍用哪些圖 | Use Takeoff Sprite | ☐ 關 | 打勾：起跳先顯示蹬地圖 0.1 秒。關：直接換上升圖（拉長照樣有） |
| | Use Apex Sprite | ☐ 關 | 打勾：最高點換最高點圖。關：最高點不換圖 |
| | Use Fall Sprite | ☐ 關 | 打勾：往下掉時換下落圖。關：下落也用上升圖，**整個空中只用一張圖**（現在的設定，最順） |
| | Use Land Sprite | ☐ 關 | 打勾：落地顯示蹲低圖。關：只用站立圖壓扁再彈回 |
| 起跳 | Takeoff Stretch | 0.12 | 起跳瞬間拉長多少（像彈簧） |
| | Takeoff Duration | 0.1 | 起跳動作（蹬地圖）持續幾秒（Use Takeoff Sprite 打勾才看得到圖） |
| 空中 | Apex Speed | 2.5 | 速度小於這個算「最高點」（Use Apex Sprite 打勾才有用），越大最高點圖顯示越久 |
| | Jump Stretch | 0.08 | 上升時拉長多少 |
| | Fall Stretch | 0.06 | 下落時拉長多少 |
| | Rise Speed For Max Stretch | 14 | 上升多快時拉到最長，**跟 Jump Force 一樣就好** |
| | Fall Speed For Max Stretch | 20 | 下落多快時拉到最長 |
| | Air Lean Angle | 6 | 在空中往前移動時前傾幾度 |
| | Air Speed For Max Lean | 7 | 水平多快時傾到最多，**跟 Move Speed 一樣就好** |
| 落地 | Land Squash | 0.15 | 落地壓扁多少 |
| | Land Duration | 0.12 | 落地壓扁（和蹲姿圖）持續幾秒：調大蹲比較久，調小站起來比較快 |
| 衝刺 | Dash Stretch | 0.15 | 衝刺時橫向拉長多少 |
| | Dash Lean Angle | 0 | 衝刺前傾幾度。11-17 有衝刺圖後改 0（圖本身已壓低；傾斜會讓後腳浮起來） |
| 彈刀 | Parry Punch | 0.1 | 按彈刀時角色放大多少（有打擊感） |
| | Parry Punch Duration | 0.1 | 放大恢復要幾秒 |
| 死亡 | Death Fall Angle | 85 | 死掉往前倒幾度（90 = 躺平） |
| 拉弓 | Aim Lean Back | 4 | 弓拉滿時身體往後仰幾度 |
| | Recoil Kick | 0.06 | 放箭時角色往後退多少 |
| | Recoil Squash | 0.05 | 放箭時橫向壓扁多少 |
| | Recoil Duration | 0.12 | 後座力恢復要幾秒 |
| 換圖淡化 | Crossfade Duration | 0 | 換圖時舊圖淡掉要幾秒。0 = 直接換（11-11 決定不要淡化）。調大比較柔但像殘影 |
| 武器掛點 | Weapon Follows Body | ☐ 關 | 打勾後武器平常在腰間、攻擊時在手上。**等跟 B 討論好再開** |
| | Hand Follow Speed | 30 | 武器移到新位置多快（30 ≈ 0.1 秒） |
| 其他 | Smoothing | 20 | 拉伸、傾斜切換的平滑速度，越大越硬、越小越軟 |
| | Jump Fall Threshold | 0.1 | 沒有最高點圖時，判斷「上升／下落」的分界，通常不用動 |
| | Run Threshold | 0.01 | 左右輸入多少才算在跑，通常不用動 |

### 不要手動改的欄位
- **各動作的圖**（Idle Sprite、Run Sprite…）、**Waist Points**、**Hand Points**：都由選單 **BossGame → A → 整理角色圖並套用到玩家** 自動填，手改了下次按選單會被蓋掉
- **Visual**、**Weapon Mount**：留著讓程式自動找

## Bow Weapon（弓，`Weapons/Bow/Bow.prefab`）

改法一樣：Project 視窗雙擊 `Assets/_Game/Weapons/Bow/Bow.prefab` 進去改、Ctrl+S。
操作：按住攻擊鍵拉弓、放開射箭，往面向的方向水平射。攻擊鍵：滑鼠左鍵、**搖桿 R1**（在全隊共用的按鍵設定檔，11-20 手把從 □ 改成 R1）。**拿弓時不能彈刀**（右鍵、L1 都沒反應）。

| Inspector 欄位 | 現在 | 做什麼 |
|---|---|---|
| Arrow Sprite | Arrow | 箭的圖（箭頭朝上的圖，程式會轉成朝前） |
| Arrow Length | 0.8 | 箭的長度（角色身高約 1.5）。0.8 拉滿時箭頭剛好超出弓一點；調長箭頭會凸出弓很多 |
| Full Charge Time | 0.8 | 拉滿弓要幾秒。調小比較快能射強箭 |
| Aim Move Speed Multiplier | 0.4 | 拉弓時走路速度變幾倍（0 = 站著不能動，1 = 不減速） |
| Nock Pull Distance | 0.12 | 剛開始拉時箭比拉滿時前面多少；越拉越往後，拉滿時箭尾剛好在拉弦的手上 |
| Full Charge Pop | 0.3 | 拉滿那一下箭放大多少（提示可以放了） |
| Min Damage / Max Damage | 5 / 20 | 沒蓄力／拉滿的傷害。參考：Boss 血量 300，子彈打玩家一發 15，反彈子彈打 Boss 22.5 |
| Min Arrow Speed / Max Arrow Speed | 16 / 30 | 沒蓄力／拉滿的箭速 |
| Arrow Gravity | 0 | 箭往下掉的程度。0 = 完全直線（11-17 使用者決定先用 0）；調大掉得更快。箭越慢掉越多：5 時弱箭約飛 11 單位落地、拉滿約 20 單位 |
| Arrow Trail | 打勾 | 箭後面拖一條會淡掉的光（12-01 加，箭太小不好看清楚）。取消勾選 = 沒有拖尾 |
| Trail Color | 淡藍白（alpha 0.9） | 拖尾顏色。**不要用紅色、黃色**：跟 Boss 的子彈（黃色 = 可以彈）會搞混 |
| Min Trail Time / Max Trail Time | 0.08 / 0.12 | 沒蓄力／拉滿的拖尾留幾秒。長度 = 箭速 × 秒數（約 1.3 / 3.6 單位）。調大拖尾更長 |
| Min Trail Width / Max Trail Width | 0.05 / 0.12 | 沒蓄力／拉滿的拖尾寬度（靠近箭那端，越後面越細） |
| Min Trail Alpha | 0.6 | 沒蓄力時拖尾亮度是拉滿的幾倍。越小越能看出「有沒有拉滿」 |
| Cooldown | 0.25 | 射完要等幾秒才能再拉。一直按住的話冷卻完會自動開始拉 |
| Follow Through Time | 0.12 | 放箭後拉弓姿勢再留幾秒 |

### Ultimate（弓的大招「幻想崩壞箭」，12-03 加；12-07 照參考影片重做）

在同一個 Bow Weapon 元件的最下面，**點 Ultimate 左邊的小三角形展開**。程式在 `Weapons/Bow/BowUltimate.cs`（大招本體）、`UltimateArrow.cs`（射出去的箭）、`BowUltimateFx.cs`（特效、聲音）、`BowUltimateStage.cs`（暗場、鏡頭推近）。
操作：大招條滿了按**鍵盤 R** 或**手把 R2**（跟打刀一樣）。要站在地上、沒在衝刺。射中 Boss 造成多少傷害，大招條就累積多少。
流程（12-07）：按下 → 背景暗下來、鏡頭推近 → 聚光（背後紅色法陣、光點往手上聚）→ 成劍（天上落下紅光，螺旋劍從柄頭長出來）→ 拉弓化箭（劍拉長變細）→ 拉滿（劍尖星芒、紅色電光、劍尖前面的法陣）→ 放箭（鏡頭彈回）→ 收勢。箭一路留下漩渦環；插進 Boss 後天上一道光照下來，0.3 秒後爆炸（光柱＋火球），暗場亮回來。
圖不在 Inspector 裡：螺旋劍是程式畫的（`Weapons/Bow/Tools~/build_ultimate_art.ps1`），法陣和爆炸的火球是 Codex 畫的（`Weapons/Bow/PROMPTS.md`），要改請 Claude 改。
放箭前被打斷（暫停、收起弓）**大招條會退還**、暗場亮回來。Test_A 按 **U** 大招條直接加滿。
12-07 拿掉的欄位：Appear Time（換成 Gather Time＋Forge Time）、Hold Time（換成 Full Draw Time）。

| Inspector 欄位 | 現在 | 做什麼 |
|---|---|---|
| **大招條** | | |
| Charge Required | 100 | 大招條要累積到多少才能放（跟打刀一樣）。拉滿的箭一發 20 → 射中 5 發 |
| **施放（秒）** | | 下面 5 個時間加起來 = 按下到能動的時間（現在 **1.45 秒**，12-03 是 0.87 秒） |
| Gather Time | 0.35 | 聚光：背景暗下來、背後出現紅色法陣、紅色光點往手上聚、手前長出光球。0 = 跳過 |
| Forge Time | 0.25 | 成劍：一道紅光從天上落到手上，劍從柄頭一路長出來，劍尖一閃。0 = 跳過（劍憑空出現，12-03 的做法） |
| Draw Time | 0.4 | 拉弓：把劍往後拉滿、劍開始轉；前半段劍拉長變細，化成箭 |
| Full Draw Time | 0.2 | 拉滿：劍尖十字星芒、紅色電光、劍尖前面的法陣，停一下才放。0 = 拉滿馬上放 |
| Follow Through Time | 0.25 | 放箭後拉弓姿勢再留幾秒，然後才能動 |
| Invincible While Casting | 打勾 | 從按下到能動都無敵（12-03 使用者決定：施放中站著不能動，所以給無敵） |
| **暗場與鏡頭** | | |
| Cast Darkness | 0.55 | 從按下到爆炸，背景暗到多少（0 = 不變暗；0.55 = 畫面中間暗 55%，四周更暗）。角色、Boss、子彈不會變暗 |
| Cast Zoom | 0.06 | 施放時鏡頭推近多少（0 = 不推，0.06 = 拉近 6%），放箭後彈回。**Test_A 沒有**，要在 Main 看 |
| **螺旋劍（射出去的箭）** | | |
| Sword Length | 1.3 | 劍剛在弦上成形時的長度（角色身高 1.5） |
| Arrow Length | 1.6 | 化成箭之後的長度，也是射出去的長度（一般的箭 0.8） |
| Arrow Thickness | 0.7 | 化成箭之後的粗細：1 = 跟剛成形的劍一樣的比例，越小越細長 |
| Arrow Speed | 34 | 飛行速度（一般的箭拉滿 30） |
| Max Flight Time | 0.9 | 最多飛幾秒，時間到還沒打到東西就在空中爆炸（34 × 0.9 ≈ 30 單位，整個場地都飛得到） |
| Cast Color | 紅色 | 施放時的光的顏色：聚光的光點和光球、天上落下的紅光、成劍的光、電光、星芒。法陣是畫好的紅色，不受影響 |
| Color | 淡藍白 | 飛出去之後的光的顏色：拖尾、漩渦環、命中的光、天上照下來的光、爆炸的光柱和衝擊環。劍本身固定銀色＋金色；**劍後面的光暈固定深藍色**（12-03：原本是亮藍色，跟銀色劍身一樣亮，劍完全看不到）。**不要用紅色、黃色**：跟 Boss 的子彈會搞混 |
| Clear Bullets | 打勾 | 飛的時候、爆炸時把碰到的 Boss 子彈打散 |
| **命中與爆炸** | | |
| Impact Damage | 20 | 插進 Boss 的傷害 |
| Detonate Delay | 0.3 | 插進去後幾秒爆炸（12-03 使用者選 0.3 秒自動爆）。這段時間天上一道光照下來 |
| Explosion Damage | 70 | 爆炸傷害（半徑內每個會受傷的東西各一次，不打玩家）。插入 20＋爆炸 70 = **90，跟打刀大招一樣**（Boss 300 血） |
| Explosion Radius | 2.4 | 爆炸的**傷害**半徑。Boss 身體約寬 0.65、高 1.4，所以箭射到旁邊一點也炸得到 |
| Explosion Visual Scale | 1.5 | 爆炸的**畫面**比傷害範圍大幾倍（只影響畫面）。1.5 → 火球直徑約 7 單位（Main 的畫面高約 13.6 單位，大約半個畫面）。太大就調小 |
| Explosion Duration | 1.3 | 火球從出現到散掉幾秒（白藍光球 → 橘紅火球 → 粉紅 → 紫色淡掉） |
| **手感** | | |
| Release Knockback | 4 | 放箭時角色往後退的速度（退 0.1 秒，約退 0.4 單位）。0 = 不退 |
| Release Shake | 0.35 | 放箭時鏡頭震動（0～1）。**Test_A 沒有鏡頭震動**，要在 Main 看 |
| Explosion Shake | 1 | 爆炸時鏡頭震動（0～1） |
| Explosion Punch | 0.12 | 爆炸時鏡頭往前推近多少（0～0.3） |
| Screen Flash | 0.45 | 爆炸時整個畫面閃白的亮度（0 = 不閃） |

> 💡 **想跟 12-03 一樣快**：Gather Time 0、Forge Time 0（劍憑空出現）、Full Draw Time 0.1 → 按下到能動約 0.75 秒。不要暗場：Cast Darkness 0、Cast Zoom 0。
## 不在 Inspector 裡的（要請 Claude 改）
- 每張圖的**手、腰的位置和刀的角度**：在 `Player/Editor/WandererSpriteSetup.cs` 的 `WaistPixels`、`HandPixels`
- 角色圖的**大小**（站立身高 1.5 單位）、**對齊方式**：同一個檔案的 `TargetHeight`、`Pivot`
