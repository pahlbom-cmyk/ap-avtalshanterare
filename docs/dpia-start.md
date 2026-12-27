# Konsekvensbedömning avseende dataskydd (DPIA) – start

**Status:** Påbörjad 2026-12-13. Inte färdig och inte godkänd.
**Arbetspaket:** 0.6 i `docs/etapp-plan.md`.
**Omfattning:** Etapp 1 fram till Grind 1a, samt Copilot-stödd registrering. Personalavtal ingår inte.

## Så ska dokumentet läsas

Det här är ett underlag från leverantören av systemet. Det beskriver vilka personuppgifter systemet behandlar, var de finns och vilka risker vi ser. Det är inte en juridisk bedömning.

- A&P är personuppgiftsansvarig och fattar besluten.
- Rättslig grund, lagringstider och bedömningen av om en fullständig DPIA krävs ska avgöras av A&P tillsammans med dataskyddsombud eller jurist.
- Påståenden om lagkrav är märkta **[Ska bekräftas]**. De är skrivna efter bästa förmåga men är inte kontrollerade mot lagtext eller Integritetsskyddsmyndighetens vägledning i det här arbetet.
- Fält märkta **[A&P]** ska fyllas i av A&P.

## 1. Behövs en DPIA?

En DPIA är obligatorisk när en behandling sannolikt leder till hög risk för enskildas rättigheter och friheter (GDPR artikel 35). **[Ska bekräftas]**

**Vår bedömning för Etapp 1:** troligen inte obligatorisk. Systemet behandlar affärsavtal mellan organisationer. Personuppgifterna är få och hör till yrkesrollen. Det finns ingen profilering och inga automatiska beslut om enskilda.

Tre saker talar ändå för att göra bedömningen skriftligt:

| Omständighet | Varför den spelar roll |
|---|---|
| Anbud med CV-bilagor lagras | Uppgifter om anställdas utbildning och yrkeshistorik, även om namn och foto maskas. |
| Läsningar loggas per användare | Loggen visar vad enskilda medarbetare har öppnat. Det kan uppfattas som övervakning av anställda. |
| AI används för att läsa avtalen | Ny teknik är ett av de kriterier som tillsynsmyndigheterna väger in. **[Ska bekräftas]** |

**Rekommendation:** A&P dokumenterar ett beslut om att en fullständig DPIA inte krävs för Etapp 1, med det här dokumentet som underlag, eller genomför en fullständig DPIA. Personalavtal (Grind 0b) kräver en egen DPIA oavsett.

**Beslut A&P 2026-12-13:** En fullständig DPIA krävs inte för Etapp 1. En dokumenterad bedömning räcker. Det här dokumentet är underlaget och ska hållas aktuellt. Personalavtal kräver fortfarande en egen DPIA före Grind 0b.

## 2. Beskrivning av behandlingen

| | |
|---|---|
| Personuppgiftsansvarig | A&P **[A&P: juridiskt namn och organisationsnummer]** |
| Kontaktperson för dataskydd | Projektägaren hos A&P ansvarar för dataskyddsfrågor i projektet (svar 2026-12-13). A&P har ett dataskyddsombud. Namn hålls utanför repot. |
| Ändamål | Hålla ordning på A&P:s avtal, bevaka frister och prisjusteringar, och kunna visa vem som har registrerat och godkänt uppgifter. |
| Registrerade | A&P:s medarbetare. Företrädare och kontaktpersoner hos motparter. Konsulter hos A&P och underkonsulter som nämns i avtal och anbud. Innehavare av enskild firma som är motpart. |
| Antal registrerade | Uppskattning: A&P:s medarbetare, plus ett fåtal personer per avtal i cirka 100–150 avtal. **[A&P bekräftar]** |
| System | Microsoft Dataverse, SharePoint, Power Automate, Outlook, Teams, Microsoft 365 Copilot. Azure tillkommer vid Grind 1b. |
| Personuppgiftsbiträden | Microsoft. Leverantören av systemet, om den får åtkomst till miljöer med riktiga uppgifter. Se avsnitt 6. |

## 3. Vilka personuppgifter, och var

