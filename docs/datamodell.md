# Datamodell – A&P avtalsregister

**Status:** Utkast 1, 2026-12-11. Godkänns vid Grind 0.
**Bygger på:** ADR-001 (Dataverse som källa till sanning) och ADR-002 (behörighet och fillagring).
**Arbetspaket:** 0.3 i `docs/etapp-plan.md`.

Modellen beskriver tabeller, fält och regler. Den innehåller ingen kod. Tabellnamn anges på svenska för läsbarhet. Tekniska namn (engelska, med utgivarprefix) sätts när lösningen skapas.

## Designprinciper

1. **Föreslaget är inte godkänt.** Varje uppgift som kan komma från AI lagras som en egen rad med status. Beräkningar, påminnelser och dashboard läser bara rader med status *godkänd*.
2. **Spårbarhet till källan.** Varje extraherat värde pekar på dokument, sida och textutdrag.
3. **Avtalet äger sin åtkomst.** Känslighetsnivån avgör vilket team som äger avtalet. Alla underliggande rader följer avtalets ägare.
4. **Historik bevaras.** Godkända värden skrivs inte över. Ett nytt värde ersätter det gamla, som ligger kvar med status *ersatt*.
5. **Så få personuppgifter som möjligt.** Modellen lagrar organisationer, inte personer. Enda personkopplingen är interna användare (ansvarig, granskare).

## Översikt

```mermaid
erDiagram
    AVTALSKATEGORI ||--o{ AVTAL : klassar
    KANSLIGHETSNIVA ||--o{ AVTAL : skyddar
    AVTAL ||--o{ AVTALSVERSION : har
    AVTAL ||--o{ AVTALSPART : har
    PART ||--o{ AVTALSPART : deltar
    AVTALSVERSION ||--o{ DOKUMENT : består_av
    DOKUMENT ||--o{ EXTRAKTIONSKORNING : tolkas_i
    AVTAL ||--o{ VILLKOR : har
    AVTAL ||--o{ AVTALSDATUM : har
    AVTAL ||--o{ PRIS : har
    AVTAL ||--o{ INDEXVILLKOR : har
    INDEXSERIE ||--o{ INDEXVARDE : innehåller
    INDEXSERIE ||--o{ INDEXVILLKOR : används_i
    INDEXVILLKOR ||--o{ PRISJUSTERING : ger
    PRISJUSTERING ||--o| PRIS : skapar
    AVTAL ||--o{ ATGARD : kräver
    AVTALSDATUM ||--o{ ATGARD : utlöser
    ATGARD ||--o{ PAMINNELSE : skickar
    AVTAL ||--o{ GRANSKNINGSHANDELSE : loggas_i
```

| Tabell | Syfte | Ägarskap | Etapp |
|---|---|---|---|
| Avtal | Ett avtalsförhållande | Team | 1 |
| Avtalskategori | De fem kategorierna | Organisation | 1 |
| Känslighetsnivå | Nivåer med team och bibliotek (Behörighetsgrupp) | Organisation | 1 |
| Part | Motparter (organisationer) | Organisation | 1 |
| Avtalspart | Kopplar part till avtal med roll | Team, följer avtal | 1 |
| Avtalsversion | Huvudavtal, tillägg, förlängningar | Team, följer avtal | 1 |
| Dokument | Fil i SharePoint | Team, följer avtal | 1 |
| Extraktionskörning | En AI-tolkning av ett dokument | Team, följer avtal | 1 |
| Villkor | Löptid, uppsägningstid, förlängning med mera | Team, följer avtal | 1 |
| Avtalsdatum | Datum att bevaka | Team, följer avtal | 1 |
| Pris | Timpriser, arvoden, avgifter | Team, följer avtal | 1 (registrering), 2 (justering) |
| Indexserie | K21 och andra index | Organisation | 2 |
| Indexvärde | Indextal per period | Organisation | 2 |
| Indexvillkor | Avtalets regler för indexreglering | Team, följer avtal | 2 |
| Prisjustering | En beräknad eller genomförd justering | Team, följer avtal | 2 |
| Åtgärd | Något som ska göras, med ansvarig | Team, följer avtal | 1 |
| Påminnelse | Skickade påminnelser | Team, följer avtal | 1 |
| Granskningshändelse | Affärshändelser, endast tillägg | Organisation | 1 |

