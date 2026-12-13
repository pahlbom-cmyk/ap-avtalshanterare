# Beställning till IT-ansvarig: utvecklingsmiljö för avtalshanteraren

**Datum:** 2026-12-13
**Från:** Projektägaren, A&P
**Till:** IT-ansvarig, A&P
**Gäller:** Det som behövs för att börja bygga och testa avtalshanteraren. Ingen produktionsmiljö och inga riktiga avtal ingår i den här beställningen.

## Bakgrund

A&P bygger en avtalshanterare i Microsoft 365. Registret ligger i Dataverse (Power Platform) och avtalsfilerna i SharePoint. Åtkomst styrs av Entra-grupper. Första byggsteget är att bevisa att behörighetsmodellen håller, med automatiska tester som visar att obehöriga nekas. Bakgrunden finns i `docs/adr/ADR-002-behorighet-och-fillagring.md`.

Allt i den här beställningen används bara med påhittade testavtal.

Uppgifter märkta **[Kontrollera]** har leverantören inte kunnat verifiera. Säg till om något inte går att göra som det står.

## Att göra

### 1. Power Platform-miljö

| Inställning | Värde |
|---|---|
| Namn | `AP Avtal Utveckling` |
| Typ | Sandbox. Inte produktion, inte standardmiljön. |
| Region | Europa. Välj Sverige om det går att välja. **[Kontrollera]** |
| Dataverse | Ja |
| Språk | Svenska. Lägg även till engelska om det går. |
| Valuta | SEK |
| Säkerhetsgrupp för miljön | `AP-Avtal-Test-Miljo` (punkt 2), så att bara testkonton och byggare kommer in |
| Exempelappar och exempeldata | Nej |

En testmiljö med samma inställningar, `AP Avtal Test`, behövs senare. Den kan vänta tills det finns något att testa.

### 2. Entra-säkerhetsgrupper

Grupperna är testgrupper. De riktiga grupperna skapas inför produktion och får inte blandas med dessa.

| Grupp | Syfte |
|---|---|
| `AP-Avtal-Test-Miljo` | Alla som ska kunna logga in i utvecklingsmiljön |
| `AP-Avtal-Test-Normal` | Känslighetsnivå 1 |
| `AP-Avtal-Test-Begransad` | Känslighetsnivå 2 |
| `AP-Avtal-Test-Lasare` | Roll: läsa |
| `AP-Avtal-Test-Handlaggare` | Roll: registrera och ladda upp |
| `AP-Avtal-Test-Godkannare` | Roll: godkänna värden |
| `AP-Avtal-Test-Administrator` | Roll: avtalsadministratör |

Typ: säkerhetsgrupp med tilldelat medlemskap. Inte Microsoft 365-grupp, inte dynamiskt medlemskap, inga nästlade grupper.

### 3. Testkonton

Sju testkonton utan koppling till riktiga personer. Varje konto ska vara medlem i `AP-Avtal-Test-Miljo`.

| Konto | Nivågrupper | Rollgrupp | Vad kontot bevisar |
|---|---|---|---|
| `test-avtal-ingen` | Inga | Ingen | Den som saknar grupp ser ingenting |
| `test-avtal-lasare1` | Normal | Läsare | Ser nivå 1, inte nivå 2 |
| `test-avtal-lasare2` | Normal, Begränsad | Läsare | Ser båda nivåerna |
| `test-avtal-handl1` | Normal | Handläggare | Kan registrera men inte godkänna |
| `test-avtal-godk1` | Normal | Godkännare | Kan godkänna på nivå 1, ser inte nivå 2 |
| `test-avtal-godk2` | Normal, Begränsad | Godkännare | Kan godkänna på båda nivåerna |
| `test-avtal-admin` | Normal, Begränsad | Administratör | Kan byta känslighetsnivå |

Kontona behöver:

- en licens som ger tillgång till Dataverse i en app. Vilken licens som krävs för testkonton, och om en provlicens räcker, är **[Kontrollera]**.
- tillgång till SharePoint.
- **ingen** Copilot-licens, utom `test-avtal-lasare1`. Det kontot ska ha Copilot-licens, eftersom ett av testerna kontrollerar att en nekad användare inte får fram avtalsinnehåll via Copilot.
- ingen brevlåda med vidarebefordran och inga administratörsroller.

Inloggning för testkontona lämnas till leverantören på ett säkert sätt, inte i e-post och inte i något dokument i repot.

**Tillägg 2026-12-13: undantag från flerfaktorsautentisering.** De sju testkontona behöver vara undantagna från flerfaktorsautentisering, så att de automatiska filtesterna kan logga in med lösenord (`docs/testplan-behorighet.md`). A&P har godkänt det. Undantaget gäller bara testkontona, inte byggarkontot och inga vanliga konton. Testkontona ska i gengäld ha långa slumpade lösenord, inte ha någon licens eller åtkomst utöver det som står ovan, och stängas av när testerna inte körs. [Kontrollera] att A&P:s regler för villkorsstyrd åtkomst tillåter inloggning med lösenord för dessa konton.

