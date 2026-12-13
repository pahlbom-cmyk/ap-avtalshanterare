# ADR-002: Behörighetsmodell och fillagring

**Status:** Föreslagen (väntar på A&P:s godkännande vid Grind 0)
**Datum:** 2026-12-11
**Beslutsfattare:** Projektägare A&P, IT-/säkerhetsansvarig A&P
**Bygger på:** ADR-001 (alternativ B) och A&P:s svar 2026-12-11

Säkerhetsmarkeringarna **[Verifierat]**, **[Bedömning]** och **[Osäkert]** används som i ADR-001. Källor finns sist.

## Kontext

A&P kräver hög behörighet. Två beslut från A&P styr detta ADR:

- Avtalsfilerna ska ligga i SharePoint. Registret ligger i Dataverse (ADR-001).
- Systemadministratörer får se alla avtal.

De flesta avtal är offentlig handling, men inte alla. Personalavtal kan tillkomma senare (Grind 0b) och ska då vara hårdare skyddade.

Det grundläggande problemet är verifierat: **Dataverse-behörighet gäller inte för dokument i SharePoint.** Microsoft beskriver själva att användare som nekas en post i appen ofta ändå kan nå postens filer via SharePoint, sökning eller Copilot. **[Verifierat]** Två behörighetsmodeller måste alltså hållas i synk, och det ska gå att testa att de är det.

## Beslut (förslag)

1. **En källa för medlemskap.** Entra-säkerhetsgrupper är enda stället där det bestäms vem som får se vad. Samma grupp styr både Dataverse och SharePoint.
2. **Tre känslighetsnivåer**, där varje nivå har en egen Entra-grupp, ett eget Dataverse-team och ett eget SharePoint-bibliotek.
3. **Radnivåskydd genom ägarskap.** Varje avtal ägs av nivåns team. Användare har läsrätt på användarnivå och ser därmed bara avtal som ägs av team de tillhör.
4. **Behörighet i SharePoint sätts per bibliotek, inte per fil.**
5. **Egen dokumentkoppling** i stället för den inbyggda SharePoint-integrationen i Dataverse.
6. **Avstämning varje natt** som kontrollerar att varje fil ligger i det bibliotek som avtalets nivå kräver.

## Känslighetsnivåer

| Nivå | Avsedd för | Entra-grupp (arbetsnamn) | Vem är medlem |
|---|---|---|---|
| 1 Normal | Avtal som är offentlig handling | `AP-Avtal-Normal` | Alla som ska använda avtalshanteraren |
| 2 Begränsad | Avtal som inte är offentliga, till exempel med affärskänsliga villkor | `AP-Avtal-Begransad` | Utsedda personer, beslutas av A&P |
| 3 Strikt | Personalavtal. **Spärrad tills Grind 0b är passerad.** | `AP-Avtal-Strikt` | Beslutas vid Grind 0b |

Nivå 3 definieras nu så att datamodellen och testerna har plats för den, men inget team, bibliotek eller avtal skapas på nivå 3 i Etapp 1–3.

En medlem i nivå 2 ska också vara medlem i nivå 1. Grupperna är inte nästlade. Medlemskapet sätts uttryckligen per grupp så att det går att granska.

## Roller

Roller styr *vad* man får göra. Känslighetsnivån styr *vilka avtal* man får göra det på. Varje roll är en Entra-grupp kopplad till ett Dataverse-team med en säkerhetsroll.

| Roll | Får | Får inte |
|---|---|---|
| Läsare | Läsa avtal och godkända värden på sina nivåer | Ändra något |
| Handläggare | Registrera avtal, ladda upp filer, rätta föreslagna värden, hantera åtgärder | Godkänna värden, ändra känslighetsnivå |
| Godkännare | Allt Handläggare får, samt godkänna och avvisa föreslagna värden | Ändra känslighetsnivå |
| Avtalsadministratör | Ändra känslighetsnivå och ägare, hantera kategorier och indexserier, läsa granskningshändelser | Ändra eller radera granskningshändelser |
| Extraktionstjänst (tjänsteidentitet) | Läsa dokument den fått i uppdrag, skapa värden med status *föreslagen* | Godkänna, ändra godkända värden, läsa andra avtal |
| Flödeskonto (tjänsteidentitet) | Läsa godkända datum och åtgärder, skapa påminnelser och granskningshändelser | Läsa avtalstext, ändra avtalsdata |

