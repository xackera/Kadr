#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Ищет русский текст, который ещё не вынесен в ресурсы.

Проверяет .xaml (значения атрибутов) и .cs (строковые литералы) в src/, кроме папки Localization,
сообщений логгера и текстов исключений: первое — диагностика автора, второе в интерфейс не попадает.
Строку, которая только выглядит как подпись, помечают комментарием `i18n-skip` — она пропускается.

Отдельно ищет показ текста исключения: Loc.Format(..., ex.Message) подставит в переведённую строку
сообщение исключения, а у своих исключений оно русское. Правильно — Loc.Describe(ex, ключ): у
LocalizedException он возьмёт перевод по ключу, у чужих исключений оставит текст как есть.

Запуск:  python tools/i18n/find-untranslated.py [--list]
Код возврата 1, если что-то найдено: годится как тест.
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, "src")

CYRILLIC = re.compile("[А-яЁё]")
ATTR = re.compile('="([^"]*)"')
# Текст между тегами: <Hyperlink>Страница релиза</Hyperlink> — тоже подпись.
INNER = re.compile(">([^<>\"]+)<")
CS_STRING = re.compile(r'"((?:[^"\\\n]|\\.)*)"')

# Строки, которые остаются русскими: диагностика в логе и технические исключения.
SKIP_LINE = re.compile(
    r"_?logger\??\.Log|\bLog(Information|Debug|Warning|Error|Critical|Trace)\b|"
    r"throw\s+new|nameof\(|^\s*//|^\s*///|i18n-skip"
)

SKIP_DIRS = ("bin", "obj", "Localization")

# Текст исключения внутри переведённой строки: нужен Loc.Describe, а не Loc.Format.
EXCEPTION_TEXT = re.compile(r"Loc\.Format\([^;]*(ex|error|exception)\.Message", re.I)


def files():
    for base, dirs, names in os.walk(SRC):
        dirs[:] = [d for d in dirs if d not in SKIP_DIRS]
        for name in names:
            if name.endswith(".xaml") or name.endswith(".cs"):
                yield os.path.join(base, name)


def main():
    show = "--list" in sys.argv
    found = []
    shown = []
    for path in files():
        with io.open(path, encoding="utf-8") as f:
            lines = f.read().split("\n")
        for number, line in enumerate(lines, 1):
            if EXCEPTION_TEXT.search(line):
                shown.append((os.path.relpath(path, ROOT), number, line.strip()))
            if not CYRILLIC.search(line) or SKIP_LINE.search(line):
                continue
            if path.endswith(".xaml"):
                texts = ATTR.findall(line) + INNER.findall(line)
            else:
                texts = CS_STRING.findall(line)
            for text in texts:
                if CYRILLIC.search(text):
                    found.append((os.path.relpath(path, ROOT), number, text))
                    break

    if show:
        for path, number, text in found:
            print("%s:%d: %s" % (path, number, text))
    print("не вынесено строк: %d" % len(found))

    for path, number, text in shown:
        print("%s:%d: текст исключения показан через Loc.Format, нужен Loc.Describe: %s" % (path, number, text))
    print("показов текста исключения: %d" % len(shown))
    return 1 if found or shown else 0


if __name__ == "__main__":
    sys.exit(main())
