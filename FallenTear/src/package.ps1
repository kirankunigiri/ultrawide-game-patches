$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$out=(New-Item -ItemType Directory -Force "$PSScriptRoot/out").FullName
function Get-PinnedFile($url,$name,$sha){
    $path=Join-Path $out $name
    if(!(Test-Path $path)){Invoke-WebRequest -UseBasicParsing $url -OutFile $path}
    if((Get-FileHash $path).Hash -ne $sha){throw "SHA-256 mismatch for $name"}
    return $path
}
$loader=Get-PinnedFile 'https://builds.bepinex.dev/projects/bepinex_be/794/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.794%2B54792c7.zip' 'bep.zip' '0DB23E255F957D8C8E1EB5FA4C3A02487B14B9440EB2864ABF30E9EC76CA1F60'
$source=Get-PinnedFile 'https://codeload.github.com/BepInEx/BepInEx/zip/54792c7' 'source.zip' '05D4E129F22C47AA4AB82F17E64C653E7C6ADC490F22E6645469796CCF6C34FF'
$license=Get-PinnedFile 'https://raw.githubusercontent.com/BepInEx/BepInEx/54792c7/LICENSE' 'LICENSE' 'F2CECA48AF033D8ADF337A8F9453E633CFAD10A1F8C9FEC2E5AE55A2D8FFE952'
$stage=Join-Path $out ([guid]::NewGuid().ToString())
[IO.Compression.ZipFile]::ExtractToDirectory($loader,$stage)
New-Item -Type Directory -Force "$stage/BepInEx/config","$stage/BepInEx/plugins","$stage/BepInEx/licenses" | Out-Null
Copy-Item "$PSScriptRoot/../dist/BepInEx/plugins/Raoah.dll" "$stage/BepInEx/plugins/"
Copy-Item $license "$stage/BepInEx/licenses/BepInEx-LICENSE.txt"
Copy-Item $source "$stage/BepInEx/licenses/BepInEx-54792c7-source.zip"
Set-Content "$stage/BepInEx/config/BepInEx.cfg" "[Logging.Console]`nEnabled = false" -Encoding ascii
$zip=Join-Path $out 'FallenTear-v1.3.zip'
$stream=[IO.File]::Create($zip)
try {
    $archive=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach($file in Get-ChildItem $stage -Recurse -File -Force){
            $entry=$file.FullName.Substring($stage.Length+1).Replace('\','/')
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$file.FullName,$entry)
        }
    } finally {$archive.Dispose()}
} finally {$stream.Dispose()}
Get-FileHash $zip
