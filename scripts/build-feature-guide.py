"""Build searchable PDF and self-contained HTML from one reviewed guide source."""
import base64
import html
import json
from pathlib import Path
from xml.sax.saxutils import escape
from reportlab.lib import colors
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, Image, Table, TableStyle, PageBreak, Flowable
from PIL import Image as PILImage
from pypdf import PdfReader

ROOT = Path(__file__).resolve().parents[1]
DATA = json.loads((ROOT/'docs/design-review/feature-guide.json').read_text(encoding='utf-8'))
SHOTS = ROOT/'artifacts/design-review/screenshots'
OUT = ROOT/'output/pdf'
OUT.mkdir(parents=True, exist_ok=True)
pdfmetrics.registerFont(TTFont('Segoe', 'C:/Windows/Fonts/segoeui.ttf'))
pdfmetrics.registerFont(TTFont('SegoeBold', 'C:/Windows/Fonts/segoeuib.ttf'))
pdfmetrics.registerFontFamily('Segoe', normal='Segoe', bold='SegoeBold', italic='Segoe', boldItalic='SegoeBold')
INK = colors.HexColor('#192F3B')
TEAL = colors.HexColor('#155E54')
MUTED = colors.HexColor('#516471')
PALE = colors.HexColor('#F3F6F7')
LINE = colors.HexColor('#D8E1E5')
STYLES = {
    'body': ParagraphStyle('Body', fontName='Segoe', fontSize=10, leading=14.5, textColor=INK, spaceAfter=9),
    'title': ParagraphStyle('Title', fontName='SegoeBold', fontSize=23, leading=28, textColor=INK, spaceAfter=15),
    'sub': ParagraphStyle('Sub', fontName='SegoeBold', fontSize=13, leading=18, textColor=INK, spaceAfter=8, spaceBefore=7),
    'caption': ParagraphStyle('Caption', fontName='Segoe', fontSize=8.5, leading=12, textColor=MUTED, spaceAfter=12),
    'cell': ParagraphStyle('Cell', fontName='Segoe', fontSize=9, leading=12.5, textColor=INK),
    'head': ParagraphStyle('Head', fontName='SegoeBold', fontSize=9, leading=12.5, textColor=colors.white),
    'step': ParagraphStyle('Step', fontName='Segoe', fontSize=10, leading=14.5, textColor=INK, leftIndent=17, firstLineIndent=-17, spaceAfter=6),
}
WIDTH = A4[0]-92

# One graph powers both outputs. Edges describe concrete dependencies and flow.
NODES = [
    ('select', 154, 256, 195, 38, ['Selected browser passage']),
    ('extension', 154, 201, 195, 38, ['Extension / temporary chooser']),
    ('host', 154, 146, 195, 38, ['Windows host + routing']),
    ('settings', 0, 146, 133, 38, ['Settings: rules, default', 'authorized destinations']),
    ('create', 0, 77, 151, 44, ['Create new note', 'one file per capture']),
    ('existing', 176, 77, 151, 44, ['Existing note', 'editable research log']),
    ('source', 352, 77, 151, 44, ['Group by source', 'managed source note']),
    ('reader', 154, 8, 195, 38, ['Local Markdown / note reader']),
]
EDGES = [('select','extension'),('extension','host'),('settings','host'),('host','create'),('host','existing'),('host','source'),('create','reader'),('existing','reader'),('source','reader')]
NODE_BY_ID={n[0]:n for n in NODES}

def endpoints(a,b):
    _,x,y,w,h,_=NODE_BY_ID[a]; _,xx,yy,ww,hh,_=NODE_BY_ID[b]
    if a=='settings': return x+w,y+h/2,xx,yy+hh/2
    return x+w/2,y,xx+ww/2,yy+hh

class FeatureMap(Flowable):
    def __init__(self):
        super().__init__()
        self.width=WIDTH
        self.height=307
    def draw(self):
        c=self.canv
        c.setStrokeColor(MUTED); c.setLineWidth(1)
        for a,b in EDGES:
            x,y,xx,yy=endpoints(a,b); c.line(x,y,xx,yy)
            # Arrowheads stop at the incoming box border.
            if a=='settings': c.line(xx,yy,xx-5,yy+3); c.line(xx,yy,xx-5,yy-3)
            else: c.line(xx,yy,xx-3,yy+5); c.line(xx,yy,xx+3,yy+5)
        for key,x,y,w,h,lines in NODES:
            c.setFillColor(TEAL if key in ('select','reader') else PALE); c.setStrokeColor(LINE)
            c.roundRect(x,y,w,h,6,fill=1,stroke=1)
            c.setFillColor(colors.white if key in ('select','reader') else INK)
            c.setFont('SegoeBold',9)
            for i,line in enumerate(lines): c.drawCentredString(x+w/2,y+h/2+(len(lines)-1)*6-i*12-3,line)

