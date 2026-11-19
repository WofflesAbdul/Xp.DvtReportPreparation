import json
import os
import re
import subprocess
import sys


VERSION_LABELS = {
    "version:patch",
    "version:minor",
    "version:major",
}

VERSION_PATTERN = re.compile(
    r"^v(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)$"
)

INITIAL_VERSION = (0, 9, 0)


def run_git(*arguments):
    return subprocess.run(
        ["git", *arguments],
        check=True,
        capture_output=True,
        text=True,
    ).stdout.strip()


def get_version_label(event):
    pull_request = event.get("pull_request")

    if pull_request is None or not pull_request.get("merged"):
        raise ValueError("The pull request was not merged.")

    labels = {
        label["name"]
        for label in pull_request.get("labels", [])
    }

    selected_labels = labels.intersection(VERSION_LABELS)

    if len(selected_labels) != 1:
        raise ValueError(
            "Exactly one version label is required: "
            "version:patch, version:minor, or version:major."
        )

    return next(iter(selected_labels))


def get_latest_version():
    tags = run_git("tag", "--merged", "HEAD", "--list").splitlines()
    versions = []

    for tag in tags:
        match = VERSION_PATTERN.fullmatch(tag)

        if match:
            versions.append(tuple(map(int, match.groups())))

    return max(versions, default=None)


def increment_version(version, label):
    major, minor, patch = version

    if label == "version:major":
        return major + 1, 0, 0

    if label == "version:minor":
        return major, minor + 1, 0

    return major, minor, patch + 1


def main():
    event_path = os.environ.get("GITHUB_EVENT_PATH")

    if not event_path:
        raise ValueError("GITHUB_EVENT_PATH is not available.")

    with open(event_path, encoding="utf-8") as event_file:
        event = json.load(event_file)

    label = get_version_label(event)

    tags_at_head = run_git("tag", "--points-at", "HEAD").splitlines()

    release_tags_at_head = [
        tag for tag in tags_at_head
        if VERSION_PATTERN.fullmatch(tag)
    ]

    if len(release_tags_at_head) > 1:
        raise ValueError("Multiple release tags already point at HEAD.")

    if release_tags_at_head:
        tag = release_tags_at_head[0]
        match = VERSION_PATTERN.fullmatch(tag)
        version = tuple(map(int, match.groups()))

        print(f"Reusing existing release tag: {tag}")

    else:
        latest_version = get_latest_version()

        if latest_version is None:
            version = INITIAL_VERSION
            print("Creating initial release version.")
        else:
            version = increment_version(latest_version, label)

        tag = "v{}.{}.{}".format(*version)

        if run_git("tag", "--list", tag):
            raise ValueError(f"Release tag already exists: {tag}")

        run_git("config", "user.name", "github-actions[bot]")
        run_git(
            "config",
            "user.email",
            "41898282+github-actions[bot]@users.noreply.github.com",
        )

        run_git("tag", "-a", tag, "-m", f"Release {tag}")
        run_git("push", "origin", tag)

        print(f"Created release tag: {tag}")

    output_path = os.environ.get("GITHUB_OUTPUT")

    if not output_path:
        raise ValueError("GITHUB_OUTPUT is not available.")

    version_string = ".".join(map(str, version))

    with open(output_path, "a", encoding="utf-8") as output_file:
        output_file.write(f"version={version_string}\n")
        output_file.write(f"tag={tag}\n")

    print(f"Version label: {label}")
    print(f"Release version: {version_string}")
    print(f"Release tag: {tag}")


if __name__ == "__main__":
    try:
        main()
    except Exception as error:
        print(f"Release tag creation failed: {error}", file=sys.stderr)
        sys.exit(1)
