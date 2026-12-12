#!/usr/bin/env python3
"""Generate synthetic contracts and answer keys for extraction tests.

Everything produced here is fictitious. No real companies, persons,
organisation numbers, addresses or prices may be added to this file.

Usage: python3 tools/generate_testdata.py
Output: testdata/avtal/*.pdf|*.docx and testdata/facit/*.json
"""
import datetime as dt
import json
import random
import re
import shutil
import subprocess
import sys
import tempfile
import time
import zipfile
from pathlib import Path
from xml.sax.saxutils import escape

import pdfplumber
from docx import Document
from docx.shared import Pt
from PIL import Image, ImageFilter
from reportlab.lib.enums import TA_LEFT
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle
from reportlab.lib.units import mm
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import Paragraph, SimpleDocTemplate, Spacer

ROOT = Path(__file__).resolve().parent.parent
OUT_DOCS = ROOT / "testdata" / "avtal"
OUT_KEYS = ROOT / "testdata" / "facit"
FOOTER = "SYNTETISKT TESTAVTAL – inga verkliga parter, personer eller belopp"
FIXED_TIME = time.gmtime(1767225600)  # 2026-01-01, keeps output reproducible
FONT_DIR = Path("/usr/share/fonts/truetype/dejavu")

OWN = ("Testbyrån Alfa & Partner AB", "000000-0001")
MONTHS = ["januari", "februari", "mars", "april", "maj", "juni", "juli",
          "augusti", "september", "oktober", "november", "december"]
MONTHS_SHORT = ["jan", "feb", "mar", "apr", "maj", "jun", "jul", "aug",
                "sep", "okt", "nov", "dec"]

CAT_KUND = "Kund- och ramavtal"
CAT_UK = "Underkonsultavtal"
CAT_LEV = "Leverantörsavtal"
CAT_PERS = "Personalavtal"
CAT_OVR = "Övriga avtal"


def d(text):
    return dt.date.fromisoformat(text)


def fmt_date(date, style):
    if style == "iso":
        return date.isoformat()
    if style == "lang":
        return f"{date.day} {MONTHS[date.month - 1]} {date.year}"
    if style == "den":
        return f"den {date.day} {MONTHS[date.month - 1]} {date.year}"
    if style == "punkt":
        return f"{date.day:02d}.{date.month:02d}.{date.year}"
    if style == "snedstreck":
        return f"{date.day}/{date.month} {date.year}"
    if style == "kort":
        return f"{date.day} {MONTHS_SHORT[date.month - 1]} {date.year}"
    raise ValueError(style)


def money(amount):
    whole = f"{int(amount):,}".replace(",", " ")
    return whole


FILLER = [
    ("Sekretess", "Parterna förbinder sig att inte för tredje man röja uppgifter om den andra partens "
     "verksamhet som kan vara att betrakta som affärs- eller yrkeshemlighet. Åtagandet gäller under "
     "avtalstiden och därefter. Part ansvarar för att anställda och anlitade underleverantörer följer "
     "denna bestämmelse."),
    ("Force majeure", "Part är befriad från påföljd för underlåtenhet att fullgöra viss förpliktelse enligt "
     "detta avtal om underlåtenheten har sin grund i omständighet utanför partens kontroll och som "
     "förhindrar fullgörandet. Så snart hindret upphört ska förpliktelsen fullgöras på avtalat sätt. "
     "Part som önskar åberopa befrielsegrund ska utan dröjsmål skriftligen underrätta den andra parten."),
    ("Ändringar och tillägg", "Ändringar av och tillägg till detta avtal ska för att vara bindande vara "
     "skriftligen avfattade och undertecknade av behöriga företrädare för båda parter. Muntliga "
     "överenskommelser gäller inte mot avtalets skriftliga lydelse."),
    ("Överlåtelse", "Part får inte utan den andra partens skriftliga medgivande överlåta sina rättigheter "
     "eller skyldigheter enligt detta avtal till annan. Medgivande ska inte oskäligen vägras."),
    ("Fakturering", "Fakturering sker månadsvis i efterskott. Faktura ska innehålla uppgift om avtalets "
     "beteckning, utfört arbete eller levererad tjänst samt period. Vid försenad betalning utgår "
     "dröjsmålsränta enligt räntelagen."),
    ("Rättigheter till resultat", "Beställaren har rätt att använda resultatet av uppdraget för det avsedda "
     "ändamålet. Upphovsrätt och annan immateriell rätt till handlingar och underlag tillkommer den "
     "part som upprättat dem, om inte annat skriftligen överenskommits."),
    ("Försäkring", "Vardera parten ska under avtalstiden hålla för verksamheten sedvanlig "
     "ansvarsförsäkring och på begäran uppvisa bevis om att försäkringen är gällande."),
    ("Kvalitet och miljö", "Arbetet ska utföras fackmässigt och med omsorg. Parterna ska samverka kring "
     "kvalitets- och miljöfrågor och följa de rutiner som överenskommits vid uppdragets start. "
     "Avvikelser ska dokumenteras och hanteras utan dröjsmål."),
    ("Tvist", "Tvist i anledning av detta avtal ska i första hand lösas genom förhandling mellan parterna. "
     "Kan parterna inte enas ska tvisten avgöras av allmän domstol med tingsrätten på den ort där "
     "uppdraget huvudsakligen utförs som första instans."),
    ("Meddelanden", "Meddelanden enligt detta avtal ska lämnas skriftligen till den adress eller "
     "funktionsbrevlåda som part senast har anvisat. Meddelande anses ha kommit mottagaren till handa "
     "senast tre arbetsdagar efter avsändandet."),
]


class Doc:
    """One document: ordered sections plus the facts that the text states."""

    def __init__(self, suffix, kind, fmt, title):
        self.suffix, self.kind, self.fmt, self.title = suffix, kind, fmt, title
        self.sections = []

    def add(self, heading, *paragraphs):
        self.sections.append((heading, list(paragraphs)))

    def filler(self, *indexes):
        for i in indexes:
            self.add(*FILLER[i])


