# Utredning: färdiga avtalstjänster som alternativ till egen lösning

**Status:** Första genomgång, 2026-12-27. Inget beslut. Underlag till ADR-001.
**Fråga:** Finns det en färdig tjänst som gör att A&P inte behöver bygga egen avtalshanterare? A&P har bett om jämförelsen (svar 2026-12-27).

## Så läser du underlaget

Uppgifterna om tjänsterna kommer från sökträffar på leverantörernas egna webbplatser. Sidorna har inte kunnat öppnas och läsas i sin helhet från utvecklingsmiljön. Det gör underlaget svagare än i övriga utredningar:

- **[Leverantörsuppgift]** – leverantören påstår det, enligt sökträff. Inte kontrollerat.
- **[Ej funnet]** – uppgiften hittades inte. Det betyder inte att funktionen saknas.
- **[Bedömning]** – vår slutsats.

Listan är inte heltäckande. Inga leverantörer har kontaktats och inga priser anges.

## Kort svar

Färdiga tjänster klarar sannolikt den grundläggande delen: register, påminnelser och behörighet. **[Bedömning]** Vi har inte funnit någon som uppger stöd för det som är särskilt för A&P: indexreglering enligt K21, frister som flyttas bakåt vid helg och klämdag, och ramavtal i flera handlingar. Det måste frågas ut, eftersom avsaknad av uppgift inte är ett nej.

Förslaget är att skicka frågorna nedan till två eller tre leverantörer innan A&P beslutar om plattformen vid Grind 0. Etapp 1 är den del där en färdig tjänst konkurrerar bäst. Etapp 2 är den del där en egen lösning har sitt starkaste skäl.

## Krav att jämföra mot

| # | Krav | Källa | Vikt |
|---|---|---|---|
| 1 | Bevakning av uppsägning, förlängning och option med påminnelser | Etapp 1 | Måste |
| 2 | Frister flyttas till närmast föregående arbetsdag enligt A&P:s kalenderregler | `docs/systemdesign.md` | Måste, eller godtagbar manuell hantering |
| 3 | Personuppgifter stannar i A&P:s egen miljö, eller maskas innan de lämnar den | Svar 2026-12-27 | Måste |
| 4 | Förslag från AI används först när en människa godkänt dem | `CLAUDE.md` regel 3 | Måste om AI används |
| 5 | Inloggning med A&P:s Microsoft-konton, och roller för läsa, ändra och godkänna | ADR-002 | Måste |
| 6 | Logg över ändringar och godkännanden | Etapp 1 | Måste |
| 7 | Huvudavtal, tillägg och ramavtal med flera handlingar | Datamodellen | Bör |
| 8 | Indexreglering enligt K21 med spårbar beräkning | Etapp 2 | Avgörande för Etapp 2 |
| 9 | Export av allt innehåll vid byte av system | Nytt krav, föreslås | Måste |

## Tjänster som hittats

### Körs i kundens egen Microsoft 365

| Tjänst | Uppgifter | Att fråga om |
|---|---|---|
| Unisight, Avtalshantering i Microsoft 365 | Paketerad lösning. Data lagras i kundens egen tenant. Påminnelser inför uppsägning och förnyelse. Behörighetsstyrd åtkomst. Inga extra licenser. **[Leverantörsuppgift]** | K21, kalenderregler, AI och logg **[Ej funnet]** |
| Serpentin, Avtalshantering | Körs i SharePoint och Teams. Påminnelser inför uppsägningstid och förlängning. Behörighetsstyrning. **[Leverantörsuppgift]** | K21, kalenderregler, AI, licenskrav **[Ej funnet]** |
| CloudXpert, Digital avtalshantering | Byggd i Power Apps och SharePoint. Påminnelse till ansvarig vid omförhandling och avtalsslut. **[Leverantörsuppgift]** | K21, kalenderregler, AI, licenskrav **[Ej funnet]** |
| CLM365 | Internationell produkt. Avtalsdata lagras i kundens tenant. AI-funktioner. **[Leverantörsuppgift]** | Svenska, K21, kalenderregler, vart AI-anropen går **[Ej funnet]** |
| Contracts 365 | Internationell produkt. Använder kundens tenant och SharePoint. AI-analys och extraktion. **[Leverantörsuppgift]** | Som ovan **[Ej funnet]** |

### Körs i leverantörens moln

