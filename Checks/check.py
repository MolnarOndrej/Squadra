"""Checks a checkout of Squadra in a headless Unity editor of its own.

    python Checks/check.py tests     all Edit Mode tests, and the formatting of Assets/Squadra
    python Checks/check.py scenes    plays every scene for a few seconds and saves a picture of each

--project <path> checks another checkout than the one this script is in. --restore puts back the tracked
files that were unchanged before the run, so don't edit the checkout while it runs. Results, pictures and the editor's log go to Logs/Checks in the checkout. Exits
with 0 when everything passed, 1 when something failed and 2 when the check could not run.

It never touches an editor that is already open: when the checkout is open in one, it says so and stops.
The rule tests alone need no Unity: dotnet test Checks/RuleTests
"""

import argparse
import hashlib
import os
import re
import signal
import subprocess
import sys
import time
import xml.etree.ElementTree as ElementTree
from pathlib import Path

SHOWN = 20  # how many failures of a kind are printed before the rest are only counted


class CannotRun(Exception):
    """The check did not happen, which is neither a pass nor a fail."""


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("check", choices=["tests", "scenes"])
    parser.add_argument("--project", type=Path, default=Path(__file__).parent.parent, help="the checkout to check")
    parser.add_argument("--restore", action="store_true", help="put back the tracked files the run rewrote")
    parser.add_argument("--timeout", type=float, default=20, help="minutes before the editor is stopped (20)")
    options = parser.parse_args()
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

    project = options.project.resolve()
    started = time.monotonic()
    try:
        editor = find_editor(project)
        output = project / "Logs" / "Checks" / options.check
        output.mkdir(parents=True, exist_ok=True)
        for old in output.iterdir():
            old.unlink()

        before = changed_files(project)
        try:
            run = check_tests if options.check == "tests" else check_scenes
            passed = run(editor, project, output, options.timeout * 60)
        finally:
            report_rewritten(project, before, options.restore)
    except CannotRun as reason:
        print(f"NOT RUN: {reason}")
        return 2

    print(f"{'PASSED' if passed else 'FAILED'} in {time.monotonic() - started:.0f} s. Details: {output}")
    return 0 if passed else 1


# ---------------------------------------------------------------------------------- the checks


def check_tests(editor, project, output, timeout):
    # The format check only reads the sources, so it runs beside the editor.
    formatting = subprocess.Popen(
        ["dotnet", "format", "whitespace", "--folder", "Assets/Squadra", "--verify-no-changes"],
        cwd=project, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="utf-8", errors="replace")
    results = output / "results.xml"
    try:
        run_editor(editor, project, output, timeout, "-runTests", "-testPlatform", "EditMode", "-testResults", results)
    finally:
        format_output = formatting.communicate()[0]
    if not results.exists():
        raise CannotRun("the editor ended without test results.\n" + why_editor_ended(output))

    tests = ElementTree.parse(results).getroot()
    failed = [case for case in tests.iter("test-case") if case.get("result") == "Failed"]
    print(f"Edit Mode tests: {tests.get('passed')} of {tests.get('total')} passed, {len(failed)} failed, "
          f"{tests.get('skipped')} skipped, {tests.get('inconclusive')} inconclusive")
    print_some([f"{case.get('fullname')}\n{indent(case.findtext('failure/message', '').strip())}" for case in failed])

    problems = [line.strip() for line in format_output.splitlines() if "error" in line]
    formatted = formatting.returncode == 0
    print("Formatting: " + ("ok" if formatted else "FAILED"))
    if not formatted:
        print_some(problems or [format_output.strip()])
    return formatted and not failed and tests.get("result", "").startswith("Passed")


def check_scenes(editor, project, output, timeout):
    # Pictures from a cold shader cache can be wrong, so the run says when it may have had one.
    cold = not (project / "Library" / "ShaderCache").exists()
    code = run_editor(editor, project, output, timeout,
                      "-executeMethod", "Squadra.EditorTools.SceneSmokeCheck.Run", "-smokeOutput", output)
    report = output / "report.txt"
    if not report.exists():
        raise CannotRun("the editor ended without a report.\n" + why_editor_ended(output))

    print(report.read_text(encoding="utf-8-sig").rstrip())
    if cold:
        print("The shader cache was cold: run again before judging a look by these pictures.")
    return code == 0


# ---------------------------------------------------------------------------------- the editor


