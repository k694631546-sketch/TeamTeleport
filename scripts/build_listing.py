#!/usr/bin/env python3
"""Build the SotF Mods listing payload from human-edited sources."""

from __future__ import annotations

import argparse
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PACKAGING = ROOT / "packaging" / "sotf-mods"


def read_text(path: Path) -> str:
    return path.read_text(encoding="utf-8").replace("\r\n", "\n").replace("\r", "\n").strip() + "\n"


def build_listing(root: Path = ROOT) -> dict:
    base = root / "packaging" / "sotf-mods"
    meta = json.loads((base / "listing.meta.json").read_text(encoding="utf-8"))
    description = read_text(base / "description.md")
    changelog = read_text(base / "changelog.md")
    if not meta.get("name") or not meta.get("slug"):
        raise ValueError("listing.meta.json must contain name and slug")
    if len(meta.get("shortDescription", "")) > 300:
        raise ValueError("shortDescription must be at most 300 characters")
    if not description.startswith("# ") or not changelog.startswith("## "):
        raise ValueError("description.md must start with '# ' and changelog.md with '## '")
    listing = dict(meta)
    listing["descriptionMd"] = description
    version = dict(meta.get("version") or {})
    version["changelogMd"] = changelog
    listing["version"] = version
    return listing


def render_listing(listing: dict) -> str:
    return json.dumps(listing, ensure_ascii=False, indent=2) + "\n"


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="fail if listing.json is out of date")
    args = parser.parse_args()
    output = PACKAGING / "listing.json"
    rendered = render_listing(build_listing())
    if args.check:
        if not output.exists():
            print(f"ERROR: missing {output.relative_to(ROOT)}")
            return 1
        if output.read_text(encoding="utf-8") != rendered:
            print(f"ERROR: {output.relative_to(ROOT)} is out of date; run python scripts/build_listing.py")
            return 1
        print(f"OK: {output.relative_to(ROOT)} is up to date")
        return 0
    output.write_text(rendered, encoding="utf-8", newline="\n")
    print(f"Built {output.relative_to(ROOT)}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
