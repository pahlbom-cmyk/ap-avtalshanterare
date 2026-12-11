# A&P avtalshanterare

AI-baserad avtalshanterare för A&P i Microsoft 365. Samlar avtal, identifierar villkor och datum, bevakar uppsägningar, förlängningar och prisjusteringar (inkl. K21-indexering) och minimerar manuell administration.

Status: planeringsfas. Se `docs/etapp-plan.md`.

## Struktur

| Sökväg | Innehåll |
|---|---|
| `CLAUDE.md` | Regler och kontext för Claude Code i detta repo |
| `docs/etapp-plan.md` | Etapper, grindar och acceptanskriterier |
| `docs/adr/` | Arkitekturbeslut (ADR) |
| `docs/prompts/` | Prompter till Claude Code per etapp och arbetspaket |
| `docs/security/` | Behörighetsmodell, hotbild, dataskydd (DPIA) |
| `testdata/` | Syntetiska avtal för tester. Inga riktiga avtal i repot. |

## Principer

- Inga riktiga avtal, personuppgifter eller prisdata checkas in i repot.
- Behörighet är ett förstaklassigt krav, inte ett tillägg.
- AI-extraherade värden godkänns av en människa innan de används för beräkning eller påminnelser.
