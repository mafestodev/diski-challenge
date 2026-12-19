# Review of the 100-question pack

Completed 19 December 2026 by the AI assistant at the user's request.

87 questions are approved for an initial playtest; 13 need changes; 0 were rejected. All 100 have individual editorial notes. Approval is a review recommendation, not a claim of user testing or exhaustive real-world uniqueness.

## Files and next action

- `review.csv` is the completed review sheet, preserving the generator's columns and source data. All decisions and individual notes are filled in.
- `questions.reviewed.json` mirrors the review statuses and notes into a copy of the question JSON, preserving question IDs and clue/evidence fields. The `difficulty` fields remain unset.
- `decisions.json` records every decision, individual rationale and tentative difficulty estimate. These estimates are editorial judgements, not measured results or an ML classifier.
- `audit.json` records the source audit, per-question dataset ambiguity results, input hashes and decision totals.

Use the reviewed files in this directory for subsequent work. The original generated pack in `../../output/review-pack` remains untouched, including its pending statuses and original hashes. No data has been imported into PostgreSQL or exposed through the frontend. No question/clue IDs, labels or relationships have been rewritten as part of the review.

Before import, resolve held questions or exclude them; bring in the matching dataset player catalogue with the approved bank. Dataset IDs differ from sample IDs. Keep answers and evidence on the server. These are next steps, not work performed by this review.

## What was checked

The audit was implemented separately from the generator's selection functions. It reconstructed positive-minute same-club match rosters from the raw appearances and games tables for every club used by the clues, including players outside the 2,500-player catalogue. It checked names and club IDs against the raw player/club tables, and rebuilt all four-clue intersections using at least one observed match per relationship.

- 100 questions and 400 clues checked.
- 374 unique pair/club evidence records checked.
- 24,073 supporting pair-match records checked against raw match dates, competitions, source URLs and both players' positive minutes.
- Every clue's support count and first/last shared dates reconciled.
- All 100 answers were the sole matches in the reconstructed dataset graph.
- All answer/clue player IDs exist in the generated autocomplete catalogue.
- Original source and generated file hashes verified before review; original files retained without edits.

This validates agreement with the supplied data. It does not independently authenticate every source match on the internet. Targeted external checks were used for suspected missing-history/definition issues and a recent transfer, as documented below.

## Decisions needing attention

| Number | Answer | Required action / reason |
|---|---|---|
| 2 | Erling Haaland | Strong Dortmund/Manchester City combination. Replace the long source club label Fußballclub Red Bull Salzburg with Red Bull Salzburg before use; retain the club ID. |
| 3 | Lionel Messi | Hold for ambiguity: Rafinha also fits the four teammate/club labels when friendlies count. His Alexis Sánchez link is absent from the source graph; a July 2012 Barcelona friendly supplies it. Replace a clue and recheck, or explicitly settle the competitive-match scope before approval. See external finding F1. |
| 8 | Mohamed Salah | Hazard at Chelsea and Van Dijk at Liverpool give useful anchors. Shorten Associazione Sportiva Roma to AS Roma; Wirtz adds a recent-era dependency. |
| 19 | Khvicha Kvaratskhelia | Napoli and PSG make this solvable despite the less familiar Russian spell. Replace the Cyrillic legal club name with Lokomotiv Moscow for the English display. |
| 30 | Paulo Dybala | Replace Associazione Sportiva Roma with AS Roma. Disambiguate the single-name clues Emerson and Wesley by dataset ID and a clear display alias before use; record the aliases without changing identity. Juventus provides the main anchor. |
| 36 | Romelu Lukaku | Good multi-club career puzzle with Chelsea, Inter and Napoli anchors. Replace Associazione Sportiva Roma with AS Roma before publication. |
| 44 | Dele Alli | Tottenham and Everton give a clear route. Shorten Beşiktaş Jimnastik Kulübü to Beşiktaş; retain the club ID. The seven-match Van de Beek link is adequately supported. |
| 60 | Alisson | The Liverpool/Roma path supports a recognisable goalkeeper answer. Replace Associazione Sportiva Roma with AS Roma; Isak adds recent-era knowledge. |
| 64 | Sergej Milinković-Savić | Shorten Società Sportiva Lazio S.p.A. to Lazio and Al-Hilal Saudi Football Club to Al-Hilal. Genk and the five-match Saudi relationship make this a harder puzzle. |
| 72 | Arda Güler | Real Madrid anchors are strong, but João Pedro at Fenerbahce is easy to confuse with other players of that name. Add a consistent birth-year/full-name qualifier using the supplied player ID before use. |
| 73 | Yan Diomande | The answer and three Leipzig clues are relatively specialised for an introductory casual pack. Retain for a separately tested hard pool or replace a clue with a more recognisable supported teammate; do not assume high market value means broad recognition. |
| 87 | Gabriel Jesus | Hold for wording/coverage: City plus Arsenal can suggest Zinchenko as well as Jesus if teammates means overlapping squads. Replace or clarify the Zubimendi discriminator and explicitly restrict the question to competitive co-appearances. The source-only match check is unique, but squad overlap is a different rule. |
| 92 | James Rodríguez | Bayern and Real Madrid provide strong anchors. Replace Olympiakos Syndesmos Filathlon Peiraios with Olympiacos; the six-match Marcelo relationship is brief but supported. |

