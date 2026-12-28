param([switch]$SkipBuild)
$ErrorActionPreference = 'Stop'
Set-Location "$PSScriptRoot/.."
if (!$SkipBuild) {
    dotnet build Content.Client -c Release -p:RobustToolsBuild=false -p:EnableClientScripting=false
    if ($LASTEXITCODE) { throw 'Client build failed' }
}
$version = git rev-parse --short=12 HEAD
if (!$version) { throw 'No build version' }
$out = Join-Path $PWD 'release'
[IO.Directory]::CreateDirectory($out) | Out-Null
$folder = "$out/TDH-$version"
[IO.Directory]::CreateDirectory($folder) | Out-Null
$archive = "$folder/TDH-HD-win-x64.zip"
$zip = [IO.Compression.ZipFile]::Open("$archive.partial", 'Create')
try {
    function Add-TdhResource([string]$name) {
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, (Join-Path $PWD $name), $name, 'Fastest') | Out-Null
    }
    foreach ($name in @('LICENSE.TXT','LICENSE-AGPLv3.TXT','RobustToolbox/LICENSE-MIT.TXT','RobustToolbox/LICENSE-GPLv3.TXT','RobustToolbox/LICENSE-ASSETS.TXT')) {
        Add-TdhResource $name
    }
    foreach ($root in @('bin/Content.Client','RobustToolbox/Resources','Resources')) {
        $base = (Resolve-Path $root).Path
        foreach ($file in [IO.Directory]::EnumerateFiles($base, '*', 'AllDirectories')) {
            $rel = $file.Substring($base.Length+1).Replace('\','/')
            if ($root -eq 'bin/Content.Client') {
                if ($rel -notmatch '^(Content.Client.exe|Content.Client.(runtimeconfig|deps).json|[^/]+\.dll|runtimes/win(-x64)?/.+\.dll|[a-zA-Z-]+/[^/]+\.resources.dll)$') { continue }
            } elseif ($rel -match '^(Maps|ConfigPresets|MapImages|Groups|IgnoredPrototypes)/|^engineCommandPerms.yml$|(^|/)\.') { continue }
            Add-TdhResource "$root/$rel"
        }
    }
    $writer = [IO.StreamWriter]::new($zip.CreateEntry('version.txt').Open())
    try { $writer.Write($version) } finally { $writer.Dispose() }
} finally { $zip.Dispose() }
[IO.File]::Move("$archive.partial", $archive, $true)
& "$PSScriptRoot/Publish.ps1" -Folder $folder
