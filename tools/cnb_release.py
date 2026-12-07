#!/usr/bin/env python3
"""Upload release assets to a public CNB.cool mirror repository."""

import argparse
import hashlib
import json
import os
import shutil
import subprocess
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

API_BASE = "https://api.cnb.cool"
WEB_BASE = "https://cnb.cool"
DEFAULT_REPO = "SuperRaine/MemoLex"


def read_token(token_file: str | None) -> str:
    env = os.environ.get("CNB_TOKEN", "").strip()
    if env:
        return env
    if token_file:
        text = Path(token_file).read_text(encoding="utf-8").strip()
        if text:
            return text
    raise SystemExit("缺少 CNB 访问令牌：请通过 --token-file 或环境变量 CNB_TOKEN 提供。")


class CnbClient:
    def __init__(self, repo: str, token: str):
        self.repo = repo.strip("/")
        self.token = token

    def _request(self, method: str, url: str, payload=None, auth: bool = True, timeout: int = 30):
        headers = {"Accept": "application/json", "User-Agent": "MemoLex-Release/1.0"}
        if auth:
            headers["Authorization"] = f"Bearer {self.token}"
        data = None
        if payload is not None:
            data = json.dumps(payload, ensure_ascii=False).encode("utf-8")
            headers["Content-Type"] = "application/json"
        last_err = None
        for attempt in range(4):
            req = urllib.request.Request(url, data=data, headers=headers, method=method)
            try:
                with urllib.request.urlopen(req, timeout=timeout) as resp:
                    raw = resp.read().decode("utf-8", errors="replace")
                    return resp.status, json.loads(raw) if raw.strip() else {}
            except urllib.error.HTTPError as err:
                raw = err.read().decode("utf-8", errors="replace")
                try:
                    body = json.loads(raw) if raw.strip() else {}
                except json.JSONDecodeError:
                    body = {"raw": raw}
                return err.code, body
            except Exception as err:
                last_err = err
                if attempt < 3:
                    time.sleep(1.5 * (attempt + 1))
        raise RuntimeError(f"请求 CNB API 失败（{method} {url}）：{last_err}")

    def get_release_by_tag(self, tag: str) -> dict | None:
        encoded = urllib.parse.quote(tag, safe="")
        status, data = self._request("GET", f"{API_BASE}/{self.repo}/-/releases/tags/{encoded}")
        if status == 200 and isinstance(data, dict) and data.get("id"):
            return data
        if status == 404:
            return None
        raise RuntimeError(f"查询 CNB Release {tag} 失败（HTTP {status}）：{data}")

    def ensure_release(self, tag: str, title: str, body: str = "", target_commitish: str = "main",
                       make_latest: str = "true") -> dict:
        existing = self.get_release_by_tag(tag)
        if existing is not None:
            return existing
        payload = {
            "tag_name": tag,
            "name": title,
            "body": body,
            "target_commitish": target_commitish,
            "draft": False,
            "prerelease": False,
            "make_latest": make_latest,
        }
        status, data = self._request("POST", f"{API_BASE}/{self.repo}/-/releases", payload=payload)
        if status in (200, 201) and isinstance(data, dict) and data.get("id"):
            return data
        raise RuntimeError(f"创建 CNB Release {tag} 失败（HTTP {status}）：{data}")

    def upload_asset(self, release_id: str, file_path: Path, asset_name: str | None = None,
                     overwrite: bool = True) -> dict:
        file_path = file_path.resolve(strict=True)
        name = asset_name or file_path.name
        size = file_path.stat().st_size
        status, ticket = self._request(
            "POST",
            f"{API_BASE}/{self.repo}/-/releases/{release_id}/asset-upload-url",
            payload={"asset_name": name, "size": size, "overwrite": overwrite},
        )
        if status not in (200, 201) or not ticket.get("upload_url") or not ticket.get("verify_url"):
            raise RuntimeError(f"申请 CNB 附件上传地址失败 {name}（HTTP {status}）：{ticket}")

        upload_url = ticket["upload_url"]
        verify_url = ticket["verify_url"]
        curl = shutil.which("curl.exe") or shutil.which("curl")
        if curl:
            # Pass upload_url via stdin config (-K -) so signed URLs do not appear in process command lines.
            cfg = f'url = "{upload_url}"\n'
            proc = subprocess.run(
                [curl, "--fail", "--silent", "--show-error", "--retry", "3", "--retry-all-errors",
                 "-X", "PUT", "-H", "Content-Type: application/octet-stream",
                 "-T", str(file_path), "-K", "-"],
                input=cfg.encode("utf-8"),
                stdout=subprocess.PIPE,
                stderr=subprocess.PIPE,
            )
            if proc.returncode != 0:
                err_msg = proc.stderr.decode("utf-8", errors="replace").strip()
                raise RuntimeError(f"上传 CNB 附件 {name} 失败（curl {proc.returncode}）：{err_msg}")
        else:
            with file_path.open("rb") as stream:
                put_req = urllib.request.Request(
                    upload_url,
                    data=stream.read(),
                    headers={
                        "Content-Type": "application/octet-stream",
                        "Content-Length": str(size),
                    },
                    method="PUT",
                )
                with urllib.request.urlopen(put_req, timeout=600) as put_resp:
                    if put_resp.status not in (200, 201, 204):
                        raise RuntimeError(f"上传 CNB 附件 {name} 失败（HTTP {put_resp.status}）")

        v_status, v_data = self._request("POST", verify_url, auth=True)
        if v_status not in (200, 201, 204):
            raise RuntimeError(f"确认 CNB 附件 {name} 失败（HTTP {v_status}）：{v_data}")
        return {"name": name, "size": size, "verify": v_data}

    def download_url(self, tag: str, filename: str) -> str:
        return f"{WEB_BASE}/{self.repo}/-/releases/download/{urllib.parse.quote(tag, safe='')}/{urllib.parse.quote(filename, safe='')}"


