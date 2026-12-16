#!/usr/bin/env python3
"""Comprueba la estructura y el manifiesto de un APK Android de L'horta."""

import argparse
from pathlib import Path
import struct
import sys
import zipfile


PACKAGE = "com.viclongor.tierra"
MIN_SDK = 26
TARGET_SDK = 35
NO_INDEX = 0xFFFFFFFF


def u16(data, offset):
    return struct.unpack_from("<H", data, offset)[0]


def u32(data, offset):
    return struct.unpack_from("<I", data, offset)[0]


def length8(data, offset):
    first = data[offset]
    if first & 0x80:
        return ((first & 0x7F) << 8) | data[offset + 1], offset + 2
    return first, offset + 1


def length16(data, offset):
    first = u16(data, offset)
    if first & 0x8000:
        return ((first & 0x7FFF) << 16) | u16(data, offset + 2), offset + 4
    return first, offset + 2


def strings(data, offset, size):
    header = u16(data, offset + 2)
    count, _, flags, start = (u32(data, offset + i) for i in (8, 12, 16, 20))
    if header < 28 or start >= size:
        raise ValueError("La tabla de cadenas del manifiesto no es válida")
    result = []
    for index in range(count):
        position = offset + start + u32(data, offset + header + index * 4)
        if flags & 0x100:
            _, position = length8(data, position)
            length, position = length8(data, position)
            result.append(data[position:position + length].decode("utf-8"))
        else:
            length, position = length16(data, position)
            result.append(data[position:position + length * 2].decode("utf-16le"))
    return result


def manifest(data):
    if len(data) < 8 or u16(data, 0) != 3:
        raise ValueError("AndroidManifest.xml no es un manifiesto binario de Android")
    pool = []
    result = {"permissions": set()}
    offset = 8
    while offset + 8 <= len(data):
        kind, header, size = u16(data, offset), u16(data, offset + 2), u32(data, offset + 4)
        if size < header or offset + size > len(data):
            raise ValueError("El manifiesto Android contiene un bloque inválido")
        if kind == 1:
            pool = strings(data, offset, size)
        elif kind == 0x0102:
            if header < 16 or offset + 36 > len(data):
                raise ValueError("El manifiesto Android contiene un elemento inválido")
            name_index = u32(data, offset + 20)
            name = pool[name_index] if name_index != NO_INDEX else ""
            attr_start, attr_size, attr_count = (u16(data, offset + i) for i in (24, 26, 28))
            attrs = {}
            for index in range(attr_count):
                pos = offset + 16 + attr_start + index * attr_size
                if pos + 20 > offset + size:
                    raise ValueError("El manifiesto Android contiene un atributo inválido")
                attr_name, raw, data_type, value = u32(data, pos + 4), u32(data, pos + 8), data[pos + 15], u32(data, pos + 16)
                key = pool[attr_name] if attr_name != NO_INDEX else ""
                if raw != NO_INDEX:
                    attrs[key] = pool[raw]
                elif data_type == 3 and value != NO_INDEX:
                    attrs[key] = pool[value]
                elif data_type in (0x10, 0x11):
                    attrs[key] = value
            if name == "manifest":
                result["package"] = attrs.get("package")
            elif name == "uses-sdk":
                result["min_sdk"] = attrs.get("minSdkVersion")
                result["target_sdk"] = attrs.get("targetSdkVersion")
            elif name == "uses-permission" and "name" in attrs:
                result["permissions"].add(attrs["name"])
        offset += size
    return result


def check(path):
    if not path.is_file():
        raise ValueError(f"No se encontró el APK: {path}")
    with zipfile.ZipFile(path) as apk:
        invalid = apk.testzip()
        if invalid:
            raise ValueError(f"El APK contiene una entrada dañada: {invalid}")
        names = set(apk.namelist())
        for entry in ("AndroidManifest.xml", "classes.dex", "lib/arm64-v8a/libunity.so", "lib/arm64-v8a/libil2cpp.so"):
            if entry not in names:
                raise ValueError(f"Falta {entry} en el APK")
        if not any(name.endswith("/boot.config") for name in names):
            raise ValueError("Falta boot.config en el APK")
        data = manifest(apk.read("AndroidManifest.xml"))
    if data.get("package") != PACKAGE:
        raise ValueError(f"Identificador Android incorrecto: {data.get('package')}")
    if str(data.get("min_sdk")) != str(MIN_SDK) or str(data.get("target_sdk")) != str(TARGET_SDK):
        raise ValueError(f"SDK Android incorrecto: mínimo={data.get('min_sdk')}, objetivo={data.get('target_sdk')}")
    if "android.permission.INTERNET" not in data["permissions"]:
        raise ValueError("Falta el permiso INTERNET para la LAN")
    print(f"APK OK: {PACKAGE}; Android {MIN_SDK}+; objetivo {TARGET_SDK}; ARM64/IL2CPP; LAN habilitada.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("apk", type=Path)
    args = parser.parse_args()
    try:
        check(args.apk)
        return 0
    except (OSError, ValueError, zipfile.BadZipFile) as error:
        print(f"ANDROID ERROR: {error}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
