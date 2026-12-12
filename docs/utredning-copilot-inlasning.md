# Utredning: läsa in avtal med Microsoft 365 Copilot utan Azure

**Status:** Utredning, 2026-12-13. Inget beslut. Underlag till ADR-003.
**Fråga från A&P:** Kan företagets Copilot-licenser användas för att läsa in avtal, till exempel genom att avtalen läggs tillfälligt i en SharePoint-mapp som Copilot når och raderas efter inläsning? Är det ett sätt att starta utan Azure?

Markeringarna **[Verifierat]**, **[Bedömning]** och **[Osäkert]** används som i ADR-001. Verifierat betyder kontrollerat mot Microsofts dokumentation 2026-12-13. Dokumentet innehåller inga prisuppgifter.

## Kort svar

Ja, som stöd till en människa. Nej, som automatisk inläsning.

- **Det som ingår i licensen** är att en licensierad användare själv ber Copilot läsa ett avtal och föreslå värden. Det går att starta med utan Azure och utan extra kostnad.
- **Det som inte ingår** är att något läser mappen på egen hand när en fil dyker upp. Sådan automatik drar Copilot Credits, även när alla användare har Copilot-licens. **[Verifierat]**
- **Den tillfälliga mappen behövs inte för Copilots skull** och radering tar inte bort allt. Se avsnittet om mappen.

Förslaget är därför *Copilot-stödd registrering* som mellansteg fram till Grind 1b.

## Tre sätt att använda Copilot

| | A. Copilot-stödd registrering | B. Automatisk agent på en mapp | C. AI Builder-prompt i ett flöde |
|---|---|---|---|
| Hur | Handläggaren öppnar avtalet i Copilot, kör en färdig instruktion och får en lista med föreslagna värden, källutdrag och sidnummer. Värdena förs in i appen och godkänns som vanligt. | En agent i Copilot Studio startar när en fil läggs i mappen och skriver förslag till Dataverse. | Flödet F2 anropar en AI Builder-prompt med filen och skriver förslag till Dataverse. |
| Kräver Azure | Nej | Nej, om Copilot Credits köps som förbetalt paket. Ja, om de betalas löpande. **[Verifierat]** | Samma som B |
| Ingår i Copilot-licensen | Ja, när agenten körs av en inloggad licensierad användare med dennes identitet. **[Verifierat]** | **Nej.** Körningar som startas av en händelse drar Copilot Credits till ordinarie taxa. **[Verifierat]** | **Nej.** Kräver AI Builder-krediter eller Copilot Credits. AI Builder-krediter fasas ut från 1 november 2026. **[Verifierat]** |
| Vems behörighet | Användarens egen | Agentens eller byggarens. Se säkerhetsrisker. | Flödets tjänstekonto |
| Går att mäta mot facit | Bara för hand | Ja, med arbete | Ja, med arbete |
| Gränser | Se nedan | Se nedan | 50 sidor, 25 MB, 100 sekunder (ADR-001) |

## Fördelar med A

- **Ingen Azure-prenumeration och ingen ny licens.** A&P har redan licenserna.
- **Samma avtalsvillkor som resten av Microsoft 365.** Frågor och svar skyddas av samma åtaganden som e-post i Exchange och filer i SharePoint. De används inte för att träna modeller. **[Verifierat]**
- **Copilot följer användarens behörighet.** Den visar bara innehåll som användaren har minst läsrätt till. **[Verifierat]** Ingen ny tjänsteidentitet behöver säkras.
- **Människan är redan i loopen.** Den som kör Copilot är samma person som ska granska.
- **Läser både Word och PDF.**
- **Går att börja med direkt** och kräver ingen ombyggnad när extraktionstjänsten i ADR-001 kommer. Förslagen hamnar i samma tabeller.

## Nackdelar med A

