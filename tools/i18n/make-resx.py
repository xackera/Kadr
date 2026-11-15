#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Собирает .resx для всех языков из одного словаря tools/i18n/strings.json.

Формат strings.json: { "Ключ": { "en": "...", "ru": "...", "uz": "...", "uz-Cyrl": "...", "_c": "комментарий" } }

Английский идёт в нейтральный Strings.resx, остальные — в сателлиты Strings.<культура>.resx.
Рядом пишется Strings.g.cs — константы с именами ключей, чтобы опечатка в ключе ловилась компилятором.
Комментарий "_c" попадает в <comment> всех файлов: он для переводчика, а не для пользователя.

Запуск:  python tools/i18n/make-resx.py [--pseudo]

--pseudo дополнительно собирает Strings.qps-ploc.resx: тот же английский текст, но длиннее и
в маркерах. Запуск с language=qps-ploc показывает, где подпись не помещается и где строку забыли
вынести в ресурсы — она останется обычной.
"""

import io
import json
import os
import sys
from xml.sax.saxutils import escape

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, "tools", "i18n", "strings.json")
OUT = os.path.join(ROOT, "src", "Kadr.App", "Localization")

# Культура -> имя файла. Английский нейтральный: без суффикса.
FILES = {
    "en": "Strings.resx",
    "ru": "Strings.ru.resx",
    "uz": "Strings.uz.resx",
    "uz-Cyrl": "Strings.uz-Cyrl.resx",
}

HEADER = """<?xml version="1.0" encoding="utf-8"?>
<root>
  <xsd:schema id="root" xmlns="" xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:msdata="urn:schemas-microsoft-com:xml-msdata">
    <xsd:import namespace="http://www.w3.org/XML/1998/namespace" />
    <xsd:element name="root" msdata:IsDataSet="true">
      <xsd:complexType>
        <xsd:choice maxOccurs="unbounded">
          <xsd:element name="metadata">
            <xsd:complexType>
              <xsd:sequence>
                <xsd:element name="value" type="xsd:string" minOccurs="0" />
              </xsd:sequence>
              <xsd:attribute name="name" use="required" type="xsd:string" />
              <xsd:attribute name="type" type="xsd:string" />
              <xsd:attribute name="mimetype" type="xsd:string" />
              <xsd:attribute ref="xml:space" />
            </xsd:complexType>
          </xsd:element>
          <xsd:element name="assembly">
            <xsd:complexType>
              <xsd:attribute name="alias" type="xsd:string" />
              <xsd:attribute name="name" type="xsd:string" />
            </xsd:complexType>
          </xsd:element>
          <xsd:element name="data">
            <xsd:complexType>
              <xsd:sequence>
                <xsd:element name="value" type="xsd:string" minOccurs="0" msdata:Ordinal="1" />
                <xsd:element name="comment" type="xsd:string" minOccurs="0" msdata:Ordinal="2" />
              </xsd:sequence>
              <xsd:attribute name="name" type="xsd:string" use="required" msdata:Ordinal="1" />
              <xsd:attribute name="type" type="xsd:string" msdata:Ordinal="3" />
              <xsd:attribute name="mimetype" type="xsd:string" msdata:Ordinal="4" />
              <xsd:attribute ref="xml:space" />
            </xsd:complexType>
          </xsd:element>
          <xsd:element name="resheader">
            <xsd:complexType>
              <xsd:sequence>
                <xsd:element name="value" type="xsd:string" minOccurs="0" msdata:Ordinal="1" />
              </xsd:sequence>
              <xsd:attribute name="name" type="xsd:string" use="required" />
            </xsd:complexType>
          </xsd:element>
        </xsd:choice>
      </xsd:complexType>
    </xsd:element>
  </xsd:schema>
  <resheader name="resmimetype">
    <value>text/microsoft-resx</value>
  </resheader>
  <resheader name="version">
    <value>2.0</value>
  </resheader>
  <resheader name="reader">
    <value>System.Resources.ResXResourceReader, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value>
  </resheader>
  <resheader name="writer">
    <value>System.Resources.ResXResourceWriter, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value>
  </resheader>
"""


def main():
    with io.open(SRC, encoding="utf-8") as f:
        data = json.load(f)

    missing = []
    for key, langs in data.items():
        for culture in FILES:
            if not langs.get(culture):
                missing.append("%s: нет перевода на %s" % (key, culture))
    if missing:
        for m in missing:
            sys.stderr.write(m + "\n")
        sys.stderr.write("Всего пропусков: %d\n" % len(missing))
        return 1

    os.makedirs(OUT, exist_ok=True)
    for culture, name in FILES.items():
        out = [HEADER]
        for key in sorted(data):
            langs = data[key]
            out.append('  <data name="%s" xml:space="preserve">\n' % escape(key))
            out.append("    <value>%s</value>\n" % escape(langs[culture]))
            if langs.get("_c"):
                out.append("    <comment>%s</comment>\n" % escape(langs["_c"]))
            out.append("  </data>\n")
        out.append("</root>\n")
        path = os.path.join(OUT, name)
        with io.open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write("".join(out))
        print("%s: %d строк" % (name, len(data)))

    write_keys(data)
    if "--pseudo" in sys.argv:
        write_pseudo(data)
    return 0


def pseudo(text):
    """Псевдоязык: тот же текст, но заметно длиннее и в маркерах — видно обрезку и забытые строки."""
    letters = [c for c in text if c.isalpha()]
    tail = "".join(letters[: max(3, int(len(letters) * 0.4))]).lower()
    return "[!! %s %s !!]" % (text, tail)


def write_pseudo(data):
    out = [HEADER]
    for key in sorted(data):
        value = data[key]["en"]
        # Подстановки должны остаться нетронутыми, поэтому удлиняем только хвостом.
        out.append('  <data name="%s" xml:space="preserve">\n' % escape(key))
        out.append("    <value>%s</value>\n" % escape(pseudo(value)))
        out.append("  </data>\n")
    out.append("</root>\n")
    path = os.path.join(OUT, "Strings.qps-ploc.resx")
    with io.open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write("".join(out))
    print("Strings.qps-ploc.resx: %d строк (псевдоязык)" % len(data))


def write_keys(data):
    """Strings.g.cs: на каждый ключ — константа с его именем, чтобы опечатку ловил компилятор."""
    nl = "\n"
    out = [
        "// Создано tools/i18n/make-resx.py из tools/i18n/strings.json. Ручные правки будут затёрты." + nl,
        nl,
        "namespace Kadr.App.Localization;" + nl,
        nl,
        "/// <summary>Имена ключей Strings.resx. Значение константы совпадает с именем ключа.</summary>" + nl,
        "internal static class Strings" + nl,
        "{" + nl,
    ]
    first = True
    for key in sorted(data):
        if not first:
            out.append(nl)
        first = False
        out.append("    /// <summary>%s</summary>%s" % (escape(data[key]["en"]), nl))
        out.append('    public const string %s = "%s";%s' % (key, key, nl))
    out.append("}" + nl)
    path = os.path.join(OUT, "Strings.g.cs")
    with io.open(path, "w", encoding="utf-8", newline=nl) as f:
        f.write("".join(out))
    print("Strings.g.cs: %d ключей" % len(data))


if __name__ == "__main__":
    sys.exit(main())


