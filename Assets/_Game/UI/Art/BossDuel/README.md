# Boss 決鬥介面素材

2026-11-10，以 OpenAI 內建 imagegen 生成 `DuelSeal.png`，供玩家血條、Boss 長血條與暫停／勝敗畫面共用。圖中沒有字，所有名稱、血量與狀態均由 Unity 即時排版。

原創的黑鐵劍與磨損黃銅月桂，配合既有灰石競技場。未使用其他遊戲的原始素材。PNG 保留生成時的透明 Alpha；Unity 縮至最大 512、關閉 mipmap、採未壓縮匯入，保持小尺寸金屬邊緣清楚。血條、分隔刻痕、角框及漸層由程式繪製。

## 完整生成提示詞

```text
Use case: stylized-concept. Asset type: final transparent game HUD ornament, one isolated emblem for a refined 2D boss-duel game's health bar and victory screen. Primary request: a hand-crafted dark iron and aged bronze arena seal, a narrow battered straight sword pointing DOWN through a split open circular laurel wreath. Front view, flat heraldic silhouette, not a photographed product. Square canvas, emblem centered, fills 82% of canvas; wreath is open at top and bottom and uses only six broad individually readable hammered leaves on each side. Sword simple broad blade with one central groove, tiny crossguard, no handle jewelry, no skull or face, no letters, no text, no rune, no logo. Matte blackened iron core, restrained worn warm-brass edge highlights, ivory-grey blade catching soft light from upper left. Deliberate gouache/dry-brush paint with a few precise etched lines, physical nicks at exposed edges, clean confident silhouette readable when scaled down to 90 pixels. Sophisticated dark fantasy duel UI, austere and weathered, rich craftsmanship without ornamental clutter. Avoid shiny 3D bevel, chrome, neon, magic glow, flames, particles, gems, photorealism, noisy pseudo-detail, excessive symmetry artifacts, floating extra objects, drop shadow background. Entire outer area AND gaps between leaves and sword must be true transparent alpha; retain antialiased opaque edges. Final single asset only, no UI mockup, no background.
```

工具：內建 image_gen，`transparent_background=true`。原始生成檔保留；專案使用此資料夾內的副本。
