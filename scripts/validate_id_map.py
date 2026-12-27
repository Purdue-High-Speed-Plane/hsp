#!/usr/bin/env python3
"""Validate handbook/teamcenter/id-map.csv. Usage: python scripts/validate_id_map.py [path]"""
import csv, re, sys
from collections import Counter

PATH = sys.argv[1] if len(sys.argv) > 1 else "handbook/teamcenter/id-map.csv"
COLUMNS = ["item_id", "name", "team", "owner", "status", "revision", "notes"]
PREFIX = {"Wings": "WNG", "Fuselage": "FUS", "Avionics": "AVI",
          "Launch and Recovery": "GOR", "Propulsion": "PRP", "Plane": ""}
STATUS = {"planned", "in work", "in review", "released", "obsolete"}

errors = []
with open(PATH, newline="", encoding="utf-8") as f:
    rows = list(csv.DictReader(f))
    if rows and list(rows[0].keys()) != COLUMNS:
        errors.append(f"header must be {COLUMNS}")
    ids = Counter(r["item_id"] for r in rows)
    names = Counter(r["name"] for r in rows)
    for n, r in enumerate(rows, start=2):
        where = f"line {n} ({r['item_id']} {r['name']})"
        if not re.fullmatch(r"\d{6}", r["item_id"]):
            errors.append(f"{where}: item_id must be 6 digits")
        if ids[r["item_id"]] > 1:
            errors.append(f"{where}: duplicate item_id")
        if names[r["name"]] > 1:
            errors.append(f"{where}: duplicate name")
        if not r["name"].startswith("P3_"):
            errors.append(f"{where}: name must start with P3_")
        team = r["team"]
        if team not in PREFIX:
            errors.append(f"{where}: unknown team '{team}'")
        elif PREFIX[team] and not r["name"].startswith(f"P3_{PREFIX[team]}_"):
            errors.append(f"{where}: name should start with P3_{PREFIX[team]}_")
        if not r["owner"].strip():
            errors.append(f"{where}: owner missing")
        if r["status"] not in STATUS:
            errors.append(f"{where}: status must be one of {sorted(STATUS)}")

if errors:
    print("\n".join(errors))
    sys.exit(1)
print(f"id-map OK ({len(rows)} rows)")
