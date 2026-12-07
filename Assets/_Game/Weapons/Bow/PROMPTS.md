# 弓的大招「幻想崩壞箭」— Codex 生圖提示詞與做法

## 2026-12-07 照參考影片重做

**為什麼重做**：使用者給了參考影片（YouTube `mJEHsbFDrT0`），說「截圖這段影片再重做一次弓的大招，想要畫圖就用 Codex」。

**截圖**：
- 下載的片段約 55 秒，每 0.5 秒拆一張、12 張拼一頁、左上角標時間
- 存在使用者的「下載\弓大招參考_mJEHsbFDrT0\」（`sheet_01.png`～`sheet_10.png`）

**只借演出的順序和鏡頭**。人物、劍、法陣、特效都是我們自己的；給 Codex 的提示詞也不寫任何作品、角色、招式的名字。

| 影片 | 遊戲裡（`BowUltimate.cs` 的流程） |
|---|---|
| 背景暗下來、鏡頭推近 | 按下大招：暗場＋鏡頭推近（`BowUltimateStage.cs`） |
| 手掌聚光，四周有法陣和火花 | 1. 聚光：背後轉動的紅色法陣、紅色光點往手上聚、手前長出光球 |
| 光從天上落下來，劍從柄開始成形 | 2. 成劍：一道紅光從天上落到手上，螺旋劍從柄頭開始一路長出來 |
| 搭上弦，劍拉長化成箭 | 3. 拉弓化箭：劍拉長變細，劍身閃過一道白光 |
| 十字星芒、紅色電光 | 4. 拉滿：劍尖十字星芒、紅色電光、劍尖前面出現側面的法陣 |
| 紅色爆光、颳風、後座 | 5. 放箭：弦上爆光、兩個法陣爆開、速度線、腳下颳風、往後退 |
| 藍色的光帶著漩渦飛過去 | 飛行：拖尾、雙螺旋、細長的白線、一路留下漩渦環（`UltimateArrow.cs`） |
| 中招的人抬頭，光從天上照下來 | 插進 Boss：命中的光爆開，0.3 秒內天上一道光照下來 |
| 光柱、整片變白、藍色光球、紅 → 粉紅 → 紫色的火球 | 爆炸：光柱、閃白、Codex 畫的火球 6 格（`BowUltimateFx.Explosion`），暗場亮回來 |

## 成品

| 檔案（`Resources/BowUltimate/`） | 大小 | 誰畫的 | 用在哪 |
|---|---|---|---|
| `BowUlt_Sigil.png` | 512×512 | Codex | 背後的法陣、劍尖前面的法陣（側面，壓扁成橢圓） |
| `BowUlt_Burst_0.png`～`BowUlt_Burst_5.png` | 各 512×512 | Codex | 爆炸的火球 6 格；第 2 格（`_1`）也用在插進 Boss 那一下 |
| `BowUlt_Star.png` | 256×256 | 程式 | 十字星芒 |
| `BowUlt_Beam.png` | 256×64 | 程式 | 天上落下的光、光柱、速度線、劍身的白光 |
| `BowUlt_Shade.png` | 128×128 | 程式 | 暗場（中間淡、四周暗，遊戲裡染成黑色） |
| `BowUltimateAdditive.shader` | | Claude | 「發光」的畫法：顏色往上加，黑色 = 看不見 |

- `.meta`：PPU = 圖寬，所以每張圖寬 1 單位；Sprite、pivot 正中間、不壓縮、沒 mipmap（照 `BowUlt_Glow.png.meta` 寫）
- Codex 的原圖在 `Reference~/`（Unity 不會讀）：`BowUlt_Sigil_Codex.png`（1254×1254）、`BowUlt_Burst_Codex.png`（1536×1024，3×2 格）
- **Codex 畫的圖是黑底的，只能用發光畫法**。讀不到 shader 時，法陣和火球不畫（不然會是黑色方塊），火球改用 12-03 的柔光

## 怎麼生（Codex）

1. 提示詞存成檔案：`C:\Users\NICK\Desktop\project\codex-art\_prompt_bowult_sigil.txt`、`_prompt_bowult_burst.txt`（內容在下面）
2. Claude 在 PowerShell 跑（這次沒有參考圖，所以沒有 `-i`）：
   `& "$env:LOCALAPPDATA\Programs\OpenAI\Codex\bin\codex.exe" exec --skip-git-repo-check -C <codex-art> -o <回覆存檔> (Get-Content -Raw -Encoding UTF8 <提示詞檔>)`
