#!/usr/bin/env python3
"""Checks a published single-file program: the files named must be packed inside it, and nothing but the
program (and debug symbols) may sit beside it.

    tools/check_single_file.py publish/win-x64/AVABand.exe soft_oal.dll SDL2.dll

Reads the bundle's manifest as the .NET host does (format 2 and up): the 8 bytes before the bundle signature
give the manifest's offset; each entry is offset, size, compressed size (format 6), type and a path.
"""
import os, struct, sys

SIGNATURE = bytes.fromhex("8b1202b96a612038727b930214d7a03213f5b9e6efae3318ee3b2dce24b36aae")
# Beside the program is fine: debug symbols the SDK leaves for native libraries it packed.
ALLOWED_BESIDE = (".pdb", ".dbg", ".dwarf")


def read_string(data, pos):
    length, shift = 0, 0
    while True:
        byte = data[pos]; pos += 1
        length |= (byte & 0x7F) << shift; shift += 7
        if byte < 0x80:
            return data[pos:pos + length].decode("utf-8"), pos + length


def bundled_files(path):
    data = open(path, "rb").read()
    at = data.find(SIGNATURE)
    if at < 8:
        sys.exit(f"{path} is not a single-file bundle")
    pos = struct.unpack_from("<q", data, at - 8)[0]
    major, _minor, count = struct.unpack_from("<IIi", data, pos); pos += 12
    _bundle_id, pos = read_string(data, pos)
    if major >= 2:
        pos += 4 * 8 + 8  # deps.json and runtimeconfig.json offset and size, flags
    names = []
    for _ in range(count):
        pos += 8 * (3 if major >= 6 else 2) + 1
        name, pos = read_string(data, pos)
        names.append(name)
    return names


def main():
    program, wanted = sys.argv[1], sys.argv[2:]
    names = bundled_files(program)
    failed = False
    for name in wanted:
        if name in names:
            print(f"{name}: packed inside {os.path.basename(program)}")
        else:
            print(f"::error::{name} is not packed inside {program}"); failed = True
    folder = os.path.dirname(program) or "."
    for entry in sorted(os.listdir(folder)):
        if entry != os.path.basename(program) and not entry.endswith(ALLOWED_BESIDE):
            print(f"::error::{entry} sits beside {os.path.basename(program)}: it should be packed inside"); failed = True
    print(f"{len(names)} files packed inside {os.path.basename(program)}")
    sys.exit(1 if failed else 0)


if __name__ == "__main__":
    main()
