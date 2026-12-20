#!/usr/bin/env python3
"""Build a deterministic, private Transfermarkt question pack for human review."""
from __future__ import annotations

import argparse
import csv
import gzip
import hashlib
import itertools
import json
import random
import shutil
import tempfile
from collections import Counter, defaultdict
from dataclasses import dataclass
from datetime import date
from pathlib import Path

VERSION = "1.0.0"


@dataclass(frozen=True, slots=True)
class Player:
    id: int
    name: str
    peak_value: int
    nationality: str
    birth_year: str
    current_club: str


@dataclass(frozen=True, slots=True)
class Game:
    id: int
    date: str
    competition: str
    home: int
    away: int
    kind: str
    url: str


def open_csv(path: Path):
    opener = gzip.open if path.suffix == ".gz" else open
    return opener(path, "rt", encoding="utf-8-sig", newline="")


def source_file(directory: Path, name: str) -> Path:
    for filename in (name + ".csv", name + ".csv.gz"):
        path = directory / filename
        if path.is_file():
            return path
    raise ValueError(f"Missing {name}.csv or {name}.csv.gz in {directory}")


def read_rows(path: Path, required: set[str]):
    with open_csv(path) as handle:
        reader = csv.DictReader(handle, strict=True)
        missing = required - set(reader.fieldnames or [])
        if missing:
            raise ValueError(f"{path.name} is missing columns: {', '.join(sorted(missing))}")
        for line, row in enumerate(reader, start=2):
            if None in row or any(row[column] is None for column in required):
                raise ValueError(f"{path.name}, record {line}: invalid column count")
            yield row


def unique_insert(mapping: dict, key, value, source: str):
    if key in mapping:
        raise ValueError(f"Duplicate ID {key} in {source}")
    mapping[key] = value


def load_data(directory: Path):
    sources = {name: source_file(directory, name) for name in ("players", "clubs", "games", "appearances")}
    players = {}
    for row in read_rows(sources["players"], {"player_id", "name", "highest_market_value_in_eur"}):
        pid = int(row["player_id"])
        player = Player(pid, row["name"].strip(), int(row["highest_market_value_in_eur"] or 0),
                        row.get("country_of_citizenship", "") or "",
                        (row.get("date_of_birth", "") or "")[:4],
                        row.get("current_club_name", "") or "")
        if not player.name:
            raise ValueError(f"Player {pid} has no name")
        unique_insert(players, pid, player, sources["players"].name)

    clubs = {}
    for row in read_rows(sources["clubs"], {"club_id", "name"}):
        unique_insert(clubs, int(row["club_id"]), row["name"].strip(), sources["clubs"].name)

    games = {}
    game_columns = {"game_id", "date", "competition_id", "competition_type", "home_club_id", "away_club_id"}
    for row in read_rows(sources["games"], game_columns):
        gid = int(row["game_id"])
        game = Game(gid, row["date"], row["competition_id"], int(row["home_club_id"]),
                    int(row["away_club_id"]), row["competition_type"], row.get("url", "") or "")
        unique_insert(games, gid, game, sources["games"].name)

    rosters = defaultdict(dict)
    appearances = Counter()
    checks = Counter()
    columns = {"game_id", "player_club_id", "player_id", "minutes_played", "date"}
    for row in read_rows(sources["appearances"], columns):
        checks["appearance_rows"] += 1
        gid, cid, pid = int(row["game_id"]), int(row["player_club_id"]), int(row["player_id"])
        game = games.get(gid)
        if game is None:
            checks["missing_game"] += 1
            continue
        if pid not in players:
            checks["missing_player"] += 1
            continue
        if game.kind == "national_team_competition":
            checks["national_team_rows"] += 1
            continue
        if cid not in (game.home, game.away):
            checks["team_not_in_game"] += 1
            continue
        if cid not in clubs:
            checks["missing_club"] += 1
            continue
        if row["date"] != game.date:
            checks["date_mismatch"] += 1
            continue
        date.fromisoformat(game.date)
        minutes = int(row["minutes_played"] or 0)
        if minutes <= 0:
            checks["nonpositive_minutes"] += 1
            continue
        roster = rosters[(gid, cid)]
        if pid in roster:
            if roster[pid] != minutes:
                raise ValueError(f"Conflicting appearance minutes for player {pid}, game {gid}, club {cid}")
            checks["duplicate_appearances"] += 1
            continue
        roster[pid] = minutes
        appearances[pid] += 1
        checks["usable_club_appearances"] += 1

    ranked = sorted(appearances, key=lambda pid: (-players[pid].peak_value, -appearances[pid], pid))
    return players, clubs, games, rosters, ranked, checks, sources


