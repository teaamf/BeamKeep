"""Self-contained illustrated guide using reviewed actual UI screenshots."""
from pathlib import Path
import base64
import html
import sys

root = Path(__file__).resolve().parents[1]
shots = (root / sys.argv[1] / 'screenshots') if len(sys.argv) > 1 else (root / 'artifacts/ui-review-2026-12-01/screenshots')
out = root / 'output/ui/BeamKeep-Visual-Guide.html'
out.parent.mkdir(parents=True, exist_ok=True)


def picture(name, caption, small=False):
    encoded = base64.b64encode((shots / name).read_bytes()).decode('ascii')
    safe = html.escape(caption, quote=True)
    return f'<figure class="{"small" if small else "desktop"}"><button class="zoom" aria-label="Enlarge {safe}"><img src="data:image/png;base64,{encoded}" alt="{safe}" loading="lazy"></button><figcaption>{safe}</figcaption></figure>'


sections = [
    ('start', 'From page to note',
     '<p>Add a place. Connect the browser. Select a passage and use the BeamKeep right-click action, or save directly from Quick capture.</p>'
     + picture('home.png', 'Home overview with configured places and rules')
     + picture('home-compact.png', 'Home at the minimum 840x620 window size')),
    ('quick-capture', 'Quick capture',
     '<p>Save a passage directly from Windows without a browser. Clipboard text is read only when you click Paste from clipboard, and Save note unlocks once a place and passage exist.</p>'
     + picture('capture.png', 'Quick capture ready to save locally')
     + picture('capture-empty.png', 'Quick capture prompts you to add a place on first run')),
    ('places', 'Places',
     '<p>A folder receives new notes. An existing note receives appends. The star sets the default. Check inspects the folder without writing, Send test capture writes a removable setup note, and Remove keeps notes.</p>'
     + picture('places.png', 'Configured places with a starred default')
     + picture('places-test-capture.png', 'Last checked timestamp and removable test note feedback')
     + picture('save-modes-compact.png', 'Choose a save mode using pictures at 840x620')
     + '<table><thead><tr><th>Choice</th><th>Result</th></tr></thead><tbody><tr><td>New note</td><td>One separate file per capture</td></tr><tr><td>One note</td><td>Append to the chosen note · Experimental</td></tr><tr><td>By page</td><td>Group captures from a page · Experimental</td></tr></tbody></table>'),
    ('rules', 'Website to place',
     '<p>Add a rule, enter a website and choose its place. The first enabled match wins. Other sites use the starred default, or ask you to choose. The arrows change rule order.</p>'
     + picture('rules.png', 'Ordered website rules routing domains to configured places')),
    ('browser-capture', 'Browser setup and capture',
     '<p>Check browser setup reads per-user Chrome and Edge native-host registration and tests the host handshake without changing registry keys. In the browser, select text → Right-click → Save selection with BeamKeep (or Ctrl + Shift + Y).</p>'
     + picture('browser.png', 'Browser setup page before checking registration')
     + picture('browser-checked.png', 'Browser setup after read-only Chrome and Edge readiness probe')
     + '<div class="gallery">'
     + picture('popup-ready.png', 'Popup ready to capture', True)
     + picture('popup-chooser.png', 'Choose where the passage goes', True)
     + '</div>'),
    ('results', 'Save results',
     '<p>A check marks a local receipt. A question mark or warning asks you to inspect the note. Check last save reads evidence without resending the passage, and Details auto-expands on rejected, unknown, partial, and unavailable outcomes.</p>'
     + '<div class="gallery">'
     + picture('popup-confirmed.png', 'Original local write confirmed', True)
     + picture('popup-rejected.png', 'Rejected before write with auto-expanded details', True)
     + picture('popup-unknown.png', 'Uncertain save with recovery action', True)
     + picture('popup-partial.png', 'Partial save with inspection guidance', True)
     + picture('popup-unavailable.png', 'Extension unavailable with auto-expanded details', True)
     + '</div>'),
    ('recovery', 'Recovery and corrupt settings',
     '<p>Help keeps recovery files, .previous snapshots, and privacy-safe diagnostic summaries available on demand, while startup corrupt-settings banners protect unreadable configurations across Home, Capture, Places, and Rules.</p>'
     + picture('help.png', 'Help keeps save results and recovery guidance available')
     + picture('help-recovery.png', 'Recovery files expanded with .previous snapshot and diagnostic summary actions')
     + picture('corrupt-places.png', 'Places displays the startup corrupt-settings banner instead of blank setup')
     + picture('corrupt-rules.png', 'Rules displays the startup corrupt-settings banner while preserving files on disk')),
]
nav = ''.join(f'<a href="#{key}">{html.escape(title)}</a>' for key, title, _ in sections)
body = ''.join(f'<section id="{key}"><h2>{title}</h2>{content}</section>' for key, title, content in sections)
css = '''*{box-sizing:border-box}body{margin:0;background:#f3f6f7;color:#192f3b;font:16px/1.65 system-ui,sans-serif}header,main{max-width:1060px;margin:auto;padding:28px}h1{font-size:32px;margin:0 0 12px}h2{font-size:26px;margin:0 0 12px}p{max-width:820px}nav{display:flex;gap:12px;flex-wrap:wrap;padding:18px 0}a{color:#155e54}nav a{border:1px solid #a8b8c1;background:white;border-radius:8px;padding:8px 14px;text-decoration:none}section{margin-bottom:64px;scroll-margin-top:20px}figure{margin:24px 0}figure.desktop{max-width:920px}figure.desktop img{border:1px solid #d8e1e5}figure.small{max-width:340px;margin:14px 0}img{display:block;width:100%;height:auto;border-radius:8px}.zoom{display:block;background:transparent;border:0;padding:0;width:100%;cursor:zoom-in}figcaption{font-size:13px;color:#516471;margin-top:8px}.gallery{display:flex;gap:24px;flex-wrap:wrap;align-items:flex-start}.gallery figure{flex:1 1 260px}table{border-collapse:collapse;width:100%;max-width:820px;background:white}td,th{text-align:left;padding:12px 16px;border:1px solid #d8e1e5}th{background:#e4f1ed}dialog{max-width:96vw;max-height:96vh;border:1px solid #a8b8c1;border-radius:10px;padding:14px}dialog img{max-width:90vw;max-height:82vh;width:auto;height:auto;object-fit:contain}dialog::backdrop{background:#192f3bba}#close{font:inherit;min-height:44px;padding:6px 16px;margin-bottom:12px;border:1px solid #a8b8c1;background:white;border-radius:6px;cursor:pointer}button:focus-visible,a:focus-visible{outline:3px solid #1d66b3;outline-offset:3px}.edition{font-size:13px;color:#516471}@media(max-width:600px){header,main{padding:20px}.gallery{justify-content:center}table{font-size:14px}dialog img{max-width:88vw}}'''
js = '''const dialog=document.querySelector('dialog'),large=dialog.querySelector('img');document.querySelectorAll('.zoom').forEach(button=>button.onclick=()=>{const img=button.querySelector('img');large.src=img.src;large.alt=img.alt;dialog.showModal();});document.querySelector('#close').onclick=()=>dialog.close();'''
document = f'''<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>BeamKeep visual guide</title><style>{css}</style></head><body><header><p class="edition">1 December 2026 · Unsigned alpha build</p><h1>BeamKeep visual guide</h1><p>Selection → Place → Note · Six-page Windows app and extension</p><nav aria-label="Guide sections">{nav}</nav><p class="edition">Windows images show the actual six-page app with isolated synthetic settings at 96 DPI. Popup images use built extension assets and synthetic state responses. These images do not qualify stable Chrome/Edge capture (Q1), Narrator/DPI/high-contrast review (Q2), clean installer lifecycle (Q3), or cloud sync.</p></header><main>{body}<p>The detailed 2 October feature guide in output/pdf remains a historical reference for the earlier five-page UI. This edition reflects the current six-page interface. Experimental-mode limits remain in Browser and Help, and Q1–Q3 remain open.</p></main><dialog aria-label="Enlarged screenshot"><button id="close">Close</button><img alt=""></dialog><script>{js}</script></body></html>'''
out.write_text(document, encoding='utf-8')
print(f'Created {out} with 21 reviewed screenshots and seven feature sections.')
