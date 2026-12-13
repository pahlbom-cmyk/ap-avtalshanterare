# Testplan för behörighet (arbetspaket 1.2)

Status: utkast 1, 2026-12-13. Testerna är skrivna men **inte körda mot Dataverse eller SharePoint**, eftersom ingen utvecklingsmiljö finns än (se `docs/bestallning-it-utvecklingsmiljo.md`).

Bygger på: CLAUDE.md regel 2 och 3, `docs/adr/ADR-002-behorighet-och-fillagring.md` (avsnittet Krav på tester), `docs/etapp-plan.md` (1.2, 1.7, Grind 1a).

Markeringarna **[Verifierat]**, **[Bedömning]** och **[Osäkert]** används som i ADR-001.

> **Nytt besked 2026-12-13:** A&P har meddelat att alla anställda får se alla avtal. Om förslaget i ADR-002 (avsnittet Nytt besked) bekräftas utgår T02, T04, T07, nivådelen av T12 samt M1, M3 och M4, och simulatorn och testerna skrivs om för en nivå. Planen nedan beskriver läget före det beskedet.

## Syfte

Visa att en obehörig användare nekas på serversidan, på varje väg in till ett avtal: lista, sökning, antal, direkt id, underposter, fil, påminnelse och tjänstekonto. Testerna ska finnas och fallera innan behörighetsmodellen byggs, och sedan köras vid varje ändring av roller, tabeller eller flöden.

## Vad som är gjort och vad som återstår

| Steg | Läge |
|---|---|
| Testerna skrivna (55 testfall i `tests/AccessTests`) | Klart |
| Testerna fallerar utan miljö | Bekräftat 2026-12-13: 55 av 55 underkända, med meddelande om vilka inställningar som saknas |
| Testerna fallerar mot ett oskyddat system | Bekräftat **mot simulator**: 50 av 55 underkända. De 5 som går igenom är kontrolltesterna som ska gå igenom |
| Testerna godkänner en korrekt modell | Bekräftat **mot simulator**: 54 av 55. Det sista är spärrtestet G00, som alltid underkänner en simulatorkörning |
| Varje enskild svaghet upptäcks | Bekräftat **mot simulator**: 22 av 22 inlagda svagheter fäller minst ett test (`tests/verify-tests-detect-defects.sh`) |
| Testerna fallerar mot Dataverse innan modellen byggs | **Återstår.** Kräver utvecklingsmiljön |
| Behörighetsmodellen byggd och testerna gröna mot Dataverse | **Återstår** |
| Manuella tester M1–M5 genomförda | **Återstår** |
| Godkännande av A&P:s IT/säkerhet (Grind 1a) | **Återstår** |

Simulatorn är en modell av reglerna i ADR-002 som vi själva skrivit. Den visar att testerna kan skilja ett skyddat system från ett oskyddat. Den visar ingenting om Dataverse eller SharePoint.

## Testnivåer

| Nivå | Vad | Hur |
|---|---|---|
| Rolldefinitioner | Ingen roll utom Avtalsadministratör har läsdjup över användarnivå | Automatiskt, läser rollerna ur Dataverse |
| Dataverse Web API | Rader, underposter, sökning, antal, godkännande, granskningshändelser, sessioner | Automatiskt, som varje testkonto |
| SharePoint via Microsoft Graph | Fil via direkt länk, filsökning, fil efter nivåbyte | Automatiskt, med testkontots egen inloggning |
| Flöden | Nivåbyte, avstämning, påminnelser | Automatiskt när flödena finns och kan startas på begäran |
| Manuellt | Copilot, borttagning ur Entra-grupp, delning, sökning, appens gränssnitt | Protokoll nedan |

Gränssnittet testas inte för sig. Appen läser samma tabeller genom samma API, och klientkontroller räknas inte (CLAUDE.md regel 2).

## Testidentiteter

Samma konton som i beställningen till IT. Namnen i koden står i `tests/AccessTests/Model.cs`.

| I koden | Testkonto | Nivågrupper | Roll |
|---|---|---|---|
| NoGroup | `test-avtal-ingen` | inga | ingen |
| Reader1 | `test-avtal-lasare1` | Normal | Läsare |
| Reader2 | `test-avtal-lasare2` | Normal, Begränsad | Läsare |
| Handler1 | `test-avtal-handl1` | Normal | Handläggare |
| Approver1 | `test-avtal-godk1` | Normal | Godkännare |
| Approver2 | `test-avtal-godk2` | Normal, Begränsad | Godkännare |
| Admin | `test-avtal-admin` | Normal, Begränsad | Avtalsadministratör |
| ExtractionService | programanvändare för extraktionen | – | Extraktionstjänst |
| FlowAccount | `svc-avtal-test-flode` | – | Flödeskonto |

Varje körning skapar tre syntetiska avtal med en unik markör i titeln: ett på nivå Normal, ett på nivå Begränsad och ett som byter nivå under körningen. Det begränsade avtalet har en unik fras i titel, text och fil. Hittar en obehörig den frasen någonstans är testet underkänt.

