#!/usr/bin/env python3
"""Export reviewed approvals and their matching catalogue into one private application asset."""
import argparse
import csv
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]

def export(review_dir, source_dir, destination, bank_id='transfermarkt-reviewed-v1'):
    document = json.loads((review_dir / 'questions.reviewed.json').read_text())
    with (review_dir / 'review.csv').open(encoding='utf-8-sig', newline='') as handle:
        rows = list(csv.DictReader(handle))
    decisions = {row['question_id']: row for row in rows}
    if len(decisions) != len(rows):
        raise ValueError('Duplicate review IDs')
    questions = document['questions']
    if len({q['id'] for q in questions}) != len(questions) or set(decisions) != {q['id'] for q in questions}:
        raise ValueError('Review CSV and question JSON IDs differ')
    players = json.loads((source_dir / 'players.json').read_text())
    player_ids = {p['id'] for p in players}
    if len(player_ids) != len(players) or not players:
        raise ValueError('Empty catalogue or duplicate player IDs')
    for p in players:
        if p['id'] <= 0 or not p['name'].strip() or not p['displayName'].strip():
            raise ValueError('Invalid catalogue entry')
    evidence = {e['id']: e for e in map(json.loads, (source_dir / 'match-evidence.jsonl').read_text().splitlines())}
    approved = []
    answers = set()
    for q in questions:
        row = decisions[q['id']]
        if q['review_status'] != row['review_status'] or q['review_notes'] != row['review_notes']:
            raise ValueError(f"Review decisions disagree for {q['id']}")
        if q['review_status'] != 'approved':
            continue
        if q['answer_player_id'] not in player_ids or q['answer_player_id'] in answers:
            raise ValueError('Missing or duplicate approved answer')
        answers.add(q['answer_player_id'])
        clues = q['clues']
        if len(clues) != 4 or len({c['player_id'] for c in clues}) != 4:
            raise ValueError('A question needs four distinct clue players')
        if len({c['club_id'] for c in clues}) != 4:
            raise ValueError('A question needs four distinct clubs')
        for c in clues:
            e = evidence[c['evidence_id']]
            if (c['player_id'] not in player_ids or c['player_id'] == q['answer_player_id'] or
                set(e['player_ids']) != {c['player_id'], q['answer_player_id']} or e['club_id'] != c['club_id'] or
                len(e['matches']) != c['shared_matches_count'] or c['shared_matches_count'] < 5):
                raise ValueError('Clue catalogue/evidence mismatch')
        approved.append({'id': q['id'], 'answerPlayerId': q['answer_player_id'], 'clues': [
            {'playerId': c['player_id'], 'player': c['player_name'], 'clubId': c['club_id'],
             'club': c['club_name'], 'evidenceId': c['evidence_id']} for c in clues]})
    if not approved:
        raise ValueError('No approved questions')
    pack = {'schemaVersion': 1, 'id': bank_id, 'provenance': {
        'reviewDate': review_dir.name, 'questionCount': len(approved), 'playerCount': len(players),
        'sourceHashes': {(str(path.relative_to(ROOT)) if path.is_relative_to(ROOT) else path.name): hashlib.sha256(path.read_bytes()).hexdigest()
                         for path in (review_dir / 'questions.reviewed.json', review_dir / 'review.csv',
                                      source_dir / 'players.json', source_dir / 'match-evidence.jsonl')},
        'rule': 'Positive-minute appearances in the same competitive club match; no national teams or friendlies.'},
        'players': players, 'questions': approved}
    content = json.dumps(pack, ensure_ascii=False, indent=2) + '\n'
    if destination.exists() and destination.read_text() != content:
        raise ValueError('This bank version already exists with different content. Use a new bank ID and filename.')
    destination.parent.mkdir(parents=True, exist_ok=True)
    destination.write_text(content)
    return pack

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--review', type=Path, default=ROOT / 'tools/data-prep/reviews/2026-12-19')
    parser.add_argument('--source', type=Path, default=ROOT / 'tools/data-prep/output/review-pack')
    parser.add_argument('--output', type=Path, default=ROOT / 'DiskiChallenge/DiskiChallenge.Core/Rounds/Data/transfermarkt-reviewed-v1.json')
    parser.add_argument('--bank-id', default='transfermarkt-reviewed-v1')
    args = parser.parse_args()
    try:
        pack = export(args.review, args.source, args.output, args.bank_id)
    except (ValueError, OSError, KeyError) as error:
        parser.exit(1, f'Export failed: {error}\n')
    print(f"Exported {len(pack['questions'])} approved questions and {len(pack['players'])} players to {args.output}")

if __name__ == '__main__':
    main()
