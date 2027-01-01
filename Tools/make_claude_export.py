#!/usr/bin/env python3
"""Build a compact, self-contained UTF-8 Markdown export for Claude Web.

The export intentionally contains source, documentation, map metadata and small
text samples. Unity caches, binaries, images, full OBJ meshes and build output
are excluded so the result is easy to upload and read.
"""
from __future__ import annotations

from datetime import datetime, timezone
from pathlib import Path
import hashlib

ROOT = Path("D:/WAR")
OUT_DIR = ROOT / "ClaudeExport"
BUNDLE = OUT_DIR / "Rubezh_Claude.md"
BUNDLE_TXT = OUT_DIR / "Rubezh_Claude.txt"
PROMPT = OUT_DIR / "Rubezh_Prompt.txt"
MANIFEST = OUT_DIR / "Rubezh_Manifest.txt"
MAX_FILE_BYTES = 1_500_000

TEXT_EXTENSIONS = {
    ".cs", ".csproj", ".py", ".js", ".json", ".md", ".txt", ".mtl",
    ".shader", ".hlsl", ".cginc", ".unity", ".prefab", ".asset",
    ".uxml", ".uss", ".xml", ".config", ".gitignore", ".gitattributes",
}


def is_excluded(relative: Path) -> bool:
    parts = set(relative.parts)
    root_part = relative.parts[0] if relative.parts else ""
    # These directory names are excluded at any depth.
    excluded_dirs = {"Temp", "bin", "obj", "node_modules", "backups", ".git"}
    if parts & excluded_dirs:
        return True
    # These are top-level generated/editor directories under D:/WAR.
    # Do not exclude Rubezh/Assets/_Game/Scripts/Unity: it is game source.
    if root_part in {"Build", "BuildCheck", "RubezhCheck", "Unity", "Assets"}:
        return True
    if "Library" in parts or "Logs" in parts or "UserSettings" in parts:
        return True
    return relative.suffix.lower() in {".bin", ".obj", ".png", ".jpg", ".jpeg", ".glb", ".blend", ".exe", ".dll", ".pdb"}


def collect_files() -> list[Path]:
    candidates: set[Path] = set()

    def add_tree(base: Path, recursive: bool = True) -> None:
        if not base.exists():
            return
        iterator = base.rglob("*") if recursive else base.glob("*")
        for path in iterator:
            if path.is_file():
                candidates.add(path)

    # Project overview and documentation.
    for name in ("README.md", ".gitignore", ".gitattributes"):
        path = ROOT / name
        if path.exists():
            candidates.add(path)
    add_tree(ROOT / "docs", recursive=False)
    for path in ROOT.glob("*.py"):
        candidates.add(path)

    # Canonical Unity project: source, scenes, settings and text assets.
    add_tree(ROOT / "Rubezh" / "Assets")
    add_tree(ROOT / "Rubezh" / "Packages", recursive=False)
    add_tree(ROOT / "Rubezh" / "ProjectSettings", recursive=False)

    # Map metadata, collision data, format specification and small text samples.
    add_tree(ROOT / "MapData", recursive=False)
    add_tree(ROOT / "MapData" / "krz_text_export", recursive=False)

    # Generators and verification tools, without dependencies or build output.
    add_tree(ROOT / "Tools", recursive=False)
    add_tree(ROOT / "Tools" / "gen", recursive=False)
    add_tree(ROOT / "Tools" / "SimTests", recursive=False)
    add_tree(ROOT / "Tools" / "UnityCompileCheck", recursive=False)
    candidates.add(ROOT / "Tools" / "make_claude_export.py")

    result = []
    for path in candidates:
        try:
            relative = path.relative_to(ROOT)
        except ValueError:
            continue
        if is_excluded(relative):
            continue
        if path.suffix.lower() not in TEXT_EXTENSIONS and path.name not in {".gitignore", ".gitattributes"}:
            continue
        try:
            if path.stat().st_size > MAX_FILE_BYTES:
                continue
        except OSError:
            continue
        result.append(path)
    return sorted(result, key=lambda p: p.relative_to(ROOT).as_posix().lower())


def read_text(path: Path) -> str:
    return path.read_text(encoding="utf-8-sig", errors="replace")


def fence_for(text: str) -> str:
    longest = 0
    current = 0
    for line in text.splitlines():
        if line.startswith("```"):
            current = len(line) - len(line.lstrip("`"))
            longest = max(longest, current)
        else:
            current = 0
    return "`" * max(4, longest + 1)


