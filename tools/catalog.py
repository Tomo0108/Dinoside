import csv, collections
from pathlib import Path
DATA = Path(__file__).resolve().parents[1] / 'data'
def read(f):
    return csv.DictReader(open(DATA / 'raw' / (f+'.csv'),encoding='utf-8-sig'))
tree={r['orig_no']:r for r in read('tree')}
def lineage(i):
    seen=set()
    while i in tree and i not in seen:
        seen.add(i)
        yield tree[i]['taxon_name']
        i=tree[i]['parent_no']
groups=['Stegosauria','Ankylosauria','Ceratopsidae','Ceratopsia','Pachycephalosauria','Lambeosaurinae','Hadrosauridae','Iguanodontia','Ornithischia','Diplodocoidea','Brachiosauridae','Sauropoda','Sauropodomorpha','Spinosauridae','Tyrannosauridae','Abelisauridae','Allosauroidea','Therizinosauria','Ornithomimosauria','Oviraptorosauria','Avialae','Dromaeosauridae','Maniraptora','Theropoda']
geo={r['occurrence_no']:(r['geoplate'],r['paleolat'],r['paleolng']) for r in read('geo')}
rows=set()
for r in read('occurrences'):
    if r['accepted_name'].split(' ')[0].lower().endswith(('oolithus','ichnus')):continue
    if r['accepted_rank']!='species' or r['flags'] or not r['max_ma'] or not r['min_ma']:continue
    a,b=float(r['max_ma']),float(r['min_ma'])
    if a<66 or b>235:continue
    path=set(lineage(r['accepted_no']))
    group=next((i for i,g in enumerate(groups) if g in path),24)
    if group==24 and 'herbivore' in r['diet']:group=8
    rows.add((r['accepted_name'],group,int('carnivore' in r['diet'] or (not r['diet'] and group in (13,14,15,16,21,23))),min(235,a),max(66,b),r['cc'],r['formation'],r['state'],r['reference_no'],*geo.get(r['occurrence_no'],('','',''))))
with open(DATA / 'species.tsv','w',encoding='utf8') as f:
    for row in sorted(rows):print(*row,sep='\t',file=f)
print(len(set(r[0] for r in rows)),len(rows),collections.Counter(r[1] for r in rows))
beds={(r[5],r[6]) for r in rows if r[6]}
flora=set()
for r in read('plants'):
    key=r['cc'],r['formation']
    if key not in beds or not r['max_ma'] or not r['min_ma']:continue
    group={'Pteridophyta':'fern','Angiospermae':'broad','Magnoliophyta':'broad','Equisetophyta':'rush','Gymnospermae':'cone','Cycadeoideophyta':'cycad'}.get(r['phylum'])
    if group:flora.add((*key,r['max_ma'],r['min_ma'],group))
with open(DATA / 'flora.tsv','w',encoding='utf8') as f:
    for r in sorted(flora):print(*r,sep='\t',file=f)
print(len(flora),len(set(r[:2] for r in flora)),len(beds))