def build_relationships(rosters: dict, pool: set[int]):
    relationships = defaultdict(Counter)
    for (_, club_id), roster in sorted(rosters.items()):
        for clue_id in sorted(roster.keys() & pool):
            for answer_id in roster:
                if answer_id != clue_id:
                    relationships[(clue_id, club_id)][answer_id] += 1
    return relationships


def matching_answers(keys, observed: dict) -> set[int]:
    sets = sorted((observed[key] for key in keys), key=len)
    return set(sets[0]).intersection(*sets[1:])


def choose_questions(players, ranked, relationships, count, seed, draws, minimum_matches):
    observed = {key: frozenset(counter) for key, counter in relationships.items()}
    options = defaultdict(list)
    pool = set(ranked)
    for key, counter in relationships.items():
        for answer_id, shared in counter.items():
            if answer_id in pool and shared >= minimum_matches:
                options[answer_id].append(key)

    selected = []
    diagnostics = Counter()
    for answer_id in ranked:
        eligible = sorted(options[answer_id],
                          key=lambda key: (-players[key[0]].peak_value, -relationships[key][answer_id], key))
        if len({pid for pid, _ in eligible}) < 4:
            diagnostics["answers_without_four_clue_players"] += 1
            continue
        by_club = defaultdict(list)
        for key in eligible:
            by_club[key[1]].append(key)
        if len(by_club) < 4:
            diagnostics["answers_without_four_clubs"] += 1
            continue
        clubs = sorted(by_club)
        rng = random.Random(f"{seed}:{answer_id}")
        combinations = set()
        # Tiny fixtures and short careers can be searched exhaustively.
        if len(eligible) <= 12:
            combinations.update(itertools.combinations(eligible, 4))
        else:
            for _ in range(draws):
                picked_clubs = rng.sample(clubs, 4)
                combo = tuple(sorted(rng.choice(by_club[cid][:12]) for cid in picked_clubs))
                combinations.add(combo)

        best = None
        best_score = None
        for keys in sorted(combinations):
            if len({pid for pid, _ in keys}) != 4:
                continue
            if len({cid for _, cid in keys}) != 4:
                continue
            diagnostics["candidate_combinations_checked"] += 1
            # Use every observed match for ambiguity; the five-match threshold only selects clues.
            if matching_answers(keys, observed) != {answer_id}:
                diagnostics["ambiguous_combinations_rejected"] += 1
                continue
            diagnostics["unique_combinations_found"] += 1
            score = (sum(players[pid].peak_value for pid, _ in keys),
                     min(min(relationships[key][answer_id], 30) for key in keys), keys)
            if best_score is None or score > best_score:
                best, best_score = keys, score
        if best is not None:
            selected.append((answer_id, best))
            if len(selected) == count:
                return selected, diagnostics
        else:
            diagnostics["answers_without_unique_combination_in_search"] += 1
    raise ValueError(f"Found {len(selected)} reviewable answers; requested {count}. "
                     "Try a larger pool or more candidate draws.")


def evidence_id(first: int, second: int, club_id: int) -> str:
    left, right = sorted((first, second))
    return f"pair-{left}-{right}-club-{club_id}"


