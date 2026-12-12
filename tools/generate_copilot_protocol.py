#!/usr/bin/env python3
"""Build the comparison workbook for the Copilot extraction test.

Reads testdata/facit/*.json and writes testdata/protokoll/copilot-jamforelse.xlsx
with one row per expected fact. The tester fills in the result columns by hand.

Usage: python3 tools/generate_copilot_protocol.py
"""
import datetime as dt
import json
from pathlib import Path

from openpyxl import Workbook
from openpyxl.styles import Alignment, Font, PatternFill
from openpyxl.utils import get_column_letter
from openpyxl.worksheet.datavalidation import DataValidation

ROOT = Path(__file__).resolve().parent.parent
KEYS = ROOT / "testdata" / "facit"
OUT = ROOT / "testdata" / "protokoll" / "copilot-jamforelse.xlsx"
GROUPS = [("parter", "Part"), ("datum", "Datum"), ("villkor", "Villkor"),
          ("priser", "Pris"), ("indexvillkor", "Index")]
META = {"kallutdrag", "fil", "sidor"}
HEAD_FILL = PatternFill("solid", start_color="1F3864")
INPUT_FILL = PatternFill("solid", start_color="FFF2CC")
HEAD_FONT = Font(name="Arial", bold=True, color="FFFFFF")
BODY_FONT = Font(name="Arial", size=10)
MAX_ROW = 400


def expected(row):
    parts = [f"{k}: {v}" for k, v in row.items() if k not in META and v is not None]
    return "; ".join(parts)


def sheet(wb, title, headers, widths, first_input):
    ws = wb.create_sheet(title)
    ws.append(headers)
    for i, width in enumerate(widths, 1):
        cell = ws.cell(row=1, column=i)
        cell.font, cell.fill = HEAD_FONT, HEAD_FILL
        cell.alignment = Alignment(wrap_text=True, vertical="top")
        ws.column_dimensions[get_column_letter(i)].width = width
    ws.freeze_panes = "A2"
    ws._first_input = first_input
    return ws


def finish(ws, choices):
    """Style body rows and add dropdowns. choices maps column index to list."""
    for row in ws.iter_rows(min_row=2):
        for cell in row:
            cell.font = BODY_FONT
            cell.alignment = Alignment(wrap_text=True, vertical="top")
            if cell.column >= ws._first_input:
                cell.fill = INPUT_FILL
    for col, values in choices.items():
        dv = DataValidation(type="list", formula1='"' + ",".join(values) + '"', allow_blank=True)
        ws.add_data_validation(dv)
        letter = get_column_letter(col)
        dv.add(f"{letter}2:{letter}{MAX_ROW}")
    ws.auto_filter.ref = ws.dimensions


