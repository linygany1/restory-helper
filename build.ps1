# Builds the mod. Needs the .NET SDK 8 or newer and the game with BepInEx 5 installed.
# Usage: .\build.ps1 [-GameDir "D:\SteamLibrary\steamapps\common\Restory"] [-Install]
param([string]$GameDir, [switch]$Install)
$ErrorActionPreference = 'Stop'

if (-not $GameDir) {
    $steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
    $vdf = "$steam\steamapps\libraryfolders.vdf"
    if ($steam -and (Test-Path $vdf)) {
        $GameDir = [regex]::Matches((Get-Content $vdf -Raw), '"path"\s+"([^"]+)"') |
            ForEach-Object { $_.Groups[1].Value.Replace('\\', '\') + '\steamapps\common\Restory' } |
            Where-Object { Test-Path "$_\Restory.exe" } | Select-Object -First 1
    }
}
if (-not $GameDir -or -not (Test-Path "$GameDir\Restory_Data\Managed")) { throw 'Game folder not found. Pass it with -GameDir.' }
$GameDir = $GameDir.TrimEnd('\')
$core = "$GameDir\BepInEx\core"
if (-not (Test-Path "$core\Mono.Cecil.dll")) { throw "BepInEx 5 is not installed in $GameDir" }

# Compile-time copies of the game's libraries, made from your own copy of the game.
dotnet build "$PSScriptRoot\tools\Publicizer" -c Release -v q -nologo "-p:BepInExCore=$core"
if ($LASTEXITCODE) { throw 'Publicizer build failed' }
foreach ($name in 'Restory.Assembly.dll', 'Mandragora.Helpers.Assembly.dll') {
    dotnet "$PSScriptRoot\tools\Publicizer\bin\Release\net8.0\Publicizer.dll" "$GameDir\Restory_Data\Managed\$name" "$PSScriptRoot\lib\$name"
    if ($LASTEXITCODE) { throw "Could not process $name" }
}

dotnet build "$PSScriptRoot\RestoryHelper.csproj" -c Release -v q -nologo "-p:GameDir=$GameDir"
if ($LASTEXITCODE) { throw 'Mod build failed' }
Write-Host "Done: $PSScriptRoot\bin\Release\RestoryHelper.dll"

if ($Install) {
    New-Item -ItemType Directory -Force "$GameDir\BepInEx\plugins" | Out-Null
    Copy-Item "$PSScriptRoot\bin\Release\RestoryHelper.dll" "$GameDir\BepInEx\plugins\"
    Write-Host 'Installed.'
}
