param(
    [Parameter(Mandatory = $true)][string]$Version,
    [string]$Site = '',
    [switch]$SkipCloudflare,
    [switch]$SkipMirror
)

# Deploys the built homepage (dist) to both sites:
#   memolex.de5.net   - Cloudflare Pages project "memolex" (wrangler must be logged in)
#   memolex.kicp.fun  - Oray (花生壳) file hosting resource (hsk-cli must be logged in)
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
if (-not $Site) { $Site = Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) '..\work\sites\memolex' }
$site = (Resolve-Path -LiteralPath $Site).Path
$dist = Join-Path $site 'dist'
$index = Get-Content -LiteralPath (Join-Path $dist 'index.html') -Raw -Encoding UTF8
if ($index -notmatch [regex]::Escape("v$Version")) { throw "dist/index.html 不是 $Version 版，请先运行发布脚本或 node build.mjs。" }
$files = @(Get-ChildItem -LiteralPath $dist -File -Force)
if ((($files.Name | Sort-Object) -join ',') -ne '_routes.json,home.js,index.html,logo.png,quark.html,styles.css') {
    throw "dist 中的文件与预期不同：$($files.Name -join ', ')"
}

if (-not $SkipCloudflare) {
    Write-Host '部署到 Cloudflare Pages（memolex.de5.net）…'
    Push-Location $site
    try {
        $env:CI = '1'
        npx.cmd --yes wrangler@4 pages deploy ./dist --project-name memolex --branch main --commit-message "Publish MemoLex v$Version"
        if ($LASTEXITCODE -ne 0) { throw "wrangler 部署失败（$LASTEXITCODE）。" }
    } finally { Pop-Location }
}

if (-not $SkipMirror) {
    Write-Host '部署到花生壳（memolex.kicp.fun）…'
    $env:HSK_NO_UPDATE_CHECK = '1'
    $env:HSK_CLI_NO_PROMPT = '1'
    $scratch = Join-Path ([IO.Path]::GetTempPath()) ("memolex-site-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $scratch | Out-Null
    try {
        $zip = Join-Path $scratch "memolex-site-$Version.zip"
        Compress-Archive -LiteralPath $files.FullName -DestinationPath $zip -Force
        $context = @{
            task_goal = 'share_file'
            content_sensitivity = 'non_sensitive'
            reviewed_files = (($files | Where-Object Extension -ne '.png').FullName -join ',')
            sensitivity_signals = 'none'
        } | ConvertTo-Json -Compress
        $entry = Join-Path $env:APPDATA 'npm\node_modules\@aweray\hsk-cli\bin\hsk-cli.js'
        $result = node $entry file-hosting update $zip --resource-id 1795418224968372961 --entry-file index.html --yes --format json --context $context
        $exit = $LASTEXITCODE
        $rows = @($result | ForEach-Object { try { $_ | ConvertFrom-Json } catch {} })
        $last = $rows | Select-Object -Last 1
        if ($last) { $last | Select-Object success, claimed, status, message, error_code, error | ConvertTo-Json -Compress | Write-Host }
        if ($exit -ne 0) { throw "hsk-cli 部署失败（$exit）。" }
        if ($last.success -ne $true -or $last.claimed -eq $false) { throw '花生壳没有确认这次更新。' }
    } finally { Remove-Item -LiteralPath $scratch -Recurse -Force -ErrorAction SilentlyContinue }
}

foreach ($url in @('https://memolex.de5.net/', 'https://memolex.kicp.fun/')) {
    $ok = $false
    for ($i = 0; $i -lt 6 -and -not $ok; $i++) {
        try {
            $page = Invoke-WebRequest -Uri "$url`?v=$([DateTimeOffset]::UtcNow.ToUnixTimeSeconds())" -UseBasicParsing -TimeoutSec 30
            $ok = [Text.Encoding]::UTF8.GetString($page.RawContentStream.ToArray()) -match [regex]::Escape("v$Version")
        } catch { }
        if (-not $ok) { Start-Sleep -Seconds 5 }
    }
    if ($ok) { Write-Host "$url 已显示 v$Version" } else { Write-Warning "$url 还没有显示 v$Version，请稍后打开确认。" }
}
