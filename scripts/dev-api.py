"""Run the API locally with credentials from the generated .env (no shell eval)."""
from pathlib import Path
import os
import subprocess

root = Path(__file__).resolve().parents[1]
settings = dict(line.split("=", 1) for line in (root / ".env").read_text().splitlines()
                if line and not line.startswith("#"))
env = os.environ.copy()
env["ConnectionStrings__SalonOS"] = (
    f"Host=localhost;Port={settings['SALONOS_DB_PORT']};Database=salonos;"
    f"Username=salonos_app;Password={settings['SALONOS_APP_PASSWORD']}"
)
env["ASPNETCORE_URLS"] = f"http://localhost:{settings['SALONOS_API_PORT']}"
env["ASPNETCORE_ENVIRONMENT"] = "Development"
raise SystemExit(subprocess.call([
    "dotnet", "run", "--no-launch-profile", "--project",
    str(root / "server/src/SalonOS.Api/SalonOS.Api.csproj"),
], cwd=root, env=env))
