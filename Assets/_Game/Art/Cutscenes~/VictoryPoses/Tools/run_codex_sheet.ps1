param([string]$Sheet)
$OutputEncoding = New-Object Text.UTF8Encoding $false
[Console]::OutputEncoding = New-Object Text.UTF8Encoding $false
$s = 'C:\Users\steven\AppData\Local\Temp\claude\s\753124814265\scratchpad'
$exe = 'C:\Users\steven\AppData\Local\Microsoft\WinGet\Packages\OpenAI.Codex_Microsoft.Winget.Source_8wekyb3d8bbwe\codex-x86_64-pc-windows-msvc.exe'
$prompt = Get-Content -Raw -Encoding UTF8 "$s\charref\prompt_$Sheet.txt"
$ref = "$s\charref\ref_heroine.png"
$guide = "$s\poseguide\guide_$Sheet.png"
$style = 'C:\UnityProjects\bossgame\Assets\_Game\Art\Cutscenes~\VictoryPoses\Codex_SheetA.png'
$started = Get-Date
$prompt | & $exe exec --skip-git-repo-check --sandbox read-only -c approval_policy=never -c 'notify=[]' --color never -C 'C:\UnityProjects\bossgame' -i $ref -i $guide -i $style -o "$s\charref\reply_$Sheet.txt" - *> "$s\charref\log_$Sheet.txt"
"exit $LASTEXITCODE"
Get-ChildItem 'C:\Users\steven\.codex\generated_images' -Recurse -Filter '*.png' | Where-Object { $_.LastWriteTime -gt $started } | ForEach-Object { $_.FullName }
