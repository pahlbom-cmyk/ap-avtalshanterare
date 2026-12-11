# Prompter till Claude Code – Etapp 0 och 1

Kopiera en prompt i taget. Varje prompt antar att `CLAUDE.md` och `docs/etapp-plan.md` finns och lästs. Starta en ny session per arbetspaket så kontexten hålls ren.

## P0.1 – Arkitektur (ADR-001)

```
Läs CLAUDE.md och docs/etapp-plan.md. Använd skill:en engineering:architecture.

Uppgift: Skriv docs/adr/ADR-001-plattform.md. Jämför minst tre alternativ för att bygga avtalshanteraren i Microsoft 365:
(a) Power Platform enbart (Dataverse, Power Apps, Power Automate, Copilot Studio),
(b) Power Platform + Azure-tjänster för AI-inläsning (Azure AI Document Intelligence),
(c) egen webbapp i Azure med Microsoft 365-integration.

För varje alternativ: behörighetsmodell, dataplacering, kostnadsdrivare, driftbarhet, hur det hanterar Word-filer, och vad som är osäkert.

Avsluta med en rekommendation och en lista över antaganden som A&P måste bekräfta. Markera osäkra påståenden som osäkra. Hitta inte på prisuppgifter.
Skriv på svenska. Ändra ingen kod.
```

## P0.3 – Datamodell

```
Läs CLAUDE.md, docs/etapp-plan.md och ADR-001. Använd engineering:system-design.

Uppgift: Designa datamodellen för avtalsregistret och skriv den i docs/datamodell.md.
Entiteter minst: Avtal, AvtalsKategori (fem kategorier), Part, AvtalsVersion, Datum (typ: uppsägning, förlängning, option, avisering, prisjustering), Pris och Index (med källa och status), Åtgärd (med ansvarig och förfallodatum), Behörighetsgrupp och Granskningshändelse.

Viktigt:
- Varje AI-extraherat värde har fält för källutdrag, extraktionstid, status (föreslagen/godkänd/avvisad) och godkännande av vem och när.
- Känslighetsnivå på avtal som styr åtkomst.
- Inga personuppgifter utöver nödvändiga kontaktuppgifter för ansvarig person.

Lista öppna frågor separat. Skriv på svenska. Ändra ingen kod.
```

## P0.5 – Syntetisk testdata

```
Läs CLAUDE.md. Använd anthropic-skills:pdf och anthropic-skills:docx.

Uppgift: Skapa 20 syntetiska avtal i testdata/avtal/ (PDF och några .docx), fördelade på de fem kategorierna. Varje avtal är helt fiktivt: fiktiva parter som inte är verkliga företag, fiktiva personer, fiktiva belopp.

För varje avtal, skriv testdata/facit/<avtals-id>.json med de värden en korrekt extraktion ska hitta: parter, datum, uppsägningstid, förlängningsvillkor, timpris, index och regleringstidpunkt där det finns. Ta med några svåra fall: datum i olika format, villkor på flera sidor, tillägg som ändrar huvudavtalet, och ett avtal där uppgift saknas.

Verifiera att ingen fil innehåller verkliga personnamn, organisationsnummer eller adresser. Skriv en kort testdata/README.md som beskriver upplägget.
```

## P1.2 – Behörighetstest först

```
Läs CLAUDE.md, docs/etapp-plan.md (arbetspaket 1.2) och ADR-002 om behörighet. Använd engineering:testing-strategy.

Uppgift: Skriv testplanen och de automatiska testerna för behörighet innan någon funktion som läser avtal byggs.

Testa minst:
- Användare utan roll ser inga avtal.
- Användare med roll ser bara avtal i sina behörighetsgrupper.
- Känsligt avtal syns inte i sökresultat för obehöriga, inte heller som antal eller titel.
- Direkt åtkomst via id nekas med samma svar som om avtalet inte finns.
- Påminnelser går inte till obehöriga.
- Utloggad eller utgången session nekas.

Testerna ska köras mot serversidan (Dataverse-säkerhetsroller eller motsvarande). Klientkontroller räknas inte. Skriv testerna så de först FAILAR, och bekräfta det innan du implementerar behörighetsmodellen.
```

## P1.3 – AI-inläsning med godkännande

```
Läs CLAUDE.md och docs/etapp-plan.md (arbetspaket 1.3 och 1.4). Använd claude-api för design av extraktionen och anthropic-skills:pdf för att läsa testdata.

Uppgift: Bygg services/extraction/ som tar en PDF och returnerar föreslagna värden i strukturerat format enligt datamodellen.

Krav:
- Varje värde har källutdrag och sidhänvisning. Värden utan källa markeras som osäkra.
- Resultatet lagras alltid som status "föreslagen". Inget går vidare till beräkning eller påminnelse utan godkännande. Testa detta explicit.
- Word-filer konverteras till PDF i ett separat steg. Dokumentera det.
- Mät träffsäkerhet mot testdata/facit och skriv en rapport i docs/extraktion-rapport.md, inklusive de fall som missades.
- Inga anrop till externa tjänster med riktiga avtal. Använd bara testdata.

Skriv tester för varje värdetyp, inklusive datumformat och belopp. Kör testerna och rapportera resultatet ordagrant.
```

## P1.6 – Datumbevakning

```
Läs CLAUDE.md och docs/etapp-plan.md (arbetspaket 1.6). Använd engineering:testing-strategy.

Uppgift: Implementera beräkning av datum för uppsägning, förlängning, option och avisering i services/indexing/ eller som en ren modul i solution/.

Krav:
- Ren funktion utan sidoeffekter, så den går att testa utan Dataverse.
- Hanterar helger, röda dagar i Sverige, uppsägningstid i månader och dagar, och automatisk förlängning med olika löptider.
- Tester med handräknade exempel i testdata/datum/. Minst 30 fall, inklusive gränsfall kring årsskifte och skottår.
- Dokumentera antagande om "senast" kontra "tidigast" för varje villkorstyp.

Kör testerna och rapportera resultatet ordagrant.
```

## P1.7 – Påminnelser

```
Läs CLAUDE.md och docs/etapp-plan.md (arbetspaket 1.7). Använd engineering:documentation för flödesbeskrivningen.

Uppgift: Beskriv och bygg ett Power Automate-flöde som skickar påminnelser 90, 60 och 30 dagar före händelse till ansvarig person via Outlook och Teams.

Krav:
- Flödet läser endast godkända datum.
- Mottagaren kontrolleras mot behörighetsgruppen för avtalet innan något skickas.
- Varje påminnelse loggas med tid och mottagare.
- Ingen hemlighet eller anslutningssträng i flödesexporten.

Lägg flödesbeskrivningen i docs/flöden/paminnelser.md och exporten i solution/. Skriv ett testscenario per steg.
```

## Granskning före merge (används efter varje arbetspaket)

```
Använd engineering:code-review på ändringarna i den här grenen. Särskilt granska:
- behörighetskontroller på serversidan,
- att AI-värden inte används utan godkännande,
- att inga riktiga data eller hemligheter ligger i diffen,
- att datumlogik och belopp har tester med handräknade fall.

Rapportera fynd med prioritet. Ändra ingen kod.
```

## Före driftsättning (grind)

```
Använd engineering:deploy-checklist för Grind [1/2/3]. Gå igenom docs/etapp-plan.md och kontrollera varje acceptanskriterium mot testresultat i repot. Lista det som saknas, inte det som borde finnas.
```
