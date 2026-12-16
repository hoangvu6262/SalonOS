"""Create local-only credentials without replacing an existing environment file."""
from pathlib import Path
import secrets

root = Path(__file__).resolve().parents[1]
target = root / ".env"
if target.exists():
    print("Existing .env retained.")
else:
    content = (root / ".env.example").read_text()
    for key in ("SALONOS_DB_PASSWORD", "SALONOS_APP_PASSWORD"):
        content = content.replace(f"{key}=\n", f"{key}={secrets.token_urlsafe(32)}\n")
    with target.open("x") as file:
        target.chmod(0o600)
        file.write(content)
    print("Created private .env with generated local credentials.")