"Team, följer avtal" betyder att tabellen har en överordnad relation direkt till Avtal med kaskad på tilldelning. Dataverse tillåter bara en sådan relation per tabell, så alla undertabeller pekar direkt på Avtal även när de också hör till en version eller ett dokument (ADR-002).

## Gemensamt fältblock: Proveniens

Följande fält finns på varje tabell som kan innehålla AI-extraherade uppgifter: **Avtalspart, Villkor, Avtalsdatum, Pris och Indexvillkor**.

| Fält | Typ | Beskrivning |
|---|---|---|
| Ursprung | Val: AI, manuell, beräknad | Hur värdet kom till |
| Status | Val: föreslagen, godkänd, avvisad, ersatt | Kolumnskyddad. Bara Godkännare får ändra. |
| Källdokument | Uppslag till Dokument | Tomt för rent manuella värden utan dokument |
| Källsida | Heltal | Sidnummer i källdokumentet |
| Källutdrag | Text, högst 1 000 tecken | Ordagrant utdrag som värdet bygger på |
| Extraktionskörning | Uppslag till Extraktionskörning | Vilken körning som föreslog värdet |
| Extraktionstid | Datum och tid | När värdet föreslogs |
| Föreslaget ursprungsvärde | Text | AI:ns förslag, oförändrat. Bevaras om en människa rättar värdet före godkännande. |
| Granskad av | Uppslag till användare | Kolumnskyddad |
| Granskad tid | Datum och tid | Kolumnskyddad |
| Granskningskommentar | Text | Krävs vid avvisning |
| Ersätter | Uppslag till samma tabell | Den rad som detta värde ersätter |

**Regler**

- Nya rader från extraktionstjänsten får alltid status *föreslagen*.
- Status *godkänd* kräver att Granskad av och Granskad tid sätts samtidigt, till den inloggade användaren och aktuell tid. Regeln ska kontrolleras på serversidan.
- För ursprung *AI* krävs källdokument och källutdrag. Saknas källutdrag får raden inte godkännas utan granskningskommentar.
- En godkänd rad ändras inte. Rättelse görs genom en ny rad som pekar på den gamla via Ersätter. Den gamla får status *ersatt*.
- Varje statusändring skriver en granskningshändelse.

## Tabeller

### Avtal

| Fält | Typ | Kommentar |
|---|---|---|
| Avtalsnummer | Löpnummer, primärnamn | Neutralt. Primärnamn syns via uppslag även för den som saknar åtkomst (ADR-002), så titel får inte ligga här. |
| Titel | Text | |
| Kategori | Uppslag till Avtalskategori | Obligatorisk |
| Känslighetsnivå | Uppslag till Känslighetsnivå | Obligatorisk. Ändras bara av Avtalsadministratör. |
| Ägare | Team | Sätts av systemet utifrån känslighetsnivån, aldrig av användaren |
| Ansvarig | Uppslag till användare | Obligatorisk. Måste tillhöra avtalets nivågrupp. |
| Livscykelstatus | Val: utkast, aktivt, uppsagt, avslutat | |
| Gällande version | Uppslag till Avtalsversion | |
| Granskningsläge | Val: väntar på inläsning, väntar på godkännande, komplett | Härleds av systemet |
| Extern referens | Text | Motpartens avtalsnummer, diarienummer |
| Offentlig handling | Ja/nej | Underlag för känslighetsnivå |
| Anteckning | Text | Inga personuppgifter |

Datum och belopp ligger inte på Avtal utan i undertabellerna. Dashboarden läser godkända rader därifrån.

### Avtalskategori

Fem rader: Kund- och ramavtal, Underkonsultavtal, Leverantörsavtal, Personalavtal, Övriga avtal.

| Fält | Typ | Kommentar |
|---|---|---|
| Namn | Text | |
| Förvald känslighetsnivå | Uppslag till Känslighetsnivå | |
| Förvalda påminnelser | Text, till exempel 90/60/30 | Dagar före händelse |
| Aktiv | Ja/nej | **Personalavtal är inaktiv tills Grind 0b är passerad.** Inaktiv kategori kan inte väljas. |

### Känslighetsnivå (Behörighetsgrupp)

En rad per nivå i ADR-002. Tabellen är kopplingen mellan avtal, Dataverse-team, Entra-grupp och SharePoint-bibliotek.

