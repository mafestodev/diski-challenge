import csv
import importlib.util
import json
import sys
import tempfile
import unittest
from collections import Counter
from pathlib import Path

spec = importlib.util.spec_from_file_location('generator', Path(__file__).resolve().parents[1] / 'generate_questions.py')
g = importlib.util.module_from_spec(spec)
sys.modules[spec.name] = g
spec.loader.exec_module(g)


class GeneratorTests(unittest.TestCase):
    def fixture(self, directory):
        tables = {
            'players': ([ 'player_id', 'name', 'highest_market_value_in_eur'],
                        [[i, f'Player {i}', 10000 - i] for i in range(1, 7)]),
            'clubs': (['club_id', 'name'], [[10, 'Club A'], [20, 'Club B'], [30, 'Club C'], [40, 'Club D']]),
            'games': (['game_id', 'date', 'competition_id', 'competition_type', 'home_club_id', 'away_club_id'],
                      [[i + (c // 10 - 1) * 5, f'2020-0{c // 10}-0{i}', 'L1', 'domestic_league', c, 99]
                       for c in (10, 20, 30, 40) for i in range(1, 6)] +
                      [[99, '2020-05-06', 'INT', 'national_team_competition', 10, 20]]),
            'appearances': (['game_id', 'date', 'player_club_id', 'player_id', 'minutes_played'],
                            [[i + (c // 10 - 1) * 5, f'2020-0{c // 10}-0{i}', c, p, 90]
                             for c in (10, 20, 30, 40) for i in range(1, 6) for p in range(1, 6)] +
                            [[99, '2020-05-06', 10, p, 90] for p in range(1, 6)] +
                            [[1, '2020-01-01', 10, 1, 90], [1, '2020-01-01', 10, 6, 0]])
        }
        for table, (headers, rows) in tables.items():
            with (directory / (table + '.csv')).open('w', newline='') as handle:
                writer = csv.writer(handle); writer.writerow(headers); writer.writerows(rows)

    def test_pack_is_reproducible_and_every_clue_has_full_positive_match_evidence(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp); self.fixture(root)
            for output in ('one', 'two'):
                g.generate(root, root / output, count=2, pool_size=5)
            self.assertEqual({p.name: p.read_bytes() for p in (root/'one').iterdir()},
                             {p.name: p.read_bytes() for p in (root/'two').iterdir()})
            questions = json.loads((root/'one/questions.review.json').read_text())['questions']
            evidence = {e['id']: e for e in map(json.loads, (root/'one/match-evidence.jsonl').read_text().splitlines())}
            for q in questions:
                self.assertEqual(4, len({c['player_id'] for c in q['clues']}))
                self.assertEqual(4, len({c['club_id'] for c in q['clues']}))
                self.assertEqual([q['answer_player_id']], q['selection']['observed_matching_answer_ids'])
                self.assertEqual('pending', q['review_status'])
                for c in q['clues']:
                    entry = evidence[c['evidence_id']]
                    self.assertEqual(5, len(entry['matches']))
                    self.assertIn(q['answer_player_id'], entry['player_ids'])
                    self.assertIn(c['player_id'], entry['player_ids'])
                    self.assertTrue(all(min(m['minutes_played'].values()) > 0 for m in entry['matches']))
            manifest=json.loads((root/'one/manifest.json').read_text())
            self.assertEqual(1, manifest['checks']['duplicate_appearances'])
            self.assertEqual(5, manifest['checks']['national_team_rows'])
            self.assertEqual(1, manifest['checks']['nonpositive_minutes'])
            with self.assertRaisesRegex(ValueError, 'not empty'):
                g.generate(root, root/'one', count=2, pool_size=5)

    def test_one_observed_match_can_make_five_match_clues_ambiguous(self):
        players={i: g.Player(i, str(i), 100-i, '', '', '') for i in range(1, 7)}
        relationships={(clue, clue * 10): Counter({1: 5, 6: 1}) for clue in range(2, 6)}
        with self.assertRaisesRegex(ValueError, 'Found 0'):
            g.choose_questions(players, [1,2,3,4,5], relationships, 1, 42, 150, 5)
        self.assertEqual({1,6}, g.matching_answers(list(relationships), {k: set(v) for k,v in relationships.items()}))

    def test_same_club_clues_are_rejected(self):
        players={i: g.Player(i, str(i), 100-i, '', '', '') for i in range(1, 6)}
        relationships={(clue, 10): Counter({1: 5}) for clue in range(2, 6)}
        with self.assertRaisesRegex(ValueError, 'Found 0'):
            g.choose_questions(players, [1,2,3,4,5], relationships, 1, 42, 150, 5)

    def test_conflicting_duplicate_minutes_fail_instead_of_inflating_evidence(self):
        with tempfile.TemporaryDirectory() as temp:
            root=Path(temp); self.fixture(root)
            with (root/'appearances.csv').open('a') as handle:
                handle.write('1,2020-01-01,10,1,45\n')
            with self.assertRaisesRegex(ValueError, 'Conflicting appearance'):
                g.load_data(root)

    def test_duplicate_names_have_distinct_autocomplete_labels(self):
        players={i:g.Player(i, 'Same Name', 0, '', '', '') for i in (1,2)}
        labels=g.catalog(players,[1,2])
        self.assertNotEqual(labels[0]['displayName'], labels[1]['displayName'])

if __name__ == '__main__':
    unittest.main()