def collect_evidence(selected, rosters, games, clubs):
    wanted = defaultdict(set)
    for answer_id, clues in selected:
        for clue_id, cid in clues:
            wanted[cid].add(tuple(sorted((answer_id, clue_id))))
    evidence = {}
    for (gid, cid), roster in sorted(rosters.items()):
        for left, right in sorted(wanted.get(cid, ())):
            if left not in roster or right not in roster:
                continue
            key = evidence_id(left, right, cid)
            entry = evidence.setdefault(key, {
                "id": key, "player_ids": [left, right], "club_id": cid, "club_name": clubs[cid], "matches": [],
            })
            game = games[gid]
            entry["matches"].append({
                "game_id": gid, "date": game.date, "competition_id": game.competition,
                "url": game.url or None,
                "minutes_played": {str(left): roster[left], str(right): roster[right]},
            })
    for entry in evidence.values():
        entry["matches"].sort(key=lambda game: (game["date"], game["game_id"]))
        entry["shared_matches_count"] = len(entry["matches"])
    return evidence


def build_questions(selected, players, clubs, relationships, evidence):
    questions = []
    for answer_id, keys in selected:
        canonical = json.dumps([answer_id, keys], separators=(",", ":"))
        digest = hashlib.sha256(canonical.encode()).hexdigest()[:16]
        clues = []
        for teammate_id, cid in keys:
            key = evidence_id(answer_id, teammate_id, cid)
            matches = evidence[key]["matches"]
            if len(matches) != relationships[(teammate_id, cid)][answer_id]:
                raise ValueError(f"Evidence count differs from relationship count for {key}")
            clues.append({
                "player_id": teammate_id, "player_name": players[teammate_id].name,
                "club_id": cid, "club_name": clubs[cid], "shared_matches_count": len(matches),
                "first_shared_match": matches[0]["date"], "last_shared_match": matches[-1]["date"],
                "evidence_id": key,
            })
        questions.append({
            "id": f"tm-{answer_id}-{digest}", "answer_player_id": answer_id,
            "answer_name": players[answer_id].name, "clues": clues,
            "review_status": "pending", "review_notes": "", "difficulty": None,
            "selection": {
                "answer_peak_market_value_eur": players[answer_id].peak_value,
                "distinct_clubs": len({cid for _, cid in keys}),
                "observed_matching_answer_ids": [answer_id],
            },
        })
    return questions


def catalog(players, ranked):
    names = Counter(players[pid].name for pid in ranked)
    result = []
    for pid in sorted(ranked, key=lambda value: (players[value].name.casefold(), value)):
        player = players[pid]
        label = player.name
        if names[player.name] > 1:
            context = " · ".join(value for value in
                                 (player.nationality, player.birth_year, player.current_club) if value)
            label += f" · {context} · #{pid}" if context else f" · #{pid}"
        result.append({"id": pid, "name": player.name, "displayName": label})
    return result


