# Systemdesign – A&P avtalshanterare

**Status:** Utkast 1, 2026-12-12. Godkänns vid Grind 0.
**Bygger på:** ADR-001 (alternativ B), ADR-002 (behörighet och fillagring) och `docs/datamodell.md`.
**Arbetspaket:** 0.2 i `docs/etapp-plan.md`.
**Omfattning:** Etapp 1. Etapp 2 och 3 beskrivs bara där de påverkar gränssnitt som byggs nu.

Dokumentet beskriver komponenter, dataflöden och integrationspunkter. Det innehåller ingen kod och inga prisuppgifter.

Markeringarna **[Verifierat]**, **[Bedömning]** och **[Osäkert]** används som i ADR-001. Verifierat betyder kontrollerat mot Microsofts dokumentation 2026-12-12 eller tidigare, med källa sist i dokumentet.

## Sammanfattning

- Dataverse är källan till sanning. Allt användaren ser går genom Dataverse och dess behörighetskontroll.
- Regler som måste hålla oavsett klient ligger som serverkod i Dataverse (plug-in), inte i formulär eller flöden.
- AI-inläsningen är en fristående Azure-tjänst som körs asynkront. Den kan bara skriva förslag.
- Power Automate sköter filflytt, påminnelser och avstämning. Flödena fattar inga behörighetsbeslut utifrån indata från användaren.
- Designen föreslår två preciseringar av ADR-001 och ADR-002. De står under [Avvikelser och preciseringar](#avvikelser-och-preciseringar) och behöver A&P:s godkännande.
- Allt utom AI-inläsningen kan byggas utan Azure-prenumeration. Beslutet om prenumeration blockerar bara arbetspaket 1.3 och 1.4.

## Krav som styr designen

### Funktionella krav (Etapp 1)

| Krav | Arbetspaket |
|---|---|
| Gemensamt register med fem kategorier, sökning och ansvarig person | 1.1 |
| Åtkomst styrd av känslighetsnivå, kontrollerad på serversidan | 1.2 |
| AI-inläsning av PDF och Word som ger förslag med källutdrag | 1.3 |
| Godkännande av förslag, med logg | 1.4 |
| Versioner: huvudavtal, tillägg, förlängning | 1.5 |
| Beräkning av bevakningsdatum | 1.6 |
| Påminnelser 90/60/30 dagar via Outlook och Teams | 1.7 |
| Dashboard över åtgärder och kommande avtalsslut | 1.8 |
| Granskningslogg | 1.9 |

### Icke-funktionella krav

| Område | Krav | Status |
|---|---|---|
| Behörighet | Kontroll på serversidan. Varje åtkomstväg har ett nekandetest (CLAUDE.md regel 2). | Fast |
| AI-data | Bara godkända värden används i beräkningar och påminnelser (regel 3). | Fast |
| Testbarhet | Datum- och indexlogik har handräknade testfall (regel 4). | Fast |
| Dataplacering | Inom EU. Krav på just Sverige är inte bekräftat. | **[Osäkert]** – ADR-001 antagande 2 |
| Volym | Antal avtal, sidantal och antal användare är okända. | **[Osäkert]** – ADR-001 antagande 3 och 4 |
| Svarstid för inläsning | Inget krav ställt. Designen antar att minuter är godtagbart, eftersom en människa ändå ska granska. | **[Bedömning]** |
| Tillgänglighet | Inget krav ställt. Designen antar kontorstid och att ett avbrott på några timmar är godtagbart, utom för påminnelser som inte får tappas. | **[Bedömning]** |
| Förvaltning | A&P har ingen egen utvecklingsavdelning. Så lite egen drift som möjligt. | ADR-001 |

Eftersom volymen är okänd innehåller dokumentet ingen lastberäkning. Designen är gjord så att den inte beror på volymen inom rimliga gränser för ett konsultbolag: inläsningen går via en kö, och påminnelser körs som ett dagligt jobb. Lastberäkningen görs när antagande 3 och 4 är besvarade.

## Komponenter

```mermaid
flowchart LR
    subgraph M365["Microsoft 365"]
        ENTRA["Entra ID<br/>grupper och inloggning"]
        SP["SharePoint<br/>ett bibliotek per nivå"]
        OUT["Outlook"]
        TEAMS["Teams"]
        PURV["Purview<br/>granskningsloggar"]
    end

    subgraph PP["Power Platform-miljö"]
        APP["Modellbaserad app<br/>register, granskning, dashboard"]
        DV["Dataverse<br/>tabeller, roller, team"]
        PLUG["Serverregler<br/>plug-in"]
        FLOW["Power Automate<br/>flöden F1–F6"]
    end

    subgraph AZ["Azure (kräver prenumeration)"]
        FUNC["Extraktionstjänst<br/>Azure Functions"]
        Q["Kö"]
        DI["Document Intelligence<br/>Read/Layout"]
        LLM["Språkmodell<br/>väljs i ADR-003"]
        KV["Key Vault"]
        MON["Application Insights"]
    end

    USER(["Användare"]) --> APP
    APP --> DV
    DV --- PLUG
    DV --> FLOW
    FLOW --> SP
    FLOW --> OUT
    FLOW --> TEAMS
    FLOW --> FUNC
    FUNC --> Q
    Q --> FUNC
    FUNC --> SP
    FUNC --> DI
    FUNC --> LLM
    FUNC --> DV
    FUNC --> MON
    FUNC --- KV
    ENTRA --> DV
    ENTRA --> SP
    DV --> PURV
    SP --> PURV
    USER -. "öppnar fil med egen behörighet" .-> SP
```

| Komponent | Ansvar | Ansvarar inte för |
|---|---|---|
| Entra ID | Inloggning. Grupper som enda källa för vem som får se vad. | |
| Modellbaserad app | Formulär, listor, granskningsvy med källutdrag, dashboard. | Behörighetsbeslut. Appen visar bara det Dataverse släpper igenom. |
| Dataverse | Lagring, radnivåskydd, kolumnskydd, sökning, granskning av ändringar. | Filer. |
| Serverregler (plug-in) | Regler som ska gälla oavsett klient, se nedan. Datumberäkning. | Anrop till externa tjänster. |
| Power Automate | Filflytt, start av inläsning, påminnelser, nivåbyte, avstämning. | Affärsregler och beräkningar. |
| SharePoint | Avtalsfilerna. Ett bibliotek per känslighetsnivå. | Metadata om avtalet. |
| Extraktionstjänst | Hämtar fil, tar ut text, föreslår värden med källutdrag, maskerar personnamn. | Godkännande. Beräkningar. |
| Document Intelligence | Text ur PDF, skannade PDF:er och Word. | Tolkning av innehållet. |
| Språkmodell | Strukturerad extraktion ur texten. | Val av modell och driftsform avgörs i ADR-003. |
| Outlook och Teams | Kanal för påminnelser. | Lagring av avtalsinnehåll. |
| Purview | Logg över läsningar och filöppningar. | Affärshändelser, som ligger i tabellen Granskningshändelse. |

### Serverregler i Dataverse

Datamodellen innehåller regler som inte får gå att kringgå genom att anropa Dataverse direkt, till exempel från ett eget flöde eller ett skript. De läggs därför som serverkod som körs i samma transaktion som ändringen. **[Bedömning]**

| Regel | Källa |
|---|---|
| Ägarteam sätts från känslighetsnivån, aldrig från indata. | Datamodell, regel 2 |
| Ansvarig måste tillhöra avtalets nivågrupp. | Datamodell, regel 3 |
| Inaktiv kategori eller nivå kan inte väljas (Personalavtal, nivå 3). | Datamodell, regel 4 |
| Status *godkänd* sätter Granskad av och Granskad tid till inloggad användare och aktuell tid. | Proveniens |
| En godkänd rad kan inte ändras. Rättelse sker med ny rad. | Proveniens |
| AI-värde utan källutdrag kan inte godkännas utan kommentar. | Proveniens |
| Varje statusändring skriver en granskningshändelse i samma transaktion. | Proveniens |
| Högst en gällande version per avtal. | Avtalsversion |
| Beräknade datum räknas om när ett godkänt underlag ändras. | Avtalsdatum |

Kolumnskyddet i ADR-002 finns kvar. Det hindrar extraktionstjänsten från att sätta status. Serverreglerna hindrar att en behörig användare sätter status på ett felaktigt sätt.

### Flöden

| Id | Flöde | Startas av | Gör |
|---|---|---|---|
| F1 | Ta emot fil | Ny rad i Dokument med uppladdad fil | Flyttar filen till nivåns bibliotek, sparar fil-id och kontrollsumma, tömmer den tillfälliga filkolumnen |
| F2 | Starta inläsning | F1 klart, eller användaren begär ny inläsning | Skapar Extraktionskörning och anropar extraktionstjänsten |
| F3 | Inläsning klar | Extraktionskörning får ett resultat | Skapar åtgärden *granska förslag* och meddelar ansvarig |
| F4 | Daglig bevakning | Schema, en gång per dygn | Skapar åtgärder för kommande datum och skickar påminnelser |
| F5 | Byt känslighetsnivå | Avtalsadministratör ändrar nivå | Byter ägarteam, flyttar filer, skriver granskningshändelse |
| F6 | Nattlig avstämning | Schema, en gång per natt | Kontrollerar att filer ligger i rätt bibliotek och att bibliotekens behörigheter är oförändrade |

Flöden kör med anslutningens identitet. Det är verifierat att ett Dataverse-utlöst flöde som standard kör som flödets ägare, och att ett flöde med teamägd rad faller tillbaka på flödets ägare även om *radens ägare* valts. **[Verifierat]** Alla flöden ägs därför av tjänstekonton med de snäva rollerna i ADR-002, inte av en utvecklare.

## Dataflöden

### 1. Registrera avtal och ladda upp fil

1. Användaren skapar ett avtal i appen och väljer kategori, känslighetsnivå och ansvarig.
2. Serverregeln sätter ägarteam utifrån nivån och kontrollerar att ansvarig tillhör nivågruppen.
3. Användaren lägger till ett dokument och laddar upp filen. Filen hamnar tillfälligt i en filkolumn på raden Dokument, som ägs av samma team som avtalet.
4. F1 läser avtalets nivå ur Dataverse, lägger filen i nivåns bibliotek, räknar kontrollsumma och sparar fil-id.
5. F1 tömmer filkolumnen. Om kontrollsumman redan finns på samma avtal markeras dokumentet som dubblett och ingen ny inläsning startas.
6. En granskningshändelse *dokument uppladdat* skrivs.

Biblioteket väljs alltid utifrån avtalets nivå i Dataverse, aldrig utifrån något användaren skickar med (ADR-002).

Största filstorlek för en filkolumn i Dataverse är **[Osäkert]** och ska kontrolleras mot A&P:s största avtal innan 1.1 byggs. Meddelandegränsen i Power Automate är 100 MB, eller 1 GB med uppdelad överföring där åtgärden stöder det. **[Verifierat]**

### 2. AI-inläsning

```mermaid
sequenceDiagram
    participant F2 as F2 Starta inläsning
    participant DV as Dataverse
    participant API as Extraktionstjänst (HTTP)
    participant Q as Kö
    participant W as Extraktionstjänst (arbetare)
    participant SP as SharePoint
    participant DI as Document Intelligence
    participant LLM as Språkmodell

    F2->>DV: Skapa Extraktionskörning (pågår)
    F2->>API: POST /extractions (körnings-id, dokument-id)
    API->>DV: Kontrollera att körningen finns och gäller dokumentet
    API->>Q: Lägg jobb
    API-->>F2: 202 Mottaget
    Q->>W: Jobb
    W->>DV: Läs dokumentets fil-id och avtalets nivå
    W->>SP: Hämta fil
    W->>DI: Ta ut text per sida
    W->>LLM: Extrahera värden med källutdrag
    W->>W: Kontrollera att varje källutdrag finns i texten. Maskera personnamn.
    W->>DV: Skapa rader med status föreslagen
    W->>DV: Sätt resultat på Extraktionskörning
    DV-->>F2: (F3 utlöses av resultatet)
```

Varför asynkront: ett utgående synkront anrop från Power Automate avbryts efter 120 sekunder. **[Verifierat]** Långa ramavtal och skannade dokument kan ta längre tid. Tjänsten svarar därför direkt med 202 och gör arbetet i bakgrunden. Resultatet kommer tillbaka genom att tjänsten uppdaterar Extraktionskörning i Dataverse, vilket utlöser F3.

Regler för tjänsten:

- **Avtalets nivå kontrolleras först.** Om nivån inte är *tillåten för extraktionstjänsten* avbryts jobbet innan filen hämtas. Det gäller nivå 3.
- **Källutdrag verifieras.** Ett föreslaget värde vars källutdrag inte finns ordagrant i den uttagna texten sparas inte som förslag med källa. Det räknas som fel i körningen. Samma kontroll används i `tools/generate_testdata.py`.
- **Saknade uppgifter gissas inte.** Hittas ingen uppgift skapas ingen rad. Testfallen AP-TEST-006 och AP-TEST-011 prövar detta.
- **Personnamn maskeras** som `[namn]` i källutdrag innan något skrivs till Dataverse (datamodellen, avsnittet om personuppgifter).
- **Inget avtalsinnehåll i loggar.** Loggar och felmeddelanden innehåller id:n, sidantal och felkoder. Aldrig text ur avtalet.
- **Ingen egen lagring av avtalstext.** Tjänsten sparar varken fil eller uttagen text efter körningen. Document Intelligence raderar sitt tillfälliga resultat efter 24 timmar, eller tidigare via API. **[Verifierat]** Tjänsten ska radera det direkt.
- **Tillägg läses mot huvudavtalet.** Ett tilläggsavtal ger egna förslag som pekar på sin version. Vad som gäller efter tillägget avgörs när förslagen godkänns, genom att nya värden ersätter gamla. Tjänsten skriver aldrig över något.

Fel och omförsök:

| Händelse | Hantering |
|---|---|
| Tillfälligt fel i Document Intelligence, språkmodell eller Dataverse | Kön försöker igen. Efter fem försök hamnar jobbet i en felkö. **[Verifierat]** |
| Jobb i felkön | Körningen får resultat *misslyckad*. F3 skapar en åtgärd till ansvarig om manuell registrering. Larm till förvaltaren. |
| Samma jobb körs två gånger | Varje förslag bär körningens id. Arbetaren tar bort den egna körningens tidigare förslag med status *föreslagen* innan den skriver nya. Godkända rader rörs aldrig. |
| Filen har ändrats sedan uppladdning | Kontrollsumman stämmer inte. Körningen avbryts och en avstämningsavvikelse skrivs. |
| Delvis resultat | Resultat *delvis*. De förslag som klarade kontrollen sparas. Granskaren ser att körningen är ofullständig. |
| Körning som aldrig blir klar | F4 hittar körningar som stått som *pågår* i mer än ett dygn och markerar dem som misslyckade. |

### 3. Granska och godkänna

1. Ansvarig får åtgärden *granska förslag* och öppnar avtalet.
2. Granskningsvyn visar varje förslag med källutdrag, sidnummer och länk till filen.
3. Granskaren godkänner, rättar eller avvisar. Vid rättning sparas AI:ns ursprungliga förslag i *Föreslaget ursprungsvärde*.
4. Serverregeln sätter Granskad av och Granskad tid och skriver en granskningshändelse.
5. När ett datum eller villkor godkänns räknar serverregeln fram beroende datum (dataflöde 4).
6. När inga förslag återstår sätts avtalets granskningsläge till *komplett*.

Bara användare i rollen Godkännare kan utföra steg 3, genom kolumnskyddet i ADR-002.

### 4. Datumbevakning och påminnelser

**Beräkning.** När ett godkänt underlag ändras räknas bevakningsdatum fram: senaste dag för uppsägning, förlängningsdatum, optionsdatum och senaste dag för avisering. Beräkningen är ren kod utan beroenden, med handräknade testfall. Den anropas från serverregeln och skriver Avtalsdatum med ursprung *beräknad*, pekare till underlaget och beräkningsversion.

**Daglig bevakning (F4).** En gång per dygn:

1. Skapa åtgärder för godkända, giltiga datum som saknar åtgärd.
2. Hitta öppna åtgärder där en påminnelsenivå (90, 60 eller 30 dagar) har passerats och ingen påminnelse för den nivån finns.
3. Kontrollera att den ansvarige fortfarande tillhör avtalets nivågrupp. Om inte: skicka ingenting, skriv Påminnelse med resultat *stoppad av behörighetskontroll* och larma Avtalsadministratör.
4. Skicka påminnelsen via Outlook och Teams.
5. Skriv en rad i Påminnelse.

Villkoret i steg 2 är "nivån har passerats och är inte skickad", inte "det är exakt 90 dagar kvar". Då tappas ingen påminnelse om flödet står stilla ett dygn. Raden i Påminnelse gör att samma påminnelse inte skickas två gånger.

Innehåll i påminnelsen styrs av fältet *Påminnelse får innehålla avtalsuppgifter* på känslighetsnivån. För nivå 2 innehåller meddelandet bara "du har en åtgärd som förfaller" och en länk till appen.

Helgdagar och kalenderregler (acceptanskriterium 1.6) ligger i beräkningskoden, inte i flödet. Vilka regler som ska gälla, till exempel om en frist som infaller en lördag flyttas, är inte bestämt och står som öppen fråga.

### 5. Byte av känslighetsnivå (F5)

Ordningen väljs så att det mest begränsade läget gäller under tiden:

| Riktning | Ordning |
|---|---|
| Höjning (1 till 2) | Byt ägarteam i Dataverse. Flytta sedan filerna till det begränsade biblioteket. |
| Sänkning (2 till 1) | Flytta filerna. Byt sedan ägarteam. Vid fel återställs det som hunnit ändras. |

Misslyckas något steg står avtalet kvar på den högre nivån, en avstämningsavvikelse skrivs och Avtalsadministratör larmas (ADR-002). Alla steg bär samma korrelations-id i granskningshändelserna.

### 6. Nattlig avstämning (F6)

1. För varje dokument: jämför filens faktiska bibliotek med det bibliotek avtalets nivå kräver.
2. Kontrollera att varje bibliotek har exakt de behörigheter som är beslutade, och att inga filer har egna behörigheter eller delningslänkar.
3. Kontrollera att ingen säkerhetsroll utom de tillåtna har läsrätt på organisationsnivå.
4. Skriv resultat på Dokument och granskningshändelser för avvikelser. Larma Avtalsadministratör.

Avstämningen larmar också om den själv inte har körts. Det görs med en enkel kontroll i F4: om senaste lyckade avstämning är äldre än två dygn skapas ett larm.

## Integrationspunkter

| Integration | Riktning | Identitet | Behörighet som krävs | Status |
|---|---|---|---|---|
| Entra-grupper till Dataverse-team | Entra till Dataverse | Plattformen | Gruppteam per nivå och roll | **[Verifierat]** i ADR-002 |
| App till Dataverse | Användare | Användarens egen | Säkerhetsroll via team | |
| F1, F5 till SharePoint | Skriva, flytta | Tjänstekonto för filflytt | Skrivrätt i avtalswebbplatsens bibliotek | |
| F6 till SharePoint | Läsa behörigheter | Tjänstekonto för avstämning | Läsa behörigheter på webbplatsen | Vilken rätt som minst krävs är **[Osäkert]** |
| F2 till extraktionstjänsten | HTTPS | Flödets tjänsteidentitet | Entra-autentisering på funktionsappen. Inga delade nycklar. | Hur flödet får en token utan lagrad hemlighet är **[Osäkert]** |
| Extraktionstjänst till SharePoint | Läsa fil | Hanterad identitet | `Sites.Selected` med läsrätt på avtalswebbplatsen | **[Verifierat]** att rätten finns och ges per webbplats |
| Extraktionstjänst till Dataverse | Läsa uppdrag, skriva förslag | Programanvändare | Rollen Extraktionstjänst | Om en hanterad identitet kan användas direkt som programanvändare är **[Osäkert]** |
| Extraktionstjänst till Document Intelligence och språkmodell | HTTPS | Hanterad identitet | Roll på resursen | Språkmodellen avgörs i ADR-003 |
| F3, F4 till Outlook | Skicka e-post | Funktionsbrevlåda | Rätt att skicka från brevlådan | **[Verifierat]** att rätten krävs |
| F3, F4 till Teams | Skicka chattmeddelande | Flödesbot | | Vilka krav som gäller för avsändare och licens är **[Osäkert]** |
| Dataverse och SharePoint till Purview | Logg | Plattformen | Aktivitetsloggning påslagen | Se ADR-002 |

**En begränsning i SharePoint-åtkomsten.** `Sites.Selected` ges per webbplats, inte per bibliotek eller fil. **[Verifierat]** Extraktionstjänsten kan alltså tekniskt läsa alla filer på avtalswebbplatsen, det vill säga nivå 1 och 2. Båda nivåerna är tillåtna för tjänsten, och nivå 3 ska ligga på en egen webbplats (ADR-002), så det bryter inte mot modellen. Men kravet i ADR-002 att tjänsten bara ska kunna läsa "dokument den fått i uppdrag" kan därför bara upprätthållas i Dataverse, inte i SharePoint. Om det finns en finare behörighet per bibliotek är **[Osäkert]** och ska kontrolleras före 1.3.

### Gränssnitt mot extraktionstjänsten

Utkast. Fältnamn låses när tjänsten byggs.

```
POST /extractions
{ "runId": "<id för Extraktionskörning>", "documentId": "<id för Dokument>" }

202 Accepted
{ "runId": "...", "status": "queued" }
```

Anropet innehåller inga filer, inga sökvägar och ingen nivå. Tjänsten slår själv upp allt i Dataverse med sin egen identitet. Den som lyckas anropa tjänsten kan därför inte få den att läsa en annan fil än den Dataverse pekar ut.

Förslagen skrivs direkt i Dataverse-tabellerna enligt datamodellen. Formatet i `testdata/facit/` är avsiktligt nära det, så att samma jämförelse kan användas för att mäta träffsäkerhet.

### Gränssnitt mot beräkningskoden

Beräkningskoden är ett bibliotek, inte en tjänst. In: godkända datum och villkor för ett avtal. Ut: beräknade datum med hänvisning till underlaget, eller ett uttryckligt "kan inte beräknas" med orsak. Biblioteket läser ingenting själv och har ingen kännedom om Dataverse. Det gör att det kan testas med handräknade fall utan någon miljö.

## Avvikelser och preciseringar

Två punkter går utöver vad ADR-001 och ADR-002 säger. Båda ADR har status Föreslagen. Om A&P godkänner punkterna förs de in där.

**1. Beräkningskoden körs inne i Dataverse, inte som Azure-tjänst.**
ADR-001 säger att beräkningarna ligger som testad kod i `services/indexing/`. Det gäller fortfarande. Preciseringen är var koden körs: som serverregel i Dataverse i stället för som en funktion i Azure.

| | Kör i Dataverse (föreslås) | Kör i Azure |
|---|---|---|
| Beroende av Azure-prenumeration | Nej | Ja |
| Går att kringgå | Nej, körs i samma transaktion som ändringen | Ja, om ett flöde misslyckas eller hoppas över |
| Språk | C# | Valfritt |
| Begränsningar | Körtid och beroenden är begränsade i plug-in-miljön. **[Osäkert]** – ska kontrolleras | Få |

Följden är att arbetspaket 1.6 inte blockeras av Azure-beslutet. Kostnaden är att beräkningskoden måste skrivas i C#.

**2. All körbar kod skrivs i C#.**
Om beräkningskoden är C# talar förvaltningen för att extraktionstjänsten också är det, så att A&P:s förvaltare bara behöver kunna ett språk. **[Bedömning]** Testdataverktyget i `tools/` är Python och berörs inte, eftersom det inte driftsätts. Beslutet kan omprövas i ADR-003 om den valda språkmodellen saknar stöd i .NET.

## Vad som kan byggas utan Azure

| Arbetspaket | Kräver Azure |
|---|---|
| 1.1 Register | Nej |
| 1.2 Behörighet | Nej, utom testerna för extraktionstjänstens identitet |
| 1.3 AI-inläsning | **Ja** |
| 1.4 Godkännandeflöde | Nej för manuellt registrerade värden. Ja för att pröva det med AI-förslag. |
| 1.5 Versioner | Nej |
| 1.6 Datumbevakning | Nej, med precisering 1 |
| 1.7 Påminnelser | Nej |
| 1.8 Dashboard | Nej |
| 1.9 Granskningslogg | Nej |

Utan Azure fungerar systemet som ett behörighetsstyrt register med manuell registrering, bevakning och påminnelser. Väljer A&P bort Azure helt återstår alternativ A i ADR-001 för inläsningen, med de gränser som beskrivs där.

## Miljöer och leverans

| Miljö | Innehåll | Data |
|---|---|---|
| Utveckling | Power Platform-miljö och Azure-resursgrupp | Bara `testdata/` |
| Test | Som produktion, med testanvändare per roll och nivå | Bara `testdata/` |
| Produktion | A&P:s riktiga avtal | Riktiga data. Aldrig i repot. |

- Power Platform levereras som en lösning ur `solution/`. Team, gruppkopplingar och användartilldelning sätts upp per miljö och följer inte med lösningen. **[Verifierat]** i ADR-001. De beskrivs i en uppsättningsrutin.
- Azure-resurserna beskrivs som kod så att test och produktion blir lika.
- Behörighetstesterna i ADR-002 körs mot testmiljön före varje leverans till produktion. En leverans som inte klarar dem stoppas.
- Extraktionens träffsäkerhet mäts mot `testdata/facit/` vid varje ändring av tjänsten, modellen eller prompten. Målvärdet sätts vid Grind 1.
- Hemligheter ligger i Key Vault eller miljövariabler (CLAUDE.md regel 6).

## Drift och övervakning

| Vad som ska upptäckas | Hur |
|---|---|
| Flöde som misslyckats | Felhantering i varje flöde som skriver granskningshändelse och meddelar förvaltaren |
| Jobb i extraktionens felkö | Larm i Application Insights |
| Påminnelse som inte gått iväg | F4 jämför förfallna påminnelsenivåer mot tabellen Påminnelse nästa dygn och försöker igen |
| Avstämning som inte körts | Kontroll i F4 |
| Behörigheter som glidit isär | F6 |
| Försämrad extraktion | Andel avvisade och rättade förslag per månad, ur Dataverse |
| Flöde som stängts av | Plattformen stänger av flöden som ligger över sina gränser i 14 dagar. **[Verifierat]** Förvaltaren ska bevaka plattformens meddelanden. |

En känd svaghet: flöden som utlöses av Dataverse körs inte när miljön står i administrationsläge med bakgrundsjobb avstängda. **[Verifierat]** Schemalagda flöden körs ändå. Efter underhåll ska förvaltaren kontrollera att inga uppladdningar blivit liggande.

Vem som är förvaltare, och om det är A&P eller en partner, är inte bestämt (ADR-001 antagande 1).

## Avvägningar

| Val | Vinst | Kostnad |
|---|---|---|
| Serverregler som plug-in i stället för regler i formulär och flöden | Går inte att kringgå. Testbar kod. | Kräver C#-kompetens i förvaltningen. |
| Asynkron inläsning via kö | Tål långa dokument och tillfälliga fel. | Användaren får vänta och får besked i efterhand. Fler delar att övervaka. |
| Tjänsten hämtar filen själv i stället för att få den skickad | Ingen kopia av avtalet i kö eller mellanlager. | Tjänsten behöver läsrätt på hela avtalswebbplatsen. |
| Dagligt bevakningsjobb i stället för ett väntande flöde per datum | Ett ställe att övervaka. Tål ändrade datum och avbrott. | Påminnelser kommer en gång per dygn, inte på exakt tid. |
| Fil via tillfällig filkolumn i Dataverse | Uppladdningen sker i appen under Dataverse-behörighet. | Filen finns kort tid på två ställen. Storleksgräns att kontrollera. |
| Dashboard som vyer och diagram i appen | Samma behörighet som resten. Inget extra verktyg. | Enklare grafik än Power BI. |
| Ett språk (C#) för all körbar kod | Enklare förvaltning. | Testdataverktyget är Python. Färre färdiga exempel för AI-extraktion. |

## Öppna frågor

| # | Fråga | Blockerar |
|---|---|---|
| 1 | Godkänner A&P preciseringarna 1 och 2 ovan? | 1.6, val av språk |
| 2 | Azure-prenumeration, och vem som förvaltar den (ADR-001 antagande 1). | 1.3, 1.4 |
| 3 | Vilka kalenderregler gäller för frister: flyttas en frist som infaller på helg, och räknas månader kalendermässigt? | 1.6 |
| 4 | Ska beräknade datum godkännas separat (datamodellen fråga 6)? | 1.6 |
| 5 | Ska påminnelser gå till en ersättare vid frånvaro (datamodellen fråga 5)? | 1.7 |
| 6 | Från vilken avsändare ska påminnelser skickas: en funktionsbrevlåda, och i så fall vilken? | 1.7 |
| 7 | Hur ska befintliga avtal läsas in: alla på en gång eller efter hand (datamodellen fråga 8)? | Kapacitet i kön, granskningskö |
| 8 | Volym: antal avtal, sidantal, antal användare (ADR-001 antagande 3 och 4). | Lastberäkning |

### Svar från A&P 2026-12-12

| # | Svar | Konsekvens |
|---|---|---|
| 1 | Ja. Båda preciseringarna godkänns. | Beräkningskoden körs som serverregel i Dataverse. All körbar kod skrivs i C#. Förs in i ADR-001 när det godkänns vid Grind 0. |
| 2 | Ingen Azure-prenumeration nu, kanske senare. | Arbetspaket 1.3 (AI-inläsning) skjuts upp. Etapp 1 byggs först som register med manuell registrering, bevakning och påminnelser. Arbetspaket 1.4 byggs och prövas med manuellt registrerade värden. Tabeller och granskningsvy förbereds för förslag från AI, så att inläsningen kan kopplas på utan ombyggnad. Se avsnittet nedan. |
| 3 | En frist som infaller på en helg ska hanteras veckan innan. A&P vill också ha förvarning en och två månader innan. | **Regel:** om sista dag för en åtgärd infaller på en lördag, söndag eller helgdag flyttas den till närmast föregående vardag. Fristen flyttas alltid bakåt, aldrig framåt. Förvarning en och två månader innan täcks av påminnelserna 60 och 30 dagar före. Påminnelsen 90 dagar före ligger kvar tills A&P säger annat. Att helgdagar räknas på samma sätt som lördag och söndag är en tolkning som ska bekräftas. |
| 6 | Förslag önskas. A&P kan sätta upp en egen adress för avtalspåminnelser. | **Förslag:** en delad brevlåda (funktionsbrevlåda) med den adress A&P föreslagit, `avtalspaminnelse@aop.se`. Flödenas tjänstekonto får rätt att skicka från den. Avtalsadministratörerna får läsrätt, så att svar på en påminnelse inte försvinner. Påminnelser i Teams skickas som chattmeddelande till den ansvarige. Om en delad brevlåda kräver egen licens är **[Osäkert]** och ska kontrolleras. |

### Svar från A&P 2026-12-13

| # | Svar | Konsekvens |
|---|---|---|
| 2 | A&P utreder Azure. | Oförändrat: arbetspaket 1.3 väntar. |
| 3 | Helgdagar räknas som helg. Klämdagar räknas också: fredag efter en helgdag på torsdag, måndag före en helgdag på tisdag, och fredag före en helgdag på lördag. | Se [Kalenderregler för frister](#kalenderregler-för-frister). |
| 4 | Beräknade datum behöver inte godkännas separat, så länge beräkningen bara tidigarelägger en frist. | Stämmer med modellen i dag: helgregeln flyttar bara bakåt. En framtida regel som kan flytta en frist framåt får inte införas utan att det beräknade datumet godkänns av en människa. Detta läggs som test i beräkningskoden: inget beräknat datum får ligga senare än det datum avtalet ger. |
| 5 | Påminnelser går till kundansvarig och till avtalsadministratörerna. | Två mottagare per påminnelse: avtalets ansvarige och gruppen `AP-Avtal-Administrator`. Det löser frånvaro utan en särskild ersättare. Behörighetskontrollen i dataflöde 4 görs per mottagare. För avtal på nivå Begränsad innehåller påminnelsen ingen avtalsinformation, så som tidigare. |
| 6 | Avsändaradressen godkänd. | Delad brevlåda `avtalspaminnelse@aop.se`. |
| 7 | Befintliga avtal läggs in efter hand, men så snart som möjligt. | Ingen engångsinläsning behöver byggas. I steg 1 registreras de manuellt. |
| 8 | Cirka 100–150 avtal. Avtalen löper mellan två och nio år. | Volymen är liten. Varken kö, dagligt jobb eller Dataverse-lagring är i närheten av någon gräns. **[Bedömning]** Långa löptider betyder att bevakningen ska klara återkommande händelser i många år, till exempel årlig prisjustering. Antal användare och sidantal per avtal är fortfarande inte besvarade. |
| Grind 1 | Ja, Grind 1 delas. | Se `docs/etapp-plan.md`. |

### Kalenderregler för frister

Beslutade av A&P 2026-12-13. Reglerna ligger i beräkningskoden och ska ha handräknade testfall (CLAUDE.md regel 4).

En dag är **inte arbetsdag** om den är:

1. lördag eller söndag,
2. helgdag,
3. fredag, när torsdagen är helgdag,
4. måndag, när tisdagen är helgdag,
5. fredag, när lördagen är helgdag.

Om sista dag för en åtgärd inte är arbetsdag flyttas den till närmast föregående arbetsdag. Fristen flyttas aldrig framåt.

Påminnelser skickas 90, 60 och 30 dagar före den flyttade dagen.

Att klargöra innan koden skrivs:

- **Vilka dagar som är helgdagar.** Förslag: helgdagarna enligt lagen om allmänna helgdagar, samt midsommarafton, julafton och nyårsafton. De tre sista är inte helgdagar enligt lagen men behandlas ofta så. **[Bedömning]** – ska bekräftas av A&P.
- **Källa för helgdagarna.** De räknas fram i koden, inklusive rörliga helgdagar som beror på påsken. Ingen extern tjänst anropas.
- **Regel 3–5 kan ge flera lediga dagar i rad.** Koden går bakåt tills den hittar en arbetsdag.


### Följder av att Azure väntar

- **Etapp 1 delas i två steg.** Steg 1: arbetspaket 1.1, 1.2, 1.4 (manuella värden), 1.5, 1.6, 1.7, 1.8 och 1.9. Steg 2: arbetspaket 1.3 och AI-delen av 1.4, när A&P har beslutat om Azure.
- **Grind 1 kan inte passeras helt utan 1.3.** A&P behöver ta ställning till om Grind 1 ska delas, så att steg 1 kan tas i drift för sig.
- **Alternativet utan Azure** är AI Builder enligt alternativ A i ADR-001. Det har gränser som träffar långa ramavtal (50 sidor, 100 sekunder), och ett ramavtal under LOU består av tre handlingar som tillsammans ofta är längre än så. Det rekommenderas därför inte som ersättning. **[Bedömning]**
- **Manuell registrering av ett tredelat ramavtal tar tid.** Nyttan av steg 1 ligger i bevakning och påminnelser, inte i minskad registrering.

Att verifiera innan respektive arbetspaket byggs:

- Största filstorlek i Dataverse filkolumn (1.1).
- Begränsningar för plug-in: körtid och externa beroenden (1.6).
- Om en hanterad identitet kan vara programanvändare i Dataverse (1.3).
- Hur ett flöde anropar en Entra-skyddad funktion utan lagrad hemlighet (1.3).
- Finare SharePoint-behörighet än per webbplats för tjänsteidentiteter (1.3).
- Krav för att skicka Teams-meddelanden från ett flöde med tjänstekonto (1.7).

## Att ompröva när systemet växer

- **Etapp 2:** indexhämtning blir en ny schemalagd komponent. Den behöver utgående åtkomst till en extern källa, vilket inte finns i Etapp 1. Prisberäkningen läggs i samma beräkningsbibliotek som datumen.
- **Etapp 3:** Copilot Studio-agenten ska köra med användarens identitet (ADR-002). Den får inte gå via extraktionstjänstens identitet.
- **Stor engångsinläsning** av befintliga avtal kan kräva begränsning av hur många jobb som körs samtidigt, för att inte slå i gränser hos Document Intelligence eller Dataverse.
- **Nivå 3:** egen webbplats och eventuellt filer i Dataverse. Extraktionstjänsten får då inte utökas utan nytt beslut.
- **Dashboard:** om vyerna blir långsamma kan godkända nyckelvärden speglas till Avtal (datamodellen).

## Källor

Hämtade från Microsoft Learn 2026-12-12. Källor för påståenden som återges från ADR-001 och ADR-002 finns där.

- Power Automate, gränser för tidsgräns och meddelandestorlek: https://learn.microsoft.com/power-automate/limits-and-config#request-limits
- Power Automate, flöden som stängs av vid överskridna gränser: https://learn.microsoft.com/power-automate/limits-and-config#throughput-limits
- Power Automate, Dataverse-utlösare och vilken användare flödet kör som: https://learn.microsoft.com/power-automate/dataverse/create-update-delete-trigger
- Power Automate, utlösare som inte körs i administrationsläge och rätt att skicka från delad brevlåda: https://learn.microsoft.com/troubleshoot/power-platform/power-automate/flow-run-issues/triggers-troubleshoot
- Azure Functions, köutlösare och felkö efter fem försök: https://learn.microsoft.com/azure/azure-functions/functions-bindings-storage-queue-trigger#poison-messages
- SharePoint, `Sites.Selected` per webbplats: https://learn.microsoft.com/sharepoint/dev/sp-add-ins-modernize/understanding-rsc-for-msgraph-and-sharepoint-online
- SharePoint, `Sites.Selected` för hanterad identitet: https://learn.microsoft.com/sharepoint/dev/apis/webhooks/sharepoint-webhooks-using-azd-template
- Dataverse, programanvändare för tjänst-till-tjänst-åtkomst: https://learn.microsoft.com/power-apps/developer/data-platform/authenticate-oauth#connect-as-an-app
