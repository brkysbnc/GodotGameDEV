$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$tools = Join-Path $PSScriptRoot '.tools'
$art = Join-Path $PSScriptRoot 'Game/art'
$godot = Join-Path $tools 'Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe'
if (!(Test-Path -LiteralPath $godot)) { throw "Godot .NET bulunamadi. README.md dosyasina bak: $godot" }

function Copy-GameArt([string]$name, [hashtable]$entries) {
    $zip = [IO.Compression.ZipFile]::OpenRead((Join-Path $tools "$name.zip"))
    try {
        foreach ($dest in $entries.Keys) {
            $path = Join-Path $art $dest
            if (Test-Path -LiteralPath $path) { continue }
            $entry = $zip.GetEntry($entries[$dest])
            if (!$entry) { throw "$name.zip icinde bulunamadi: $($entries[$dest])" }
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $path, $false)
        }
    } finally { $zip.Dispose() }
}

Copy-GameArt knight @{ 'Knight.png' = 'Black Knight/ALL_In_One_NEW/Black_Knight_All_In_One_New.png' }
$bone = 'AW_Skeleton_Warrior_v1.0/Bone'
Copy-GameArt skel @{
    'Idle.png' = "$bone/No_FX/Strips/Skeleton_Bone_Idle_NoFX_192x112_39f.png"
    'Walk.png' = "$bone/No_FX/Strips/Skeleton_Bone_Walk_NoFX_192x112_8f.png"
    'Attack.png' = "$bone/With_FX/Strips/Skeleton_Bone_Attack_192x112_28f.png"
    'Death.png' = "$bone/With_FX/Strips/Skeleton_Bone_Death_192x112_31f.png"
    'Hurt.png' = "$bone/With_FX/Strips/Skeleton_Bone_Hurt_192x112_7f.png"
}
Copy-GameArt mattz @{ 'smith/BLACKSMITH.png' = 'FREE - Blacksmith 2D Pixel Art/Sprites/BLACKSMITH.png' }
$weapons = @{}
foreach ($i in 38..41) { $weapons["smith/weapon_$i.png"] = "weapon_$i.png" }
Copy-GameArt steel $weapons
$hud = @{}
foreach ($file in 'Action_Bar.png','Player_Health_Bar.png','Health_Bar_Fill.png') {
    $hud[$file] = "4 Unique RPG UI Kit/$file"
}
Copy-GameArt ink $hud
$atlas = @{}
foreach ($item in 'backgrounds/base-paper-1','bg-overlays-black/border 3','bg-overlays-black/topography1',
    'buildings-black/cave solid','buildings-black/village solid','buildings-black/watchtower solid',
    'icons-black/battle','icons-black/boss','misc-black/compass','mountains-black/mount1',
    'mountains-black/mount4','trees-black/pine1 solid','trees-black/tree4 solid') {
    $atlas["atlas/$([IO.Path]::GetFileName($item)).png"] = "Assets/$item.png"
}
Copy-GameArt map $atlas
$font = Join-Path $art 'MrPixel.ttf'
if (!(Test-Path -LiteralPath $font)) { [IO.File]::Copy((Join-Path $tools 'MrPixel.ttf'), $font) }

Push-Location (Join-Path $PSScriptRoot 'Game')
try {
    dotnet build
    if ($LASTEXITCODE -ne 0) { throw 'Derleme basarisiz.' }
    & $godot --headless --editor --import
    if ($LASTEXITCODE -ne 0) { throw 'Godot iceri aktarma basarisiz.' }
} finally { Pop-Location }
