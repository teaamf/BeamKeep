from pathlib import Path
from zipfile import ZipFile
import xml.etree.ElementTree as ET
import json
import os
import re

root = Path(__file__).resolve().parents[1]
output = root / "docs" / "design-review" / "sources"
output.mkdir(parents=True, exist_ok=True)
names = ["emotional_design_agentic_advice", "designing_interfaces_agentic_advice",
         "universal_principles_of_design_agentic_advice", "pragmatic_programmer_human_vs_agentic_advice"]
ns = {"w": "http://schemas.openxmlformats.org/wordprocessingml/2006/main"}
for name in names:
    source = Path(os.environ.get("BEAMKEEP_DESIGN_ADVICE_DIR") or (Path.home() / "Downloads")) / (name + ".docx")
    with ZipFile(source) as archive:
        xml = ET.fromstring(archive.read("word/document.xml"))
        lines = []
        for paragraph in xml.findall(".//w:p", ns):
            text = "".join(t.text or "" for t in paragraph.findall(".//w:t", ns))
            if text.strip():
                lines.append(text)
        for part in ("word/footnotes.xml", "word/endnotes.xml", "word/comments.xml"):
            if part in archive.namelist():
                extra = ET.fromstring(archive.read(part))
                lines += [part] + ["".join(t.text or "" for t in p.findall(".//w:t", ns)) for p in extra.findall(".//w:p", ns)]
    target = output / (name + ".txt")
    target.write_text("\n".join(lines) + "\n", encoding="utf-8")
    print(f"{name}: {len(lines)} paragraphs, {target.stat().st_size} bytes")
    items = []
    if name.startswith("designing_interfaces"):
        for i, line in enumerate(lines):
            if line.isdigit() and i + 5 < len(lines) and lines[i + 1] in ("Principle", "Pattern"):
                items.append(dict(number=int(line), title=lines[i+2], advice=lines[i+4], interpretation=lines[i+5]))
    else:
        expression = r"^(\d+)\. (.+)$" if name.startswith("emotional") else r"^(?:Tip )?(\d+) [—–] (.+)$"
        for i, line in enumerate(lines):
            match = re.match(expression, line)
            if match:
                following = lines[i+1:i+4]
                items.append(dict(number=int(match[1]), title=match[2],
                    advice=next(x.split(": ", 1)[1] for x in following if x.startswith("Book advice:")),
                    interpretation=next(x.split(": ", 1)[1] for x in following if x.startswith(("Agentic view:", "Agentic development:")))))
    expected = 122 if name.startswith("designing") else 128 if name.startswith("emotional") else 200 if name.startswith("universal") else 100
    assert [x["number"] for x in items] == list(range(1, expected + 1)), (name, len(items))
    (output / (name + ".json")).write_text(json.dumps(items, indent=2, ensure_ascii=False), encoding="utf-8")
    (output / (name + "-review.txt")).write_text("\n".join(f'{x["number"]}. {x["title"]} | {x["advice"]} | {x["interpretation"]}' for x in items), encoding="utf-8")
    print(f"Validated {len(items)} consecutive advice units")
