# 玩家角色「流浪女劍客」— ChatGPT 生圖提示詞

A（dxdis-tw）用 ChatGPT 內建生圖製作，屬於 **AI 生成素材**。風格比照 D 的 `Assets/_Game/UI/Art/HandPainted/README.md`（手繪水粉、灰石、橄欖綠、暗金、低飽和）。

每個動作只生**一張關鍵姿勢**，動作感（呼吸、晃動、拉伸、壓扁）由 `PlayerAnimator.cs` 用程式補。

## 檔案命名

| 檔名 | 動作 |
|---|---|
| `Wanderer_Idle.png` | 站立（基準圖） |
| `Wanderer_Run.png` | 跑步 |
| `Wanderer_Run2.png` | 跑步第 2 張（兩腳交會的「收腳」姿勢，跑步時跟 Run 輪流） |
| `Wanderer_Takeoff.png` | 蹬地：腳剛離地、全身往上伸直（可選，沒有會借用 Jump） |
| `Wanderer_Jump.png` | 往上跳（上升中）。第 1 版縮腳，11-11 改成腳微彎的普通跳躍（見步驟 5） |
| `Wanderer_Apex.png` | 最高點：身體放鬆、腳開始往下放（可選，沒有就直接從上升換成下落） |
| `Wanderer_Fall.png` | 往下掉（可選，沒有會借用 Apex，再沒有借 Jump） |
| `Wanderer_Land.png` | 落地瞬間蹲低緩衝（可選，沒有就只做壓扁） |
| `Wanderer_Dash.png` | 衝刺 |
| `Wanderer_Parry.png` | 彈刀。**彈刀動畫由 B 做**（11-17 確定），B 生了圖再接進 `PlayerAnimator.parrySprite`。參考提示詞見步驟 7 |
| `Wanderer_Shoot.png` | 拉弓（弓畫在圖裡、**沒有箭**，箭由遊戲另外畫）。見步驟 6 |

## 步驟 1：基準圖（Idle）

上傳 D 的 `Assets/_Game/UI/Art/HandPainted/BattleArcade.png` 當風格參考，再貼這段：

```text
Use case: 2D game character sprite (player character).
Reference image: the attached arena background. Use it ONLY for art style, brushwork and palette. Do not copy its scene.

Subject: one young wandering swordswoman (female) for a 2D side-scrolling boss-fight game. Strict side view (profile), facing RIGHT. Full body, standing in a relaxed, ready idle stance with knees slightly bent. A hood pulled back just enough to show her face in profile, a long dark braid falling out of the hood down her back, a long weathered travelling cloak reaching below the knees, practical layered cloth tunic, wrapped forearms, soft leather boots. Practical adventurer clothing, athletic build. A muted dark-red scarf around the neck as the one accent colour. EMPTY HANDS: no sword, no weapon, no scabbard, no bow, nothing held (weapons are added separately in the game).

Style: refined traditional gouache and dry-brush illustration matching the reference. Matte, hand-painted, clear readable silhouette, restrained detail, soft light from the upper left. Palette: dusty olive-grey and charcoal cloak, bone and warm limestone highlights, small worn bronze buckles, muted dark-red scarf. Slightly higher contrast than the background so the character stands out.

Framing: square 1024x1024 canvas. One character only, centred horizontally, the character fills about 85% of the canvas height, feet close to the bottom edge. Genuinely TRANSPARENT background (real alpha, PNG). No ground, no cast shadow, no scenery.

Avoid: text, letters, logo, UI, border, watermark, painted checkerboard pattern, multiple characters, turnaround sheet, front or three-quarter view, glowing effects, photorealism, anime cel shading, pixel art.
```

## 步驟 2：其他姿勢

每張都**上傳滿意的基準圖**，貼下面這段，再把 `<POSE>` 換成下表的英文句子：

```text
Use the attached image as the character reference. Draw the EXACT SAME female character: same hood, face and braid, same proportions, same costume, same colours, same brushwork and line quality, same size on the canvas. Still strict side view facing RIGHT, still empty hands (no weapon).

Change ONLY the pose to: <POSE>

Same square 1024x1024 canvas, same character scale, centred, genuinely transparent background (real alpha PNG), no ground, no shadow, no text, one character only.
```

