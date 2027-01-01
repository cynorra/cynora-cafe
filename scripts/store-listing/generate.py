"""Builds the Play Console "import translations" CSV: python scripts/store-listing/generate.py"""
import csv
import pathlib
import sys

from content_a import CONTENT as A
from content_b import CONTENT as B
from content_c import CONTENT as C
from content_rich import CONTENT as RICH

LOCALES = (
    "af am ar az-AZ be bg bn-BD ca cs-CZ da-DK de-DE el-GR en-AU en-CA en-GB en-IN en-SG en-US en-ZA "
    "es-419 es-ES es-US et eu-ES fa fa-AE fa-AF fa-IR fi-FI fil fr-CA fr-FR gl-ES gu hi-IN hr hu-HU "
    "hy-AM id is-IS it-IT iw-IL ja-JP ka-GE kk km-KH kn-IN ko-KR ky-KG lo-LA lt lv mk-MK ml-IN mn-MN "
    "mr-IN ms ms-MY my-MM ne-NP nl-NL no-NO pa pl-PL pt-BR pt-PT rm ro ru-RU si-LK sk sl sq sr sv-SE "
    "sw ta-IN te-IN th tr-TR uk ur vi zh-CN zh-HK zh-TW zu"
).split()

# Regional variants that share one text.
SAME_AS = {
    "en-AU": "en-US", "en-CA": "en-US", "en-GB": "en-US", "en-IN": "en-US", "en-SG": "en-US",
    "en-ZA": "en-US", "es-ES": "es-419", "es-US": "es-419", "fa-AE": "fa", "fa-AF": "fa",
    "fa-IR": "fa", "fr-CA": "fr-FR", "ms-MY": "ms", "zh-HK": "zh-TW",
}

LIMITS = (30, 80, 4000)


def main():
    content = {**A, **B, **C, **RICH}
    rows, problems = [], []
    for locale in LOCALES:
        entry = content.get(SAME_AS.get(locale, locale))
        if entry is None:
            problems.append(f"{locale}: no text")
            continue
        title, short, *paragraphs = entry
        row = (title, short, "\n\n".join(paragraphs))
        for name, value, limit in zip(("title", "short", "full"), row, LIMITS):
            if len(value) > limit:
                problems.append(f"{locale}: {name} is {len(value)} > {limit}: {value[:60]}")
        rows.append((locale, *row))

    if problems:
        sys.stdout.reconfigure(encoding="utf-8")
        print("\n".join(problems))
        return 1

    out = pathlib.Path(__file__).with_name("play_listing.csv")
    with out.open("w", encoding="utf-8", newline="") as handle:
        writer = csv.writer(handle, lineterminator="\r\n")
        writer.writerow(("Language", "Title", "Short description", "Full description"))
        writer.writerows(rows)
    print(f"{len(rows)} locales -> {out}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
