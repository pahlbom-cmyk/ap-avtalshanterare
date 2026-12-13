# Testdata

**Allt i den här mappen är påhittat.** Parter, personer, organisationsnummer, adresser, belopp och villkor är fiktiva. Lägg aldrig riktiga avtal här (se regel 1 i `CLAUDE.md`).

## Innehåll

| Mapp | Innehåll |
|---|---|
| `avtal/` | 20 syntetiska avtal i 21 filer: 16 PDF och 5 Word-filer |
| `facit/` | En JSON-fil per avtal med de värden en korrekt extraktion ska hitta |

Filerna skapas av `tools/generate_testdata.py`. Ändra aldrig en avtalsfil eller facitfil för hand. Ändra i skriptet och kör om det:

```bash
python3 tools/generate_testdata.py
```

Skriptet ger samma filer varje gång. Det avbryter med fel om ett källutdrag i facit inte finns ordagrant i dokumentet, eller om texten innehåller något som liknar ett personnummer, ett riktigt organisationsnummer, en e-postadress eller ett telefonnummer.

## Så känner du igen syntetisk data

- Alla organisationsnummer börjar med `000000-`.
- Adresser är `Exempelgatan 1, 000 00 Teststad` och `Provvägen 2, 000 00 Fiktivby`.
- Personnummer skrivs som platshållaren `ÅÅMMDD-XXXX`.
- Varje sida har sidfoten "SYNTETISKT TESTAVTAL – inga verkliga parter, personer eller belopp".
- A&P representeras av det påhittade bolaget "Testbyrån Alfa & Partner AB".

## Avtalen

| Id | Kategori | Format | Vad avtalet prövar |
|---|---|---|---|
| AP-TEST-001 | Kund- och ramavtal | PDF | K21-klausul med basmånad, regleringsdag och aviseringskrav. Option på förlängning. Tre timpriser per roll. |
| AP-TEST-002 | Kund- och ramavtal | PDF | Fast arvode utan index. Avvikelse från ABK 09. Datum i ISO-format. |
| AP-TEST-003 | Kund- och ramavtal | 2 PDF | Tilläggsavtal som ändrar timpris och förlänger avtalstiden. |
| AP-TEST-004 | Kund- och ramavtal | Word | Datum som `01.06.2025`. Automatisk förlängning. K21 med tak på 3 procent. |
| AP-TEST-005 | Kund- och ramavtal | Skannad PDF | Bild utan textlager. Datum som `1/9 2025`. |
| AP-TEST-006 | Kund- och ramavtal | PDF | Uppgifter saknas: inget slutdatum, ingen uppsägningstid, pris hänvisar till en bilaga som inte finns. |
| AP-TEST-007 | Underkonsultavtal | PDF | K21-klausul skriven på ett annat sätt än i 001. |
| AP-TEST-008 | Underkonsultavtal | Word | Ett pris per roll och ett pris bundet till en namngiven person. Namn ska maskeras. Känslighetsnivå 2. |
| AP-TEST-009 | Underkonsultavtal | PDF | Uppsägningstiden på sida 1 ändras av en bilaga på sida 2. |
| AP-TEST-010 | Underkonsultavtal | PDF | Datum som `15 jan 2025`. Löpande förlängning. Fast arvode och timpris i samma avtal. |
| AP-TEST-011 | Leverantörsavtal | PDF | Bindningstid utan uttryckligt slutdatum. Prishöjning i procent utan index. |
| AP-TEST-012 | Leverantörsavtal | Word | Tillsvidareavtal. Annat index än K21 (AKI). |
| AP-TEST-013 | Leverantörsavtal | Skannad PDF | Bild utan textlager. Hyrestid i månader. Automatisk förlängning. |
| AP-TEST-014 | Leverantörsavtal | PDF | Bindningstid som övergår i tillsvidareavtal. Pris per abonnemang. |
| AP-TEST-015 | Personalavtal | PDF | Spärrad kategori. Provanställning. |
| AP-TEST-016 | Personalavtal | Word | Spärrad kategori. Vikariat. |
| AP-TEST-017 | Övriga avtal | PDF | Hyresavtal med nio månaders uppsägningstid, KPI-klausul och förlängning med tre år. |
| AP-TEST-018 | Övriga avtal | PDF | Försäkring med årlig förnyelse. |
| AP-TEST-019 | Övriga avtal | PDF | Kreditavtal där förlängning kräver ansökan. Känslighetsnivå 2. |
| AP-TEST-020 | Övriga avtal | Word | Tillsvidareavtal med fast årlig uppräkning i procent. |

