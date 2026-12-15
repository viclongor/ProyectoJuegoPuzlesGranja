#!/usr/bin/env python3
"""Comprueba el orden de mundos, verano e invierno y, opcionalmente, ejecuta Unity."""

import argparse
import os
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import time


ROOT = Path(__file__).resolve().parent.parent
LEVELS = ROOT / "tierra/Assets/Assets/Scripts/Levels.cs"
RADIO = 2
# Coordenadas de las soluciones: (x, fila desde arriba), como en Levels.cs.
SOLUCIONES = [
    [(1, 1), (3, 1)],
    [(4, 1), (2, 2)],
    [(2, 2), (4, 2), (8, 2)],
    [(1, 2), (4, 2), (8, 2), (12, 2)],
    [(1, 1), (1, 2), (5, 2), (6, 2)],
    [(1, 1), (7, 1), (2, 2), (6, 2)],
    [(2, 0), (7, 1), (4, 3), (1, 4), (6, 4)],
    [(1, 1), (7, 1), (2, 2), (4, 3), (2, 4), (6, 4)],
    [(1, 1), (11, 1), (5, 2), (7, 2), (2, 4), (10, 4)],
    [(3, 1), (8, 1), (10, 2), (2, 3), (6, 3), (3, 5), (8, 5), (10, 5)],
]
SOLUCIONES_INVIERNO = [
    [(1, 1), (5, 1)],
    [(1, 2), (5, 2)],
    [(1, 1), (6, 2), (2, 3)],
    [(1, 2), (4, 2), (7, 2)],
    [(2, 2), (6, 2), (2, 4), (6, 4)],
    [(3, 2), (9, 2), (2, 3), (7, 3)],
    [(2, 1), (3, 2), (8, 2), (2, 4), (7, 5)],
    [(2, 1), (5, 2), (10, 2), (5, 4), (10, 4), (2, 5)],
    [(2, 1), (6, 2), (10, 2), (2, 4), (5, 5), (9, 5), (11, 5)],
    [(1, 1), (12, 1), (4, 2), (8, 2), (2, 4), (3, 5), (12, 5), (7, 6)],
]
MUNDOS = {"Primavera": 0, "Verano": 1, "Otono": 2, "Invierno": 3}


def tipo(filas, x, y):
    if y < 0 or y >= len(filas) or x < 0 or x >= len(filas[y]):
        return "#"
    return filas[y][x]


def fertil(c):
    return c in (".", "A")


def pop(n):
    return n.bit_count() if hasattr(int, "bit_count") else bin(n).count("1")


def alcanza(filas, origen, destino):
    wx, wy = origen
    tx, ty = destino
    dx, dy = tx - wx, ty - wy
    distancia = max(abs(dx), abs(dy))
    if distancia > RADIO:
        return False
    if distancia <= 1:
        return True

    def eje(d):
        return (1, 1) if d == 2 else (-1, -1) if d == -2 else (0, 1) if d == 1 else (-1, 0) if d == -1 else (0, 0)

    ax0, ax1 = eje(dx)
    ay0, ay1 = eje(dy)
    return not any(tipo(filas, wx + a, wy + b) == "M" for a in range(ax0, ax1 + 1) for b in range(ay0, ay1 + 1))


def fuentes(filas, x, y, cubos):
    if not fertil(tipo(filas, x, y)):
        return 0
    return sum(1 for c in set(cubos) if fertil(tipo(filas, *c)) and alcanza(filas, c, (x, y)))


def solucion(filas, cubos):
    if len(set(cubos)) != len(cubos) or any(not fertil(tipo(filas, *c)) for c in cubos):
        return False
    return all(not fertil(c) or fuentes(filas, x, y, cubos) >= (2 if c == "A" else 1)
               for y, fila in enumerate(filas) for x, c in enumerate(fila))


def datos(filas):
    celdas = [(x, y) for y, fila in enumerate(filas) for x, c in enumerate(fila) if fertil(c)]
    cubre = [sum(1 << j for j, destino in enumerate(celdas) if alcanza(filas, origen, destino)) for origen in celdas]
    aridas = sum(1 << i for i, (x, y) in enumerate(celdas) if filas[y][x] == "A")
    return celdas, cubre, aridas


