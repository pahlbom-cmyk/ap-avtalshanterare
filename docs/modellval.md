# Modellval för utveckling

Rekommendation, inte mätning. Vi har inte kört egna jämförelser på det här projektet.

| Fas | Rekommenderad modell | Varför |
|---|---|---|
| Arkitektur, ADR, datamodell, behörighetsmodell (P0.1–P0.4, P1.2-design) | Fable 5.2 (`claude-fable-5-2`), om tillgänglig för kontot. Annars Opus 5.5. | Här är fel dyrast att rätta i efterhand, och beslutsunderlaget behöver väga många motstridiga krav. |
| Löpande implementation: extraktion, datumlogik, Power Automate-flöden (P1.3–P1.7) | Opus 5.5 (`claude-opus-5-5`) | Bra balans mellan kvalitet och kostnad för många små arbetspaket med tester. |
| Granskning före merge (code-review, säkerhet) | Fable 5.2, eller Opus 5.5 om Fable inte finns | Granskning av behörighet och datahantering ska vara den starkaste tillgängliga modellen. |
| Syntetisk testdata, dokumentation, rutiner | Sonnet 5.5 (`claude-sonnet-5-5`) eller Haiku 5.5 (`claude-haiku-5-5`) | Mekaniskt arbete där kostnaden spelar roll. |

Tumregler:
- Byt inte modell mitt i ett arbetspaket. Börja en ny session när du byter.
- Rekommendationen ska omprövas efter Grind 0 och Grind 1, när vi vet hur mycket kvalitet vs. kostnad som faktiskt krävs.
- Ange modell i sessionen, inte i commit-meddelanden eller PR-beskrivningar.
