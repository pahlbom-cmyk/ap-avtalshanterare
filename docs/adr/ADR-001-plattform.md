# ADR-001: Plattform för A&P:s avtalshanterare

**Status:** Föreslagen (väntar på A&P:s godkännande vid Grind 0)
**Datum:** 2026-12-11
**Beslutsfattare:** Projektägare A&P, IT-/säkerhetsansvarig A&P, dataskyddsombud (för avsnitten om dataplacering)

## Så läser du säkerhetsmarkeringarna

- **[Verifierat]** – kontrollerat mot Microsofts dokumentation 2026-12-11. Källa anges i avsnittet Källor.
- **[Bedömning]** – arkitektens slutsats utifrån verifierade fakta. Kan omprövas.
- **[Osäkert]** – inte verifierat. Får inte ligga till grund för beslut förrän det är kontrollerat.

Dokumentet innehåller inga prisuppgifter. Kostnad beskrivs som kostnadsdrivare. Aktuella priser måste hämtas från Microsofts prislistor och A&P:s licensavtal.

## Kontext

A&P vill ha en avtalshanterare i Microsoft 365 som samlar avtal, läser in dem med AI, bevakar datum och prisjusteringar (inklusive K21) och kräver så lite manuell administration som möjligt. Underlaget föreslår SharePoint, AI Builder/Azure AI, Power Automate, Copilot Studio, Power Apps och Outlook/Teams.

Krav som styr plattformsvalet:

1. **Hög behörighet.** Känsliga avtal får bara nås av behöriga. Kontrollen ska ligga på serversidan. Personalavtal ska kunna tillkomma senare med ännu snävare åtkomst (Grind 0b i etappplanen).
2. **Människa i loopen.** AI-extraherade värden är förslag tills en behörig användare godkänt dem.
3. **Testbar beräkningslogik.** Datum- och indexberäkningar ska ha tester med handräknade fall (CLAUDE.md regel 4).
4. **PDF och Word.** Avtal finns i båda formaten, sannolikt även som skannade PDF:er.
5. **Lite administration.** A&P ska kunna förvalta lösningen utan egen utvecklingsavdelning. **[Bedömning]** – A&P:s förvaltningsförmåga är inte bekräftad, se Antaganden.
6. **Dataplacering.** Avtalsdata ska ligga inom EU, helst Sverige. **[Osäkert]** – A&P:s faktiska krav är inte bekräftat.

Okända storheter som påverkar valet: antal avtal, antal användare, andel skannade dokument, befintliga licenser. De finns i listan över antaganden.

## Beslut (förslag)

**Alternativ B: Power Platform för register, gränssnitt, flöden och behörighet, kompletterat med Azure-tjänster för AI-inläsning och en kodbaserad beräkningsmodul.**

- Dataverse är källan till sanning för avtalsdata och behörighet.
- Power Apps (modellbaserad app) är användargränssnittet. Power Automate sköter påminnelser och godkännandeflöden.
- AI-inläsning sker i en Azure-tjänst (`services/extraction/`) som använder Azure AI Document Intelligence för textuttag och en språkmodell för strukturerad extraktion med källutdrag.
- Datum- och indexberäkningar ligger som ren, testad kod (`services/indexing/`), inte som formler utspridda i flöden.
- Copilot Studio införs först i Etapp 3 och omfattas inte av detta beslut.

Motivering finns under Avvägningar.

## Alternativ

### Alternativ A: Enbart Power Platform

Dataverse, Power Apps, Power Automate, AI Builder och Copilot Studio. Ingen egen kod utanför plattformen.

| Dimension | Bedömning |
|---|---|
| Komplexitet | Låg till medel |
| Kostnad | Licens per användare plus AI-förbrukning per sida/anrop |
| Skalbarhet | Räcker för ett konsultbolags avtalsvolym **[Bedömning]** |
| Förvaltning hos A&P | Bäst av de tre |

**Behörighetsmodell.** Dataverse har säkerhetsroller, affärsenheter, team och radnivååtkomst som kontrolleras på serversidan. Kolumnsäkerhet kan dölja enskilda fält, med maskering. Team kan kopplas till Entra-grupper. **[Verifierat]** Tre egenskaper måste designen ta hänsyn till:
- Behörigheter är kumulativa. Den bredaste rollen vinner, och en roll kan inte dölja något som en annan roll ger åtkomst till. **[Verifierat]**
- Systemadministratörer ser alltid allt, även kolumnskyddade fält. **[Verifierat]** För personalavtal betyder det att antalet administratörer i miljön är en del av behörighetsmodellen.
- Power Automate-flöden kör med anslutningens identitet, inte nödvändigtvis slutanvändarens. Ett flöde med ett brett servicekonto kan läsa mer än mottagaren får se. **[Bedömning]** – måste hanteras i ADR-002 och testas (arbetspaket 1.2 och 1.7).

