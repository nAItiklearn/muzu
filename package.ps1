$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
dotnet publish app -c Release -r win-x64 --self-contained true -o out/Muzu
if ($LASTEXITCODE -ne 0) { throw 'Publish failed' }
Copy-Item LICENSE,README.md -Destination out/Muzu
(Get-Content LICENSE -Raw -Encoding UTF8).Replace('2026 Muzu contributors','2025 empira') | Set-Content out/Muzu/PDFsharp-LICENSE.txt -Encoding utf8
$cache = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { "$HOME/.nuget/packages" }
$assets = Get-Content app/obj/project.assets.json -Raw | ConvertFrom-Json
foreach ($entry in $assets.libraries.PSObject.Properties) {
    $name = $entry.Name.Split('/')[0]
    $base = Join-Path $cache $entry.Value.path
    foreach ($file in Get-ChildItem -LiteralPath $base -File -ErrorAction SilentlyContinue) {
        if ($file.Name -match '^(LICENSE|THIRD.PARTY|ThirdPartyNotices)') {
            Copy-Item -LiteralPath $file.FullName -Destination "out/Muzu/$name-$($file.Name)"
        }
    }
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = Join-Path $PSScriptRoot 'out/Muzu-win-x64.zip'
$temp = Join-Path $PSScriptRoot "out/$([guid]::NewGuid()).zip"
[IO.Compression.ZipFile]::CreateFromDirectory((Resolve-Path out/Muzu).Path,$temp,[IO.Compression.CompressionLevel]::Fastest,$true)
Move-Item -LiteralPath $temp -Destination $archive -Force
Copy-Item $archive site/Muzu-win-x64.zip
Get-FileHash $archive

npm.cmd install --prefix out/web gsap@3.15.1 --ignore-scripts --no-audit --no-fund
if ($LASTEXITCODE -ne 0) { throw 'GSAP setup failed' }
Copy-Item out/web/node_modules/gsap/dist/gsap.min.js site/
