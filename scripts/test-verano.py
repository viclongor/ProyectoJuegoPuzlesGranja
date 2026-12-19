#!/usr/bin/env python3
"""Comprueba la campaña de 90 niveles, el menú y sus reglas y, opcionalmente, ejecuta Unity."""

import argparse
import json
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
MUNDOS = {"Primavera": 0, "Verano": 1, "Otono": 2, "Invierno": 3, "Extra": 4}

SOLUCIONES_PRIMAVERA = [
    [(4, 2), (2, 3)],
    [(1, 2), (5, 2), (3, 3)],
    [(0, 2), (5, 2), (3, 3)],
    [(7, 0), (1, 2), (1, 4), (6, 4)],
    [(2, 1), (7, 1), (2, 5), (7, 6)],
    [(7, 1), (2, 2), (2, 6), (7, 6)],
    [(7, 0), (2, 2), (2, 5), (7, 5)],
    [(3, 1), (7, 1), (9, 4), (2, 5), (7, 6)],
    [(2, 2), (9, 2), (7, 4), (2, 6), (9, 6)],
    [(2, 2), (6, 2), (11, 2), (2, 7), (7, 7), (10, 7)],
    [(2, 2), (7, 2), (12, 2), (1, 7), (6, 7), (10, 7)],
    [(2, 2), (8, 2), (13, 2), (6, 4), (2, 7), (11, 7), (6, 9)],
    [(1, 2), (6, 2), (11, 2), (2, 7), (7, 7), (12, 7)],
    [(6, 2), (11, 2), (1, 3), (2, 7), (7, 7), (11, 7)],
    [(3, 0), (8, 2), (13, 2), (2, 4), (8, 4), (13, 7), (2, 9), (8, 9), (13, 9)],
    [(2, 1), (12, 1), (7, 2), (2, 6), (7, 6), (12, 6), (2, 10), (7, 10), (12, 10)],
    [(2, 1), (7, 2), (11, 2), (2, 6), (7, 6), (11, 6), (6, 9), (1, 10), (11, 11)],
    [(2, 1), (7, 2), (12, 2), (2, 6), (7, 7), (12, 7), (2, 9), (12, 10), (7, 11)],
    [(2, 2), (7, 2), (12, 2), (7, 5), (12, 5), (2, 6), (7, 9), (12, 10), (2, 11)],
    [(2, 0), (7, 1), (12, 1), (2, 5), (7, 5), (12, 6), (2, 10), (7, 10), (12, 10)],
]
SOLUCIONES_OTONO = [
    [(3, 2), (1, 3), (5, 4)],
    [(0, 2), (3, 2), (4, 3)],
    [(5, 1), (2, 3), (4, 3), (7, 4)],
    [(0, 2), (4, 2), (8, 2), (1, 6), (6, 6)],
    [(7, 0), (2, 1), (7, 4), (2, 6), (7, 7)],
    [(0, 1), (4, 2), (7, 2), (2, 5), (7, 7)],
    [(2, 0), (7, 1), (8, 3), (7, 4), (2, 5), (4, 7)],
    [(2, 2), (4, 2), (9, 2), (2, 6), (7, 6), (11, 6), (8, 8)],
    [(10, 1), (2, 2), (5, 2), (10, 6), (0, 7), (4, 7), (9, 7)],
    [(11, 0), (1, 2), (6, 2), (11, 2), (2, 7), (6, 7), (11, 7)],
    [(7, 0), (2, 2), (6, 2), (12, 2), (2, 5), (10, 5), (5, 6)],
    [(2, 2), (7, 2), (10, 2), (2, 4), (2, 5), (7, 6), (12, 6), (3, 8)],
    [(6, 0), (0, 1), (11, 2), (5, 3), (5, 5), (10, 5), (11, 5), (2, 6)],
    [(0, 1), (4, 1), (6, 2), (11, 2), (3, 4), (2, 6), (7, 6), (13, 6), (11, 7)],
    [(12, 1), (2, 2), (7, 2), (5, 4), (10, 4), (14, 5), (2, 6), (12, 6), (8, 8)],
    [(10, 1), (14, 1), (1, 2), (6, 2), (6, 5), (8, 5), (13, 6), (1, 7), (10, 8), (5, 9)],
    [(7, 1), (0, 2), (3, 2), (10, 2), (14, 2), (5, 6), (1, 7), (6, 7), (9, 7), (13, 7)],
    [(10, 0), (1, 1), (5, 2), (14, 2), (2, 5), (9, 5), (13, 6), (2, 7), (7, 7), (11, 8), (14, 9)],
    [(5, 1), (8, 1), (2, 2), (13, 2), (9, 3), (6, 4), (1, 5), (13, 6), (7, 8), (12, 8), (2, 9)],
    [(9, 0), (13, 0), (2, 1), (5, 2), (7, 3), (9, 4), (13, 4), (2, 5), (7, 8), (15, 8), (2, 9), (11, 9)],
]
SOLUCIONES_EXTRA = [
    [(1, 0), (0, 2), (7, 2), (12, 2), (12, 3), (1, 4), (6, 4), (7, 6), (12, 6), (2, 7), (12, 7), (4, 9), (7, 9)],
    [(7, 0), (0, 2), (2, 2), (6, 2), (12, 2), (11, 3), (4, 6), (13, 6), (1, 7), (7, 7), (12, 7), (3, 8), (10, 8)],
    [(7, 1), (3, 2), (12, 2), (8, 3), (12, 3), (8, 4), (2, 5), (1, 6), (1, 8), (3, 8), (5, 8), (10, 8), (12, 8), (4, 9)],
    [(1, 0), (3, 0), (5, 2), (8, 2), (13, 2), (14, 2), (10, 3), (2, 4), (0, 7), (8, 7), (14, 7), (6, 8), (11, 8), (2, 9)],
    [(5, 0), (0, 1), (1, 2), (6, 2), (10, 2), (15, 2), (7, 3), (13, 3), (2, 5), (7, 6), (12, 7), (8, 8), (13, 8), (0, 9), (4, 9)],
    [(2, 0), (14, 0), (6, 1), (0, 2), (11, 2), (15, 2), (8, 3), (13, 3), (3, 5), (11, 7), (2, 8), (5, 8), (9, 8), (13, 8), (3, 10)],
    [(9, 0), (16, 1), (2, 2), (7, 2), (12, 2), (14, 2), (2, 3), (4, 4), (7, 6), (9, 7), (14, 7), (15, 7), (2, 8), (9, 8), (7, 10), (14, 10)],
    [(5, 1), (14, 1), (1, 2), (3, 2), (10, 2), (14, 2), (7, 3), (7, 4), (12, 4), (2, 6), (1, 7), (6, 9), (8, 9), (12, 9), (14, 9), (2, 11)],
    [(5, 0), (2, 1), (10, 1), (14, 2), (4, 3), (9, 3), (0, 4), (5, 4), (14, 4), (8, 8), (12, 8), (1, 9), (3, 9), (8, 9), (13, 9), (15, 9), (2, 11)],
    [(9, 0), (0, 1), (4, 2), (12, 2), (16, 2), (7, 3), (2, 4), (8, 4), (0, 5), (9, 6), (14, 6), (14, 7), (2, 9), (7, 9), (11, 9), (2, 10), (14, 11), (15, 11)],
]
SOLUCIONES += [
    [(2, 1), (7, 1), (10, 1), (10, 2), (2, 4), (7, 4), (10, 4), (10, 5)],
    [(2, 0), (7, 1), (0, 2), (11, 2), (8, 3), (2, 5), (5, 5), (10, 5)],
    [(2, 1), (7, 2), (9, 2), (3, 3), (12, 3), (1, 5), (4, 5), (7, 5), (11, 5)],
    [(6, 1), (11, 1), (1, 2), (9, 3), (4, 5), (2, 6), (6, 6), (10, 6), (11, 6)],
    [(12, 1), (2, 2), (6, 2), (7, 2), (3, 5), (6, 6), (12, 6), (2, 7), (8, 7), (14, 7)],
    [(2, 1), (9, 1), (2, 2), (7, 2), (12, 2), (11, 6), (2, 7), (5, 7), (8, 7), (12, 7)],
    [(11, 0), (7, 1), (2, 2), (7, 2), (2, 3), (12, 3), (7, 6), (2, 7), (3, 7), (7, 7), (12, 7)],
    [(2, 2), (3, 2), (8, 2), (9, 2), (13, 2), (3, 5), (2, 7), (6, 7), (8, 7), (11, 7), (13, 7)],
    [(3, 1), (2, 2), (8, 2), (12, 2), (14, 2), (3, 4), (8, 7), (12, 7), (2, 8), (3, 8), (7, 8), (13, 8)],
    [(7, 1), (2, 2), (12, 2), (2, 3), (7, 3), (13, 3), (8, 4), (13, 7), (2, 8), (3, 8), (7, 8), (12, 8)],
]
SOLUCIONES_INVIERNO += [
    [(13, 1), (2, 2), (5, 2), (8, 2), (5, 5), (2, 6), (8, 6), (12, 6)],
    [(2, 2), (6, 2), (9, 2), (13, 2), (2, 6), (5, 6), (8, 6), (13, 6)],
    [(1, 1), (7, 2), (10, 2), (14, 2), (2, 5), (6, 7), (8, 7), (13, 7), (1, 8)],
    [(2, 2), (6, 2), (9, 2), (14, 2), (14, 4), (2, 7), (7, 7), (8, 7), (13, 7)],
    [(12, 1), (2, 2), (7, 2), (3, 3), (13, 3), (7, 4), (9, 6), (2, 8), (13, 8), (7, 9)],
    [(14, 1), (2, 2), (9, 2), (7, 3), (2, 4), (11, 4), (15, 5), (2, 8), (7, 8), (12, 9)],
    [(1, 2), (6, 2), (9, 2), (13, 2), (8, 3), (2, 5), (13, 5), (1, 6), (3, 8), (8, 8), (13, 8)],
    [(2, 2), (7, 2), (9, 2), (14, 2), (8, 4), (14, 4), (2, 5), (2, 8), (7, 8), (9, 8), (14, 8)],
    [(2, 1), (6, 2), (8, 2), (14, 2), (4, 4), (8, 4), (13, 4), (2, 5), (2, 8), (6, 8), (8, 8), (13, 8)],
    [(2, 2), (4, 2), (9, 2), (14, 2), (7, 4), (3, 6), (14, 6), (9, 7), (1, 9), (6, 9), (9, 9), (14, 9)],
]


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
    assert 'nombre = "Extra"' in texto and 'extra = true' in texto, "Extra no está registrado"
    patron = r'new LevelData \{ nombre = "([^"]+)", cubos = (\d+), mundo = (Primavera|Verano|Otono|Invierno|Extra|\d+), filas = new\[\] \{(.*?)\}\}'
    return [(nombre, int(cubos), MUNDOS[mundo] if mundo in MUNDOS else int(mundo), re.findall(r'"([.#AM]+)"', filas))
            for nombre, cubos, mundo, filas in re.findall(patron, texto, re.S)]


