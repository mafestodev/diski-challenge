# Offline question generator

This tool prepares questions for review. It does not write to PostgreSQL, change the live game, or publish the answers to the frontend. Python 3.11+ and the standard library are sufficient.

From `football-quiz`:

```sh
python3 tools/data-prep/generate_questions.py --count 100
python3 -m unittest discover -s tools/data-prep/tests -v
```

The default input is `transfermarkt-datasets`. The tool accepts CSV or gzip CSV for players, clubs, games and appearances, preferring plain CSV when both exist. The default output is `tools/data-prep/output/review-pack`. To generate another version, use a new directory:

```sh
python3 tools/data-prep/generate_questions.py --count 100 --seed 20261219 --output tools/data-prep/output/review-pack-v2
```

A nonempty output directory is rejected so running the tool cannot overwrite review work. Generated output is ignored by Git; keep a backup of reviewed packs.

## How generation works

1. Validate the source tables. Keep positive-minute club appearances whose game, player, club and dates agree. Exclude national team games and unknown clubs. Identical appearances count once; conflicting duplicates fail.
2. Rank players by peak market value, then appearance count, then ID. Shortlist 2,500 for answers and clue players. This is a recognition proxy, not a difficulty classifier. The initial pack deliberately favours well-known, valuable players and is not a representative difficulty sample.
3. Build teammate relationships from appearances in the same match for the same club. Each clue requires at least five shared matches. This proves co-appearance, not overlapping minutes on the pitch.
4. Sample up to 150 combinations per eligible answer from a shortlist favouring valuable clue players while retaining club diversity. Use four distinct clue players, and at least two clubs where the eligible relationships permit it. Prefer up to three clubs, then clue-player market values, then stronger match support. Tiny shortlists are searched exhaustively.
5. Reject a combination if another observed player fits all four player/club relationships. Ambiguity is checked against all 28,487 usable club players in this snapshot, including those outside the shortlist and those with only one shared match. Uniqueness is relative to this dataset; missing seasons or leagues can hide real alternatives.
6. Keep one question per answer and stop at the requested count. Stable IDs, fixed seed, sorted processing and source/output hashes make runs reproducible for the same source files and Python runtime.

The search is bounded: not finding a question does not prove no valid combination exists. `--pool-size`, `--draws`, `--min-shared-matches`, `--seed`, `--input` and `--output` control the run.

## Review the pack

- `review.csv`: start here. Set `review_status` to `approved`, `rejected` or `needs_changes`, and explain decisions in `review_notes`. The CSV is the review decision sheet; it is not automatically synced back into JSON.
- `questions.review.json`: full questions, stable IDs, answer IDs, four clues, support counts, first/last shared dates and evidence references. All begin as `pending`; difficulty remains unset.
- `match-evidence.jsonl`: one JSON object per teammate pair and club, with every supporting game ID, date, competition, source URL and both players' positive minutes. Shared evidence is deduplicated between questions.
- `players.json`: proposed autocomplete catalogue with stable dataset player IDs and distinct display labels for duplicate names. Its catalogue is now embedded alongside the approved question bank for new games.
- `manifest.json`: settings, source hashes, excluded-row counts, search diagnostics, output hashes and evidence definition.

For each question, review whether the four clues feel fair, whether the clubs and names are readable, and whether a famous alternative may be missing from the data. Follow an evidence ID into `match-evidence.jsonl` and open its match URLs when checking a relationship. A genuinely overlapping-minute requirement would need additional reliable event/substitution data.

The current pack contains 100 pending questions, 400 clues and 374 unique pair/club evidence records. Future integration should validate approved decisions, import a versioned server-side question bank and its player catalogue together, and keep answers/evidence out of public round payloads. Dataset IDs differ from the app's sample IDs: never replace only the player catalogue. Review and application export are separate steps. No ML classifier is introduced here.

## Export the completed review into the app

The completed review is in `reviews/2026-12-19`: 87 approved and 13 held questions. Run `python3 tools/data-prep/export_approved_pack.py` from `football-quiz` to reproduce the immutable application bank. The exporter verifies CSV/JSON review agreement, references, catalogue membership and shared-match counts; it excludes held questions and keeps the full matching catalogue. Re-running with unchanged inputs is safe. Different content requires a new bank ID and output filename.

The generated application asset is embedded privately in Core; it is not a frontend asset or a PostgreSQL import. Full evidence remains offline. See `../../DiskiChallenge/DiskiChallenge.Core/Rounds/Data/README.md` for the running-app flow and version-retention rules.