**Dataplacering.** Power Platform-miljöer skapas i en vald geografi. Sverige finns som region, och makroregionen EU/EFTA omfattar Sverige. **[Verifierat]** Administratören väljer makroregion och plattformen tilldelar datacenterregion inom den. **[Verifierat]** Om A&P kan låsa en miljö till just Sverige är **[Osäkert]**. Var AI Builder-bearbetningen sker i förhållande till miljöns region är **[Osäkert]**.

**Kostnadsdrivare.** (1) Premiumlicens per användare, eftersom Dataverse-kopplingen räknas som premiumfunktion. **[Verifierat]** (2) AI-förbrukning: dokumentbearbetning debiteras per sida, även sidor utan data. **[Verifierat]** (3) Dataverse-lagring för databas och filer, som delas i en gemensam pool för hela tenanten. **[Verifierat]** Hur AI Builder-krediter förhåller sig till Copilot-krediter i aktuell licensmodell är **[Osäkert]**.

**Driftbarhet.** Allt levereras som en Power Platform-lösning (ALM via lösningsexport). Säkerhetsroller och kolumnprofiler följer med lösningen, men affärsenheter, team och användartilldelning måste sättas upp per miljö. **[Verifierat]** AI Builder-modeller kan för närvarande inte skapas inne i en lösning. **[Verifierat]** Enhetstester av logik i flöden och Power Fx är svaga jämfört med vanlig kod. **[Bedömning]**

**Word-filer.** Två vägar finns i AI Builder:
- *Dokumentbearbetning (tränad modell):* PDF, JPG, PNG. Inte Word. Högst 20 MB. Stöder svenska för generella dokument. Fält som delas över sidbrytning stöds inte. **[Verifierat]**
- *Prompt med dokumentinmatning:* PDF, PNG, JPG. Word stöds om kodtolken är påslagen i promptinställningarna. Högst 50 sidor, 25 MB totalt, 100 sekunders bearbetningstid. Microsoft varnar för ofullständig extraktion ur stora dokument. Funktion för mänsklig granskning finns. **[Verifierat]**

Annars krävs konvertering till PDF i ett flödessteg. Vilken konverteringsväg som är stödd och tillförlitlig är **[Osäkert]**.

**Fördelar**
- Minst att förvalta. Ingen Azure-drift.
- Behörighet, granskningslogg och godkännandeflöden finns i plattformen.
- Snabbast till en första fungerande version.

**Nackdelar**
- 50-sidorsgränsen och tidsgränsen på 100 sekunder kan slå mot ramavtal med bilagor.
- Svårt att uppfylla kravet på handräknade tester för datum- och indexlogik om logiken ligger i flöden.
- Extraktionskvaliteten går inte att mäta mot facit lika enkelt som i kod.
- AI-modeller ligger utanför lösningspaketeringen.

**Osäkert**
- Träffsäkerhet på svenska avtal, särskilt indexklausuler.
- Regionlåsning till Sverige och var AI-bearbetningen sker.
- Aktuell kreditmodell och kostnad per sida.

### Alternativ B: Power Platform + Azure-tjänster för AI-inläsning (rekommenderas)

Som A för register, gränssnitt, flöden och behörighet. AI-inläsningen och beräkningarna flyttas till kod i Azure som Power Automate anropar.

| Dimension | Bedömning |
|---|---|
| Komplexitet | Medel |
| Kostnad | Som A för licenser. AI-förbrukning per sida och per modellanrop i Azure. Liten driftkostnad för funktionstjänsten. |
| Skalbarhet | God |
| Förvaltning hos A&P | Kräver någon som kan förvalta en liten Azure-tjänst, internt eller via partner |

**Behörighetsmodell.** Samma Dataverse-modell som A för allt användare ser. Tillkommer: extraktionstjänsten behöver en egen identitet (hanterad identitet) med snäv åtkomst. Den ska bara kunna läsa det dokument den fått i uppdrag att tolka och skriva *föreslagna* värden. Den ska inte kunna godkänna. **[Bedömning]** Detta är en extra åtkomstväg som måste ha egna nekandetester enligt CLAUDE.md regel 2.

