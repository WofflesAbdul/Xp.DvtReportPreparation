import json
import os
import sys


VERSION_LABELS = {
    "version:patch",
    "version:minor",
    "version:major",
}


def main():
    event_path = os.environ.get("GITHUB_EVENT_PATH")

    if not event_path:
        raise ValueError("GITHUB_EVENT_PATH is not available.")

    with open(event_path, encoding="utf-8") as event_file:
        event = json.load(event_file)

    pull_request = event.get("pull_request")

    if pull_request is None:
        raise ValueError("Pull request information was not found.")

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

    print(
        "Version label validation successful: "
        f"{next(iter(selected_labels))}"
    )


if __name__ == "__main__":
    try:
        main()
    except Exception as error:
        print(
            f"Version label validation failed: {error}",
            file=sys.stderr,
        )
        sys.exit(1)