def write_json(path: Path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def generate(input_dir: Path, output_dir: Path, count=100, pool_size=2500, seed=20261219,
             draws=150, minimum_matches=5):
    if min(count, pool_size, draws, minimum_matches) < 1:
        raise ValueError("Count, pool size, draws, and minimum matches must be positive")
    if output_dir.exists() and any(output_dir.iterdir()):
        raise ValueError(f"Output directory is not empty: {output_dir}. Choose a new directory to preserve reviews.")
    print("Reading and validating the four source tables…", flush=True)
    players, clubs, games, rosters, ranked, checks, sources = load_data(input_dir)
    universe_size = len(ranked)
    ranked = ranked[:pool_size]
    if len(ranked) < 5:
        raise ValueError("At least five players with club appearances are required")
    print(f"Building relationships for {len(ranked)} shortlisted players…", flush=True)
    relationships = build_relationships(rosters, set(ranked))
    print("Sampling distinct clues and checking all observed alternative answers…", flush=True)
    selected, diagnostics = choose_questions(players, ranked, relationships, count, seed, draws, minimum_matches)
    print("Collecting the full shared-match evidence…", flush=True)
    evidence = collect_evidence(selected, rosters, games, clubs)
    questions = build_questions(selected, players, clubs, relationships, evidence)

    output_dir.parent.mkdir(parents=True, exist_ok=True)
    staging = Path(tempfile.mkdtemp(prefix=".question-pack-", dir=output_dir.parent))
    try:
        write_json(staging / "questions.review.json", {"schema_version": 1, "questions": questions})
        write_json(staging / "players.json", catalog(players, ranked))
        with (staging / "match-evidence.jsonl").open("w", encoding="utf-8") as handle:
            for key in sorted(evidence):
                handle.write(json.dumps(evidence[key], ensure_ascii=False, sort_keys=True) + "\n")
        headers = ["question_id", "review_status", "review_notes", "answer_player_id", "answer_name", "distinct_clubs"]
        for number in range(1, 5):
            headers.extend(f"clue_{number}_{field}" for field in
                           ("player", "club", "shared_matches", "evidence_id"))
        with (staging / "review.csv").open("w", encoding="utf-8-sig", newline="") as handle:
            writer = csv.DictWriter(handle, fieldnames=headers)
            writer.writeheader()
            for question in questions:
                row = {"question_id": question["id"], "review_status": "pending", "review_notes": "",
                       "answer_player_id": question["answer_player_id"], "answer_name": question["answer_name"],
                       "distinct_clubs": question["selection"]["distinct_clubs"]}
                for number, clue in enumerate(question["clues"], start=1):
                    row.update({f"clue_{number}_player": clue["player_name"], f"clue_{number}_club": clue["club_name"],
                                f"clue_{number}_shared_matches": clue["shared_matches_count"],
                                f"clue_{number}_evidence_id": clue["evidence_id"]})
                writer.writerow(row)
        fingerprints = []
        for name, path in sorted(sources.items()):
            with path.open("rb") as handle:
                digest = hashlib.file_digest(handle, "sha256").hexdigest()
            fingerprints.append({"table": name, "file": path.name, "bytes": path.stat().st_size, "sha256": digest})
        outputs = {}
        for path in sorted(staging.iterdir()):
            outputs[path.name] = hashlib.sha256(path.read_bytes()).hexdigest()
        manifest = {
            "schema_version": 1, "generator_version": VERSION,
            "settings": {"count": count, "pool_size": pool_size, "seed": seed, "candidate_draws": draws,
                         "minimum_shared_matches": minimum_matches, "clues_per_question": 4},
            "sources": fingerprints, "checks": dict(sorted(checks.items())),
            "search": dict(sorted(diagnostics.items())),
            "observed_club_players": universe_size, "catalog_players": len(ranked),
            "question_count": len(questions), "evidence_relationships": len(evidence),
            "evidence_definition": "Both players appeared in the same match for the same club; minute overlap is not established.",
            "review_required": True, "files_sha256": outputs,
        }
        write_json(staging / "manifest.json", manifest)
        if output_dir.exists():
            output_dir.rmdir()  # Only an empty directory is accepted.
        staging.replace(output_dir)
    except BaseException:
        shutil.rmtree(staging, ignore_errors=True)
        raise
    print(f"Wrote {len(questions)} questions and {len(evidence)} evidence records to {output_dir}", flush=True)
    return manifest


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--input", type=Path, default=Path(__file__).resolve().parents[2] / "transfermarkt-datasets")
    parser.add_argument("--output", type=Path, default=Path(__file__).resolve().parent / "output" / "review-pack")
    parser.add_argument("--count", type=int, default=100)
    parser.add_argument("--pool-size", type=int, default=2500)
    parser.add_argument("--seed", type=int, default=20261219)
    parser.add_argument("--draws", type=int, default=150)
    parser.add_argument("--min-shared-matches", type=int, default=5)
    args = parser.parse_args()
    try:
        generate(args.input.resolve(), args.output.resolve(), args.count, args.pool_size,
                 args.seed, args.draws, args.min_shared_matches)
    except (ValueError, OSError, csv.Error) as error:
        parser.exit(1, f"Generation failed: {error}\n")


if __name__ == "__main__":
    main()