| # | Uppgift | Vem den rör | Var den finns | Varför den behövs | Kan den undvikas |
|---|---|---|---|---|---|
| 1 | Namn och e-post för ansvarig, granskare, uppladdare, mottagare av påminnelse | Medarbetare | Dataverse, som hänvisning till användarkontot | Bevakning kräver en ansvarig. Godkännande kräver spårbarhet. | Nej |
| 2 | Vem som har läst, ändrat och godkänt | Medarbetare | Dataverse-granskning, Purview, tabellen Granskningshändelse | Krav på hög behörighet och spårbarhet | Delvis. Omfattning och lagringstid kan begränsas. |
| 3 | Namn på undertecknare och kontaktpersoner | Motpartens och A&P:s företrädare | I avtalsfilerna i SharePoint. Inte i registret. | Följer med avtalet som handling | Nej, om avtalet ska arkiveras i original |
| 4 | CV-bilagor till anbud, med namn, foto och referenspersoner maskade | A&P:s konsulter, underkonsulters konsulter | I anbudsfilen i SharePoint | A&P vill kunna verifiera hur en roll uppfylls | Ja. Beslut av A&P 2026-12-13 att ta med dem i maskad form. |
| 5 | Priser som i undantagsfall anges för en namngiven person | Konsulter | Filen. I registret bara rollnamn och markeringen *Personbundet*. | Prisbevakning | Namnet lagras inte i registret |
| 6 | Organisationsnummer som är personnummer | Innehavare av enskild firma | Dataverse (Part), filen | Identifiera motparten | Öppen fråga, se avsnitt 9 |
| 7 | Personnamn som råkar hamna i fritext eller källutdrag | Vem som helst som nämns i ett avtal | Dataverse | Inget behov | Ja. Maskering till `[namn]`, hjälptext, granskning vid Grind 1. |
| 8 | Påminnelser | Medarbetare som mottagare. För nivå Normal kan avtalsuppgifter ingå. | Outlook, Teams | Bevakning | Innehållet begränsas för nivå Begränsad |
| 9 | Frågor och svar i Copilot vid registrering | Den som frågar. Personer som nämns i avtalet. | Användarens brevlåda i Exchange | Följer av hur Copilot fungerar | Bara genom att inte använda Copilot. Lagringstiden kan styras. |

**Uppgifter som inte behandlas:** inga särskilda kategorier av personuppgifter (hälsa, facklig tillhörighet med mera) är avsedda att förekomma. Inga lönevillkor. Inga personalavtal. Motpartens kontaktpersoner lagras inte i registret.

**Om maskade CV.** En maskad CV saknar namn och foto, men utbildning, arbetsgivare och uppdrag kan ändå peka ut en person, särskilt för kollegor. Maskade CV bör därför behandlas som personuppgifter. **[Ska bekräftas]** Maskningen minskar risken men tar inte bort den.

## 4. Rättslig grund

Förslag till A&P. Varje rad ska bekräftas av dataskyddsombud eller jurist.

| Behandling | Föreslagen grund | Kommentar |
|---|---|---|
| Medarbetares uppgifter som ansvarig, granskare och mottagare (1) | Berättigat intresse, artikel 6.1 f | Nödvändigt för att sköta avtalen. Litet intrång. |
| Loggning av läsning och ändring (2) | Berättigat intresse, och skyldigheten att skydda uppgifter enligt artikel 32 | Kräver en dokumenterad intresseavvägning. Medarbetarna ska informeras. Loggen får inte användas för annat än säkerhet och spårbarhet. |
| Företrädare och kontaktpersoner i avtalsfiler (3) | Berättigat intresse | Avtalsgrunden, artikel 6.1 b, gäller bara när den registrerade själv är part. |
| Maskade CV i anbud (4) | Berättigat intresse | Intresseavvägning krävs. Väg in att uppgifterna lämnats för ett visst anbud och nu sparas längre och är åtkomliga för alla medarbetare. |
| Enskild firma som motpart (6) | Avtal, artikel 6.1 b | Personnummer får bara behandlas när det är klart motiverat. **[Ska bekräftas]** |
| Bevarande av avtal som räkenskapsinformation | Rättslig förpliktelse, artikel 6.1 c | Gäller de avtal som är räkenskapsinformation. **[Ska bekräftas]** |

Samtycke föreslås inte som grund. Anställda står i beroendeställning till arbetsgivaren, och samtycke kan återkallas.

## 5. Dataflöden

| Flöde | Från | Till | Innehåll | Plats |
|---|---|---|---|---|
| Registrering | Användare | Dataverse | Avtalsuppgifter, hänvisning till användare | Power Platform-miljö i vald region. Miljön kan låsas till Sverige bara med tillägget Advanced Data Residency, annars väljer plattformen region inom EU/EFTA (ADR-001). |
| Filuppladdning | Användare | Dataverse tillfälligt, sedan SharePoint | Avtalsfil, eventuellt med maskade CV | A&P:s Microsoft 365-tenant |
| Påminnelse | Flöde | Outlook, Teams | Mottagare, åtgärd, för nivå Normal även avtalsuppgifter | Tenanten |
| Loggning | Dataverse, SharePoint | Purview | Användare, tidpunkt, vad som lästs | Tenanten. 180 dagars standardlagring (ADR-002). |
| Copilot-stödd registrering | Användare | Copilot | Hela avtalsfilen som underlag, fråga och svar | Inom EU Data Boundary. Undantag vid toppbelastning om tenanten tillåter flex routing, se `docs/utredning-copilot-inlasning.md`. |
| AI-inläsning (Grind 1b, inte beslutad) | Extraktionstjänst | Document Intelligence, språkmodell | Avtalstext | Azure-region som A&P väljer. Språkmodellen avgörs i ADR-003. |

