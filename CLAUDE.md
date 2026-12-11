# CLAUDE.md

Kontext och regler för Claude Code i detta repo. Läs hela filen innan du ändrar något.

## Uppdraget

Vi bygger en avtalshanterare åt A&P i Microsoft 365. Kunden ställer krav på hög behörighet: känsliga avtal, och i framtiden eventuellt personalavtal, får bara nås av behöriga personer. Språk i dokumentation och UI: svenska. Kod, identifierare och commit-meddelanden: engelska.

## Hårda regler

1. **Inga riktiga data i repot.** Avtal, personnummer, namn på anställda, lönevillkor och verkliga prisuppgifter får aldrig checkas in. Använd syntetisk testdata i `testdata/` och märk den tydligt.
2. **Behörighet först.** Varje funktion som läser avtal ska kontrollera användarens behörighet på serversidan. Klientkontroller räknas inte. Varje ny åtkomstväg ska ha ett test som visar att obehöriga nekas.
3. **Människa i loopen för AI-data.** Värden som AI extraherat (parter, datum, priser, index) lagras som *föreslagna* tills en behörig användare godkänt dem. Beräkningar och påminnelser får bara använda godkända värden.
4. **Ingen logik för K21 eller prisjustering utan källtest.** Varje beräkningsregel ska ha tester med handräknade exempel och dokumenterad källa till formeln i avtalet.
5. **Personalavtal är utanför Etapp 1.** Modellen får ha en kategori för dem, men ingen implementation av personalavtalsfunktioner görs förrän grinden i `docs/etapp-plan.md` är passerad.
6. **Inga hemligheter i kod.** Använd Azure Key Vault eller Power Platform-miljövariabler. Lägg aldrig nycklar, tokens eller anslutningssträngar i repot.
7. **Ändra inte låsta beslut** i `docs/adr/` utan att skriva en ny ADR som ersätter det gamla.

## Arbetssätt

- Arbeta i små steg. En pull request per arbetspaket.
- Skriv tester före eller tillsammans med ny logik, särskilt för datum, indexberäkning och behörighet.
- Uppdatera `docs/etapp-plan.md` när ett arbetspaket är klart, med status och eventuella avvikelser.
- Om ett krav i planen verkar felaktigt, stanna och beskriv avvikelsen. Gissa inte.

## Kodstruktur (föreslagen, bekräftas i ADR-001)

- `solution/` – Power Platform-lösning (Dataverse, Power Apps, Power Automate, Copilot Studio)
- `services/extraction/` – AI-inläsning av PDF och Word (Azure AI Document Intelligence)
- `services/indexing/` – K21/SBIX-hämtning och prisberäkning
- `docs/` – planer, ADR, säkerhet, prompter
- `testdata/` – syntetiska avtal och förväntade resultat

## Skills som används i projektet

- `engineering:architecture`, `engineering:system-design` – ADR och systemdesign
- `claude-api` – design av AI-extraktionen (strukturerad output, godkännandesteg)
- `anthropic-skills:pdf`, `anthropic-skills:docx` – testdata och konvertering
- `engineering:testing-strategy` – testplaner, särskilt för datum, prisformler och behörighet
- `engineering:code-review` – granskning före merge
- `engineering:deploy-checklist` – före varje driftsättning
- `engineering:documentation` – driftdokumentation och rutiner
