#!/usr/bin/env python3
"""Validate release archives, SotF Mods metadata and checksums without a game install."""

from __future__ import annotations

import argparse
import hashlib
import json
import re
import sys
import zipfile
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from build_listing import build_listing, render_listing  # noqa: E402

ROOT = Path(__file__).resolve().parents[1]

ALLOWED_CATEGORIES = {
    "quality-of-life",
    "gameplay",
    "vehicles-movement",
    "menus-sandbox",
    "multiplayer-servers",
    "ui-hud",
    "audio",
    "visuals",
    "maps",
    "other",
}
ALLOWED_TAGS = {
    "teleport",
    "co-op",
    "keybinds",
    "cheats",
    "multiplayer",
    "quality-of-life",
    "config-menu",
    "accessibility",
    "gameplay",
    "tools",
    "utility",
}


def sha256(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def sha256_file(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(block)
    return digest.hexdigest()


def check(condition: bool, message: str) -> None:
    if not condition:
        raise AssertionError(message)


def fail(message: str) -> None:
    print(f"ERROR: {message}")
    raise SystemExit(1)


def read_zip(path: Path) -> zipfile.ZipFile:
    check(path.is_file(), f"missing archive: {path.relative_to(ROOT)}")
    archive = zipfile.ZipFile(path)
    check(archive.testzip() is None, f"corrupt ZIP entry in {path.name}")
    names = archive.namelist()
    check(len(names) == len(set(names)), f"duplicate ZIP entries in {path.name}")
    for name in names:
        check(
            name and not name.startswith("/") and "\\" not in name and ".." not in name.split("/"),
            f"unsafe ZIP entry in {path.name}: {name}",
        )
    return archive


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--quiet", action="store_true")
    args = parser.parse_args()
    say = (lambda *a, **k: None) if args.quiet else print
    try:
        manifest_path = ROOT / "manifest.json"
        manifest_bytes = manifest_path.read_bytes()
        manifest = json.loads(manifest_bytes.decode("utf-8"))
        csproj = (ROOT / "TeamTeleport.csproj").read_text(encoding="utf-8")
        match = re.search(r"<Version>([^<]+)</Version>", csproj)
        check(match is not None, "TeamTeleport.csproj has no <Version>")
        version = match.group(1).strip()
        check(manifest["id"] == "TeamTeleport", "manifest id must be TeamTeleport")
        check(manifest["name"] == "TeamTeleport - 队友传送", "unexpected manifest name")
        check(manifest["version"] == version, f"manifest version {manifest['version']} != project {version}")
        check(manifest["type"] == "Mod", "manifest type must be Mod")
        check(manifest["platform"] == "Client", "manifest platform must be Client")
        check(manifest["loaderVersion"] == "0.8.6", "unexpected loaderVersion")
        check(manifest.get("dependencies", []) == [], "release manifest must not declare dependencies")
        check(not manifest.get("incompatibilities"), "release manifest must not declare incompatibilities")
        say(f"OK manifest.json: {manifest['id']} {version} / {manifest['platform']}")

        listing_path = ROOT / "packaging" / "sotf-mods" / "listing.json"
        check(listing_path.is_file(), "missing packaging/sotf-mods/listing.json")
        expected_listing = build_listing(ROOT)
        actual_text = listing_path.read_text(encoding="utf-8")
        check(actual_text == render_listing(expected_listing), "listing.json is out of date; run python scripts/build_listing.py")
        listing = json.loads(actual_text)
        check(listing["name"] == manifest["name"], "listing name differs from manifest")
        check(listing["version"]["version"] == version, "listing version differs from manifest")
        check(listing["version"]["channel"] == "release", "first listing must use release channel")
        check(listing["game"] == "sotf" and listing["modLoader"] == "redloader", "wrong game or mod loader")
        check(listing["platform"] == manifest["platform"], "listing platform differs from manifest")
        check(listing["loaderMin"] == manifest["loaderVersion"], "listing loaderMin differs from manifest")
        check(listing["categorySlug"] in ALLOWED_CATEGORIES, "unknown category slug")
        check(bool(listing["tagSlugs"]) and set(listing["tagSlugs"]) <= ALLOWED_TAGS, "unknown tag slug")
        check(listing["license"] == "mit", "listing license must be mit")
        check(listing["sourceUrl"] == "https://github.com/k694631546-sketch/TeamTeleport", "unexpected sourceUrl")
        check(listing["dependencies"] == [], "listing dependencies must be empty")
        check(listing["multiplayerRole"] == "client_side", "multiplayerRole must be client_side")
        check(listing["dedicatedServer"] == "no" and listing["safeToRemove"] == "yes", "server/removal flags mismatch")
        check(listing["testedGameBuildIds"] == [64], "unexpected testedGameBuildIds")
        check("TeamTeleport" in listing["descriptionMd"], "description is missing the mod name")
        check(not any(k in listing for k in ("fileUploadId", "thumbnail", "gallery", "step")), "upload-only fields leaked into listing.json")
        say("OK SotF Mods listing.json: schema fields, category, tags and version")

        dist = ROOT / "dist"
        release_name = f"TeamTeleport-{version}.zip"
        release_path = dist / release_name
        release_entries = ["Mods/TeamTeleport.dll", "Mods/TeamTeleport/manifest.json"]
        with read_zip(release_path) as archive:
            check(sorted(archive.namelist()) == sorted(release_entries), f"release ZIP entries must be exactly {release_entries}")
            check(archive.read("Mods/TeamTeleport/manifest.json") == manifest_bytes, "ZIP manifest differs from repository manifest")
            dll = archive.read("Mods/TeamTeleport.dll")
            check(dll.startswith(b"MZ") and len(dll) > 4096, "release DLL is missing or not a PE image")
        say(f"OK {release_name}: exactly two root Mods/ entries; manifest and PE DLL present")

        source_name = f"TeamTeleport-{version}-source.zip"
        source_path = dist / source_name
        source_list = [
            line.strip()
            for line in (ROOT / "packaging" / "source-files.txt").read_text(encoding="utf-8").splitlines()
            if line.strip() and not line.lstrip().startswith("#")
        ]
        check(len(source_list) == len(set(source_list)), "duplicate paths in packaging/source-files.txt")
        expected_source_entries = [f"TeamTeleport/{rel}" for rel in source_list]
        with read_zip(source_path) as archive:
            check(archive.namelist() == expected_source_entries, "source ZIP entries differ from packaging/source-files.txt")
            for rel in source_list:
                repo_file = ROOT / rel
                check(repo_file.is_file(), f"source file missing from repository: {rel}")
                check(archive.read(f"TeamTeleport/{rel}") == repo_file.read_bytes(), f"source ZIP differs from repository: {rel}")
        say(f"OK {source_name}: {len(source_list)} curated source files match the repository")

        thumbnail = ROOT / "packaging" / "sotf-mods" / "thumbnail.png"
        check(thumbnail.is_file() and thumbnail.stat().st_size > 1000, "missing or tiny thumbnail.png")
        check(thumbnail.read_bytes().startswith(b"\x89PNG\r\n\x1a\n"), "thumbnail.png is not a PNG")
        say("OK packaging/sotf-mods/thumbnail.png")

        checksum_file = dist / "SHA256SUMS.txt"
        check(checksum_file.is_file(), "missing dist/SHA256SUMS.txt")
        expected_checksums = {
            release_name: sha256_file(release_path),
            source_name: sha256_file(source_path),
            f"TeamTeleport-{version}-preview.png": sha256_file(dist / f"TeamTeleport-{version}-preview.png"),
        }
        parsed = {}
        for line in checksum_file.read_text(encoding="utf-8").splitlines():
            if not line.strip():
                continue
            m = re.fullmatch(r"([0-9a-f]{64}) [ *](.+)", line)
            check(m is not None, f"malformed checksum line: {line}")
            parsed[m.group(2)] = m.group(1)
        check(parsed == expected_checksums, "SHA256SUMS.txt does not exactly match dist files")
        for name in (release_name, source_name):
            sidecar = dist / f"{name}.sha256"
            check(sidecar.is_file(), f"missing {sidecar.name}")
            check(sidecar.read_text(encoding="utf-8").strip() == f"{expected_checksums[name]}  {name}", f"bad {sidecar.name}")
        say("OK dist/SHA256SUMS.txt and per-archive .sha256 files")
    except (AssertionError, KeyError, ValueError, zipfile.BadZipFile, OSError) as exc:
        fail(str(exc))
    say(f"All release checks passed (TeamTeleport {version}).")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