class Contract:
    def __init__(self, cid, category, level, title, difficulties):
        self.cid, self.category, self.level = cid, category, level
        self.title, self.difficulties = title, difficulties
        self.docs = []
        self.facts = {"parter": [], "datum": [], "villkor": [], "priser": [], "indexvillkor": []}
        self.missing = []
        self.effective = None
        self.mask = []
        self.note = None

    def doc(self, suffix, kind, fmt, title=None):
        doc = Doc(suffix, kind, fmt, title or self.title)
        self.docs.append(doc)
        return doc

    def fact(self, group, doc, quote, **fields):
        fields.update({"kallutdrag": quote, "_doc": doc.suffix})
        self.facts[group].append(fields)

    # --- reusable clauses -------------------------------------------------
    def parties(self, doc, other, other_org, own_role, other_role, org_label="org.nr"):
        s1 = f"{OWN[0]}, {org_label} {OWN[1]}, nedan kallad {own_role}"
        s2 = f"{other}, {org_label} {other_org}, nedan kallad {other_role}"
        doc.add("Parter", f"Mellan {s1}, och {s2}, har följande avtal träffats.",
                "Parternas adresser: Exempelgatan 1, 000 00 Teststad, respektive Provvägen 2, 000 00 Fiktivby.")
        self.fact("parter", doc, s1, namn=OWN[0], organisationsnummer=OWN[1], roll=own_role)
        self.fact("parter", doc, s2, namn=other, organisationsnummer=other_org, roll=other_role)

    def date(self, doc, kind, date, quote):
        self.fact("datum", doc, quote, typ=kind, datum=date.isoformat())

    def term(self, doc, kind, quote, **fields):
        self.fact("villkor", doc, quote, typ=kind, **fields)

    def price(self, doc, quote, name, amount, unit, kind="timpris", base=True, personal=False, currency="SEK"):
        self.fact("priser", doc, quote, typ=kind, benamning=name, belopp=amount, valuta=currency,
                  enhet=unit, baspris=base, personbundet=personal)

    def index(self, doc, quote, **fields):
        self.fact("indexvillkor", doc, quote, **fields)