| 檔名 | `<POSE>` |
|---|---|
| Run | `mid-stride run: torso leaning forward, front knee raised, back leg pushing off, arms swinging, cloak, scarf and braid trailing behind.` |
| Takeoff | 見下方「步驟 4：跳躍分解」 |
| Jump | `jumping upward: knees tucked up, body compact, arms slightly raised, cloak and braid hanging and flowing downward.` |
| Apex | 見下方「步驟 4：跳躍分解」 |
| Fall | 見下方「步驟 4：跳躍分解」 |
| Land | 見下方「步驟 4：跳躍分解」 |
| Dash | `fast forward dash: body low and almost horizontal, leaning hard forward, back leg extended behind, cloak, scarf and braid stretched straight back.` |
| Parry | （舊版空手，不用了）彈刀動畫由 B 做，參考下方「步驟 7」 |

## 步驟 3：跑步第 2 張（收腳姿勢）

> 直接要求「左右腳對調」AI 常畫不出來（側面兩腳很像），改要「兩腳交會的收腳姿勢」，跟第 1 張的大跨步輪流播放就有跑步感。

上傳 **`Wanderer_Run.png`（跑步圖）**，貼這段：

```text
Use the attached running image as the reference. Draw the EXACT SAME female character, same forward lean, same size on the canvas, but in the PASSING POSE of a run cycle (the in-between frame, NOT a wide stride): her supporting leg is planted straight down directly under her hips, and her other knee is lifted high and swinging forward past it, foot tucked up under her body. Legs are close together, not spread apart. Arms are mid-swing close to the torso. Cloak, scarf and braid still trail behind her.

Same hood, face, braid, costume, colours and brushwork. Strict side view facing RIGHT, empty hands (no weapon). Same square 1024x1024 canvas, genuinely transparent background (real alpha PNG), no ground, no shadow, no text, one character only.
```

## 步驟 4：跳躍分解（Fall → Land → Takeoff → Apex）

> 跳躍分成 5 段：蹬地 Takeoff → 上升 Jump → 最高點 Apex → 下落 Fall → 落地 Land（參考空洞騎士、死亡細胞，按下立刻離地，不先蹲）。
> 每加一張就馬上有效果（缺的會借別張），所以照建議順序一張一張來就好。

- 在**同一個 ChatGPT 對話**裡依序生，每張都上傳 **`Wanderer_Jump.png`（跳躍圖）** 當參考，動作才會連得起來。
- **頭的大小要一樣**：所有圖共用同一個比例，頭變大或變小，遊戲裡角色就會忽大忽小。
- **斗篷、辮子不能高過兜帽頂**：空中的圖（Jump、Apex、Fall）是用「頭頂」對齊的，有東西比頭高就會對錯位置。

每張貼這段，再把 `<POSE>` 換成下表的英文句子：

```text
Use the attached jumping image as the character reference. Draw the EXACT SAME female character: same hood, face and braid, same proportions, same costume, same colours, same brushwork and line quality, and the SAME HEAD SIZE on the canvas. Still strict side view facing RIGHT, still empty hands (no weapon). Nothing may rise above the top of her hood.

Change ONLY the pose to: <POSE>

Same square 1024x1024 canvas, same character scale, centred, genuinely transparent background (real alpha PNG), no ground, no shadow, no dust, no motion lines, no text, one character only.
```

| 順序 | 檔名 | `<POSE>` |
|---|---|---|
| 1 | Fall | `falling downward: legs extended below and slightly apart, ready to land, arms raised a little for balance, cloak and braid flowing up behind her back but staying below the top of her hood.` |
| 2 | Land | `landing crouch: just touched the ground, knees deeply bent absorbing the impact, torso low and leaning slightly forward, one hand reaching down near the knee for balance, cloak and braid settling down around her.` |
| 3 | Takeoff | `jump take-off, the instant her feet leave the ground: whole body stretched upward in one straight line, pushing off with the toes of the back foot, front knee starting to lift, both arms swinging upward, cloak and braid dragged down behind her.` |
| 4 | Apex | `weightless top of the jump: body upright and relaxed, knees lightly bent, legs starting to drop down, arms slightly out to the sides, cloak, scarf and braid floating loosely around her waist, nothing rises above the top of her hood.` |

## 步驟 5：上升圖重生（2026-11-11）

