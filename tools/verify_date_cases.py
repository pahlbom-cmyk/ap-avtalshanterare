#!/usr/bin/env python3
"""Independent check of testdata/datum/datumfall.json.

Re-implements the date rules in Python, with Easter from dateutil instead of our own formula, and compares
with the hand-calculated expected values. It shares no code with services/calculation. If this script and
the C# tests both agree with the file, a mistake would have to be made the same way three times.

Usage: python3 tools/verify_date_cases.py
"""
import json
import sys
from datetime import date, timedelta
from pathlib import Path

from dateutil.easter import easter
from dateutil.relativedelta import relativedelta

ROOT = Path(__file__).resolve().parent.parent
DAY = timedelta(days=1)


def holidays(year):
    e = easter(year)
    midsummer = next(date(year, 6, d) for d in range(20, 27) if date(year, 6, d).weekday() == 5)
    saints = next(d for d in (date(year, 10, 31) + i * DAY for i in range(7)) if d.weekday() == 5)
    return {date(year, 1, 1), date(year, 1, 6), e - 2 * DAY, e, e + DAY, date(year, 5, 1), e + 39 * DAY,
            e + 49 * DAY, date(year, 6, 6), midsummer, midsummer - DAY, saints,
            date(year, 12, 24), date(year, 12, 25), date(year, 12, 26), date(year, 12, 31)}


def is_holiday(d):
    return d in holidays(d.year)


def working(d):
    wd = d.weekday()
    if wd >= 5 or is_holiday(d):
        return False
    if wd == 4 and (is_holiday(d - DAY) or is_holiday(d + DAY)):
        return False
    if wd == 0 and is_holiday(d + DAY):
        return False
    return True


def back(d):
    while not working(d):
        d -= DAY
    return d


def span(i):
    return relativedelta(months=i["antal"]) if i["enhet"] == "manader" else relativedelta(days=i["antal"])


def latest(effective, i):
    c = effective - span(i) - DAY
    return c, back(c)


def renewal(first_end, months, n):
    anchor = first_end + DAY
    return anchor + relativedelta(months=months * (n - 1)), anchor + relativedelta(months=months * n) - DAY


def iso(d):
    return None if d is None else d.isoformat()


def compute(case):
    i, t = case["in"], case["typ"]
    D = lambda k: date.fromisoformat(i[k])
    if t in ("uppsagning_senast", "option_senast"):
        c, w = latest(D("avtalsslut") + DAY, i)
        return {"enligt_avtal": iso(c), "bevakningsdag": iso(w)}
    if t == "avisering_senast":
        c, w = latest(D("galler_fran"), i)
        return {"enligt_avtal": iso(c), "bevakningsdag": iso(w)}
    if t == "forlangning":
        s, e = renewal(D("forsta_avtalsslut"), i["forlangning_manader"], i["forlangning_nr"])
        return {"periodstart": iso(s), "periodslut": iso(e)}
    if t == "arbetsdag":
        return {"arbetsdag": working(D("datum")), "narmast_foregaende": iso(back(D("datum")))}
    if t == "paminnelser":
        return {"dagar": sorted(iso(back(D("bevakningsdag") - n * DAY)) for n in (90, 60, 30))}
    if t == "tidigast":
        if i["enhet"] == "dagar":
            return {"datum": iso(D("fran") + span(i))}
        r = D("fran") + span(i)
        return {"datum": iso(r + DAY if r.day < D("fran").day else r)}
    if t == "inom_tidsspann":
        return {"inom": D("per_datum") <= D("datum") <= D("per_datum") + span(i)}
    if t == "nasta_uppsagningstillfalle":
        confirmed = i.get("bekraftade_forlangningar", 0)
        first, as_of, n = D("forsta_avtalsslut"), D("per_datum"), confirmed
        while True:
            end = first if n == 0 else renewal(first, i["forlangning_manader"], n)[1]
            if i["max_forlangningar"] is not None and n == i["max_forlangningar"]:
                if as_of > end:
                    return {"lopt_ut": True}
                return {"forlangning_nr": n, "periodslut": iso(end), "sista_period": True,
                        "enligt_avtal": None, "bevakningsdag": None}
            c, w = latest(end + DAY, i)
            if as_of <= w:
                r = {"forlangning_nr": n, "periodslut": iso(end), "sista_period": False,
                     "enligt_avtal": iso(c), "bevakningsdag": iso(w)}
                if "obekraftade_forlangningar" in case["ut"]:
                    r["obekraftade_forlangningar"] = n - confirmed
                return r
            n += 1
    raise ValueError(t)


def main():
    cases = json.loads((ROOT / "testdata/datum/datumfall.json").read_text(encoding="utf-8"))
    bad = skipped = 0
    for case in cases:
        if "fel" in case["ut"]:
            skipped += 1
            continue
        got = compute(case)
        if got != case["ut"]:
            bad += 1
            print(f"AVVIKER {case['id']}: filen säger {case['ut']}, kontrollen ger {got}")
    hol = json.loads((ROOT / "testdata/datum/helgdagar.json").read_text(encoding="utf-8"))
    for year in (k for k in hol if k.isdigit()):
        if {date.fromisoformat(d) for d in hol[year]} != holidays(int(year)):
            bad += 1
            print(f"AVVIKER helgdagar {year}")
    print(f"{len(cases)} fall, {len(cases) - skipped} kontrollerade, {skipped} felfall hoppades över, {bad} avvikelser.")
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
