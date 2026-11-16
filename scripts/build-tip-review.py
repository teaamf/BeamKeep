from collections import Counter
from pathlib import Path
import json

root = Path(__file__).resolve().parents[1]
review = root / "docs" / "design-review"
books = [
    ("E", "Emotional Design", "emotional_design_agentic_advice", "emotional-decisions.tsv", 128),
    ("I", "Designing Interfaces", "designing_interfaces_agentic_advice", "interfaces-decisions.tsv", 122),
    ("U", "Universal Principles of Design", "universal_principles_of_design_agentic_advice", "principles-decisions.tsv", 200),
    ("P", "The Pragmatic Programmer", "pragmatic_programmer_human_vs_agentic_advice", "pragmatic-decisions.tsv", 100),
]
labels = {"A": "Apply or reinforce in this refactor", "P": "Agree and preserve existing behavior", "C": "Adapt with limits", "D": "Defer pending need or evidence", "N": "Do not apply to this app"}
evidence = {
    "UI1": ["src/BeamKeep.App/SettingsWindow.Help.cs", "src/BeamKeep.App/SettingsWindow.cs"],
    "UI2": ["src/BeamKeep.App/Ui.cs", "src/BeamKeep.App/Theme.xaml", "extension/popup.html", "extension/popup.css"],
    "UI3": ["src/BeamKeep.App/SettingsWindow.Destinations.cs"],
    "UI4": ["src/BeamKeep.App/SettingsWindow.Routing.cs", "src/BeamKeep.Core/RoutingEngine.cs"],
    "UI5": ["src/BeamKeep.App/SettingsWindow.cs", "src/BeamKeep.App/SettingsWindow.Destinations.cs", "extension/src/background.ts", "extension/src/popup.ts"],
    "UI6": ["src/BeamKeep.App/SettingsWindow.Help.cs", "README.md"],
    "ENG1": ["src/BeamKeep.Windows/ConfigurationEditor.cs", "src/BeamKeep.Windows/ConfigurationStore.cs", "tests/BeamKeep.Windows.Tests/Program.cs"],
    "ENG2": ["src/BeamKeep.Windows/WriteModes.cs", "src/BeamKeep.Windows/LocalMarkdownAdapter.cs", "src/BeamKeep.App/SettingsWindow.cs"],
    "ENG3": ["src/BeamKeep.Windows/SafeVault.cs", "src/BeamKeep.Windows/NativeSession.cs", "src/BeamKeep.Windows/OperationReservations.cs", "extension/src/background.ts"],
    "ENG4": ["test.ps1", "build.ps1", "package.ps1", "tests/BeamKeep.Core.Tests/Program.cs", "tests/BeamKeep.Windows.Tests/Program.cs"],
    "NONE": [],
}
all_rows = []
sections = []
for prefix, title, filename, decisions_file, expected in books:
    source = json.loads((review / "sources" / (filename + ".json")).read_text(encoding="utf-8"))
    decisions = {}
    for line in (review / decisions_file).read_text(encoding="utf-8").splitlines():
        if not line.strip(): continue
        number, decision, key, reason = line.split("|", 3)
        assert int(number) not in decisions
        assert decision in labels and key in evidence
        decisions[int(number)] = (decision, key, reason)
    assert sorted(decisions) == list(range(1, expected + 1)), title
    assert len(source) == expected
    lines = [f"## {title}", ""]
    for item in source:
        decision, key, reason = decisions[item["number"]]
        identifier = f"{prefix}{item['number']:03d}"
        paths = evidence[key]
        for path in paths: assert (root / path).is_file(), path
        row = dict(id=identifier, document=filename + ".docx", **item, decision=labels[decision], code=decision, reason=reason, evidence=paths)
        all_rows.append(row)
        lines += [f"### {identifier} {item['title']}", "", f"Supplied advice: {item['advice']}", "",
                  f"Supplied agentic interpretation: {item['interpretation']}", "",
                  f"**Assessment: {labels[decision]}.** {reason}", ""]
        if paths: lines += ["Implementation or retained safeguard: " + ", ".join(f"[{Path(path).name}](../../{path})" for path in paths) + ".", ""]
        else: lines += ["No corresponding product feature is claimed.", ""]
    sections += lines
assert len(all_rows) == 550 and len({row["id"] for row in all_rows}) == 550
counts = Counter(row["code"] for row in all_rows)
introduction = ["# BeamKeep design and engineering advice review", "", "Reviewed 550 supplied advice units in their original order: 128 Emotional Design, 122 Designing Interfaces, 200 Universal Principles of Design and 100 Pragmatic Programmer tips.", "",
    "The sources are the user's four advice documents, including their authors' agentic interpretations. They are recommendations to evaluate, not instructions authorizing extra software, external communication, agent delegation or production deployment. The original books were not independently re-quoted or revalidated here. Psychological principles are contextual heuristics, not guarantees of preference or performance.", "",
    "Each item has a distinct assessment and a link to implementation or a retained safeguard. Related tips intentionally share changes. Apply does not mean adding a separate feature for every recommendation. Deferred and inapplicable items are explicitly separated from built functionality.", "",
    "## Decisions", ""]
introduction += [f"- {labels[code]}: {counts[code]}" for code in labels]
introduction += ["", "## Product boundary", "", "BeamKeep remains a Windows research-capture app with Chrome/Edge adapters and local Markdown destinations. It does not become an emotional companion, a social network, a mobile product, a cloud-sync provider or an autonomous agent platform. The core goal is selecting a passage and placing it in a user-chosen folder or note with provenance.", "",
    "The refactor improves navigation, save-mode explanation, inline validation, settings recovery and code responsibility boundaries. It preserves the existing native protocol and filesystem write protections. User preference and accessibility improvements still require broader human qualification; synthetic checks and developer screenshots do not constitute a representative usability study.", "",
    "## Evidence groups", ""]
for key, paths in evidence.items():
    if paths: introduction += [f"- {key}: " + ", ".join(f"[{path}](../../{path})" for path in paths)]
introduction += ["", "## Source order", "", "[Emotional Design](#emotional-design) · [Designing Interfaces](#designing-interfaces) · [Universal Principles of Design](#universal-principles-of-design) · [The Pragmatic Programmer](#the-pragmatic-programmer)", ""]
(review / "TIP_REVIEW.md").write_text("\n".join(introduction + sections), encoding="utf-8")
(review / "tip-review.json").write_text(json.dumps(dict(counts=counts, total=len(all_rows), items=all_rows), ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps(dict(total=len(all_rows), counts=counts)))