> 第 1 版 Jump 是兩個膝蓋縮到胸口的「抱膝跳」，跟站立、下落的外形差太多，遊戲裡換圖很明顯。
> 改成「普通跳躍、腳微彎」，外形接近下落圖，上升 ↔ 下落換圖比較不突兀。

上傳 **`下載/參考圖_Wanderer_Fall.png`（下落圖）**，貼這段：

```text
Use the attached falling image as the character reference. Draw the EXACT SAME female character: same hood, face and braid, same proportions, same costume, same colours, same brushwork and line quality, and the SAME HEAD SIZE on the canvas. Still strict side view facing RIGHT, still empty hands (no weapon). Nothing may rise above the top of her hood.

Change ONLY the pose to: rising in a simple, natural jump (NOT a tuck jump, knees NOT pulled up to the chest). Body upright, leaning very slightly forward. Both legs hang below her body with the knees only slightly bent: the front knee a little higher and slightly forward, the back leg trailing a little behind with the toes pointing down. Arms relaxed, slightly raised. The cloak, scarf and braid are pulled downward and a little behind her by the upward motion.

Same square 1024x1024 canvas, same character scale, centred, genuinely transparent background (real alpha PNG), no ground, no shadow, no dust, no motion lines, no text, one character only.
```

## 衝刺（Dash）紀錄

- **2026-11-17 第一次就成功**（原檔 `疾行中的荒原斗士.png`）：用步驟 2 的範本＋上表 Dash 的 `<POSE>`，另外加了 `SAME HEAD SIZE`、`no dust, no motion lines, no speed effects`
- 透明、亮度 81.5（介於 Idle 79 和 Run 85，不用調）、臉的大小跟站立一樣（不用放大）
- 往後飛的辮子跟兜帽一樣高 → `HeadCenterXOverride` 1060；手 (440, 625)
- 程式的衝刺前傾改 0（圖本身已壓低，再傾斜後腳會浮起來）

## 步驟 6：拉弓（2026-11-11，弓改由 A 做）

> 弓不漂浮，只在射箭時出現：角色換成這張拉弓圖，弓直接畫在圖裡。
> **圖裡不要有箭**：遊戲會另外畫一支搭在弦上的箭，放開時那支箭飛出去；圖裡有箭的話，射出去後手上還會有一支。

上傳兩張：**`下載/參考圖_Wanderer_Idle.png`（角色）**、**`下載/參考圖_Bow.png`（B 畫的弓）**，貼這段：

```text
Use the attached images as references. Image 1 is the character: draw the EXACT SAME female character (same hood, face and braid, same proportions, same costume, same colours, same brushwork and line quality, and the SAME HEAD SIZE on the canvas). Image 2 is her bow: draw THIS bow design (same shape, same wood, same dark leather grip wrap, same string), painted in the same gouache style as the character. Strict side view facing RIGHT.

Change ONLY the pose to: archery stance at full draw, aiming horizontally straight ahead to the right. Feet planted apart and braced, knees slightly bent, torso upright. The arm nearer the front is fully extended forward at shoulder height, holding the bow upright by its leather grip. The other hand is pulled back to just beside her cheek, fingers pinching the bowstring, elbow raised level behind her, so the string is pulled back into a sharp V shape. There is NO ARROW: the bow is drawn but empty, because the arrow is added separately in the game. Cloak, scarf and braid hang naturally.

Same square 1024x1024 canvas, same character scale, centred, genuinely transparent background (real alpha PNG), no ground, no shadow, no motion lines, no text, one character only. No arrow anywhere, no quiver.
```

- 生出來如果還是有箭 → 說：`Remove the arrow. The bow is drawn with an empty string, no arrow at all.`
- 弓的上端比兜帽高沒關係，Claude 會在整理工具手動指定頭的位置（`HeadCenterXOverride`）
- 匯入時 Claude 要量：**拉弦那隻手捏住弦的位置**（`ShootNockPixels`，箭搭在這裡）
- **2026-11-17 第一次就成功**（原檔 `全副武裝的荒野弓手.png`）：沒有箭、透明、亮度 85.8（跟 Run 一樣，不用調）。但角色被畫小了（約站立圖的 86%，ChatGPT 為了塞進整把弓）→ 整理工具 `PoseScale` 放大 1.16 倍；弓尖比兜帽高 → `HeadCenterXOverride` 540；搭箭位置 (573, 340)

