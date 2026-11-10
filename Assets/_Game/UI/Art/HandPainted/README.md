# D 手繪風格環境素材

2026-11-10，以 OpenAI **內建 imagegen** 生成；仍是 AI 素材，經統一美術方向、比例修正、Unity 匯入與畫面驗收。舊版 ArenaBackdrop.png 已由這組素材取代，並在確認無引用後從專案移除。

## 交付檔案

| 檔案 | 用途 | 匯入 |
|---|---|---|
| [TitleArena.png](TitleArena.png) | 標題左側留字，右側拱門構圖 | 不透明；最大 2048 |
| [BattleArcade.png](BattleArcade.png) | 正面橫向戰鬥遠景 | 不透明；最大 2048 |
| [ArmoryCorridor.png](ArmoryCorridor.png) | 選武器走廊的獨立遠景 | 不透明；最大 2048 |
| [StonePlatform.png](StonePlatform.png) | 水平重複的石造平台立面 | Full Rect、Tiled；最大 2048 |
| [WeaponPedestal.png](WeaponPedestal.png) | 三個選武器掛點下的可重用展示台 | 真透明 Alpha；最大 1024 |

## 美術與使用約定

- 乾筆／水粉筆觸，石灰岩與灰橄欖布料，局部磨耗；減少發光、光暈、粒子和無意義紋章。
- 建築用清楚的拱券、砌石分層與一致光向，細節集中於石沿、布邊與受磨損處。
- 遠景與地面各自成層；角色活動帶保持較低對比。平台頂面與原 Ground 碰撞高度相同。
- 展示台依原圖 Alpha 範圍計算高度，保留少量石沿外挑，不變更原碰撞框或 WeaponSlot 掛點。
- 所有輸入 PNG 原尺寸保留，Unity 負責匯入尺寸與壓縮，沒有把原檔重存壓縮。
- `BossGame → D Integration → Apply Visual Theme` 可套用到 D 的 Main／Test_D；背景、地面與道具是獨立節點。
- 這組不包含玩家、Boss 或武器動畫；相關造型與動畫需沿用 A／B／C 的交付規格。

## 完整提示詞

### 標題插畫 — TitleArena.png

```text
Use case: style-transfer
Asset type: final 2D game title-screen illustration, 16:9 widescreen, high resolution.
Input image: existing arena title background, used as composition and architecture reference. Repaint the scene in a more authored, restrained, hand-painted art direction.
Keep: left 42% dark quiet negative space for live menu text, monumental stone arch on right, arena foreground, muted charcoal / mineral green / warm limestone palette. No characters.
Change: replace the glossy cinematic fantasy concept-art finish with meticulous traditional gouache and dry-brush illustration on fine paper. Crisp, deliberately designed architectural silhouettes, clear masonry courses, believable arch voussoirs, disciplined perspective, selective edge detail. Large quiet paint shapes and a few controlled fine marks. Stone should feel heavy and matte, not wet or metallic. Remove the circular gold ornament, banner emblems and oversized glowing moon. Use softly overcast evening light beyond the arch and one restrained practical warm light. Fewer objects; irregular weathering only where gravity and wear explain it. Dusty olive-grey and bone stone, very subdued blue shadows, small oxidized bronze accents. Subtle brushwork, not a heavy texture filter.
Composition remains a finished dramatic title illustration, but with sophisticated value design and no decorative clutter. Tall arches structurally coherent, no melted forms, no ambiguous rubble, no random tiny details. Readable silhouette at thumbnail size.
No words, lettering, logo, interface, borders, watermarks, people, weapons. No bloom, lens flare, glowing cracks, floating particles, teal-orange grading, stock fantasy key-art gloss or excessive filigree.
```

### 戰鬥遠景 — BattleArcade.png

