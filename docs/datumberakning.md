# Datumberäkning (arbetspaket 1.6)

Status: utkast 1, 2026-12-13. Koden är skriven och testad som fristående bibliotek. Den är **inte** inkopplad i Dataverse än, eftersom tabellerna (1.1) och utvecklingsmiljön saknas.

Kod: `services/calculation/AP.Contracts.Calculation/`. Tester: `services/calculation/AP.Contracts.Calculation.Tests/`. Handräknade fall: `testdata/datum/`.

Markeringarna **[Bedömning]** och **[Osäkert]** används som i ADR-001.

## Vad biblioteket gör

Det räknar fram datum ur godkända värden. Det läser ingenting själv, har ingen klocka och känner inte till Dataverse. "Dagens datum" är alltid ett inargument. Biblioteket har inga beroenden och är byggt så att det kan laddas av en serverregel i Dataverse.

| Funktion | In | Ut |
|---|---|---|
| `LatestNoticeDay` | Avtalsperiodens sista dag, uppsägningstid | Sista dag att säga upp, eller att påkalla en option |
| `LatestDayBefore` | Dag då något börjar gälla, aviseringstid | Sista dag att avisera |
| `RenewalStart`, `RenewalEnd` | Första periodens sista dag, förlängningens längd, förlängningens nummer | Förlängningsperiodens första och sista dag |
| `NextNoticeOpportunity` | Förlängningsvillkor och ett per-datum | Den period nästa beslut gäller, med sista uppsägningsdag |
| `EarliestDate` | Startdag, väntetid | Första dag då något får göras |
| `ReminderDays` | Bevakningsdag | Dagar för påminnelse 90, 60 och 30 dagar före |
| `SwedishCalendar` | Datum | Om dagen är arbetsdag, och närmast föregående arbetsdag |

Varje frist kommer ut som två datum: **dagen enligt avtalet** och **bevakningsdagen**. Bevakningsdagen är avtalets dag flyttad bakåt till en arbetsdag. Båda sparas, så att det går att se vad avtalet säger och vad A&P agerar på.

Går en beräkning inte att göra kommer ett fel med kod och förklaring, aldrig ett gissat datum.

## Antaganden om "senast" och "tidigast"

Avtalets egen ordalydelse gäller alltid före dessa antaganden. Står det något annat i avtalet ska datumet registreras för hand.

| Typ av datum | Tolkas som | Så räknas det | Flyttas till arbetsdag |
|---|---|---|---|
| Uppsägning senast | Senast | Avtalet löper ut när sista dagen är slut. Uppsägningstiden räknas bakåt från dagen efter. Sista dag är dagen före den dag man då hamnar på. Slut 31 dec och tre månader ger 30 sep. | Ja, bakåt |
| Option, påkallas senast | Senast | Som uppsägning | Ja, bakåt |
| Avisering senast, till exempel av prisjustering | Senast | Räknas bakåt från den dag ändringen börjar gälla. Sista dag är dagen före. Gäller från 1 jan och tre månader ger 30 sep. | Ja, bakåt |
| Förlängning, periodens första och sista dag | Faktiskt datum, ingen frist | Ny period börjar dagen efter föregående periods sista dag. | Nej |
| Avtalsslut | Faktiskt datum | Registreras, räknas inte fram, utom för förlängningsperioder | Nej |
| Prisjustering tidigast, och andra tidigast-datum | Tidigast | Väntetiden läggs till startdagen | Nej |
| Påminnelse | Senast | 90, 60 och 30 kalenderdagar före bevakningsdagen | Ja, bakåt |

Grundregeln vid tvekan: en frist hamnar hellre för tidigt än för sent, ett tidigast-datum hellre för sent än för tidigt.

**Antaganden som A&P behöver bekräfta. [Bedömning]**

1. **Uppsägningen ska ha kommit fram senast den framräknade dagen.** Biblioteket räknar fram sista dag. Det tar inte hänsyn till postgång eller till när ett meddelande anses ha nått motparten.
2. **"Tre månader före avtalstidens utgång" räknas från utgången av sista dagen.** Slut 31 dec ger 30 sep. En strängare läsning ger samma dag eller en dag tidigare.
3. **Dagar räknas som kalenderdagar**, inte arbetsdagar. "30 dagar" före 31 dec ger 1 dec.
4. **Påminnelsedagar flyttas också till arbetsdag.** Det har A&P inte uttryckligen bestämt.
5. **Ett tidigast-datum flyttas aldrig**, inte ens från en helgdag.
6. **En passerad uppsägningsdag betyder att avtalet räknas som förlängt.** Biblioteket vet inte om en uppsägning faktiskt har skickats. Det ska den som anropar hålla reda på.