def map_svg():
    parts=['<svg role="img" aria-label="Feature flow: browser selection through extension, Windows routing and three save modes to local Markdown" viewBox="0 0 503 307" xmlns="http://www.w3.org/2000/svg"><defs><marker id="arrow" markerWidth="8" markerHeight="8" refX="7" refY="4" orient="auto"><path d="M0,0 L8,4 L0,8" fill="#516471"/></marker></defs>']
    for a,b in EDGES:
        x,y,xx,yy=endpoints(a,b); parts.append(f'<line x1="{x}" y1="{307-y}" x2="{xx}" y2="{307-yy}" stroke="#516471" marker-end="url(#arrow)"/>')
    for key,x,y,w,h,lines in NODES:
        fill='#155E54' if key in ('select','reader') else '#F3F6F7'; ink='white' if key in ('select','reader') else '#192F3B'
        parts.append(f'<rect x="{x}" y="{307-y-h}" width="{w}" height="{h}" rx="6" fill="{fill}" stroke="#D8E1E5"/>')
        for i,line in enumerate(lines): parts.append(f'<text x="{x+w/2}" y="{307-(y+h/2+(len(lines)-1)*6-i*12-3)}" text-anchor="middle" font-size="9" fill="{ink}">{html.escape(line)}</text>')
    parts.append('</svg>'); return ''.join(parts)

def p(text,style='body'):
    paragraph=Paragraph(escape(text),STYLES[style])
    if style=='title': paragraph.guide_title=text
    return paragraph
def screenshot(block):
    path=SHOTS/block['image']
    with PILImage.open(path) as im: w,h=im.size
    scale=min(block.get('width',WIDTH)/w,block.get('height',340)/h)
    return Image(str(path),width=w*scale,height=h*scale,hAlign='CENTER')

story=[]; html_parts=[]
for number,page in enumerate(DATA['pages'],1):
    if number>1: story.append(PageBreak())
    story.append(p(page['title'],'title'))
    html_parts.append(f'<section id="page-{number}"><p class="eyebrow">{number:02d} / {len(DATA["pages"]):02d}</p><h2>{html.escape(page["title"])}</h2>')
    for block in page['blocks']:
        if 'p' in block:
            story.append(p(block['p'])); html_parts.append(f'<p>{html.escape(block["p"])}</p>')
        elif 'sub' in block:
            story.append(p(block['sub'],'sub')); html_parts.append(f'<h3>{html.escape(block["sub"])}</h3>')
        elif 'steps' in block:
            for i,text in enumerate(block['steps'],1): story.append(p(f'{i}.  {text}','step'))
            story.append(Spacer(1,6)); html_parts.append('<ol>'+''.join(f'<li>{html.escape(t)}</li>' for t in block['steps'])+'</ol>')
        elif 'table' in block:
            rows=block['table']; cols=len(rows[0]); widths=[WIDTH/cols]*cols
            if cols==2: widths=[WIDTH*.31,WIDTH*.69]
            cells=[[p(s,'head' if i==0 else 'cell') for s in row] for i,row in enumerate(rows)]
            table=Table(cells,colWidths=widths,repeatRows=1,hAlign='LEFT')
            table.setStyle(TableStyle([('BACKGROUND',(0,0),(-1,0),TEAL),('ROWBACKGROUNDS',(0,1),(-1,-1),[colors.white,PALE]),('VALIGN',(0,0),(-1,-1),'TOP'),('LEFTPADDING',(0,0),(-1,-1),9),('RIGHTPADDING',(0,0),(-1,-1),9),('TOPPADDING',(0,0),(-1,-1),8),('BOTTOMPADDING',(0,0),(-1,-1),8),('LINEBELOW',(0,1),(-1,-1),.5,LINE)]))
            story.extend([table,Spacer(1,12)])
            html_parts.append('<div class="table-wrap"><table><thead><tr>'+''.join(f'<th>{html.escape(s)}</th>' for s in rows[0])+'</tr></thead><tbody>'+''.join('<tr>'+''.join(f'<td>{html.escape(s)}</td>' for s in row)+'</tr>' for row in rows[1:])+'</tbody></table></div>')
        elif 'image' in block:
            story.extend([screenshot(block),Spacer(1,7),p(block['caption'],'caption')])
            encoded=base64.b64encode((SHOTS/block['image']).read_bytes()).decode()
            with PILImage.open(SHOTS/block['image']) as source_image:
                mime=PILImage.MIME[source_image.format]
            html_parts.append(f'<figure><button type="button" class="screenshot" aria-label="Enlarge screenshot"><img src="data:{mime};base64,{encoded}" alt="{html.escape(block["caption"],quote=True)}" loading="lazy"/></button><figcaption>{html.escape(block["caption"])}</figcaption></figure>')
        elif 'map' in block:
            story.extend([FeatureMap(),Spacer(1,10)]); html_parts.append(map_svg())
        else: raise ValueError(block)
    html_parts.append('</section>')

def footer(c,doc):
    c.saveState(); c.setStrokeColor(LINE); c.line(46,40,A4[0]-46,40)
    c.setFont('Segoe',8); c.setFillColor(MUTED)
    c.drawString(46,27,'BeamKeep | Illustrated feature guide | '+DATA['date'])
    c.drawRightString(A4[0]-46,27,f'{doc.page} / {len(DATA["pages"])}')
    c.restoreState()

