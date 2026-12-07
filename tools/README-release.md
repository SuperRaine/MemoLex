# 构建开箱即用发行包

需要 Windows x64、.NET 8 SDK、Python 3、WiX Toolset 5.0.2。构建工具仅用于开发，不需要安装在用户电脑。

1. 从已解压的便携包复制完整 `app/data` 文件夹到仓库根目录的 `data`，也可构建时通过 `-DataDirectory` 指定其路径。确认 `src/Bootstrapper` 中保留已校验的微软网页组件安装引导程序。
2. 执行 `powershell -File tools/build_release.ps1`，生成 `dist/MemoLex`。使用 Windows 自带的 .NET Framework 编译启动与卸载入口，将 .NET 8.0.34 和 WPF 运行组件合并到 `app/MemoLex.exe`。
3. 在仓库根目录执行 `dotnet tool install wix --version 5.0.2 --tool-path .tools/wix`，然后 `.tools/wix/wix.exe extension add WixToolset.UI.wixext/5.0.2`。
4. 按当前版本命名安装包。例如执行 `powershell -File installer/build.ps1 -PayloadDirectory dist/MemoLex -OutputFile dist/MemoLex-2.0.0-Windows-x64-Setup.msi -WixCommand .tools/wix/wix.exe`。
5. 执行 `python tools/package_portable.py dist/MemoLex dist/MemoLex-2.0.0-Windows-x64.zip`，生成同版本便携包。

安装包与便携包使用同一份文件。主目录仅保留 `MemoLex.exe`、`MemoLex.dll`、`Uninstall.exe` 和 `app` 文件夹。离线词库、助记及许可证均位于 `app`；运行组件首次启动时解压到 `%LOCALAPPDATA%/MemoLex/runtime`。

MSI 为当前 Windows 用户安装，默认目录为 `%LOCALAPPDATA%/Programs/MemoLex`。向导选择存放位置后自动创建 `MemoLex` 文件夹，桌面快捷方式可取消。两种版本均提供卸载入口，默认删除本机资料，开启「保留用户资料」可保留。正常升级始终保留资料。卸载按文件清单移除软件，保留目录中额外添加或已修改的文件。

默认使用电脑共享的网页运行环境，包内包含小型安装引导程序。若需要可选的完整网页引擎，把运行时放在 `webview2`，并在构建、MSI 验证中都传入 `-IncludeBrowserRuntime`，打包时传入 `--include-browser-runtime`。默认安装包和便携包使用相同的文件筛选规则，不包含整个 `webview2` 目录。

GitHub Releases 只上传软件包。Windows 提供 `.msi` 和 `-Windows-x64.zip`；Mac 只提供 `.dmg`。验证报告和校验清单不放入源码或发布附件。

每个发布页的「备用下载（GHFast）」列出该版本的实际附件，链接是在官方附件地址前加 `https://ghfast.top/`。

## 同步 GitHub、夸克和软件主页

从 2.0.0 开始，每次正式发布都产出三个软件包，版本只增加最后一位，如 2.0.1、2.0.2。未正式发布前的多轮改动直接合并到工作区，等到真正发布时再统一递增一次版本号并打包，不拆分成多个未发布版本；每次本地改完代码后可执行 `powershell -File tools/sync_local_portable.ps1`，直接将当前代码构建为**未压缩、可直接运行的便携版**（`MemoLex.exe`、`MemoLex.dll`、`Uninstall.exe` 与 `app/`）部署到本机 `F:\墨墨搜词` 随时体验（不生成 `.zip`、不递增版本号，并自动清理仓库临时构建缓存）。创建指向发布提交的 GitHub 草稿。可用 GitHub Actions 的「Build Windows release」和「Build macOS」从同一份已校验的离线数据构建三个附件并添加到草稿。

确认三个附件已上传，再打开软件主页的源码目录（`work/sites/memolex`）。使用发布电脑上已授权的夸克网盘官方工具：

```powershell
python tools/publish_release.py v2.0.0 --quark-cli <quark-drive.cjs路径> --site work/sites/memolex --packages dist
```