def comprobar(condicion, mensaje):
    if not condicion:
        raise AssertionError(mensaje)


def estaticas():
    todos = niveles()
    comprobar(len(todos) == 90, f"Se esperaban 90 niveles, hay {len(todos)}")
    comprobar([sum(l[2] == m for l in todos) for m in range(5)] == [20, 20, 20, 20, 10], "Conteo de mundos")
    comprobar([l[2] for l in todos] == [0] * 20 + [1] * 20 + [2] * 20 + [3] * 20 + [4] * 10, "Orden Primavera → Verano → Otoño → Invierno → Extra")
    comprobar(all(len(set(map(len, l[3]))) == 1 and all(c in '.#AM' for f in l[3] for c in f) for l in todos), "Mapas rectangulares y símbolos válidos")
    comprobar(len({l[0] for l in todos}) == 90, "Nombres únicos")
    texto = LEVELS.read_text()
    comprobar(re.findall(r'new MundoData \{ nombre = "([^"]+)"', texto) == ["Primavera", "Verano", "Otoño", "Invierno", "Extra"], "Orden del selector y los datos de mundos")
    comprobar(todos[0][0] == "Primer riego" and todos[19][0] == "La cosecha final" and todos[20][0] == "Un cubo no basta" and
              todos[29][0] == "Girasoles al sol" and todos[40][0] == "Hojas caídas" and todos[49][0] == "La gran calabaza" and
              todos[60][0] == "Primera escarcha" and todos[69][0] == "El último copo" and todos[80][0] == "Todas las estaciones", "Los niveles originales conservan sus posiciones dentro de su mundo")
    primavera = [l for l in todos if l[2] == MUNDOS["Primavera"]]
    verano = [l for l in todos if l[2] == MUNDOS["Verano"]]
    otono = [l for l in todos if l[2] == MUNDOS["Otono"]]
    invierno = [l for l in todos if l[2] == MUNDOS["Invierno"]]
    extra = [l for l in todos if l[2] == MUNDOS["Extra"]]
    comprobar([l[1] for l in verano] == [2, 2, 3, 4, 4, 4, 5, 6, 6, 8, 8, 8, 9, 9, 10, 10, 11, 11, 12, 12], "Progresión de cubos de verano")
    comprobar([l[1] for l in otono] == [3, 3, 4, 5, 5, 5, 6, 7, 7, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11, 12], "Progresión de cubos de otoño")
    comprobar([l[1] for l in invierno] == [2, 2, 3, 3, 4, 4, 5, 6, 7, 8, 8, 8, 9, 9, 10, 10, 11, 11, 12, 12], "Progresión de cubos de invierno")
    comprobar([l[1] for l in extra] == [13, 13, 14, 14, 15, 15, 16, 16, 17, 18], "Progresión de dificultad del mundo extra")
    comprobar(all(not any(c in 'AM' for fila in l[3] for c in fila) for l in primavera), "Primavera conserva el riego normal")
    comprobar(all(any('M' in fila for fila in l[3]) and not any('A' in fila for fila in l[3]) for l in otono), "Otoño conserva los muros y no tiene árida")
    comprobar(all(not any('M' in fila for fila in l[3]) for l in verano), "Verano no tiene muros bloqueantes")
    comprobar(all(not any(c in 'AM' for fila in l[3] for c in fila) for l in invierno), "Invierno no tiene tierra árida ni muros")
    for nombre, _, _, filas in extra:
        comprobar(all(any(c in fila for fila in filas) for c in '.A#M'), f"{nombre}: debe combinar tierra normal, árida, rocas y muros")
        sin_muros = [fila.replace('M', '.') for fila in filas]
        celdas = [(x, y) for y, fila in enumerate(filas) for x, c in enumerate(fila) if fertil(c)]
        comprobar(any(not alcanza(filas, p, q) and alcanza(sin_muros, p, q) for p in celdas for q in celdas), f"{nombre}: los muros deben afectar al riego")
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
    mini = [".......", "..M....", "..A...#"]
    # Estas coordenadas empiezan arriba; en Unity el mismo primer cubo es (1, 0).
    primero, segundo = (1, 2), (4, 1)
    comprobar(fuentes(mini, 2, 2, [primero]) == 1 and fuentes(mini, 3, 0, [primero]) == 0, "El tutorial extra muestra el muro y una fuente para la árida")
    comprobar(sum(fuentes(mini, x, y, [primero]) >= (2 if c == 'A' else 1) for y, fila in enumerate(mini) for x, c in enumerate(fila) if fertil(c)) == 7, "El primer cubo del tutorial extra moja siete casillas")
    comprobar(fuentes(mini, 2, 2, [primero, segundo]) == 2 and fuentes(mini, 3, 0, [primero, segundo]) == 1 and solucion(mini, [primero, segundo]), "El segundo cubo del tutorial extra rodea el muro y moja toda la tierra")
    for niveles_mundo, testigos_mundo in ((primavera, SOLUCIONES_PRIMAVERA), (verano, SOLUCIONES), (otono, SOLUCIONES_OTONO), (invierno, SOLUCIONES_INVIERNO), (extra, SOLUCIONES_EXTRA)):
        comprobar(len(niveles_mundo) == len(testigos_mundo), "Faltan soluciones de prueba")
        for (nombre, cubos, _, filas), testigos in zip(niveles_mundo, testigos_mundo):
            if niveles_mundo is verano:
                comprobar(any("A" in fila for fila in filas) and any("." in fila for fila in filas), f"{nombre}: tierra normal y árida")
            comprobar(len(testigos) == cubos and solucion(filas, testigos), f"{nombre}: solución inválida")
            resultado = minimo(filas)
            comprobar(resultado == cubos, f"{nombre}: mínimo {resultado}, esperado {cubos}")
    comprobar(alcanza([".#."], (0, 0), (2, 0)), "Las rocas normales no bloquean el agua")
    interfaz_estatica()
    print("MUNDOS ESTÁTICO OK: 90 niveles; 20 por mundo, 10 extra; soluciones y mínimos, menú, selector, estética de Extra, ajustes e idiomas/audio.", flush=True)