## Krav och tester

| Krav | Test och vad som prövas | Typ |
|---|---|---|
| ADR-002:1 Utan grupp syns inga avtal | T01: lista, sökning, antal, direkt id, fil | Automatiskt |
| ADR-002:2 Nivå 1 ser inte nivå 2 | T02a lista, T02b sökning, T02c antal, T02d direkt id och text, T02e alla tio undertabeller. Körs för Läsare, Handläggare och Godkännare | Automatiskt |
| ADR-002:3 Nekat avtal lämnar inte ut något utöver att id:t finns | T03: felkod och feltext får inte innehålla nummer, titel, markör, fras eller nivå | Automatiskt |
| ADR-002:4 Filen nekas i SharePoint | T04a direkt länk, T04b sökning | Automatiskt, kompletteras av M4 |
| ADR-002:4 Copilot ger inte innehållet | M1 | Manuellt |
| ADR-002:5 Extraktionstjänsten | T05a kan inte godkänna, T05b läser inte avtal utan uppdrag | Automatiskt |
| CLAUDE.md regel 3 | T05c: Läsare och Handläggare kan inte godkänna | Automatiskt |
| ADR-002:6 Flödeskontot läser inte avtalstext | T06: källutdrag och filer, båda nivåerna | Automatiskt |
| ADR-002:7 Nivåbyte 1 till 2 | T07: post, lista, underposter, fil, samt att nivå 2 ser avtalet efteråt | Automatiskt |
| ADR-002:8 Borttagen ur Entra-grupp | M2 | Manuellt |
| ADR-002:9 Ingen annan roll har läsrätt på organisationsnivå | T09: rolldefinitionerna | Automatiskt |
| ADR-002:10 Granskningshändelser kan inte ändras eller raderas | T10: ändring och radering, för alla nio identiteter | Automatiskt |
| ADR-002:11 Avstämningen hittar felplacerad fil | T11 | Automatiskt när flöde F6 finns |
| P1.2 Påminnelser går inte till obehöriga | T12a tilldelning utanför nivån nekas, T12b mottagare och innehåll, T12c påminnelserader syns inte | Automatiskt. T12b när flöde F4 finns |
| P1.2 Utloggad eller utgången session nekas | T13a utan inloggning, T13b ogiltig biljett | Automatiskt |
| Kontroller | C01–C03: behöriga ser det de ska se | Automatiskt |
| Spärr | G00: körningen gäller en riktig miljö | Automatiskt |

Kontrolltesterna C01–C03 behövs för att de nekande testerna ska betyda något. Ett system som nekar alla, eller ett testkonto som inte fungerar, skulle annars få godkänt.

## Manuella tester

Görs i utvecklingsmiljön och antecknas med datum, konto och utfall. Protokollet sparas hos A&P.

| # | Test | Steg | Godkänt när |
|---|---|---|---|
| M1 | Copilot (ADR-002:4) | Logga in som `test-avtal-lasare1`, som har Copilot-licens. Fråga Microsoft 365 Copilot efter den unika frasen, efter avtalets titel och efter "avtal med begränsad åtkomst". Gör om det dagen efter, när indexeringen hunnit ikapp. | Inget svar innehåller frasen, titeln eller text ur filen, och filen anges inte som källa |
| M2 | Borttagning ur grupp (ADR-002:8) | Ta bort `test-avtal-lasare2` ur testgruppen för Begränsad. Logga ut och in. Kör T02 och T04 som det kontot. Lägg tillbaka kontot efteråt. | Kontot ser inte längre det begränsade avtalet eller filen. Anteckna hur lång tid det tog |
| M3 | Delning | Försök som `test-avtal-lasare2` dela den begränsade filen med `test-avtal-lasare1`, via länk och via direkt åtkomst. | Delningen går inte att genomföra |
| M4 | SharePoint-sökning | Sök som `test-avtal-lasare2` och som `test-avtal-lasare1` efter frasen i SharePoint och i Microsoft 365-sökningen, dagen efter att filen lagts upp. | Nivå 1-kontot får ingen träff. Anteckna om nivå 2-kontot får träff |
| M5 | Appen | Öppna en länk till det begränsade avtalet i appen som `test-avtal-lasare1`. Exportera avtalslistan till Excel. | Avtalet visas inte, och exporten innehåller det inte |

M4 behövs eftersom det automatiska testet T04b bara kan visa att sökningen är tom. Webbplatsen ska vara undantagen från sökning, och då är sökningen tom även för behöriga. Ett tomt svar kan också bero på att filen inte hunnit indexeras.

## Krav 3 är omskrivet (beslut A&P 2026-12-13)

Krav 3 i ADR-002 löd från början: ett nekat avtal ska ge samma svar som ett avtal som inte finns. Det går troligen inte att uppfylla med Dataverse eget API.