| Tjänst | Uppgifter | Att fråga om |
|---|---|---|
| Avtalis | AI läser PDF och Word och föreslår part, datum, uppsägningstid och belopp. Användaren granskar mot utdrag innan något sparas. Räknar fram sista uppsägningsdag. Inloggning med Microsoft 365. **[Leverantörsuppgift]** | Datalagring, maskning, K21, kalenderregler **[Ej funnet]** |
| SmartContract (Smartinfo) | Drift i Sverige. ISO 27001. Behörighetsstyrning och loggning. **[Leverantörsuppgift]** | Maskning, K21, kalenderregler **[Ej funnet]** |
| doCuro | Lagring i Sverige. Behörighetsstyrning och aktivitetslogg. AI är frivillig. Några underbiträden finns i USA. **[Leverantörsuppgift]** | Maskning, K21, kalenderregler **[Ej funnet]** |

## Bedömning

- **Tjänster i A&P:s egen Microsoft 365 passar bäst mot kravet på personuppgifter.** Avtal och personuppgifter lämnar då inte tenanten, om inte tjänsten skickar text till en AI-tjänst någon annanstans. **[Bedömning]**
- **Tjänster i leverantörens moln kräver att avtalen laddas upp dit.** Undertecknare och kontaktpersoner står i avtalen. Med kravet att personuppgifter ska stanna i A&P:s miljö måste filerna maskas före uppladdning. Vi har inte sett någon leverantör uppge att den gör det. **[Bedömning]**
- **Avtalis har en inläsning som liknar den vi planerar,** med förslag, utdrag och mänsklig granskning. Den är därför intressant som referens även om lagringen inte passar.
- **En färdig tjänst för Etapp 1 stänger inte dörren för egen K21-beräkning.** Beräkningsbiblioteket för datum är fristående kod. En tjänst med export eller API skulle kunna kombineras med egen beräkning, men då finns två system att förvalta. **[Bedömning]**

## Frågor till leverantörerna

Frågorna kan skickas som de är. De innehåller inga uppgifter om A&P:s avtal.

1. Var lagras avtalsfiler och registeruppgifter: i vår egen Microsoft 365-tenant eller hos er? I vilket land?
2. Skickas avtalstext till någon AI-tjänst? Vilken, i vilket land, och går det att stänga av?
3. Kan personuppgifter maskas innan text lämnar vår miljö?
4. Hur räknas sista uppsägningsdag fram? Kan en frist som infaller på helg, helgdag eller klämdag flyttas till föregående arbetsdag?
5. Stöds indexreglering av timpriser enligt SCB:s konsultindex K21? Visas underlag och beräkning?
6. Hur hanteras ett ramavtal som består av förfrågan, anbud och kontrakt, samt senare tillägg?
7. Kan AI-förslag användas i påminnelser innan en människa har godkänt dem?
8. Vilka roller finns, och loggas läsning, ändring och godkännande?
9. Hur tar vi med oss filer, registeruppgifter och logg om vi avslutar tjänsten?
10. Vad kostar tjänsten för cirka tio användare och 100–150 avtal, och krävs andra licenser?

## Nästa steg

1. [ ] A&P väljer två eller tre leverantörer. Förslag: Unisight och Serpentin, eftersom de uppger att lösningen körs i kundens Microsoft 365 respektive i SharePoint och Teams, samt Avtalis som jämförelse för AI-inläsning.
2. [ ] A&P skickar frågorna och ber om en visning med syntetiska avtal ur `testdata/`.
3. [ ] Svaren jämförs mot kraven ovan och mot licenskostnaden för egen lösning. Resultatet förs in i ADR-001 före Grind 0.

## Källor

Sökträffar hämtade 2026-12-27.

- Unisight: https://www.unisight.se/avtalshantering-i-microsoft-365 och https://unisight.se/avtalshantering-i-office-365/
- Serpentin: https://serpentin.se/losningar/avtalshantering/
- CloudXpert: https://www.cloudxpert.se/avtalshantering
- CLM365: https://marketplace.microsoft.com/en-us/product/saas/hr365bizapps365.clm365p5a001
- Contracts 365: https://marketplace.microsoft.com/product/web-apps/corridorcompanyinc.contracts365dataverse
- Avtalis: https://avtalis.se/
- Smartinfo: https://smartinfo.se/smartcontract/ och https://smartinfo.se/avtalshantering-sa-valjer-ni-ratt-system-10-krav-att-stalla/
- doCuro: https://docuro.se/avtalshanteringssystem/ och https://docuro.se/digital-avtalshantering/
