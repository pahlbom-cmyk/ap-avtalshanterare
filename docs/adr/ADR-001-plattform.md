# ADR-001: Plattform för A&P:s avtalshanterare

**Status:** Föreslagen (väntar på A&P:s godkännande vid Grind 0)
**Datum:** 2026-12-11, reviderad 2026-12-27 (se [Ändringar i revisionen](#ändringar-i-revisionen-2026-12-27))
**Beslutsfattare:** Projektägare A&P, IT-/säkerhetsansvarig A&P, dataskyddsombud (för avsnitten om dataplacering)

## Så läser du säkerhetsmarkeringarna

- **[Verifierat]** – kontrollerat mot Microsofts dokumentation 2026-12-11, eller vid revisionen i december 2026. Källa anges i avsnittet Källor.
- **[Bedömning]** – arkitektens slutsats utifrån verifierade fakta. Kan omprövas.
- **[Osäkert]** – inte verifierat. Får inte ligga till grund för beslut förrän det är kontrollerat.

Dokumentet innehåller inga prisuppgifter. Kostnad beskrivs som kostnadsdrivare. Aktuella priser måste hämtas från Microsofts prislistor och A&P:s licensavtal.

## Kontext

A&P vill ha en avtalshanterare i Microsoft 365 som samlar avtal, läser in dem med AI, bevakar datum och prisjusteringar (inklusive K21) och kräver så lite manuell administration som möjligt. Underlaget föreslår SharePoint, AI Builder/Azure AI, Power Automate, Copilot Studio, Power Apps och Outlook/Teams.

Krav som styr plattformsvalet:

1. **Hög behörighet.** Bara behöriga får läsa, ändra och godkänna. Kontrollen ska ligga på serversidan. A&P meddelade 2026-12-13 att alla anställda får se alla avtal (ADR-002). Kravet handlar därför i Etapp 1–3 mest om vem som får ändra och godkänna, och om att konton utanför A&P inte ser något. Personalavtal ska kunna tillkomma senare med ännu snävare åtkomst (Grind 0b i etappplanen).
2. **Människa i loopen.** AI-extraherade värden är förslag tills en behörig användare godkänt dem.
3. **Testbar beräkningslogik.** Datum- och indexberäkningar ska ha tester med handräknade fall (CLAUDE.md regel 4).
4. **PDF och Word.** Avtal finns i båda formaten, sannolikt även som skannade PDF:er.
5. **Lite administration.** A&P ska kunna förvalta lösningen utan egen utvecklingsavdelning. **[Bedömning]** – A&P:s förvaltningsförmåga är inte bekräftad, se Antaganden.
6. **Dataplacering.** Avtalsdata får ligga inom EU. Bearbetning i USA godtas bara om personuppgifter maskas först och stannar i A&P:s egen miljö (svar från A&P 2026-12-27).

Volymen är liten: cirka 100–150 avtal med två till nio års löptid. Befintliga avtal registreras efter hand, så ingen engångsinläsning behöver byggas (svar från A&P 2026-12-13).

Systemet startar med ett tiotal användare (svar från A&P 2026-12-27).

Okända storheter som påverkar valet: sidantal, andel skannade dokument och befintliga licenser. De finns i listan över antaganden.

## Beslut (förslag)

A&P ombeds godkänna del 1 och 2. Del 3 är en inriktning och kräver ett eget beslut senare.

**1. Plattform: Power Platform.** Gäller nu.

- Dataverse är källan till sanning för avtalsdata och behörighet.
- Power Apps (modellbaserad app) är användargränssnittet. Power Automate sköter påminnelser och godkännandeflöden.
- Datum- och indexberäkningar ligger som ren, testad C#-kod (`services/calculation/`) och körs som serverregel i Dataverse, inte som formler utspridda i flöden. A&P godkände detta 2026-12-12 (`docs/systemdesign.md`).

**2. Start utan AI-inläsning (Grind 1a).** Värden registreras för hand och godkänns i samma flöde som senare används för AI-förslag. Ingen Azure-prenumeration behövs. Copilot-stödd registrering kan användas som hjälp om provet mot testdatan faller väl ut (`docs/utredning-copilot-inlasning.md`).

**3. Inriktning för AI-inläsning (Grind 1b): alternativ B.** En Azure-tjänst (`services/extraction/`) som använder Azure AI Document Intelligence för textuttag och en språkmodell för strukturerad extraktion med källutdrag. Alternativ B är huvudkandidat men inte beslutat. Beslutet fattas i ADR-003, när villkoren under [När inläsningen kan beslutas](#när-inläsningen-kan-beslutas) är uppfyllda.

Copilot Studio införs först i Etapp 3 och omfattas inte av detta beslut.

Motivering finns under Avvägningar.

## Alternativ

Alternativ A och B har samma plattform för register, gränssnitt, flöden, behörighet och beräkningar. De skiljer sig bara i hur AI-inläsningen byggs. Alternativ C byter ut plattformen. Alternativ som inte utretts lika djupt står under [Övriga alternativ](#övriga-alternativ).

### Alternativ A: Enbart Power Platform

Dataverse, Power Apps, Power Automate, AI Builder och Copilot Studio. Ingen egen kod utanför plattformen. Beräkningskoden i C# körs inne i Dataverse.

| Dimension | Bedömning |
|---|---|
| Komplexitet | Låg till medel |
| Kostnad | Licens per användare plus AI-förbrukning i Copilot Credits |
| Skalbarhet | Räcker för ett konsultbolags avtalsvolym **[Bedömning]** |
| Förvaltning hos A&P | Minst av de tre. Beräkningskoden kräver ändå tillgång till C#-kompetens, precis som i B. |

**Behörighetsmodell.** Dataverse har säkerhetsroller, affärsenheter, team och radnivååtkomst som kontrolleras på serversidan. Kolumnsäkerhet kan dölja enskilda fält, med maskering. Team kan kopplas till Entra-grupper. **[Verifierat]** Tre egenskaper måste designen ta hänsyn till:
- Behörigheter är kumulativa. Den bredaste rollen vinner, och en roll kan inte dölja något som en annan roll ger åtkomst till. **[Verifierat]**
- Systemadministratörer ser alltid allt, även kolumnskyddade fält. **[Verifierat]** För personalavtal betyder det att antalet administratörer i miljön är en del av behörighetsmodellen.
- Power Automate-flöden kör med anslutningens identitet, inte nödvändigtvis slutanvändarens. Ett flöde med ett brett servicekonto kan läsa mer än mottagaren får se. **[Bedömning]** – måste hanteras i ADR-002 och testas (arbetspaket 1.2 och 1.7).

**Dataplacering.** Power Platform-miljöer skapas i en vald geografi. Sverige finns som region, och makroregionen EU/EFTA omfattar Sverige. **[Verifierat]** Administratören väljer makroregion och plattformen tilldelar datacenterregion inom den. **[Verifierat]** En miljö kan låsas till just Sverige bara om tenanten har tillägget Advanced Data Residency för samtliga Microsoft 365-platser. Annars väljer plattformen region inom EU/EFTA. **[Verifierat]**

AI Builder-modeller ligger i miljöns region. Prompter för miljöer i Sverige och övriga EU/EFTA-regioner använder en Azure OpenAI-ändpunkt inom EU Data Boundary, alltså inte nödvändigtvis i Sverige. **[Verifierat]** Ett undantag finns: inställningen flex routing låter bearbetning ske utanför EU Data Boundary vid hög belastning. Den är på som standard för berörda tenants skapade efter 2026-03-25, och äldre tenants uppmanas att kontrollera den. **[Verifierat]** Hur A&P:s tenant är inställd är **[Osäkert]**.

**Kostnadsdrivare.** (1) Premiumlicens per användare, eftersom Dataverse-kopplingen räknas som premiumfunktion. **[Verifierat]** Varje användare av en modellbaserad app behöver premiumrättigheter för Power Apps. Rättigheterna som ingår i Microsoft 365 räcker inte. Från februari 2027 stoppas användare utan rätt licens från att öppna appen. **[Verifierat]** Kostnaden följer därför antalet appanvändare, se [Licenser](#licenser-som-påverkar-beslutet). (2) AI-förbrukning: dokumentbearbetning debiteras per sida, även sidor utan data. **[Verifierat]** (3) Dataverse-lagring för databas och filer, som delas i en gemensam pool för hela tenanten. **[Verifierat]** AI Builder-krediter fasas ut: nya premiumlicenser ger inga krediter efter 2026-11-01, och befintliga krediter gäller avtalstiden ut. Därefter krävs Copilot Credits. Krediterna omvandlas inte. **[Verifierat]** Utan befintliga krediter måste A&P alltså köpa Copilot Credits för detta alternativ.

**Driftbarhet.** Allt levereras som en Power Platform-lösning (ALM via lösningsexport). Säkerhetsroller och kolumnprofiler följer med lösningen, men affärsenheter, team och användartilldelning måste sättas upp per miljö. **[Verifierat]** AI Builder-modeller kan för närvarande inte skapas inne i en lösning. **[Verifierat]** Microsoft byter ut promptmodeller automatiskt när äldre modeller dras in, och svaren kan då ändras. **[Verifierat]** Enhetstester av logik i flöden och Power Fx är svaga jämfört med vanlig kod. **[Bedömning]**

**Word-filer.** Två vägar finns i AI Builder:
- *Dokumentbearbetning (tränad modell):* PDF, JPG, PNG. Inte Word. Högst 20 MB. Stöder svenska för generella dokument, men modelltypen för generella dokument finns inte i region Sverige. Eftersom plattformen väljer region är det inte säkert att den går att använda. Fält som delas över sidbrytning stöds inte. **[Verifierat]**
- *Prompt med dokumentinmatning:* PDF, PNG, JPG. Word stöds om kodtolken är påslagen i promptinställningarna. Färre än 50 sidor, mindre än 25 MB totalt, 100 sekunders bearbetningstid. Microsoft varnar för ofullständig extraktion ur stora dokument. Funktion för mänsklig granskning finns. **[Verifierat]**

Annars krävs konvertering till PDF i ett flödessteg. Vilken konverteringsväg som är stödd och tillförlitlig är **[Osäkert]**.

**Fördelar**
- Minst att förvalta. Ingen Azure-drift.
- Behörighet, granskningslogg och godkännandeflöden finns i plattformen.
- Snabbast till en första fungerande version.

**Nackdelar**
- Sidgränsen och tidsgränsen på 100 sekunder kan slå mot ramavtal med bilagor.
- Modellbyten som A&P inte styr över kan ändra extraktionen utan att det märks.
- Extraktionskvaliteten går inte att mäta mot facit lika enkelt som i kod.
- AI-modeller ligger utanför lösningspaketeringen.

**Osäkert**
- Träffsäkerhet på svenska avtal, särskilt indexklausuler.
- Tenantens inställningar för flex routing och för dataflytt mellan regioner.
- Kostnad per sida med Copilot Credits.

### Alternativ B: Power Platform + Azure-tjänster för AI-inläsning (huvudkandidat för Grind 1b)

Som A för register, gränssnitt, flöden och behörighet. AI-inläsningen flyttas till kod i Azure som Power Automate anropar. Beräkningarna körs i Dataverse, som i A.

| Dimension | Bedömning |
|---|---|
| Komplexitet | Medel |
| Kostnad | Som A för licenser. AI-förbrukning per sida och per modellanrop i Azure. Liten driftkostnad för funktionstjänsten. |
| Skalbarhet | God |
| Förvaltning hos A&P | Kräver någon som kan förvalta en liten Azure-tjänst, internt eller via partner |

**Behörighetsmodell.** Samma Dataverse-modell som A för allt användare ser. Tillkommer: extraktionstjänsten behöver en egen identitet (hanterad identitet) med snäv åtkomst. Den ska bara kunna läsa det dokument den fått i uppdrag att tolka och skriva *föreslagna* värden. Den ska inte kunna godkänna. **[Bedömning]** Detta är en extra åtkomstväg som måste ha egna nekandetester enligt CLAUDE.md regel 2.

**Dataplacering.** Document Intelligence bearbetar data i den region där resursen skapats. Indata och resultat lagras tillfälligt i samma region och raderas efter 24 timmar, eller tidigare via API. Kundens data är logiskt isolerad. **[Verifierat]** A&P väljer alltså själv region för textuttaget. Skillnaden mot A har betydelse först om A&P kräver just Sverige, eftersom båda kan hållas inom EU. Vilka modeller och API-versioner som finns i Sweden Central är **[Osäkert]** och ska kontrolleras innan regionen låses. Dataplacering för språkmodellen beror på vilken modell och driftsform som väljs, och avgörs i ett eget ADR.

**Kostnadsdrivare.** Licenser som A. Därutöver: sidor genom Document Intelligence, modellanrop (tokens) för strukturerad extraktion, och drift av funktionstjänsten. Omläsning av samma avtal vid förbättrad extraktion kostar igen, så resultat bör sparas. **[Bedömning]**

**Driftbarhet.** Två leveransspår: Power Platform-lösningen och Azure-tjänsten. Det kräver CI/CD för båda, övervakning och hemlighetshantering (Key Vault, enligt CLAUDE.md regel 6). I gengäld blir extraktionen vanlig kod som kan testas automatiskt mot `testdata/facit`, och träffsäkerheten kan mätas och följas över tid. **[Bedömning]**

**Word-filer.** Document Intelligence-modellerna Read och Layout tar DOCX direkt. Förbyggda modeller (inklusive avtalsmodellen) och anpassade extraktionsmodeller tar bara PDF och bild. **[Verifierat]** Upplägget blir därför: Layout/Read för textuttag ur både PDF och Word, sedan strukturerad extraktion med språkmodell på den uttagna texten. Ingen konvertering behövs för DOCX. Äldre Word-filer (`.doc`) finns inte bland de format som anges och behöver sparas om. Hur sidnummer anges för DOCX är **[Osäkert]** och påverkar sidhänvisningen i källutdragen. PDF/TIFF upp till 2 000 sidor och 500 MB på betald nivå. **[Verifierat]** Den förbyggda avtalsmodellen stöder bara engelska (en-US). **[Verifierat]** Förslaget bygger inte på den.

**Fördelar**
- Träffsäkerheten kan mätas automatiskt mot facit vid varje ändring, och A&P styr själv när modellen byts.
- Källutdrag kan kontrolleras maskinellt mot avtalstexten innan ett förslag visas.
- DOCX hanteras utan konvertering. Promptgränserna för sidor och tid gäller inte.
- A&P väljer region för textuttaget.
- Extraktionen kan bytas ut eller förbättras utan att röra register och gränssnitt.
- Behåller plattformens styrkor: behörighet, godkännande, påminnelser.

**Nackdelar**
- Två leveransspår och en Azure-prenumeration att förvalta.
- En extra tjänsteidentitet att säkra och testa.
- Mer att bygga än i A.
- Förvaltningskostnaden är i stort sett densamma oavsett volym, och volymen är liten.

**Osäkert**
- Tillgängliga modeller och API-versioner i önskad svensk/EU-region.
- Val av språkmodell och dess dataplacering (eget ADR).
- Om A&P har eller vill ha en Azure-prenumeration och någon som förvaltar den.

### Alternativ C: Egen webbapp i Azure med Microsoft 365-integration

Egen applikation (webbgränssnitt, API, databas) i Azure. Inloggning via Entra ID. Integration mot Outlook, Teams och SharePoint via Microsoft Graph.

| Dimension | Bedömning |
|---|---|
| Komplexitet | Hög |
| Kostnad | Inga Power Platform-licenser per användare. Hög utvecklings- och förvaltningskostnad. Azure-drift. |
| Skalbarhet | Mycket god, men inte ett behov här **[Bedömning]** |
| Förvaltning hos A&P | Kräver utvecklarkompetens löpande |

**Behörighetsmodell.** Byggs själv: roller, radnivååtkomst, granskningslogg, och skydd mot åtkomst via id. Full kontroll, men varje kontroll är egen kod som kan vara fel. Risken för behörighetsfel är högre än i en plattform där modellen redan finns och är beprövad. **[Bedömning]** Det går att begränsa även administratörers åtkomst till personalavtal hårdare än i Dataverse, vilket är den enda tydliga säkerhetsfördelen.

**Dataplacering.** Full kontroll. Alla resurser läggs i vald Azure-region.

**Kostnadsdrivare.** Utvecklingstid, löpande förvaltning och säkerhetsuppdateringar, Azure-resurser, samt samma AI-förbrukning som B.

**Driftbarhet.** A&P eller en partner ansvarar för allt: driftsättning, övervakning, säkerhetskopiering, patchning, incidenthantering. Påminnelser, godkännandeflöden och dashboard som är färdiga byggstenar i A och B måste byggas.

**Word-filer.** Som B.

**Fördelar**
- Full kontroll över behörighet, data och gränssnitt.
- Ingen licenskostnad per användare för Power Platform.
- All logik är testbar kod.

**Nackdelar**
- Störst byggkostnad och längst tid till första leverans.
- Strider mot målet "byggs huvudsakligen med befintliga Microsoft 365-verktyg" och mot kravet på lite administration.
- Egenbyggd behörighet är den största enskilda säkerhetsrisken av de tre alternativen.

**Osäkert**
- Om A&P kan bära förvaltningen över tid.

### Övriga alternativ

Dessa har inte utretts lika djupt. De redovisas för att A&P ska se varför de inte föreslås.

| Alternativ | För | Emot | Slutsats |
|---|---|---|---|
| Register i SharePoint-listor | Kan sannolikt byggas utan premiumlicens per användare. Har blivit mer aktuellt sedan alla anställda får se alla avtal, eftersom behovet av radnivåskydd har minskat. | Saknar motsvarighet till Dataverses kolumnskydd på godkännandet och serverregler i samma transaktion som ändringen. Granskningshändelser som ingen kan ändra blir svårare att åstadkomma. Personalavtal vid Grind 0b skulle kräva ett nytt plattformsval. | Föreslås inte. Med ett tiotal användare är licenskostnaden sannolikt inte avgörande. Bör omprövas om alla anställda ska använda appen. **[Bedömning]** |
| Köpt färdig avtalstjänst | Ingen egen utveckling. Leverantören förvaltar. Flera tjänster uppges köra i kundens egen Microsoft 365. | Uppgift om stöd för K21, LOU-avtalens tre handlingar och A&P:s kalenderregler har inte hittats. Tjänster i leverantörens moln är svåra att förena med kravet att personuppgifter stannar hos A&P. | Första genomgång klar, se `docs/utredning-avtalstjanster.md`. Två eller tre leverantörer bör frågas före Grind 0. **[Osäkert]** |
| Copilot-stödd registrering | Kräver inte Azure och bör rymmas i A&P:s Copilot-licenser. Vilken licens A&P har är inte kontrollerat. | Ingen automatik. Kvaliteten kan bara mätas för hand. | Komplement i Grind 1a, inte en ersättning för B. Se `docs/utredning-copilot-inlasning.md`. |

## Avvägningar

**Plattformen: Dataverse framför egen webbapp.** Dataverse ger en beprövad serversidesmodell för behörighet. I C måste den byggas och förvaltas av egna utvecklare. A&P har godkänt att systemadministratörer ser alla avtal, vilket var det enda tydliga säkerhetsskälet för C. Att alla anställda får se alla avtal gör radnivåskyddet mindre viktigt i Etapp 1–3. Kvar som skäl för Dataverse är att bara Godkännare kan godkänna, att beräkningarna inte går att kringgå, att granskningshändelser inte kan ändras och att personalavtal kan tillkomma utan ombyggnad. **[Bedömning]**

**Inläsningen: A mot B.** Ett skäl väger tungt och ett är villkorat:

1. **Mätbar kvalitet.** Träffsäkerheten måste kunna mätas mot facit innan A&P litar på förslagen. Det är enkelt i kod och omständligt i AI Builder, där modellerna dessutom byts utan att A&P styr över det. **[Bedömning]**
2. **Långa handlingar, om de är vanliga.** Promptgränserna i A träffar avtal på 50 sidor eller mer. Ett ramavtal under LOU består av tre handlingar som tillsammans ofta är längre (`docs/systemdesign.md`), men A&P har inte uppgett sidantal. **[Osäkert]**

Testbara beräkningar var tidigare ett skäl för B. Det gäller inte längre, eftersom beräkningskoden körs i Dataverse i båda alternativen.

**Volymen talar för att vänta.** Med 100–150 avtal är det inte givet att en automatisk inläsning betalar sig. B kräver en Azure-prenumeration, två leveransspår, övervakning och en utsedd förvaltare, oavsett hur få avtal som läses in. Nyttan ska vägas mot arbetet att registrera för hand, och det arbetet är inte mätt. **[Bedömning]** Därför föreslås att Grind 1a genomförs först och får ge underlaget.

**Om A&P inte skaffar Azure.** Då fortsätter A&P med manuell eller Copilot-stödd registrering. AI Builder enligt A är en möjlighet om sidantalet visar sig ligga under gränsen, men rekommenderas inte som automatisk ersättning. Systemet är användbart även utan AI-inläsning, eftersom bevakning och påminnelser inte beror på den.

### Licenser som påverkar beslutet

Frågan gäller fyra slags licenser. A&P:s IT kan läsa av dem i administrationscentret för Microsoft 365.

| Licens | Vad A&P behöver ange | Vad den påverkar |
|---|---|---|
| Microsoft 365 | Vilken plan och antal användare | SharePoint, Teams, Outlook och standardkopplingar i Power Automate. Räcker inte för Dataverse-appen. **[Verifierat]** |
| Power Apps Premium | Om någon redan har den | Krävs för var och en som öppnar appen. Avgör den löpande kostnaden för del 1. Licensen per app säljs inte längre till nya kunder i vissa säljkanaler. **[Verifierat]** |
| Power Automate | Om Premium eller Process finns | Schemalagda flöden mot Dataverse, till exempel påminnelser. Då räcker det att flödets ägare har rätt licens, eller att flödet har en Process-licens. Den som bara får en påminnelse behöver ingen. **[Verifierat]** |
| Microsoft 365 Copilot | Vilken licens och vilka som har den | Om Copilot-stödd registrering kan användas i Grind 1a |

Azure är ingen licens av samma slag, utan en prenumeration som betalas efter förbrukning. Den behövs för alternativ B. Med en Azure-prenumeration kan appen också betalas per aktiv användare och månad i stället för med fasta licenser. **[Verifierat]** Det kan passa om många läser sällan.

Anställda utan appen kan fortfarande läsa avtalsfilerna i SharePoint, om A&P vill det. De ser då inte registrets datum och åtgärder.

### Dataplacering och maskning

A&P godtar EU, och även USA om personuppgifter maskas och ersätts med en hänvisning tillbaka till A&P:s egen miljö. Kravet tolkas så här och ska bekräftas av A&P:

- Avtalsfilerna med personuppgifter ligger i A&P:s Microsoft 365. Registret i Dataverse ligger inom EU och hänvisar till filen, inte till personen.
- Omaskade original kan ligga på A&P:s lokala server, se tabellen nedan.
- Text som skickas till en tjänst utanför EU ska vara maskad *innan* den skickas. Dagens design maskerar namn i källutdrag efter att modellen har läst texten (`docs/systemdesign.md`). Det räcker inte för en modell i USA.
- Textuttaget läser filen omaskad och måste därför ske inom EU.
- Automatisk maskning missar ibland namn. Den minskar risken men är ingen garanti. **[Bedömning]**

**Förslag till uppdelning mellan SharePoint och lokal server.** A&P har angett att båda är möjliga. Uppdelningen nedan är vårt förslag och ska bekräftas.

| Innehåll | Plats | Skäl |
|---|---|---|
| Avtal, tillägg och anbud med maskade bilagor | SharePoint | Oförändrat enligt ADR-002. Behörighet, länkar från appen och Copilot-stödd registrering förutsätter det. |
| Omaskade original, till exempel anbud med omaskade CV | Lokal server | Finns redan utanför systemet enligt `docs/dpia-start.md`. Copilot och AI-inläsningen når dem inte, så länge de inte kopieras till eller indexeras i Microsoft 365. |
| Nyckel som visar vem en maskad uppgift gäller, om en sådan behövs | Lokal server | Hålls skild från den maskade texten. Nyckeln är en personuppgift och ska ha snäv åtkomst och beslutad lagringstid. |

I Etapp 1 lagrar registret bara en neutral hänvisning till originalet, till exempel ett diarienummer eller anbudsnummer. Hänvisningen får inte innehålla personnamn, inte heller i en sökväg. Användaren öppnar originalet på servern med sin vanliga behörighet där.

Systemet kopplas alltså inte till den lokala servern. En sådan koppling skulle kräva en gateway i A&P:s nät, premiumlicenser och ännu en åtkomstväg att säkra och testa. Den bör bara byggas om hänvisningen visar sig vara otillräcklig. **[Bedömning]** Behörighet, säkerhetskopiering och gallring på servern ligger utanför systemet och ansvaras av A&P:s IT.

**Rekommendation:** håll all bearbetning inom EU även i fortsättningen. Då behövs ingen maskning före modellanropet, och risken med felaktig maskning försvinner. USA är en reserv om den modell som behövs inte finns inom EU. Copilot läser hela filen omaskad, så flex routing bör vara avstängd innan Copilot används på riktiga avtal. **[Bedömning]** Dataskyddsombudet bör pröva en eventuell överföring till USA innan den används.

### När inläsningen kan beslutas

ADR-003 skrivs när följande finns:

1. Uppmätt tid för att registrera ett avtal för hand, och med Copilot, från Grind 1a.
2. Sidantal och andel skannade avtal (antagande 3 och 6).
3. Besked om Azure-prenumeration och en namngiven förvaltare (antagande 1).
4. En kostnadsberäkning på A&P:s volym, med aktuella priser.

**En risk gäller alla tre: var filerna ligger.** Underlaget föreslår SharePoint som avtalsarkiv. SharePoint har en egen behörighetsmodell som är skild från Dataverse. Med avtalsfilerna i SharePoint och registret i Dataverse finns två behörighetsmodeller som måste hållas i synk, och en användare som nekas i appen kan ändå hitta filen via SharePoint-sökning eller Microsoft 365 Copilot. A&P har godkänt SharePoint som fillagring. ADR-002 beskriver hur behörigheten styrs från samma Entra-grupper på båda ställen och testas separat. Risken minskar när alla anställda får se alla avtal, men den kommer tillbaka om personalavtal införs. **[Bedömning]**

## Konsekvenser

Om del 1 och 2 godkänns:

- **Enklare:** Etapp 1 kan byggas till Grind 1a utan Azure. Behörighet, godkännande och logg finns i plattformen. Beräkningarna kan testas utan miljö.
- **Svårare:** registreringen görs för hand tills vidare. Beräkningskoden kräver C#-kompetens i förvaltningen.
- **Avgörs senare:** om och hur AI-inläsning byggs, inklusive språkmodell (ADR-003), samt om personalavtal kräver hårdare isolering än Dataverse ger (Grind 0b).
- **Påverkar repot:** `solution/` och `services/calculation/` gäller. `services/extraction/` skapas först om B beslutas. `services/indexing/` i CLAUDE.md har ersatts av `services/calculation/` (`docs/datumberakning.md`).

Om B senare beslutas tillkommer ett andra leveransspår, en tjänsteidentitet att säkra och testa, och krav på Azure-förvaltning.

## Antaganden som A&P måste bekräfta

| # | Antagande | Påverkar |
|---|---|---|
| 1 | A&P har, eller kan skaffa, en Azure-prenumeration och någon (intern eller partner) som förvaltar en liten tjänst där. | Om B kan byggas (ADR-003). Blockerar inte del 1 och 2. |
| 2 | Avtalsdata ska ligga inom EU. Krav på just Sverige? | Regionval, miljöuppsättning |
| 3 | Ungefärligt antal avtal i dag, tillkommande per år, och typiskt sidantal. Finns avtal över 50 sidor? | AI-kostnad, A:s gränser |
| 4 | Antal användare, och hur många som ska kunna godkänna värden. Ska alla anställda läsa i appen? | Licenskostnad, roller, valet mot SharePoint-listor |
| 5 | Vilka licenser A&P redan har (Microsoft 365-nivå, Power Apps Premium, Copilot). | Kostnadsbild |
| 6 | Andel skannade avtal kontra digitalt skapade PDF/Word. | Extraktionskvalitet, OCR-risk |
| 7 | Får systemadministratörer i miljön se alla avtal? Gäller samma svar för framtida personalavtal? | ADR-002, Grind 0b, A/B mot C |
| 8 | Ska avtalsfilerna ligga i SharePoint (som underlaget föreslår) eller får de ligga i Dataverse? Används Microsoft 365 Copilot i tenanten? | ADR-002 |
| 9 | Vem hos A&P godkänner behörighetsmodellen och är mottagare av säkerhetsgranskningen? | Grind 0 och 1 |
| 10 | Får avtalstext skickas till en språkmodell som driftas i Azure inom EU? Finns kundavtal med sekretessvillkor som hindrar det? | Extraktionsdesign, val av modell |

### Svar från A&P 2026-12-11

| # | Svar | Konsekvens |
|---|---|---|
| 1 | Nej, A&P har ingen Azure-prenumeration i dag. Frågan om att skaffa en är öppen. | Alternativ B förutsätter en prenumeration och en utsedd förvaltare. Beslut krävs före arbetspaket 1.3. Arbetspaket 1.1, 1.2 och 1.5 kan byggas utan Azure. |
| 1 (uppdaterat 2026-12-12) | Ingen Azure-prenumeration nu, kanske senare. | Arbetspaket 1.3 skjuts upp. Övriga arbetspaket i Etapp 1 byggs utan Azure, se `docs/systemdesign.md`. Rekommendationen om alternativ B står kvar för den dag inläsningen ska byggas. (Preciserat 2026-12-27: B är huvudkandidat och beslutas i ADR-003.) |
| 1 (uppdaterat 2026-12-13) | A&P utreder Azure. | Oförändrat: arbetspaket 1.3 väntar. |
| 7 | Ja, systemadministratörer får se alla avtal. | Dataverse-modellen räcker för Etapp 1–3. Alternativ C behövs inte av behörighetsskäl. Om svaret även gäller framtida personalavtal bekräftas vid Grind 0b. |
| 8 | SharePoint är godkänt som fillagring. | ADR-002 ska utgå från filer i SharePoint och registret i Dataverse. Behörigheten ska styras från samma Entra-grupper på båda ställen och testas separat, inklusive sökning. Microsoft 365 Copilot används i tenanten (svar 2026-12-12), se ADR-002. |
| 10 | Ja. I stort sett alla avtal är offentlig handling, och inga sekretessavtal hindrar. | Avtalstext får skickas till en språkmodell i Azure inom EU. De avtal som inte är offentliga behöver en känslighetsmarkering i datamodellen. |

Antagande 3 (delvis, 2026-12-13): cirka 100–150 avtal med två till nio års löptid. Sidantal är inte besvarat.

### Svar från A&P 2026-12-27

| # | Svar | Konsekvens |
|---|---|---|
| 2 | EU godtas. USA godtas om avtalshanteraren maskar personuppgifter och hänvisar tillbaka till A&P:s egen server. | Advanced Data Residency behövs inte. Miljön skapas i makroregionen EU/EFTA. Se [Dataplacering och maskning](#dataplacering-och-maskning). Både Microsoft 365 (SharePoint) och en lokal server är möjliga, för olika tillämpningar (preciserat 2026-12-27). Förslag till uppdelning står i samma avsnitt. |
| 4 | Ett tiotal användare till att börja med. | Dimensionering för cirka tio appanvändare. Alla anställda får fortfarande se avtalen, men behöver inte appen från start. Hur många som ska kunna godkänna är inte besvarat. |
| 5 | Motfråga: vilka licenser avses, och vad påverkar de? | Förklarat under [Licenser](#licenser-som-påverkar-beslutet). A&P:s IT lämnar uppgifterna. |
| 9 | IT. | IT godkänner behörighetsmodellen och tar emot säkerhetsgranskningen. IT-ansvarig är också avtalsadministratör (ADR-002) och granskar då delvis sin egen roll. Förslag: ytterligare en person, till exempel VD, godkänner tillsammans med IT. |
| – | Ja till en jämförelse med färdiga avtalstjänster. | Se `docs/utredning-avtalstjanster.md`. |

Nytt besked 2026-12-13: alla anställda får se alla avtal. Förslaget till förenklad behörighetsmodell står i ADR-002 och väntar på A&P:s bekräftelse.

Antagande 5 och 6 är inte besvarade.

## Åtgärder

Före godkännande vid Grind 0:

1. [ ] A&P:s IT lämnar uppgift om befintliga licenser (antagande 5).
2. [ ] Räkna på licenskostnaden för ett tiotal användare med aktuella priser.
3. [ ] Skicka frågorna i `docs/utredning-avtalstjanster.md` till två eller tre leverantörer och jämför svaren.
4. [ ] A&P bekräftar uppdelningen mellan SharePoint och lokal server, och tolkningen av maskningskravet.

Före ADR-003:

5. [ ] Mät tid per registrerat avtal under Grind 1a och ta in svar på antagande 1, 3 och 6.
6. [ ] A&P:s IT kontrollerar inställningarna för flex routing och dataflytt mellan regioner. Det gäller även Copilot-stödd registrering och görs därför innan den används.
7. [ ] Kontrollera i Azure-portalen eller på Azures regionsida om Document Intelligence v4.0 med Read och Layout finns i Sweden Central. Microsoft Learn ger inte besked.
8. [ ] Skriv ADR-003 (inläsningsväg, språkmodell och driftsform).

Klart eller följdändring:

9. [x] ADR-002 (behörighetsmodell och fillagring) är skriven och väntar på godkännande.
10. [ ] Uppdatera arbetspaket 1.3 och öppen fråga B i `docs/etapp-plan.md` när detta ADR är godkänt: väljs B behövs ingen konvertering av DOCX till PDF.

## Ändringar i revisionen 2026-12-27

Revisionen bygger på en granskning av ADR:n mot A&P:s svar, övriga projektdokument och Microsofts dokumentation.

- Beslutet är delat i tre delar. Tidigare rekommenderades B i sin helhet, trots att A&P saknar Azure-prenumeration. Texten sa dessutom både att B föll utan Azure och att B stod kvar.
- Testbara beräkningar är struket som skäl för B, eftersom beräkningskoden körs i Dataverse.
- Volymen är vägd in, och villkor för beslut om inläsning är tillagda.
- SharePoint-listor, köpt avtalstjänst och Copilot-stödd registrering är tillagda som alternativ.
- A&P:s svar 2026-12-27 om användare, dataplacering, godkännare och marknadsjämförelse är införda, med avsnitt om licenser och maskning.
- Uppgifterna om region, AI-bearbetning, AI Builder-krediter och den förbyggda avtalsmodellens språk är verifierade. De var tidigare märkta **[Osäkert]**.

## Källor

Hämtade från Microsoft Learn 2026-12-11, om inget annat anges.

- Document Intelligence, filformat per modell: https://learn.microsoft.com/azure/ai-services/document-intelligence/prebuilt/read?view=doc-intel-4.0.0#input-requirements-v4
- Document Intelligence, anpassade modeller: https://learn.microsoft.com/azure/ai-services/document-intelligence/train/custom-neural?view=doc-intel-4.0.0#input-requirements
- Document Intelligence, data och integritet: https://learn.microsoft.com/azure/foundry/responsible-ai/document-intelligence/data-privacy-security
- Document Intelligence, lagringstid (FAQ): https://learn.microsoft.com/azure/ai-services/document-intelligence/faq?view=doc-intel-4.0.0#does-document-intelligence-store-my-data
- AI Builder-prompter, indata och begränsningar: https://learn.microsoft.com/microsoft-copilot-studio/add-inputs-prompt#limitations
- AI Builder dokumentbearbetning, krav och språk: https://learn.microsoft.com/ai-builder/form-processing-model-requirements
- AI Builder dokumentbearbetning, FAQ (krediter per sida, lösningsbegränsning): https://learn.microsoft.com/ai-builder/form-processing-faq
- Dataverse, säkerhetsmodell: https://learn.microsoft.com/power-platform/admin/wp-security-cds
- Dataverse, kolumnsäkerhet: https://learn.microsoft.com/power-platform/admin/field-level-security
- Power Platform, datalagring och makroregioner: https://learn.microsoft.com/power-platform/admin/security/data-storage och https://learn.microsoft.com/power-platform/admin/macro-regions
- Power Platform, datacenterregioner: https://learn.microsoft.com/power-platform/admin/new-datacenter-regions
- Power Automate, licensfrågor och Dataverse-kapacitet: https://learn.microsoft.com/power-platform/admin/power-automate-licensing/faqs
- Dataverse-kopplingen som premiumfunktion: https://learn.microsoft.com/power-platform/admin/view-license-consumption-power-automate

Tillagda eller kontrollerade på nytt vid revisionen, hämtade 2026-12-25 till 2026-12-27:

- Makroregioner och villkor för val av datacenterregion: https://learn.microsoft.com/power-platform/admin/macro-regions
- Var prompter bearbetas, dataflytt mellan regioner och flex routing: https://learn.microsoft.com/power-platform/admin/geographical-availability-copilot
- AI Builder, funktioner per region: https://learn.microsoft.com/ai-builder/availability-region
- AI Builder-krediter fasas ut: https://learn.microsoft.com/ai-builder/endofaibcredits
- Promptmodeller per region och automatiska modellbyten: https://learn.microsoft.com/microsoft-copilot-studio/prompt-model-availability
- Prompter, indata och begränsningar: https://learn.microsoft.com/microsoft-copilot-studio/add-inputs-prompt#limitations
- Power Apps, licenskrav för modellbaserade appar: https://learn.microsoft.com/power-platform/admin/powerapps-licensing-faq
- Power Platform, licensöversikt och rättigheter i Microsoft 365: https://learn.microsoft.com/power-platform/admin/pricing-billing-skus
- Power Automate, vem som behöver licens: https://learn.microsoft.com/power-platform/admin/power-automate-licensing/faqs
- Betalning efter användning via Azure: https://learn.microsoft.com/power-platform/admin/pay-as-you-go-overview
- Document Intelligence, språkstöd för förbyggda modeller: https://learn.microsoft.com/azure/ai-services/document-intelligence/language-support/prebuilt?view=doc-intel-4.0.0