- **Det är inte automatik.** Någon ska öppna varje avtal, köra instruktionen och föra över värdena. Med 100–150 avtal är det hanterbart, men det är arbete.
- **Träffsäkerheten kan inte mätas löpande.** Systemdesignen bygger på att extraktionen prövas mot `testdata/facit/` vid varje ändring. Med Copilot i chatten kan det bara göras för hand, och Microsoft kan byta modell utan att A&P märker det. **[Bedömning]**
- **Källutdrag kan inte kontrolleras maskinellt.** Extraktionstjänsten skulle förkasta varje förslag vars källutdrag inte finns ordagrant i texten. Den kontrollen finns inte här. Granskaren måste själv slå upp sidan. Det är den viktigaste skillnaden. **[Bedömning]**
- **Långa handlingar.** Microsoft anger att Copilot kan hänvisa till mycket långa dokument, men rekommenderar för agenter som läser SharePoint-filer högst cirka 36 000 tecken per fil, ungefär 15–20 sidor, för att hela innehållet ska hittas. **[Verifierat]** Ett ramavtal under LOU med förfrågan, anbud och kontrakt är längre än så.
- **Tabeller.** Microsoft skriver att Copilot för närvarande inte kan tolka tabeller och annan särskild formatering i SharePoint-innehåll som en agent hänvisar till. **[Verifierat]** Prislistor är ofta tabeller. Om begränsningen också gäller när användaren själv bifogar filen i chatten är **[Osäkert]**.
- **Skannade PDF:er.** Om och hur väl Copilot läser bild-PDF utan textlager är **[Osäkert]** och ska prövas med AP-TEST-005 och 013.
- **Ingen spårbarhet till modell och instruktion.** Fältet *Modell och promptversion* på Extraktionskörning kan bara fyllas med "Copilot" och datum.
- **Den som registrerar måste ha Copilot-licens.**

## Säkerhetsrisker

| Risk | Förklaring | Åtgärd |
|---|---|---|
| Avtalsinnehåll blir kvar i chatthistoriken | Fråga, svar och källhänvisningar sparas i användarens Exchange-brevlåda. **[Verifierat]** Att radera filen tar inte bort dem. | Bevarandepolicy för Copilot-interaktioner i Purview. Användaren kan själv radera sin historik. **[Verifierat]** |
| Personuppgifter ur CV-bilagor hamnar i historiken | Samma mekanism. | Kör bara på filer där kryssrutan *Bilagor är maskade* är satt. Tas med i DPIA. |
| Bearbetning utanför EU vid hög belastning | Trafik från EU stannar normalt inom EU Data Boundary. Microsoft beskriver ett undantag: vid toppbelastning kan frågor, svar och underlag bearbetas utanför EU för tenants som tillåter så kallad flex routing. Modeller från en av underleverantörerna är dessutom undantagna från EU Data Boundary. **[Verifierat]** | IT-ansvarig kontrollerar inställningarna för flex routing och för vilka modeller som är påslagna. Hur A&P:s tenant är inställd är **[Osäkert]**. |
| Instruktioner gömda i avtalstexten | Ett dokument från en motpart kan innehålla text som försöker styra Copilot. Microsoft har skydd, men det är inte en garanti. **[Verifierat]** att skyddet finns. | Värden är förslag tills en människa godkänt dem. Agenten får inga andra verktyg än att läsa filen och skriva förslag. |
| Påhittade värden och källutdrag | Se nackdelar. | Granskaren kontrollerar mot angiven sida. Stickprov mot facit vid införandet och därefter regelbundet. |
| Agent som kör med byggarens behörighet (gäller B) | En agent som startas av en händelse har ingen inloggad användare. Den måste köra med lagrade uppgifter, ofta byggarens. Då läser den med byggarens åtkomst. Microsoft har en inställning som förbjuder detta, och då fungerar inte händelsestyrda agenter alls. **[Verifierat]** | Välj inte B. ADR-002 kräver redan att agenter kör med användarens identitet. |
| Två ställen med avtalsfiler (gäller mappen) | Se nästa avsnitt. | |

## Den tillfälliga mappen

Förslaget var att lägga avtalen tillfälligt i en mapp som Copilot når och radera dem efter inläsning.

**Copilot behöver ingen särskild mapp.** Copilot läser det användaren själv får läsa. Ett avtal som ligger i avtalsbiblioteket kan användaren hänvisa till direkt.

**Det finns ändå ett skäl för mappen.** ADR-002 föreslår att avtalswebbplatsen döljs för organisationssökning och Copilot med Restricted Content Discovery, eftersom Copilot används i tenanten. Om en dold webbplats ändå går att hänvisa till med en direkt länk i Copilot är **[Osäkert]**. Om det inte går behövs en plats utanför den dolda webbplatsen.

**Radering tar inte bort allt:**