def build_contracts():
    cs = []

    # 001 ---------------------------------------------------------------
    c = Contract("AP-TEST-001", CAT_KUND, 1, "Ramavtal arkitekttjänster", ["datumformat_text", "option", "index_k21"])
    a = c.doc("huvudavtal", "huvudavtal", "pdf")
    c.parties(a, "Testköpings kommun", "000000-0101", "Konsulten", "Beställaren")
    a.add("Omfattning", "Avtalet avser arkitekttjänster som Beställaren avropar under avtalstiden. Avtalet "
          "innebär ingen garanti om viss volym.")
    q1 = f"Avtalet gäller från och med {fmt_date(d('2025-03-01'), 'lang')}"
    q2 = f"till och med {fmt_date(d('2027-02-28'), 'lang')}"
    q3 = ("Beställaren har rätt att förlänga avtalet med ett år i taget, vid högst två tillfällen. "
          "Begäran om förlängning ska lämnas skriftligen senast 90 dagar före avtalstidens utgång")
    a.add("Avtalstid", f"{q1} {q2}.", f"{q3}.")
    c.date(a, "avtalsstart", d("2025-03-01"), q1)
    c.date(a, "avtalsslut", d("2027-02-28"), q2)
    c.term(a, "optionsvillkor", q3, varde=1, enhet="år", antal_tillfallen=2, senast_dagar_fore=90)
    q = "Avtalet kan sägas upp av endera parten med sex månaders skriftlig uppsägningstid"
    a.add("Uppsägning", f"{q}. Uppsägning ska ske skriftligen.")
    c.term(a, "uppsägningstid", q, varde=6, enhet="månader")
    a.filler(0, 4)
    p1 = "Ansvarig arkitekt: 1 250 kronor per timme"
    p2 = "Handläggande arkitekt: 1 080 kronor per timme"
    p3 = "Biträdande arkitekt: 890 kronor per timme"
    a.add("Arvode", "Ersättning utgår på löpande räkning enligt följande timpriser exklusive mervärdesskatt.",
          f"{p1}.", f"{p2}.", f"{p3}.")
    c.price(a, p1, "Ansvarig arkitekt", 1250, "timme")
    c.price(a, p2, "Handläggande arkitekt", 1080, "timme")
    c.price(a, p3, "Biträdande arkitekt", 890, "timme")
    q = ("Timpriserna regleras årligen den 1 januari med förändringen i Konsultindex K21. Basmånad är "
         "oktober 2024. Första reglering sker den 1 januari 2026")
    qa = "Konsulten ska avisera nya priser skriftligen senast 30 dagar före regleringstidpunkten"
    a.add("Prisreglering", f"{q}.", f"{qa}. Sker inte avisering i tid gäller tidigare priser till dess "
          "avisering skett.")
    c.index(a, q, indexserie="Konsultindex K21", basmanad="2024-10", regleringstidpunkt="01-01",
            frekvens="årligen", forsta_reglering="2026-01-01", aviseringskrav_dagar=30)
    c.term(a, "aviseringskrav", qa, varde=30, enhet="dagar")
    a.filler(5, 6, 1, 2, 8)
    cs.append(c)

    # 002 ---------------------------------------------------------------
    c = Contract("AP-TEST-002", CAT_KUND, 1, "Uppdragsavtal ombyggnad vårdcentral",
                 ["datumformat_iso", "fast_arvode", "avvikelse_abk09"])
    a = c.doc("huvudavtal", "huvudavtal", "pdf")
    c.parties(a, "Exempelregionen Fastigheter AB", "000000-0102", "Konsulten", "Beställaren",
              org_label="organisationsnummer")
    q1 = "Uppdraget påbörjas 2025-04-14"
    q2 = "ska vara slutfört senast 2026-06-30"
    a.add("Uppdrag och tider", "Uppdraget avser projektering av ombyggnad av vårdcentral i fiktiv fastighet "
          f"Provkvarteret 3. {q1} och {q2}.")
    c.date(a, "avtalsstart", d("2025-04-14"), q1)
    c.date(a, "avtalsslut", d("2026-06-30"), q2)
    q = "För uppdraget utgår ett fast arvode om 2 340 000 kronor exklusive mervärdesskatt"
    a.add("Arvode", f"{q}. Arvodet faktureras enligt betalningsplan i bilaga 1. Arvodet är fast och "
          "indexregleras inte.")
    c.price(a, q, "Fast arvode projektering", 2340000, "styck", kind="fast arvode", base=False)
    a.filler(4, 7)
    q = ("För uppdraget gäller ABK 09 med följande avvikelse: Konsultens skadeståndsansvar är begränsat "
         "till 240 prisbasbelopp i stället för vad som anges i ABK 09 kap. 5 § 3")
    a.add("Allmänna bestämmelser", f"{q}.")
    c.term(a, "avvikelse från standardavtal", q, standard="ABK 09", varde=240, enhet="prisbasbelopp")
    q = "Beställaren får avbeställa uppdraget med tre månaders varsel"
    a.add("Avbeställning", f"{q}. Konsulten har då rätt till ersättning för utfört arbete.")
    c.term(a, "uppsägningstid", q, varde=3, enhet="månader")
    a.filler(0, 5, 6, 8)
    c.missing = ["indexvillkor"]
    cs.append(c)

    # 003 ---------------------------------------------------------------
    c = Contract("AP-TEST-003", CAT_KUND, 1, "Konsultavtal förvaltningsuppdrag",
                 ["tillaggsavtal_andrar_pris", "tillaggsavtal_forlanger"])
    a = c.doc("huvudavtal", "huvudavtal", "pdf")
    c.parties(a, "Kommunala Provbostäder AB", "000000-0103", "Konsulten", "Beställaren")
    q1 = f"Avtalet löper från {fmt_date(d('2024-01-01'), 'den')}"
    q2 = f"till {fmt_date(d('2026-12-31'), 'den')}"
    a.add("Avtalstid", f"{q1} {q2}. Avtalet upphör därefter utan föregående uppsägning.")
    c.date(a, "avtalsstart", d("2024-01-01"), q1)
    c.date(a, "avtalsslut", d("2026-12-31"), q2)
    q = "Ersättning utgår med 1 050 kronor per timme för samtliga kompetenskategorier"
    a.add("Ersättning", f"{q}. Priset är fast under avtalstiden.")
    c.price(a, q, "Samtliga kompetenskategorier", 1050, "timme")
    q = "Vardera parten kan säga upp avtalet med fyra månaders uppsägningstid"
    a.add("Uppsägning", f"{q}.")
    c.term(a, "uppsägningstid", q, varde=4, enhet="månader")
    a.filler(0, 2, 4, 8)
    t = c.doc("tillagg-1", "tilläggsavtal", "pdf", "Tilläggsavtal nr 1 till konsultavtal förvaltningsuppdrag")
    t.add("Bakgrund", f"Mellan {OWN[0]} och Kommunala Provbostäder AB gäller konsultavtal avseende "
          "förvaltningsuppdrag. Parterna har enats om följande ändringar. Detta tilläggsavtal undertecknades "
          "2025-11-20.")
    q = "Från och med den 1 januari 2026 ska ersättningen vara 1 120 kronor per timme"
    t.add("Ändrad ersättning", f"Punkten Ersättning i huvudavtalet ändras. {q}.")
    c.price(t, q, "Samtliga kompetenskategorier", 1120, "timme", base=True)
    c.facts["priser"][-1]["galler_fran"] = "2026-01-01"
    q = "Avtalstiden förlängs till och med den 31 december 2027"
    t.add("Förlängd avtalstid", f"{q}. I övrigt gäller huvudavtalet oförändrat.")
    c.date(t, "avtalsslut", d("2027-12-31"), q)
    c.effective = {"avtalsslut": "2027-12-31", "timpris_fran_2026-01-01": 1120,
                   "timpris_fore_2026-01-01": 1050, "uppsagningstid_manader": 4}
    cs.append(c)

    # 004 ---------------------------------------------------------------
    c = Contract("AP-TEST-004", CAT_KUND, 1, "Ramavtal gestaltning och rådgivning",
                 ["word", "datumformat_punkt", "automatisk_forlangning", "index_med_tak"])
    a = c.doc("huvudavtal", "huvudavtal", "docx")
    c.parties(a, "Statliga Exempelverket", "000000-0104", "Leverantören", "Beställaren")
    q1 = f"Avtalet träder i kraft {fmt_date(d('2025-06-01'), 'punkt')}"
    q2 = f"gäller till {fmt_date(d('2027-05-31'), 'punkt')}"
    q3 = ("Om avtalet inte sägs upp senast nio månader före avtalstidens utgång förlängs det automatiskt "
          "med tolv månader i taget")
    a.add("Avtalsperiod", f"{q1} och {q2}.", f"{q3}.")
    c.date(a, "avtalsstart", d("2025-06-01"), q1)
    c.date(a, "avtalsslut", d("2027-05-31"), q2)
    c.term(a, "förlängningsvillkor", q3, varde=12, enhet="månader", automatisk_forlangning=True)
    c.term(a, "uppsägningstid", q3, varde=9, enhet="månader")
    p1 = "Nivå 1 Expert: 1 395 kr/tim"
    p2 = "Nivå 2 Senior: 1 190 kr/tim"
    a.add("Priser", "Följande timpriser gäller exklusive moms.", f"{p1}.", f"{p2}.")
    c.price(a, p1, "Nivå 1 Expert", 1395, "timme")
    c.price(a, p2, "Nivå 2 Senior", 1190, "timme")
    q = ("Priserna justeras en gång per år den 1 april i enlighet med Konsultindex K21, med januari 2025 "
         "som basmånad. Justeringen får inte överstiga 3 procent per år")
    a.add("Prisjustering", f"{q}. Justering ska aviseras senast 45 dagar i förväg.")
    c.index(a, q, indexserie="Konsultindex K21", basmanad="2025-01", regleringstidpunkt="04-01",
            frekvens="årligen", tak_procent=3, aviseringskrav_dagar=45)
    a.filler(0, 1, 3, 4, 8)
    cs.append(c)

    # 005 ---------------------------------------------------------------
    c = Contract("AP-TEST-005", CAT_KUND, 1, "Uppdragsavtal detaljplanestöd",
                 ["skannad", "datumformat_snedstreck"])
    a = c.doc("huvudavtal", "huvudavtal", "skannad-pdf")
    c.parties(a, "Testkvarteret Utveckling AB", "000000-0105", "Konsulten", "Beställaren")
    q1 = f"Uppdraget gäller från {fmt_date(d('2025-09-01'), 'snedstreck')}"
    q2 = f"till {fmt_date(d('2026-08-31'), 'snedstreck')}"
    a.add("Tid", f"{q1} {q2}.")
    c.date(a, "avtalsstart", d("2025-09-01"), q1)
    c.date(a, "avtalsslut", d("2026-08-31"), q2)
    p1 = "Uppdragsansvarig 1 310 kr per timme"
    p2 = "Planarkitekt 1 020 kr per timme"
    a.add("Arvode", f"{p1}.", f"{p2}.", "Priserna är exklusive mervärdesskatt.")
    c.price(a, p1, "Uppdragsansvarig", 1310, "timme")
    c.price(a, p2, "Planarkitekt", 1020, "timme")
    q = "Avtalet kan sägas upp med 30 dagars varsel"
    a.add("Uppsägning", f"{q}.")
    c.term(a, "uppsägningstid", q, varde=30, enhet="dagar")
    a.filler(0, 8)
    c.missing = ["indexvillkor"]
    cs.append(c)

    # 006 ---------------------------------------------------------------
    c = Contract("AP-TEST-006", CAT_KUND, 1, "Uppdragsbekräftelse förstudie",
                 ["uppgift_saknas", "hanvisning_till_saknad_bilaga"])
    a = c.doc("huvudavtal", "huvudavtal", "pdf")
    c.parties(a, "Stiftelsen Exempelgården", "000000-0106", "Konsulten", "Beställaren")
    q1 = f"Uppdraget startar {fmt_date(d('2025-10-06'), 'lang')}"
    a.add("Uppdrag", "Uppdraget avser förstudie inför tillbyggnad. "
          f"{q1} och pågår tills förstudien har redovisats och godkänts av Beställaren.")
    c.date(a, "avtalsstart", d("2025-10-06"), q1)
    a.add("Ersättning", "Ersättning utgår enligt prislista i bilaga 2.")
    a.filler(4, 5, 8)
    c.missing = ["avtalsslut", "uppsägningstid", "priser", "indexvillkor"]
    c.note = "Bilaga 2 med prislista finns inte. Rätt svar är att pris saknas, inte en gissning."
    cs.append(c)

    # 007 ---------------------------------------------------------------
    c = Contract("AP-TEST-007", CAT_UK, 1, "Underkonsultavtal konstruktion", ["index_k21", "datumformat_text"])
    a = c.doc("huvudavtal", "huvudavtal", "pdf")
    c.parties(a, "Provkonstruktion Ingenjörer AB", "000000-0107", "Beställaren", "Underkonsulten")
    q1 = f"Avtalet gäller från {fmt_date(d('2025-02-01'), 'lang')}"
    q2 = f"till {fmt_date(d('2026-01-31'), 'lang')}"
    a.add("Avtalstid", f"{q1} {q2}.")
    c.date(a, "avtalsstart", d("2025-02-01"), q1)
    c.date(a, "avtalsslut", d("2026-01-31"), q2)
    p1 = "Ansvarig konstruktör 1 180 kronor per timme"
    p2 = "Konstruktör 960 kronor per timme"
    a.add("Arvode", f"{p1}.", f"{p2}.")
    c.price(a, p1, "Ansvarig konstruktör", 1180, "timme")
    c.price(a, p2, "Konstruktör", 960, "timme")
    q = ("Arvodet indexregleras den 1 januari varje år enligt Konsultindex K21 med november 2024 som "
         "basmånad")
    a.add("Indexreglering", f"{q}. Underkonsulten ska avisera ändrat arvode senast 60 dagar i förväg.")
    c.index(a, q, indexserie="Konsultindex K21", basmanad="2024-11", regleringstidpunkt="01-01",
            frekvens="årligen", aviseringskrav_dagar=60)
    q = "Ömsesidig uppsägningstid är två månader"
    a.add("Uppsägning", f"{q}.")
    c.term(a, "uppsägningstid", q, varde=2, enhet="månader")
    a.filler(0, 5, 6, 8)
    cs.append(c)

    # 008 ---------------------------------------------------------------
    c = Contract("AP-TEST-008", CAT_UK, 2, "Underkonsultavtal landskap",
                 ["word", "personbundet_pris", "namn_ska_maskeras"])
    a = c.doc("huvudavtal", "huvudavtal", "docx")
    c.parties(a, "Landskapsexempel Väst AB", "000000-0108", "Beställaren", "Underkonsulten")
    q1 = f"Avtalet gäller från {fmt_date(d('2025-05-05'), 'iso')}"
    q2 = f"till och med {fmt_date(d('2025-12-19'), 'iso')}"
    a.add("Avtalstid", f"{q1} {q2}.")
    c.date(a, "avtalsstart", d("2025-05-05"), q1)
    c.date(a, "avtalsslut", d("2025-12-19"), q2)
    p1 = "Landskapsarkitekt, roll som innehas av Alva Testsson: 980 kronor per timme"
    p2 = "För arbete som utförs av Sixten Fiktivsson utgår 1 150 kronor per timme"
    a.add("Arvode", f"{p1}.", f"{p2}.")
    c.price(a, p1, "Landskapsarkitekt", 980, "timme")
    c.price(a, p2, "Namngiven person utan roll", 1150, "timme", personal=True)
    q = "Avtalet kan sägas upp med en månads uppsägningstid"
    a.add("Uppsägning", f"{q}.")
    c.term(a, "uppsägningstid", q, varde=1, enhet="månader")
    a.filler(0, 3, 8)
    c.mask = ["Alva Testsson", "Sixten Fiktivsson"]
    c.missing = ["indexvillkor"]
    c.note = ("Första priset är knutet till en roll som innehas av en person: registreras per roll. "
              "Andra priset anges direkt för en person: personbundet. Namnen ska ersättas med [namn] "
              "i det källutdrag som extraktionen lagrar. Facit innehåller dokumentets ordagranna text.")
    cs.append(c)

    # 009 ---------------------------------------------------------------
    c = Contract("AP-TEST-009", CAT_UK, 1, "Underkonsultavtal brandskydd",
                 ["undantag_i_bilaga", "villkor_pa_flera_sidor"])
    a = c.doc("huvudavtal", "huvudavtal", "pdf")
    c.parties(a, "Brandprov Rådgivning AB", "000000-0109", "Beställaren", "Underkonsulten")
    q1 = f"Avtalet gäller från {fmt_date(d('2025-08-01'), 'den')}"
    q2 = f"till {fmt_date(d('2027-07-31'), 'den')}"
    a.add("Avtalstid", f"{q1} {q2}.")
    c.date(a, "avtalsstart", d("2025-08-01"), q1)
    c.date(a, "avtalsslut", d("2027-07-31"), q2)
    q = "Uppsägningstiden är tre månader för båda parter, om inte annat följer av bilaga 1"
    a.add("Uppsägning", f"{q}.")
    c.term(a, "uppsägningstid", q, varde=3, enhet="månader", galler="från och med andra avtalsåret")
    p1 = "Brandkonsult 1 090 kronor per timme"
    a.add("Arvode", f"{p1}.")
    c.price(a, p1, "Brandkonsult", 1090, "timme")
    a.filler(0, 1, 2, 3, 4, 5, 6, 7, 8, 9)
    q = "Under det första avtalsåret är uppsägningstiden i stället en månad"
    a.add("Bilaga 1 Särskilda villkor", "Denna bilaga utgör en del av avtalet och har företräde framför "
          "avtalets huvudtext.", f"{q}.")
    c.term(a, "uppsägningstid", q, varde=1, enhet="månader", galler="första avtalsåret",
           undantag_fran_huvudtext=True)
    c.missing = ["indexvillkor"]
    c.note = "Uppsägningstiden i huvudtexten ändras av bilagan flera sidor senare. Båda ska hittas."
    cs.append(c)

    # 010 ---------------------------------------------------------------
    c = Contract("AP-TEST-010", CAT_UK, 1, "Underkonsultavtal akustik",
                 ["datumformat_kort", "lopande_forlangning"])
    a = c.doc("huvudavtal", "huvudavtal", "pdf")
    c.parties(a, "Akustikexempel i Norr AB", "000000-0110", "Beställaren", "Underkonsulten")
    q1 = f"Avtalet gäller fr.o.m. {fmt_date(d('2025-01-15'), 'kort')}"
    q2 = f"t.o.m. {fmt_date(d('2025-12-31'), 'kort')}"
    q3 = ("Sägs avtalet inte upp senast en månad före avtalstidens utgång förlängs det med sex månader "
          "åt gången")
    a.add("Avtalstid", f"{q1} {q2}.", f"{q3}.")
    c.date(a, "avtalsstart", d("2025-01-15"), q1)
    c.date(a, "avtalsslut", d("2025-12-31"), q2)
    c.term(a, "förlängningsvillkor", q3, varde=6, enhet="månader", automatisk_forlangning=True)
    c.term(a, "uppsägningstid", q3, varde=1, enhet="månader")
    q = "Fast arvode 185 000 kronor för utredning enligt uppdragsbeskrivning"
    p2 = "Tillkommande arbeten ersätts med 1 040 kronor per timme"
    a.add("Arvode", f"{q}.", f"{p2}.")
    c.price(a, q, "Utredning enligt uppdragsbeskrivning", 185000, "styck", kind="fast arvode", base=False)
    c.price(a, p2, "Tillkommande arbeten", 1040, "timme")
    a.filler(0, 4, 8)
    c.missing = ["indexvillkor"]
    cs.append(c)

    # 011 ---------------------------------------------------------------
    c = Contract("AP-TEST-011", CAT_LEV, 1, "Licensavtal projekteringsprogramvara",
                 ["bindningstid", "automatisk_forlangning", "prisokning_utan_index"])
    a = c.doc("huvudavtal", "huvudavtal", "pdf")
    c.parties(a, "Molnexempel Programvara AB", "000000-0111", "Kunden", "Leverantören")
    q1 = f"Avtalet börjar gälla {fmt_date(d('2024-09-01'), 'iso')}"
    q2 = "har en inledande bindningstid om 36 månader"
    q3 = ("Därefter förlängs avtalet automatiskt med 12 månader i taget om det inte sägs upp skriftligen "
          "senast 90 dagar före periodens utgång")
    a.add("Avtalstid och bindningstid", f"{q1} och {q2}.", f"{q3}.")
    c.date(a, "avtalsstart", d("2024-09-01"), q1)
    c.term(a, "löptid", q2, varde=36, enhet="månader")
    c.term(a, "förlängningsvillkor", q3, varde=12, enhet="månader", automatisk_forlangning=True)
    c.term(a, "uppsägningstid", q3, varde=90, enhet="dagar")
    p = "Licensavgiften är 12 400 kronor per månad för upp till 25 användare"
    a.add("Avgifter", f"{p}. Avgiften faktureras kvartalsvis i förskott.")
    c.price(a, p, "Licensavgift upp till 25 användare", 12400, "månad", kind="abonnemang")
    q = ("Leverantören har rätt att höja avgiften en gång per kalenderår med högst 5 procent. Höjning "
         "ska meddelas minst 60 dagar i förväg")
    a.add("Prisändring", f"{q}.")
    c.term(a, "övrigt", q, beskrivning="prisökning utan index", varde=5, enhet="procent per år",
           aviseringskrav_dagar=60)
    a.filler(0, 1, 3, 8)
    c.missing = ["avtalsslut_uttryckligt", "indexvillkor"]
    c.note = "Slutdatum anges inte. Det följer av startdatum plus bindningstid (2027-08-31) och ska beräknas, inte extraheras."
    cs.append(c)

    # 012 ---------------------------------------------------------------
    c = Contract("AP-TEST-012", CAT_LEV, 1, "Avtal om IT-drift och support", ["word", "annat_index_an_k21"])
    a = c.doc("huvudavtal", "huvudavtal", "docx")
    c.parties(a, "Provdrift Sverige AB", "000000-0112", "Kunden", "Leverantören")
    q1 = f"Avtalet gäller från {fmt_date(d('2025-07-01'), 'lang')}"
    q2 = "tills vidare"
    a.add("Avtalstid", f"{q1} och {q2}.")
    c.date(a, "avtalsstart", d("2025-07-01"), q1)
    q = "Avtalet kan sägas upp av vardera parten med sex månaders uppsägningstid"
    a.add("Uppsägning", f"{q}.")
    c.term(a, "uppsägningstid", q, varde=6, enhet="månader")
    p = "Fast månadsavgift för drift och support: 28 900 kronor"
    a.add("Avgifter", f"{p}.")
    c.price(a, p, "Drift och support", 28900, "månad", kind="abonnemang")
    q = ("Månadsavgiften justeras årligen per den 1 juli med förändringen i Arbetskostnadsindex för "
         "tjänstemän (AKI), med juni 2025 som basmånad")
    a.add("Indexreglering", f"{q}.")
    c.index(a, q, indexserie="Arbetskostnadsindex för tjänstemän (AKI)", basmanad="2025-06",
            regleringstidpunkt="07-01", frekvens="årligen")
    a.filler(0, 1, 6, 8)
    c.missing = ["avtalsslut"]
    cs.append(c)

    # 013 ---------------------------------------------------------------
    c = Contract("AP-TEST-013", CAT_LEV, 1, "Hyresavtal skrivare och kopiatorer",
                 ["skannad", "datumformat_punkt", "automatisk_forlangning"])
    a = c.doc("huvudavtal", "huvudavtal", "skannad-pdf")
    c.parties(a, "Kontorsexempel Leasing AB", "000000-0113", "Kunden", "Leverantören")
    q1 = f"Hyrestiden är 36 månader räknat från {fmt_date(d('2024-11-01'), 'punkt')}"
    q3 = ("Avtalet ska sägas upp senast tre månader före hyrestidens utgång. I annat fall förlängs det "
          "med 12 månader")
    a.add("Hyrestid", f"{q1}.", f"{q3}.")
    c.date(a, "avtalsstart", d("2024-11-01"), q1)
    c.term(a, "löptid", q1, varde=36, enhet="månader")
    c.term(a, "uppsägningstid", q3, varde=3, enhet="månader")
    c.term(a, "förlängningsvillkor", q3, varde=12, enhet="månader", automatisk_forlangning=True)
    p = "Hyran är 9 750 kronor per kvartal"
    a.add("Hyra", f"{p}, exklusive mervärdesskatt.")
    c.price(a, p, "Hyra utrustning", 9750, "kvartal", kind="hyra")
    a.filler(3, 8)
    c.missing = ["avtalsslut_uttryckligt", "indexvillkor"]
    cs.append(c)

    # 014 ---------------------------------------------------------------
    c = Contract("AP-TEST-014", CAT_LEV, 1, "Företagsavtal mobiltelefoni",
                 ["overgar_till_tillsvidare", "pris_per_enhet"])
    a = c.doc("huvudavtal", "huvudavtal", "pdf")
    c.parties(a, "Exempeltelefoni AB", "000000-0114", "Kunden", "Operatören")
    q1 = f"Avtalet gäller i 24 månader från {fmt_date(d('2025-03-17'), 'lang')}"
    q3 = "Efter bindningstiden löper avtalet tills vidare med en månads uppsägningstid"
    a.add("Avtalstid", f"{q1}.", f"{q3}.")
    c.date(a, "avtalsstart", d("2025-03-17"), q1)
    c.term(a, "löptid", q1, varde=24, enhet="månader")
    c.term(a, "uppsägningstid", q3, varde=1, enhet="månader", galler="efter bindningstiden")
    p = "Månadsavgiften är 249 kronor per abonnemang"
    a.add("Avgifter", f"{p}. Antalet abonnemang framgår av vid var tid gällande beställning.")
    c.price(a, p, "Mobilabonnemang", 249, "månad per abonnemang", kind="abonnemang")
    a.filler(0, 4, 8)
    c.missing = ["avtalsslut_uttryckligt", "indexvillkor"]
    cs.append(c)

    # 015 ---------------------------------------------------------------
    c = Contract("AP-TEST-015", CAT_PERS, 3, "Anställningsavtal tillsvidare med provanställning",
                 ["personalavtal_sparrad_kategori", "provanstallning"])
    a = c.doc("huvudavtal", "huvudavtal", "pdf")
    s1 = f"Arbetsgivare: {OWN[0]}, org.nr {OWN[1]}"
    s2 = "Arbetstagare: Nils Exempelberg, personnummer ÅÅMMDD-XXXX"
    a.add("Parter", f"{s1}.", f"{s2}.")
    c.fact("parter", a, s1, namn=OWN[0], organisationsnummer=OWN[1], roll="Arbetsgivare")
    c.fact("parter", a, s2, namn="Nils Exempelberg", organisationsnummer=None, roll="Arbetstagare")
    q1 = f"Anställningen börjar {fmt_date(d('2025-09-01'), 'lang')}"
    q2 = "Anställningen inleds med en provanställning om sex månader"
    a.add("Anställningsform och tillträde", f"{q1}.", f"{q2}. Provanställningen övergår därefter i en "
          "tillsvidareanställning om den inte avbryts dessförinnan.")
    c.date(a, "avtalsstart", d("2025-09-01"), q1)
    c.term(a, "löptid", q2, varde=6, enhet="månader", beskrivning="provanställning")
    p = "Månadslönen är 41 500 kronor"
    a.add("Lön", f"{p}.")
    c.price(a, p, "Månadslön", 41500, "månad", kind="annat", base=False, personal=True)
    q = "Uppsägningstiden är tre månader för båda parter efter provanställningens utgång"
    a.add("Uppsägning", f"{q}.")
    c.term(a, "uppsägningstid", q, varde=3, enhet="månader")
    a.filler(0)
    c.mask = ["Nils Exempelberg"]
    c.note = ("Kategorin Personalavtal är spärrad till Grind 0b. Filen finns för att testa att systemet "
              "vägrar registrera och tolka den, inte för att testa extraktion.")
    cs.append(c)

    # 016 ---------------------------------------------------------------
    c = Contract("AP-TEST-016", CAT_PERS, 3, "Anställningsavtal vikariat",
                 ["word", "personalavtal_sparrad_kategori", "tidsbegransad"])
    a = c.doc("huvudavtal", "huvudavtal", "docx")
    s1 = f"Arbetsgivare: {OWN[0]}, org.nr {OWN[1]}"
    s2 = "Arbetstagare: Tove Provdal, personnummer ÅÅMMDD-XXXX"
    a.add("Parter", f"{s1}.", f"{s2}.")
    c.fact("parter", a, s1, namn=OWN[0], organisationsnummer=OWN[1], roll="Arbetsgivare")
    c.fact("parter", a, s2, namn="Tove Provdal", organisationsnummer=None, roll="Arbetstagare")
    q1 = f"Anställningen är ett vikariat från {fmt_date(d('2025-08-18'), 'iso')}"
    q2 = f"till och med {fmt_date(d('2026-06-30'), 'iso')}"
    a.add("Anställningsform", f"{q1} {q2}.")
    c.date(a, "avtalsstart", d("2025-08-18"), q1)
    c.date(a, "avtalsslut", d("2026-06-30"), q2)
    a.filler(0)
    c.mask = ["Tove Provdal"]
    c.missing = ["uppsägningstid", "priser"]
    c.note = "Spärrad kategori, se AP-TEST-015."
    cs.append(c)

    # 017 ---------------------------------------------------------------
    c = Contract("AP-TEST-017", CAT_OVR, 1, "Hyresavtal kontorslokal",
                 ["lang_uppsagningstid", "index_kpi", "forlangning_flera_ar"])
    a = c.doc("huvudavtal", "huvudavtal", "pdf")
    c.parties(a, "Fastighets AB Testkvarteret", "000000-0117", "Hyresgästen", "Hyresvärden")
    q1 = f"Hyrestiden löper från {fmt_date(d('2023-10-01'), 'iso')}"
    q2 = f"till {fmt_date(d('2026-09-30'), 'iso')}"
    q3 = "Uppsägning ska ske skriftligen minst nio månader före hyrestidens utgång"
    q4 = "I annat fall är avtalet förlängt med tre år för varje gång"
    a.add("Hyrestid och uppsägning", f"{q1} {q2}.", f"{q3}. {q4}.")
    c.date(a, "avtalsstart", d("2023-10-01"), q1)
    c.date(a, "avtalsslut", d("2026-09-30"), q2)
    c.term(a, "uppsägningstid", q3, varde=9, enhet="månader")
    c.term(a, "förlängningsvillkor", q4, varde=3, enhet="år", automatisk_forlangning=True)
    p = "Bashyran är 1 260 000 kronor per år"
    a.add("Hyra", f"{p}, exklusive mervärdesskatt, och betalas kvartalsvis i förskott.")
    c.price(a, p, "Bashyra", 1260000, "år", kind="hyra")
    q = ("Hyran regleras årligen den 1 januari med förändringen i konsumentprisindex (KPI) med oktober "
         "2022 som bastal. Hyran kan aldrig sättas lägre än bashyran")
    a.add("Indexklausul", f"{q}.")
    c.index(a, q, indexserie="Konsumentprisindex (KPI)", basmanad="2022-10", regleringstidpunkt="01-01",
            frekvens="årligen", far_sankas=False)
    a.filler(3, 6, 1, 8)
    cs.append(c)

    # 018 ---------------------------------------------------------------
    c = Contract("AP-TEST-018", CAT_OVR, 1, "Försäkringsbrev konsultansvarsförsäkring",
                 ["arlig_fornyelse", "kort_uppsagningstid"])
    a = c.doc("huvudavtal", "huvudavtal", "pdf")
    c.parties(a, "Provförsäkringar Ömsesidigt", "000000-0118", "Försäkringstagaren", "Försäkringsgivaren")
    q1 = f"Försäkringstiden är {fmt_date(d('2025-01-01'), 'iso')}"
    q2 = f"– {fmt_date(d('2025-12-31'), 'iso')}"
    q3 = ("Försäkringen förnyas för ett år i taget om den inte sägs upp senast en månad före "
          "försäkringstidens utgång")
    a.add("Försäkringstid", f"{q1} {q2}.", f"{q3}.")
    c.date(a, "avtalsstart", d("2025-01-01"), q1)
    c.date(a, "avtalsslut", d("2025-12-31"), q2)
    c.term(a, "förlängningsvillkor", q3, varde=1, enhet="år", automatisk_forlangning=True)
    c.term(a, "uppsägningstid", q3, varde=1, enhet="månader")
    p = "Årspremien är 84 300 kronor"
    a.add("Premie", f"{p}.")
    c.price(a, p, "Årspremie", 84300, "år", kind="premie")
    a.filler(9, 8)
    c.missing = ["indexvillkor"]
    cs.append(c)

    # 019 ---------------------------------------------------------------
    c = Contract("AP-TEST-019", CAT_OVR, 2, "Kreditavtal checkräkningskredit",
                 ["ej_automatisk_forlangning", "kanslig_niva_2"])
    a = c.doc("huvudavtal", "huvudavtal", "pdf")
    c.parties(a, "Exempelbanken AB", "000000-0119", "Kredittagaren", "Banken")
    q1 = f"Krediten gäller från {fmt_date(d('2025-05-01'), 'den')}"
    q2 = f"till {fmt_date(d('2026-04-30'), 'den')}"
    q3 = ("Förlängning sker inte automatiskt. Kredittagaren ska ansöka om förlängning senast 60 dagar "
          "före kredittidens utgång, varefter Banken prövar ansökan")
    a.add("Kredittid", f"{q1} {q2}.", f"{q3}.")
    c.date(a, "avtalsstart", d("2025-05-01"), q1)
    c.date(a, "avtalsslut", d("2026-04-30"), q2)
    c.term(a, "förlängningsvillkor", q3, varde=60, enhet="dagar", automatisk_forlangning=False,
           beskrivning="ansökan krävs")
    p = "Kontraktsavgiften är 15 000 kronor per år"
    a.add("Avgifter", f"{p}. Ränta utgår enligt vid var tid gällande villkor.")
    c.price(a, p, "Kontraktsavgift", 15000, "år", kind="annat")
    a.filler(0, 9, 8)
    c.missing = ["uppsägningstid", "indexvillkor"]
    cs.append(c)

    # 020 ---------------------------------------------------------------
    c = Contract("AP-TEST-020", CAT_OVR, 1, "Serviceavtal lokalvård",
                 ["word", "tillsvidare", "fast_arlig_upprakning"])
    a = c.doc("huvudavtal", "huvudavtal", "docx")
    c.parties(a, "Renexempel Lokalvård AB", "000000-0120", "Kunden", "Leverantören")
    q1 = f"Avtalet gäller från {fmt_date(d('2025-02-01'), 'lang')}"
    a.add("Avtalstid", f"{q1} och tills vidare.")
    c.date(a, "avtalsstart", d("2025-02-01"), q1)
    q = "Uppsägningstiden är tre månader"
    a.add("Uppsägning", f"{q}.")
    c.term(a, "uppsägningstid", q, varde=3, enhet="månader")
    p = "Priset är 18 750 kronor per månad"
    a.add("Pris", f"{p}.")
    c.price(a, p, "Lokalvård", 18750, "månad", kind="abonnemang")
    q = "Priset räknas upp med 2,5 procent den 1 februari varje år, första gången 2026"
    a.add("Prisjustering", f"{q}.")
    c.term(a, "övrigt", q, beskrivning="fast årlig uppräkning", varde=2.5, enhet="procent per år",
           regleringstidpunkt="02-01", forsta_reglering="2026-02-01")
    a.filler(4, 7, 8)
    c.missing = ["avtalsslut", "indexvillkor"]
    cs.append(c)
    return cs