## Så fungerar skyddet i Dataverse

**Grupp till team till roll.** Dataverse-team av typen Entra-gruppteam hämtar sina medlemmar från Entra-gruppen. Tas en användare bort ur gruppen förlorar den åtkomsten vid nästa inloggning. Gruppteam kan äga poster och ha säkerhetsroller. **[Verifierat]**

**Radnivå.** Tabellen Avtal är team-ägd. Säkerhetsrollerna ger läsrätt på användarnivå, med inställningen som låter medlemmar ärva teamets rättigheter. En användare ser då de avtal som ägs av team den tillhör, och inga andra. **[Bedömning]** – mönstret bygger på verifierade egenskaper men ska bevisas med testerna i arbetspaket 1.2 innan något annat byggs.

**Underliggande poster.** Versioner, datum, priser, villkor, dokument och åtgärder har en överordnad relation till Avtal med kaskad på tilldelning. Byter avtalet ägare följer underposterna med. En tabell kan bara ha en sådan kaskadrelation. **[Verifierat]** Därför pekar alla undertabeller direkt på Avtal (se `docs/datamodell.md`).

**Godkännandet skyddas på kolumnnivå.** Fälten status, granskad av och granskad tid har kolumnsäkerhet. Bara Godkännare får uppdatera dem. Kolumnsäkerhet kan hindra att ett fält sätts, inte bara att det visas. **[Verifierat]** Extraktionstjänsten kan alltså inte godkänna sina egna förslag, även om koden skulle försöka.

**Sökning.** Dataverse-sökning följer säkerhetsroller och kolumnsäkerhet. Användare ser bara träffar på poster de har åtkomst till. **[Verifierat]**

**Tre fällor som designen måste undvika:**

1. **Behörigheter är kumulativa.** Den bredaste rollen vinner. **[Verifierat]** Ingen roll utom Avtalsadministratör och systemadministratör får ha läsrätt på organisationsnivå för Avtal eller dess undertabeller. Det ska finnas ett test som läser ut rolldefinitionerna och fallerar om någon annan roll har det.
2. **Primärnamn läcker via uppslag.** Den som kan se en post med ett uppslagsfält ser den relaterade postens primärnamn, även utan åtkomst till den posten. **[Verifierat]** Avtalets primärnamn ska därför vara ett neutralt avtalsnummer, aldrig titel eller motpart.
3. **Systemadministratörer ser allt**, även kolumnskyddade fält. **[Verifierat]** A&P har godkänt detta. Antalet systemadministratörer i miljön ska hållas litet och ses över regelbundet.

## Så fungerar skyddet i SharePoint

**En egen webbplats för avtalshanteraren.** Inga andra dokument ligger där. Webbplatsen har inga medlemmar utöver de grupper som anges nedan.

**Ett bibliotek per känslighetsnivå.** Arv av behörighet bryts på biblioteksnivå. Biblioteket för nivå 1 ger åtkomst till `AP-Avtal-Normal`, biblioteket för nivå 2 till `AP-Avtal-Begransad`. Det ger två eller tre unika behörighetsomfång, långt under Microsofts rekommenderade gräns på 5 000 per bibliotek. **[Verifierat]** Behörighet sätts aldrig per fil eller mapp.

**Delning stängs av.** Varje delningslänk skapar ett eget behörighetsomfång och kringgår modellen. **[Verifierat]** att delning bryter arv. Hur delning stängs av för webbplatsen är **[Osäkert]** och ska verifieras i arbetspaket 1.2.