脚本会核对 GitHub 附件的 SHA-256，把文件同步到夸克「墨墨搜词 / 最新版 / 版本号」，再检查公开分享页里的三个包；同时自动把同一批已校验的软件包同步到 CNB.cool 公开镜像仓库（`SuperRaine/MemoLex`，令牌默认读取 `%LOCALAPPDATA%\MemoLexBuild\cnb.token` 或环境变量 `CNB_TOKEN`，支持 `--cnb-token-file` / `--skip-cnb`）并校验匿名直连下载。软件内置更新与离线翻译模型下载默认优先走 CNB 国内源，并支持官网通道（`https://memolex.de5.net/dl/*`）、GH-Proxy、GHFast 与 GitHub 官方自动回退。脚本用同一版本和分享链接生成主页的下载入口，公开 GitHub 发布后，将旧版本移入「历史版本」，自动把已校验的最新 Windows 便携包**直接解压同步**为未压缩便携版到本机 `F:\墨墨搜词`（自动清理旧 `.zip` 与旧目录，可通过 `--portable-export-dir` 调整或 `--no-portable-export` 跳过；也可单独运行 `python tools/publish_release.py v2.6.7 --export-portable-only` 补同步），随后自动清理本机 `dist/`、`work/release-*`、`work/packages-*` 及旧主页归档（保留 `work/sites/memolex`），不再留存本地版本备份；如仅需手动清理可运行 `python tools/publish_release.py --clean-only`，如需临时保留可加 `--keep-local-packages`。省略 `--packages` 时，脚本会下载到系统临时目录并在发布结束后自动删除。

把生成的主页部署到两个站点：主站 memolex.de5.net（Cloudflare Pages 项目 `memolex`，需已登录 wrangler）和备用站 memolex.kicp.fun（花生壳文件托管，需已登录 hsk-cli）：

```powershell
powershell -File tools/deploy_site.ps1 -Version 2.0.0
```

打开两个线上主页，确认版本号、三个 GitHub 下载入口和 `quark.html` 都指向这次发布，发布才算完成。

Windows 如使用可信的代码签名证书，在构建应用文件和 MSI 时传入同一个 `-SigningThumbprint`。若 Windows SDK 的 SignTool 未加入 PATH，另传 `-SignToolCommand` 指定其路径。脚本会添加时间戳并核验签名。

助记正文和升级匹配表在 `mnemonics`，随包复制到 `data`。

软件不内置任何翻译密钥。段落翻译默认使用「基础离线引擎」（Bergamot WebAssembly + Firefox 翻译模型，MPL-2.0）：打包脚本调用 `python tools/fetch_translation_assets.py --stage <data>` 下载并按 SHA-256 校验引擎与英译中模型，复制到 `data/translation`（缓存在 `.tools/translation-assets`）。中译英模型不随包，由软件首次使用时从 GitHub Release `translation-models-v1` 下载；更换模型时用 `--release-assets <目录>` 生成 `bergamot-*.gz`，上传到该 Release，并同步更新 `src/Services/OfflineTranslation.cs` 中的大小和哈希。本地测试下载可设置环境变量 `MEMOLEX_TRANSLATION_MODEL_BASE` 指向本机服务器。用户可在「设置 → 翻译」配置自己的在线翻译 API。

## 合并内置词库

从原版的完整 `app/data` 准备合并后的数据。输出目录须为新目录。

```powershell
dotnet run --project tools/MergeDictionary -c Release -- <原词库目录> <优先词库文件> <合并词库目录>
```

同名词条采用优先词库的简明释义，保留原词库的音标、词形和词频。Windows 和 Mac 打包时都会再应用 `tools/MergeDictionary/senses.tsv`，补充缺少的词性及义项，并重建中文反查索引。可重复使用已经补充过的词库。Windows 构建将合并目录传给 `-DataDirectory`。Mac 构建将包含合并后 `data` 与 `ThirdParty` 的 `app` 目录传给 `MEMOLEX_DATA_ROOT`。

## Mac

在安装了 Xcode Command Line Tools、Swift 5.9 以上及 .NET 8 SDK 的 Mac 上，执行 `bash macos/build.sh`。脚本从固定版本便携包取得并校验离线数据，生成包含 Apple Silicon 和 Intel 组件的 `MemoLex.app` 和 DMG，并生成供构建校验使用的内部 ZIP；发布时只上传 DMG。也可用 `MEMOLEX_DATA_ROOT` 指定已有的 `app` 数据目录，用 `MEMOLEX_OUTPUT` 指定空的输出目录。

原生界面在 `macos/Sources`，查词与云端接口复用 `src/Core` 和 `src/Services`，由私有管道通信。GitHub Actions 的「Build macOS」可传入 Windows 便携包附件的 ID 和 SHA-256，从同一份离线数据构建 Mac 安装包。默认进行本机签名，Apple 开发者签名与公证需要维护者自己的证书。
