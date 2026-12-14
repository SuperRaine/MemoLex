"""Sync the release packages to Quark and prepare the matching Sites update."""

import argparse
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
import time
import zipfile
from pathlib import Path, PurePosixPath


REPOSITORY = "SuperRaine/MemoLex"
CNB_REPOSITORY = "SuperRaine/MemoLex"
DEFAULT_CNB_TOKEN_FILE = Path(os.environ.get("LOCALAPPDATA", "")) / "MemoLexBuild" / "cnb.token"
QUARK_FOLDER = "墨墨搜词"
QUARK_LATEST = "最新版"
QUARK_HISTORY = "历史版本"
HOMEPAGE = "https://memolex.de5.net/"
SHARE_URL = re.compile(r"https://pan\.quark\.cn/s/[A-Za-z0-9_-]+/?")
VERSION_TAG = re.compile(r"v(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)")
DEFAULT_PORTABLE_EXPORT_DIR = Path(r"F:\墨墨搜词")
PORTABLE_PACKAGE_NAME = re.compile(r"MemoLex-(?:0|[1-9]\d*)\.(?:0|[1-9]\d*)\.(?:0|[1-9]\d*)-Windows-x64\.zip")


def run(command, *, directory=None, timeout=600):
    return subprocess.run(command, cwd=directory, capture_output=True, encoding="utf-8-sig",
                          errors="replace", timeout=timeout)


def github(executable, arguments):
    result = run([executable, "release", *arguments, "--repo", REPOSITORY])
    if result.returncode:
        raise RuntimeError(f"GitHub {arguments[0]} 失败（退出码 {result.returncode}）。")
    return result.stdout


def release_snapshot(executable, tag, expected_names):
    release = json.loads(github(executable, ["view", tag, "--json", "tagName,targetCommitish,isDraft,isPrerelease,assets,body"]))
    if release["tagName"] != tag or release["isPrerelease"]:
        raise RuntimeError("请指定正式版本的发布草稿。")
    assets = release["assets"]
    if sorted(asset["name"] for asset in assets) != sorted(expected_names):
        raise RuntimeError("发布页应包含 Windows 安装版、Windows 便携版和 macOS 安装包。")
    for asset in assets:
        if asset["state"] != "uploaded" or asset["size"] <= 0 or not re.fullmatch(r"sha256:[0-9a-f]{64}", asset.get("digest") or ""):
            raise RuntimeError(f"附件「{asset['name']}」尚未上传完成或缺少校验值。")
    return release, {asset["name"]: (asset["size"], asset["digest"][7:]) for asset in assets}


def check_release_sequence(executable, tag, *, minor_release=False, major_release=False):
    latest = json.loads(github(executable, ["view", "--json", "tagName,isDraft,isPrerelease"]))
    previous = VERSION_TAG.fullmatch(latest.get("tagName", ""))
    if previous is None or latest["isDraft"] or latest["isPrerelease"]:
        raise RuntimeError("无法确认上一版正式发布的版本号。")
    major, minor, patch = map(int, previous.groups())
    next_tag = "v2.0.0" if previous[0] == "v1.20.0" else f"v{major}.{minor}.{patch + 1}"
    expected = f"v{major + 1}.0.0" if major_release else (f"v{major}.{minor + 1}.0" if minor_release else next_tag)
    if tag not in (previous[0], expected):
        raise RuntimeError(f"下一个正式版本应为 {expected}。当前版本可重新运行以补齐同步。")


