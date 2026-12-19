# Reviewed application question bank

`transfermarkt-reviewed-v1.json` combines exactly 87 approved questions with the matching 2,500-player catalogue. It is an embedded resource in the Core assembly, loaded once and validated at API startup. It is not copied into `web/public`, the frontend bundle or a static API directory. No question/answer bank endpoint exists.

Generate it from `football-quiz`:

```sh
python3 tools/data-prep/export_approved_pack.py
```

The exporter requires agreement between the reviewed question JSON and review CSV, selects only `approved` rows, validates catalogue identities and evidence links, and records input hashes. It preserves dataset player IDs, clue club IDs and evidence references. The 13 held questions remain excluded even though their answer players may still occur in the full autocomplete catalogue as possible guesses or clues.

The runtime asset contains answer IDs and evidence references privately. Full match evidence stays in the offline review pack. Public rounds contain four player/club clues, never the answer ID, question ID, evidence references or review notes. At the deadline the public view reveals only the answer's display name. `/api/players?catalog=transfermarkt-reviewed-v1` exposes IDs, names and display names for all 2,500 players, without marking which are answers.

A round's `QuestionBankId` selects both its question definition and catalogue. `sample-v1` remains supported for historical rounds; replay starts a new game using the current bank. Question selection excludes questions used in the current game and prefers questions never seen in the room. After the room has seen all questions, prior-game questions may recur, while the current game still has no repeats.

A published bank version must remain immutable. The exporter rejects overwriting an existing destination with different content. For a later bank, use a new bank ID and asset filename, add it to the `QuestionBanks` version lookup, and update the current-bank selection. Retain every version referenced by saved rounds. Do not change player IDs or overwrite an old version to correct a question.

The clue rule is competitive club co-appearance: both players recorded positive minutes for the same club in the same match. Friendlies, national-team matches, and merely sharing an unused-substitute bench do not count. It does not establish overlapping minutes. Difficulty estimates from review are not used for selection yet; runtime selection is random among eligible questions.
