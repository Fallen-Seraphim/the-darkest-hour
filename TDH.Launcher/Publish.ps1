param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference = 'Stop'
$folder = (Resolve-Path $Folder).Path
$archive = Join-Path $folder 'TDH-HD-win-x64.zip'
$hash = (Get-FileHash $archive -Algorithm SHA256).Hash
dotnet publish "$PSScriptRoot/TDH.Launcher.csproj" -c Release -o $folder "-p:BundleHash=$hash"
if ($LASTEXITCODE) { throw 'Launcher build failed' }
$package = Join-Path $folder 'TDH-Windows-x64.zip'
$zip = [IO.Compression.ZipFile]::Open("$package.partial", 'Create')
try {
    foreach ($name in @('TDH.Launcher.exe','TDH.Launcher.dll','TDH.Launcher.deps.json','TDH.Launcher.runtimeconfig.json','TDH-HD-win-x64.zip')) {
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, "$folder/$name", $name, 'NoCompression') | Out-Null
    }
    [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, "$PSScriptRoot/README.md", 'README.md') | Out-Null
} finally { $zip.Dispose() }
[IO.File]::Move("$package.partial", $package, $true)
Write-Output $package