def matches(path, asset):
    size, expected = asset
    if not path.is_file() or path.stat().st_size != size:
        return False
    digest = hashlib.sha256()
    with path.open("rb") as file:
        for chunk in iter(lambda: file.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest() == expected


class QuarkDrive:
    def __init__(self, cli, node, scratch):
        self.cli = cli
        self.node = node
        self.scratch = scratch

    def call(self, *arguments):
        process = run([self.node, str(self.cli), *arguments], directory=self.cli.parent.parent)
        rows = []
        for line in process.stdout.splitlines():
            try:
                row = json.loads(line)
            except json.JSONDecodeError:
                continue
            if isinstance(row, dict):
                rows.append(row)
        result = next((row for row in reversed(rows) if row.get("type") == "result"), {})
        if process.returncode or result.get("code") != 0:
            code = result.get("code", process.returncode)
            if code in (-103, -1408):
                raise RuntimeError("请在发布电脑完成夸克授权后重试。")
            if code == 23018:
                raise RuntimeError("夸克的接口下载大小限制挡住了同名文件校验，请使用原发布电脑重新同步。")
            raise RuntimeError(f"夸克 {arguments[0]} 失败（{code}）。")
        return result.get("data") or {}, rows

    def folder(self, name, parent):
        data, _ = self.call("create-folder", "--dir-path", name, "--parent-fid", parent)
        if not isinstance(data.get("fid"), str) or not data["fid"]:
            raise RuntimeError(f"未能确认夸克文件夹「{name}」。")
        return data["fid"]

    def contents(self, folder):
        data, _ = self.call("browse", "--parent-fid", folder, "--all", "--task-dir", str(self.scratch))
        path = Path(data["file_path"]).resolve(strict=True)
        if data.get("hasMore") or not path.is_relative_to(self.scratch):
            raise RuntimeError("夸克未返回完整的版本目录。")
        with path.open(encoding="utf-8-sig") as file:
            return [json.loads(line) for line in file if line.strip()]

    def move_folders(self, entries, destination):
        if not entries:
            return
        self.call("move", *(item["fid"] for item in entries), "--target-fid", destination)
        expected = {item["filename"]: quark_id(item["fid"]) for item in entries}
        for attempt in range(4):
            if attempt:
                time.sleep(1)
            found = {item["filename"]: quark_id(item["fid"]) for item in self.contents(destination)
                     if str(item.get("file_type")) == "0"}
            if all(found.get(name) == fid for name, fid in expected.items()):
                return
        raise RuntimeError("未能确认夸克目录移动结果，请检查文件夹后重试。")

    def upload(self, path, folder, size):
        data, rows = self.call("upload", str(path), "--parent-fid", folder)
        files = [row.get("data", {}) for row in rows if row.get("type") == "list" and row.get("code") == 0]
        if len(files) != 1 or data.get("successCount") != 1:
            raise RuntimeError(f"夸克未确认收到「{path.name}」。")
        file = files[0]
        if file.get("fileName") != path.name or file.get("fileSize") != size or not file.get("fileId"):
            raise RuntimeError(f"夸克收到的文件与「{path.name}」不一致。")

    def uploaded_item(self, folder, name):
        for attempt in range(3):
            if attempt:
                time.sleep(1)
            item = matching_items(self.contents(folder), name)
            if item is not None:
                return item
        raise RuntimeError(f"夸克版本目录尚未显示「{name}」，请重试。")

    def check_existing(self, item, name, asset):
        # Existing copies may have been placed manually or left by an interrupted release.
        with tempfile.TemporaryDirectory(dir=self.scratch) as directory:
            self.call("download", "--fid", item["fid"], "--output-dir", directory)
            if not matches(Path(directory) / name, asset):
                raise RuntimeError(f"夸克现有文件「{name}」与 GitHub 附件的校验值不同。")

    def share(self, folder, version):
        data, _ = self.call("share", folder, "--title", f"{QUARK_FOLDER} {version}", "--url-type", "1", "--expired-type", "1")
        url = data.get("share_url", "")
        if not SHARE_URL.fullmatch(url):
            raise RuntimeError("夸克未返回可公开访问的下载链接。")
        return url

    def verify_share(self, url, version, assets):
        if not SHARE_URL.fullmatch(url):
            raise RuntimeError("夸克分享链接格式不正确。")
        data, _ = self.call("share-detail", "--url", url)
        items = data["files"]
        if len(items) == 1 and items[0].get("filename") == version and str(items[0].get("file_type")) == "0":
            data, _ = self.call("share-detail", "--url", url, "--pdir-fid", items[0]["fid"])
            items = data["files"]
        if len(items) != len(assets) or any(str(item.get("file_type")) != "1" for item in items):
            raise RuntimeError("夸克分享目录应只包含该版本的三个软件包。")
        if {item["filename"]: item["size"] for item in items} != {name: asset[0] for name, asset in assets.items()}:
            raise RuntimeError("夸克分享页上的文件与 GitHub 附件不一致。")


def matching_items(items, name):
    found = [item for item in items if item.get("filename") == name]
    if len(found) > 1:
        raise RuntimeError(f"夸克版本目录有多个同名项「{name}」。")
    return found[0] if found else None


def quark_id(value):
    return value.rsplit("|", 1)[-1]


def quark_release_directories(quark, version):
    root = quark.folder(QUARK_FOLDER, "0")
    latest = quark.folder(QUARK_LATEST, root)
    history = quark.folder(QUARK_HISTORY, root)
    locations = [(parent, matching_items(quark.contents(parent), version))
                 for parent in (latest, root, history)]
    existing = [(parent, item) for parent, item in locations if item is not None]
    if not existing:
        return root, latest, history, quark.folder(version, latest)
    if len(existing) != 1 or str(existing[0][1].get("file_type")) != "0":
        raise RuntimeError(f"请检查夸克上的 {version} 目录，找到同名项。")
    parent, item = existing[0]
    if parent != latest:
        quark.move_folders([item], latest)
    return root, latest, history, quark.folder(version, latest)


def version_key(name):
    match = VERSION_TAG.fullmatch("v" + name)
    return tuple(map(int, match.groups())) if match else None


def archive_quark_versions(quark, root, latest, history, version):
    current = version_key(version)
    older = []
    history_names = {item["filename"] for item in quark.contents(history)}
    for parent in (root, latest):
        for item in quark.contents(parent):
            key = version_key(item["filename"])
            if str(item.get("file_type")) != "0" or key is None or key >= current:
                continue
            if item["filename"] in history_names:
                raise RuntimeError(f"夸克「历史版本」已有同名目录 {item['filename']}，请核对后重试。")
            older.append(item)
            history_names.add(item["filename"])
    quark.move_folders(older, history)
    return [item["filename"] for item in older]


def file_receipt(item, name, asset):
    if not item or str(item.get("file_type")) != "1" or item.get("size") != asset[0] or not item.get("fid"):
        raise RuntimeError(f"夸克版本目录中的「{name}」尚未通过核对。")
    # The listing's prefix changes on each request. The final component identifies the file.
    return {"fid": quark_id(item["fid"]), "updated_at": item.get("updated_at"), "sha256": asset[1]}


def load_receipts(path, folder):
    if path.is_file():
        saved = json.loads(path.read_text(encoding="utf-8"))
        if saved.get("folder") == folder:
            return saved["files"], saved.get("share_url", "")
    return {}, ""


def write_json(path, value):
    path.parent.mkdir(exist_ok=True)
    with tempfile.NamedTemporaryFile(mode="w", encoding="utf-8", dir=path.parent, delete=False, newline="\n") as file:
        json.dump(value, file, ensure_ascii=False, indent=2)
        file.write("\n")
    Path(file.name).replace(path)


def site_release_notes(body):
    notes = []
    for line in body.splitlines():
        line = line.strip()
        if re.match(r"^#{1,6}\s*(?:备用下载|下载|安装方式)", line):
            break
        if not line or line.startswith(("#", "[", "```", ">")):
            continue
        line = re.sub(r"^(?:[-*+]\s+|\d+\.\s+)", "", line)
        line = re.sub(r"\[([^\]]+)\]\([^)]+\)", r"\1", line)
        line = line.replace("**", "").replace("`", "")
        if line:
            notes.append(line)
    return notes


def prepare_site(site, node, version, share_url, release_body, assets=None):
    metadata_path = site / "release.json"
    metadata = json.loads(metadata_path.read_text(encoding="utf-8-sig"))
    previous = metadata["version"]
    archive = set(metadata.get("archiveVersions", []))
    if (2, 0, 0) <= version_key(previous) < version_key(version):
        archive.add(previous)
    packages_meta = {}
    if assets:
        suffix_map = {
            "Windows-x64-Setup.msi": "windows",
            "Windows-x64.zip": "windows-zip",
            "macOS-universal.dmg": "macos",
        }
        for name, (size, sha256) in assets.items():
            for suffix, key in suffix_map.items():
                if name.endswith(suffix):
                    packages_meta[key] = {"name": name, "size": size, "sha256": sha256}
                    break
    metadata.update(version=version, quarkUrl=share_url,
                    archiveVersions=sorted(archive, key=version_key, reverse=True))
    if packages_meta:
        metadata["packages"] = packages_meta
    write_json(metadata_path, metadata)
    notes_path = site / "release-notes.json"
    if notes_path.is_file():
        all_notes = json.loads(notes_path.read_text(encoding="utf-8-sig"))
        notes = site_release_notes(release_body)
        if notes:
            all_notes[version] = notes
            write_json(notes_path, all_notes)
    result = run([node, "build.mjs"], directory=site)
    if result.returncode:
        raise RuntimeError("软件主页生成失败，请检查 Sites 源码后重试。\n" + result.stderr)


def _path_size_bytes(path: Path) -> int:
    if not path.exists():
        return 0
    if path.is_file() or path.is_symlink():
        try:
            return path.stat().st_size
        except OSError:
            return 0
    total = 0
    for child in path.rglob("*"):
        if child.is_file() and not child.is_symlink():
            try:
                total += child.stat().st_size
            except OSError:
                pass
    return total


def cleanup_local_release_artifacts(repo_root: Path, packages_dir: Path | None = None) -> tuple[int, int]:
    """Remove local release packages/backups after publishing; never touch work/sites/memolex."""
    repo_root = repo_root.resolve()
    work_dir = repo_root / "work"
    sites_dir = work_dir / "sites"
    protected_site = (sites_dir / "memolex").resolve()
    targets: list[Path] = []
    seen: set[Path] = set()

    def add_target(candidate: Path):
        resolved = candidate.resolve()
        if resolved in seen or not resolved.exists():
            return
        if resolved in (repo_root, work_dir, sites_dir, protected_site):
            return
        if protected_site == resolved or protected_site.is_relative_to(resolved):
            return
        seen.add(resolved)
        targets.append(resolved)

    add_target(repo_root / "dist")
    add_target(repo_root / "src" / "bin" / "Release" / "net8.0-windows" / "win-x64")

    if work_dir.is_dir():
        for entry in work_dir.iterdir():
            if entry.name.startswith(("release-", "packages-")):
                add_target(entry)

    if sites_dir.is_dir():
        for entry in sites_dir.iterdir():
            if entry.is_file() and entry.suffix.lower() in (".tar", ".zip", ".gz"):
                add_target(entry)

    if packages_dir is not None:
        resolved_pkg = packages_dir.resolve()
        if resolved_pkg.is_relative_to(work_dir) or resolved_pkg.is_relative_to(repo_root / "dist"):
            add_target(resolved_pkg)

    removed = 0
    freed_bytes = 0
    for target in targets:
        size = _path_size_bytes(target)
        try:
            if target.is_dir() and not target.is_symlink():
                shutil.rmtree(target)
            else:
                target.unlink()
            removed += 1
            freed_bytes += size
        except OSError:
            pass
    return removed, freed_bytes


PORTABLE_SOURCE_MARKER = ".memolex-release-zip.sha256"


def _portable_dir_matches(destination_dir: Path, version: str, release_sha: str | None = None) -> bool:
    # A local build of the same version has a self-consistent manifest too, so when the release zip is known
    # also require the marker written by the last export from that exact zip.
    if release_sha is not None:
        marker = destination_dir / PORTABLE_SOURCE_MARKER
        try:
            if marker.read_text(encoding="utf-8").strip().lower() != release_sha.lower():
                return False
        except OSError:
            return False
    manifest_path = destination_dir / "app" / "package.json"
    if not manifest_path.is_file():
        return False
    try:
        manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError):
        return False
    if manifest.get("Version") != version or not isinstance(manifest.get("Files"), list):
        return False
    for entry in manifest["Files"]:
        rel = entry.get("Path")
        expected_sha = entry.get("Sha256")
        if not rel or not expected_sha:
            return False
        file_path = destination_dir / Path(*PurePosixPath(rel).parts)
        if not file_path.is_file():
            return False
        digest = hashlib.sha256()
        with file_path.open("rb") as handle:
            for chunk in iter(lambda: handle.read(1024 * 1024), b""):
                digest.update(chunk)
        if digest.hexdigest() != expected_sha:
            return False
    return True


