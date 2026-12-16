#!/usr/bin/env python3
"""Compila o empaqueta L'horta para Windows x86_64; no necesita paquetes de Python."""

import argparse
import hashlib
import os
from pathlib import Path
import platform
import shutil
import struct
import subprocess
import sys
import tempfile
import zipfile


ROOT = Path(__file__).resolve().parent.parent
PROJECT = ROOT / "tierra"
BUILD = ROOT / "build" / "StandaloneWindows64"
PACKAGE = "lhorta-windows-x86_64"


def find_unity():
    override = os.environ.get("UNITY_EDITOR")
    if override:
        editor = Path(override).expanduser()
        if not editor.is_file():
            raise ValueError(f"UNITY_EDITOR no es un archivo: {editor}")
        return editor

    version = ""
    for line in (PROJECT / "ProjectSettings" / "ProjectVersion.txt").read_text().splitlines():
        if line.startswith("m_EditorVersion:"):
            version = line.partition(":")[2].strip()
            break
    if not version:
        raise ValueError("No se pudo leer la versión de Unity del proyecto.")

    if platform.system() == "Windows":
        roots = [Path(os.environ[key]) for key in ("ProgramFiles", "ProgramW6432", "ProgramFiles(x86)") if os.environ.get(key)]
        roots.append(Path("C:/Program Files"))
        candidates = [root / "Unity" / "Hub" / "Editor" / version / "Editor" / "Unity.exe" for root in roots]
        candidates.extend(Path(path) / "Unity.exe" for path in ("C:/Program Files/Unity/Editor", "C:/Unity/Editor"))
    elif platform.system() == "Darwin":
        candidates = [Path("/Applications/Unity/Hub/Editor") / version / "Unity.app/Contents/MacOS/Unity",
                      Path.home() / "Applications/Unity/Hub/Editor" / version / "Unity.app/Contents/MacOS/Unity"]
    else:
        candidates = [Path.home() / "Unity/Hub/Editor" / version / "Editor/Unity",
                      Path.home() / "Unity/Hub/Editor" / version / "Unity",
                      Path("/opt/unity/Editor/Unity"), Path("/opt/Unity/Editor/Unity"),
                      Path("/opt/unity/editors") / version / "Editor/Unity"]
    for name in ("Unity", "unity-editor"):
        command = shutil.which(name)
        if command:
            candidates.append(Path(command))
    for candidate in candidates:
        if candidate.is_file() and (platform.system() == "Windows" or os.access(candidate, os.X_OK)):
            return candidate
    raise ValueError(f"No se encontró Unity {version}. Instala Windows Build Support o define UNITY_EDITOR.")


def lookup(directory, name):
    if directory is None or not directory.is_dir():
        return None
    exact = directory / name
    if exact.exists():
        return exact
    return next((child for child in directory.iterdir() if child.name.casefold() == name.casefold()), None)


def pe_architecture(path):
    with path.open("rb") as file:
        header = file.read(64)
        if len(header) < 64 or header[:2] != b"MZ":
            raise ValueError(f"{path.name} no es un ejecutable PE de Windows")
        offset = struct.unpack_from("<I", header, 60)[0]
        file.seek(offset)
        header = file.read(6)
    if len(header) != 6 or header[:4] != b"PE\x00\x00":
        raise ValueError(f"{path.name} no contiene una cabecera PE válida")
    return struct.unpack_from("<H", header, 4)[0]


