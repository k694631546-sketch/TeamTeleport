#!/usr/bin/env python3
"""Upload TeamTeleport to sotf-mods.com using the official v2 API.

The API token is read from SOTF_MODS_TOKEN (or SOTF_TOKEN). It is never
written into the repository, logs or submission state.
"""

from __future__ import annotations

import argparse
import hashlib
import http.client
import json
import mimetypes
import os
import ssl
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
BASE = "https://sotf-mods.com"
PACKAGING = ROOT / "packaging" / "sotf-mods"
STATE = PACKAGING / "submission-state.json"
TOKEN = (os.environ.get("SOTF_MODS_TOKEN") or os.environ.get("SOTF_TOKEN") or "").strip()


def load_state() -> dict:
    return json.loads(STATE.read_text(encoding="utf-8")) if STATE.exists() else {}


def save_state(state: dict) -> None:
    STATE.write_text(json.dumps(state, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def api(method: str, path: str, body=None, timeout: int = 120, allow=(200, 201, 202, 204), retries: int = 6):
    if not TOKEN:
        raise RuntimeError("Set SOTF_MODS_TOKEN before uploading (never commit it).")
    headers = {
        "User-Agent": "TeamTeleport release uploader",
        "Accept": "application/json",
        "Authorization": "Bearer " + TOKEN,
    }
    data = None
    if body is not None:
        data = json.dumps(body, ensure_ascii=False).encode("utf-8")
        headers["Content-Type"] = "application/json"
    last: Exception | None = None
    for attempt in range(1, retries + 1):
        try:
            request = urllib.request.Request(BASE + path, data=data, headers=headers, method=method)
            with urllib.request.urlopen(request, timeout=timeout) as response:
                raw = response.read()
                parsed = json.loads(raw) if raw else None
                if response.status not in allow:
                    raise RuntimeError(f"{method} {path} -> HTTP {response.status}")
                return response.status, parsed
        except urllib.error.HTTPError as exc:
            raw = exc.read()
            if exc.code in (429, 500, 502, 503, 504) and attempt < retries:
                print(f"HTTP {exc.code}, retrying {method} {path} ({attempt}/{retries})")
                time.sleep(min(20, 2 * attempt))
                continue
            raise RuntimeError(f"{method} {path} -> HTTP {exc.code}: {raw[:1000].decode('utf-8', 'replace')}") from exc
        except (urllib.error.URLError, TimeoutError, ssl.SSLError, http.client.HTTPException, OSError) as exc:
            last = exc
            print(f"network retry {attempt}/{retries} {method} {path}: {type(exc).__name__}")
            time.sleep(min(15, attempt * 2))
    raise RuntimeError(f"{method} {path} failed after retries: {last}")


def put_presigned(url: str, headers: dict, data: bytes, timeout: int = 300):
    last: Exception | None = None
    for attempt in range(1, 7):
        try:
            request = urllib.request.Request(url, data=data, headers=headers, method="PUT")
            with urllib.request.urlopen(request, timeout=timeout) as response:
                return response.status, dict(response.headers)
        except urllib.error.HTTPError as exc:
            raw = exc.read()
            if exc.code in (429, 500, 502, 503, 504) and attempt < 6:
                print(f"upload HTTP {exc.code}, retrying ({attempt}/6)")
                time.sleep(min(20, 2 * attempt))
                continue
            raise RuntimeError(f"presigned upload failed: HTTP {exc.code}: {raw[:500].decode('utf-8', 'replace')}") from exc
        except (urllib.error.URLError, TimeoutError, ssl.SSLError, http.client.HTTPException, OSError) as exc:
            last = exc
            print(f"upload network retry {attempt}/6: {type(exc).__name__}")
            time.sleep(min(15, attempt * 2))
    raise RuntimeError(f"presigned upload failed after retries: {last}")


def upload_asset(state: dict, key: str, path: Path, purpose: str) -> dict:
    data = path.read_bytes()
    digest = hashlib.sha256(data).hexdigest()
    if key in state.get("uploads", {}):
        existing = state["uploads"][key]
        if existing.get("sha256") != digest:
            raise RuntimeError(f"local file changed since upload {key}; remove {STATE.name} only if you intend a new upload")
        _, current = api("GET", "/api/v2/uploads/" + existing["id"])
        if current.get("status") in ("ready", "complete"):
            print(f"{key}: reusing ready upload {existing['id']}")
            return current
        print(f"{key}: existing upload {existing['id']} is {current.get('status')}; a fresh upload will be created")
    content_type = "application/zip" if path.suffix.lower() == ".zip" else (mimetypes.guess_type(path.name)[0] or "application/octet-stream")
    body = {
        "purpose": purpose,
        "filename": path.name,
        "size": len(data),
        "contentType": content_type,
        "sha256": digest,
    }
    if purpose == "mod_file":
        body["profile"] = "redloader"
    _, presigned = api("POST", "/api/v2/uploads", body)
    upload_id = presigned["upload"]["id"]
    state.setdefault("uploads", {})[key] = {"id": upload_id, "filename": path.name, "sha256": digest}
    save_state(state)
    complete_body = {}
    if presigned.get("multipart"):
        multipart = presigned["multipart"]
        part_bytes = multipart["partBytes"]
        parts = {part["partNumber"]: part["url"] for part in multipart["parts"]}
        completed_parts = []
        for number, offset in enumerate(range(0, len(data), part_bytes), 1):
            _, response_headers = put_presigned(parts[number], dict(presigned.get("headers", {})), data[offset:offset + part_bytes])
            etag = next((value.strip('"') for name, value in response_headers.items() if name.lower() == "etag"), None)
            if not etag:
                raise RuntimeError("multipart response did not include ETag for part " + str(number))
            completed_parts.append({"partNumber": number, "etag": etag})
        complete_body = {"parts": completed_parts}
    else:
        url = presigned.get("url")
        if not url:
            raise RuntimeError("upload API returned no presigned URL")
        put_presigned(url, dict(presigned.get("headers", {})), data)
    _, current = api("POST", f"/api/v2/uploads/{upload_id}/complete", complete_body)
    for _ in range(60):
        if current.get("status") in ("ready", "rejected", "expired"):
            break
        time.sleep(2)
        _, current = api("GET", f"/api/v2/uploads/{upload_id}")
    state["uploads"][key]["final"] = {"status": current.get("status"), "mediaId": current.get("mediaId")}
    save_state(state)
    print(f"{key}: {current.get('status')} ({upload_id})")
    inspection = current.get("inspection") or {}
    for flag in inspection.get("flags", []):
        print(f"  flag [{flag.get('severity')}] {flag.get('code')}: {flag.get('path') or ''} {flag.get('detail') or ''}")
    if current.get("status") != "ready":
        raise RuntimeError(f"{key} upload is not ready: {current.get('status')} ({current.get('error') or ''})")
    if inspection and inspection.get("status") not in (None, "ok", "warning", "clean", "passed"):
        raise RuntimeError(f"{key} inspection status: {inspection.get('status')}")
    return current


def find_existing(manifest_id: str):
    try:
        _, response = api("GET", "/api/v2/mods/by-manifest/" + urllib.parse.quote(manifest_id, safe=""))
        return response.get("mod", response) if isinstance(response, dict) else response
    except RuntimeError as exc:
        if "HTTP 404" in str(exc):
            return None
        raise


def dry_run(manifest: dict, listing: dict, archive: Path, thumbnail: Path) -> None:
    print("DRY RUN: no network requests and no files will be modified.")
    print(f"mod: {listing['name']} ({manifest['id']}) v{listing['version']['version']} [{listing['version']['channel']}]")
    print(f"category/tags: {listing['categorySlug']} / {', '.join(listing['tagSlugs'])}")
    print(f"platform/role: {listing['platform']} / {listing['multiplayerRole']} / dedicated server: {listing['dedicatedServer']}")
    print(f"archive: {archive.name} ({archive.stat().st_size} bytes, sha256 {hashlib.sha256(archive.read_bytes()).hexdigest()})")
    print(f"thumbnail: {thumbnail.name} ({thumbnail.stat().st_size} bytes)")
    print(f"source: {listing['sourceUrl']}")
    print(f"state file: {STATE.relative_to(ROOT)} (ignored by git)")


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dry-run", action="store_true", help="validate local inputs and print them; no network")
    parser.add_argument("--no-submit", action="store_true", help="create/update the draft and stop before submitting")
    args = parser.parse_args()
    manifest_path = ROOT / "manifest.json"
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    listing = json.loads((PACKAGING / "listing.json").read_text(encoding="utf-8"))
    archive = ROOT / "dist" / f"TeamTeleport-{manifest['version']}.zip"
    thumbnail = PACKAGING / "thumbnail.png"
    if not archive.is_file() or not thumbnail.is_file():
        raise SystemExit("missing release archive or thumbnail; build and validate first")
    if listing["version"]["version"] != manifest["version"] or listing["name"] != manifest["name"]:
        raise SystemExit("listing.json is out of sync with manifest.json; run build_listing.py")
    if args.dry_run:
        dry_run(manifest, listing, archive, thumbnail)
        return 0
    if not TOKEN:
        raise SystemExit("SOTF_MODS_TOKEN (or SOTF_TOKEN) is not set; create a token at https://sotf-mods.com/dashboard/api and set it in the environment")
    state = load_state()
    _, me = api("GET", "/api/v2/me")
    user = me.get("user", me) if isinstance(me, dict) else {}
    print("Authenticated as:", user.get("handle") or user.get("username") or user.get("name") or "<account>")
    existing = find_existing(manifest["id"])
    if existing and not state.get("draftId"):
        raise SystemExit(f"a SotF Mods listing already exists for manifest {manifest['id']}; refusing to create a duplicate. Use the website studio/version workflow for updates.")
    mod_upload = upload_asset(state, "mod_file", archive, "mod_file")
    inspection = mod_upload.get("inspection") or {}
    inspected_manifest = inspection.get("manifest") or {}
    if inspected_manifest and (
        inspected_manifest.get("id") != manifest["id"] or inspected_manifest.get("version") != manifest["version"]
    ):
        raise SystemExit("server-side manifest inspection does not match local manifest; aborting")
    thumbnail_upload = upload_asset(state, "thumbnail", thumbnail, "image")
    gallery_upload = upload_asset(state, "gallery_1", thumbnail, "image")
    if state.get("draftId"):
        _, draft = api("GET", "/api/v2/drafts/" + state["draftId"])
    else:
        data = dict(listing)
        data["fileUploadId"] = mod_upload["id"]
        data["thumbnail"] = {"uploadId": thumbnail_upload["id"]}
        data["gallery"] = [{"uploadId": gallery_upload["id"], "alt": "TeamTeleport F9 队友面板：实时名字、距离与「过去 / 过来」按钮"}]
        data["step"] = 6
        _, draft = api("POST", "/api/v2/drafts", {"kind": "mod", "data": data})
        state["draftId"] = draft["id"]
        save_state(state)
    print("Draft:", draft.get("id"), "qualityScore:", draft.get("qualityScore"))
    preflight = draft.get("preflight") or []
    for item in preflight:
        print(f"  preflight [{item.get('severity')}] {item.get('field')}: {item.get('code')}")
    blocking = [item for item in preflight if item.get("severity") in ("error", "blocker")]
    if blocking:
        raise SystemExit("draft has blocking preflight errors; fix them before submitting")
    if args.no_submit:
        print("Draft saved; not submitted (--no-submit).")
        return 0
    _, result = api("POST", f"/api/v2/drafts/{state['draftId']}/submit", {}, retries=1)
    state["submit"] = result
    save_state(state)
    print("Submit result:", json.dumps(result, ensure_ascii=False))
    path = result.get("canonicalPath") if isinstance(result, dict) else None
    if path:
        print("Page:", BASE + path)
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (RuntimeError, urllib.error.URLError) as exc:
        print(f"ERROR: {exc}", file=sys.stderr)
        raise SystemExit(1)