def _prune_legacy_portable_items(destination_dir: Path) -> list[str]:
    removed: list[str] = []
    if not destination_dir.is_dir():
        return removed
    for entry in sorted(destination_dir.iterdir(), key=lambda item: item.name):
        if entry.is_file() and PORTABLE_PACKAGE_NAME.fullmatch(entry.name):
            entry.unlink()
            removed.append(entry.name)
    nested = destination_dir / "MemoLex"
    if nested.is_dir() and (nested / "MemoLex.exe").is_file():
        shutil.rmtree(nested)
        removed.append("MemoLex/")
    return removed


def export_portable_package(
    source_zip: Path,
    destination_dir: Path,
    version: str,
    asset: tuple[int, str],
) -> tuple[Path, list[str]]:
    """Extract the verified Windows portable zip (uncompressed) into destination_dir and prune old zips."""
    destination_dir.mkdir(parents=True, exist_ok=True)
    if _portable_dir_matches(destination_dir, version, asset[1]):
        removed = _prune_legacy_portable_items(destination_dir)
        return destination_dir, removed

    if not matches(source_zip, asset):
        raise RuntimeError(f"便携包源文件「{source_zip.name}」校验失败，未导出到 {destination_dir}。")

    staging = Path(tempfile.mkdtemp(prefix=f".staging-MemoLex-{version}-", dir=destination_dir))
    backup = None
    preserve_backup = False
    try:
        with zipfile.ZipFile(source_zip) as archive:
            for info in archive.infolist():
                if info.is_dir():
                    continue
                raw = info.filename.replace("\\", "/")
                if raw.startswith("MemoLex/"):
                    raw = raw[len("MemoLex/"):]
                rel = PurePosixPath(raw)
                if not rel.parts or rel.is_absolute() or ".." in rel.parts or ":" in raw:
                    raise RuntimeError(f"便携包包含异常路径：{info.filename}")
                out_path = staging.joinpath(*rel.parts)
                out_path.parent.mkdir(parents=True, exist_ok=True)
                with archive.open(info) as src, out_path.open("wb") as dst:
                    shutil.copyfileobj(src, dst, length=1024 * 1024)

        if not _portable_dir_matches(staging, version):
            raise RuntimeError(f"便携包解压到「{destination_dir}」后清单校验失败。")

        managed = ("MemoLex.exe", "MemoLex.dll", "Uninstall.exe", "app")
        backup = Path(tempfile.mkdtemp(prefix=".backup-MemoLex-", dir=destination_dir))
        moved_to_backup: list[str] = []
        installed: list[str] = []
        try:
            for name in managed:
                current = destination_dir / name
                if current.exists():
                    current.replace(backup / name)
                    moved_to_backup.append(name)
            for name in managed:
                (staging / name).replace(destination_dir / name)
                installed.append(name)
        except OSError as exc:
            try:
                for name in reversed(installed):
                    (destination_dir / name).replace(staging / name)
                for name in reversed(moved_to_backup):
                    (backup / name).replace(destination_dir / name)
            except OSError as restore_error:
                preserve_backup = True
                raise RuntimeError(f"无法恢复便携目录 {destination_dir}，旧文件保存在 {backup}：{restore_error}") from restore_error
            raise RuntimeError(f"无法更新便携目录 {destination_dir}（若墨墨搜词正在运行请先关闭后重试）：{exc}") from exc

        (destination_dir / PORTABLE_SOURCE_MARKER).write_text(asset[1].lower() + "\n", encoding="utf-8")
        removed = _prune_legacy_portable_items(destination_dir)
        return destination_dir, removed
    finally:
        if staging.exists():
            shutil.rmtree(staging, ignore_errors=True)
        if backup is not None and backup.exists() and not preserve_backup:
            shutil.rmtree(backup, ignore_errors=True)


