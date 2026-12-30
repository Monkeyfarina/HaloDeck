param([Parameter(Mandatory)][string]$Out,[string]$Compiler="makensis.exe",[string]$Sdk="dotnet",[string]$Feed="https://api.nuget.org/v3/index.json")
$ErrorActionPreference="Stop"
$root=Split-Path $PSScriptRoot
$stage=Join-Path ([IO.Path]::GetFullPath($Out)) ("build-"+[guid]::NewGuid().ToString("N"))
$payload=Join-Path $stage "files"
New-Item -ItemType Directory -Path $payload -Force | Out-Null
& $Sdk publish "$root/suite/FarinaBook.csproj" -c Release -r win-x64 --self-contained true -p:DebugType=None -o $payload --source $Feed
if($LASTEXITCODE){throw "Publish failed"}
$csc="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /target:winexe /platform:x64 /optimize "/out:$stage\HaloDeckFn.exe" "$PSScriptRoot\FnBridge.cs"
if($LASTEXITCODE){throw "Fn bridge build failed"}
& $csc /nologo /target:winexe /platform:x64 /optimize "/resource:$stage\HaloDeckFn.exe,Bridge" "/win32icon:$root\src\HaloDeck.ico" "/out:$payload\FnSetup.exe" "$PSScriptRoot\FnSetup.cs" "$root\src\UiLanguage.cs"
if($LASTEXITCODE){throw "Fn setup build failed"}
if((Start-Process "$payload\FnSetup.exe" -ArgumentList '--check' -Wait -PassThru -WindowStyle Hidden).ExitCode){throw "Fn payload failed"}

New-Item "$payload/Source" -ItemType Directory | Out-Null
Copy-Item "$root/src/*.cs","$root/src/HaloDeck.csproj","$root/src/HaloDeck.ico","$PSScriptRoot/upstream.txt" "$payload/Source"
New-Item "$payload/Source/suite" -ItemType Directory | Out-Null
Copy-Item "$root/suite/*.cs","$root/suite/FarinaBook.csproj" "$payload/Source/suite"
Copy-Item "$root/LICENSE","$root/NOTICE.md","$root/docs/NAudio-LICENSE.txt","$root/docs/HARDWARE.md","$root/docs/WINDOWS-COMPATIBILITY.md","$root/docs/TOOLS.md","$root/docs/MUSIC.md","$root/docs/HUB.md" $payload
$packages=if($env:NUGET_PACKAGES){$env:NUGET_PACKAGES}else{Join-Path $HOME ".nuget/packages"}
$deps=(Get-Content "$payload/FarinaBook.deps.json" -Raw|ConvertFrom-Json).libraries.psobject.Properties.Name
foreach($name in "Microsoft.NETCore.App.Runtime.win-x64","Microsoft.WindowsDesktop.App.Runtime.win-x64"){
 $version=(($deps | Where-Object {$_ -like "*$name/*"}|Select-Object -First 1) -split "/")[-1]
 if(!$version){throw "Missing $name"}
 $notices=Get-ChildItem "$packages/$name/$version" -File|Where-Object Name -Match '^(license|third-party)'
 if(!$notices){throw "Missing notices"}
 foreach($item in $notices){Copy-Item $item.FullName (Join-Path $payload ($name+"-"+$item.Name))}
}
foreach($file in 'FarinaBook.exe','HaloDeck.exe','FnSetup.exe','Source/suite/FarinaBook.csproj','browser/manifest.json','browser/status.html','browser/worker.js','browser/labels.json'){
 if(!(Test-Path "$payload/$file")){throw "Missing $file"}
}
if(Test-Path "$payload/HidSharp.dll"){throw "Unexpected hardware dependency"}
$lines=foreach($f in Get-ChildItem $payload -Recurse -File){
 $rel=[IO.Path]::GetRelativePath($payload,$f.FullName)
 'Delete "$INSTDIR\'+$rel+'"'
 if($rel -notlike 'Source\*'){'Delete "$INSTDIR\Hardware\'+$rel+'"'}
}
$lines+=foreach($d in Get-ChildItem $payload -Recurse -Directory|Sort-Object FullName -Descending){
 $rel=[IO.Path]::GetRelativePath($payload,$d.FullName)
 'RMDir "$INSTDIR\'+$rel+'"'
 'RMDir "$INSTDIR\Hardware\'+$rel+'"'
}
$lines|Set-Content "$stage/remove.nsh" -Encoding utf8
$dest=Join-Path ([IO.Path]::GetFullPath($Out)) "FarinaBook-Setup.exe"
& $Compiler /V2 "/DSTAGE=$stage" "/DDEST=$dest" "$PSScriptRoot/HaloDeck.nsi"
if($LASTEXITCODE){throw "NSIS failed"}
(Get-FileHash $dest).Hash.ToLowerInvariant()+"  FarinaBook-Setup.exe"|Set-Content "$dest.sha256" -Encoding ascii
Write-Output $stage
