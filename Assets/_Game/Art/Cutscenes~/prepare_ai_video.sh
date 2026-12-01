#!/usr/bin/env bash
# 把 AI 影片工具生的勝利舞影片整理成遊戲用的 victory_dance.mp4（12-01 D）
# 用法：bash prepare_ai_video.sh 原始影片.mp4 輸出.mp4
#  - 裁成 16:9（從右邊裁，左上角的 AI 標示和左邊倒地的 Boss 都保留），放大到 1280x720
#  - 最後一格多停 0.6 秒（勝利姿勢停一下再跳勝利視窗），音樂最後 0.5 秒淡出
#  - 音量拉大到約 -14 LUFS（原檔太小聲）
#  - H.264 baseline、BT.709：Unity 在 Windows 匯入不會跳時間戳、色彩的警告
# 原檔不是 1280x660 的話，crop 那裡要改（寬 = 高 × 16 ÷ 9）；長度不是 5 秒的話，afade 的 st 和 -t 要改
set -e
in="$1"; out="$2"
ffmpeg -y -i "$in" \
  -filter_complex "[0:v]crop=1172:660:0:0,scale=1280:720:flags=lanczos,tpad=stop_mode=clone:stop_duration=0.6,format=yuv420p,setsar=1[v];[0:a]volume=10dB,alimiter=limit=0.84:attack=5:release=60:level=disabled,afade=t=out:st=4.55:d=0.48,apad=pad_dur=0.65[a]" \
  -map "[v]" -map "[a]" -t 5.64 -r 24 -c:v libx264 -profile:v baseline -level 4.1 -preset slow -crf 18 -pix_fmt yuv420p \
  -color_primaries bt709 -color_trc bt709 -colorspace bt709 -color_range tv \
  -c:a aac -b:a 160k -ar 44100 -ac 2 -movflags +faststart "$out"