## 步驟 7：彈刀（2026-11-17，**給 B 參考**）

> **彈刀動畫由 B 做（11-17 確定）**。這段是 A 中途一度要自己做時寫好的提示詞，沒有實際生圖；B 要用就拿去用，不用照這個做法。
> 當時想的做法：武器平常漂浮在身後（B 做），彈刀的瞬間角色換成這張圖、刀畫在圖裡，遊戲同時把背後漂浮的武器藏起來。
> 打刀、大劍各一張（弓不能彈刀，不用）。跟攻擊第幾段無關，只看手上拿哪一把。
> **兩張在同一個 ChatGPT 對話裡生**，第二張再上傳第一張當參考，姿勢、大小比較一致。

### 打刀 → `Wanderer_Parry.png`

上傳兩張：**`下載/參考圖_Wanderer_Idle.png`（角色）**、**`下載/參考圖_Uchigatana.png`（B 畫的打刀）**，貼這段：

```text
Use the attached images as references. Image 1 is the character: draw the EXACT SAME female character (same hood, face and braid, same proportions, same costume, same colours, same brushwork and line quality, and the SAME HEAD SIZE on the canvas). Image 2 is her katana: draw THIS sword design (same gently curved single-edged blade, same small round guard, same dark diamond-pattern grip wrap, same brass collar and pommel cap), painted in the same gouache style as the character. Ignore the black background and the glow of image 2. Strict side view facing RIGHT.

Change ONLY the pose to: a quick defensive parry, catching an incoming blow from the right. Feet planted wide and braced, knees bent, weight low, torso leaning slightly forward. She holds the katana with BOTH hands on the grip at chest height in front of her body, the blade angled diagonally up and forward (tip pointing up and to the right, about 45 degrees), the cutting edge facing forward to meet the blow. Elbows bent and tucked in. Cloak, scarf and braid swing back behind her from the sudden motion.

Same square 1024x1024 canvas, same character scale as image 1, centred, the whole sword fits inside the canvas. Genuinely transparent background (real alpha PNG), no ground, no shadow, no sparks, no motion lines, no glow, no text, one character only, no scabbard, no second weapon.
```

### 大劍 → `Wanderer_ParryGreatsword.png`

**在同一個對話**上傳兩張：**剛生好的打刀彈刀圖**、**`下載/參考圖_Greatsword.png`（B 畫的大劍）**，貼這段：

```text
Use the attached images as references. Image 1 is the same character in her katana parry: keep the EXACT SAME character, the SAME HEAD SIZE and the same character scale on the canvas. Image 2 is her greatsword: draw THIS sword design (same broad straight double-edged blade with a central ridge, same angular bronze crossguard, same dark wrapped grip and faceted pommel), painted in the same gouache style. Ignore the black background and the glow of image 2. Strict side view facing RIGHT.

Change the pose to: a heavy defensive block with the greatsword, catching an incoming blow from the right. Feet planted wide and braced, knees bent, weight low and leaning into the block. She grips the greatsword with BOTH hands near her chest, the blade held upright in front of her body like a shield, tip pointing up and tilted slightly forward, the broad flat of the blade facing the viewer. Her front shoulder is pressed behind the blade to brace it. Cloak, scarf and braid swing back behind her from the impact.

Same square 1024x1024 canvas, same character scale, centred, the whole sword fits inside the canvas. Genuinely transparent background (real alpha PNG), no ground, no shadow, no sparks, no motion lines, no glow, no text, one character only, no scabbard, no second weapon.
```

- 刀尖比兜帽高沒關係，Claude 會在整理工具指定頭的位置（`HeadCenterXOverride`）
- 角色被畫小（為了塞進整把刀）也沒關係，Claude 會量臉的大小、用 `PoseScale` 放大
- 生出來有火花、發光 → 說：`Remove the sparks and glow. Only the character and the sword.`
- 生出來刀變成別的樣子 → 說：`Draw the sword exactly like image 2.`

## 步驟 8：打刀彈刀圖重生，斗篷改成自然下垂（2026-11-24，使用者同意 A 代改 B 的圖）