def interfaz_estatica():
    scripts = LEVELS.parent
    menu = (scripts / "Interfaz.Menu.cs").read_text()
    interfaz = (scripts / "Interfaz.cs").read_text()
    gm = (scripts / "GameManager.cs").read_text()
    tema = (scripts / "Tema.cs").read_text()
    fondo = (scripts / "Fondo.cs").read_text()
    tutorial = (scripts / "Interfaz.Tutorial.cs").read_text()
    for clave in ("menu.play", "menu.online", "menu.levels", "menu.settings", "menu.exit"):
        comprobar(f'Textos.T("{clave}")' in menu, f"El menú principal debe mostrar {clave}")
    for etiqueta in ('"Bloquear niveles"', '"Desbloquear niveles"'):
        comprobar(etiqueta not in menu and etiqueta not in interfaz, f"El menú y el selector no deben mostrar {etiqueta}")
    comprobar('CerrarJuego();' in menu or ')) CerrarJuego();' in menu, "El botón de salida debe llamar al cierre real")
    comprobar('Application.Quit();' in menu and 'PlayerPrefs.Save();' in menu and 'sup.Salir();' in menu, "El cierre guarda y desconecta antes de salir")
    comprobar('bool activo = gm.AlternarDesbloqueo();' in menu and interfaz.count('AlternarDesbloqueo();') == 1, "Solo el atajo debe activar la alternancia desde la interfaz")
    comprobar('KeyCode.BackQuote' in interfaz and "e.character == 'º'" in interfaz, "El atajo sigue disponible desde el menú y el selector")
    comprobar('ZonaCandadoMundo(tab, u, ajuste)' in interfaz and 'ZonaCandadoNivel(rc, ajuste)' in interfaz and 'Mathf.Max(unidad * 0.44f, 24f /' in interfaz, "Los candados de mundos y niveles deben ser grandes y legibles, incluso al escalar el panel")
    comprobar('void DibujarCandado(Rect r)' in interfaz and 'SpriteFactory.IcoCandado' in interfaz and 'sPildora' in interfaz, "Los candados deben tener un fondo de contraste")
    comprobar('r.center.x - u * 1.6f' in interfaz and 'Mathf.Max(u * 0.72f, 44f)' in interfaz, "El botón Cerrar queda centrado y tiene tamaño táctil")
    comprobar('ClaveDesbloqueo' in gm and 'PlayerPrefs.SetInt(ClaveDesbloqueo, activo ? 1 : 0)' in gm and 'if (DesbloqueoActivo) return true;' in gm, "El desbloqueo es un estado separado del progreso")
    comprobar('PlayerPrefs.SetInt(ClaveMax, Levels.Todos.Length - 1)' not in gm, "El modo no debe sobrescribir el progreso real")
    for campo, sprite in (('Cesped', 'CespedExtra'), ('Hierba', 'HierbaExtra'), ('Adornos', 'AdornosExtra'), ('Rocas', 'RocaExtra'), ('CultivoFinal', 'CultivoExtra'), ('AguaCongelada', 'HieloExtra')):
        comprobar(re.search(rf'{campo}.*?Extra \? SpriteFactory\.{sprite}', tema), f"Extra debe tener prioridad para {campo}")
    comprobar('Tema.Nieve' in fondo and 'SpriteFactory.BrilloExtra' in fondo and 'SpriteFactory.Copo' in fondo, "El fondo diferencia brillos de Extra y copos de Invierno")
    comprobar('datos.extra ? SpriteFactory.BrilloExtra.texture' in interfaz, "La transición de Extra no debe mostrar copos")
    comprobar('g.extra ? SpriteFactory.RocaExtra' in tutorial and 'g.extra ? SpriteFactory.HieloExtra' in tutorial and 'g.extra ? SpriteFactory.CultivoExtra' in tutorial, "El tutorial de Extra usa sus propios gráficos")
    ajustes_estaticos(scripts)