def validate(source):
    if not source.is_dir():
        raise ValueError(f"No existe el directorio de compilación: {source}")
    executable = lookup(source, "lhorta.exe")
    if executable is None or not executable.is_file():
        raise ValueError(f"No se encontró lhorta.exe en {source}")
    player = lookup(source, "UnityPlayer.dll")
    if player is None or not player.is_file():
        raise ValueError(f"Falta UnityPlayer.dll en {source}")
    data = lookup(source, "lhorta_Data")
    boot = lookup(data, "boot.config")
    if data is None or not data.is_dir() or boot is None or not boot.is_file():
        raise ValueError(f"Falta lhorta_Data/boot.config en {source}; no se debe distribuir solo el .exe")
    for binary in (executable, player):
        if pe_architecture(binary) != 0x8664:
            raise ValueError(f"{binary.name} no es Windows x86_64 (AMD64)")
    mono = lookup(source, "MonoBleedingEdge")
    il2cpp = lookup(source, "GameAssembly.dll")
    if not (mono is not None and mono.is_dir()) and not (il2cpp is not None and il2cpp.is_file()):
        raise ValueError("Falta el runtime de Unity (MonoBleedingEdge o GameAssembly.dll)")
    return executable


def package(source, destination):
    source, destination = source.resolve(), destination.resolve()
    executable = validate(source)
    if destination == source or source in destination.parents:
        raise ValueError("El directorio de salida no puede estar dentro de la compilación")
    destination.mkdir(parents=True, exist_ok=True)
    archive = destination / f"{PACKAGE}.zip"
    with tempfile.TemporaryDirectory(prefix=".lhorta-windows-", dir=destination) as temporary:
        temporary = Path(temporary)
        staged = temporary / archive.name
        with zipfile.ZipFile(staged, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as zipped:
            for current, directories, files in os.walk(source):
                directories.sort()
                for name in sorted(files):
                    path = Path(current) / name
                    if path.is_symlink():
                        raise ValueError(f"No se pueden empaquetar enlaces simbólicos: {path}")
                    zipped.write(path, Path(PACKAGE) / path.relative_to(source))
        with zipfile.ZipFile(staged) as zipped:
            if zipped.testzip() is not None:
                raise ValueError("El ZIP contiene entradas dañadas")
        digest = hashlib.sha256()
        with staged.open("rb") as file:
            for chunk in iter(lambda: file.read(1024 * 1024), b""):
                digest.update(chunk)
        checksum = temporary / f"{archive.name}.sha256"
        checksum.write_text(f"{digest.hexdigest()}  {archive.name}\n", encoding="ascii")
        staged.replace(archive)
        checksum.replace(destination / checksum.name)
    print(f"Paquete: {archive}\nSHA-256: {archive}.sha256\nEjecutable: {executable.name} (Windows AMD64)")


def build(destination):
    editor = find_unity()
    log = ROOT / "build" / "unity-windows.log"
    log.parent.mkdir(parents=True, exist_ok=True)
    if log.exists():
        log.unlink()
    if BUILD.exists():
        shutil.rmtree(BUILD)
    BUILD.mkdir(parents=True)
    print(f"Compilando Windows x86_64 con {editor}...", flush=True)
    command = [str(editor), "-batchmode", "-nographics", "-quit", "-projectPath", str(PROJECT),
               "-buildTarget", "StandaloneWindows64", "-executeMethod", "PuzleCultivos.Build.WindowsBuild.Build",
               "-customBuildPath", str(BUILD / "lhorta.exe"), "-logFile", str(log)]
    try:
        subprocess.run(command, check=True)
        package(BUILD, destination)
    except (OSError, ValueError, subprocess.CalledProcessError):
        if log.exists():
            print("\n".join(log.read_text(errors="replace").splitlines()[-60:]), file=sys.stderr)
        raise


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--package-only", type=Path, metavar="DIRECTORIO", help="Valida y empaqueta una compilación ya realizada (sin Unity)")
    parser.add_argument("--dist", type=Path, default=Path(os.environ.get("DIST_DIR", str(ROOT / "dist"))), help="Directorio de salida (por defecto: dist/)")
    args = parser.parse_args()
    try:
        if args.package_only:
            package(args.package_only, args.dist)
        else:
            build(args.dist)
        return 0
    except (OSError, ValueError, zipfile.BadZipFile) as error:
        print(f"WINDOWS ERROR: {error}", file=sys.stderr)
        return 1
    except subprocess.CalledProcessError as error:
        print(f"WINDOWS ERROR: Unity terminó con código {error.returncode}.", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