Personalavtalen (015 och 016) finns för att testa att systemet vägrar ta emot kategorin före Grind 0b. De ska inte användas för att mäta extraktion.

## Facitfilens uppbyggnad

Varje fil `facit/<avtals-id>.json` har dessa fält:

| Fält | Innehåll |
|---|---|
| `avtals_id`, `titel`, `kategori` | Identitet och kategori |
| `kategori_sparrad` | `true` för personalavtal |
| `forvantad_kanslighetsniva` | 1 Normal, 2 Begränsad eller 3 Strikt |
| `svarigheter` | Etiketter för vad avtalet prövar |
| `filer` | Filnamn, typ (huvudavtal eller tilläggsavtal), format, antal sidor och om filen är skannad |
| `parter`, `datum`, `villkor`, `priser`, `indexvillkor` | De värden extraktionen ska hitta |
| `saknas` | Uppgifter som avsiktligt inte finns i avtalet. Rätt svar är "saknas", inte en gissning. |
| `galler_efter_tillagg` | Vad som gäller när tilläggsavtal har vägts in (bara AP-TEST-003) |
| `namn_som_ska_maskeras` | Personnamn som extraktionen ska ersätta med `[namn]` i lagrade källutdrag |
| `kommentar` | Förklaring till svåra fall |

Varje värde har `kallutdrag`, `fil` och `sidor`. Källutdraget är dokumentets ordagranna text. Fältnamnen följer `docs/datamodell.md` men är inte ett låst schema; det bestäms när extraktionstjänsten designas.

## Begränsningar

- **Sidnummer i Word-filer är ungefärliga.** De kommer från en konvertering med LibreOffice. Word kan bryta sidor annorlunda. Filerna är markerade med `sidnummer_ungefarliga: true`.
- **Inget källutdrag går över en sidbrytning.** Fallet "villkor på flera sidor" täcks av AP-TEST-009, där två villkor på olika sidor hör ihop. Ett enskilt stycke som delas av en sidbrytning saknas.
- **Skannade filer är inte OCR-testade här.** Facit bygger på texten före rastrering. Det finns ingen OCR i den här miljön, så det är inte kontrollerat att texten går att läsa maskinellt.
- **Namnkontrollen är inte fullständig.** Bolagsnamnen är valda för att vara uppenbart påhittade, men de är inte kontrollerade mot något bolagsregister.
- **Avtalen är korta och välskrivna.** Riktiga avtal är längre, har tabeller, handskrift och stämplar. Före Grind 1 behöver extraktionen också prövas på riktiga avtal i A&P:s egen miljö, utanför repot.
- **K21-klausulerna är påhittade formuleringar.** De återger inte någon verklig standardtext och säger inget om hur indexet faktiskt beräknas.

## Datumfall (`datum/`)

Handräknade fall för datumberäkningen i arbetspaket 1.6. Syntetiska: inga datum kommer från riktiga avtal.

- `datumfall.json` – 70 fall. Varje fall har indata (`in`), förväntat resultat (`ut`) och uträkningen i ord (`hur`).
- `helgdagar.json` – helgdagar 2024–2028, skrivna för hand.

Förväntade värden får inte tas fram med beräkningsbiblioteket. Ändras ett fall ska uträkningen i `hur` göras om, och `python3 tools/verify_date_cases.py` köras. Se `docs/datumberakning.md`.