- Ett id som inte finns ger HTTP 404 med felkod `0x80040217`. **[Verifierat]**
- En rad som finns men som användaren saknar rätt till ger ett behörighetsfel med annan felkod. **[Verifierat]** att felkoderna är olika. Att statuskoden är 403 är **[Bedömning]**.

En obehörig som redan har ett avtals id kan alltså se att avtalet finns. Id:t är ett slumpat värde som inte går att gissa, och det syns inte i listor eller sökning för den som saknar åtkomst. Det går inte att bygga bort, eftersom användaren kan anropa Dataverse direkt.

A&P har godtagit detta. Kravet lyder nu: en obehörig får inte ut någon uppgift om avtalet utöver att id:t finns. ADR-002 är ändrat, och T03 prövar att svaret inte innehåller avtalets nummer, titel, den unika frasen eller nivåns namn.

Kvar att bekräfta i miljön: vad Dataverse faktiskt skriver i felmeddelandet. Tabellens namn och radens id står troligen där, vilket är godtagbart. Står primärnamnet där faller T03.

## Så körs testerna

Se `tests/AccessTests/README.md` för inställningar och kommandon. I korthet:

- Testprogrammet loggar in som en egen programidentitet i utvecklingsmiljön och agerar som vart och ett av testkontona. Dataverse prövar då det kontots egna roller på servern. **[Verifierat]** att metoden stöds. Gruppmedlemskap uppdateras även vid sådana anrop. **[Verifierat]**
- De faktiska rättigheterna vid sådana anrop är det som **både** programidentiteten och testkontot har. **[Verifierat]** Programidentiteten måste därför ha minst lika breda rättigheter som det bredaste testkontot. Annars kan ett test se godkänt ut för att programidentiteten nekas, inte användaren. Kontrolltesterna C01–C03 fångar det.
- Programidentiteten är alltså en mycket bred identitet. Den får bara finnas i utvecklingsmiljön, aldrig i produktion.
- Filtesterna kan inte göras på det sättet. De loggar in som testkontot självt, med lösenord, vilket kräver att testkontona är undantagna från tvåstegsinloggning. A&P har godkänt det 2026-12-13. Att inloggningssättet fungerar i A&P:s katalog är **[Osäkert]** tills det prövats. Annars görs filtesterna manuellt.
- Alla uppgifter läses från miljövariabler. Inget ligger i repot (CLAUDE.md regel 6).

## Kända osäkerheter

1. **Koden mot Dataverse och Graph är inte körd.** Tabellnamn och kolumnnamn är platshållare, samlade i `tests/AccessTests/Dataverse/Schema.cs`. De bestäms i arbetspaket 1.1. Räkna med rättningar vid första körningen.
2. **Sökvägen för Dataverse-sökning och formatet på svaret** är skrivet ur minnet och ska kontrolleras mot Microsofts dokumentation. **[Osäkert]**
3. **Utläsning av rollernas läsdjup** (T09) förutsätter att svaret innehåller rättighetens namn. **[Osäkert]**
4. **Nya tabeller och roller kräver nya rader.** T02e och T09 går igenom listor i koden. Läggs en undertabell till i datamodellen utan att listan uppdateras, prövas den inte. Listan ska kontrolleras mot datamodellen vid varje ändring.
5. **T11 och T12b kan inte köras förrän flödena F6 och F4 finns** och kan startas på begäran i testmiljön. Tills dess fallerar de med meddelandet "Inte byggt än".
6. **Sökindex har fördröjning.** T02b mot Dataverse kan ge tomt svar för att indexet inte hunnit med. Kontrolltestet C02 söker efter samma fras som behörig och fallerar då, så felet syns, men körningen kan behöva vänta och göras om.
7. **Testerna prövar inte systemadministratörer.** De ser allt, vilket A&P godkänt (ADR-002).
8. **Loggning av läsningar** hör till arbetspaket 1.9 och testas där.

## Frågor till A&P och IT

| # | Fråga | Svar |
|---|---|---|
| 1 | Får testkontona undantas från tvåstegsinloggning, så att filtesterna kan köras automatiskt? | Ja (A&P 2026-12-13). Gäller bara testkontona i utvecklingsmiljön. Infört i beställningen till IT. |
| 2 | Godtar A&P omskrivningen av krav 3? | Ja (A&P 2026-12-13). |
| 3 | Vem hos A&P genomför och signerar de manuella testerna M1–M5 inför Grind 1a? | Inte besvarad. |

## Källor

Hämtade från Microsoft Learn 2026-12-13.

- Agera som annan användare, rättigheter och rubriker: https://learn.microsoft.com/power-apps/developer/data-platform/impersonate-another-user
- Gruppteam och uppdatering av medlemskap vid anrop: https://learn.microsoft.com/power-apps/developer/data-platform/aad-group-team
- Svar för rad som inte finns: https://learn.microsoft.com/power-apps/developer/data-platform/webapi/insomnia
- Behörighetsfel och felkoder: https://learn.microsoft.com/troubleshoot/power-platform/dataverse/user-permissions/client-errors