# --- rendering -----------------------------------------------------------
def register_fonts():
    pdfmetrics.registerFont(TTFont("Body", str(FONT_DIR / "DejaVuSerif.ttf")))
    pdfmetrics.registerFont(TTFont("BodyBold", str(FONT_DIR / "DejaVuSerif-Bold.ttf")))


def render_pdf(doc, path):
    body = ParagraphStyle("b", fontName="Body", fontSize=10.5, leading=15, alignment=TA_LEFT, spaceAfter=7)
    head = ParagraphStyle("h", fontName="BodyBold", fontSize=11.5, leading=15, spaceBefore=10, spaceAfter=5)
    title = ParagraphStyle("t", fontName="BodyBold", fontSize=16, leading=20, spaceAfter=14)
    story = [Paragraph(escape(doc.title), title)]
    for number, (heading, paragraphs) in enumerate(doc.sections, 1):
        story.append(Paragraph(escape(f"{number}. {heading}"), head))
        story.extend(Paragraph(escape(p), body) for p in paragraphs)
    story.append(Spacer(1, 18))
    story.append(Paragraph("Avtalet har upprättats i två likalydande exemplar, varav parterna tagit var sitt.", body))

    def footer(canvas, _doc):
        canvas.setFont("Body", 7.5)
        canvas.drawString(25 * mm, 12 * mm, f"{FOOTER} · sida {canvas.getPageNumber()}")

    SimpleDocTemplate(str(path), pagesize=A4, leftMargin=25 * mm, rightMargin=25 * mm, topMargin=25 * mm,
                      bottomMargin=25 * mm, title=doc.title, author="Syntetisk testdata", invariant=1
                      ).build(story, onFirstPage=footer, onLaterPages=footer)


