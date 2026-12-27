# Etappplan – A&P avtalshanterare

Status: utkast 1. Ägare: projektägare på A&P (namnges). Beslut loggas i `docs/adr/`.

## Övergripande principer

- Varje etapp slutar med en **grind** (gate) som måste godkännas innan nästa börjar.
- Behörighet, granskning och spårbarhet byggs in från början, inte i efterhand.
- Personalavtal ingår inte i Etapp 1–3. Det är en separat beslutspunkt (se Grind 0).

## Etapp 0 – Förberedelse (ingår i Etapp 1-arbetet)

| # | Arbetspaket | Resultat | Skill/agent |
|---|---|---|---|
| 0.1 | Arkitektur och val av plattform | ADR-001: Power Platform + Azure-tjänster, dataplacering, ansvar | `engineering:architecture`, Plan-agent |
| 0.2 | Systemdesign | Komponentdiagram, dataflöden, integrationspunkter (SharePoint, Outlook, Teams) | `engineering:system-design` |
| 0.3 | Datamodell | Avtal, part, version, datum, pris, index, åtgärd, ansvarig, behörighetsgrupp | `engineering:system-design` |
| 0.4 | Behörighetsmodell | Roller, grupper, känslighetsnivåer, SharePoint- och Purview-koppling, hotbild | `engineering:architecture` |
| 0.5 | Syntetisk testdata | 20–30 fiktiva avtal i PDF/Word i alla fem kategorier, med facit | `anthropic-skills:pdf`, `anthropic-skills:docx` |
| 0.6 | DPIA-start | Dokumenterad rättslig grund, dataflöden och risker (ej färdig utan dataskyddsombud) | `engineering:documentation` |

**Grind 0:** ADR-001 och ADR-002 (behörighet) godkända av A&P. DPIA påbörjad. Testdata klar.

**Status Etapp 0 (2026-12-13)**

| # | Status | Dokument |
|---|---|---|
| 0.1 | Utkast reviderat 2026-12-27, väntar på A&P:s godkännande. Beslutet är delat: plattform och start utan AI-inläsning nu, inläsningsväg i ADR-003. A&P:s svar 2026-12-27 är införda. Kvar: licensuppgifter från IT, svar från leverantörer av färdiga tjänster (`docs/utredning-avtalstjanster.md`) och bekräftelse av hur maskningskravet tolkas. Uppdelningen mellan SharePoint och lokal server godkändes 2026-12-27. | `docs/adr/ADR-001-plattform.md` |
| 0.2 | Utkast klart 2026-12-12, väntar på A&P:s godkännande. Föreslår två preciseringar av ADR-001: beräkningskoden körs i Dataverse, och all körbar kod skrivs i C#. 8 öppna frågor. | `docs/systemdesign.md` |
| 0.3 | Utkast klart, 13 öppna frågor till A&P | `docs/datamodell.md` |
| 0.4 | Utkast klart, 7 frågor till A&P. Hotbilden är en risklista, inte en fullständig hotmodell. | `docs/adr/ADR-002-behorighet-och-fillagring.md` |
| 0.5 | Klar 2026-12-12 | 20 syntetiska avtal (21 filer) med facit i `testdata/`. Skapas av `tools/generate_testdata.py`. Två filer är skannade bilder utan textlager. Avvikelse: inget källutdrag går över en sidbrytning, se `testdata/README.md`. |
| 0.6 | Påbörjad 2026-12-13. Underlag från leverantören. Rättslig grund, lagringstid och frågan om fullständig DPIA krävs ska avgöras av A&P med dataskyddsombud eller jurist. 9 frågor till A&P. | `docs/dpia-start.md` |

**Beslut från A&P 2026-12-12 som påverkar Etapp 1**

- Ingen Azure-prenumeration nu. Arbetspaket 1.3 och AI-delen av 1.4 skjuts upp. Övriga arbetspaket byggs först. A&P behöver ta ställning till om Grind 1 ska delas.
- Beräkningskoden körs i Dataverse och all körbar kod skrivs i C#.
- Frister som infaller på helg, helgdag eller klämdag flyttas till närmast föregående arbetsdag. Reglerna står i `docs/systemdesign.md`.
- Påminnelser går till avtalets ansvarige och till avtalsadministratörerna.

