from pathlib import Path
from zipfile import ZipFile
from lxml import etree
import json
import sys

sys.stdout.reconfigure(encoding='utf-8')
source = Path(r'D:\Al ChatBot')
target = Path(__file__).parent
ns = {'w': 'http://schemas.openxmlformats.org/wordprocessingml/2006/main',
      'a': 'http://schemas.openxmlformats.org/drawingml/2006/main',
      'r': 'http://schemas.openxmlformats.org/officeDocument/2006/relationships',
      'm': 'http://schemas.openxmlformats.org/officeDocument/2006/math',
      'v': 'urn:schemas-microsoft-com:vml'}
parser = etree.XMLParser(resolve_entities=False, no_network=True)
manifest = []
for number, path in enumerate(sorted(source.glob('*.docx')), 1):
    with ZipFile(path) as package:
        xml = etree.fromstring(package.read('word/document.xml'), parser)
        styles = etree.fromstring(package.read('word/styles.xml'), parser)
        style_map = {}
        for style in styles.findall('w:style', ns):
            name = style.find('w:name', ns)
            level = style.find('w:pPr/w:outlineLvl', ns)
            style_map[style.get('{%s}styleId' % ns['w'])] = {
                'name': name.get('{%s}val' % ns['w']) if name is not None else '',
                'outline': level.get('{%s}val' % ns['w']) if level is not None else None}
        rels = etree.fromstring(package.read('word/_rels/document.xml.rels'), parser)
        relationships = {item.get('Id'): {'target': item.get('Target'), 'type': item.get('Type')} for item in rels}
        paragraphs = []
        headings = []
        for index, paragraph in enumerate(xml.xpath('//w:body//w:p', namespaces=ns)):
            parts = []
            for node in paragraph.xpath('.//w:t|.//m:t|.//w:tab|.//w:br', namespaces=ns):
                if node.xpath('ancestor::w:del', namespaces=ns):
                    continue
                parents = node.xpath('ancestor::w:p', namespaces=ns)
                if parents and parents[-1] is not paragraph:
                    continue
                local = etree.QName(node).localname
                parts.append(node.text or '' if local == 't' else '\t' if local == 'tab' else '\n')
            text = ''.join(parts).strip()
            style = paragraph.find('w:pPr/w:pStyle', ns)
            style_id = style.get('{%s}val' % ns['w']) if style is not None else ''
            info = style_map.get(style_id, {})
            images = paragraph.xpath('.//a:blip/@r:embed|.//v:imagedata/@r:id', namespaces=ns)
            entry = {'index': index, 'style': style_id, 'style_name': info.get('name', ''),
                     'outline': info.get('outline'), 'text': text,
                     'images': [relationships.get(r, {}) for r in images]}
            if text or images:
                paragraphs.append(entry)
            if text and (info.get('outline') is not None or info.get('name', '').lower().startswith(('heading','title'))):
                headings.append(entry)
        media = [item for item in package.infolist() if item.filename.startswith('word/media/')]
        app = etree.fromstring(package.read('docProps/app.xml'), parser)
        cached = {etree.QName(node).localname: node.text for node in app if etree.QName(node).localname in ('Pages','Words','Characters','Paragraphs')}
        info = {'number': number, 'file': str(path), 'bytes': path.stat().st_size,
                'xml_bytes': package.getinfo('word/document.xml').file_size,
                'paragraphs': len(paragraphs), 'characters': sum(len(p['text']) for p in paragraphs),
                'tables': len(xml.xpath('//w:tbl', namespaces=ns)), 'media_count': len(media),
                'media_bytes': sum(item.file_size for item in media), 'cached_word_stats': cached,
                'headings_count': len(headings), 'math_count': len(xml.xpath('//m:oMath', namespaces=ns)),
                'tracked_deletions': len(xml.xpath('//w:del', namespaces=ns)),
                'tracked_insertions': len(xml.xpath('//w:ins', namespaces=ns))}
        prefix = target / ('doc' + str(number))
        prefix.with_suffix('.json').write_text(json.dumps({'metadata': info, 'paragraphs': paragraphs, 'relationships': relationships}, ensure_ascii=False, indent=2), encoding='utf-8')
        prefix.with_suffix('.txt').write_text('\n'.join('[%s | %s] %s%s' % (p['index'], p['style'], p['text'], ' [IMAGES: %s]' % ','.join(i.get('target','') for i in p['images']) if p['images'] else '') for p in paragraphs), encoding='utf-8')
        (target / ('doc' + str(number) + '-headings.txt')).write_text('\n'.join('[%s | %s] %s' % (p['index'], p['style'], p['text']) for p in headings), encoding='utf-8')
        manifest.append(info)
        print(json.dumps(info, ensure_ascii=False))
        print('OPENING:', json.dumps([p['text'] for p in paragraphs if p['text']][:12], ensure_ascii=False))
        print('HEADINGS:', json.dumps([{'index': p['index'], 'style': p['style'], 'text': p['text'][:180]} for p in headings[:65]], ensure_ascii=False))
        print('LAST HEADINGS:', json.dumps([{'index': p['index'], 'text': p['text'][:180]} for p in headings[-12:]], ensure_ascii=False))
(target / 'manifest.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding='utf-8')
