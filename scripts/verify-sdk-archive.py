"""Verify installed SDK files against the SHA-512-pinned Microsoft archive."""
import hashlib
import json
import re
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
version = json.loads((ROOT / 'global.json').read_text())['sdk']['version']
expected = re.search(r"\$sdkHash = '([0-9a-f]{128})'", (ROOT / 'bootstrap.ps1').read_text()).group(1)
archive = ROOT / '.tools' / f'dotnet-sdk-{version}-win-x64.zip'
with archive.open('rb') as stream:
    observed = hashlib.file_digest(stream, 'sha512').hexdigest()
if observed != expected:
    raise SystemExit('Pinned SDK archive hash mismatch')
installed = (ROOT / '.tools' / 'dotnet').resolve()
checked = 0
missing = []
changed = []
with zipfile.ZipFile(archive) as sdk:
    for entry in sdk.infolist():
        if entry.is_dir():
            continue
        target = (installed / entry.filename).resolve()
        if not target.is_relative_to(installed):
            raise SystemExit('Invalid archive member path')
        if not target.is_file():
            missing.append(entry.filename)
            continue
        with sdk.open(entry) as original, target.open('rb') as current:
            if hashlib.file_digest(original, 'sha256').digest() != hashlib.file_digest(current, 'sha256').digest():
                changed.append(entry.filename)
        checked += 1
report = {'sdkVersion': version, 'archiveSha512': observed, 'checkedFiles': checked,
          'missingFiles': missing, 'changedFiles': changed, 'passed': not missing and not changed}
output = ROOT / 'artifacts' / 'production' / 'sdk-integrity.json'
output.parent.mkdir(parents=True, exist_ok=True)
output.write_text(json.dumps(report, indent=2))
print(json.dumps({'checkedFiles': checked, 'missing': len(missing), 'changed': len(changed), 'passed': report['passed']}))
if not report['passed']:
    raise SystemExit(1)
