#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Добавляет ключи из указанного JSON-файла в tools/i18n/strings.json, сохраняя порядок.

Существующие ключи перезаписываются, новые дописываются в конец.
Запуск:  python tools/i18n/merge.py <файл-с-ключами.json>
"""

import io
import json
import os
import sys
from collections import OrderedDict

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
DST = os.path.join(ROOT, "tools", "i18n", "strings.json")


def main():
    if len(sys.argv) != 2:
        sys.stderr.write(__doc__)
        return 2
    with io.open(DST, encoding="utf-8") as f:
        base = json.load(f, object_pairs_hook=OrderedDict)
    with io.open(sys.argv[1], encoding="utf-8") as f:
        new = json.load(f, object_pairs_hook=OrderedDict)

    added = updated = 0
    for key, value in new.items():
        if key in base:
            updated += 1
        else:
            added += 1
        base[key] = value

    with io.open(DST, "w", encoding="utf-8", newline="\n") as f:
        json.dump(base, f, ensure_ascii=False, indent=2)
        f.write("\n")
    print("добавлено %d, обновлено %d, всего %d" % (added, updated, len(base)))
    return 0


if __name__ == "__main__":
    sys.exit(main())