> **為什麼要重生**：B 的 4 張彈刀圖（`Weapons/Resources/UchigatanaParry/`）裡，Ready、Slash、Sheathe 的斗篷整片往後橫飛（最寬約站立時的 2～3 倍），Finish 又垂下來。
> 遊戲裡 0.045 秒 → 0.06 秒 → 0.18 秒就換一張，斗篷變成「一按就炸開、0.3 秒後瞬間掉回去」，中間沒有過渡；斗篷畫法（鋸齒邊、偏黃褐）也跟站立圖不同。
> 斗篷是畫在圖裡的，程式沒辦法只動斗篷 → 換成斗篷跟站立圖一樣自然下垂的版本。姿勢、刀、刀光照 B 的設計。

- **4 張在同一個 ChatGPT 對話裡依序生**（Ready → Slash → Sheathe → Finish），斗篷、臉才會一致。
- 每張都上傳兩張：**`下載/參考圖_Wanderer_Idle.png`（角色）**＋**下表那張 B 的姿勢參考圖**（Claude 已從 B 的圖複製到「下載」，透明處的光暈、雜點清掉了）。
- 依順序下載就好，不用改檔名：Claude 用下載時間分辨哪張是哪張。
- 匯入時 Claude 要做：檢查透明、亮度、頭的大小 → 蓋掉 B 的 4 張圖（同檔名，保留 `.meta`）→ 重算 `UchigatanaParryFrameImporter.cs` 的 pivot／PPU → 疊圖模擬 → 看 `UchigatanaParryVisual.PoseWidthScale`（寬度 82%）還需不需要。

每張貼這段，再把 `<POSE>` 換成下表的英文句子；**從第 2 張開始**，最後再加一句 `Keep the character and the cloak exactly the same as the previous image you drew.`

```text
Use the two attached images as references.
The STANDING image (empty hands) is the character: draw the EXACT SAME female character (same hood, face and braid, same proportions, same costume, same colours, same brushwork and line quality, and the SAME HEAD SIZE on the canvas).
The image WITH THE KATANA is ONLY a pose reference: copy its body pose, its katana, its scabbard and its white slash trail (if it has one). Do NOT copy its cloak, its braid or its art style.

Pose: <POSE>

THE CLOAK IS THE MOST IMPORTANT PART. It is the same long weathered cloak as in the standing image, and it hangs DOWN with gravity, draped close around her body, just like in the standing image. The quick motion only makes the lower hem swing a little behind her legs. The cloak must NOT billow, must NOT flare out wide behind her, and must NOT fly horizontally. Her braid also hangs down her back.

Strict side view facing RIGHT. Landscape 1536x1024 canvas, the whole character and the whole katana fit inside with a margin. Genuinely transparent background (real alpha PNG), no ground, no shadow, no sparks, no glow, no motion lines except the white slash trail, no text, one character only.
```

| 順序 | 換掉 | 姿勢參考圖 | `<POSE>` |
|---|---|---|---|
| 1 | `Ready.png` | `參考圖_彈刀1_Ready.png` | `iai ready stance, the instant before drawing the sword: wide low stance, front knee bent, back leg stretched out behind, torso upright and leaning slightly forward. Her front hand grips the hilt of the katana at her hip, the blade still inside the scabbard, the scabbard pointing backward behind her hip.` |
| 2 | `Slash.png` | `參考圖_彈刀2_Slash.png` | `the drawing cut: a very deep forward lunge, front knee deeply bent, back leg stretched far behind, torso leaning forward. Her front arm is fully extended straight ahead at shoulder height, holding the drawn katana pointing forward, with a thin white crescent slash trail along the blade. Her other hand rests on her hip, holding the empty scabbard at her waist.` |
| 3 | `Sheathe.png` | `參考圖_彈刀3_Sheathe.png` | `right after the cut: still in a low, wide crouch with both knees bent, torso leaning forward. She holds the drawn katana in her front hand at waist height, the blade pointing forward and slightly up, about to slide it back into the scabbard at her hip; a short white trail at the tip of the blade.` |
| 4 | `Finish.png` | `參考圖_彈刀4_Finish.png` | `the sword is back in its scabbard: standing upright and calm, feet slightly apart with the front foot forward. Her front hand rests on the hilt of the sheathed katana in front of her chest, the scabbard angled down behind her hip. The cloak hangs straight down.` |

