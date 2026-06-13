#!/usr/bin/env python3
"""
One-shot Razor migration: rewrite every
   <span class="material-symbols-outlined [extras]" style="...">name</span>
into
   <Icon Name="name" Class="extras" Style="..." />

Run from the FitX repo root:
   python scripts/migrate-icons.py

Safe to re-run — the pattern only matches the legacy <span> shape.
"""
import re, sys, os

ROOT = os.path.join(os.path.dirname(__file__), "..", "src", "FitX.Client", "Pages")
LAYOUT = os.path.join(os.path.dirname(__file__), "..", "src", "FitX.Client", "Layout")
COMPONENTS = os.path.join(os.path.dirname(__file__), "..", "src", "FitX.Client", "Components")

# (class? style?) variants. We split into a single regex with optional groups.
PATTERN = re.compile(
    r'<span\s+class="material-symbols-outlined(?P<extra>[^"]*)"(?:\s+style="(?P<style>[^"]*)")?\s*>'
    r'(?P<name>[a-z0-9_]+)'
    r'</span>',
    re.IGNORECASE
)

def replace_match(m):
    name  = m.group("name")
    extra = (m.group("extra") or "").strip()
    style = m.group("style")

    parts = [f'Name="{name}"']
    if extra:
        parts.append(f'Class="{extra}"')
    if style:
        parts.append(f'Style="{style}"')
    return "<Icon " + " ".join(parts) + " />"


def migrate(path):
    with open(path, "r", encoding="utf-8") as f:
        src = f.read()
    new = PATTERN.sub(replace_match, src)
    if new != src:
        with open(path, "w", encoding="utf-8") as f:
            f.write(new)
        return True
    return False


def walk(root):
    changed = 0
    visited = 0
    for dirpath, _, files in os.walk(root):
        for fn in files:
            if not fn.endswith(".razor"):
                continue
            visited += 1
            p = os.path.join(dirpath, fn)
            if migrate(p):
                changed += 1
                print(f"  - rewrote {os.path.relpath(p, os.path.dirname(__file__) + '/..')}")
    return visited, changed


total_visited = 0
total_changed = 0
for d in (ROOT, LAYOUT, COMPONENTS):
    if os.path.isdir(d):
        print(f"Scanning {os.path.relpath(d, os.path.dirname(__file__) + '/..')} …")
        v, c = walk(d)
        total_visited += v
        total_changed += c

print(f"\nVisited {total_visited} .razor files, rewrote {total_changed}.")