**Upptäckbarhet begränsas.** Även med rätt behörighet ska filerna nås via appen, inte via sökning. Två inställningar finns:
- Webbplatsen undantas från sökresultat. **[Verifierat]** att inställningen finns.
- Restricted Content Discovery hindrar att innehållet visas i organisationssökning och Copilot, utan att ändra behörigheter. **[Verifierat]** Vilken licens som krävs är **[Osäkert]**. Microsoft beskriver funktionen som en tillfällig åtgärd, så den får inte vara det enda skyddet.

Skyddet är alltså biblioteksbehörigheten. Begränsad upptäckbarhet är ett extra lager.

**Personalavtal (nivå 3)** bör ligga på en egen webbplats med Restricted Access Control, som nekar alla utanför en angiven grupp även om de fått åtkomst på annat sätt. **[Verifierat]** att funktionen finns. Beslutas vid Grind 0b.

## Dokumentkoppling

Den inbyggda SharePoint-integrationen i Dataverse används inte. Den lägger filer i en mappstruktur per tabell och post, och Microsofts eget referensmönster för den begränsar bara upptäckbarhet, inte åtkomst. **[Verifierat]** Det räcker inte för nivå 2.

I stället:

1. Användaren laddar upp filen i appen.
2. Ett flöde lägger filen i biblioteket för avtalets känslighetsnivå.
3. Tabellen Dokument i Dataverse sparar webbplats, bibliotek, filens id och en kontrollsumma.
4. Appen visar filen via länken. SharePoint kontrollerar användarens behörighet när filen öppnas.

**Byte av känslighetsnivå** görs bara av Avtalsadministratör och är en sammanhållen åtgärd: ägarteam byts i Dataverse, filerna flyttas till rätt bibliotek och en granskningshändelse skrivs. Misslyckas flytten ska avtalet stå kvar på den *högre* av de två nivåerna tills det är åtgärdat.

**Avstämning varje natt.** Ett flöde jämför varje dokuments faktiska bibliotek med det bibliotek avtalets nivå kräver, och kontrollerar att bibliotekens behörigheter är oförändrade. Avvikelser skrivs som granskningshändelser och larmar Avtalsadministratör. Utan avstämningen kan modellerna glida isär utan att någon märker det.

## Tjänsteidentiteter

Flöden kör med anslutningens identitet, inte slutanvändarens. Det är den största risken för att behörigheten kringgås. **[Bedömning]**

- **Uppladdningsflödet** behöver skrivrätt till alla bibliotek. Det tar bara emot filer från appen, väljer bibliotek utifrån avtalets nivå i Dataverse och aldrig utifrån indata från användaren.
- **Påminnelseflödet** läser bara godkända datum och åtgärder. Mottagaren är alltid åtgärdens ansvarige. Vid tilldelning kontrolleras att den ansvarige tillhör avtalets nivågrupp. Påminnelser för nivå 2 och 3 innehåller ingen avtalsinformation, bara en länk till appen.
- **Extraktionstjänsten** får en egen programanvändare i Dataverse med rollen ovan, och läsrätt i SharePoint bara till de bibliotek den ska tolka. Den får inte nivå 3.
- Inga hemligheter i flöden eller kod. Hanterade identiteter och Key Vault används (CLAUDE.md regel 6).

Copilot Studio-agenten i Etapp 3 ska köra med användarens egen identitet, aldrig med byggarens. Det beslutas i eget ADR före Etapp 3.

## Granskningslogg

| Vad | Var | Kommentar |
|---|---|---|
| Ändringar av poster (vem, när, före och efter) | Dataverse-granskning | Slås på per miljö och tabell. **[Verifierat]** |
| Läsningar av poster | Aktivitetsloggning till Microsoft Purview | Loggar skapa, läsa, uppdatera och radera. **[Verifierat]** Standardlagring är 180 dagar. **[Verifierat]** Listvyer och export loggas utan tillförlitliga post-id:n, så läsning via listor kan inte alltid spåras till enskilt avtal. **[Verifierat]** |
| Öppning av filer | SharePoint-granskning i Purview | **[Osäkert]** – ska verifieras |
| Affärshändelser: godkännande, avvisning, nivåbyte, avstämningsavvikelse | Tabellen Granskningshändelse | Endast tillägg. Ingen roll har ändrings- eller raderingsrätt. |

