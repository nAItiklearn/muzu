param([switch]$ReleaseBuild)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
# A release must not include anything left in the user's local app folder.
$stage = if ($ReleaseBuild) { Join-Path $PSScriptRoot "out/release-$([guid]::NewGuid())/Muzu" } else { Join-Path $PSScriptRoot 'out/Muzu' }
dotnet publish app -c Release -r win-x64 --self-contained true -p:DebugType=None -o $stage
if ($LASTEXITCODE -ne 0) { throw 'Publish failed' }
Copy-Item LICENSE,README.md,ZXing-LICENSE.txt -Destination $stage
(Get-Content LICENSE -Raw -Encoding UTF8).Replace('2026 Muzu contributors','2025 empira') | Set-Content "$stage/PDFsharp-LICENSE.txt" -Encoding utf8
$cache = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { "$HOME/.nuget/packages" }
$assets = Get-Content app/obj/project.assets.json -Raw | ConvertFrom-Json
foreach ($entry in $assets.libraries.PSObject.Properties) {
    $name = $entry.Name.Split('/')[0]
    $base = Join-Path $cache $entry.Value.path
    foreach ($file in Get-ChildItem -LiteralPath $base -File -ErrorAction SilentlyContinue) {
        if ($file.Name -match '^(LICENSE|THIRD.PARTY|ThirdPartyNotices)') {
            Copy-Item -LiteralPath $file.FullName -Destination "$stage/$name-$($file.Name)"
        }
    }
}
$runtime = (Get-Content "$stage/Muzu.deps.json" -Raw | ConvertFrom-Json).libraries.PSObject.Properties.Name
foreach ($key in $runtime) {
    if ($key -match '^runtimepack\.(Microsoft\.(NETCore|WindowsDesktop)\.App\.Runtime\.win-x64)/([\d.]+)$') {
        $name = $Matches[1]
        $version = $Matches[3]
        $folder = Join-Path $cache "$name/$version"
        foreach ($notice in Get-ChildItem -LiteralPath $folder -File | Where-Object Name -Match '^(LICENSE|THIRD-PARTY)') {
            Copy-Item -LiteralPath $notice.FullName -Destination "$stage/$name-$($notice.Name)"
        }
    }
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = Join-Path $PSScriptRoot 'out/Muzu-win-x64.zip'
$temp = Join-Path $PSScriptRoot "out/$([guid]::NewGuid()).zip"
[IO.Compression.ZipFile]::CreateFromDirectory((Resolve-Path $stage).Path,$temp,[IO.Compression.CompressionLevel]::Fastest,$true)
Move-Item -LiteralPath $temp -Destination $archive -Force
Copy-Item $archive site/Muzu-win-x64.zip
(Get-FileHash $archive).Hash.ToLowerInvariant() + '  Muzu-win-x64.zip' | Set-Content site/SHA256SUMS.txt -Encoding ascii
Get-FileHash $archive

npm.cmd install --prefix out/web gsap@3.15.1 --ignore-scripts --no-audit --no-fund
if ($LASTEXITCODE -ne 0) { throw 'GSAP setup failed' }
Copy-Item out/web/node_modules/gsap/dist/gsap.min.js site/
