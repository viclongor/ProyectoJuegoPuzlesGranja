#!/usr/bin/env python3
"""Prueba el ejecutable Linux con un anfitrión y dos clientes en la misma máquina."""

import argparse
import ipaddress
import os
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import time


READY = re.compile(r"LAN_TEST_HOST_READY ([A-Z0-9]{7}) ([0-9.]+)")
ROUND = re.compile(r"LAN_TEST_(?:HOST|CLIENT)_ROUND(?: [A-Za-z0-9_]+)? ([0-9]+:[0-9]+:[^\s]+)")


def contenido(path):
    try:
        return path.read_text(errors="replace")
    except FileNotFoundError:
        return ""


def esperar(procesos, condicion, segundos):
    limite = time.monotonic() + segundos
    while time.monotonic() < limite:
        for nombre, (proceso, log, salida) in procesos.items():
            texto = contenido(log) + contenido(salida)
            if "LAN_TEST_ERROR" in texto:
                raise RuntimeError(f"{nombre}: " + next(line for line in texto.splitlines() if "LAN_TEST_ERROR" in line))
            if proceso.poll() is not None:
                raise RuntimeError(f"{nombre} terminó antes de tiempo (código {proceso.returncode})")
        if condicion():
            return
        time.sleep(0.2)
    raise RuntimeError("Tiempo de espera agotado")


def iniciar(ejecutable, carpeta, nombre, modo, extra):
    log = carpeta / f"{nombre}.log"
    salida = carpeta / f"{nombre}.stdout.log"
    if log.exists(): log.unlink()
    home = carpeta / f"home-{nombre}"
    home.mkdir(parents=True, exist_ok=True)
    env = os.environ.copy()
    env["HOME"] = str(home)
    env["XDG_CONFIG_HOME"] = str(home / ".config")
    with salida.open("w") as out:
        proceso = subprocess.Popen(
            [str(ejecutable), "-batchmode", "-nographics", "-logFile", str(log), "-lan-test", modo, *extra],
            cwd=ejecutable.parent,
            stdout=out,
            stderr=subprocess.STDOUT,
            env=env,
        )
    return proceso, log, salida


def firma(texto):
    encontrado = ROUND.search(texto)
    return encontrado.group(1) if encontrado else None


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("build", type=Path, help="Directorio con lhorta.x86_64")
    parser.add_argument("--timeout", type=int, default=60, help="Tiempo máximo por fase, en segundos")
    parser.add_argument("--logs", type=Path, help="Directorio para los logs (por defecto un directorio temporal)")
    args = parser.parse_args()
    build = args.build.resolve()
    ejecutable = next((build / name for name in ("lhorta.x86_64", "lhorta", "tierra.x86_64", "tierra") if (build / name).is_file()), None)
    if ejecutable is None:
        parser.error(f"No se encontró lhorta.x86_64 en {build}")
    logs = (args.logs or Path(tempfile.mkdtemp(prefix="lhorta-lan-test-"))).resolve()
    logs.mkdir(parents=True, exist_ok=True)
    print(f"Logs de la prueba: {logs}", flush=True)
    procesos = {}
    try:
        procesos["host"] = iniciar(ejecutable, logs, "host", "host", ["-lan-players", "3", "-lan-points"])
        esperar(procesos, lambda: READY.search(contenido(procesos["host"][1])), args.timeout)
        codigo, ip = READY.search(contenido(procesos["host"][1])).groups()
        ipaddress.IPv4Address(ip)
        if int(codigo, 36) != int(ipaddress.IPv4Address(ip)):
            raise RuntimeError(f"El código {codigo} no corresponde a la IP {ip}")
        print(f"Sala LAN: código {codigo}, IP {ip}, UDP 7777", flush=True)

        procesos["cliente-codigo"] = iniciar(ejecutable, logs, "cliente-codigo", "client", ["-lan-name", "Codigo", "-lan-address", codigo, "-lan-points"])
        procesos["cliente-ip"] = iniciar(ejecutable, logs, "cliente-ip", "client", ["-lan-name", "IP", "-lan-address", ip, "-lan-points"])

        def completado():
            host = contenido(procesos["host"][1])
            por_codigo = contenido(procesos["cliente-codigo"][1])
            por_ip = contenido(procesos["cliente-ip"][1])
            return ("LAN_TEST_HOST_JOINED 3" in host and "LAN_TEST_CLIENT_JOINED Codigo" in por_codigo and
                    "LAN_TEST_CLIENT_JOINED IP" in por_ip and firma(host) and firma(por_codigo) and firma(por_ip))

        esperar(procesos, completado, args.timeout)
        firmas = [firma(contenido(procesos[nombre][1])) for nombre in ("host", "cliente-codigo", "cliente-ip")]
        if len(set(firmas)) != 1:
            raise RuntimeError(f"Los puzles no coinciden: {firmas}")
        esperar(procesos, lambda: all("LAN_TEST_POINTS_OK" in contenido(procesos[n][1]) for n in procesos), args.timeout)
        print("LAN OK: anfitrión + 2 clientes; mismo puzle; puntos por tiempo sincronizados.", flush=True)
        return 0
    except Exception as error:
        print(f"LAN ERROR: {error}", file=sys.stderr)
        for nombre, (_, log, salida) in procesos.items():
            for path in (log, salida):
                texto = contenido(path)
                if texto:
                    print(f"--- {nombre}: {path.name} ---", file=sys.stderr)
                    lineas = texto.splitlines()
                    relevantes = [linea for linea in lineas if 'LAN_TEST' in linea or 'Exception' in linea or 'Error' in linea or 'error CS' in linea]
                    seleccion = list(dict.fromkeys(relevantes + lineas[-15:]))
                    print("\n".join(seleccion), file=sys.stderr)
        return 1
    finally:
        for _, (proceso, _, _) in reversed(list(procesos.items())):
            if proceso.poll() is None:
                proceso.terminate()
        for _, (proceso, _, _) in reversed(list(procesos.items())):
            try:
                proceso.wait(timeout=5)
            except subprocess.TimeoutExpired:
                proceso.kill()
                proceso.wait(timeout=5)


if __name__ == "__main__":
    sys.exit(main())