Acceptanskriteriet i arbetspaket 1.9, att alla läsningar av känsliga avtal loggas, kan alltså uppfyllas för enskilda poster men inte fullt ut för listvyer. A&P behöver ta ställning till om det räcker, och om 180 dagars lagring räcker.

## Alternativ som valts bort

| Alternativ | Varför inte |
|---|---|
| Filer i Dataverse (filkolumner) | En enda behörighetsmodell, vilket är säkrare. Valdes bort eftersom A&P vill ha filerna i SharePoint. Bör omprövas för nivå 3 vid Grind 0b. |
| Inbyggd SharePoint-integration med begränsad upptäckbarhet | Skyddar mot att hitta filer, inte mot att öppna dem. |
| Behörighet per fil eller mapp | Kräver automatik som bryter arv per avtal. Svårt att granska och förvalta. Microsoft avråder. **[Verifierat]** |
| En webbplats per känslighetsnivå | Starkare isolering men mer administration. Används bara för nivå 3. |
| Affärsenheter per nivå i Dataverse | Fungerar, men är tyngre att förvalta än team för en organisation av A&P:s storlek. **[Bedömning]** |

## Kvarvarande risker

| Risk | Åtgärd |
|---|---|
| Modellerna i Dataverse och SharePoint glider isär | Avstämning varje natt, larm, test i 1.2 |
| En roll får av misstag läsrätt på organisationsnivå | Automatiskt test som läser rolldefinitionerna |
| Tjänsteidentitet med för bred åtkomst | Snäva roller, nekandetester per identitet |
| Någon delar en fil direkt i SharePoint | Delning avstängd, avstämningen kontrollerar unika behörigheter |
| Källutdrag och primärnamn läcker innehåll | Neutralt primärnamn, källutdrag ägs av samma team som avtalet |
| Miljöadministratörer är för många | Lista och granska vid Grind 1 |
| Kopior i e-post och Teams ligger utanför modellen | Påminnelser utan avtalsinnehåll för nivå 2 och 3 |

## Krav på tester (arbetspaket 1.2)

Testerna skrivs först och ska fallera innan modellen är på plats (CLAUDE.md regel 2).

1. Användare utan grupp ser inga avtal, varken i listor, sökning eller via direkt id.
2. Användare i nivå 1 ser inte avtal på nivå 2: inte i listor, inte i sökning, inte som antal, inte via direkt id, och inte via underposter.
3. Direkt åtkomst via id till ett nekat avtal lämnar inte ut någon uppgift om avtalet utöver att id:t finns: inte nummer, titel, motpart eller nivå. (Omskrivet 2026-12-13 efter beslut av A&P. Ursprunglig lydelse: samma svar som för ett avtal som inte finns. Dataverse eget API svarar med olika felkoder i de två fallen, se `docs/testplan-behorighet.md`.)
4. Samma användare nekas filen i SharePoint via direkt länk och via SharePoint-sökning, och får inte fram avtalets innehåll via Microsoft 365 Copilot.
5. Extraktionstjänsten kan inte sätta status godkänd och inte läsa avtal den inte fått i uppdrag.
6. Flödeskontot kan inte läsa avtalstext.
7. Efter nivåbyte 1 till 2 förlorar en nivå 1-användare åtkomst till både post och fil.
8. Borttagen ur Entra-gruppen ger förlorad åtkomst vid nästa inloggning.
9. Ingen annan roll än Avtalsadministratör har läsrätt på organisationsnivå.
10. Ingen roll kan ändra eller radera en granskningshändelse.
11. Avstämningen upptäcker en fil som lagts i fel bibliotek.

## Frågor till A&P

