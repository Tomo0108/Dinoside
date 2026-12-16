"""Build data/sizes.tsv and data/size-sources.tsv from the scholarly sources.

Run from the repository root (Python 3 + xlrd 2.0.2):
    python tools/sizes.py [source-folder]
The source folder defaults to tests/output/sizes-src. See data/sizes.md for
the sources, their priority and the interpretation of proxy values.
"""
import collections, csv, statistics, sys, xlrd
from pathlib import Path

SRC = Path(sys.argv[1] if len(sys.argv) > 1 else 'tests/output/sizes-src')
MARINE = 'Elasmosaurus platyurus'  # drawn by the game but absent from species.tsv

BENSON18 = 'Benson et al. 2018 Palaeontology doi:10.1111/pala.12329, data doi:10.5061/dryad.1t3r4'
BENSON14 = 'Benson et al. 2014 PLoS Biol doi:10.1371/journal.pbio.1001853, Dataset S1 Mass 1'
OGORMAN = "O'Gorman & Hone 2012 PLoS ONE doi:10.1371/journal.pone.0051925, femur-length estimate"
NHM = 'https://www.nhm.ac.uk/discover/dino-directory/'

# Spellings in the sources -> binomial used by the game. Same species only.
SPELLING = {
 'albinykus bataar':'Albinykus baatar', 'anzu wylei':'Anzu wyliei',
 'bambiraptor feinbergorum':'Bambiraptor feinbergi', 'caudipteryx zhoui':'Caudipteryx zoui',
 'diplodocus carnegiei':'Diplodocus carnegii', 'diplodocus carnegeii':'Diplodocus carnegii',
 'dromiceoiomimus breviterius':'Dromiceiomimus brevitertius',
 'dyoplosaurus acutesquamous':'Dyoplosaurus acutosquameus',
 'eolalulavis hoyasi':'Eoalulavis hoyasi', 'gilmoreosaurus mongolensis':'Gilmoreosaurus mongoliensis',
 'hypsilophodon foxi':'Hypsilophodon foxii', 'lambeosaurus clavintialis':'Lambeosaurus clavinitialis',
 'lamplughsaura dharmarensis':'Lamplughsaura dharmaramensis',
 'liaoningornis longiditris':'Liaoningornis longidigitris', 'minmi paravertebra':'Minmi paravertebrata',
 'montanoceratops cerorynchus':'Montanoceratops cerorhynchus',
 'nankangia jianxiensis':'Nankangia jiangxiensis',
 'nedcolbertia justinhoffmani':'Nedcolbertia justinhoffmanni',
 'parasaurolophus cyrtoctristatus':'Parasaurolophus cyrtocristatus',
 'rhabdodon priscum':'Rhabdodon priscus', 'sauropelta edwardsi':'Sauropelta edwardsorum',
 'sinornithosaurus milleni':'Sinornithosaurus millenii', 'shenquiornis mengi':'Shenqiornis mengi',
 'struthiosaurus transilvanicus':'Struthiosaurus transylvanicus',
 'suzhousaurus megatheroides':'Suzhousaurus megatherioides',
 'beishanlog grandis':'Beishanlong grandis', 'buitriraptor gonzalezorum':'Buitreraptor gonzalezorum',
 'linhenreptor exquisitus':'Linheraptor exquisitus', 'shuuvia deserti':'Shuvuuia deserti',
 'dryptosaurus aquilungius':'Dryptosaurus aquilunguis', 'eotyrannus engi':'Eotyrannus lengi',
 'herrerasaurus ischigualestensis':'Herrerasaurus ischigualastensis',
 'limusaurus inextricabalis':'Limusaurus inextricabilis', 'mapusaurus rosei':'Mapusaurus roseae',
 'scipionyx smaniticus':'Scipionyx samniticus', 'tarbosaurus baatar':'Tarbosaurus bataar',
 'euhelopus zdanskyii':'Euhelopus zdanskyi', 'phuwiangosaurus sirinhornae':'Phuwiangosaurus sirindhornae',
 'tehuelchesaurus benitiezii':'Tehuelchesaurus benitezii', 'tornaria africana':'Tornieria africana',
 'thecodontosaurus? antiquus':'Thecodontosaurus antiquus',
 'achillobator giganteus':'Achillobator giganticus', 'anchisaurus polyzelous':'Anchisaurus polyzelus',
 'aragosaurus ischiadicus':'Aragosaurus ischiaticus',
 'chinshakiangosaurus zhongheensis':'Chinshakiangosaurus chunghoensis',
 'cryolophosaurus elliotti':'Cryolophosaurus ellioti', 'fukuisaurus tetoriensius':'Fukuisaurus tetoriensis',
 'neuquenosaurus australis':'Neuquensaurus australis', 'parksosaurus warrenae':'Parksosaurus warreni',
 'pelicanimimus polyodon':'Pelecanimimus polyodon', 'pelorosaurus conybearei':'Pelorosaurus conybeari',
 'pentaceratops sternbergi':'Pentaceratops sternbergii', 'tenontosaurus tillettorum':'Tenontosaurus tilletti',
 'utahraptor ostrommaysorum':'Utahraptor ostrommaysi',
}
# The same species under another genus (recombination, same type specimen).
RECOMBINED = {
 'apatosaurus excelsus':'Brontosaurus excelsus', 'apatosaurus parvus':'Brontosaurus parvus',
 'diplodocus hayi':'Galeamopus hayi', 'pelorosaurus becklesii':'Haestasaurus becklesii',
 'aeolosaurus maximus':'Arrudatitan maximus', 'baptornis varneri':'Brodavis varneri',
 'coelophysis kayentakatae':'Syntarsus kayentakatae', 'coelophysis rhodesiensis':'Megapnosaurus rhodesiensis',
 'syntarsus rhodesiensis':'Megapnosaurus rhodesiensis', 'ingenia yanshini':'Heyuannia yanshini',
 'qianzhousaurus sinensis':'Alioramus sinensis', 'troodon inequalis':'Stenonychosaurus inequalis',
 'szechuanosaurus zigongensis (zdm 9011)':'Yangchuanosaurus zigongensis',
 'probactrosaurus mazongshanensis':'Gongpoquansaurus mazongshanensis',
 'crichtonsaurus benxiensis':'Crichtonpelta benxiensis', 'edmontonia rugosidens':'Panoplosaurus rugosidens',
 'stegosaurus mjosi':'Hesperosaurus mjosi',
}

