#!/usr/bin/env python3
"""
Query CSS class index artifacts for AI-assisted troubleshooting.

Examples:
  python scripts/query_css_index.py checkbox
  python scripts/query_css_index.py grid search --top 30 --include-selectors
  python scripts/query_css_index.py "text edit" --output json
"""

from __future__ import annotations

import argparse
import json
import re
from pathlib import Path
from typing import Dict, List, Tuple


def normalize(text: str) -> str:
    return re.sub(r"[^a-z0-9]+", " ", text.lower()).strip()


def score_record(record: Dict, terms: List[str]) -> int:
    """Higher score means stronger match."""
    class_name = normalize(record.get("class", ""))
    selectors = " ".join(record.get("selectors", []))
    selectors_norm = normalize(selectors)
    haystack = f"{class_name} {selectors_norm}"

    score = 0
    for term in terms:
        if term in class_name:
            score += 8
        elif term in haystack:
            score += 3

    # Slightly favor frequently used classes.
    score += min(int(record.get("occurrences", 0) / 10), 10)
    return score


def load_index(index_path: Path) -> List[Dict]:
    data = json.loads(index_path.read_text(encoding="utf-8"))
    out: List[Dict] = []
    for file_entry in data.get("files", []):
        file_path = file_entry.get("file", "")
        for cls in file_entry.get("classes", []):
            rec = dict(cls)
            rec["file"] = file_path
            out.append(rec)
    return out


def query(records: List[Dict], query_text: str, top: int) -> List[Dict]:
    terms = [t for t in normalize(query_text).split() if t]
    if not terms:
        return []

    scored: List[Tuple[int, Dict]] = []
    for rec in records:
        s = score_record(rec, terms)
        if s > 0:
            scored.append((s, rec))

    scored.sort(
        key=lambda x: (
            -x[0],
            -int(x[1].get("occurrences", 0)),
            x[1].get("class", ""),
        )
    )
    return [r for _, r in scored[:top]]


def print_markdown(results: List[Dict], include_selectors: bool) -> None:
    if not results:
        print("No matching classes found.")
        return

    print(f"Found {len(results)} matching classes:\n")
    for rec in results:
        print(
            f"- `{rec['class']}` "
            f"(occurrences={rec.get('occurrences', 0)}, file={Path(rec['file']).name})"
        )
        if include_selectors:
            selectors = rec.get("selectors", [])[:5]
            for sel in selectors:
                print(f"  - selector: `{sel}`")


def main() -> int:
    parser = argparse.ArgumentParser(description="Query prebuilt CSS class index.")
    parser.add_argument("query", help="Natural query terms, e.g. 'checkbox' or 'grid search'")
    parser.add_argument(
        "--index",
        default="DevexpressXAFBlazorOtp.Blazor.Server/css-class-index/all-files.index.json",
        help="Path to aggregate index JSON",
    )
    parser.add_argument("--top", type=int, default=20, help="Max number of results")
    parser.add_argument(
        "--include-selectors",
        action="store_true",
        help="Print sample selectors for each matched class",
    )
    parser.add_argument(
        "--output",
        choices=["markdown", "json"],
        default="markdown",
        help="Output format",
    )
    args = parser.parse_args()

    index_path = Path(args.index)
    if not index_path.exists():
        raise FileNotFoundError(f"Index file not found: {index_path}")

    records = load_index(index_path)
    results = query(records, args.query, args.top)

    if args.output == "json":
        print(json.dumps(results, indent=2, ensure_ascii=False))
    else:
        print_markdown(results, args.include_selectors)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