**Dataplacering.** Document Intelligence bearbetar data i den region där resursen skapats. Indata och resultat lagras tillfälligt i samma region och raderas efter 24 timmar, eller tidigare via API. Kundens data är logiskt isolerad. **[Verifierat]** A&P väljer alltså själv region för extraktionen, vilket ger bättre kontroll än A. Vilka modeller och API-versioner som finns i Sweden Central är **[Osäkert]** och ska kontrolleras innan regionen låses. Dataplacering för språkmodellen beror på vilken modell och driftsform som väljs, och avgörs i ett eget ADR.

**Kostnadsdrivare.** Licenser som A. Därutöver: sidor genom Document Intelligence, modellanrop (tokens) för strukturerad extraktion, och drift av funktionstjänsten. Omläsning av samma avtal vid förbättrad extraktion kostar igen, så resultat bör sparas. **[Bedömning]**

**Driftbarhet.** Två leveransspår: Power Platform-lösningen och Azure-tjänsten. Det kräver CI/CD för båda, övervakning och hemlighetshantering (Key Vault, enligt CLAUDE.md regel 6). I gengäld blir extraktionen och beräkningarna vanlig kod som kan testas automatiskt mot `testdata/facit`, och träffsäkerheten kan mätas och följas över tid. **[Bedömning]**

**Word-filer.** Document Intelligence-modellerna Read och Layout tar DOCX direkt. Förbyggda modeller (inklusive avtalsmodellen) och anpassade extraktionsmodeller tar bara PDF och bild. **[Verifierat]** Upplägget blir därför: Layout/Read för textuttag ur både PDF och Word, sedan strukturerad extraktion med språkmodell på den uttagna texten. Ingen konvertering behövs. PDF/TIFF upp till 2 000 sidor och 500 MB på betald nivå. **[Verifierat]** Om den förbyggda avtalsmodellen stöder svenska är **[Osäkert]**. Förslaget bygger inte på den.

**Fördelar**
- Uppfyller testkravet för datum- och indexlogik. Beräkningar blir rena funktioner med handräknade testfall.
- Word hanteras utan konvertering. Inga 50-sidors- eller 100-sekundersgränser.
- A&P styr själv region för AI-bearbetningen.
- Extraktionen kan bytas ut eller förbättras utan att röra register och gränssnitt.
- Behåller plattformens styrkor: behörighet, godkännande, påminnelser.

**Nackdelar**
- Två leveransspår och en Azure-prenumeration att förvalta.
- En extra tjänsteidentitet att säkra och testa.
- Mer att bygga i Etapp 1 än i A.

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

## Avvägningar

**Behörighet väger tyngst.** Kunden kräver hög behörighet. Dataverse ger en beprövad serversidesmodell i både A och B. I C måste den byggas. Det talar mot C, om inte A&P har krav som Dataverse inte kan uppfylla, till exempel att inte ens systemadministratörer får se personalavtal. Den frågan avgör Grind 0b och bör besvaras i ADR-002.

**A mot B handlar om testbarhet och gränser, inte om funktion.** A klarar sannolikt en första version. Tre saker talar för B:
1. Indexberäkningarna i Etapp 2 styr fakturerade priser. Fel där kostar pengar, och kravet på handräknade tester är svårt att uppfylla med logik i flöden.
2. Gränserna i AI Builder-prompter (50 sidor, 100 sekunder) träffar just de långa ramavtal som är viktigast.
3. Träffsäkerheten måste kunna mätas mot facit innan A&P litar på förslagen. Det är enkelt i kod och omständligt i AI Builder.

**Kostnaden för B är förvaltning.** B kräver en Azure-prenumeration och någon som äger tjänsten. Om A&P inte kan eller vill det faller B, och då är A rätt val med de begränsningar som beskrivs ovan.

**Stegvis väg.** B kan börja nära A: register, behörighet, flöden och dashboard byggs i Power Platform oavsett. Skillnaden ligger i var extraktion och beräkning hamnar. Om A&P vill minska risken kan arbetspaket 1.1, 1.2 och 1.5 genomföras innan Azure-delen beslutas slutligt. **[Bedömning]**