```text
Use case: stylized-concept
Asset type: finished background plate for an actual 2D SIDE-SCROLLING boss-fight arena, wide 16:9, at least 1920x1080.
Input image role: STYLE, palette and masonry reference only. Create a DIFFERENT composition built for side-on gameplay, not another title screen.
Scene: the inner perimeter of the same weathered limestone arena, seen straight-on at a modest distance. A disciplined row of four enormous structurally believable arches and thick piers, ruined upper parapet, distant hazy cliffs glimpsed through openings, one restrained old cloth hanging from a side pier. Horizontal base of the architecture at 70% of image height from the top. Beneath it a simple dark stone foundation filling the lower 30%, to be covered by a separate gameplay platform. No perspective path leading into the image, no central stairs, no raised foreground platform, no foreground props.
Gameplay composition: orthographic front elevation, level horizontal architecture, equal scale across width. Central 70% is a quiet low-contrast middle-value backdrop behind fighters. Large legible silhouettes, soft distant openings. No dominant bright light behind either combatant, no vignette making the left half empty. Keep top 15% low contrast for HUD. Edges continue naturally beyond crop. No UI or text.
Art direction: finely controlled traditional gouache and dry-brush matte painting, same muted warm limestone, dusty olive grey, mineral green shadows and worn bronze accents as reference. Hand-designed masonry courses, believable weight and wear, clean arch geometry. Selective fine chisel marks, large quiet passages. Rich but restrained tonal range. Soft late-afternoon overcast illumination, very small warm practical accents if needed. Painterly but precise, never muddy or airbrushed.
Avoid: humans, monsters, weapons, emblem, lettering, fake symbols, glowing cracks, giant moon, bloom, lens flare, spark particles, neon teal-orange, ornamental excess, photorealistic rendering, perspective distortion, procedural-noise texture. Final artwork only.
```

### 選武器走廊 — ArmoryCorridor.png

```text
Use case: stylized-concept
Asset type: final 16:9 background plate for a 2D SIDE-SCROLLING weapon-selection corridor.
Input image role: STYLE and construction reference only; make a new indoor scene in the same arena complex.
Scene: the quiet armory antechamber beneath the arena, straight-on orthographic front elevation. Three broad empty recessed stone niches with shallow arches, heavy squared limestone piers, low vaulted upper wall. Empty alcoves to later receive separate weapon display pedestals and weapons. Dark desaturated cloth draped high inside one niche, plain without emblem. A restrained warm wall lantern at each far side and cool indirect daylight through small high openings. Horizontal wall base at exactly 70% of image height; lower 30% dark simple foundation to be covered by a separate ground sprite. No floor in receding perspective, no doors or stairs into depth, no foreground columns, no benches, no displayed weapons, no characters. Empty gameplay band across the entire image.
Art direction: meticulous traditional gouache / dry-brush illustration matching reference. Matte mineral surfaces, dusty warm grey limestone, olive charcoal shadows, bone highlights, small dull bronze fixtures. Precise structural geometry, selective chisel marks and scuffed edges, sparse believable age; large quiet painted shapes instead of detail everywhere. Finely authored, coherent lighting and perspective, soft value contrasts behind gameplay. Keep top 15% quiet for HUD.
Composition: level side-on wall elevation, wide horizontal rhythm, structure continues past both horizontal edges, no hero focal point. Central area readable but subdued, not black.
No text, UI, logos, runes, symbols, inventory items, weapons, people, blooms, sparks, blue neon or glossy fantasy-render effects. No perspective distortion, random greebles, overloaded ornamental trim or muddy noise.
```

### 可橫向重複的地面立面 — StonePlatform.png