## Månadsskiften

När en månad dras ifrån och dagen inte finns används månadens sista dag. Den 31 maj minus tre månader blir 28 februari, eller 29 ett skottår. För en frist ger det samma dag eller en tidigare dag än en exakt räkning, alltså den säkra sidan.

För ett tidigast-datum är det tvärtom. Där används första dagen i månaden efter: 29 februari 2024 plus tolv månader ger 1 mars 2025.

Förlängningsperioder räknas alltid från första periodens slut, inte från föregående period. Annars skulle en avrundning i februari följa med till alla senare perioder.

## Kalenderregler

Enligt A&P:s beslut 2026-12-13 (`docs/systemdesign.md`). En dag är inte arbetsdag om den är:

1. lördag eller söndag,
2. helgdag,
3. fredag, när torsdagen är helgdag,
4. måndag, när tisdagen är helgdag,
5. fredag, när lördagen är helgdag.

En frist som inte infaller på en arbetsdag flyttas till närmast föregående arbetsdag. Den flyttas aldrig framåt.

**Helgdagar.** Lagen (1989:253) om allmänna helgdagar: nyårsdagen, trettondedag jul, långfredagen, påskdagen, annandag påsk, första maj, Kristi himmelsfärdsdag, pingstdagen, nationaldagen, midsommardagen, alla helgons dag, juldagen och annandag jul. Påskdagen räknas fram med den gregorianska påskformeln (Meeus, *Astronomical Algorithms*, kap. 8). Ingen extern tjänst används.

**Midsommarafton, julafton och nyårsafton räknas som helgdagar.** Det är förslaget från `docs/systemdesign.md` och **inte bekräftat av A&P**. Det påverkar resultatet. Julafton en tisdag gör måndagen till klämdag, och då kan en frist flyttas från 24 december till 20 december (testfall U07). Inställningen kan slås av med ett argument, och ett test visar skillnaden.

Längsta flytt som kan uppstå är tolv dagar, runt jul och nyår.

**Stödda år:** 2005–2199. Före 2005 var helgdagarna andra.

## Tester

Körda 2026-12-13.

| Kontroll | Utfall |
|---|---|
| `dotnet test` i `services/calculation` | 82 av 82 godkända |
| varav handräknade fall ur `testdata/datum/datumfall.json` | 70 |
| `python3 tools/verify_date_cases.py`, oberoende kontroll | 67 fall kontrollerade, 0 avvikelser. De tre felfallen kontrolleras inte där |

De handräknade fallen fördelar sig så: 24 uppsägning, 1 option, 5 avisering, 10 förlängning och optionsperiod, 12 arbetsdagar, 8 nästa uppsägningstillfälle, 3 påminnelser, 4 tidigast-datum, 3 felfall. Varje fall har en förklaring av uträkningen i fältet `hur`. Gränsfall som finns med: årsskifte åt båda håll, skottdag som frist och som avtalsslut, månader med 28, 29, 30 och 31 dagar, jul och nyår, påsk, Kristi himmelsfärdsdag, nationaldagen på tisdag och på lördag, alla helgons dag, midsommar.

Utöver fallen finns egenskapstester som går igenom varje möjligt avtalsslut under 20 år: bevakningsdagen är alltid en arbetsdag, aldrig senare än avtalets dag, och uppsägningstiden får alltid plats.

**Två handräknade fall var fel i första versionen** (P04 och P05). Jag hade räknat andra förlängningen ett år för långt. Koden räknade rätt, och fallen rättades efter att uträkningen gjorts om för hand. Det är skälet till den oberoende kontrollen i Python: förväntade värden, C#-koden och Python-kontrollen är tre skilda uträkningar.

De förväntade värdena kommer inte från biblioteket. Veckodagar och påskdagar slogs upp med Pythons kalenderfunktioner när fallen skrevs.

## Kvar att göra

1. A&P bekräftar helgdagslistan och antagandena 1–6 ovan.
2. Serverregeln i Dataverse som anropar biblioteket och skriver Avtalsdatum. Kräver 1.1 och utvecklingsmiljön.
3. Kontrollera gränser för serverregler: körtid och hur biblioteket paketeras. **[Osäkert]**
4. Fler villkorstyper när riktiga avtal visar vad som behövs, till exempel uppsägning till ett månadsskifte, eller uppsägningstid som räknas från att uppsägningen tagits emot.
5. Återkommande datum (årlig prisjustering) hör till Etapp 2.

Biblioteket ligger i `services/calculation/` och inte i `services/indexing/` som CLAUDE.md föreslår, eftersom datum och senare prisberäkning ska dela bibliotek (`docs/systemdesign.md`).