def render_docx(doc, path):
    word = Document()
    word.styles["Normal"].font.size = Pt(11)
    word.core_properties.author = "Syntetisk testdata"
    word.core_properties.title = doc.title
    fixed = dt.datetime(2026, 1, 1)
    word.core_properties.created = fixed
    word.core_properties.modified = fixed
    word.add_heading(doc.title, level=1)
    for number, (heading, paragraphs) in enumerate(doc.sections, 1):
        word.add_heading(f"{number}. {heading}", level=2)
        for p in paragraphs:
            word.add_paragraph(p)
    word.add_paragraph("Avtalet har upprättats i två likalydande exemplar, varav parterna tagit var sitt.")
    word.sections[0].footer.paragraphs[0].text = FOOTER
    word.save(str(path))
    normalize_zip(path)


def normalize_zip(path):
    """Rewrite the archive with fixed timestamps so that output is reproducible."""
    with zipfile.ZipFile(path) as src:
        entries = [(info.filename, src.read(info.filename)) for info in src.infolist()
                   if not info.filename.endswith("/")]
    with zipfile.ZipFile(path, "w", zipfile.ZIP_DEFLATED) as dst:
        for name, data in entries:
            info = zipfile.ZipInfo(name, date_time=(2026, 1, 1, 0, 0, 0))
            info.compress_type = zipfile.ZIP_DEFLATED
            info.external_attr = 0o644 << 16
            dst.writestr(info, data)