def ajustes_estaticos(scripts):
    textos = (scripts / "Textos.cs").read_text()
    menu = (scripts / "Interfaz.Menu.cs").read_text()
    interfaz = (scripts / "Interfaz.cs").read_text()
    ajustes = (scripts / "Ajustes.cs").read_text()
    panel = (scripts / "Interfaz.Ajustes.cs").read_text()
    audio = (scripts / "AudioJuego.cs").read_text()
    gm = (scripts / "GameManager.cs").read_text()
    sup = (scripts / "Supervivencia.cs").read_text()
    generador = (scripts / "GeneradorPuzles.cs").read_text()
    tutorial = (scripts / "Interfaz.Tutorial.cs").read_text()
    patron = r'^\s*\{\s*"([^"\n]+)",\s*new\[\]\s*\{\s*("(?:\\.|[^"\\])*")\s*,\s*("(?:\\.|[^"\\])*")\s*,\s*("(?:\\.|[^"\\])*")\s*\}\s*\},'
    entradas = re.findall(patron, textos, re.M)
    claves = {entrada[0]: [json.loads(x) for x in entrada[1:]] for entrada in entradas}
    comprobar(len(claves) == len(entradas) and len(claves) >= 140, "el diccionario no tiene claves duplicadas y contiene todos los textos")
    comprobar(all(len(v) == 3 and all(x.strip() for x in v) for v in claves.values()), "cada texto tiene español, valenciano e inglés")
    for clave, valores in claves.items():
        comprobar(len(set(tuple(re.findall(r'\{\d+\}', valor)) for valor in valores)) == 1, f"los marcadores de {clave} coinciden en los tres idiomas")
    for codigo in (menu, interfaz, panel, gm, sup, tutorial):
        for clave in set(re.findall(r'"((?:menu|common|hint|msg|win|selector|tutorial|online|settings)\.[A-Za-z0-9]+)"', codigo)):
            comprobar(clave in claves, f"falta traducción de {clave}")
    for nombre in ('nivelesVa', 'nivelesEn'):
        bloque = re.search(r'static readonly string\[\] ' + nombre + r' =\s*\{(.*?)\};', textos, re.S)
        comprobar(bloque is not None, f"falta {nombre}")
        nombres = [json.loads(x) for x in re.findall(r'"(?:\\.|[^"\\])*"', bloque.group(1))]
        comprobar(len(nombres) == 90 and len(set(nombres)) == 90 and all(nombres), f"{nombre} debe traducir los 90 niveles")
    comprobar(claves['menu.play'] == ['Jugar', 'Jugar', 'Play'] and claves['menu.settings'] == ['Ajustes', 'Configuració', 'Settings'], "menú traducido")
    comprobar('"Valencià"' in panel and '"Català"' not in panel, "selector de valenciano")
    comprobar('Espanol = 0, Valenciano = 1, Ingles = 2' in textos and 'Idioma.Valenciano' in ajustes, "el idioma guardado anteriormente conserva su posición")
    comprobar('poal' in claves['hint.first'][1] and 'este poal' in claves['msg.frozen'][1] and 'eixa terra' in claves['tutorial.autumn.3'][1] and 'haja' in claves['online.portBusy'][1], "vocabulario valenciano en pistas, tutorial y LAN")
    comprobar(all(not re.search(r'\bcubs?\b', v[1]) for v in claves.values()), "los recipientes se llaman poals en valenciano")
    comprobar(claves['online.allSolved'] == ['¡Todos lo han resuelto a tiempo!', 'Tots ho han resolt a temps!', 'Everyone solved it in time!'], "resultados online traducidos")
    comprobar('NombreJuego = "L\'horta"' in textos and 'DibujarNombreLogo' in menu and 'Textos.NombreJuego' in menu, "marca exacta en el menú y los textos")
    comprobar("LogoHorta" not in menu and "DibujarEmblema" not in menu and 'sTexto.CalcSize' in menu and 'sTexto.wordWrap = false' in menu, "el menú no muestra el emblema y el nombre se ajusta sin partirse")
    comprobar(not (scripts.parents[1] / "Resources" / "LogoHorta.png").exists(), "el emblema del menú se ha retirado")
    proyecto = (scripts.parents[2] / 'ProjectSettings' / 'ProjectSettings.asset').read_text()
    comprobar('productName: "L\'horta"' in proyecto and 'Android: com.viclongor.tierra' in proyecto, "nombre Unity exacto e identificador Android conservado")
    for clave in ('ClaveIdioma', 'ClaveGeneral', 'ClaveMusica', 'ClaveEfectos', 'ClaveAncho', 'ClaveAlto', 'ClavePantalla', 'ClaveEscala'):
        comprobar(clave in ajustes and 'PlayerPrefs.' in ajustes, f"preferencia persistente {clave}")
    for metodo in ('CambiarIdioma', 'CambiarVolumenGeneral', 'CambiarVolumenMusica', 'CambiarVolumenEfectos', 'CambiarResolucion', 'CambiarPantallaCompleta', 'SiguienteEscala', 'Restablecer'):
        comprobar(metodo in ajustes and 'PlayerPrefs.Save()' in ajustes, f"ajuste disponible {metodo}")
    comprobar('Screen.SetResolution' in ajustes and 'pipeline.renderScale = Escala' in ajustes and 'Application.isMobilePlatform' in panel, "resolución de escritorio y escala móvil")
    for clave in ('settings.master', 'settings.music', 'settings.effects', 'settings.language', 'settings.resolution', 'settings.fullscreen', 'settings.scale', 'settings.reset', 'settings.done'):
        comprobar(clave in panel and clave in claves, f"control visible {clave}")
    comprobar('GUI.HorizontalSlider' in panel and 'for (int i = 0; i < 3; i++)' in panel and 'Ajustes.CambiarIdioma' in panel, "sliders de volumen y tres idiomas")
    comprobar('Pantalla.Ajustes' in interfaz and 'AbrirAjustes();' in interfaz and 'CerrarAjustes();' in interfaz and 'AbrirAjustes();' in menu, "ajustes accesibles desde el menú y el juego")
    pistas = ('Menu', 'Primavera', 'Verano', 'Otono', 'Invierno', 'Extra', 'Online')
    comprobar(all(pista in audio for pista in pistas) and len(set(re.findall(r'bpm = ([0-9.]+)f', audio))) == 7, "siete pistas con ritmos distintos")
    comprobar(all('case Levels.' + mundo in audio for mundo in ('Verano', 'Otono', 'Invierno', 'Extra')) and 'PistaMusica.Primavera' in audio, "cada mundo tiene su pista")
    comprobar('AudioJuego.Musica(PistaMusica.Menu)' in menu and 'AudioJuego.Musica(PistaMusica.Online)' in gm and 'AudioJuego.Musica(PistaMusica.Online)' in menu, "música del menú y online")
    for efecto in ('Boton', 'Cubo', 'Recoger', 'Error', 'Victoria', 'Reiniciar', 'Deshacer', 'Cuenta', 'InicioRonda', 'FinRonda'):
        comprobar('case Sonido.' + efecto in audio and 'Sonido.' + efecto in interfaz + gm + sup, f"efecto conectado: {efecto}")
    comprobar('AudioClip.Create' in audio and 'PlayOneShot' in audio and 'fuenteA' in audio and 'fuenteB' in audio and 'Ajustes.VolumenGeneral' in audio, "audio sintetizado, efectos y mezcla de volúmenes")
    comprobar('FijarError("online.badCode")' in sup and 'FallarConexion("online.full")' in sup, "los errores LAN se traducen al cambiar idioma")
    comprobar('"RESUL|"' in sup and '"GANA|"' in sup and '"RONDA|"' in sup and '"HOLA|"' in sup and '"HECHO|"' in sup and '"JUG|"' in sup, "las claves del protocolo LAN no se traducen")
    comprobar('MaxJugadores = 20' in sup and '"TAB|"' in sup and '"TABS|"' in sup and 'MostrarTableroAjeno' in gm, "salas de 20 y sincronización del espectador")
    comprobar('TotalRondas = GeneradorPuzles.RondasOnline' in sup and 'RondasOnline = 10' in generador and 'GenerarOnline(ronda' in sup and 'jug.puntos += PuntosPorTiempo(segundos, TiempoTotal)' in sup and 'Ronda >= TotalRondas || vivos == 0' in sup, "diez rondas, puntuación por tiempo y final")
    comprobar('vidas' not in sup.replace('no hay vidas', '').replace('Sin vidas', '') and 'VidasIniciales' not in menu and 'IcoCorazonVacio' not in menu, "el online no tiene vidas")
    comprobar('WithRelayNetwork()' in sup and 'JoinSessionByCodeAsync' in sup and 'CreateSessionAsync' in sup and 'SignInAnonymouslyAsync' in sup, "salas online con Unity Relay y Lobby")
    manifiesto = (scripts.parents[2] / 'Packages' / 'manifest.json').read_text()
    comprobar('"com.unity.services.multiplayer"' in manifiesto, "paquete Multiplayer Services declarado")
    comprobar(all(t in generador for t in ('case 0: return 30f;', 'case 1: return 60f;', 'case 2: return 90f;', 'default: return 120f;')) and 'mundo = Levels.Extra' in generador, "tramos online de 30, 60, 90 y 120 segundos con un último puzle Extra")
    comprobar('DibujarCultivosMenu' in menu and 'SpriteFactory.IcoCubo' in menu and 'SpriteFactory.Girasol.texture' in menu, "cubo y flores en el menú")
    comprobar('foreach (string parte in partes)' in sup and 'sb.Length > 512' in sup, "los tableros se envían individualmente y tienen tamaño limitado")
    comprobar('Mathf.CeilToInt(n / 4f)' in menu and 'PuedeEspectar' in menu, "marcador compacto y selección de jugador")
    for archivo in ('Textos', 'Ajustes', 'AudioJuego', 'Interfaz.Ajustes'):
        comprobar((scripts / (archivo + '.cs.meta')).is_file(), f"falta .meta de {archivo}")



