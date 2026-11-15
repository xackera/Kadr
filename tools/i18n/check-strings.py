#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Проверяет словарь tools/i18n/strings.json.

1. У каждого ключа есть все четыре языка и текст непустой.
2. Набор подстановок {0}, {1} совпадает во всех языках: иначе Loc.Format уронит окно.
3. Узбекская латиница — в редакции 2026 года: без ʻ, без апострофа, без сочетаний sh, ch, o', g'.
4. В узбекской кириллице нет латинских слов, кроме имён клавиш, названий и подстановок.

Запуск:  python tools/i18n/check-strings.py
Код возврата 1, если что-то не так.
"""

import io
import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, "tools", "i18n", "strings.json")

CULTURES = ("en", "ru", "uz", "uz-Cyrl")
PLACEHOLDER = re.compile(r"\{(\d+)\}")

# Старое узбекское письмо. Апостроф сам по себе разрешён: в алфавите 2026 года он остался
# (тутуқ белгиси, «e'lon»), а убраны только oʻ, gʻ и сочетания sh, ch.
OLD_LATIN = (
    ("ʻ", "модификатор ʻ"),
    ("ʼ", "модификатор ʼ"),
    ("o'", "сочетание o' вместо ö"),
    ("g'", "сочетание g' вместо ğ"),
    ("O'", "сочетание O' вместо Ö"),
    ("G'", "сочетание G' вместо Ğ"),
    ("sh", "сочетание sh вместо ş"),
    ("ch", "сочетание ch вместо ç"),
    ("Sh", "сочетание Sh вместо Ş"),
    ("Ch", "сочетание Ch вместо Ç"),
)

# Латиница, которой можно быть в любом файле: имена клавиш, названия, единицы, форматы.
# Этим же списком снимаются ложные срабатывания проверки старого письма («Shift» — не «sh»).
ALLOWED_LATIN = re.compile(
    r"Kadr|Windows|GitHub|PolyForm|Noncommercial|CommunityToolkit\.Mvvm|H\.NotifyIcon|"
    r"Microsoft\.Extensions|NAudio|Vortice\.Windows|MIT|NLog|BSD-3-Clause|BSD|OCR|JPEG|PNG|WAV|wav|"
    r"Mike Alimov|Ctrl|Shift|Alt|Enter|Esc|Delete|Insert|PrtScr|SD|HD|FullHD|4K|fps|IP|NET|MB|"
    r"\{[^}]*\}|[0-9]|p\b|x64|arm64"
)


def main():
    with io.open(SRC, encoding="utf-8") as f:
        data = json.load(f)

    problems = []

    for key in sorted(data):
        langs = data[key]

        for culture in CULTURES:
            value = langs.get(culture)
            if not value or not value.strip():
                problems.append("%s: нет перевода на %s" % (key, culture))

        base = sorted(PLACEHOLDER.findall(langs.get("en", "")))
        for culture in CULTURES:
            found = sorted(PLACEHOLDER.findall(langs.get(culture, "")))
            if found != base:
                problems.append(
                    "%s: подстановки не совпадают (en %s, %s %s)" % (key, base or "нет", culture, found or "нет"))

        uz = ALLOWED_LATIN.sub("", langs.get("uz", ""))
        for token, what in OLD_LATIN:
            if token in uz:
                problems.append("%s: в uz найден %s — это старый алфавит" % (key, what))

        cyrl = ALLOWED_LATIN.sub("", langs.get("uz-Cyrl", ""))
        stray = re.findall(r"[A-Za-z]{2,}", cyrl)
        if stray:
            problems.append("%s: в uz-Cyrl осталась латиница: %s" % (key, ", ".join(sorted(set(stray)))))

    for problem in problems:
        print(problem)
    print("ключей: %d, замечаний: %d" % (len(data), len(problems)))
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