**En risk gäller alla tre: var filerna ligger.** Underlaget föreslår SharePoint som avtalsarkiv. SharePoint har en egen behörighetsmodell som är skild från Dataverse. Med avtalsfilerna i SharePoint och registret i Dataverse finns två behörighetsmodeller som måste hållas i synk, och en användare som nekas i appen kan ändå hitta filen via SharePoint-sökning eller Microsoft 365 Copilot. Detta ADR tar inte ställning, men ADR-002 måste välja en av två vägar: filer i Dataverse (en behörighetsmodell, men lagringskostnad), eller filer i SharePoint med behörighet som styrs från samma Entra-grupper och testas separat. **[Bedömning]**

## Konsekvenser

Om B väljs:

- **Enklare:** testning av extraktion och beräkning, Word-hantering, regionkontroll för AI, utbyte av AI-komponent.
- **Svårare:** två leveransspår, en extra tjänsteidentitet, krav på Azure-förvaltning.
- **Måste omprövas:** val av språkmodell (eget ADR före arbetspaket 1.3), fillagring och behörighetsmodell (ADR-002), samt om personalavtal kräver hårdare isolering än Dataverse ger (Grind 0b).
- **Påverkar repot:** strukturen i CLAUDE.md (`solution/`, `services/extraction/`, `services/indexing/`) gäller. Vid val av A utgår `services/` och CLAUDE.md regel 4 måste få en annan lösning.

## Antaganden som A&P måste bekräfta

| # | Antagande | Påverkar |
|---|---|---|
| 1 | A&P har, eller kan skaffa, en Azure-prenumeration och någon (intern eller partner) som förvaltar en liten tjänst där. | Avgör B mot A |
| 2 | Avtalsdata ska ligga inom EU. Krav på just Sverige? | Regionval, miljöuppsättning |
| 3 | Ungefärligt antal avtal i dag, tillkommande per år, och typiskt sidantal. Finns avtal över 50 sidor? | AI-kostnad, A:s gränser |
| 4 | Antal användare, och hur många som ska kunna godkänna extraherade värden. | Licenskostnad, roller |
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
| 1 (uppdaterat 2026-12-12) | Ingen Azure-prenumeration nu, kanske senare. | Arbetspaket 1.3 skjuts upp. Övriga arbetspaket i Etapp 1 byggs utan Azure, se `docs/systemdesign.md`. Rekommendationen om alternativ B står kvar för den dag inläsningen ska byggas. |
| 7 | Ja, systemadministratörer får se alla avtal. | Dataverse-modellen räcker för Etapp 1–3. Alternativ C behövs inte av behörighetsskäl. Om svaret även gäller framtida personalavtal bekräftas vid Grind 0b. |
| 8 | SharePoint är godkänt som fillagring. | ADR-002 ska utgå från filer i SharePoint och registret i Dataverse. Behörigheten ska styras från samma Entra-grupper på båda ställen och testas separat, inklusive sökning. Microsoft 365 Copilot används i tenanten (svar 2026-12-12), se ADR-002. |
| 10 | Ja. I stort sett alla avtal är offentlig handling, och inga sekretessavtal hindrar. | Avtalstext får skickas till en språkmodell i Azure inom EU. De avtal som inte är offentliga behöver en känslighetsmarkering i datamodellen. |

Antagande 3 (delvis, 2026-12-13): cirka 100–150 avtal med två till nio års löptid. Sidantal är inte besvarat.

Antagande 2, 4–6 och 9 är inte besvarade.

## Åtgärder

1. [ ] A&P besvarar antagandena 1–10. Nummer 1, 7, 8 och 10 är blockerande.
2. [ ] Verifiera de punkter som är märkta **[Osäkert]**: regionlåsning för Power Platform-miljö, var AI Builder bearbetar data, modelltillgång i Sweden Central, aktuell kreditmodell.
3. [ ] Skriv ADR-002 (behörighetsmodell och fillagring) med hotbild.
4. [ ] Skriv ADR-003 (val av språkmodell och driftsform för extraktionen) före arbetspaket 1.3.
5. [ ] Hämta aktuella priser från Microsofts prislistor och räkna på A&P:s volym när antagande 3–5 är besvarade.
6. [ ] Uppdatera öppen fråga B i `docs/etapp-plan.md` när detta ADR är godkänt: Word hanteras via textuttag med Layout/Read, ingen konvertering.

## Källor

Hämtade från Microsoft Learn 2026-12-11.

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