## External finding F1: Messi / Rafinha ambiguity

Question 3 has Alexis Sánchez at Barcelona, Coutinho at Barcelona, Neymar at PSG and Mbappé at PSG, with Messi as its intended answer. Rafinha (dataset player 129473) already has the latter three relationships in the raw graph: 7, 17 and 31 shared matches respectively. The graph has no Rafinha/Alexis Barcelona co-appearance.

An external match report lists Rafinha and Alexis in Barcelona's starting side against Raja Casablanca on 28 July 2012, a friendly. That gives Rafinha all four relationships when friendlies are eligible. Hold question 3 until a clue is replaced and rechecked, or until the eligible-match rule is explicitly settled. Do not silently rely on players knowing which matches the dataset omits.

Sources:

- [AS match report: Raja Casablanca 0–8 Barcelona](https://as.com/futbol/2012/07/29/mas_futbol/1343512803_850215.html) — starting lineup and friendly classification.
- [FC Barcelona 2–0 Inter, 24 October 2018](https://www.fcbarcelona.com/en/football/first-team/news/893586/fc-barcelona-2-0-inter-milan-three-out-of-three) — additional external confirmation of the Rafinha/Coutinho Barcelona relationship.
- Raw appearances for player 129473 supply the PSG Neymar/Mbappé relationships and their positive-minute support counts; these were rebuilt independently from source, rather than inferred from squad membership.

Question 87 is separately held because the phrase “teammates” can suggest a City/Arsenal overlapping-squad alternative such as Zinchenko. The dataset does not show an alternative fitting all four co-appearance relationships. This is a definition/coverage concern, not a claim that a second competitive-match answer has been proven. Replace the discriminator or make the co-appearance scope clear before use.

## Additional external spot-check

The recent Kanté/Fenerbahce link in question 41 was checked against the club's transfer disclosure dated 4 February 2026: [official KAP disclosure](https://kap.org.tr/tr/Bildirim/1552536). That confirms the transfer; the eleven Kanté/Asensio shared matches are supported by the local appearance records, not by that transfer announcement alone.

## Editorial policy and difficulty

The intended test audience is regular followers of major European club football. Four clues are shown together, with 35 seconds and autocomplete, as in the existing game. Recognisable anchors and a plausible career path matter more than a market-value score. A brief but adequately supported relationship can be useful when other clues give enough help; it does not automatically make a question invalid.

Approved questions use the generator's positive-minute same-club co-appearance interpretation. Unused substitutes and mere overlapping contracts were not counted as proof. The bank still needs an explicit player-facing eligible-match rule before production use; friendlies and historic gaps can produce additional answers. The two held ambiguity/definition cases illustrate this limitation. They do not prove there are no other undiscovered alternatives.

Difficulty estimates are provisional. Current-era questions depend on the supplied snapshot, whose usable club appearances extend through May 2026, rather than on live squads. Avoid repeated answer IDs and too many Arsenal/Liverpool/PSG-heavy questions in one game. This pack remains biased toward high-market-value modern players and is not a balanced all-era bank.

Do not treat the reviewed copy as an import-ready bank. It deliberately retains held questions and source labels so review decisions remain traceable. Apply the recorded changes and rerun checks, or import only the approved subset with the intended naming and match-scope rules. An actual playtest is still needed to calibrate difficulty.
