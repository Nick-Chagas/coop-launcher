$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$framework = (Get-ChildItem 'C:\Windows\Microsoft.NET\assembly\GAC_MSIL\PresentationFramework' -Recurse -Filter PresentationFramework.dll | Select-Object -First 1).FullName
$core = (Get-ChildItem 'C:\Windows\Microsoft.NET\assembly\GAC_32\PresentationCore' -Recurse -Filter PresentationCore.dll | Select-Object -First 1).FullName
$windowsBase = (Get-ChildItem 'C:\Windows\Microsoft.NET\assembly\GAC_MSIL\WindowsBase' -Recurse -Filter WindowsBase.dll | Select-Object -First 1).FullName
$xaml = (Get-ChildItem 'C:\Windows\Microsoft.NET\assembly\GAC_MSIL\System.Xaml' -Recurse -Filter System.Xaml.dll | Select-Object -First 1).FullName
& $compiler /nologo /target:winexe /platform:anycpu "/out:$root\CoopLauncher.exe" "/win32icon:$root\CoopLauncher.ico" "/reference:$framework" "/reference:$core" "/reference:$windowsBase" "/reference:$xaml" /reference:System.Core.dll /reference:System.Web.Extensions.dll /reference:System.Xml.dll /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll "/resource:$root\CoopLauncher.xaml,CoopLauncher.xaml" "/resource:$root\BattleBlock-cover.jpg,BattleBlock-cover.jpg" "/resource:$root\HollowKnight-header.jpg,HollowKnight-header.jpg" "/resource:$root\RhythmDoctor-header.jpg,RhythmDoctor-header.jpg" "/resource:$root\BattleBlock-portrait.jpg,BattleBlock-portrait.jpg" "/resource:$root\HollowKnight-portrait.jpg,HollowKnight-portrait.jpg" "/resource:$root\RhythmDoctor-portrait.jpg,RhythmDoctor-portrait.jpg" "/resource:$root\Stardew-hero.jpg,Stardew-hero.jpg" "/resource:$root\Stardew-portrait.jpg,Stardew-portrait.jpg" "/resource:$root\BattleBlock-mod.xml,BattleBlock-mod.xml" "/resource:$root\FamilyCoop.dll,FamilyCoop.dll" "/resource:$root\RhythmDoctorBundle.zip,RhythmDoctorBundle.zip" "/resource:$root\StardewCoopBundle.zip,StardewCoopBundle.zip" "$root\CoopLauncherCore.cs" "$root\CoopLauncherModern.cs" "$root\CoopUpdates.cs" "$root\RhythmDoctorMod.cs" "$root\StardewMod.cs"
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
Write-Output 'CoopLauncher.exe compilado.'

