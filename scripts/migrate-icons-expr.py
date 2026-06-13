#!/usr/bin/env python3
"""
Second-pass migration: handle Razor-expression icon names that the first
pass skipped, e.g.:
    <span class="material-symbols-outlined">@MealIcon(m.MealType)</span>
    <span class="material-symbols-outlined dd-icon">@Icon</span>
    <span class="material-symbols-outlined">@(cond ? "a" : "b")</span>

Becomes:
    <Icon Name="@MealIcon(m.MealType)" />
    <Icon Name="@Icon" Class="dd-icon" />
    <Icon Name="@(cond ? "a" : "b")" />

Run after migrate-icons.py.
"""
import re, os

ROOT = os.path.join(os.path.dirname(__file__), "..", "src", "FitX.Client")

# Match anything between the > and </span> as long as it starts with @.
# Non-greedy, single line so we don't slurp across multiple spans.
PATTERN = re.compile(
    r'<span\s+class="material-symbols-outlined(?P<extra>[^"]*)"(?:\s+style="(?P<style>[^"]*)")?\s*>'
    r'(?P<expr>@[^<]+)'
    r'</span>'
)

def replace_match(m):
    expr  = m.group("expr").strip()
    extra = (m.group("extra") or "").strip()
    style = m.group("style")
    parts = [f'Name="{expr}"']
    if extra:
        parts.append(f'Class="{extra}"')
    if style:
        parts.append(f'Style="{style}"')
    return "<Icon " + " ".join(parts) + " />"

changed_files = 0
for dirpath, _, files in os.walk(ROOT):
    for fn in files:
        if not fn.endswith(".razor"):
            continue
        p = os.path.join(dirpath, fn)
        with open(p, "r", encoding="utf-8") as f:
            src = f.read()
        new = PATTERN.sub(replace_match, src)
        if new != src:
            with open(p, "w", encoding="utf-8") as f:
                f.write(new)
            changed_files += 1
            print(f"  - {os.path.relpath(p, os.path.dirname(__file__) + '/..')}")

print(f"\nRewrote {changed_files} files.")