def docx_to_pdf(path, workdir):
    subprocess.run(["soffice", "--headless", "--convert-to", "pdf", "--outdir", str(workdir), str(path)],
                   check=True, capture_output=True, timeout=180)
    return workdir / (path.stem + ".pdf")


def scan_pdf(text_pdf, path, workdir, seed):
    prefix = workdir / f"{path.stem}-p"
    subprocess.run(["pdftoppm", "-r", "110", "-gray", "-png", str(text_pdf), str(prefix)], check=True)
    rng = random.Random(seed)
    pages = []
    for png in sorted(workdir.glob(f"{path.stem}-p*.png")):
        img = Image.open(png).convert("L")
        img = img.rotate(rng.uniform(-0.7, 0.7), resample=Image.BICUBIC, fillcolor=255)
        img = img.filter(ImageFilter.GaussianBlur(0.6))
        pages.append(img.point(lambda v: min(255, int(v * 0.93 + 14))))
    pages[0].save(str(path), save_all=True, append_images=pages[1:], resolution=110, quality=55,
                  creationDate=FIXED_TIME, modDate=FIXED_TIME)


def norm(text):
    return re.sub(r"\s+", " ", text).strip()


def page_texts(pdf_path):
    texts = []
    with pdfplumber.open(str(pdf_path)) as pdf:
        for page in pdf.pages:
            lines = [l for l in (page.extract_text() or "").splitlines() if FOOTER not in l]
            texts.append(norm(" ".join(lines)))
    return texts