| Fält | Typ | Kommentar |
|---|---|---|
| Namn | Text | Normal, Begränsad, Strikt |
| Nivå | Heltal 1–3 | |
| Ägarteam | Uppslag till team | Entra-gruppteam |
| Entra-grupp | Text (objekt-id) | För avstämning |
| SharePoint-bibliotek | Text (adress och id) | Där nivåns filer ska ligga |
| Påminnelse får innehålla avtalsuppgifter | Ja/nej | Ja för nivå 1, nej för nivå 2 och 3 |
| Tillåten för extraktionstjänsten | Ja/nej | Nej för nivå 3 |
| Aktiv | Ja/nej | Nivå 3 inaktiv tills Grind 0b |

Bara Avtalsadministratör får ändra tabellen. Ändringar skriver granskningshändelser.

### Part

Motparter. Endast organisationer.

| Fält | Typ | Kommentar |
|---|---|---|
| Namn | Text | |
| Organisationsnummer | Text | Se öppen fråga 3 om enskilda firmor |
| Typ | Val: kund, underkonsult, leverantör, hyresvärd, försäkringsgivare, bank, övrig | |
| Funktionsadress | Text | Till exempel en gemensam e-postadress. Inte en namngiven persons adress. |
| Aktiv | Ja/nej | |

### Avtalspart

| Fält | Typ | Kommentar |
|---|---|---|
| Avtal | Uppslag, överordnad | |
| Part | Uppslag till Part | |
| Roll | Val: beställare, leverantör, underkonsult, hyresvärd, övrig | |
| Proveniens | Fältblock | Parter kan föreslås av AI |

### Avtalsversion

| Fält | Typ | Kommentar |
|---|---|---|
| Avtal | Uppslag, överordnad | |
| Versionsnummer | Heltal | Löpande per avtal |
| Typ | Val: huvudavtal, tilläggsavtal, förlängning, prisändring, uppsägning | |
| Signeringsdatum | Datum | |
| Gäller från / Gäller till | Datum | |
| Bygger på | Uppslag till Avtalsversion | Tillägg pekar på den version de ändrar |
| Status | Val: utkast, gällande, ersatt | Högst en gällande version per avtal |
| Sammanfattning av ändring | Text | |

### Dokument

Filen ligger i SharePoint. Tabellen håller kopplingen.

| Fält | Typ | Kommentar |
|---|---|---|
| Avtal | Uppslag, överordnad | |
| Avtalsversion | Uppslag | |
| Filnamn | Text | |
| Format | Val: PDF, Word, bild | |
| SharePoint-webbplats, bibliotek, fil-id | Text | Fil-id, inte sökväg, så att länken håller vid flytt |
| Kontrollsumma | Text (SHA-256) | Upptäcker ändrad fil och dubbletter |
| Sidantal | Heltal | |
| Skannad | Ja/nej | Påverkar OCR-risk |
| Uppladdad av / tid | Användare, datum och tid | |
| Extraktionsstatus | Val: ej påbörjad, pågår, klar, misslyckad | |
| Senast avstämd | Datum och tid | Sätts av nattlig avstämning |
| Avstämningsresultat | Val: rätt bibliotek, fel bibliotek, fil saknas | |

### Extraktionskörning

| Fält | Typ | Kommentar |
|---|---|---|
| Avtal | Uppslag, överordnad | |
| Dokument | Uppslag | |
| Start / slut | Datum och tid | |
| Tjänsteversion | Text | Version av extraktionstjänsten |
| Modell och promptversion | Text | För att kunna jämföra kvalitet över tid |
| Resultat | Val: lyckad, delvis, misslyckad | |
| Antal förslag | Heltal | |
| Felmeddelande | Text | Utan avtalsinnehåll |

### Villkor

Uppgifter som inte är ett datum eller ett pris men som styr beräkningar.

| Fält | Typ | Kommentar |
|---|---|---|
| Avtal | Uppslag, överordnad | |
| Avtalsversion | Uppslag | |
| Typ | Val: löptid, uppsägningstid, förlängningsvillkor, optionsvillkor, aviseringskrav, betalningsvillkor, avvikelse från standardavtal, övrigt | |
| Värde som tal | Decimaltal | Till exempel 3 |
| Enhet | Val: dagar, månader, år | |
| Automatisk förlängning | Ja/nej | För förlängningsvillkor |
| Värde som text | Text | Villkorets lydelse i sammanfattning |
| Proveniens | Fältblock | |

### Avtalsdatum