def contenido(path):
    try:
        return path.read_text(errors="replace")
    except (FileNotFoundError, PermissionError):
        return ""


def ejecutable(build, timeout, logs):
    build = build.resolve()
    nombres = ("lhorta.exe", "tierra.exe", "lhorta.x86_64", "lhorta", "tierra.x86_64", "tierra") if os.name == "nt" else ("lhorta.x86_64", "lhorta", "tierra.x86_64", "tierra", "lhorta.exe", "tierra.exe")
    juego = next((build / nombre for nombre in nombres if (build / nombre).is_file()), None)
    if juego is None:
        raise RuntimeError(f"No se encontró lhorta.x86_64 o lhorta.exe en {build}")
    logs = (logs or Path(tempfile.mkdtemp(prefix="lhorta-verano-test-"))).resolve()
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
            if "MUNDOS_TEST_OK 90" in texto and "AJUSTES_TEST_OK" in texto:
                try:
                    proceso.wait(timeout=5)
                except subprocess.TimeoutExpired:
                    pass
                print("MUNDOS UNITY OK: 90 niveles resueltos; guardados, menú, alternancia de desbloqueo, estética de Extra, hielo, reinicio, supervivencia, ajustes y audio.", flush=True)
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
    parser.add_argument("--player", type=Path, help="Directorio con lhorta.x86_64 o lhorta.exe; ejecuta también la prueba en Unity")
    parser.add_argument("--solo-unity", action="store_true", help="Omite la comprobación estática si ya se ejecutó por separado")
    parser.add_argument("--timeout", type=int, default=240)
    parser.add_argument("--logs", type=Path, help="Directorio opcional para el log del ejecutable")
    args = parser.parse_args()
    if args.solo_unity and not args.player:
        parser.error("--solo-unity requiere --player")
    try:
        if not args.solo_unity:
            estaticas()
        if args.player:
            ejecutable(args.player, args.timeout, args.logs)
        return 0
    except Exception as error:
        mensaje = f"MUNDOS ERROR: {error}"
        print(mensaje, file=sys.stderr)
        if os.environ.get("GITHUB_ACTIONS") == "true":
            mensaje = mensaje.replace('%', '%25').replace('\r', '%0D').replace('\n', '%0A')
            print(f"::error::{mensaje}", flush=True)
        return 1


if __name__ == "__main__":
    sys.exit(main())