- 斗篷還是往後飄 → 說：`The cloak is still flying. Make it hang straight down with gravity like in the standing image, only the hem slightly behind her legs.`
- 刀或刀鞘不見、變樣 → 說：`Draw the katana and the scabbard exactly like in the pose image.`
- 有光暈、火花 → 說：`Remove the glow and sparks. Only the character, the katana and the white slash trail.`

**2026-11-24 第一次就成功，已換進遊戲**（原檔：`霧影遊俠拔刀前勢.png` → Ready、`深沉前刺的斗篷劍士.png` → Slash、`低姿態拔刀女劍士.png` → Sheathe、`披風持刀的旅者側影.png` → Finish）
- 4 張斗篷都自然下垂。透明（預覽看到的黑底＋光暈是透明處殘留的顏色，Unity 不顯示）
- 臉（眼睛到下巴）：Ready 70、Slash 約 61、Sheathe 約 73、Finish 70 像素（站立圖 70）。Slash 為了塞進刀光被畫小約 1 成
- **大小改成依臉換算**：PPU Ready 695／Slash 630／Sheathe 730／Finish 695 → 4 張臉一樣大（約站立圖的 1.19 倍，跟 B 舊圖的 1.1～1.2 倍差不多），Finish 身高約站立圖的 96%。B 舊圖是每張都縮放成跟站立圖一樣高（1.5 單位），連弓步、蹲下也一樣，所以蹲下時角色會被放大
- 對齊點照 B 的規則（腰部中心、鞋底）：x = 912／762／866／805，鞋底 y = 1008／903／947／1016（從上往下的像素）
- 亮度原本 87～92 → 調到站立＋跑步兩張的平均 RGB (97, 82.7, 67)，4 張都約 85（`Tools~/color_gain.ps1`）
- 寬度不用再壓扁：`UchigatanaParryVisual.PoseWidthScale` 0.82 → 1
- **同一天第二輪（使用者試完說「刀光再做亮一點、中間不要定格」）**：
  - 刀光原本是不透明的米灰色細線，遊戲裡只剩 2～4 像素粗，看不出是光 → Slash、Sheathe 的刀光改成冷白色、加粗，外面加兩層冷白藍柔光
  - 停留時間（`UchigatanaParryVisual`）：Sheathe 0.18 → 0.08 秒；揮空硬直中一律維持收刀姿勢
- **最後使用者決定回到 B 原本的圖和程式**（git 還原），以上做法和工具留著，之後想再換新圖時照做
- **同一天第三輪（使用者說「刀光離人遠一點」）**：刀光（和刀身的反光、光暈）貼著手和身體 →
  - 刀光從圖上拿掉（刀身保留，刀身不再發光），重做成白光＋柔光，**沿著刀的方向往刀尖外推 0.2 單位**（Slash 刀往上翹 10 度、Sheathe 12 度），畫在角色和刀的後面。Slash 的刀尖原本畫成融進刀光裡，程式另外把刀尖收成尖的
  - 全部用 `Tools~/slash_glow.ps1 -Frame Slash|Sheathe -InPath 加光前的圖 -OutPath 輸出 -Distance 0.2` 做（`-Distance` 是往外推幾單位，想再遠／近就改這個數字重跑）。**加光前的圖存在「下載」：`彈刀_Slash_加光前.png`、`彈刀_Sheathe_加光前.png`**（已經調過亮度）
  - 推出去的光會超出原本的畫布 → 這兩張畫布往右加寬 256 像素成 **1792×1024**，`UchigatanaParryFrameImporter.cs` 的對齊點 x 改成 762／866 **÷ 1792**（PPU 不變）
  - **重生 Slash 或 Sheathe 之後要重跑 `slash_glow.ps1`**（刀光、刀身的位置和刀的角度要重新量）

## 常見問題

- **背景不是透明的**（白底，或灰白格子直接畫在圖上）→ 回 ChatGPT 說：`Make the background genuinely transparent (real alpha channel). Do not paint a checkerboard.`
  - 純白底的話也可以直接交給 Claude 去背（保留原本的姿勢，ChatGPT 重生常會變樣）。Takeoff 就是這樣處理的。
- **角色長得跟基準圖不一樣** → 重新生成，或說：`Keep the character identical to the reference; only the pose may change.`
- **拿著武器** → 說：`Remove the weapon. Empty hands.`