| Fält | Typ | Kommentar |
|---|---|---|
| Avtal | Uppslag, överordnad | |
| Avtalsversion | Uppslag | |
| Typ | Val: avtalsstart, avtalsslut, uppsägning senast, förlängning, option, avisering senast, prisjustering | |
| Datum | Datum | |
| Återkommande | Val: nej, årligen, annat | |
| Beräknat från | Uppslag till Villkor och Avtalsdatum | Fylls i för ursprung *beräknad* |
| Beräkningsversion | Text | Version av beräkningsmodulen |
| Giltigt | Ja/nej | Sätts till nej när underlaget ersätts |
| Proveniens | Fältblock | |

**Regler för beräknade datum**

- Ett datum med ursprung *beräknad* får bara räknas fram ur godkända underlag.
- Det beräknade datumet får status *godkänd* utan eget godkännande, eftersom underlaget redan är godkänt och beräkningen är testad kod. Se öppen fråga 6.
- När ett underlag ersätts markeras beroende datum som ogiltiga och räknas om.

### Pris

| Fält | Typ | Kommentar |
|---|---|---|
| Avtal | Uppslag, överordnad | |
| Avtalsversion | Uppslag | |
| Typ | Val: timpris, fast arvode, abonnemang, hyra, premie, annat | |
| Benämning | Text | Rollnamn eller tjänst, till exempel "Seniorkonsult". **Aldrig ett personnamn.** |
| Personbundet | Ja/nej | Priser är i första hand bundna till en roll, och rollen är i sin tur tilldelad en person. Registret lagrar rollen. Vem som har rollen lagras inte. Fältet sätts till ja i undantagsfall, när avtalet anger ett pris direkt för en namngiven person utan roll. Namnet finns då bara i källdokumentet. |
| Belopp | Decimaltal | Exklusive moms |
| Valuta | Val | SEK som förval |
| Enhet | Val: timme, månad, år, styck | |
| Gäller från / till | Datum | |
| Baspris | Ja/nej | Det pris indexregleringen utgår från |
| Tillkom genom | Uppslag till Prisjustering | Tomt för priser direkt ur avtal |
| Proveniens | Fältblock | |

### Indexserie

| Fält | Typ | Kommentar |
|---|---|---|
| Namn | Text | Till exempel K21 med undergrupp |
| Utgivare | Text | |
| Källa och åtkomstsätt | Text | API, fil eller manuell inmatning |
| Licensnotering | Text | Vad licensen tillåter. Se öppen fråga A i etappplanen. |
| Publiceringsfrekvens | Val: månad, kvartal, år | |

### Indexvärde

| Fält | Typ | Kommentar |
|---|---|---|
| Indexserie | Uppslag | |
| Period | Datum (månad) | |
| Värde | Decimaltal | |
| Status | Val: preliminärt, definitivt | |
| Publicerat | Datum | |
| Hämtat | Datum och tid | |
| Källa | Text | Varifrån värdet hämtades |
| Inläst av | Användare eller tjänst | |
| Ersätter | Uppslag till Indexvärde | Vid revidering |

Ett indexvärde ändras inte. Revidering läggs som ny rad.

### Indexvillkor

| Fält | Typ | Kommentar |
|---|---|---|
| Avtal | Uppslag, överordnad | |
| Avtalsversion | Uppslag | |
| Indexserie | Uppslag | |
| Basmånad | Datum (månad) | |
| Regleringstidpunkt | Månad och dag | När nytt pris börjar gälla |
| Jämförelsemånad | Regel | Vilken månads index som jämförs med basmånaden |
| Frekvens | Val: årligen, annat | |
| Andel som regleras | Procent | Om bara del av priset indexeras |
| Tak / golv | Procent | Om avtalet begränsar justeringen |
| Får priset sänkas | Ja/nej | |
| Aviseringskrav | Heltal, dagar | Dagar före regleringstidpunkt |
| Avrundning | Text | Enligt avtalet |
| Proveniens | Fältblock | |

### Prisjustering

| Fält | Typ | Kommentar |
|---|---|---|
| Avtal | Uppslag, överordnad | |
| Indexvillkor | Uppslag | |
| Avser period | Datum | Regleringstillfället |
| Basindex / nytt index | Uppslag till Indexvärde | Pekar på exakta rader, inte kopierade tal |
| Faktor | Decimaltal | |
| Tidigare pris / beräknat pris | Uppslag till Pris, decimaltal | |
| Beräkningsversion | Text | |
| Status | Val: beräknad, aviserad, genomförd, avstod, missad | |
| Aviserad datum | Datum | |
| Genomförd datum | Datum | |
| Brevutkast | Uppslag till Dokument | |
| Beslutad av | Användare | |
| Kommentar | Text | Krävs för *avstod* |