def sync_portable_to_dir(
    gh_executable: str,
    tag: str,
    version: str,
    portable_asset: tuple[int, str],
    export_dir: Path,
    scratch: Path,
    packages_dir: Path | None = None,
    *,
    strict_missing_drive: bool = False,
) -> tuple[Path | None, list[str]]:
    drive_ok = export_dir.exists() or (not export_dir.is_absolute()) or (bool(export_dir.anchor) and Path(export_dir.anchor).exists())
    if not drive_ok:
        if strict_missing_drive:
            raise RuntimeError(f"便携包导出目录不可用：{export_dir}")
        print(f"提示：未检测到 {export_dir} 所在磁盘，已跳过本地便携版导出。", flush=True)
        return None, []
    if _portable_dir_matches(export_dir, version, portable_asset[1]):
        removed = _prune_legacy_portable_items(export_dir)
        return export_dir, removed
    portable_name = f"MemoLex-{version}-Windows-x64.zip"
    candidates = []
    if packages_dir is not None:
        candidates.append(packages_dir / portable_name)
    candidates.append(scratch / portable_name)
    source_zip = next((candidate for candidate in candidates if matches(candidate, portable_asset)), None)
    if source_zip is None:
        source_zip = scratch / portable_name
        print(f"下载便携包用于解压同步 {portable_name}", flush=True)
        github(gh_executable, ["download", tag, "--pattern", portable_name, "--dir", str(scratch)])
        if not matches(source_zip, portable_asset):
            raise RuntimeError(f"便携包「{portable_name}」与 GitHub 提供的校验值不同。")
    return export_portable_package(source_zip, export_dir, version, portable_asset)