- En raderad fil ligger i papperskorgen i 93 dagar. Därefter finns säkerhetskopior i ytterligare 14 dagar. **[Verifierat]**
- Chatthistoriken med utdrag ur avtalet ligger kvar i användarens brevlåda. **[Verifierat]**
- Finns bevarandepolicyer i tenanten kan en kopia av en fil som Copilot hänvisat till sparas i ett dolt bevarandebibliotek. **[Verifierat]** att mekanismen finns. Om A&P har sådana policyer är **[Osäkert]**.

**Mappen blir ett andra ställe med avtalsfiler** och därmed en tredje behörighet att hålla i synk, utöver Dataverse och avtalsbiblioteken. Det är just det ADR-002 försöker undvika.

**Om mappen ändå används** ska den:

1. ligga i ett eget bibliotek med åtkomst bara för Handläggare och Godkännare,
2. aldrig ta emot avtal på nivå Begränsad, om inte åtkomsten begränsas till nivågruppen,
3. tömmas av ett flöde, inte för hand, och ingå i den nattliga avstämningen,
4. ha delning avstängd.

**Rekommendation:** pröva först om Copilot kan läsa filen där den ligger i avtalsbiblioteket. Använd mappen bara om det inte går.

## Rekommendation

1. **Inför alternativ A som mellansteg i Grind 1a.** Bygg en agent, eller en sparad instruktion, som ger samma fält som datamodellen: värde, källutdrag, sida. Agenten körs av användaren med användarens identitet.
2. **Låt i första steget människan föra in värdena.** Att agenten själv skriver förslag till Dataverse med användarens identitet är möjligt, men bör vänta tills kvaliteten är prövad. **[Bedömning]**
3. **Pröva på testdatan först.** Kör alla 20 syntetiska avtal och jämför för hand mot facit. Särskilt AP-TEST-005 och 013 (skannade), 006 (uppgift saknas), 003 (tillägg) och 009 (undantag i bilaga). Resultatet avgör om A är användbart.
4. **Välj inte B.** Det kostar krediter, kör utan inloggad användare och har samma kvalitetsproblem.
5. **Behåll extraktionstjänsten i ADR-001 som mål för Grind 1b.** Den ger mätbar kvalitet och kontrollerade källutdrag. A ersätter den inte, men gör att A&P kan börja utan Azure.
6. **Alternativ C** är vägen om A&P vill ha automatik utan Azure. Det kräver köp av Copilot Credits och har gränserna i ADR-001. Det bör i så fall jämföras med kostnaden för en liten Azure-tjänst.

## Att kontrollera innan beslut

- Vilken Copilot-licens A&P har, och att den omfattar agenter som läser organisationens filer.
- Inställningen för flex routing och vilka modeller som är påslagna i tenanten.
- Om Copilot kan hänvisa till en fil på en webbplats med Restricted Content Discovery.
- Hur Copilot hanterar skannade PDF:er och tabeller i bifogade filer.
- Vilken bevarandepolicy som gäller för Copilot-interaktioner i dag.

## Källor

Hämtade från Microsoft Learn 2026-12-13.

- Enterprise data protection: https://learn.microsoft.com/copilot/plan/enterprise-data-protection
- Data, integritet och säkerhet för Copilot (behörighet, lagring av interaktioner, EU Data Boundary): https://learn.microsoft.com/copilot/plan/microsoft-365-copilot-privacy
- Bearbetning utanför EU Data Boundary vid toppbelastning: https://learn.microsoft.com/privacy/eudb/eu-data-boundary-ongoing-partial-transfers
- Copilot Studio, taxa och vad som ingår för licensierade användare: https://learn.microsoft.com/microsoft-copilot-studio/requirements-messages-management#copilot-credits-billing-rates
- Copilot Studio, licensiering och vad Copilot-licensen omfattar: https://learn.microsoft.com/microsoft-copilot-studio/billing-licensing
- AI Builder, licensiering med Copilot Credits: https://learn.microsoft.com/ai-builder/message-management
- AI Builder-krediter fasas ut: https://learn.microsoft.com/ai-builder/endofaibcredits
- Filstorlek och tabeller i SharePoint-innehåll för agenter: https://learn.microsoft.com/plugins/optimize-content-retrieval
- Byggarens uppgifter i agenter och inverkan på händelsestyrda agenter: sökträff "Control maker-provided credentials for authentication", Microsoft Learn
- Papperskorg och säkerhetskopior i SharePoint: https://learn.microsoft.com/sharepoint/sharepoint-data-deletion
- Bevarande av filer som Copilot hänvisat till: https://learn.microsoft.com/purview/retention-policies-sharepoint#how-retention-works-with-cloud-attachments
