import csv
import importlib.util
import json
import tempfile
import unittest
from pathlib import Path

spec = importlib.util.spec_from_file_location('pack_export', Path(__file__).resolve().parents[1] / 'export_approved_pack.py')
module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(module)


class ExportTests(unittest.TestCase):
    def fixture(self, directory):
        review=directory/'review';source=directory/'source';review.mkdir();source.mkdir()
        clues=[{'player_id':i,'player_name':f'Player {i}','club_id':i*10,'club_name':f'Club {i}',
                'evidence_id':f'pair-1-{i}-club-{i*10}','shared_matches_count':5} for i in range(2,6)]
        questions=[{'id':'approved-q1','answer_player_id':1,'review_status':'approved','review_notes':'Fair question','clues':clues},
                   {'id':'held-q2','answer_player_id':2,'review_status':'needs_changes','review_notes':'Ambiguous','clues':clues}]
        (review/'questions.reviewed.json').write_text(json.dumps({'questions':questions}))
        with (review/'review.csv').open('w',newline='') as handle:
            writer=csv.DictWriter(handle,fieldnames=['question_id','review_status','review_notes']);writer.writeheader()
            writer.writerows({'question_id':q['id'],'review_status':q['review_status'],'review_notes':q['review_notes']} for q in questions)
        players=[{'id':i,'name':f'Player {i}','displayName':f'Player {i}'} for i in range(1,7)]
        (source/'players.json').write_text(json.dumps(players))
        with (source/'match-evidence.jsonl').open('w') as handle:
            for i in range(2,6):
                handle.write(json.dumps({'id':f'pair-1-{i}-club-{i*10}','player_ids':[1,i],'club_id':i*10,'matches':[{'game_id':j} for j in range(5)]})+'\n')
        return review,source,questions

    def test_exports_only_approvals_and_retains_the_full_catalogue_and_evidence_references(self):
        with tempfile.TemporaryDirectory() as temp:
            directory=Path(temp);review,source,_=self.fixture(directory)
            output=directory/'bank.json';pack=module.export(review,source,output,'test-v1')
            self.assertEqual(['approved-q1'],[q['id'] for q in pack['questions']])
            self.assertEqual(6,len(pack['players']))
            self.assertEqual('pair-1-2-club-20',pack['questions'][0]['clues'][0]['evidenceId'])
            before=output.read_bytes();module.export(review,source,output,'test-v1');self.assertEqual(before,output.read_bytes())
            with self.assertRaisesRegex(ValueError,'different content'):
                module.export(review,source,output,'test-v2')
            self.assertEqual(before,output.read_bytes())

    def test_disagreement_between_review_files_does_not_export(self):
        with tempfile.TemporaryDirectory() as temp:
            directory=Path(temp);review,source,questions=self.fixture(directory)
            questions[0]['review_status']='needs_changes'
            (review/'questions.reviewed.json').write_text(json.dumps({'questions':questions}))
            with self.assertRaisesRegex(ValueError,'disagree'):
                module.export(review,source,directory/'bank.json')
            self.assertFalse((directory/'bank.json').exists())

    def test_missing_catalogue_answer_and_invalid_evidence_are_rejected(self):
        for fault in ('catalogue','evidence'):
            with self.subTest(fault=fault), tempfile.TemporaryDirectory() as temp:
                directory=Path(temp);review,source,questions=self.fixture(directory)
                if fault=='catalogue':
                    players=json.loads((source/'players.json').read_text());(source/'players.json').write_text(json.dumps(players[1:]))
                else:
                    questions[0]['clues'][0]['shared_matches_count']=6
                    (review/'questions.reviewed.json').write_text(json.dumps({'questions':questions}))
                with self.assertRaises(ValueError):module.export(review,source,directory/'bank.json')

if __name__=='__main__':unittest.main()
