# Confronto delle generazioni – GestioneSolleciti (15/12/2026)

| | Generazione 1 (scheda 0.6) | Generazione 2 (scheda 0.7) |
|---|---|---|
| Rapporto | [Rapporto](2026-12-15-GestioneSolleciti/Rapporto.md) | [Rapporto](2026-12-15-GestioneSolleciti-v2/Rapporto.md) |
| Build | 0 errori, 0 avvisi | 0 errori, 0 avvisi |
| Test unitari | 115 verdi | 152 verdi |
| Copertura della cartella | 98,4% | 97,4% |
| Oracolo al primo tentativo | 2/40 (porta e executor con lo stesso id) | **40/40** |
| Oracolo finale | 40/40 (prima del controllo dell'allegato); con il controllo dell'allegato della 0.7 fallirebbe | 40/40, controllo dell'allegato compreso |
| Giri di correzione | 1 | 0 |
| Righe C# (a mano: 3.322) | 2.785 | 2.792 |
| Righe significative uguali alla versione a mano, non spiegate dalla scheda | 81 su 1.101 | 73 su 1.113 |
| Buchi della scheda / piattaforma | 18 / 4 | 17 / 8 |

## Generazione alla cieca

Verificata dopo ciascuna generazione (nomi dei tipi e righe uguali alla versione a mano):
- i tipi con lo stesso nome della versione a mano (2 nella prima, 8 nella seconda) non compaiono nelle fonti ammesse, ma derivano dai nomi della scheda (`SollecitoProposal` → `ProposalFact`, `missingReason` → `MissingReasons`, sezione `Workflows:gestione-solleciti` → `SollecitiWorkflowOptions`);
- le righe uguali sono soprattutto commenti XML standard e frasi dello stile del repository (letto anche in `CreditAgentRefactor`, ammesso); la seconda generazione non è più vicina della prima;
- nessuna lettura dei percorsi vietati nell'elenco dei file letti; la seconda generazione non ha usato `git`.

## Che cosa dicono i buchi

- I buchi della prima generazione riguardavano il **comportamento** (ordine dei controlli, contatori, stati e codici di uscita, testi mancanti): due scelte prudenti divergevano dal riferimento. La versione 0.7 li ha chiusi e la seconda generazione è verde al primo tentativo.
- I buchi della seconda sono **di dettaglio**: forma del prompt di I2 e del suo messaggio di nuovo tentativo, `errorMessage` degli esiti del motore, titoli dei passi nel resoconto e nomi dei passi nei consumi, `pendingQuestion`, tolleranze del confronto delle cifre, limiti sul testo della correzione. Nessuno è coperto dall'oracolo: o si aggiungono alla scheda e agli scenari, o si accetta che restino libertà dello sviluppo.
- I buchi della **piattaforma** sono ricorrenti (limiti del motore registrati dalla capability) o nuovi e utili per chi genera: strumenti di lettura non registrati dalla piattaforma, impostazioni del catalogo non esposte, identità del proprietario del run come stringa, limite di 1000 caratteri della domanda contro i 4000 della scheda, sostituzione del nodo R da parte dell'oracolo non documentata.
