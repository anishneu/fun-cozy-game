"""Repository checks that need no Unity install (run by .github/workflows/checks.yml).

- Every tracked file and folder under Assets/ has its .meta, and no .meta is left behind
  without its asset (a missing .meta makes Unity regenerate the GUID and breaks references).
- Every scene in the build settings exists.
- Local links and images in the Markdown docs point at files that exist.
- No tracked file is near GitHub's 100 MB limit.

Run locally from the repo root:  python .github/scripts/check_project.py
"""
import os
import re
import subprocess
import sys

MAX_MB = 50

errors, warnings = [], []


def tracked():
    out = subprocess.run(["git", "ls-files", "-z"], capture_output=True, check=True).stdout
    return [p for p in out.decode("utf-8").split("\0") if p]


def check_metas(files):
    files = [f for f in files if f.startswith("Assets/")]
    have = set(files)
    assets = [f for f in files if not f.endswith(".meta")]
    folders = set()
    for f in assets:
        d = os.path.dirname(f)
        while d and d != "Assets":
            folders.add(d)
            d = os.path.dirname(d)
    for f in assets:
        if f + ".meta" not in have:
            errors.append(f"missing .meta: {f}")
    for d in sorted(folders):
        if d + ".meta" not in have:
            errors.append(f"missing folder .meta: {d}")
    for m in (f for f in files if f.endswith(".meta")):
        target = m[: -len(".meta")]
        if target not in have and target not in folders:
            # an empty folder's .meta is harmless (git keeps no empty folders); a .meta for a file that is gone is not
            is_folder = "folderAsset: yes" in open(m, encoding="utf-8", errors="replace").read()
            if is_folder:
                warnings.append(f"empty folder (only its .meta is tracked): {target}")
            else:
                errors.append(f".meta without its asset: {m}")


def check_build_scenes():
    path = "ProjectSettings/EditorBuildSettings.asset"
    if not os.path.exists(path):
        return
    text = open(path, encoding="utf-8").read()
    for scene in re.findall(r"path: (Assets/\S+\.unity)", text):
        if not os.path.exists(scene):
            errors.append(f"build settings scene not found: {scene}")


LINK = re.compile(r"""\]\(([^)\s]+)\)|\bsrc="([^"]+)\"""")


def check_doc_links(files):
    for doc in (f for f in files if f.endswith(".md")):
        base = os.path.dirname(doc)
        for n, line in enumerate(open(doc, encoding="utf-8"), 1):
            for a, b in LINK.findall(line):
                target = (a or b).split("#")[0]
                if not target or re.match(r"^[a-z]+:", target):
                    continue  # anchors, http(s), mailto
                if not os.path.exists(os.path.normpath(os.path.join(base, target))):
                    errors.append(f"{doc}:{n}: broken link {target}")


def check_sizes(files):
    for f in files:
        if os.path.isfile(f) and os.path.getsize(f) > MAX_MB * 1024 * 1024:
            errors.append(f"file over {MAX_MB} MB: {f} ({os.path.getsize(f) / 1048576:.1f} MB)")


def main():
    files = tracked()
    check_metas(files)
    check_build_scenes()
    check_doc_links(files)
    check_sizes(files)
    gh = os.environ.get("GITHUB_ACTIONS") == "true"
    for w in warnings:
        print(f"::warning::{w}" if gh else f"warning: {w}")
    for e in errors:
        print(f"::error::{e}" if gh else f"error: {e}")
    print(f"{len(files)} tracked files checked: {len(errors)} errors, {len(warnings)} warnings")
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
