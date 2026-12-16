#!/usr/bin/env python3
"""Pruebas del empaquetado Windows sin Unity (solo usa la biblioteca estándar)."""

import hashlib
import importlib.util
from pathlib import Path
import struct
import subprocess
import sys
import tempfile
import unittest
import zipfile


ROOT = Path(__file__).resolve().parent.parent
SCRIPT = ROOT / "scripts" / "build-windows.py"
spec = importlib.util.spec_from_file_location("windows_build", SCRIPT)
module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(module)


def pe(path, machine=0x8664):
    path.parent.mkdir(parents=True, exist_ok=True)
    data = bytearray(72)
    data[:2] = b"MZ"
    struct.pack_into("<I", data, 60, 64)
    data[64:68] = b"PE\x00\x00"
    struct.pack_into("<H", data, 68, machine)
    path.write_bytes(data)


def fixture(root):
    pe(root / "lhorta.exe")
    pe(root / "UnityPlayer.dll")
    data = root / "lhorta_Data"
    data.mkdir(parents=True)
    (data / "boot.config").write_text("wait-for-native-debugger=0\n")
    (data / "Managed").mkdir()
    (data / "Managed" / "Assembly-CSharp.dll").write_bytes(b"managed")
    (root / "MonoBleedingEdge" / "EmbedRuntime").mkdir(parents=True)
    (root / "MonoBleedingEdge" / "EmbedRuntime" / "mono-2.0-bdwgc.dll").write_bytes(b"mono")
    (root / "UnityCrashHandler64.exe").write_bytes(b"crash-handler")


class WindowsPackaging(unittest.TestCase):
    def setUp(self):
        self.temporary = tempfile.TemporaryDirectory(prefix="lhorta-windows-test-")
        self.root = Path(self.temporary.name)
        self.source = self.root / "StandaloneWindows64"
        self.source.mkdir()
        self.dist = self.root / "dist"
        fixture(self.source)

    def tearDown(self):
        self.temporary.cleanup()

    def test_zip_contains_all_runtime_files_and_checksum(self):
        result = subprocess.run([sys.executable, str(SCRIPT), "--package-only", str(self.source), "--dist", str(self.dist)], capture_output=True, text=True)
        self.assertEqual(result.returncode, 0, result.stderr)
        archive = self.dist / f"{module.PACKAGE}.zip"
        with zipfile.ZipFile(archive) as zipped:
            self.assertIsNone(zipped.testzip())
            names = set(zipped.namelist())
            for entry in ("lhorta.exe", "UnityPlayer.dll", "lhorta_Data/boot.config", "lhorta_Data/Managed/Assembly-CSharp.dll",
                          "MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll", "UnityCrashHandler64.exe"):
                self.assertIn(f"{module.PACKAGE}/{entry}", names)
            self.assertTrue(all(name.startswith(module.PACKAGE + "/") for name in names))
        digest = hashlib.sha256(archive.read_bytes()).hexdigest()
        self.assertEqual((self.dist / f"{archive.name}.sha256").read_text(), f"{digest}  {archive.name}\n")

    def test_rejects_32_bit_executable_and_player(self):
        pe(self.source / "lhorta.exe", 0x014C)
        with self.assertRaisesRegex(ValueError, "Windows x86_64"):
            module.validate(self.source)
        pe(self.source / "lhorta.exe")
        pe(self.source / "UnityPlayer.dll", 0x014C)
        with self.assertRaisesRegex(ValueError, "Windows x86_64"):
            module.validate(self.source)

    def test_rejects_missing_data_player_and_runtime(self):
        (self.source / "lhorta_Data" / "boot.config").unlink()
        with self.assertRaisesRegex(ValueError, "boot.config"):
            module.validate(self.source)
        (self.source / "lhorta_Data" / "boot.config").write_text("test")
        (self.source / "UnityPlayer.dll").unlink()
        with self.assertRaisesRegex(ValueError, "UnityPlayer.dll"):
            module.validate(self.source)
        pe(self.source / "UnityPlayer.dll")
        (self.source / "MonoBleedingEdge" / "EmbedRuntime" / "mono-2.0-bdwgc.dll").unlink()
        (self.source / "MonoBleedingEdge" / "EmbedRuntime").rmdir()
        (self.source / "MonoBleedingEdge").rmdir()
        with self.assertRaisesRegex(ValueError, "runtime"):
            module.validate(self.source)
        (self.source / "GameAssembly.dll").write_bytes(b"il2cpp")
        self.assertEqual(module.validate(self.source).name, "lhorta.exe")

    def test_rejects_destination_inside_source(self):
        with self.assertRaisesRegex(ValueError, "dentro"):
            module.package(self.source, self.source / "dist")


if __name__ == "__main__":
    unittest.main(verbosity=2)
