#!/usr/bin/env python3
"""
Build a class-selector index from CSS files.

Usage:
  python scripts/index_css_classes.py --output-dir css-index file1.css file2.css
"""

from __future__ import annotations

import argparse
import json
import re
from collections import Counter, defaultdict
from pathlib import Path
from typing import Dict, List

SELECTOR_BLOCK_RE = re.compile(r"([^{}]+)\{")
CLASS_NAME_RE = re.compile(r"\.([A-Za-z_][A-Za-z0-9_-]*)")


def line_no(text: str, offset: int) -> int:
    return text.count("\n", 0, offset) + 1


def index_file(path: Path) -> Dict:
    text = path.read_text(encoding="utf-8", errors="ignore")
    classes: Dict[str, Dict] = {}
    selector_count = 0

    for match in SELECTOR_BLOCK_RE.finditer(text):
        selector_text = match.group(1).strip()
        if not selector_text or selector_text.startswith("@"):
            continue

        selectors = [s.strip() for s in selector_text.split(",") if s.strip()]
        for selector in selectors:
            selector_count += 1
            cls_names = CLASS_NAME_RE.findall(selector)
            if not cls_names:
                continue

            ln = line_no(text, match.start())
            for cls in cls_names:
                rec = classes.setdefault(
                    cls,
                    {
                        "class": cls,
                        "occurrences": 0,
                        "first_line": ln,
                        "selectors": [],
                    },
                )
                rec["occurrences"] += 1
                if ln < rec["first_line"]:
                    rec["first_line"] = ln
                if selector not in rec["selectors"]:
                    rec["selectors"].append(selector)

    sorted_classes: List[Dict] = sorted(
        classes.values(),
        key=lambda x: (-x["occurrences"], x["class"]),
    )
    for rec in sorted_classes:
        rec["selector_count"] = len(rec["selectors"])
        rec["selectors"] = rec["selectors"][:8]

    prefix_counter: Counter = Counter()
    for cls in classes:
        prefix = cls.split("-")[0] if "-" in cls else cls
        prefix_counter[prefix] += 1

    return {
        "file": str(path),
        "selector_blocks_parsed": selector_count,
        "unique_classes": len(classes),
        "classes": sorted_classes,
        "prefix_frequency": dict(prefix_counter.most_common()),
    }


def write_summary(index_data: Dict, output_dir: Path) -> None:
    summary_path = output_dir / "summary.md"
    lines: List[str] = [
        "# CSS Class Index Summary",
        "",
        f"Indexed files: **{len(index_data['files'])}**",
        f"Total unique classes: **{index_data['totals']['unique_classes']}**",
        "",
    ]

    for file_entry in index_data["files"]:
        lines.extend(
            [
                f"## {Path(file_entry['file']).name}",
                f"- Unique classes: **{file_entry['unique_classes']}**",
                f"- Selector blocks parsed: **{file_entry['selector_blocks_parsed']}**",
                "",
                "Top classes by occurrences:",
            ]
        )
        for cls in file_entry["classes"][:20]:
            lines.append(
                f"- `{cls['class']}`: {cls['occurrences']} hits "
                f"({cls['selector_count']} selectors)"
            )
        lines.append("")

    summary_path.write_text("\n".join(lines), encoding="utf-8")


def main() -> int:
    parser = argparse.ArgumentParser(description="Index CSS classes for search/retrieval.")
    parser.add_argument("files", nargs="+", help="CSS files to index")
    parser.add_argument(
        "--output-dir",
        default="css-class-index",
        help="Output directory for generated index files",
    )
    args = parser.parse_args()

    output_dir = Path(args.output_dir)
    output_dir.mkdir(parents=True, exist_ok=True)

    indexed_files = []
    aggregate_classes = defaultdict(int)

    for file_arg in args.files:
        path = Path(file_arg)
        if not path.exists():
            raise FileNotFoundError(f"File not found: {path}")
        file_index = index_file(path)
        indexed_files.append(file_index)
        for cls in file_index["classes"]:
            aggregate_classes[cls["class"]] += cls["occurrences"]

        out_name = path.name + ".classes.json"
        (output_dir / out_name).write_text(
            json.dumps(file_index, indent=2, ensure_ascii=False),
            encoding="utf-8",
        )

    aggregate_sorted = sorted(aggregate_classes.items(), key=lambda x: (-x[1], x[0]))
    complete_index = {
        "files": indexed_files,
        "totals": {
            "unique_classes": len(aggregate_classes),
            "top_classes": aggregate_sorted[:100],
        },
    }
    (output_dir / "all-files.index.json").write_text(
        json.dumps(complete_index, indent=2, ensure_ascii=False),
        encoding="utf-8",
    )
    write_summary(complete_index, output_dir)

    print(f"Index written to: {output_dir.resolve()}")
    print(f"Total unique classes: {len(aggregate_classes)}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