def minimo(filas, limite=250000):
    celdas, cubre, aridas = datos(filas)
    n = len(celdas)
    if not n:
        return 0
    todo = (1 << n) - 1
    opciones = [sum(1 << c for c in range(n) if cubre[c] >> t & 1) for t in range(n)]
    if any(pop(opciones[t]) < (2 if aridas >> t & 1 else 1) for t in range(n)):
        return -1

    def siguiente(resto, una, cobertura):
        segunda = cobertura & una
        primera = cobertura & aridas & resto & ~una
        return resto & ~(cobertura & ~aridas) & ~segunda, (una & ~segunda) | primera

    def prioridad(c, variante):
        return c if variante == 0 else (c + variante * 13) % n

    mejor = 999
    for variante in range(8):
        resto, una, usados, cuenta = todo, 0, 0, 0
        while resto:
            elegido, maximo = -1, -1
            for c in range(n):
                if usados >> c & 1:
                    continue
                g = pop(cubre[c] & resto) * 3 + pop(cubre[c] & resto & aridas & ~una) * (variante % 3)
                if g > maximo or (g == maximo and elegido >= 0 and prioridad(c, variante) < prioridad(elegido, variante)):
                    maximo, elegido = g, c
            if elegido < 0 or maximo <= 0:
                return -1
            usados |= 1 << elegido
            cuenta += 1
            resto, una = siguiente(resto, una, cubre[elegido])
        for c in reversed(range(n)):
            if not usados >> c & 1:
                continue
            necesario = any(cubre[c] >> t & 1 and pop(opciones[t] & usados) <= (2 if aridas >> t & 1 else 1) for t in range(n))
            if not necesario:
                usados &= ~(1 << c)
                cuenta -= 1
        mejor = min(mejor, cuenta)

    nodos = 0

    def buscar(resto, una, disponible, usados):
        nonlocal nodos, mejor
        nodos += 1
        if nodos > limite:
            return
        if not resto:
            mejor = min(mejor, usados)
            return
        if usados >= mejor:
            return
        deficit = pop(resto) + pop(resto & aridas & ~una)
        maximo = max((pop(cubre[c] & resto) for c in range(n) if disponible >> c & 1), default=0)
        if not maximo or usados + (deficit + maximo - 1) // maximo >= mejor:
            return
        elegida, menos, necesidad = -1, 999999, 1
        for t in range(n):
            if not resto >> t & 1:
                continue
            falta = 2 if aridas >> t & 1 and not una >> t & 1 else 1
            k = pop(opciones[t] & disponible)
            if k < falta:
                return
            if k - falta < menos or (k - falta == menos and falta > necesidad):
                menos, elegida, necesidad = k - falta, t, falta
        if usados + necesidad >= mejor:
            return
        ocupados, empaquetados = 0, 0
        for vuelta in range(2):
            for t in range(n):
                if not resto >> t & 1:
                    continue
                falta = 2 if aridas >> t & 1 and not una >> t & 1 else 1
                if (vuelta == 0 and falta != 2) or (vuelta == 1 and falta != 1):
                    continue
                opts = opciones[t] & disponible
                if opts & ocupados:
                    continue
                ocupados |= opts
                empaquetados += falta
        if usados + empaquetados >= mejor:
            return
        orden = [c for c in range(n) if opciones[elegida] >> c & 1 and disponible >> c & 1]
        orden.sort(key=lambda c: (-(3 * pop(cubre[c] & resto) + pop(cubre[c] & resto & aridas & ~una)), c))
        restantes = disponible
        for c in orden:
            restantes &= ~(1 << c)
            nr, nu = siguiente(resto, una, cubre[c])
            buscar(nr, nu, restantes, usados + 1)
            if nodos > limite:
                return

    buscar(todo, 0, todo, 0)
    return mejor