class GuideDocument(SimpleDocTemplate):
    def afterFlowable(self, flowable):
        if hasattr(flowable, 'guide_title'):
            key=f'guide-{self.page}'
            self.canv.bookmarkPage(key)
            self.canv.addOutlineEntry(flowable.guide_title,key,level=0)

target=OUT/'BeamKeep-Feature-Guide.pdf'
doc=GuideDocument(str(target),pagesize=A4,rightMargin=46,leftMargin=46,topMargin=42,bottomMargin=55,title=DATA['title'],author='BeamKeep project',subject=DATA['edition'])
doc.build(story,onFirstPage=footer,onLaterPages=footer)
reader=PdfReader(target)
if len(reader.pages)!=len(DATA['pages']): raise RuntimeError(f'Unexpected pagination: {len(reader.pages)} pages for {len(DATA["pages"])} designed sections. Fix overflow before delivery.')
for page,source in zip(reader.pages,DATA['pages']):
    if source['title'] not in page.extract_text(): raise RuntimeError('Page title mismatch')
navigation=''.join(f'<a href="#page-{i}">{i:02d} {html.escape(page["title"])}</a>' for i,page in enumerate(DATA['pages'],1))
css='''*{box-sizing:border-box}html{scroll-behavior:smooth}body{margin:0;font:16px/1.65 "Segoe UI",sans-serif;color:#192f3b;background:#f3f6f7}header{background:#155e54;color:white;padding:48px max(24px,calc((100% - 1000px)/2))}h1{font-size:36px;line-height:1.2;max-width:900px}header p{margin:8px 0}main{max-width:1100px;margin:auto;padding:24px;display:grid;grid-template-columns:230px minmax(0,1fr);gap:28px}nav{position:sticky;top:16px;align-self:start;max-height:94vh;overflow:auto;font-size:13px}nav a{display:block;padding:7px;color:#155e54;text-decoration:none}nav a:hover,nav a:focus{background:#dce9e5;text-decoration:underline}section{background:white;padding:30px;margin-bottom:24px;border:1px solid #d8e1e5;border-radius:10px;scroll-margin-top:16px}h2{font-size:27px;line-height:1.3;margin-top:0}h3{font-size:20px}.eyebrow{font-size:12px;color:#516471;letter-spacing:.1em}figure{margin:24px 0}img{display:block;max-width:100%;max-height:600px;margin:auto;border:1px solid #d8e1e5}figcaption{font-size:13px;color:#516471;margin-top:8px}table{border-collapse:collapse;width:100%;font-size:14px}th{background:#155e54;color:white;text-align:left}td,th{padding:12px;vertical-align:top;border-bottom:1px solid #d8e1e5}tr:nth-child(even){background:#f3f6f7}.table-wrap{overflow:auto}li{margin-bottom:8px}svg{width:100%;font-family:"Segoe UI",sans-serif}a:focus-visible{outline:3px solid #155e54;outline-offset:3px}@media(max-width:820px){main{display:block}nav{position:static;max-height:none;margin-bottom:24px}section{padding:20px}h1{font-size:29px}}@media print{nav,header{display:none}main{display:block;padding:0}section{page-break-before:always;border:0}section:first-child{page-break-before:auto}}'''
css+='''.screenshot{display:block;border:0;background:transparent;width:100%;padding:0;cursor:zoom-in}.screenshot:focus-visible{outline:3px solid #155e54;outline-offset:4px}dialog{border:1px solid #d8e1e5;border-radius:10px;max-width:96vw;max-height:96vh;padding:18px}dialog::backdrop{background:#192f3bc9}dialog img{max-width:90vw;max-height:80vh}dialog button{display:block;margin:0 0 12px auto;padding:8px 16px;font:inherit}'''
zoom='''<dialog aria-label="Enlarged screenshot"><button type="button" id="close-image">Close screenshot</button><img alt=""/></dialog><script>const dialog=document.querySelector('dialog');document.querySelectorAll('.screenshot').forEach(button=>button.addEventListener('click',()=>{const image=button.querySelector('img'),large=dialog.querySelector('img');large.src=image.src;large.alt=image.alt;dialog.showModal();}));document.querySelector('#close-image').addEventListener('click',()=>dialog.close());</script>'''
web='<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>BeamKeep feature guide</title><style>'+css+'</style></head><body><header><p>'+html.escape(DATA['edition'])+'</p><h1>'+html.escape(DATA['title'])+'</h1><p>'+html.escape(DATA['date'])+' | Actual screenshots, synthetic research</p></header><main><nav aria-label="Guide sections">'+navigation+'</nav><article>'+''.join(html_parts)+'</article></main>'+zoom+'</body></html>'
(OUT/'BeamKeep-Feature-Guide.html').write_text(web,encoding='utf-8')
print(f'Created {len(reader.pages)} searchable PDF pages and matching self-contained HTML; all screenshot inputs found.')
