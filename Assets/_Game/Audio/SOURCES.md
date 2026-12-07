# 音效來源（D 整理，2026-12-01）

遊戲裡的背景音樂和共用音效都放在 `Resources/Sounds/`，由 `Core/SoundManager.cs` 依檔名自動播放。
想換聲音：用**同檔名**的新檔蓋掉就好（.mp3／.ogg／.wav 都可以）。缺檔不會出錯，只是不播。

授權：Pixabay 的素材依 [Pixabay Content License](https://pixabay.com/service/terms/)，可以免費用在遊戲裡、不用標註作者（但不能把原始音檔單獨拿去賣或散布）。Kenney 的素材是 CC0（公眾領域）。

| 檔名 | 用途 | 原始素材 | 作者 | 來源 | 備註 |
|---|---|---|---|---|---|
| bgm_menu.mp3 | 標題、走廊背景音樂 | The Wanderer – Dark Ambient & Fantasy Background Music | ob-lix | [Pixabay](https://pixabay.com/music/main-title-the-wanderer-dark-ambient-amp-fantasy-background-music-110799/) | 2:48 |
| bgm_battle.ogg | Boss 戰背景音樂（一階段） | Epic Boss Battle [Seamlessly Looping] | Juhani Junkala（SubspaceAudio） | [OpenGameArt](https://opengameart.org/content/boss-battle-music)（**CC0**，不用標作者） | 2:03，無縫循環；音量 -3.5 dB；12-07 換掉原本的 Epic Enemy |
| bgm_battle2.ogg | Boss 二階段背景音樂 | Blackmoor Colossus（Loop 版，有合唱） | Matthew Pablo | [OpenGameArt](https://opengameart.org/content/colossal-boss-battle-theme)（**CC-BY 3.0，要標作者**，見下方） | 1:58，循環版；12-07 換掉原本的 Battle Boss Fight Game Music |
| jingle_victory.mp3 | 勝利 | Brass Fanfare | Universfield | [Pixabay](https://pixabay.com/sound-effects/search/brass%20fanfare/) | 音量 +7 dB |
| jingle_defeat.mp3 | 失敗 | Dramatic synth echo | freesound_community | [Pixabay](https://pixabay.com/sound-effects/search/dramatic%20synth%20echo/) | |
| sfx_parry.mp3 | 彈刀成功 | Sword Clash/Hit | DRAGON-STUDIO | [Pixabay](https://pixabay.com/sound-effects/film-special-effects-sword-clashhit-393837/) | |
| sfx_boss_hit.mp3 | 打中 Boss | Sword Blade Slicing Flesh | Universfield | [Pixabay](https://pixabay.com/sound-effects/search/sword%20blade%20slicing%20flesh/) | 音量 +4 dB |
| sfx_player_hurt.mp3 | 玩家受傷 | Punch 03 | Universfield | [Pixabay](https://pixabay.com/sound-effects/search/punch%2003/) | |
| sfx_phase2.mp3 | Boss 進入二階段 | Cinematic Impact Boom 05 | Universfield | [Pixabay](https://pixabay.com/sound-effects/film-special-effects-cinematic-impact-boom-05-352465/) | 音量 +4 dB |
| sfx_boss_die.mp3 | Boss 死亡 | Impact – Cinematic Boom 02 | Universfield | [Pixabay](https://pixabay.com/sound-effects/household-impact-cinematic-boom-02-487858/) | |
| sfx_player_die.mp3 | 玩家死亡 | Cinematic Impact Boom 03 | Universfield | [Pixabay](https://pixabay.com/sound-effects/film-special-effects-cinematic-impact-boom-03-294435/) | |
| sfx_gate.mp3 | 走進走廊出口 | Whoosh Cinematic | DRAGON-STUDIO | [Pixabay](https://pixabay.com/sound-effects/search/whoosh%20cinematic/) | |
| ui_click.ogg | 選單按鈕點擊 | Interface Sounds（click_002.ogg） | Kenney | [kenney.nl](https://kenney.nl/assets/interface-sounds) | CC0 |
| sfx_sword_swing.wav | 打刀普攻第 1～4 刀（12-01 加） | Sword swing SFX | OxidVideos | [Pixabay](https://pixabay.com/sound-effects/sword-swing-sfx-407574/) | 裁 0.6 秒、尾巴淡出、轉單聲道 WAV |
| sfx_sword_heavy.wav | 打刀第 5 刀、大招每一刀（12-01 加） | Heavy greatsword slash in the air (1) | Yodguard | [Pixabay](https://pixabay.com/sound-effects/heavy-greatsword-slash-in-the-air-1-450242/) | 裁 0.75 秒、尾巴淡出（大劍做好也可以用） |
| sfx_bow_shoot.wav | 放箭（12-01 加） | Arrow Twang_01 | DJARTMUSIC | [Pixabay](https://pixabay.com/sound-effects/film-special-effects-arrow-twang-01-306041/) | 去掉開頭 0.11 秒空白、裁 0.7 秒 |
| sfx_bow_draw.wav | 開始拉弓（12-01 加） | Bow Loading | freesound_community | [Pixabay](https://pixabay.com/sound-effects/film-special-effects-bow-loading-38752/) | 原檔很小聲，放大 16 dB |

## Boss 音效（12-07 D 用程式做的）

用 Python 合成（雜訊、濾波、正弦和聲、殘響），有幾個再疊上專案裡已經有的音效加工（變調、低頻）：`sfx_sword_swing`、`sfx_sword_heavy`、`sfx_phase2`（以上 Pixabay，授權允許修改後放進遊戲）和 `Boss/Resources/DuelTrial` 的 GuardChime、StoneRelease、SilverSnap。不用標作者。
重做：`Audio/Tools~/make_boss_sfx.py`（需要 numpy、scipy；路徑寫死在雲端工作區，要改成自己的路徑）→ 轉成 OGG。

| 檔名 | 用途 |
|---|---|
| sfx_moonfire_fire_gold.ogg | 金焰火球（黃彈）發射 |
| sfx_moonfire_fire_red.ogg | 血月火球（紅彈）發射 |
| sfx_moonfire_break_gold.ogg | 黃彈打中玩家、碎成新月 |
| sfx_moonfire_break_red.ogg | 紅彈打中玩家 |
| sfx_moonfire_parry.ogg | 火球被彈開（刀上閃新月，跟玩家的彈刀聲疊在一起） |
| sfx_boss_slash.ogg | Boss 揮刀（突進斬、近身快斬、二階段開場第一刀、上挑斬） |
| sfx_boss_slash_heavy.ogg | Boss 重斬（跳砍落地、開場第二刀爆開） |
| sfx_laser_charge.ogg | 雷射瞄準（紅線跟著玩家，約 0.95 秒） |
| sfx_laser_fire.ogg | 雷射開火 |
| sfx_moon_slash.ogg | 月光大斬放出去 |
| sfx_boss_sword_draw.ogg | 二階段拔劍（劍刃刮過石頭抽出來） |

## 要標作者的素材（放進製作名單／交件說明）

- 二階段配樂〈Blackmoor Colossus〉by Matthew Pablo（http://www.matthewpablo.com），授權 CC-BY 3.0（https://creativecommons.org/licenses/by/3.0/），來源 OpenGameArt。