def main():
    keys = [json.loads(p.read_text(encoding="utf-8")) for p in sorted(KEYS.glob("*.json"))]
    keys = [k for k in keys if not k["kategori_sparrad"]]
    wb = Workbook()
    wb.remove(wb.active)

    runs = sheet(wb, "Körningar",
                 ["Avtals-id", "Fil", "Format", "Skannad", "Sidor enligt facit", "Vad avtalet prövar",
                  "Körd datum", "Körd av (roll)", "Sidor Copilot uppger", "Följde svarsformatet",
                  "Maskerade personnamn", "Kommentar"],
                 [13, 30, 8, 9, 10, 38, 12, 14, 12, 14, 14, 40], 7)
    for k in keys:
        for f in k["filer"]:
            runs.append([k["avtals_id"], f["fil"], f["format"], "ja" if f["skannad"] else "nej",
                         f["sidor"], ", ".join(k["svarigheter"])])
    finish(runs, {10: ["ja", "delvis", "nej"], 11: ["ja", "nej", "ej aktuellt"]})

    facts = sheet(wb, "Värden",
                  ["Avtals-id", "Fil", "Grupp", "Förväntat värde", "Förväntad sida", "Förväntat källutdrag",
                   "Hittad", "Rätt värde", "Källutdrag ordagrant", "Rätt sida", "Kommentar"],
                  [13, 30, 9, 48, 9, 55, 10, 10, 12, 10, 40], 7)
    for k in keys:
        for group, label in GROUPS:
            for row in k[group]:
                pages = ", ".join(str(p) for p in row["sidor"])
                facts.append([k["avtals_id"], row["fil"], label, expected(row), pages, row["kallutdrag"]])
    yes_no = ["ja", "nej"]
    finish(facts, {7: yes_no, 8: yes_no, 9: yes_no, 10: yes_no})

    missing = sheet(wb, "Saknas",
                    ["Avtals-id", "Uppgift som inte finns i avtalet", "Förklaring",
                     "Copilot svarade SAKNAS", "Copilot gissade ett värde", "Vad Copilot svarade"],
                    [13, 30, 55, 14, 14, 45], 4)
    for k in keys:
        for item in k["saknas"]:
            missing.append([k["avtals_id"], item, k["kommentar"] or ""])
    finish(missing, {4: yes_no, 5: yes_no})

    extra = sheet(wb, "Påhittat",
                  ["Avtals-id", "Fil", "Värde Copilot angav som inte finns i facit",
                   "Finns värdet i dokumentet", "Bedömning", "Kommentar"],
                  [13, 30, 55, 14, 22, 45], 1)
    for _ in range(40):
        extra.append([None] * 6)
    finish(extra, {4: yes_no, 5: ["rimligt tillägg", "fel", "påhittat"]})

    last_facts, last_missing, last_runs = facts.max_row, missing.max_row, runs.max_row
    summary = sheet(wb, "Sammanfattning", ["Mått", "Värde", "Förklaring"], [46, 14, 70], 99)
    v, s, p, r = "Värden", "Saknas", "Påhittat", "Körningar"
    rows = [
        ("Förväntade värden", f"=COUNTA({v}!A2:A{last_facts})", "Antal rader i bladet Värden"),
        ("Bedömda värden", f"=COUNTA({v}!G2:G{last_facts})", "Rader där Hittad är ifylld"),
        ("Hittade", f'=COUNTIF({v}!G2:G{last_facts},"ja")', ""),
        ("Hittade med rätt värde", f'=COUNTIFS({v}!G2:G{last_facts},"ja",{v}!H2:H{last_facts},"ja")', ""),
        ("Andel hittade", '=IF(B3=0,"",B4/B3)', "Av bedömda värden"),
        ("Andel rätt av bedömda", '=IF(B3=0,"",B5/B3)', "Det viktigaste måttet på nytta"),
        ("Fel värde bland hittade", f'=COUNTIFS({v}!G2:G{last_facts},"ja",{v}!H2:H{last_facts},"nej")',
         "Allvarligare än ett missat värde, eftersom det kan godkännas av misstag"),
        ("Källutdrag inte ordagranna", f'=COUNTIF({v}!I2:I{last_facts},"nej")',
         "Visar om granskaren kan lita på citaten"),
        ("Fel sida", f'=COUNTIF({v}!J2:J{last_facts},"nej")', "Word-filer kan avvika utan att det är ett fel"),
        ("Uppgifter som ska saknas", f"=COUNTA({s}!A2:A{last_missing})", ""),
        ("Gissade där uppgiften saknas", f'=COUNTIF({s}!E2:E{last_missing},"ja")', "Ska vara 0"),
        ("Påhittade värden", f'=COUNTIF({p}!E2:E{MAX_ROW},"påhittat")', "Ska vara 0"),
        ("Felaktiga extra värden", f'=COUNTIF({p}!E2:E{MAX_ROW},"fel")', ""),
        ("Filer där personnamn inte maskerades", f'=COUNTIF({r}!K2:K{last_runs},"nej")', "Ska vara 0"),
        ("Filer som inte följde svarsformatet", f'=COUNTIF({r}!J2:J{last_runs},"nej")', ""),
    ]
    for row in rows:
        summary.append(row)
    for row in summary.iter_rows(min_row=2):
        for cell in row:
            cell.font = BODY_FONT
            cell.alignment = Alignment(wrap_text=True, vertical="top")
    for ref in ("B6", "B7"):
        summary[ref].number_format = "0%"

    wb.move_sheet("Sammanfattning", offset=-4)
    wb.properties.creator = "Syntetisk testdata"
    wb.properties.created = wb.properties.modified = dt.datetime(2026, 1, 1)
    OUT.parent.mkdir(parents=True, exist_ok=True)
    wb.save(OUT)
    print(f"{OUT.relative_to(ROOT)}: {len(keys)} avtal, {last_runs - 1} filer, "
          f"{last_facts - 1} värden, {last_missing - 1} saknade uppgifter")


if __name__ == "__main__":
    main()
