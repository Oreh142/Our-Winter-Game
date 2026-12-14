# Windows x64, RTK OSS (Apache-2.0). Keep the binary and license out of Git and Unity.
$ErrorActionPreference = 'Stop'
$version = '1.3.0'
$archive = 'rtk-oss-x86_64-pc-windows-msvc.zip'
$sha256 = 'dafffdafcaf7213a5ce125e5d1ffe17207ce93bbb7b69214199b0bef11dc1341'
$bin = Join-Path $PSScriptRoot 'bin'
$zip = Join-Path ([IO.Path]::GetTempPath()) ("rtk-" + [guid]::NewGuid() + ".zip")

try {
    Invoke-WebRequest "https://github.com/rtk-ai/rtk/releases/download/v$version/$archive" -OutFile $zip
    if ((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne $sha256) {
        throw 'RTK archive checksum mismatch'
    }
    Expand-Archive -LiteralPath $zip -DestinationPath $bin -Force
    & (Join-Path $bin 'rtk.exe') --version
    if ($LASTEXITCODE -ne 0) { throw 'RTK failed to start' }
} finally {
    if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip }
}
