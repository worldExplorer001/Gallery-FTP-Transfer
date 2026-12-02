#!/usr/bin/env python3
"""Example integration for Gallery-FTP-Transfer using only the Python standard library."""

from __future__ import annotations

import argparse
import json
import pathlib
import subprocess
import sys


def main() -> int:
    parser = argparse.ArgumentParser(description="Gallery-FTP-Transfer automation example")
    parser.add_argument("--host", required=True)
    parser.add_argument("--port", default="auto")
    parser.add_argument("--user", default="")
    parser.add_argument("--password", default="")
    parser.add_argument("--destination", required=True)
    parser.add_argument("--operation", choices=("copy", "move"), default="copy")
    parser.add_argument("--folders", default="", help="Comma-separated folders; empty means all")
    parser.add_argument(
        "--types",
        default="图片,视频,音频,文档,压缩包,安装包",
        help="Comma-separated categories",
    )
    parser.add_argument("--yes", action="store_true", help="Required for move")
    parser.add_argument("--silent", action="store_true")
    args = parser.parse_args()

    if args.operation == "move" and not args.yes:
        parser.error("--yes is required for move")

    repository_root = pathlib.Path(__file__).resolve().parents[2]
    exe = repository_root / "Gallery-FTP-Transfer.exe"
    if not exe.exists():
        print(f"Executable not found: {exe}", file=sys.stderr)
        return 2

    destination = pathlib.Path(args.destination)
    destination.mkdir(parents=True, exist_ok=True)
    result_path = destination / ".galleryftp-result.json"
    status_path = destination / ".galleryftp-progress.json"
    report_dir = destination / "scan-report"

    command = [
        str(exe),
        "--automation",
        "--host",
        args.host,
        "--port",
        args.port,
        "--user",
        args.user,
        "--password",
        args.password,
        "--destination",
        str(destination),
        "--operation",
        args.operation,
        "--types",
        args.types,
        "--result-json",
        str(result_path),
        "--status-json",
        str(status_path),
        "--report-dir",
        str(report_dir),
    ]
    if args.folders:
        command.extend(["--folders", args.folders])
    if args.operation == "move":
        command.append("--yes")
    if args.silent:
        command.append("--silent")

    creation_flags = getattr(subprocess, "CREATE_NO_WINDOW", 0)
    process = subprocess.run(command, check=False, creationflags=creation_flags)
    if result_path.exists():
        data = json.loads(result_path.read_text(encoding="utf-8-sig"))
        print(json.dumps(data, ensure_ascii=False, indent=2))
    else:
        print("Automation finished without a result file.", file=sys.stderr)
    return process.returncode


if __name__ == "__main__":
    raise SystemExit(main())