Inga uppgifter lämnas ut till andra mottagare. Inga uppgifter om riktiga personer finns i källkodsrepot.

## 6. Biträden och överföring utanför EU

| Fråga | Läge |
|---|---|
| Microsoft som biträde | Regleras av Microsofts dataskyddsavtal, som gäller för A&P:s befintliga Microsoft 365. **[A&P bekräftar att avtalet finns och omfattar Power Platform och Copilot]** |
| Överföring till tredjeland | Microsoft anger att trafik från EU-kunder stannar inom EU Data Boundary, med angivna undantag. Vilka undantag som gäller A&P:s tenant är inte kontrollerat. **[A&P: IT-ansvarig]** |
| Krav från A&P 2026-12-27 | Bearbetning inom EU godtas. USA godtas bara om personuppgifter är maskade och stannar i A&P:s egen miljö. Tolkning och följder står i ADR-001. Dataskyddsombudet bör pröva en eventuell överföring till USA. |
| Omaskade original på lokal server | Föreslås i ADR-001. Registret lagrar bara ett neutralt nummer. A&P ansvarar för behörighet, säkerhetskopiering och gallring på servern. Väntar på A&P:s bekräftelse. |
| Leverantören av systemet | Om leverantören får åtkomst till test- eller produktionsmiljö med riktiga uppgifter är den biträde, och ett biträdesavtal krävs. **[Ska bekräftas]** Utveckling sker i dag bara med syntetisk data. |
| Utvecklingsverktyg | Riktiga avtal får inte laddas upp till utvecklingsverktyg eller AI-tjänster utanför A&P:s tenant utan eget beslut. Regeln finns i `CLAUDE.md`. |

## 7. Lagringstid

Inte beslutad. Modellen har i dag ingen gallring: avtal avslutas och värden ersätts, men ingenting raderas (`docs/datamodell.md`, regel 5).

| Uppgift | Förslag | Kommentar |
|---|---|---|
| Avtal och registeruppgifter | Avtalstiden plus en beslutad tid efter avtalsslut | Bokföringsregler och preskriptionstider bör styra. Ofta nämns sju respektive tio år. **[Ska bekräftas]** |
| Anbud med maskade CV | Kortare än avtalet, om möjligt | CV behövs för att verifiera rollen under avtalstiden. Skälet att spara dem efter avtalsslut är svagare. |
| Läsloggar | 180 dagar, om A&P inte har skäl för längre | Fråga 4 i ADR-002 är obesvarad. |
| Granskningshändelser | Samma tid som avtalet | Visar vem som godkänt värden som styrt priser. |
| Copilot-historik | Så kort som bevarandepolicyn tillåter | Innehåller utdrag ur avtal i enskilda brevlådor. |
| Påminnelser i e-post och Teams | Följer A&P:s vanliga policy | Ligger utanför systemets kontroll. |

**Beslut [A&P]:** _______

## 8. De registrerades rättigheter

| Rättighet | Hur den kan tillgodoses | Brist i dag |
|---|---|---|
| Information | Medarbetare informeras om systemet och om loggningen. Motparters företrädare informeras genom A&P:s integritetsinformation. | Text saknas. **[A&P]** |
| Tillgång (registerutdrag) | Sökning på användare i Dataverse. Innehållssökning i SharePoint efter namn i filer. | Maskade CV går inte att hitta på namn. A&P behöver kunna säga vilka anbud en person förekommer i, vilket i dag bara framgår av anbudets omaskade original utanför systemet. |
| Rättelse | Värden rättas genom ny rad. Den gamla ligger kvar som historik. | Felaktiga personuppgifter i fritext måste kunna tas bort helt, inte bara ersättas. Rutin saknas. |
| Radering | Ingen funktion i Etapp 1. | Kräver beslutad gallring, se avsnitt 7. |
| Invändning | Prövas av A&P. | Rutin saknas. **[A&P]** |

## 9. Risker

Sannolikhet och konsekvens är leverantörens första bedömning. A&P ska göra sin egen.

