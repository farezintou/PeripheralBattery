param([string]$OutputDirectory=(Join-Path $PSScriptRoot '..\dist'))
$ErrorActionPreference='Stop'
$repoRoot=Split-Path $PSScriptRoot -Parent
$version=(Get-Content -LiteralPath (Join-Path $repoRoot 'VERSION') -Raw).Trim()
if($version -notmatch '^\d+\.\d+\.\d+$'){throw 'Invalid release version'}
$cache=Join-Path $repoRoot 'build\cache'
New-Item -ItemType Directory -Force $cache,$OutputDirectory | Out-Null
$lock=Get-Content (Join-Path $repoRoot 'dependencies.lock.json') -Raw | ConvertFrom-Json
foreach($artifact in $lock.artifacts){
 $target=Join-Path $cache $artifact.name
 if(!(Test-Path -LiteralPath $target)){Invoke-WebRequest -Uri $artifact.url -OutFile $target -UseBasicParsing}
 if((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant() -ne $artifact.sha256){throw ('SHA256 mismatch: '+$artifact.name)}
}
& (Join-Path $PSScriptRoot 'build.ps1') -OutputDirectory $OutputDirectory
$runtime=Join-Path $OutputDirectory 'runtime'
New-Item -ItemType Directory -Force $runtime,(Join-Path $OutputDirectory 'backend'),(Join-Path $OutputDirectory 'third_party\source') | Out-Null
foreach($archive in @('python-embed.zip','hidapi.zip','pyserial.zip')){Expand-Archive -LiteralPath (Join-Path $cache $archive) -DestinationPath $runtime -Force}
Set-Content -LiteralPath (Join-Path $runtime 'python313._pth') -Value @('python313.zip','.','..\backend') -Encoding ASCII
$backendRoot=(Resolve-Path -LiteralPath (Join-Path $repoRoot 'backend')).Path
Get-ChildItem -LiteralPath $backendRoot -Recurse -File -Filter '*.py' | ForEach-Object {
 $relative=$_.FullName.Substring($backendRoot.Length+1)
 $destination=Join-Path (Join-Path $OutputDirectory 'backend') $relative
 New-Item -ItemType Directory -Force (Split-Path $destination -Parent) | Out-Null
 Copy-Item -LiteralPath $_.FullName -Destination $destination -Force
}
# Remove only generated Python caches within the verified output directory.
$verifiedOutput=(Resolve-Path -LiteralPath $OutputDirectory).Path.TrimEnd('\')+'\'
Get-ChildItem -LiteralPath $OutputDirectory -Recurse -Directory -Filter '__pycache__' | ForEach-Object {
 $resolvedCache=(Resolve-Path -LiteralPath $_.FullName).Path
 if(!$resolvedCache.StartsWith($verifiedOutput,[StringComparison]::OrdinalIgnoreCase)){throw 'Cache path escaped output directory'}
 Remove-Item -LiteralPath $resolvedCache -Recurse -Force
}
Copy-Item -LiteralPath (Join-Path $cache 'headsetcontrol.exe') -Destination (Join-Path $OutputDirectory 'third_party\headsetcontrol.exe') -Force
Copy-Item -LiteralPath (Join-Path $cache 'headsetcontrol-source.tar.gz') -Destination (Join-Path $OutputDirectory 'third_party\source\headsetcontrol-4.3.0.tar.gz') -Force
Copy-Item -Path (Join-Path $repoRoot 'third_party\*') -Destination (Join-Path $OutputDirectory 'third_party') -Force
foreach($file in @('LICENSE','README.md','SUPPORT.md','THIRD_PARTY.md','dependencies.lock.json','VERSION')){Copy-Item -LiteralPath (Join-Path $repoRoot $file) -Destination $OutputDirectory -Force}
$outputRoot=(Resolve-Path -LiteralPath $OutputDirectory).Path
$sums=Get-ChildItem -LiteralPath $outputRoot -Recurse -File | Where-Object Name -NE 'SHA256SUMS.txt' | Sort-Object FullName | ForEach-Object { (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()+'  '+$_.FullName.Substring($outputRoot.Length+1).Replace('\','/') }
$sums | Set-Content -LiteralPath (Join-Path $outputRoot 'SHA256SUMS.txt') -Encoding ASCII
$releaseDirectory=Join-Path $repoRoot 'releases'
New-Item -ItemType Directory -Force $releaseDirectory | Out-Null
$archivePath=Join-Path $releaseDirectory ('PeripheralBattery-'+$version+'-windows-x64.zip')
Compress-Archive -Path (Join-Path $outputRoot '*') -DestinationPath $archivePath -Force
Get-FileHash -LiteralPath $archivePath -Algorithm SHA256 | ForEach-Object { $_.Hash.ToLowerInvariant()+'  '+(Split-Path $_.Path -Leaf) } | Set-Content (Join-Path $releaseDirectory 'SHA256SUMS.txt') -Encoding ASCII
Write-Output $archivePath
