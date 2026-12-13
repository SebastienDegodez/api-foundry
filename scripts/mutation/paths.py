"""The files the mutation scripts read and write: inside the repository, never elsewhere.

Their paths come from the command line and from the reports (memory branch, artifacts): a path that resolves outside the
folder it belongs to (`..`, an absolute path, a symbolic link) is refused rather than followed.
"""
import argparse
import os

REPOSITORY = os.path.realpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))


def inside(path, base=REPOSITORY):
    """The real path of `path` (relative to the working directory), refused when it is not inside `base`."""
    folder = os.path.realpath(base)
    resolved = os.path.realpath(path)
    if resolved != folder and not resolved.startswith(folder + os.sep):
        raise ValueError(f"{path} is outside {folder}")
    return resolved


def under(base, path):
    """The real path of `path` relative to `base` (a report's source path), refused when it leaves `base`."""
    return inside(os.path.join(os.path.realpath(base), path), base)


def repository_path(path):
    """An argparse type: a path inside the repository."""
    try:
        return inside(path)
    except ValueError as outside:
        raise argparse.ArgumentTypeError(str(outside)) from outside