Status *missad* sätts av systemet när regleringstidpunkten passerat utan att justeringen är genomförd eller aktivt avstådd.

### Åtgärd

| Fält | Typ | Kommentar |
|---|---|---|
| Avtal | Uppslag, överordnad | |
| Typ | Val: säg upp eller förläng, utnyttja option, avisera prisjustering, genomför prisjustering, granska förslag, övrigt | |
| Rubrik | Text | Utan avtalsinnehåll för nivå 2 och 3 |
| Förfallodatum | Datum | |
| Ansvarig | Uppslag till användare | Måste tillhöra avtalets nivågrupp |
| Status | Val: öppen, pågår, klar, avstod | |
| Utlöst av | Uppslag till Avtalsdatum | |
| Klar datum / klar av | Datum, användare | |
| Kommentar | Text | |

### Påminnelse

| Fält | Typ | Kommentar |
|---|---|---|
| Avtal | Uppslag, överordnad | |
| Åtgärd | Uppslag | |
| Kanal | Val: Outlook, Teams | |
| Mottagare | Uppslag till användare | |
| Dagar före | Heltal | |
| Skickad | Datum och tid | |
| Resultat | Val: skickad, misslyckad, stoppad av behörighetskontroll | |

### Granskningshändelse

Affärshändelser som ska kunna visas för revision. Teknisk logg över läsningar och fältändringar ligger i plattformens egna loggar (ADR-002).

| Fält | Typ | Kommentar |
|---|---|---|
| Tidpunkt | Datum och tid | |
| Aktör | Användare eller tjänsteidentitet | |
| Händelsetyp | Val: värde föreslaget, värde godkänt, värde avvisat, värde ersatt, känslighetsnivå ändrad, ägare ändrad, dokument uppladdat, dokument flyttat, avstämningsavvikelse, påminnelse stoppad, prisjustering beslutad, export | |
| Avtal | Uppslag, inte överordnad | |
| Objekt | Tabell och id | Den rad händelsen gäller |
| Före / efter | Text | Värdet före och efter. Tomt för nivå 3. |
| Korrelations-id | Text | Binder ihop händelser från samma åtgärd |

Tabellen är organisationsägd. Alla roller får skapa rader. Bara Avtalsadministratör får läsa. Ingen roll får ändra eller radera.

## Regler som gäller hela modellen

1. **Endast godkänt används.** Dashboard, påminnelser, datumberäkning och prisberäkning filtrerar på status *godkänd* och, för datum, giltigt.
2. **Ägare följer känslighetsnivån.** Användare väljer nivå, aldrig ägare. Systemet sätter ägarteam, och kaskaden flyttar underposterna.
3. **Ansvarig måste ha åtkomst.** Det går inte att utse en ansvarig som inte tillhör avtalets nivågrupp.
4. **Spärrade val.** Kategorin Personalavtal och nivå 3 går inte att välja förrän de aktiverats efter Grind 0b.
5. **Inget raderas.** Avtal avslutas, värden ersätts, dokument arkiveras. Radering sker bara enligt beslutad gallring (öppen fråga 1).
6. **Fritext är en risk.** Titel, anteckning, kommentar och källutdrag kan innehålla namn. Se nästa avsnitt.

## Personuppgifter i modellen

| Var | Vad | Hantering |
|---|---|---|
| Ansvarig, granskad av, uppladdad av, mottagare | Interna användare | Uppslag till användartabellen. Inga kopierade namn eller adresser. |
| Part.Organisationsnummer | Kan vara personnummer för enskild firma | Öppen fråga 3 |
| Källutdrag | Kan råka innehålla namn, till exempel undertecknare | Extraktionen ska inte extrahera undertecknare eller kontaktpersoner. Utdrag begränsas till 1 000 tecken. Kontrolleras i testdata. |
| Pris.Benämning | Konsulter namnges i vissa underkonsultavtal (bekräftat av A&P) | Rollnamn i Benämning, och fältet Personbundet sätts till ja. Extraktionen ska ersätta personnamn med `[namn]` i källutdraget. Den som behöver namnet öppnar källdokumentet via sidhänvisningen. Ska ingå i DPIA och testas mot syntetiska avtal med påhittade namn. |
| Fritextfält | Risk för personuppgifter | Hjälptext i gränssnittet. Granskas vid Grind 1. |