3. 圖存在 `C:\Users\NICK\.codex\generated_images\<編號>\`，Claude 複製到 `Reference~/` 並改名，再跑整理工具（下一節）
4. **額度**：加了「只畫一次」，兩張各畫一次，共用掉使用者帳號 2 張

## 整理工具：`Tools~/build_ultimate_fx.ps1`

不用開 Unity，直接執行：
`& 'C:\Users\NICK\Desktop\project\bossgame\Assets\_Game\Weapons\Bow\Tools~\build_ultimate_fx.ps1'`

- `-Only procedural`：只重做程式畫的三張（星芒、光束、暗場）
- `-Only painted`：只重新整理 Codex 的圖
- 只蓋掉 PNG，`.meta` 不動（GUID 不變）。跑完點一下 Unity 讓它重新讀

整理 Codex 的圖時做了這些事：

| 步驟 | 法陣 | 爆炸（每一格） |
|---|---|---|
| 切開 | 整張 | 3 欄 × 2 列，每格 512 |
| 去掉接近黑色的雜訊（每個顏色減掉 3%，再拉回 0～255） | ✓ | ✓ |
| 中心 | 用圖的正中間。Codex 畫的法陣亮度重心偏了 13 像素，用重心的話轉起來會晃 | 把亮的部分移到正中間 |
| 四周慢慢淡成黑色（半徑的比例） | 96.5%～100% | 86%～99% |
| 縮成 | 512×512 | 512×512 |

暗場中間的不透明度 0.7 要跟 `BowUltimateFx.ShadeCenter` 一樣，改了要一起改。

## 不滿意時

1. 改下面的提示詞，請 Claude 用 Codex 重畫（每張算使用者帳號 1 張額度）
2. 同名蓋掉 `Reference~/BowUlt_Sigil_Codex.png` 或 `BowUlt_Burst_Codex.png`
3. 跑 `build_ultimate_fx.ps1 -Only painted`
4. 點 Unity 讓它重新讀

**規格**：純黑底（遊戲用相加畫，不是黑色的地方都會顯示）；法陣要正面、置中、不能有透視；爆炸 3×2 格、每格 512、離格邊 40 像素以上、不能跨到隔壁格。

## 提示詞

法陣（`BowUlt_Sigil`）：

```
$imagegen Paint ONE glowing magic circle (an arcane summoning sigil) used as a visual effect in my 2D side-scrolling game: it appears in front of the heroine's bow hand while she charges her ultimate move.
Design (original, not taken from any existing game or anime): a perfectly round, flat sigil seen straight-on from the front (not tilted, not in perspective). From the outside in: a thin double outer ring; a band of small invented angular runes (made-up glyphs, not any real alphabet or letters) running around the circle between two rings; a ring of eight small arrowhead marks pointing outward like a compass rose; an eight-pointed star drawn with thin interlaced lines; a small inner ring with three tiny feather shapes curving around the centre like a spiral; a bright dot at the very centre.
Colours: glowing crimson-to-scarlet light lines (deep red #b0122a at the faintest parts, scarlet #ff3b2f, hot orange-white #ffd2b0 at the brightest points), with a soft red glow around the lines. The lines are thin, crisp and luminous, like light, not like ink. Slight hand-painted irregularity so it fits a painterly game, but clean and symmetric overall.
Background: pure solid black (#000000) everywhere outside the lines, completely flat, no gradient, no vignette, no stars, no texture, no smoke. The game blends this image additively, so anything that is not black will show.
Composition: square 1024x1024, the sigil centred and filling about 88% of the width, not touching the edges. No text, no letters, no logo, no signature, no border, no frame, no character, no hand.

Generate the image only once; do not make a second attempt. Do not create or edit any files yourself; just report where the generated image was saved.
```

爆炸 6 格（`BowUlt_Burst`）：

```
$imagegen Paint ONE sprite sheet for a visual effect in my 2D side-scrolling game: the final explosion of the heroine's ultimate arrow, shown in 6 frames as it evolves over about one second.
Layout: landscape 1536x1024, an invisible grid of 3 columns x 2 rows, each cell exactly 512x512. Read order: top row left to right (frames 1-3), then bottom row left to right (frames 4-6). Each frame is centred in its own cell and stays at least 40 px away from the cell edges; nothing crosses into another cell. No grid lines, no numbers, no text.
Frames (all the same explosion, seen from the side at the same distance, growing over time):
1. Ignition: a small, intensely bright white point of light with a cyan-blue glow and a few thin sharp rays; about 25% of the cell wide.
2. A white-hot sphere of light with a cyan-blue corona and short rays; about 50% of the cell wide.
3. A large dome of light: blinding white centre, the outer part turning cyan and electric blue, with a soft blue halo; about 70% of the cell wide.
4. The sphere turns into a seething orange-red fireball (white-yellow core, then orange, then red at the rim), with four or five dark, thin, curved smoke streaks sweeping diagonally across its front; about 80% of the cell wide.
5. The fireball turns rosy pink and crimson with a mottled, glowing, cloudy surface; the dark curved streaks are thinner and drifting; about 85% of the cell wide.
6. Fading: a dim violet and magenta glowing haze sphere breaking apart into soft wisps and a few embers, mostly dark; about 90% of the cell wide.
Style: painterly anime-style effect animation with soft edges and rich glow, consistent lighting between frames. No characters, no ground, no buildings, no landscape, no sky.
Background: pure solid black (#000000) everywhere outside the explosion, completely flat, no gradient, no vignette, no stars, no texture. The game blends this image additively, so anything that is not black will show.

Generate the image only once; do not make a second attempt. Do not create or edit any files yourself; just report where the generated image was saved.
```