## Etapp 1 – Grundläggande avtalshantering

Mål: ett gemensamt, behörighetsstyrt avtalsregister med AI-inläsning som kräver godkännande, och datumbevakning med påminnelser.

| # | Arbetspaket | Acceptanskriterium |
|---|---|---|
| 1.1 | Avtalsregister (Dataverse) med sökning och kategorisering | Alla fem kategorier går att skapa, filtrera och söka. Ansvarig person krävs. |
| 1.2 | Behörighetsstyrning | Obehörig användare nekas på API- och datanivå. Testfall för varje roll. Känsliga avtal syns inte i sökresultat för obehöriga. |
| 1.3 | AI-inläsning av PDF (Word konverteras till PDF först) | Parter, datum, belopp, villkor föreslås. Ingen förslagsvärde används förrän det godkänts. Extraktion på syntetiskt testset når överenskommet mål (sätts i grind). |
| 1.4 | Godkännandeflöde för extraherade värden | Användaren ser källutdrag bredvid varje föreslaget värde. Ändring och godkännande loggas med tid och användare. |
| 1.5 | Versionshantering (huvudavtal, tillägg, förlängning) | Ett avtal kan ha flera versioner. Gällande version är tydlig. |
| 1.6 | Datumbevakning | Uppsägningstid, förlängningsdatum och optioner beräknas korrekt på testfall, inkl. helger och kalenderregler. |
| 1.7 | Påminnelser via Outlook/Teams (Power Automate) | Påminnelse 90/60/30 dagar före händelse, till ansvarig. Ingen påminnelse går till obehörig. |
| 1.8 | Dashboard | Åtgärder inom 30/60/90 dagar, kommande avtalsslut, öppna och avslutade åtgärder med ansvarig. |
| 1.9 | Auditlogg | Alla läsningar av känsliga avtal och alla godkännanden loggas. |

**Status Etapp 1 (2026-12-13)**

| # | Status | Dokument |
|---|---|---|
| 1.2 | Påbörjad. Testplan och 55 automatiska tester skrivna. Testerna fallerar som avsett utan miljö och mot en oskyddad simulator. **Inte körda mot Dataverse eller SharePoint**, eftersom utvecklingsmiljön inte finns än. Behörighetsmodellen är inte byggd. | `docs/testplan-behorighet.md`, `tests/AccessTests/` |
| 1.6 | Beräkningsbiblioteket klart och testat: 91 av 91 tester godkända, varav 79 handräknade fall. Helgdagslista och antaganden bekräftade av A&P 2026-12-13. Inte inkopplat i Dataverse, det kräver 1.1 och utvecklingsmiljön. | `docs/datumberakning.md`, `services/calculation/`, `testdata/datum/` |

Nya krav från A&P 2026-12-13:

- **1.1 och 1.8:** alla avtal med förnyelse eller uppsägningsdag inom ett valt tidsspann (till exempel 6 eller 12 månader) ska gå att ta fram i sökning och dashboard.
- **1.6 och 1.7:** en förlängning som bara antas, för att uppsägningsdagen passerat, ska flaggas och bekräftas eller dementeras av avtalsadministratören.
- **1.2:** alla anställda får se alla avtal. Nivå Begränsad behövs inte. Förslag till förenklad behörighetsmodell finns i ADR-002 och väntar på A&P:s bekräftelse. Behörighetstesterna är inte ändrade än.

Beslut A&P 2026-12-13: krav 3 i ADR-002 är omskrivet (ett nekat avtal får inte lämna ut något utöver att id:t finns), och testkontona får undantas från tvåstegsinloggning i utvecklingsmiljön. Se testplanen.

**Grind 1 är delad (beslut A&P 2026-12-13).**

