import importlib.util,json,tempfile,unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location('doc_checks',ROOT/'tools/check-docs.py');module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module)

class DocumentationTests(unittest.TestCase):
    def test_repository_links_and_topics(self):
        result=module.check(ROOT);self.assertTrue(result['passed'],result['findings'])
    def test_missing_and_outside_links_fail(self):
        with tempfile.TemporaryDirectory() as folder:
            root=Path(folder);(root/'README.md').write_text('[missing](missing.md)\n![outside](../outside.png)',encoding='utf-8')
            result=module.check(root);self.assertFalse(result['passed']);self.assertEqual(2,len(result['findings']))
    def test_topics_are_real_github_shape(self):
        with tempfile.TemporaryDirectory() as folder:
            root=Path(folder);(root/'.github').mkdir();(root/'.github/repository-metadata.json').write_text(json.dumps({'topics':['Invalid Topic']}),encoding='utf-8')
            self.assertFalse(module.check(root)['passed'])