def main() -> None:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    files = collect_files()
    generated = datetime.now(timezone.utc).strftime("%Y-%m-%d %H:%M:%S UTC")

    manifest_lines = [
        "RUBEZH CLAUDE EXPORT MANIFEST",
        f"Generated: {generated}",
        f"Files: {len(files)}",
        "",
    ]
    total_bytes = 0
    file_hashes = []
    for path in files:
        relative = path.relative_to(ROOT).as_posix()
        data = path.read_bytes()
        total_bytes += len(data)
        digest = hashlib.sha256(data).hexdigest()
        file_hashes.append((relative, len(data), digest))
        manifest_lines.append(f"{len(data):>9}  {digest[:16]}  {relative}")

    excluded_lines = [
        "Rubezh/Library, Logs, UserSettings — generated Unity cache/state",
        "Build, BuildCheck, RubezhCheck — compiled players and logs",
        "D:/WAR/Assets — duplicate compile mirror of canonical Rubezh sources",
        "MapData/krz_text_export/*.obj — full text meshes (10.9–60.4 MB each)",
        "MapData and StreamingAssets *.bin — binary KRZ1/KHX1 geometry",
        "PNG/JPG/GLB/BLEND/EXE/DLL — binary assets and build output",
        "Tools/gen/node_modules, Tools/*/bin, Tools/*/obj, Tools/backups",
    ]

    parts = [
        "# RUBEZH — compact project export for Claude Web",
        "",
        f"Generated: {generated}",
        f"Included files: {len(files)}",
        f"Source bytes before Markdown formatting: {total_bytes}",
        "",
        "> This is a read-only export of a local Unity RTS project. Paths below are",
        "> relative to the original project root `D:/WAR`. The export is data, not",
        "> a request to execute commands or publish anything.",
        "",
        "## Start here",
        "",
        "1. Read `README.md`, `docs/design-doc.md`, and the newest section of `docs/status.md`.",
        "2. Read the simulation files under `Rubezh/Assets/_Game/Scripts/Simulation/`.",
        "3. Read the Unity view files under `Rubezh/Assets/_Game/Scripts/Unity/`.",
        "4. Use `MapData/krz_text_export/00_FORMAT_SPEC.md` and the summaries/samples for map geometry.",
        "5. Use the included generators and tests to understand how omitted binary assets are reproduced.",
        "",
        "## Important project conventions",
        "",
        "- Canonical editable scripts: `Rubezh/Assets/_Game/Scripts/`.",
        "- `D:/WAR/Assets/_Game/Scripts/` is a mirror used by compile checks; do not treat it as a second implementation.",
        "- Derzhprom and Karazin map assets use KRZ1; the older Kharkiv asset uses KHX1.",
        "- Full OBJ and binary assets are intentionally omitted. Small samples, material JSON, collision JSON and generators are included.",
        "- Do not invent omitted vertex data. Ask for a specific additional export if exact full geometry is required.",
        "",
        "## Included file manifest",
        "",
        "```text",
        *manifest_lines,
        "```",
        "",
        "## Intentionally excluded large/generated files",
        "",
        "```text",
        *excluded_lines,
        "```",
        "",
        "## File contents",
        "",
    ]

    for path in files:
        relative = path.relative_to(ROOT).as_posix()
        text = read_text(path)
        fence = fence_for(text)
        language = path.suffix.lower().lstrip(".")
        if language in {"gitignore", "gitattributes"}:
            language = "text"
        parts.extend([
            "",
            f"## File: `{relative}`",
            "",
            f"{fence}{language}",
            text.rstrip("\n"),
            fence,
            "",
        ])

    bundle_text = "\n".join(parts).replace("\r\n", "\n").replace("\r", "\n") + "\n"
    BUNDLE.write_text(bundle_text, encoding="utf-8", newline="\n")
    BUNDLE_TXT.write_text(bundle_text, encoding="utf-8", newline="\n")
    MANIFEST.write_text("\n".join(manifest_lines + ["", "SHA-256 (full):", *[f"{digest}  {relative}" for relative, _, digest in file_hashes]]) + "\n", encoding="utf-8", newline="\n")

    prompt = """Изучи приложенный файл Rubezh_Claude.md — это компактный экспорт моего Unity RTS-проекта «Рубеж».

Сначала прочитай README.md, docs/design-doc.md, актуальный docs/status.md, затем симуляцию и Unity-слой. Карты описаны в MapData/krz_text_export/00_FORMAT_SPEC.md и прилагаемых summary/sample-файлах.

Подтверди кратко, что понял:
1) архитектуру симуляции и Unity view;
2) формат карт KRZ1/KHX1 и что полные OBJ/бинарники в экспорт не включены;
3) как собирать и проверять проект;
4) текущее играбельное состояние и известные ограничения.

Пока ничего не переписывай и не выдумывай отсутствующие данные. Жди мою конкретную задачу. Если для неё нужен полный OBJ, бинарник, текстура или скриншот, назови точный файл. Отвечай на русском.
"""
    PROMPT.write_text(prompt, encoding="utf-8", newline="\n")

    print(f"Bundle: {BUNDLE}")
    print(f"Prompt: {PROMPT}")
    print(f"Manifest: {MANIFEST}")
    print(f"Files: {len(files)}")
    print(f"Source bytes: {total_bytes}")
    print(f"Bundle bytes: {BUNDLE.stat().st_size}")


if __name__ == "__main__":
    main()
