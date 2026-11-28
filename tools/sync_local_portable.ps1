param(
    [string]$Destination = 'F:\墨墨搜词',
    [string]$DataDirectory,
    [string]$DotnetCommand,
    [string]$GhCommand,
    [string]$DeepLKeyFile,
    [switch]$KeepWinX64PublishCache
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$dest = [IO.Path]::GetFullPath($Destination)
$requiredData = @('dictionary.data', 'dictionary.index.tsv', 'related.data', 'chinese.postings')

function Test-CompleteDataDir([string]$Path) {
    if (-not $Path -or -not (Test-Path -LiteralPath $Path -PathType Container)) { return $false }
    foreach ($name in $requiredData) {
        if (-not (Test-Path -LiteralPath (Join-Path $Path $name) -PathType Leaf)) { return $false }
    }
    return $true
}

function Resolve-Dotnet([string]$Explicit) {
    if ($Explicit) { return $Explicit }
    $candidates = @()
    $found = Get-ChildItem -Path (Join-Path $env:LOCALAPPDATA 'MemoLexBuild\*\dotnet-sdk\dotnet.exe') -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending
    foreach ($item in $found) { $candidates += $item.FullName }
    $cmd = Get-Command 'dotnet' -ErrorAction SilentlyContinue
    if ($cmd) { $candidates += $cmd.Source }
    foreach ($candidate in ($candidates | Select-Object -Unique)) {
        try {
            $sdks = & $candidate --list-sdks 2>$null
            if ($LASTEXITCODE -eq 0 -and ($sdks | Out-String).Trim().Length -gt 0) {
                return $candidate
            }
        } catch {}
    }
    return $null
}

function Resolve-Tool([string]$Explicit, [string]$CommandName, [string]$FallbackGlob) {
    if ($Explicit) { return $Explicit }
    $cmd = Get-Command $CommandName -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    $found = Get-ChildItem -Path $FallbackGlob -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if ($found) { return $found.FullName }
    return $null
}

$dotnet = Resolve-Dotnet $DotnetCommand
if (-not $dotnet) { throw '未找到包含 SDK 的 dotnet，请通过 -DotnetCommand 指定 dotnet.exe 路径。' }

$destRoot = [IO.Path]::GetPathRoot($dest)
if ($destRoot -and -not (Test-Path -LiteralPath $destRoot)) {
    throw "目标磁盘不存在：$dest"
}

$stage = Join-Path ([IO.Path]::GetTempPath()) ('MemoLex-local-portable-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
New-Item -ItemType Directory -Path $stage -Force | Out-Null

try {
    $stageData = Join-Path $stage 'data'
    New-Item -ItemType Directory -Path $stageData -Force | Out-Null

    $dataCandidates = @(
        $DataDirectory,
        (Join-Path $repo 'data'),
        (Join-Path $dest 'app\data'),
        (Join-Path $dest 'MemoLex\app\data'),
        (Join-Path $env:LOCALAPPDATA 'Programs\MemoLex\app\data')
    )
    $existingData = $dataCandidates | Where-Object { Test-CompleteDataDir $_ } | Select-Object -First 1

    if ($existingData) {
        Write-Output "复用已有离线词库数据：$existingData"
        Copy-Item -Path (Join-Path $existingData '*') -Destination $stageData -Recurse -Force
    } else {
        $gh = Resolve-Tool $GhCommand 'gh' (Join-Path $env:LOCALAPPDATA 'MemoLexBuild\*\github-cli\bin\gh.exe')
        if (-not $gh) { throw '未找到离线词库 data 目录，且未找到 gh CLI 以下载词库数据。' }
        Write-Output '本机未找到离线词库目录，正在从最新正式版便携包提取 app/data ...'
        $metaJson = & $gh release view --repo SuperRaine/MemoLex --json tagName,assets
        if ($LASTEXITCODE -ne 0) { throw '读取 GitHub 最新正式版信息失败。' }
        $meta = $metaJson | ConvertFrom-Json
        $tag = $meta.tagName
        $zipAsset = $meta.assets | Where-Object { $_.name -like 'MemoLex-*-Windows-x64.zip' } | Select-Object -First 1
        if (-not $zipAsset) { throw "未在 $tag 中找到 Windows 便携包。" }
        & $gh release download $tag --repo SuperRaine/MemoLex --pattern $zipAsset.name --dir $stage
        if ($LASTEXITCODE -ne 0) { throw "下载 $($zipAsset.name) 失败。" }
        $zipPath = Join-Path $stage $zipAsset.name
        if ($zipAsset.digest -and $zipAsset.digest.StartsWith('sha256:')) {
            $expected = $zipAsset.digest.Substring(7).ToLowerInvariant()
            $actual = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
            if ($actual -ne $expected) { throw "下载的 $($zipAsset.name) 校验值不一致。" }
        }
        python -B -c @"
import pathlib, zipfile
src = pathlib.Path(r'$zipPath')
dst = pathlib.Path(r'$stageData')
prefix = 'MemoLex/app/data/'
with zipfile.ZipFile(src) as zf:
    for info in zf.infolist():
        if info.is_dir() or not info.filename.startswith(prefix):
            continue
        rel = pathlib.PurePosixPath(info.filename[len(prefix):])
        if rel.is_absolute() or '..' in rel.parts:
            raise RuntimeError('Unsafe archive entry: ' + info.filename)
        out = dst.joinpath(*rel.parts)
        out.parent.mkdir(parents=True, exist_ok=True)
        with zf.open(info) as fin, out.open('wb') as fout:
            fout.write(fin.read())
"@
        if ($LASTEXITCODE -ne 0 -or -not (Test-CompleteDataDir $stageData)) {
            throw '从便携包提取离线词库数据失败。'
        }
    }

    $payloadDir = Join-Path $stage 'MemoLex'
    $buildParams = @{
        DataDirectory   = $stageData
        DotnetCommand   = $dotnet
        OutputDirectory = $payloadDir
    }
    if ($DeepLKeyFile) { $buildParams['DeepLKeyFile'] = $DeepLKeyFile }

    Write-Output '正在构建最新未压缩便携版并执行离线冒烟校验...'
    & (Join-Path $PSScriptRoot 'build_release.ps1') @buildParams
    if ($LASTEXITCODE -ne 0) { throw '便携版构建失败。' }

    # Remove transient smoke-test output and any pdb files so deployed layout matches release manifest
    $smokeFile = Join-Path $payloadDir 'app\smoke-test.json'
    if (Test-Path -LiteralPath $smokeFile) { Remove-Item -LiteralPath $smokeFile -Force }
    Get-ChildItem -LiteralPath $payloadDir -Recurse -Filter '*.pdb' -File -ErrorAction SilentlyContinue | Remove-Item -Force

    # Stop any running MemoLex process located inside Destination
    $destPrefix = $dest.TrimEnd('\') + '\'
    $running = Get-Process -Name 'MemoLex' -ErrorAction SilentlyContinue | Where-Object {
        try { $_.Path -and $_.Path.StartsWith($destPrefix, [StringComparison]::OrdinalIgnoreCase) } catch { $false }
    }
    if ($running) {
        Write-Output '检测到目标目录中的墨墨搜词正在运行，正在关闭以便更新...'
        foreach ($proc in $running) {
            try { [void]$proc.CloseMainWindow() } catch {}
        }
        Start-Sleep -Milliseconds 1200
        foreach ($proc in $running) {
            if (-not $proc.HasExited) {
                try { Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue } catch {}
            }
        }
        Start-Sleep -Milliseconds 400
    }

    New-Item -ItemType Directory -Path $dest -Force | Out-Null

    # Clean old managed portable files/folders and any leftover portable zips in Destination
    foreach ($managed in @('MemoLex.exe', 'MemoLex.dll', 'Uninstall.exe', 'app')) {
        $oldPath = Join-Path $dest $managed
        if (Test-Path -LiteralPath $oldPath) {
            Remove-Item -LiteralPath $oldPath -Recurse -Force
        }
    }
    $nestedDir = Join-Path $dest 'MemoLex'
    if ((Test-Path -LiteralPath $nestedDir -PathType Container) -and (Test-Path -LiteralPath (Join-Path $nestedDir 'MemoLex.exe'))) {
        Remove-Item -LiteralPath $nestedDir -Recurse -Force
    }
    Get-ChildItem -LiteralPath $dest -File -ErrorAction SilentlyContinue | Where-Object {
        $_.Name -match '^MemoLex-(?:0|[1-9]\d*)\.(?:0|[1-9]\d*)\.(?:0|[1-9]\d*)-Windows-x64\.zip$'
    } | Remove-Item -Force

    foreach ($item in @('MemoLex.exe', 'MemoLex.dll', 'Uninstall.exe', 'app')) {
        Copy-Item -LiteralPath (Join-Path $payloadDir $item) -Destination (Join-Path $dest $item) -Recurse -Force
    }

    # Verify manifest integrity in final Destination
    $manifest = Get-Content -LiteralPath (Join-Path $dest 'app\package.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    foreach ($item in $manifest.Files) {
        $actual = (Get-FileHash -LiteralPath (Join-Path $dest $item.Path) -Algorithm SHA256).Hash
        if ($actual -ne $item.Sha256) { throw "目标便携文件校验失败：$($item.Path)" }
    }
    Write-Output "已校验目标便携目录：$($manifest.Files.Count) 个文件完整一致（版本 $($manifest.Version)）"

    Write-Output "未压缩便携版已部署到：$dest"
    Write-Output "直接运行：$(Join-Path $dest 'MemoLex.exe')"
} finally {
    if (Test-Path -LiteralPath $stage) {
        Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction SilentlyContinue
    }
    if (-not $KeepWinX64PublishCache) {
        $winCache = Join-Path $repo 'src\bin\Release\net8.0-windows\win-x64'
        if (Test-Path -LiteralPath $winCache) {
            Remove-Item -LiteralPath $winCache -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
}