| # | Fråga | Påverkar |
|---|---|---|
| 1 | Vilka personer eller funktioner ska tillhöra nivå 2? | Gruppmedlemskap |
| 2 | Vem är Avtalsadministratör, och vem godkänner medlemskap i grupperna? | Förvaltning |
| 3 | Används Microsoft 365 Copilot i tenanten, eller planeras det? | Krav på begränsad upptäckbarhet |
| 4 | Räcker 180 dagars lagring av läsloggar, och räcker loggning per post? | Arbetspaket 1.9, licens |
| 5 | Hur många systemadministratörer ska miljön ha? | Kvarvarande risk |
| 6 | Finns det i dag avtal som delats med externa parter via SharePoint? | Migrering, delning |
| 7 | Är A&P en verksamhet som lyder under offentlighetsprincipen? Det påverkar gallring, arkivering och utlämnande. | Datamodell, lagringstid |

### Svar från A&P 2026-12-12

| # | Svar | Konsekvens |
|---|---|---|
| 1 | **Bekräftat 2026-12-12.** Ansvariga arkitekter och ledningsgruppen ser alla avtal och tillhör både nivå 1 och nivå 2. Övriga medarbetare ser nivå Normal. | Två målgrupper: `AP-Avtal-Begransad` = ansvariga arkitekter + ledningsgrupp. `AP-Avtal-Normal` = alla medarbetare. |
| 2 | Avtalsadministratörer är VD, kontorschef och IT-ansvarig (preciserat 2026-12-12). | Gruppen `AP-Avtal-Administrator` har tre medlemmar, angivna som befattningar. Namn hålls utanför repot (CLAUDE.md regel 1). Tre personer löser behovet av ersättare. Om IT-ansvarig också är systemadministratör i miljön ser den personen redan allt, vilket A&P godkänt. |
| 3 | Ja, Microsoft 365 Copilot används. | Begränsad upptäckbarhet är ett krav, inte ett tillval. Test 4 utökas: en nekad användare ska inte kunna få fram avtalsinnehåll via Copilot. Licenskravet för Restricted Content Discovery måste verifieras före arbetspaket 1.2. |
| 7 | Nej, A&P lyder inte under offentlighetsprincipen. | Ingen skyldighet att lämna ut handlingar och inga arkivregler för allmänna handlingar. Lagringstid är A&P:s eget beslut, med hänsyn till bokföringsregler och preskription. Fältet Offentlig handling på Avtal anger att avtalet är offentligt hos motparten. |

Frågorna 4, 5 och 6 är inte besvarade.

## Nytt besked från A&P 2026-12-13: alla får se alla avtal

A&P har meddelat:

- Inga avtal som är konfidentiella eller hemliga för någon del av kontorets anställda kommer att hanteras i avtalshanteraren.
- Alla som har tillgång till A&P:s Microsoft 365-miljö får se alla avtal.
- Avtalen är i normalfallet offentlig handling hos motparten och går ofta att få ut via myndighetens diarium eller upphandlingstjänster, med samma maskning av personuppgifter som A&P gör.

Det ersätter svar 1 ovan. Nivå 2 Begränsad behövs inte.

**Förslag till ändring av detta ADR. Inte infört: väntar på A&P:s bekräftelse, eftersom det tar bort skydd som tidigare krävts.**

| Del | Förslag |
|---|---|
| Känslighetsnivåer | En nivå, Normal. Nivå 2 skapas inte: ingen grupp, inget team, inget bibliotek. Fältet Känslighetsnivå ligger kvar i datamodellen med ett värde, så att nivå 3 (personalavtal, Grind 0b) kan tillkomma utan ombyggnad. |
| Vem som ser avtal | Gruppen `AP-Avtal-Normal` med alla anställda. Avtal ägs fortsatt av nivåns team. Det kostar lite och gör att ett konto utanför gruppen inte ser något. |
| Roller | Oförändrat. Alla får läsa, men bara Handläggare får ändra, bara Godkännare får godkänna, bara Avtalsadministratör får administrera. |
| Kolumnskydd på godkännande, granskningshändelser som inte kan ändras, snäva tjänsteidentiteter | Oförändrat. De skyddar riktighet, inte sekretess (CLAUDE.md regel 3). |
| SharePoint | Ett bibliotek. Extern delning avstängd. |
| Nivåbyte (flöde F5) | Utgår. |
| Nattlig avstämning (flöde F6) | Förenklas till: bibliotekets behörigheter är oförändrade och ingen fil är delad externt. |
| Begränsad upptäckbarhet och Copilot | Inte längre ett krav. Alla anställda får se avtalen, så det är inget intrång om sökning eller Copilot visar dem. A&P avgör om det är önskvärt. |
| Påminnelser utan avtalsinnehåll | Utgår. Påminnelser får innehålla avtalets titel och motpart. |
| Tester i arbetspaket 1.2 | Krav 2, 4 och 7 samt nivådelen av påminnelsetesterna utgår. Kvar: konto utan grupp ser inget, roller, godkännande, tjänsteidentiteter, granskningshändelser, sessioner. |

