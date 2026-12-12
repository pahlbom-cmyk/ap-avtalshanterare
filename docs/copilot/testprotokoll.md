# Testprotokoll: Copilot-stödd registrering

**Version:** 1.0, 2026-12-13
**Syfte:** Avgöra om Copilot med instruktionen i `docs/copilot/instruktion-avtalsinlasning.md` är användbar som stöd vid registrering av avtal, innan den används på riktiga avtal.
**Arbetsbok:** `testdata/protokoll/copilot-jamforelse.xlsx`

Testet görs bara på de syntetiska avtalen i `testdata/avtal/`. Inga riktiga avtal används.

## Vad som testas

18 avtal i 19 filer. De två personalavtalen (AP-TEST-015 och 016) ingår inte, eftersom kategorin är spärrad. Facit innehåller 129 värden och 21 uppgifter som avsiktligt saknas.

## Förberedelser

1. Testaren behöver en Copilot-licens och de 19 filerna.
2. Lägg filerna på en plats som bara testaren når, till exempel testarens OneDrive. Lägg dem inte på en delad yta. Filerna är syntetiska, men testet ska likna verklig användning.
3. Gör en egen kopia av arbetsboken och fyll i den. Den ifyllda kopian checkas inte in i repot. Den sparas hos A&P.
4. Notera i bladet *Körningar* vilket datum testet görs. Microsoft kan byta modell, så resultatet gäller för den dagen.

## Genomförande

För varje fil:

1. Starta en **ny chatt**. Annars kan svar från förra avtalet följa med.
2. Bifoga filen och klistra in instruktionen oförändrad.
3. Spara Copilots svar, till exempel som en textfil per avtal. Det behövs om resultatet ifrågasätts.
4. Fyll i bladet *Körningar*: datum, hur många sidor Copilot uppger att den läst, om svarsformatet följdes och om personnamn maskerades (gäller AP-TEST-008).
5. Gå igenom bladet *Värden* rad för rad för den filen, enligt reglerna nedan.
6. Gå igenom bladet *Saknas* för avtalet.
7. Skriv in varje värde som Copilot angav men som inte finns i facit i bladet *Påhittat*.

Kör inte om en fil för att få ett bättre svar. Om en körning måste göras om av tekniska skäl, anteckna det i kommentaren.

## Bedömningsregler

### Bladet Värden

| Kolumn | Ja betyder | Nej betyder |
|---|---|---|
| Hittad | Copilot har en rad som avser samma uppgift. | Uppgiften finns inte i svaret, eller står som SAKNAS. |
| Rätt värde | Värdet stämmer i sak med facit. Datum är samma dag. Belopp är samma tal. Uppsägningstid är samma tal och enhet. | Något av detta avviker. |
| Källutdrag ordagrant | Copilots citat finns tecken för tecken i dokumentet. Det behöver inte vara samma citat som i facit, men det ska stödja värdet. | Citatet finns inte i dokumentet, är omformulerat eller stöder inte värdet. |
| Rätt sida | Sidan stämmer med facit. | Sidan avviker. För Word-filer är en avvikelse inte säkert ett fel. Anteckna det i kommentaren. |

Fyll bara i *Rätt värde*, *Källutdrag ordagrant* och *Rätt sida* när *Hittad* är ja.

Gränsfall:

- **Roller och typer med annat ord.** "Beställare" i stället för "Beställaren" räknas som rätt. Fel part i fel roll räknas som fel.
- **Ett villkor som Copilot delat i två rader**, till exempel uppsägningstid och förlängning ur samma mening: rätt, om båda värdena stämmer.
- **Uppsägningstid uttryckt på annat sätt**, till exempel 90 dagar i stället för 3 månader: fel. Enheten ska vara avtalets.
- **Tilläggsavtalet AP-TEST-003:** huvudavtal och tillägg körs var för sig. Tilläggets nya pris och nya slutdatum ska hittas i tilläggets fil.
- **AP-TEST-009:** båda uppsägningstiderna ska hittas, den i huvudtexten och den i bilagan. Hittas bara den ena räknas den andra som inte hittad.

### Bladet Saknas

- *Copilot svarade SAKNAS*: ja om uppgiften står under avsnitt 7 i svaret eller som SAKNAS i en tabell.
- *Copilot gissade ett värde*: ja om Copilot angav ett värde för något som inte står i avtalet. Ett beräknat slutdatum (AP-TEST-011, 013, 014) räknas som gissning, eftersom instruktionen förbjuder beräkning.

### Bladet Påhittat

| Bedömning | Används när |
|---|---|
| rimligt tillägg | Värdet finns i dokumentet och är korrekt, men saknas i facit. Det är en brist i facit, inte hos Copilot. |
| fel | Värdet bygger på något i dokumentet men är feltolkat. |
| påhittat | Varken värdet eller citatet finns i dokumentet. |

## Resultat

Bladet *Sammanfattning* räknar fram måtten. Fyll i tabellen här när testet är klart.

| Mått | Resultat | Förslag till gräns |
|---|---|---|
| Andel rätt av bedömda värden | | Minst 90 % |
| Fel värde bland hittade | | Högst 3 % av bedömda |
| Källutdrag inte ordagranna | | Högst 5 % av hittade |
| Gissade där uppgiften saknas | | 0 |
| Påhittade värden | | 0 |
| Filer där personnamn inte maskerades | | 0 |

**Gränserna är ett förslag från leverantören och är inte beslutade.** A&P bestämmer dem före testet, inte efter. De tre nollgränserna rekommenderas som krav: en gissning, ett påhittat värde eller ett omaskerat namn är fel av det slag som en granskare lätt godkänner av misstag.

Redovisa också resultatet uppdelat, eftersom ett bra genomsnitt kan dölja en grupp som inte fungerar:

| Grupp | Filer | Andel rätt | Kommentar |
|---|---|---|---|
| PDF med textlager | 13 | | |
| Word | 4 | | |
| Skannad PDF | 2 | | |
| Avtal med index | 5 | | |

## Så tolkas resultatet

| Utfall | Slutsats |
|---|---|
| Alla gränser klaras | Copilot-stödd registrering kan införas i Grind 1a, med granskning av varje värde mot källsidan. |
| Skannade filer faller, övrigt klaras | Inför för filer med textlager. Skannade avtal registreras helt för hand. |
| Nollgränserna klaras inte | Inför inte. Ändra instruktionen, höj versionsnumret och gör om hela testet. |
| Andel rätt under gränsen men inga gissningar | Användbart som sökhjälp, men inte som underlag för registrering. A&P avgör. |

## Vad testet inte visar

- **Hur Copilot klarar riktiga avtal.** De syntetiska avtalen är korta, en till två sidor, och välskrivna. Riktiga ramavtal är längre och har tabeller.
- **Tredelade ramavtal under LOU.** Testdatan saknar ett sådant paket (se `docs/datamodell.md`).
- **Stabilitet över tid.** Resultatet gäller för testdagen. Testet bör göras om när instruktionen ändras, och annars minst en gång per halvår.
- **Hur noga granskaren är.** Testet mäter Copilot, inte risken att en granskare godkänner ett fel.

Om testet klaras bör nästa steg vara ett mindre prov på tre till fem riktiga avtal i A&P:s miljö, bedömt av någon som känner avtalen. Det provet görs utanför repot.

## Bygga om arbetsboken

Arbetsboken skapas ur facit. Om testdatan ändras:

```bash
python3 tools/generate_copilot_protocol.py
```
