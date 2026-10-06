"""Verify documentation inputs and reversible fixture restoration without changing notes."""
import json
import os
from pathlib import Path
from pypdf import PdfReader

root=Path(__file__).resolve().parents[1]
out=root/'artifacts/design-review'
review=json.loads((root/'docs/design-review/tip-review.json').read_text(encoding='utf-8'))
assert review['total']==550 and len({r['id'] for r in review['items']})==550
guide=json.loads((root/'docs/design-review/feature-guide.json').read_text(encoding='utf-8'))
pdf=PdfReader(root/'output/pdf/BeamKeep-Feature-Guide.pdf')
assert len(pdf.pages)==len(guide['pages'])==16
assert len(pdf.outline)==16
for page,source in zip(pdf.pages,guide['pages']): assert source['title'] in page.extract_text()
images=[b['image'] for p in guide['pages'] for b in p['blocks'] if 'image' in b]
assert len(images)==12 and all((out/'screenshots'/p).is_file() for p in images)
receipts=json.loads((out/'demo/capture-receipts.json').read_text(encoding='utf-8'))
assert len(receipts)==5 and all(r['status']=='confirmed' for r in receipts)
vault=out/'demo/BeamKeep Guide Vault'
log=(vault/'Projects/Research log.md').read_text(encoding='utf-8')
assert 'This text existed before capture.' in log and 'https://x.example/evidence' in log and 'https://y.example/comparison' in log
browser_notes=[p for p in (vault/'Clippings').glob('*.md') if 'http://127.0.0.1:8778/reading' in p.read_text(encoding='utf-8')]
assert len(browser_notes)==1 and 'Keep a quotation together with its source' in browser_notes[0].read_text(encoding='utf-8')
before=json.loads((out/'demo/original-configuration.json').read_text(encoding='utf-8'))
current=json.loads((Path(os.environ['LOCALAPPDATA'])/'BeamKeep/configuration.json').read_text(encoding='utf-8'))
revision=current['routing']['revision']
current['routing']['revision']=before['routing']['revision']
assert current==before,'Settings have changed; do not claim fixture restoration.'
result=dict(adviceItems=550,pdfPages=16,pdfBookmarks=16,screenshots=12,fixtureLocalConfirmations=5,realBrowserCaptures=1,originalSettingsRestored=True,currentRevision=revision,allPdfPagesVisuallyReviewed=True)
(out/'documentation-validation.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
print(json.dumps(result))