def table(path):
    return csv.reader(open(path, encoding='utf-8-sig', newline=''), delimiter='\t')
def norm(text):
    return ' '.join(str(text).replace('_', ' ').split()).lower()
def clean(value):
    if isinstance(value, float) and value == int(value): value = int(value)
    return ' '.join(str(value).split())
def number(value):
    return format(float(format(value, '.4g')), '.10g')

kind = {r[0]: int(r[1]) for r in table('data/species.tsv')}
family = {r[0]: r[1] for r in table('data/portraits.tsv') if r[0] in kind}
names = sorted(set(kind) | {MARINE})
known = set(names)
binomial = {norm(n): n for n in names}
genera = collections.Counter(n.split()[0] for n in names)

def game_name(text):
    """The game's binomial for a source taxon and a note, or (None, '')."""
    key = norm(text)
    if key in binomial: return binomial[key], ''
    name = SPELLING.get(key) or RECOMBINED.get(key)
    if name in known: return name, 'source name: ' + clean(text).replace('_', ' ')
    genus = key.capitalize()
    if ' ' not in key and genera[genus] == 1:
        # Genus-only row: accepted only when the game has one species of it.
        return next(n for n in names if n.split()[0] == genus), 'source gives the genus only'
    return None, ''

Value = collections.namedtuple('Value', 'amount basis source note count')

def sheet(book, name):
    s = book.sheet_by_name(name)
    head = s.row_values(0)
    return [dict(zip(head, s.row_values(i))) for i in range(1, s.nrows)]

def benson(rows, citation):
    """Adult means per species, and the species known only from young specimens."""
    adults, young = collections.defaultdict(list), set()
    for r in rows:
        name, note = game_name(r['Taxon'])
        if not name: continue
        if r['Juvenile'] != 0: young.add(name)
        elif isinstance(r['Mass'], float) and r['Mass'] > 0:
            adults[name].append((r['Mass'], clean(r['Source']), clean(r['Specimen']), note))
        else: adults.setdefault(name, [])
    result = {}
    for name, found in adults.items():
        if not found: continue
        detail = ' | '.join(f'{number(kg)} kg: {source} [{specimen}]' for kg, source, specimen, _ in found)
        result[name] = Value(statistics.mean(f[0] for f in found), 'mean' if len(found) > 1 else 'species',
                             f'{citation}; {detail}', found[0][3], len(found))
    return result, young - set(adults)

book = xlrd.open_workbook(SRC/'benson2018/S1/Dataset S1/Dataset S1.xls')
benson18, young18 = benson(sheet(book, 'Dataset S1'), BENSON18)

book = xlrd.open_workbook(SRC/'benson2014/pbio.1001853.s011')
rows = sheet(book, 'Full data')
estimates = book.sheet_by_name('Mass estimates')
for i, r in enumerate(rows, 1):
    assert estimates.cell_value(i, 1) == r['Taxon'], r['Taxon']
    r['Mass'], r['Source'] = estimates.cell_value(i, 2), r['Data sources']