### 4. Två tjänstekonton

| Konto | Syfte |
|---|---|
| `svc-avtal-test-flode` | Äger och kör Power Automate-flödena |
| `svc-avtal-test-avstamning` | Läser behörigheter i SharePoint vid nattlig avstämning |

Flöden ska inte ägas av en person. Vilken licens ett tjänstekonto behöver för att äga flöden med Dataverse är **[Kontrollera]**.

### 5. SharePoint-webbplats

| Inställning | Värde |
|---|---|
| Namn | `Avtal Test` |
| Typ | Gruppwebbplats utan Microsoft 365-grupp, om det går. **[Kontrollera]** |
| Ägare | IT-ansvarig |
| Medlemmar | Inga utöver det som anges nedan |
| Extern delning | Av |
| Bibliotek | `Avtal-Normal` och `Avtal-Begransad` |

Behörighet sätts per bibliotek, aldrig per fil eller mapp:

| Bibliotek | Läsa | Skriva |
|---|---|---|
| `Avtal-Normal` | `AP-Avtal-Test-Normal` | `svc-avtal-test-flode` |
| `Avtal-Begransad` | `AP-Avtal-Test-Begransad` | `svc-avtal-test-flode` |

Arv av behörighet bryts på biblioteksnivå. Webbplatsens standardgrupper för medlemmar och besökare ska vara tomma.

### 6. Åtkomst för leverantören

Ett konto för den som bygger, i A&P:s tenant.

| Var | Behörighet |
|---|---|
| Utvecklingsmiljön | Systemadministratör i miljön. Krävs för att skapa tabeller, säkerhetsroller och team. |
| SharePoint-webbplatsen `Avtal Test` | Ägare |
| Entra | Läsa grupperna ovan. Inte ändra medlemskap. |
| Övrigt i tenanten | Ingenting. Inga globala administratörsroller. |

Kontot ska ha flerfaktorsautentisering. Det ska inte ha åtkomst till någon yta med riktiga avtal.

### 7. Funktionsbrevlåda för test

En delad brevlåda, till exempel `avtalspaminnelse-test@aop.se`, som `svc-avtal-test-flode` får skicka från. Den riktiga adressen `avtalspaminnelse@aop.se` skapas inför produktion.

## Frågor som IT-ansvarig behöver svara på

De här punkterna styr designen och har inte gått att besvara utifrån.

| # | Fråga | Varför |
|---|---|---|
| 1 | Vilka licenser har A&P i dag: Microsoft 365-nivå, Power Apps, Copilot? | Avgör vad som behöver köpas |
| 2 | Går det att välja Sverige som region för miljön? | Dataplacering |
| 3 | Hur många har rollen systemadministratör eller global administratör i tenanten? | De ser alla avtal. A&P har godkänt det, men antalet ska vara känt. |
| 4 | Har A&P licens för Restricted Content Discovery i SharePoint? | Används för att dölja avtalswebbplatsen för Copilot och organisationssökning |
| 5 | Hur stängs delning av för en enskild webbplats i er tenant? | Delningslänkar kringgår behörighetsmodellen |
| 6 | Är aktivitetsloggning till Purview påslagen, och hur länge sparas loggarna? | Loggning av läsningar |
| 7 | Copilot: tillåter tenanten flex routing, och vilka modeller är påslagna? | Om avtalstext kan bearbetas utanför EU |
| 8 | Copilot: vilken bevarandepolicy gäller för Copilot-interaktioner? | Avtalsinnehåll blir kvar i chatthistoriken |
| 9 | Finns bevarandepolicyer eller etiketter som gäller alla SharePoint-webbplatser? | Påverkar radering och flytt av filer |
| 10 | Finns regler för dataförlustskydd (DLP) i Power Platform som begränsar vilka kopplingar som får användas? | Flödena behöver Dataverse, SharePoint, Outlook och Teams |

## Att lämna tillbaka

När uppsättningen är klar behöver projektet:

- adressen till utvecklingsmiljön,
- objekt-id för de sju grupperna,
- adressen till SharePoint-webbplatsen,
- svar på frågorna ovan,
- inloggning för testkonton och byggarkonto, lämnad på säkert sätt.

Adresser och objekt-id är inte hemliga, men de läggs i miljöns inställningar och inte i källkoden. Lösenord och nycklar får aldrig skickas i e-post eller läggas i repot.

## Vad som inte ingår nu

- Produktionsmiljö, riktiga grupper och riktiga avtal.
- Azure-prenumeration. Den utreds separat och behövs först för AI-inläsningen.
- Licenser till slutanvändare. De beställs när antalet användare är bestämt.