def find_editor(project):
    version_file = project / "ProjectSettings" / "ProjectVersion.txt"
    if not version_file.exists():
        raise CannotRun(f"{project} is not a Unity project.")
    if is_open(project):
        raise CannotRun(f"{project} is open in an editor. Check a worktree of its own, or use that editor (AGENTS.md > Verification).")

    version = re.search(r"m_EditorVersion: (\S+)", version_file.read_text()).group(1)
    editor = Path(os.environ.get("UNITY_EDITOR") or f"C:/Program Files/Unity/Hub/Editor/{version}/Editor/Unity.exe")
    if not editor.exists():
        raise CannotRun(f"Unity {version} is not at {editor}. Set UNITY_EDITOR to its executable.")
    return editor


def is_open(project):
    """A running editor holds its project's lock file; one left over from a crash can be opened."""
    try:
        with open(project / "Temp" / "UnityLockfile", "rb"):
            return False
    except FileNotFoundError:
        return False
    except PermissionError:
        return True


def run_editor(editor, project, output, timeout, *arguments):
    first = not (project / "Library").exists()
    print(f"Running {project} in a headless editor" + (", first importing it (about five minutes)" if first else "") + "...", flush=True)
    # Outside Windows the session of its own lets stop_editor reach the editor's workers; Windows ignores it.
    process = subprocess.Popen([editor, "-batchmode", "-projectPath", project, "-logFile", output / "editor.log", *arguments],
                               start_new_session=True)
    try:
        return process.wait(timeout)
    except BaseException as stop:
        stop_editor(process)
        if isinstance(stop, subprocess.TimeoutExpired):
            raise CannotRun(f"the editor was stopped after {timeout / 60:.0f} minutes.\n" + why_editor_ended(output)) from None
        raise


def stop_editor(process):
    """Stops only the editor started here and the workers it started, and returns once it has ended."""
    if os.name == "nt":
        subprocess.run(["taskkill", "/PID", str(process.pid), "/T", "/F"], capture_output=True)
    else:
        try:
            os.killpg(process.pid, signal.SIGKILL)
        except (ProcessLookupError, PermissionError):
            pass  # It has already ended; macOS reports that as a missing permission.
    process.wait()


def why_editor_ended(output):
    log = output / "editor.log"
    lines = log.read_text(encoding="utf-8", errors="replace").splitlines() if log.exists() else []
    errors = list(dict.fromkeys(line.strip() for line in lines if re.search(r"\berror CS\d+", line)))
    return indent("\n".join(errors[:SHOWN] or lines[-SHOWN:]))


# ---------------------------------------------------------------------------------- files Unity rewrites


def changed_files(project):
    """The files that differ from the index, with git's status and a hash that tells a second change apart."""
    status = subprocess.run(["git", "status", "--porcelain", "-z", "--no-renames", "--untracked-files=all"],
                            cwd=project, capture_output=True, check=True).stdout.decode("utf-8")
    files = {}
    for entry in filter(None, status.split("\0")):
        path = project / entry[3:]
        files[entry[3:]] = (entry[:2], hashlib.sha256(path.read_bytes()).hexdigest() if path.is_file() else None)
    return files


def report_rewritten(project, before, restore):
    after = changed_files(project)
    rewritten = [path for path in after if path not in before and after[path][0] != "??"]
    if rewritten and restore:
        subprocess.run(["git", "restore", "--", *rewritten], cwd=project, check=True)
    new = [path for path in after if path not in before and after[path][0] == "??"]
    # The GDK package makes this folder on entering Play Mode and leaves it behind empty.
    resources = project / "Assets" / "Resources"
    if restore and "Assets/Resources.meta" in new and resources.is_dir() and not any(resources.iterdir()):
        resources.rmdir()
        (project / "Assets" / "Resources.meta").unlink()
        new.remove("Assets/Resources.meta")
    for title, paths in [
        ("Restored" if restore else "Rewritten during the run (--restore puts these back)", rewritten),
        ("New files", new),
        ("Already changed before the run, and changed again by it", [path for path in after if path in before and after[path] != before[path]]),
    ]:
        if paths:
            print(f"{title}:\n" + indent("\n".join(paths)))


# ---------------------------------------------------------------------------------- printing


def print_some(items):
    for item in items[:SHOWN]:
        print(indent(item))
    if len(items) > SHOWN:
        print(f"  and {len(items) - SHOWN} more")


def indent(text):
    return "\n".join("  " + line for line in text.splitlines())


if __name__ == "__main__":
    sys.exit(main())