Motpartens kontaktpersoner lagras inte. Det är en avsiktlig begränsning (öppen fråga 2).

## Öppna frågor

| # | Fråga | Varför den spelar roll |
|---|---|---|
| 1 | Hur länge ska avtal och extraherade uppgifter sparas efter avtalsslut? Gäller arkivregler för offentlig handling? | Gallring och radering saknas i modellen tills detta är beslutat. |
| 2 | Räcker det att lagra motparten som organisation, utan kontaktperson? | Kontaktpersoner är personuppgifter och har uteslutits. |
| 3 | Finns motparter som är enskilda firmor, där organisationsnumret är ett personnummer? | Då behöver fältet skyddas eller utelämnas för dessa. |
| 4 | Är priser i underkonsultavtal knutna till namngivna personer? | I så fall räcker inte rollnamn, och uppgiften blir en personuppgift. |
| 5 | Ska ett avtal kunna ha flera ansvariga, eller en ansvarig och en ersättare? | Påverkar påminnelser vid frånvaro. |
| 6 | Ska beräknade datum godkännas separat, eller räcker det att underlaget är godkänt? | Modellen antar att underlaget räcker. |
| 7 | Måste den som godkänner vara en annan person än den som registrerade eller rättade värdet? | Tvåhandsprincip. Modellen kräver det inte i dag. |
| 8 | Hur ska befintliga avtal läsas in: alla på en gång eller efter hand? | Påverkar granskningskön och kostnad för extraktion. |
| 9 | Ska ramavtal kunna ha underliggande avrop eller uppdrag som egna avtal? | Kräver i så fall en koppling mellan avtal. Finns inte i modellen. |
| 10 | Behövs fler valutor än SEK? | Påverkar ekonomisk översikt. |
| 11 | Vilka indexserier utöver K21 förekommer i avtalen? | Avgör om Indexvillkor räcker som det är utformat. |
| 12 | Förekommer indexklausuler med flera index viktade mot varandra? | Modellen stöder ett index per villkor. |
| 13 | Vilka uppgifter behöver ekonomisk översikt utöver pris: avtalsvärde, volym, budget? | Ingår inte i modellen ännu. |

Frågor om behörighet och loggning finns i ADR-002.

### Svar från A&P 2026-12-12

| # | Svar | Konsekvens |
|---|---|---|
| 1 | A&P lyder inte under offentlighetsprincipen. | Arkivregler för allmänna handlingar gäller inte. Lagringstid efter avtalsslut är fortfarande obesvarad och är A&P:s eget beslut. |
| 4 | Priser är i första hand bundna till en roll, och rollen är tilldelad en person (preciserat 2026-12-12). | Pris registreras per roll. Tilldelningen av roll till person lagras inte i registret. Fältet Personbundet finns kvar för undantagsfall. Personnamn maskeras i källutdrag. |
| 7 | Nej, godkännaren behöver inte vara en annan person. | Ingen tvåhandsregel. Modellen är oförändrad. Granskningshändelsen visar ändå vem som registrerade och vem som godkände. |
| 9 | Enskilda avrop hanteras i en annan process. | Avrop ligger utanför systemet. Ingen koppling mellan avtal behövs. |

Frågorna 2, 3, 5, 6, 8 och 10–13 är inte besvarade.

## Tillägg 2026-12-12: ramavtal under LOU som dokumentpaket

Uppgift från A&P 2026-12-12. Förslaget nedan är inte infört i tabellerna ovan. Det förs in när A&P har bekräftat det och exempelavtal har granskats.

**Så ser avtalen ut.** Ett ramavtal under LOU består ofta av tre delar:

| Del | Innehåll |
|---|---|
| Beställarens förfrågan (anbudsinbjudan) | Krav, bland annat kravnivå per roll, och avtalsvillkor |
| A&P:s anbud | Resurser, roller, priser, referenser, CV, övriga åtaganden, eventuella underkonsulter och medsökande |
| Det signerade kontraktet | Ofta kort. Hänvisar till övriga handlingar. |

**Vad A&P vill.**