```text
Use case: stylized-concept
Asset type: horizontally seamless repeatable stone platform-facing texture for a 2D side-scrolling game. Wide 3:1 rectangle, 1536x512 or larger matching ratio. Full-bleed opaque image, no margins.
Reference image role: material, palette and painted technique only. Isolate the grounded limestone construction into a useful modular surface.
Composition: front elevation of a heavy stone platform. The absolute top edge is a perfectly horizontal thin cap of worn limestone slabs (about 12% of total height), with a narrow restrained warm edge highlight. Below are three courses of substantial squared masonry blocks, muted grey-olive, varied widths with believable staggered mortar joints, selective fine chisel marks and small chips. No projecting rubble. The bottom third transitions gently into very dark charcoal masonry, so it can meet a flat dark foundation. No view of the top surface, no perspective or horizon, no background or scene.
Tile constraint: the LEFT and RIGHT image boundaries must join seamlessly in horizontal repeats: same horizontal bed-joint heights and values at both edges, no visible end caps, no border, no directional lighting gradient across width. Use mostly quiet stone surfaces and irregular understated wear; avoid a conspicuous central motif that repeats. Not a large wall vignette. Top remains straight and continuous.
Style: refined hand-painted gouache and dry brush matching reference, matte mineral texture, deliberate large forms with sparse precise weathering. Subtle warm upper stone and cool charcoal lower stone. Calm contrast. No embossed ornaments, metallic gold trim, symbols, cracks filled with light, shiny surfaces, procedural grit, photorealism, text, watermark, characters or UI. Pure usable game texture.
```

### 透明背景展示台 — WeaponPedestal.png

```text
Use case: stylized-concept
Asset type: ONE reusable transparent-background 2D game prop sprite: a low weapon display pedestal, front elevation, landscape canvas approximately 2.3:1.
Input image role: style and stone material reference only, NOT a background to reproduce.
Subject: one low, broad, heavy limestone pedestal for displaying a weapon later. Simple rectangular stepped plinth, chamfered upper slab, two squared support blocks, restrained inset face panel with absolutely no symbol. A short piece of worn dark olive linen lies across only the middle third of the top and hangs partway over the front, visibly hemmed with two or three believable folds. Sparse small edge chips and fine chisel marks. Stable horizontal top and flat horizontal base. No weapon or item on it.
View: strict side-scrolling front elevation, level camera, very slight visible top bevel only, no isometric angle, no ground plane. Overall silhouette width about 2.3 times height. Object tightly fills the canvas with only 4% transparent margin on each side; all edges completely visible. Genuine transparent alpha background, not a checkerboard painted into the image. No cast shadow outside the object.
Rendering: refined hand-painted gouache, matte dusty warm-grey limestone and desaturated olive cloth, subtle dry brush marks, structurally clear geometry and deliberate restrained fine detail. Soft illumination from upper left, moderate contrast, same construction language as reference. Crisp anti-aliased silhouette that reads at small game scale. Opaque materials inside the silhouette.
Avoid: glowing trim, gold ornaments, runes, insignia, lettering, labels, UI, frame, white or colored background, surrounding scenery, weapons, characters, metallic shine, excessive filigree, noisy microtexture, photorealistic render. One object, not a sheet of variants.
```

### 最終展示台 — WeaponPedestal.png（比例修正版）

```text
Use case: precise-object-edit
Edit the supplied transparent pedestal sprite. Keep its hand-painted gouache finish, limestone construction, plain recessed front panel, olive fabric, edge quality, lighting direction and genuine transparent background.
Correct just the PROP proportions and framing: the visible stone object itself must be approximately 2.3 times as wide as it is tall (the current visible object is too wide and low). Narrow the central body and increase its height slightly while keeping the side supports and cloth anatomically credible. The cloth covers the central third only. The object must have one horizontal level top and one horizontal level base, strict front elevation, no receding ground plane. Crop the output framing tightly around the visible object, leaving about 3 percent transparent margin on all sides. Do not add a large empty transparent band above or below.
No new symbols, ornaments, weapons, text, scenery, cast shadows or decorations. Retain the refined matte stone and restrained fine chisel work. One sprite, all edges visible.
```

## 驗收

- Unity 6000.6.6f1：Main／Test_D 場景引用與測試隔離驗證通過，Windows 正式版與測試版建置成功，63 項整合斷言通過。
- 實際檢視標題、走廊與戰鬥畫面；展示台無黑底、邊緣完整，地面重複處未見明顯斷層。
- 走廊選單移到角色活動區上方，三個展示台完整可見；正式 Main 的未接妥入口仍保持停用。