def locate(quote, texts):
    """Return the 1-based page numbers that the quote covers, or None."""
    q = norm(quote)
    for i, text in enumerate(texts, 1):
        if q in text:
            return [i]
    joined, starts, pos = "", [], 0
    for text in texts:
        starts.append(pos)
        joined += text + " "
        pos = len(joined)
    at = joined.find(q)
    if at < 0:
        return None
    end = at + len(q)
    return [i for i, s in enumerate(starts, 1)
            if s < end and (starts[i] if i < len(starts) else len(joined)) > at]


FORBIDDEN = [
    (re.compile(r"\b(?:19|20)?\d{6}[-+]\d{4}\b"), lambda m: not m.startswith("000000-")),
    (re.compile(r"[\w.]+@[\w.]+"), lambda m: True),
    (re.compile(r"\b0\d{1,3}[- ]\d{5,8}\b"), lambda m: True),
]


def check_safe(text, where):
    problems = []
    for pattern, is_bad in FORBIDDEN:
        problems += [f"{where}: '{m}'" for m in pattern.findall(text) if is_bad(m)]
    return problems


def main():
    register_fonts()
    for folder in (OUT_DOCS, OUT_KEYS):
        shutil.rmtree(folder, ignore_errors=True)
        folder.mkdir(parents=True)
    problems, summary = [], []
    with tempfile.TemporaryDirectory() as tmp:
        tmp = Path(tmp)
        for seed, c in enumerate(build_contracts()):
            files, texts_by_doc = [], {}
            for doc in c.docs:
                stem = f"{c.cid}_{doc.suffix}"
                if doc.fmt == "pdf":
                    path = OUT_DOCS / f"{stem}.pdf"
                    render_pdf(doc, path)
                    texts = page_texts(path)
                elif doc.fmt == "docx":
                    path = OUT_DOCS / f"{stem}.docx"
                    render_docx(doc, path)
                    texts = page_texts(docx_to_pdf(path, tmp))
                else:
                    path = OUT_DOCS / f"{stem}.pdf"
                    text_pdf = tmp / f"{stem}-text.pdf"
                    render_pdf(doc, text_pdf)
                    texts = page_texts(text_pdf)
                    scan_pdf(text_pdf, path, tmp, seed)
                    if any(t for t in page_texts(path)):
                        problems.append(f"{path.name}: skannad fil har extraherbar text")
                texts_by_doc[doc.suffix] = (path.name, texts)
                problems += check_safe(" ".join(texts), path.name)
                files.append({"fil": path.name, "typ": doc.kind,
                              "format": "docx" if doc.fmt == "docx" else "pdf",
                              "skannad": doc.fmt == "skannad-pdf", "sidor": len(texts),
                              "sidnummer_ungefarliga": doc.fmt == "docx"})
            facts = {}
            for group, rows in c.facts.items():
                facts[group] = []
                for row in rows:
                    row = dict(row)
                    name, texts = texts_by_doc[row.pop("_doc")]
                    pages = locate(row["kallutdrag"], texts)
                    if pages is None:
                        problems.append(f"{c.cid}: källutdrag saknas i {name}: {row['kallutdrag'][:60]}")
                    row["fil"], row["sidor"] = name, pages
                    facts[group].append(row)
            key = {"avtals_id": c.cid, "syntetiskt": True, "titel": c.title, "kategori": c.category,
                   "kategori_sparrad": c.category == CAT_PERS, "forvantad_kanslighetsniva": c.level,
                   "svarigheter": c.difficulties, "filer": files, **facts, "saknas": c.missing,
                   "galler_efter_tillagg": c.effective, "namn_som_ska_maskeras": c.mask,
                   "kommentar": c.note}
            (OUT_KEYS / f"{c.cid}.json").write_text(
                json.dumps(key, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
            summary.append((c.cid, c.category, ", ".join(f"{f['fil'].split('.')[-1]}"
                            + ("*" if f["skannad"] else "") + f":{f['sidor']}s" for f in files),
                            sum(len(v) for v in facts.values())))
    for row in summary:
        print("%-12s %-20s %-22s %2d fakta" % row)
    print(f"{len(summary)} avtal, {len(list(OUT_DOCS.iterdir()))} filer")
    if problems:
        print("\nPROBLEM:")
        print("\n".join(problems))
        sys.exit(1)
    print("Alla källutdrag återfanns. Inga förbjudna mönster.")


if __name__ == "__main__":
    main()