def sync_cnb_release(args, tag, version, release_body, assets, scratch):
    if args.skip_cnb:
        print("已按参数跳过 CNB.cool 国内镜像同步。", flush=True)
        return
    tools_dir = str(Path(__file__).resolve().parent)
    if tools_dir not in sys.path:
        sys.path.insert(0, tools_dir)
    import cnb_release

    token_file = args.cnb_token_file if args.cnb_token_file and args.cnb_token_file.is_file() else None
    try:
        token = cnb_release.read_token(str(token_file) if token_file else None)
    except SystemExit as err:
        raise RuntimeError(f"{err}（如本次不需要同步 CNB.cool，可加 --skip-cnb）") from None

    client = cnb_release.CnbClient(args.cnb_repo, token)
    existing_release = client.get_release_by_tag(tag)
    existing_assets = {item.get("name"): item.get("size") for item in (existing_release or {}).get("assets", [])}

    to_upload = []
    for name, asset in assets.items():
        url = client.download_url(tag, name)
        if existing_assets.get(name) == asset[0]:
            try:
                cnb_release.verify_anonymous_download(url, asset[0])
                print(f"CNB.cool 已存在且校验通过：{name}", flush=True)
                continue
            except RuntimeError:
                pass
        path = args.packages / name if args.packages else scratch / name
        if not matches(path, asset):
            path = scratch / name
            if not matches(path, asset):
                print(f"下载 GitHub 附件用于同步 CNB.cool：{name}", flush=True)
                github(args.gh, ["download", tag, "--pattern", name, "--dir", str(scratch)])
        if not matches(path, asset):
            raise RuntimeError(f"附件「{name}」与 GitHub 提供的校验值不同，未上传到 CNB.cool。")
        to_upload.append(path.resolve())

    if to_upload:
        print(f"同步 {len(to_upload)} 个软件包到 CNB.cool（{args.cnb_repo} {tag}）...", flush=True)
        results = cnb_release.sync_release(
            args.cnb_repo,
            token,
            tag=tag,
            title=f"墨墨搜词 {tag}",
            files=to_upload,
            body=release_body or "",
            make_latest="true",
        )
        for item in results:
            probe = item["probe"]
            print(f"已同步 CNB.cool：{item['name']}（HTTP {probe['status']} · {probe['final_host']}）", flush=True)
    print(f"已核对 CNB.cool 国内镜像：https://cnb.cool/{args.cnb_repo}/-/releases/tag/{tag}", flush=True)