def niveles():
    texto = LEVELS.read_text()
    assert 'nombre = "Verano"' in texto and 'verano = true' in texto, "Verano no está registrado"
    assert 'nombre = "Invierno"' in texto and 'invierno = true' in texto, "Invierno no está registrado"
    patron = r'new LevelData \{ nombre = "([^"]+)", cubos = (\d+), mundo = (Primavera|Verano|Otono|Invierno|\d+), filas = new\[\] \{(.*?)\}\}'
    return [(nombre, int(cubos), MUNDOS[mundo] if mundo in MUNDOS else int(mundo), re.findall(r'"([.#AM]+)"', filas))
            for nombre, cubos, mundo, filas in re.findall(patron, texto, re.S)]


def comprobar(condicion, mensaje):
    if not condicion:
        raise AssertionError(mensaje)


def estaticas():
    todos = niveles()
    comprobar(len(todos) == 50, f"Se esperaban 50 niveles, hay {len(todos)}")
    comprobar([sum(l[2] == m for l in todos) for m in range(4)] == [20, 10, 10, 10], "Conteo de mundos")
    comprobar([l[2] for l in todos] == [0] * 20 + [1] * 10 + [2] * 10 + [3] * 10, "Orden Primavera → Verano → Otoño → Invierno")
    comprobar(all(len(set(map(len, l[3]))) == 1 and all(c in '.#AM' for f in l[3] for c in f) for l in todos), "Mapas rectangulares y símbolos válidos")
    texto = LEVELS.read_text()
    comprobar(re.findall(r'new MundoData \{ nombre = "([^"]+)"', texto) == ["Primavera", "Verano", "Otoño", "Invierno"], "Orden del selector y los datos de mundos")
    verano = [l for l in todos if l[2] == MUNDOS["Verano"]]
    otono = [l for l in todos if l[2] == MUNDOS["Otono"]]
    invierno = [l for l in todos if l[2] == MUNDOS["Invierno"]]
    comprobar([l[1] for l in verano] == [2, 2, 3, 4, 4, 4, 5, 6, 6, 8], "Progresión de cubos de verano")
    comprobar([l[1] for l in invierno] == [2, 2, 3, 3, 4, 4, 5, 6, 7, 8], "Progresión de cubos de invierno")
    comprobar(all(any('M' in fila for fila in l[3]) for l in otono), "Otoño conserva los muros")
    comprobar(all(not any('M' in fila for fila in l[3]) for l in verano), "Verano no tiene muros bloqueantes")
    comprobar(all(not any(c in 'AM' for fila in l[3] for c in fila) for l in invierno), "Invierno no tiene tierra árida ni muros")
    comprobar(fuentes([".A."], 1, 0, [(1, 0)]) == 1, "El cubo propio cuenta una vez")
    comprobar(not solucion([".A."], [(1, 0)]), "Un cubo propio no moja la tierra árida")
    comprobar(not solucion([".A."], [(0, 0), (0, 0)]), "El mismo cubo no cuenta dos veces")
    comprobar(solucion([".A."], [(0, 0), (2, 0)]), "Dos cubos distintos mojan la tierra árida")
    comprobar(solucion(["..."], [(1, 0)]), "La tierra normal sigue necesitando un cubo")
    comprobar(minimo(["A"]) == -1, "Tierra árida aislada imposible")
    comprobar(minimo([".A."]) == 2, "Mínimo de dos cubos")
    muro = [".M.A."]
    comprobar(not alcanza(muro, (0, 0), (2, 0)), "El muro corta el agua")
    comprobar(alcanza(muro, (3, 0), (2, 0)), "El agua llega desde el otro lado")
    comprobar(minimo(muro) == 3, "El muro afecta al segundo cubo")
    comprobar(not solucion(muro, [(0, 0), (2, 0)]), "Un cubo al otro lado del muro no cuenta")
    comprobar(solucion(muro, [(0, 0), (2, 0), (3, 0)]), "Solución con muro")
    comprobar(not alcanza(["...", ".M.", "..."], (0, 0), (2, 1)), "El muro corta diagonales torcidas")
    for (nombre, cubos, _, filas), testigos in zip(verano, SOLUCIONES):
        comprobar(len(set(map(len, filas))) == 1, f"{nombre}: filas de distinto tamaño")
        comprobar(any("A" in fila for fila in filas) and any("." in fila for fila in filas), f"{nombre}: tierra normal y árida")
        comprobar(len(testigos) == cubos and solucion(filas, testigos), f"{nombre}: solución inválida")
        resultado = minimo(filas)
        comprobar(resultado == cubos, f"{nombre}: mínimo {resultado}, esperado {cubos}")
    for (nombre, cubos, _, filas), testigos in zip(invierno, SOLUCIONES_INVIERNO):
        comprobar(len(set(map(len, filas))) == 1, f"{nombre}: filas de distinto tamaño")
        comprobar(len(testigos) == cubos and solucion(filas, testigos), f"{nombre}: solución inválida")
        resultado = minimo(filas)
        comprobar(resultado == cubos, f"{nombre}: mínimo {resultado}, esperado {cubos}")
    comprobar(alcanza([".#."], (0, 0), (2, 0)), "Las rocas normales no bloquean el agua")
    print("MUNDOS ESTÁTICO OK: 50 niveles; verano sin muros, 2 cubos distintos; invierno sin árida ni muros, soluciones y mínimos.", flush=True)


