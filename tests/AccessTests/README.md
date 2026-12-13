# Behörighetstester (arbetspaket 1.2)

Testplanen finns i `docs/testplan-behorighet.md`. Läs den först.

**Läge 2026-12-13:** testerna är inte körda mot Dataverse eller SharePoint. Koden i `Dataverse/` är ett utkast som ska rättas vid första körningen.

## Krav

.NET SDK 8.

## Köra

```bash
cd tests
dotnet test
```

Målet väljs med miljövariabeln `AVTAL_TEST_TARGET`.

| Värde | Vad som körs | Förväntat utfall |
|---|---|---|
| `dataverse` (förval) | Den riktiga miljön | Utan inställningar: alla tester underkända |
| `sim-unprotected` | Simulator med alla svagheter påslagna | Alla underkända utom kontrolltesterna C01–C03 |
| `sim-reference` | Simulator utan svagheter | Alla godkända utom spärrtestet G00 |
| `sim-defect:Namn` | Simulator med en svaghet, se `Simulation/InMemoryTarget.cs` | Minst ett test underkänt |

Kontrollera att testerna själva fungerar:

```bash
tests/verify-tests-detect-defects.sh
```

En körning mot simulatorn är aldrig ett godkännande. Spärrtestet G00 underkänner den alltid.

## Inställningar för den riktiga miljön

Alla värden läses från miljövariabler. Lägg dem aldrig i repot, i en fil i arbetskatalogen eller i e-post (CLAUDE.md regel 6).

| Variabel | Innehåll |
|---|---|
| `AVTAL_DV_URL` | Utvecklingsmiljöns adress |
| `AVTAL_TENANT_ID` | Entra-katalogens id |
| `AVTAL_TEST_CLIENT_ID`, `AVTAL_TEST_CLIENT_SECRET` | Testprogrammets identitet. Finns bara i utvecklingsmiljön |
| `AVTAL_SP_SITE_ID`, `AVTAL_SP_DRIVE_NORMAL`, `AVTAL_SP_DRIVE_BEGRANSAD` | Testwebbplatsen och dess två bibliotek |
| `AVTAL_ACTOR_<NAMN>_OBJECTID` | Testkontots objekt-id i Entra. `<NAMN>` är `NOGROUP`, `READER1`, `READER2`, `HANDLER1`, `APPROVER1`, `APPROVER2`, `ADMIN`, `EXTRACTIONSERVICE`, `FLOWACCOUNT` |
| `AVTAL_ACTOR_<NAMN>_SYSTEMUSERID` | Används i stället för objekt-id för programanvändare, och krävs för tilldelning av åtgärder |
| `AVTAL_ACTOR_<NAMN>_UPN`, `AVTAL_ACTOR_<NAMN>_PASSWORD` | Krävs för filtesterna |

Testprogrammets identitet behöver i utvecklingsmiljön rättigheten att agera som annan användare (rollen Delegate) och minst lika breda rättigheter som det bredaste testkontot. Se testplanen, avsnittet Så körs testerna.

## Struktur

| Fil | Innehåll |
|---|---|
| `AccessTests.cs` | Testerna. Varje test anger vilket krav det täcker |
| `IAccessTarget.cs` | Vad testerna behöver kunna göra mot systemet |
| `Model.cs` | Testidentiteter och testdata |
| `Dataverse/Schema.cs` | Alla tabell- och kolumnnamn. **Platshållare** tills arbetspaket 1.1 bestämt dem |
| `Dataverse/DataverseTarget.cs` | Anrop mot Dataverse Web API och Microsoft Graph |
| `Simulation/InMemoryTarget.cs` | Modell av reglerna i ADR-002, med svagheter som kan slås på |

Testerna skapar bara syntetiska data med markören `TEST-` i titeln. Städning av testdata efter körning är inte byggd än.
