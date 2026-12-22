"""Run with python -m unittest discover -s scripts."""
from pathlib import Path
import runpy
import tempfile
import unittest
from unittest.mock import patch

setup = runpy.run_path(str(Path(__file__).with_name("setup-local.py")), run_name="setup_local")
TOPIC = "projects/demo-project/topics/salonos-gmail"


class LocalSetupTests(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.root = Path(directory.name)
        self.env = self.root / ".env"
        (self.root / ".env.example").write_text(
            "SALONOS_DB_PASSWORD=\nSALONOS_APP_PASSWORD=\nGMAIL_TOPIC=\nGMAIL_PULL_SUBSCRIPTION=\n")
        self.adc = self.root / "User Data" / "application_default_credentials.json"

    def configure(self, windows=False, topic=None, create=False):
        setup["configure"](self.root, self.adc, windows, topic, create)
        return self.env.read_bytes()

    def test_new_without_adc_creates_and_preserves_passwords(self):
        first = self.configure(topic=TOPIC)
        self.assertNotIn(b"COMPOSE_FILE=", first)
        self.assertNotIn(b"SALONOS_DB_PASSWORD=\n", first)
        self.assertEqual(first, self.configure())

    def test_mac_existing_password_and_crlf_retained(self):
        original = b"# keep\r\nSALONOS_DB_PASSWORD=abc=def\r\nGMAIL_CLIENT_SECRET=sample\r\n"
        self.env.write_bytes(original)
        self.adc.parent.mkdir()
        self.adc.touch()
        data = self.configure(topic=TOPIC)
        self.assertTrue(data.startswith(original))
        self.assertIn(b"COMPOSE_FILE=compose.yaml:compose.gmail-local.yaml\r\n", data)
        self.assertIn(b"projects/demo-project/subscriptions/salonos-gmail-local", data)
        self.assertEqual(data, self.configure())

    def test_windows_path_and_subscription(self):
        with patch.dict("os.environ", {"APPDATA": "C:/Users/Local User/AppData/Roaming"}):
            self.assertEqual(setup["adc_path"](True).as_posix(),
                             "C:/Users/Local User/AppData/Roaming/gcloud/application_default_credentials.json")
        self.adc.parent.mkdir()
        self.adc.touch()
        data = self.configure(True, TOPIC)
        self.assertIn(b"COMPOSE_FILE=compose.yaml;compose.gmail-local.yaml", data)
        self.assertIn(b"GMAIL_ADC_FILE=" + self.adc.as_posix().encode(), data)
        self.assertIn(b"subscriptions/salonos-gmail-windows", data)

    def test_switch_from_mac_to_windows_with_missing_adc(self):
        self.env.write_text(f"GMAIL_TOPIC={TOPIC}\nGMAIL_ADC_FILE=/missing/credentials.json\n"
                             "COMPOSE_FILE=compose.yaml:compose.gmail-local.yaml\n"
                             "GMAIL_PULL_SUBSCRIPTION=projects/demo-project/subscriptions/salonos-gmail-local\n")
        self.assertNotIn(b"compose.gmail-local.yaml", self.configure(True))
        self.adc.parent.mkdir()
        self.adc.touch()
        data = self.configure(True)
        self.assertIn(b"subscriptions/salonos-gmail-windows", data)
        self.assertIn(b"COMPOSE_FILE=compose.yaml;compose.gmail-local.yaml", data)
        self.assertNotIn(b"/missing/", data)

    def test_existing_subscription_does_not_create_another(self):
        self.adc.parent.mkdir()
        self.adc.touch()
        with patch("shutil.which", return_value="gcloud.cmd"), patch("subprocess.run") as run:
            run.return_value.stdout = TOPIC + "\t\n"
            self.configure(True, TOPIC, True)
            run.assert_called_once()
            run.return_value.stdout = TOPIC + "\thttps://example.org"
            with self.assertRaises(SystemExit):
                self.configure(True, TOPIC, True)

    def test_custom_configuration_remains_unchanged(self):
        self.adc.parent.mkdir()
        self.adc.touch()
        data = (f"GMAIL_TOPIC={TOPIC}\nGMAIL_PULL_SUBSCRIPTION=projects/demo-project/subscriptions/custom\n"
                f"GMAIL_ADC_FILE={self.adc.as_posix()}\nCOMPOSE_FILE=compose.yaml:custom.yaml\n").encode()
        self.env.write_bytes(data)
        self.assertEqual(data, self.configure())

    def test_explicit_creation_uses_project_and_topic(self):
        self.adc.parent.mkdir()
        self.adc.touch()
        with patch("shutil.which", return_value="gcloud.cmd"), patch("subprocess.run") as run:
            run.return_value.stdout = ""
            self.configure(True, TOPIC, True)
            args = run.call_args.args[0]
            self.assertEqual(args[0], "gcloud.cmd")
            self.assertIn("create", args)
            self.assertIn("projects/demo-project/subscriptions/salonos-gmail-windows", args)
            self.assertIn("--topic=" + TOPIC, args)


if __name__ == "__main__":
    unittest.main()
