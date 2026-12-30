# Run against a locally built release on Windows 11 x64 with PowerShell 7.
param([Parameter(Mandatory)][string]$Installer,[switch]$VerifyHardware)
$ErrorActionPreference = 'Stop'
$exe = (Resolve-Path -LiteralPath $Installer).Path
$dir = [IO.Directory]::CreateTempSubdirectory("FarinaBook test ").FullName
New-Item -Path "$dir\isolated-test.flag" -ItemType File | Out-Null
Write-Host "Isolated installation in $dir"

function Invoke-SuiteTest([string]$File, [string]$Arguments, [int]$Seconds = 120, [int]$Expected = 0) {
    $process = Start-Process -FilePath $File -WorkingDirectory $dir -ArgumentList $Arguments -WindowStyle Hidden -PassThru
    if (!$process.WaitForExit($Seconds * 1000)) { throw "Timeout running $File $Arguments" }
    if ($process.ExitCode -ne $Expected) { throw "$File $Arguments failed with exit code $($process.ExitCode)" }
}
function Assert-PanelImage([string]$File, [int]$Width) {
    $image = [System.Drawing.Image]::FromFile($File)
    try {
        if ($image.Width -ne $Width -or $image.Height -ne 60) { throw "Incorrect image size for $File" }
    } finally { $image.Dispose() }
}

foreach ($lang in 'en','it') {
    Invoke-SuiteTest $exe "/S /LANG=$lang /D=$dir"
    if ((Get-Content "$dir\language.txt" -Raw).Trim() -ne $lang) { throw 'Incorrect language' }
    foreach ($path in 'browser\status.html','browser\status.js','browser\labels.json','browser\manifest.json','browser\content.js','browser\detector.js','browser\worker.js','Source\suite\MeetingMonitor.cs','Source\suite\HaloEngine.cs','Source\upstream.txt','Uninstall.exe','LICENSE','NOTICE.md') {
        if (!(Test-Path -LiteralPath "$dir\$path")) { throw "Missing $path" }
    }
    if (Test-Path -LiteralPath "$dir\HidSharp.dll") { throw 'Unexpected hardware payload' }
    foreach ($path in 'Source\TouchBarProfile.cs','Source\BarLayout.cs','WINDOWS-COMPATIBILITY.md') {
        if (!(Test-Path -LiteralPath "$dir\$path")) { throw "Missing $path" }
    }
    foreach ($path in 'HUB.md','Source\FeatureStrip.cs','Source\Features.cs','Source\suite\Center.cs','Source\suite\CenterTests.cs') {
        if (!(Test-Path -LiteralPath "$dir\$path")) { throw "Missing $path" }
    }
    Invoke-SuiteTest "$dir\FarinaBook.exe" '--preview --center --light'
    Invoke-SuiteTest "$dir\FarinaBook.exe" '--preview --center --dark'
    foreach ($panel in 'day-All','night-All','day-Studio') {
        if ((Get-Item "$dir\$panel.png").Length -lt 4096) {throw "Missing panel $panel"}
    }
    Invoke-SuiteTest "$dir\FarinaBook.exe" '--test-swipe'
    Invoke-SuiteTest "$dir\FarinaBook.exe" '--self-test'
    Invoke-SuiteTest "$dir\FarinaBook.exe" '--test-desktop'
    $diagnostic = & "$dir\FarinaBook.exe" --compatibility | Out-String | ConvertFrom-Json
    if ($diagnostic.version -ne "0.13.0" -or $diagnostic.physicalTest -ne "Not run") { throw 'Diagnostic failed' }
    Invoke-SuiteTest "$dir\HaloDeck.exe" '--test-reader'
    Invoke-SuiteTest "$dir\HaloDeck.exe" '--tools-preview'
    Assert-PanelImage "$dir\tool-20.png" 2008
    foreach($page in 11..17){ Assert-PanelImage "$dir\tool-$page.png" 2008 }
    Invoke-SuiteTest "$dir\HaloDeck.exe" '--music-preview'
    foreach($page in 12,13,14,15,11){Invoke-SuiteTest "$dir\FarinaBook.exe" "--preview $page"}
    Copy-Item "$dir\preview.png" "$dir\tools-$lang.png"
    if (Test-Path "$dir\webex.bin") { throw 'Unexpected personal settings' }
    if(Test-Path "$dir\preview.png"){Move-Item "$dir\preview.png" "$dir\previous-$lang.png"}
    Invoke-SuiteTest "$dir\FarinaBook.exe" '--preview 1'
    if (!(Test-Path -LiteralPath "$dir\preview.png")) { throw 'Missing panel preview' }
    Invoke-SuiteTest "$dir\FarinaBook.exe" '--preview --meeting-demo 10'
    if ((Get-Item "$dir\preview.png").Length -lt 1024) { throw 'Missing meeting preview' }
    Copy-Item "$dir\preview.png" "$dir\meeting-$lang.png"
    Invoke-SuiteTest "$dir\HaloDeck.exe" '--meeting-preview'
    if ((Get-Item "$dir\meeting.png").Length -lt 1024) { throw 'Missing Touch Bar preview' }
    Copy-Item "$dir\meeting.png" "$dir\bar-$lang.png"
    Invoke-SuiteTest "$dir\HaloDeck.exe" '--test'
    if ((Get-Content "$dir\status.txt" -Raw) -notmatch "Offline OK lang=$lang") { throw 'Renderer test failed' }
    Assert-PanelImage "$dir\panel3.png" 2008
    Assert-PanelImage "$dir\meeting.png" 2008
    Invoke-SuiteTest "$dir\HaloDeck.exe" '--test --wide'
    if ((Get-Content "$dir\status.txt" -Raw) -notmatch "Offline OK lang=$lang") { throw 'Wide renderer test failed' }
    Invoke-SuiteTest "$dir\HaloDeck.exe" '--meeting-preview --wide'
    foreach ($page in 'panel0','panel3','panel5','panel9','meeting') {
        Assert-PanelImage "$dir\$page.png" 2170
    }
    Invoke-SuiteTest "$dir\FarinaBook.exe" '--preview --t1-demo 1'
    Copy-Item "$dir\preview.png" "$dir\t1-$lang.png"
    Invoke-SuiteTest "$dir\FnSetup.exe" '--check'
    Invoke-SuiteTest "$dir\FnSetup.exe" '--invalid' -Expected 2
    Invoke-SuiteTest "$dir\FarinaBook.exe" '--preview 99' -Expected 2
    Write-Host "Passed $lang"
}
Invoke-SuiteTest "$dir\HaloDeck.exe" '--desktop --smoke-desktop'
Invoke-SuiteTest "$dir\HaloDeck.exe" '--desktop --smoke-desktop --dock --wide'
Invoke-SuiteTest "$dir\HaloDeck.exe" '--desktop --smoke-desktop --display unavailable' -Expected 1
if ($VerifyHardware) {
    Invoke-SuiteTest "$dir\HaloDeck.exe" '--verify-build' 1500
    Write-Host 'Hardware build and offline tests passed'
}
Set-Content "$dir\preserve.txt" 'untouched'
Invoke-SuiteTest "$dir\Uninstall.exe" "/S _?=$dir"
foreach ($path in 'FarinaBook.exe','HaloDeck.exe','FnSetup.exe','Source','browser','FarinaBook.dll','language.txt') {
    if (Test-Path -LiteralPath "$dir\$path") { throw "Uninstall left $path" }
}
if ((Get-Content "$dir\preserve.txt") -ne 'untouched') {throw 'Removed unrelated file'}
Write-Host "Uninstall passed. Test output remains in $dir."