**Det som inte ändras av beskedet:**

- Personuppgifter finns kvar i avtalen: kontaktpersoner, undertecknare, och CV i anbud tills de maskats. Bedömningen i `docs/dpia-start.md` gäller fortfarande, liksom maskningen av bilagor.
- "Offentlig hos motparten" gäller inte alla avtalstyper. Leverantörsavtal om programvara, telefoni och liknande är inte offentliga handlingar. A&P har ändå beslutat att alla anställda får se dem.
- Personalavtal är fortsatt utanför (CLAUDE.md regel 5).

**Frågor till A&P**

1. Bekräftar A&P förslaget ovan?
2. "Alla som har tillgång till Microsoft 365-miljön": gäller det också gästkonton och externa konton, till exempel underkonsulter som bjudits in till ett Teams-rum? Förslag: nej, bara anställda.
3. Ska avtalen kunna hittas via Microsoft 365-sökning och Copilot, eller bara via appen?

## Åtgärder

1. [ ] A&P besvarar frågorna 4–6. (Tolkningen av svar 1 bekräftades 2026-12-12.)
2. [ ] Verifiera punkterna märkta **[Osäkert]**: avstängning av delning, licenskrav för Restricted Content Discovery, loggning av filöppningar.
3. [ ] Bevisa radnivåmönstret med testerna ovan i en utvecklingsmiljö innan arbetspaket 1.1 byggs ut.
4. [ ] Ompröva fillagring för nivå 3 vid Grind 0b.

## Källor

Hämtade från Microsoft Learn 2026-12-11.

- SharePoint-dokument och Dataverse-behörighet, referensmönster: https://learn.microsoft.com/power-platform/architecture/reference-architectures/sharepoint-dataverse-security
- Entra-grupper för åtkomst i Dataverse, referensarkitektur: https://learn.microsoft.com/power-platform/architecture/reference-architectures/standardize-dataverse-access-control
- Gruppteam i Dataverse: https://learn.microsoft.com/power-platform/admin/manage-group-teams
- Ägarskapsbaserad säkerhet i Dataverse: https://learn.microsoft.com/power-platform/admin/wp-security-cds
- Kolumnsäkerhet: https://learn.microsoft.com/power-platform/admin/field-level-security
- Tabellrelationer, kaskad och primärnamn: https://learn.microsoft.com/power-apps/maker/data-platform/create-edit-entity-relationships
- Dataverse-sökning och säkerhet: https://learn.microsoft.com/power-apps/user/relevance-search-benefits
- Aktivitetsloggar för Dataverse i Purview: https://learn.microsoft.com/power-platform/admin/activity-logging-auditing/activity-logs-dataverse-model-driven-apps
- Granskning i Purview, lagringstid: https://learn.microsoft.com/purview/audit-solutions-overview
- Behörighetsomfång i SharePoint: https://learn.microsoft.com/sharepoint/manage-permission-scope
- Restricted Content Discovery: https://learn.microsoft.com/sharepoint/restricted-content-discovery
- Restricted Access Control: https://learn.microsoft.com/sharepoint/restricted-access-control
- Copilot och SharePoint-behörigheter: https://learn.microsoft.com/copilot/plan/architecture-data-protection-auditing
