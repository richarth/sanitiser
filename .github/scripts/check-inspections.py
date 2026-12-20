#!/usr/bin/env python3
"""Fail if a JetBrains `inspectcode` XML report contains warnings or errors we care about.

Usage: check-inspections.py <report.xml>

Rider/ReSharper reports each issue once per target framework, so issues are de-duplicated. The test-site
projects are skipped: their Razor views produce analyser noise that does not reflect real build errors.
"""
import sys
import xml.etree.ElementTree as ET

FAIL_SEVERITIES = {"WARNING", "ERROR"}

# Issue types to skip. CheckNamespace flags the lowercase 'sanitisers'/'services'/'collections' namespaces, which
# are pending a rename; remove it from this set once that lands so the check starts guarding it too.
IGNORED_TYPES = {"CheckNamespace"}

# Path fragment identifying projects that are not shipped code.
SKIPPED_PATH_FRAGMENT = "TestSite"


def main(report_path: str) -> int:
    root = ET.parse(report_path).getroot()
    severities = {t.get("Id"): t.get("Severity") for t in root.iter("IssueType")}

    issues = set()
    for issue in root.iter("Issue"):
        type_id = issue.get("TypeId")
        file = issue.get("File") or ""
        if (
            severities.get(type_id) not in FAIL_SEVERITIES
            or type_id in IGNORED_TYPES
            or SKIPPED_PATH_FRAGMENT in file
        ):
            continue
        issues.add((file.replace("\\", "/"), int(issue.get("Line") or 0), type_id, issue.get("Message") or ""))

    for file, line, type_id, message in sorted(issues):
        print(f"::error file=src/{file},line={line}::{type_id}: {message}")

    print(f"{len(issues)} inspection issue(s) at warning level or above.")
    return 1 if issues else 0


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    sys.exit(main(sys.argv[1]))