- CV och andra personuppgifter ska inte lagras i tjänsten.
- Kravnivån för en roll ska gå att hitta.
- Villkoren för byte av personal ska gå att hitta.
- Personliga referenser och hur en roll uppfylls, till exempel vid byte av personal, hanteras manuellt vid sidan av.

**Konsekvenser för modellen (förslag).**

| Ändring | Motiv |
|---|---|
| Dokument får fältet *Dokumenttyp*: förfrågan, anbud, kontrakt, bilaga, övrigt. | Ett avtal är ett paket av handlingar, inte en fil. |
| Dokument får fältet *Rangordning* (heltal). | Handlingarna säger ofta emot varandra, och kontraktet anger vilken som gäller först. Granskaren behöver se det när två förslag krockar. Systemet avgör inte själv vad som gäller. |
| Villkor får två nya typer: *krav på roll* och *byte av personal*. | Det A&P vill kunna hitta. |
| Ny tabell *Avtalsroll*: rollnamn, kravnivå (text), källa. Pris och villkoret *krav på roll* pekar på rollen. | Kopplar ihop roll, krav och pris. Lagrar aldrig vem som har rollen. |
| CV-bilagor laddas inte upp. Om anbudet är en enda fil med CV i, ska extraktionen hoppa över de sidorna. | Dataminimering. |

**Öppna punkter.**

- Om hela anbudet läggs i SharePoint följer CV med i filen, även om inget extraheras ur dem. Antingen laddas anbudet upp utan CV-bilagor, eller så accepteras att filen innehåller dem. Det är ett beslut för A&P och ska in i DPIA (arbetspaket 0.6).
- Referenser i anbud innehåller ofta namn på kontaktpersoner hos tidigare kunder. Samma fråga gäller dem.
- Testdatan i `testdata/` saknar ett avtal som består av förfrågan, anbud och kontrakt med hänvisningar mellan handlingarna. Ett sådant testfall ska läggas till.
- Avtalsvillkoren står ofta i förfrågan, inte i kontraktet. Extraktionen måste alltså läsa alla tre delarna, och paketen kan bli långa.

### Svar från A&P 2026-12-12 om anbud och CV

A&P laddar upp anbudet med bilagor, så att det går att verifiera hur en roll uppfylls. Före uppladdning maskar A&P porträttfoton och namn på referenspersoner.

| Konsekvens | Kommentar |
|---|---|
| Avtalsarkivet kommer att innehålla CV. | Ett CV är en personuppgift även utan foto, eftersom det innehåller konsultens namn, utbildning och yrkeshistorik. Det ändrar inte A&P:s beslut, men behandlingen ska beskrivas i DPIA (arbetspaket 0.6) med ändamål, rättslig grund och lagringstid. |
| Maskningen görs manuellt av A&P före uppladdning. | Systemet kontrollerar inte att den är gjord. En rutin och en kryssruta "bilagor är maskade" på Dokument föreslås. |
| Extraktion ur bilagor. | Ändrat 2026-12-13, se nedan. |
| Känslighetsnivå. | Avtal vars filer innehåller CV bör övervägas för nivå Begränsad. Nivån sätts per avtal, inte per fil, så alla handlingar i avtalet får då samma nivå. **Fråga till A&P:** ska alla medarbetare kunna öppna anbud med kollegors CV? |

**Preciserat av A&P 2026-12-13**

- Även konsultens namn maskas i CV före uppladdning, utöver porträttfoto och namn på referenspersoner. Bilagorna blir då avidentifierade. De kan fortfarande gå att knyta till en person genom yrkeshistoriken, så behandlingen ska ändå beskrivas i DPIA.
- Dokument får kryssrutan *Bilagor är maskade*. Den sätts av den som laddar upp och loggas med användare och tid.
- Extraktionen får läsa bilagor som är markerade som maskade. Det är inte förbjudet att hämta uppgifter ur dem, till exempel hur en roll uppfylls.
- Extraktionen läser inte ett dokument som innehåller bilagor men saknar markeringen. Det ger i stället en åtgärd till den som laddade upp. **[Bedömning]** – föreslås som skydd mot att omaskade CV läses av misstag. Kräver ett fält som anger om dokumentet har bilagor med personuppgifter.
- Maskningen av personnamn som `[namn]` i källutdrag finns kvar som extra skydd.
- **Föreslaget tillägg 2026-12-27, väntar på A&P:s bekräftelse:** Dokument får textfältet *Hänvisning till original*, med ett neutralt nummer som pekar ut det omaskade originalet på A&P:s lokala server. Inga personnamn och ingen sökväg i fältet. Se ADR-001, Dataplacering och maskning.
- Alla medarbetare har redan tillgång till anbuden. Ramavtal med maskade CV-bilagor kan därför ligga på nivå Normal.