def export_portable_only(args):
    tag = args.tag if args.tag.startswith("v") else "v" + args.tag
    if not VERSION_TAG.fullmatch(tag):
        raise RuntimeError("请输入形如 v2.0.0 的版本号。")
    version = tag[1:]
    prefix = f"MemoLex-{version}"
    names = [f"{prefix}-Windows-x64-Setup.msi", f"{prefix}-Windows-x64.zip", f"{prefix}-macOS-universal.dmg"]
    _, assets = release_snapshot(args.gh, tag, names)
    portable_name = f"{prefix}-Windows-x64.zip"
    with tempfile.TemporaryDirectory(prefix="MemoLex-portable-") as directory:
        scratch = Path(directory).resolve()
        exported_path, removed_old = sync_portable_to_dir(
            args.gh, tag, version, assets[portable_name], args.portable_export_dir, scratch, args.packages,
            strict_missing_drive=True,
        )
    extra = f"，已清理旧残留：{'、'.join(removed_old)}" if removed_old else ""
    print(f"已将未压缩便携版同步到 {exported_path}{extra}。")


def publish(args):
    tag = args.tag if args.tag.startswith("v") else "v" + args.tag
    if not VERSION_TAG.fullmatch(tag):
        raise RuntimeError("请输入形如 v2.0.0 的版本号。")
    site = args.site.resolve(strict=True)
    if not (site / "wrangler.jsonc").is_file() or not (site / "build.mjs").is_file():
        raise RuntimeError("请指定墨墨搜词的网站源码目录。")
    check_release_sequence(args.gh, tag, minor_release=args.minor_release, major_release=args.major_release)
    version = tag[1:]
    prefix = f"MemoLex-{version}"
    names = [f"{prefix}-Windows-x64-Setup.msi", f"{prefix}-Windows-x64.zip", f"{prefix}-macOS-universal.dmg"]
    release, assets = release_snapshot(args.gh, tag, names)
    with tempfile.TemporaryDirectory(prefix="MemoLex-publish-") as directory:
        scratch = Path(directory).resolve()
        quark = QuarkDrive(Path(args.quark_cli).resolve(strict=True), args.node, scratch)
        root, latest, history, folder = quark_release_directories(quark, version)
        receipt_path = quark.cli.parent.parent / "memolex-release-sync" / f"{tag}.json"
        receipts, share_url = load_receipts(receipt_path, folder)
        initial = quark.contents(folder)
        verified = {}
        for name, asset in assets.items():
            existing = matching_items(initial, name)
            if existing is not None:
                receipt = file_receipt(existing, name, asset)
                if receipt != receipts.get(name):
                    print(f"核对夸克上的 {name}", flush=True)
                    quark.check_existing(existing, name, asset)
            else:
                path = args.packages / name if args.packages else scratch / name
                if not matches(path, asset):
                    path = scratch / name
                    print(f"下载 GitHub 附件 {name}", flush=True)
                    github(args.gh, ["download", tag, "--pattern", name, "--dir", str(scratch)])
                if not matches(path, asset):
                    raise RuntimeError(f"附件「{name}」与 GitHub 提供的校验值不同。")
                print(f"同步到夸克 {name}", flush=True)
                quark.upload(path.resolve(), folder, asset[0])
                receipt = file_receipt(quark.uploaded_item(folder, name), name, asset)
            verified[name] = receipts[name] = receipt
            write_json(receipt_path, {"folder": folder, "files": receipts, "share_url": share_url})

        final = quark.contents(folder)
        if len(final) != len(assets):
            raise RuntimeError(f"请检查夸克的 {version} 目录，分享目录应只包含三个软件包。")
        for name, receipt in verified.items():
            if file_receipt(matching_items(final, name), name, assets[name]) != receipt:
                raise RuntimeError(f"夸克版本目录的「{name}」在同步期间发生了变更，请重试。")
        if not share_url:
            share_url = quark.share(folder, version)
            write_json(receipt_path, {"folder": folder, "files": receipts, "share_url": share_url})
        quark.verify_share(share_url, version, assets)
        print(f"已核对夸克「{QUARK_FOLDER}/{QUARK_LATEST}/{version}」的三个软件包和公开链接。", flush=True)

        sync_cnb_release(args, tag, version, release["body"], assets, scratch)

        prepare_site(site, args.node, version, share_url, release["body"], assets)
        current, current_assets = release_snapshot(args.gh, tag, names)
        if current_assets != assets or current["targetCommitish"] != release["targetCommitish"]:
            raise RuntimeError("同步期间 GitHub 附件或发布提交有变更，请重新运行。")
        if current["isDraft"]:
            check_release_sequence(args.gh, tag, minor_release=args.minor_release, major_release=args.major_release)
            notes = scratch / "notes.md"
            notes.write_text(current["body"].rstrip()
                + f"\n\n[夸克网盘下载]({share_url}) · [软件主页]({HOMEPAGE})\n", encoding="utf-8")
            github(args.gh, ["edit", tag, "--draft=false", "--latest", "--notes-file", str(notes)])
            if release_snapshot(args.gh, tag, names)[0]["isDraft"]:
                raise RuntimeError("GitHub 发布页仍为草稿，请检查后重试。")
        archived = archive_quark_versions(quark, root, latest, history, version)
        if archived:
            print(f"已将 {len(archived)} 个旧版本移入「{QUARK_HISTORY}」。", flush=True)
        if not args.no_portable_export and args.portable_export_dir is not None:
            portable_name = f"{prefix}-Windows-x64.zip"
            strict_drive = args.portable_export_dir != DEFAULT_PORTABLE_EXPORT_DIR
            exported_path, removed_old = sync_portable_to_dir(
                args.gh, tag, version, assets[portable_name], args.portable_export_dir, scratch, args.packages,
                strict_missing_drive=strict_drive,
            )
            if exported_path is not None:
                extra = f"，已清理旧版：{'、'.join(removed_old)}" if removed_old else ""
                print(f"已同步便携包到 {exported_path}{extra}。", flush=True)
    if not args.keep_local_packages:
        repo_root = Path(__file__).resolve().parent.parent
        removed, freed_bytes = cleanup_local_release_artifacts(repo_root, args.packages)
        if removed:
            print(f"已自动清理 {removed} 项本地发布残留，释放 {freed_bytes / (1024 * 1024):.1f} MB。", flush=True)
    print(f"软件主页已生成 {version} 的下载入口，请把 dist 部署到 Cloudflare Pages（memolex.de5.net）和花生壳（memolex.kicp.fun）。")
    print(f"https://github.com/{REPOSITORY}/releases/tag/{tag}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("tag", nargs="?", help="正式版本，例如 v2.0.0")
    parser.add_argument("--minor-release", action="store_true", help="发布明确指定的下一个次版本，例如从 v2.0.6 升到 v2.1.0")
    parser.add_argument("--major-release", action="store_true", help="发布明确指定的下一个主版本，例如从 v2.7.1 升到 v3.0.0")
    parser.add_argument("--quark-cli", help="已授权的夸克官方 quark-drive.cjs 路径")
    parser.add_argument("--packages", type=Path, help="可复用本机已校验的软件包目录")
    parser.add_argument("--site", type=Path, help="已打开的墨墨搜词 Sites 源码目录")
    parser.add_argument("--gh", default="gh", help="GitHub CLI 路径")
    parser.add_argument("--node", default="node", help="Node.js 路径")
    parser.add_argument("--cnb-repo", default=CNB_REPOSITORY, help=f"CNB.cool 国内镜像仓库（默认 {CNB_REPOSITORY}）")
    parser.add_argument(
        "--cnb-token-file",
        type=Path,
        default=DEFAULT_CNB_TOKEN_FILE,
        help=f"CNB.cool 访问令牌文件（默认 {DEFAULT_CNB_TOKEN_FILE}，也可通过环境变量 CNB_TOKEN 提供）",
    )
    parser.add_argument("--skip-cnb", action="store_true", help="发布时跳过同步到 CNB.cool 国内镜像")
    parser.add_argument(
        "--portable-export-dir",
        type=Path,
        default=DEFAULT_PORTABLE_EXPORT_DIR,
        help=f"每次更新自动同步最新 Windows 便携包的本机目录（默认 {DEFAULT_PORTABLE_EXPORT_DIR}）",
    )
    parser.add_argument("--no-portable-export", action="store_true", help="发布后不向本机目录导出 Windows 便携包")
    parser.add_argument("--export-portable-only", action="store_true", help="仅将指定版本的 Windows 便携包校验并同步到 --portable-export-dir")
    parser.add_argument("--keep-local-packages", action="store_true", help="发布后保留本机临时软件包备份（默认自动清理）")
    parser.add_argument("--clean-only", action="store_true", help="仅清理本机多余的发布包备份与临时归档")
    args = parser.parse_args()
    try:
        if args.clean_only:
            repo_root = Path(__file__).resolve().parent.parent
            removed, freed_bytes = cleanup_local_release_artifacts(repo_root, args.packages)
            print(f"已清理 {removed} 项本地发布残留，释放 {freed_bytes / (1024 * 1024):.1f} MB。")
            return
        if args.export_portable_only:
            if not args.tag:
                parser.error("--export-portable-only 需要指定版本号，例如 v2.6.7。")
            export_portable_only(args)
            return
        if not args.tag or not args.quark_cli or not args.site:
            parser.error("正式发布需要指定 tag、--quark-cli 和 --site（或使用 --clean-only / --export-portable-only）。")
        publish(args)
    except (RuntimeError, OSError, KeyError, ValueError, subprocess.TimeoutExpired) as error:
        parser.exit(1, f"{error}\n")


if __name__ == "__main__":
    main()
