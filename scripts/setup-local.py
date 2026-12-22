"""Create local credentials and configure Gmail StreamingPull for this machine."""
import argparse
import os
from pathlib import Path
import re
import secrets
import shutil
import subprocess


def adc_path(windows):
    if windows:
        base = Path(os.environ.get("APPDATA") or Path.home() / "AppData" / "Roaming")
    else:
        base = Path.home() / ".config"
    return base / "gcloud" / "application_default_credentials.json"


def ensure_subscription(topic, subscription):
    # gcloud is a command script on Windows. Only pass validated resource names.
    if not re.fullmatch(r"projects/[a-z0-9-]+/subscriptions/[A-Za-z][A-Za-z0-9._~-]+", subscription):
        raise SystemExit("Check GMAIL_PULL_SUBSCRIPTION before creating a subscription.")
    cli = shutil.which("gcloud")
    if not cli:
        raise SystemExit("Install Google Cloud CLI first.")
    project = subscription.split("/")[1]
    command = [cli, "pubsub", "subscriptions"]
    try:
        result = subprocess.run(command + ["list", "--project=" + project,
                                "--filter=name=" + subscription, "--format=value(topic,pushConfig.pushEndpoint)"],
                                capture_output=True, text=True, check=True)
        existing = result.stdout.strip()
        if len(existing.split()) > 1:
            raise SystemExit("Expected a Pull subscription. The existing subscription has a push endpoint.")
        if existing and existing != topic:
            raise SystemExit("The existing subscription uses another topic.")
        if not existing:
            subprocess.run(command + ["create", subscription, "--topic=" + topic], check=True)
    except (FileNotFoundError, subprocess.CalledProcessError):
        raise SystemExit("Check Google Cloud CLI login and permission to list or create subscriptions.") from None


def configure(root, adc, windows, topic=None, create=False):
    target = root / ".env"
    new = not target.exists()
    original = (root / ".env.example" if new else target).read_bytes()
    newline = "\r\n" if b"\r\n" in original else "\n"
    lines = original.decode("utf-8").splitlines(keepends=True)
    entries = {}
    for index, line in enumerate(lines):
        key, sep, value = line.partition("=")
        if sep and not key.lstrip().startswith("#"):
            entries[key.strip()] = (index, value.strip().strip("\"'"))

    def read(key):
        return entries.get(key, (None, ""))[1]

    def put(key, value):
        if read(key) == value:
            return
        entry = f"{key}={value}{newline}"
        if key in entries:
            lines[entries[key][0]] = entry
        else:
            if lines and not lines[-1].endswith("\n"):
                lines[-1] += newline
            lines.append(entry)

    if new:
        for key in ("SALONOS_DB_PASSWORD", "SALONOS_APP_PASSWORD"):
            put(key, secrets.token_urlsafe(32))

    topic = topic or read("GMAIL_TOPIC")
    if topic:
        match = re.fullmatch(r"projects/([a-z0-9-]+)/topics/([A-Za-z][A-Za-z0-9._~-]+)", topic)
        if not match:
            raise SystemExit("Expected GMAIL_TOPIC=projects/PROJECT/topics/TOPIC.")
        project, name = match.groups()
        put("GMAIL_TOPIC", topic)
        prefix = f"projects/{project}/subscriptions/{name}-"
        subscription = read("GMAIL_PULL_SUBSCRIPTION")
        if not subscription or subscription in (prefix + "local", prefix + "windows"):
            subscription = prefix + ("windows" if windows else "local")
        configured = read("GMAIL_ADC_FILE")
        if configured and Path(configured).is_file():
            adc = Path(configured)
        separator = ";" if windows else ":"
        overlay = separator.join(("compose.yaml", "compose.gmail-local.yaml"))
        managed = read("COMPOSE_FILE") in ("", "compose.yaml:compose.gmail-local.yaml",
                                          "compose.yaml;compose.gmail-local.yaml")
        if adc.is_file():
            if create:
                ensure_subscription(topic, subscription)
            put("GMAIL_PULL_SUBSCRIPTION", subscription)
            put("GMAIL_ADC_FILE", adc.as_posix())
            if managed:
                put("COMPOSE_FILE", overlay)
            print(f"Local Pull subscription: {subscription}")
        elif create:
            raise SystemExit("Run gcloud auth application-default login first.")
        else:
            if managed and read("COMPOSE_FILE"):
                put("COMPOSE_FILE", "")
            print("No local ADC file. Run gcloud auth application-default login and rerun setup.")
    elif create:
        raise SystemExit("Set GMAIL_TOPIC or pass --topic projects/PROJECT/topics/TOPIC.")

    content = "".join(lines).encode("utf-8")
    if new:
        with target.open("xb") as file:
            target.chmod(0o600)
            file.write(content)
        print("Created private .env with local credentials.")
    elif content != original:
        target.write_bytes(content)
        print("Updated local Gmail settings in .env.")
    else:
        print("Existing .env retained.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--topic", help="Gmail topic in projects/PROJECT/topics/TOPIC format")
    parser.add_argument("--create-subscription", action="store_true", help="Create the Pull subscription using gcloud if missing")
    args = parser.parse_args()
    windows = os.name == "nt"
    configure(Path(__file__).resolve().parents[1], adc_path(windows), windows, args.topic, args.create_subscription)