def contenido(path):
    try:
        return path.read_text(errors="replace")
    except FileNotFoundError:
        return ""


def ejecutable(build, timeout, logs):
    build = build.resolve()
    juego = next((build / nombre for nombre in ("tierra.x86_64", "tierra") if (build / nombre).is_file()), None)
    if juego is None:
        raise RuntimeError(f"No se encontró tierra.x86_64 en {build}")
    logs = (logs or Path(tempfile.mkdtemp(prefix="tierra-verano-test-"))).resolve()
    logs.mkdir(parents=True, exist_ok=True)
    log, salida = logs / "verano.log", logs / "verano.stdout.log"
    if log.exists(): log.unlink()
    home = logs / "home"
    home.mkdir(parents=True, exist_ok=True)
    env = os.environ.copy()
    env["HOME"] = str(home)
    env["XDG_CONFIG_HOME"] = str(home / ".config")
    print(f"Log de la prueba: {log}", flush=True)
    with salida.open("w") as out:
        proceso = subprocess.Popen([str(juego), "-batchmode", "-nographics", "-logFile", str(log), "-mundos-test"],
                                   cwd=juego.parent, stdout=out, stderr=subprocess.STDOUT, env=env)
    try:
        limite = time.monotonic() + timeout
        while time.monotonic() < limite:
            texto = contenido(log) + contenido(salida)
            if "MUNDOS_TEST_FAIL" in texto:
                raise RuntimeError(next(linea for linea in texto.splitlines() if "MUNDOS_TEST_FAIL" in linea))
            if "MUNDOS_TEST_OK 50" in texto:
                try:
                    proceso.wait(timeout=5)
                except subprocess.TimeoutExpired:
                    pass
                print("MUNDOS UNITY OK: orden y guardado; 20 niveles de verano/invierno resueltos; hielo, reinicio y supervivencia.", flush=True)
                return
            if proceso.poll() is not None:
                raise RuntimeError(f"El ejecutable terminó sin resultado (código {proceso.returncode})")
            time.sleep(0.2)
        raise RuntimeError("Tiempo de espera agotado")
    except Exception as error:
        for path in (log, salida):
            texto = contenido(path)
            if texto:
                print(f"--- {path.name} ---", file=sys.stderr)
                print("\n".join(texto.splitlines()[-35:]), file=sys.stderr)
        raise error
    finally:
        if proceso.poll() is None:
            proceso.terminate()
        try:
            proceso.wait(timeout=5)
        except subprocess.TimeoutExpired:
            proceso.kill()
            proceso.wait(timeout=5)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--player", type=Path, help="Directorio con tierra.x86_64; ejecuta también la prueba en Unity")
    parser.add_argument("--timeout", type=int, default=90)
    parser.add_argument("--logs", type=Path, help="Directorio opcional para el log del ejecutable")
    args = parser.parse_args()
    try:
        estaticas()
        if args.player:
            ejecutable(args.player, args.timeout, args.logs)
        return 0
    except Exception as error:
        print(f"MUNDOS ERROR: {error}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