def sha256_file(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def verify_anonymous_download(url: str, expected_size: int) -> dict:
    """Verify anonymous GET Range 0-15 works without any credentials and report final CDN host."""
    last_err = None
    for attempt in range(4):
        try:
            req = urllib.request.Request(url, headers={"Range": "bytes=0-15", "User-Agent": "MemoLex-Release/1.0"})
            with urllib.request.urlopen(req, timeout=30) as resp:
                data = resp.read()
                content_range = resp.headers.get("Content-Range", "")
                final_url = resp.geturl()
                final_host = urllib.parse.urlparse(final_url).hostname or ""
                if resp.status == 206:
                    if not content_range.endswith(f"/{expected_size}") or len(data) != min(16, expected_size):
                        raise RuntimeError(f"CNB 匿名续传校验不匹配：{content_range} vs {expected_size}")
                elif resp.status != 200:
                    raise RuntimeError(f"CNB 匿名下载返回异常状态：HTTP {resp.status}")
                return {"status": resp.status, "content_range": content_range, "final_host": final_host}
        except Exception as err:
            last_err = err
            if attempt < 3:
                time.sleep(1.5 * (attempt + 1))
    raise RuntimeError(f"CNB 匿名下载校验失败（{url}）：{last_err}")


def sync_release(repo: str, token: str, tag: str, title: str, files: list[Path],
                 body: str = "", make_latest: str = "true") -> list[dict]:
    client = CnbClient(repo, token)
    release = client.ensure_release(tag, title, body=body, make_latest=make_latest)
    release_id = release["id"]
    results = []
    for path in files:
        info = client.upload_asset(release_id, path)
        url = client.download_url(tag, path.name)
        probe = verify_anonymous_download(url, info["size"])
        info.update(url=url, probe=probe)
        results.append(info)
    return results


def main():
    parser = argparse.ArgumentParser(description="同步 Release 附件到 CNB.cool 公开镜像仓库")
    parser.add_argument("tag", help="Release 标签，例如 v2.6.15 或 translation-models-v1")
    parser.add_argument("files", nargs="+", type=Path, help="要上传的附件路径")
    parser.add_argument("--repo", default=DEFAULT_REPO, help="CNB 仓库路径（默认 SuperRaine/MemoLex）")
    parser.add_argument("--token-file", help="存放 CNB 访问令牌的文件路径")
    parser.add_argument("--title", help="Release 标题（默认同 tag）")
    parser.add_argument("--notes-file", type=Path, help="Release 说明文件")
    parser.add_argument("--make-latest", default="true", choices=["true", "false", "legacy"])
    args = parser.parse_args()

    token = read_token(args.token_file)
    body = args.notes_file.read_text(encoding="utf-8") if args.notes_file else ""
    results = sync_release(
        args.repo, token, args.tag, args.title or args.tag, args.files,
        body=body, make_latest=args.make_latest,
    )
    for item in results:
        probe = item["probe"]
        print(f"OK {item['name']} ({item['size']} bytes) -> {item['url']} [HTTP {probe['status']}, host={probe['final_host']}, range={probe['content_range']}]")


if __name__ == "__main__":
    main()
