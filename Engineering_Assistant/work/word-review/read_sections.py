from pathlib import Path
from zipfile import ZipFile
import json, re, sys
sys.stdout.reconfigure(encoding='utf-8')
root=Path(__file__).parent
data=json.loads((root/'doc2.json').read_text(encoding='utf-8'))
paras=data['paragraphs']
questions=[p for p in paras if re.match(r'^Câu hỏi\s+\d+\s*:', p['text'], re.I)]
articles=[p for p in paras if re.match(r'^\d+\s*:', p['text']) and p['style'].startswith('Heading')]
print('QUESTION_COUNT',len(questions),'ARTICLE_COUNT',len(articles))
print('FIRST_QUESTION_TITLES',json.dumps([p['text'] for p in questions[:18]],ensure_ascii=False))
print('LAST_QUESTION_TITLES',json.dumps([p['text'] for p in questions[-12:]],ensure_ascii=False))
title_counts={}
for p in questions+articles:
    key=re.sub(r'^(Câu hỏi\s+)?\d+\s*:\s*','',p['text'],flags=re.I).strip().casefold()
    title_counts[key]=title_counts.get(key,0)+1
print('REPEATED_TITLES',json.dumps({k:v for k,v in title_counts.items() if v>1},ensure_ascii=False))
for start,end in [(6576,6598),(6985,6994),(7082,7111),(7172,7199),(7235,7253),(7509,7526),(8334,8350),(10464,10516),(10723,10751)]:
    print('\nSECTION',start,end)
    for p in paras:
        if start<=p['index']<end:
            print('[%s] %s %s' % (p['index'],p['text'],' '.join('[IMAGE '+i.get('target','')+']' for i in p['images'])))
print('\nINTERFACE_TERMS')
matches=[p for p in paras if re.search(r'\bMCP\b|\bAPI\b|inputSchema|outputSchema|\bJSON\b|\bdefun\b|\bgetpoint\b|\bgetreal\b',p['text'],re.I)]
for p in matches[:16]:print('[%s] %s'%(p['index'],p['text'][:500]))
print('MATCHES',len(matches))
images=root/'images';images.mkdir(exist_ok=True)
for doc_id,selected in [(1,[9,10,23]),(3,[18,35,59]),(2,[7082,7235,7509,8334,10464,10723])]:
    doc=json.loads((root/('doc%s.json'%doc_id)).read_text(encoding='utf-8'))
    with ZipFile(doc['metadata']['file']) as z:
        for index in selected:
            candidates=[p for p in doc['paragraphs'] if index<=p['index']<index+18 and p['images']]
            if not candidates:continue
            paragraph=candidates[0]
            item=paragraph['images'][0]['target']
            destination=images/('doc%s-p%s-'%(doc_id,paragraph['index'])+Path(item).name)
            destination.write_bytes(z.read('word/'+item))
            print('EXTRACTED',str(destination))