**Leverantörsavtal: antal och kostnader (A&P 2026-12-13).** Pris kompletteras så här:

| Ändring | Kommentar |
|---|---|
| Nytt fält *Antal* (decimaltal) | Antal licenser, abonnemang eller enheter som priset gäller för. |
| Nytt fält *Antal är rörligt* (ja/nej) | När antalet styrs av beställning och inte av avtalet, som i AP-TEST-014. |
| Ny pristyp *finansiering* | Leasing och avbetalning, till exempel för kopiatorer. |
| Enhet kompletteras med *kvartal* | Finns i testdatan men saknas i tabellen ovan. |
| Beräknad årskostnad | Visas i dashboarden som belopp gånger antal, omräknat till år. Lagras inte. |

Det besvarar öppen fråga 13 för leverantörsavtal. Avtalsvärde och budget för kundavtal är fortfarande öppet.

**Övriga svar 2026-12-13**

| # | Svar | Konsekvens |
|---|---|---|
| 5 | Påminnelser går till kundansvarig och avtalsadministratörerna. | Ingen ersättare behövs i modellen. Påminnelse får en rad per mottagare. |
| 6 | Underlaget räcker, så länge beräkningen bara tidigarelägger en frist. | Regeln för beräknade datum står kvar, med det villkoret. |
| 8 | Efter hand, så snart som möjligt. Cirka 100–150 avtal med två till nio års löptid. | Ingen massinläsning. |

**Leverantörsavtal** (programvara, telefoni, kopiatorer med mera) ingår redan som egen kategori. Modellen har stöd för bindningstid, automatisk förlängning, uppsägningstid i dagar eller månader, och pris per månad, kvartal, år eller enhet. Fyra syntetiska leverantörsavtal finns i testdatan (AP-TEST-011 till 014). Det som saknas i modellen är antal licenser eller abonnemang per avtal, se öppen fråga 13.

## Tillägg 2026-12-13: framförhållning och obekräftad förlängning

Beslutat av A&P 2026-12-13. Förs in i tabellerna ovan när arbetspaket 1.1 byggs. Bakgrund och beräkning finns i `docs/datumberakning.md`.

**Avtal, nya fält**

| Fält | Typ | Kommentar |
|---|---|---|
| Nästa bevakningsdag | Datum | Sista dag att säga upp eller påkalla option, flyttad till arbetsdag. Sätts av systemet. Vyer och dashboard filtrerar på fältet med valbart tidsspann (3, 6, 12, 24 månader). |
| Nästa periodslut | Datum | Sätts av systemet |
| Bekräftade förlängningar | Heltal | Ökas när avtalsadministratören bekräftar en förlängning |
| Förlängning obekräftad | Ja/nej | Sätts av systemet när en uppsägningsdag passerat utan registrerad uppsägning |

Fälten är härledda ur godkända rader i Avtalsdatum och Villkor. De ligger på Avtal för att listor och sökning ska kunna filtrera och sortera på dem. Det är ett avsteg från regeln att datum bara ligger i undertabellerna, och det förutsätter att serverregeln räknar om fälten varje gång underlaget ändras.

**Åtgärd, ny typ:** *bekräfta förlängning*. Skapas när en uppsägningsdag passerat. Ansvarig är avtalsadministratörerna. Avslutas med *bekräftad* eller *dementerad, avtalet är uppsagt*. Vid dementi sätts avtalets livscykelstatus till uppsagt.

**Ny vy:** avtal med obekräftad förlängning.

## Att ompröva när systemet växer

- **Avrop under ramavtal** ligger utanför systemet enligt A&P:s beslut. Om det ändras krävs en koppling mellan avtal.
- **Sammansatta index** (fråga 12) kräver en undertabell till Indexvillkor.
- **Filer i Dataverse för nivå 3** om personalavtal införs (ADR-002).
- **Rapportering:** om dashboarden blir långsam kan godkända nyckelvärden speglas till Avtal. Det är en optimering, inte en ny källa till sanning.