benson14, young14 = benson(rows, BENSON14)
for n in set(benson14) & young18:
    benson14[n] = benson14[n]._replace(note='the 2018 revision calls this specimen immature')

# Literature: name|length|tier|source|mass|tier|source[|note]
lengths, masses = collections.defaultdict(dict), collections.defaultdict(dict)
for line in open(SRC/'literature.tsv', encoding='utf-8'):
    if not line.strip(): continue
    name, l, l_tier, l_source, m, m_tier, m_source, note = (
        [c.strip() for c in line.rstrip('\r\n').split('|')] + [''])[:8]
    assert name in known, name
    if m_source == 'same': m_source = l_source
    for values, amount, tier, source in [(lengths, l, l_tier, l_source), (masses, m, m_tier, m_source)]:
        if not amount: continue
        assert tier in ('A', 'B', 'C') and source and float(amount) > 0, line
        assert not any(name in v for v in values.values()), 'duplicate ' + name
        if source.startswith('NHM:'): source = 'NHM Dino Directory ' + NHM + source[4:]
        values[tier][name] = Value(float(amount), 'species', f'[{tier}] {source}', note, 1)

# O'Gorman & Hone derive mass from femur length alone (grams in the file).
# Against Benson et al. 2018 their theropods and sauropodomorphs centre on 1.0
# and 0.9, but ornithischians on 0.5 and ankylosaurs on 0.2, so Ornithischia
# are left to the fallback. Species known only from immature bones are skipped.
grams = collections.defaultdict(list)
text = open(SRC/'ogorman2012/DinoData.csv', encoding='latin-1', newline='').read()
for r in csv.DictReader(text.replace('\r\n', '\n').replace('\r', '\n').split('\n')):
    name, note = game_name(r['Genus'].split()[0] + ' ' + r['Species'])
    if name and r['Clade'] != 'Ornithischia' and name not in young18 | young14:
        if (float(r['Mass']), note) not in grams[name]: grams[name].append((float(r['Mass']), note))
ogorman = {n: Value(statistics.mean(g for g, _ in v) / 1000, 'mean' if len(v) > 1 else 'species',
                    OGORMAN, v[0][1], len(v)) for n, v in grams.items()}

directory = {}
for r in csv.DictReader(open(SRC/'nhm/nhm.csv', encoding='utf-8-sig', newline='')):
    name, note = game_name(r['name'] + ' ' + r['species'])
    if not r['length'] and r['type'].endswith('m') and r['type'][:-1].replace('.', '', 1).isdigit():
        r['length'] = r['type']  # the scrape shifts this column when the page has no type
    if name and r['length'].endswith('m') and (name not in directory or not note):
        directory[name] = Value(float(r['length'][:-1]), 'species', 'NHM Dino Directory ' + r['link'], note, 1)

LENGTHS = [('literature A', lengths['A']), ('literature B', lengths['B']),
           ('literature C', lengths['C']), ('NHM csv', directory)]
MASSES = [('Benson 2018', benson18), ('literature A', masses['A']), ('Benson 2014', benson14),
          ('literature B', masses['B']), ('literature C', masses['C']), ("O'Gorman 2012", ogorman)]

def choose(sources):
    chosen, origin = {}, collections.Counter()
    for label, values in sources:
        for name, value in values.items():
            if name in chosen: continue
            chosen[name] = value
            origin[label] += 1
    return chosen, dict(origin)

def fallback(name, values):
    for key, label in [(lambda n: n.split()[0], 'genus'), (family.get, 'group'), (kind.get, 'model')]:
        if key(name) is None: continue
        others = [v.amount for n, v in values.items() if n != MARINE and key(n) == key(name)]
        if others:
            return Value(statistics.median(others), label, f'fallback: {label} median of {len(others)} species', '', 0)
    raise ValueError('no size for ' + name)

length, length_origin = choose(LENGTHS)
mass, mass_origin = choose(MASSES)
with open('data/sizes.tsv', 'w', encoding='utf-8', newline='\n') as out, \
     open('data/size-sources.tsv', 'w', encoding='utf-8', newline='\n') as cited:
    print('name', 'length_m', 'length_basis', 'length_source',
          'mass_kg', 'mass_basis', 'mass_source', 'note', sep='\t', file=cited)
    for n in names:
        l = length.get(n) or fallback(n, length)
        m = mass.get(n) or fallback(n, mass)
        if l.note == m.note: note = l.note
        else: note = '; '.join(f'{what}: {v.note}' for what, v in [('length', l), ('mass', m)] if v.note)
        print(n, number(l.amount), l.basis, number(m.amount), m.basis, m.count, sep='\t', file=out)
        print(n, number(l.amount), l.basis, l.source, number(m.amount), m.basis, m.source, note, sep='\t', file=cited)
print('length', len(length), length_origin)
print('mass', len(mass), mass_origin)