| # | Risk för den registrerade | Sannolikhet | Konsekvens | Åtgärd | Kvarstår |
|---|---|---|---|---|---|
| 1 | Obehörig läser avtal eller bilagor | Låg | Medel | Behörighetsmodell i ADR-002 med tester, nattlig avstämning | Systemadministratörer ser allt, vilket A&P har godkänt |
| 2 | Omaskad CV laddas upp av misstag | Medel | Medel | Kryssruta *Bilagor är maskade*, rutin, extraktionen läser inte omarkerade dokument | Systemet kan inte kontrollera att maskningen är gjord |
| 3 | Maskad CV går att knyta till en person | Hög för kollegor | Låg | Maskning. Begränsad lagringstid. | Ja. Alla medarbetare har åtkomst på nivå Normal, enligt A&P:s beslut. |
| 4 | Personnamn hamnar i fritext eller källutdrag | Medel | Låg | Maskering till `[namn]`, hjälptext, granskning | Manuellt inskriven text kan inte kontrolleras |
| 5 | Loggar används för att övervaka medarbetare | Låg | Medel | Bara Avtalsadministratör läser loggen. Ändamålet skrivs ned. Medarbetare informeras. | Beror på A&P:s interna regler |
| 6 | Avtalsinnehåll och personuppgifter blir kvar i Copilot-historik | Hög | Låg | Bevarandepolicy. Bara maskade filer körs i Copilot. | Historiken finns under bevarandetiden |
| 7 | Bearbetning utanför EU | Okänd | Låg till medel | IT-ansvarig kontrollerar inställningarna | Tills kontrollen är gjord |
| 8 | Påminnelse med avtalsuppgifter når fel person | Låg | Låg | Mottagaren kontrolleras mot nivågruppen. Nivå Begränsad får bara en länk. | Vidarebefordrad e-post ligger utanför systemet |
| 9 | Personnummer för enskild firma sprids | Låg | Medel | Fältet kan kolumnskyddas eller utelämnas | Öppen fråga 3 i datamodellen |
| 10 | AI föreslår fel uppgift som godkänns | Medel | Låg för den registrerade, högre för A&P | Människa godkänner, källutdrag visas | Granskarens noggrannhet |
| 11 | Uppgifter sparas längre än nödvändigt | Hög utan beslut | Låg till medel | Beslut om lagringstid och gallring | Tills beslutet är fattat |
| 12 | Riktiga uppgifter hamnar i utvecklingsmiljö eller repo | Låg | Medel | Regel 1 i `CLAUDE.md`, bara syntetisk testdata, kontroll i testdataverktyget | Mänskligt misstag |

## 10. Nödvändighet och proportionalitet

- **Ändamålet är avgränsat.** Avtalsförvaltning. Uppgifterna används inte för att bedöma personer.
- **Dataminimering är inbyggd.** Registret lagrar organisationer och roller, inte personer. Motpartens kontaktpersoner och vem som har en roll lagras inte.
- **Ett avsteg från minimeringen finns:** CV-bilagorna. De behövs enligt A&P för att verifiera hur en roll uppfylls. Det bör vägas mot alternativet att bara spara en hänvisning till var anbudets original finns.
- **Åtkomsten är begränsad** till den som behöver den, i två nivåer, med systemadministratörer som känt undantag.
- **Inga automatiska beslut.** AI föreslår, en människa godkänner.

## 11. Beslut och frågor till A&P

| # | Fråga | Behövs före |
|---|---|---|
| 1 | Krävs en fullständig DPIA, eller räcker en dokumenterad bedömning? **Besvarad 2026-12-13: bedömning räcker.** | Grind 0 |
| 2 | Vem hos A&P ansvarar för dataskyddsfrågor, och finns ett dataskyddsombud? **Besvarad 2026-12-13: projektägaren ansvarar, och dataskyddsombud finns.** | Grind 0 |
| 3 | Rättslig grund enligt avsnitt 4, särskilt för maskade CV och loggning. | Grind 1a |
| 4 | Lagringstider enligt avsnitt 7. | Grind 1a |
| 5 | Ska leverantören ha åtkomst till miljöer med riktiga uppgifter? I så fall behövs biträdesavtal. | Före första driftsättning |
| 6 | Finns motparter som är enskilda firmor? | Arbetspaket 1.1 |
| 7 | Information till medarbetare om systemet och loggningen. | Grind 1a |
| 8 | Inställningar för Copilot: flex routing, modeller, bevarandepolicy. | Innan Copilot används på riktiga avtal |
| 9 | Hur ska A&P kunna svara på vilka anbud en viss persons CV finns i? Förslag 2026-12-27: sök i originalen på den lokala servern, och följ hänvisningsnumret till avtalet. | Grind 1a |

## 12. Nästa steg

1. A&P utser den som äger dokumentet och besvarar frågorna i avsnitt 11.
2. Dataskyddsombud eller jurist går igenom avsnitt 1, 4, 6 och 7.
3. Riskerna i avsnitt 9 bedöms av A&P och åtgärderna förs in som krav i arbetspaketen.
4. Dokumentet uppdateras före Grind 1a och igen före Grind 1b, när AI-inläsningen i Azure tillkommer.
5. En separat DPIA görs för personalavtal före Grind 0b.