- **Grind 1a – drift utan AI-inläsning.** Arbetspaket 1.1, 1.2, 1.4 (manuellt registrerade värden), 1.5, 1.6, 1.7, 1.8 och 1.9 uppfyller sina acceptanskriterier. Behörighetstest godkänt av A&P:s IT/säkerhet. Driftdokumentation klar. Därefter kan systemet tas i drift med manuell registrering.
- **Grind 1b – AI-inläsning.** Arbetspaket 1.3 och AI-delen av 1.4. Kräver beslut om Azure. Säkerhetsgranskning av extraktionen dokumenterad.

Ursprunglig formulering av **Grind 1:** Alla acceptanskriterier uppfyllda. Behörighetstest godkänt av A&P:s IT/säkerhet. Säkerhetsgranskning av extraktionen (felkällor, OCR-fel) dokumenterad. Driftdokumentation klar.

## Etapp 2 – K21 och ekonomisk bevakning

Mål: automatisk hantering av indexreglering och prisjusteringar för kund-, underkonsult- och leverantörsavtal.

| # | Arbetspaket | Acceptanskriterium |
|---|---|---|
| 2.1 | Läsa indexvillkor (basmånad, index, timpris, regleringstidpunkt) | Föreslagna värden per avtal, godkännandesteg som i 1.4 |
| 2.2 | Hämtning av K21/index | Datakälla och licensvillkor klarlagda innan kod skrivs (se Öppen fråga A). Tydlig hantering vid saknad data. |
| 2.3 | Beräkning av nya priser | Testade mot handräknade exempel för varje formeltyp. Avrundning enligt avtalet. |
| 2.4 | Identifiering av missade indexregleringar | Jämförelse mot registrerade prisändringar. Avvikelser listas med förklaring. |
| 2.5 | Påminnelser om avisering och kravställning | Aviseringsfrist beräknas och påminns i god tid. |
| 2.6 | Utkast till prisjusteringsbrev från A&P:s mall | Utkast, inte utskick. Människa godkänner. |
| 2.7 | Uppföljning av genomförda prisändringar | Status från avisering till registrerat nytt pris. |

**Grind 2:** Beräkningar granskade av ekonomi (minst två personer) på verkliga, men ej inlagda, testfall. Datakälla och licens godkänd.

## Etapp 3 – Intelligent avtalsassistent

| # | Arbetspaket | Acceptanskriterium |
|---|---|---|
| 3.1 | AI-sökning och frågor om avtalens innehåll | Svar med källhänvisning. Sökningen respekterar behörighet. |
| 3.2 | Riskidentifiering och avvikande villkor (t.ex. avvikelser från ABK 09) | Listor med motivering, ej automatiska beslut. |
| 3.3 | Ekonomisk uppföljning | Leverantörskostnader och avtalade timpriser per avtal och period. |
| 3.4 | Sammanställningar och beslutsunderlag | Export med källhänvisningar. |

**Grind 3:** Användarutvärdering med riktiga användare på syntetisk data. Säkerhetsgranskning av AI-funktionerna.

## Grind 0b – Personalavtal (separat beslut)

Personalavtal ska inte införas förrän följande är gjort:
- Rättslig grund och DPIA för denna behandling är godkända av dataskyddsombud.
- Behörighetsmodell för särskilt skyddade uppgifter är implementerad och testad.
- A&P har beslutat om vem som ska ha tillgång och hur länge uppgifterna sparas.

Tills dess lagras personalavtal inte i systemet.

## Öppna frågor

- **A.** Vilken datakälla och vilket licensvillkor gäller för K21 och andra konsultindex från SBIX? (Blockerar 2.2.)
- **B.** Stöds Word-filer i extraktionen? Dagens källa säger nej för AI Builder. Konvertering till PDF är ett alternativ.
- **C.** Kostnad per sida för dokumentbearbetning enligt aktuell prislista. (Påverkar valet mellan AI Builder och Azure AI Document Intelligence.)
- **D.** Dataplacering: vilka Azure-regioner är tillåtna för avtalsdata? **Besvarad 2026-12-27:** EU. USA bara med maskade personuppgifter, se ADR-001.
- **E.** Vem är ansvarig för att godkänna behörighetsmodellen och säkerhetsgranskningen? **Besvarad 2026-12-27:** IT. Förslag om ytterligare en godkännare står i ADR-001.
