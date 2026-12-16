// Build an editable art direction table from the local PBDB taxonomy.
// Family/group directs anatomy. Proportions inside a group are artistic choices.
const fs=require('fs'),crypto=require('crypto');
const lines=f=>fs.readFileSync(f,'utf8').replace(/^\uFEFF/,'').trim().split(/\r?\n/);
const tree=new Map(lines('data/raw/tree.csv').slice(1).map(s=>{
 const a=s.slice(1,-1).split('","');return [a[5],a[11]];
}));
const names=[...new Set(lines('data/species.tsv').map(l=>l.split('\t')[0]))].sort();
function lineage(name){
 const chain=[];
 while(name&&!chain.includes(name)){
  chain.push(name);name=tree.get(name);
 }
 return chain;
}
// Alternative designs for identifiable clades and particular genera.
// More specific rules precede inherited family rules.
const rules=[
 ['longBrow','Coahuilaceratops Eotriceratops Anchiceratops Arrhinoceratops Bravoceratops'],
 ['sweptFrill','Lokiceratops Machairoceratops Medusaceratops Wendiceratops Xenoceratops'],
 ['crown','Coronosaurus Spinops Stellasaurus Crittendenceratops Spiclypeus'],
 ['shortBrow','Centrosaurinae'],['highFrill','Chasmosaurinae'],
 ['browBud','Zuniceratops Turanoceratops'],['beaked','Leptoceratopsidae Chaoyangsauridae'],
 ['lowPlate','Wuerhosaurus Hesperosaurus Loricatosaurus Adratiklit'],
 ['shoulder','Yingshanosaurus Huayangosauridae'],['plates','Stegosauria'],
 ['spiked','Spicomellus Hylaeosaurus Gargoyleosaurus Mymoorapelta Polacanthinae'],
 ['lightArmor','Kunbarrasaurus Minmi Liaoningosaurus Parankylosauria'],
 ['nodose','Nodosauridae'],['club','Ankylosauridae'],
 ['highSkull','Sphaerotholus Acrotholus Colepiocephale'],['dome','Pachycephalosauria'],
 ['longCrest','Parasaurolophini Parasaurolophus Tlatolophus'],
 ['cap','Lambeosaurinae Jaxartosaurus Nipponosaurus'],['paddle','Probrachylophosaurus Ornatops'],
 ['archedSnout','Rhinorex Aquilarhinus Kritosaurini'],['duckbill','Hadrosauridae Hadrosauroidea'],
 ['heavy','Iguanodontidae Styracosterna Rhabdodontidae'],['runner','Hypsilophodontidae Thescelosauridae Elasmaria Dryosauridae'],
 ['tusk','Heterodontosauridae'],['low','Silesauridae'],['armor','Thyreophora'],
 ['tallNeck','Mamenchisauridae Euhelopodidae Omeisauridae'],['highShoulder','Brachiosauridae'],
 ['narrowNeck','Barosaurus Diplodocinae Supersaurus'],
 ['shortNeck','Brachytrachelopan Dicraeosauridae'],['lowSail','Rebbachisauridae'],
 ['scutes','Rapetosaurus Magyarosaurus Loricosaurus Saltasaurinae'],
 ['wideHip','Titanosauria Lithostrotia Somphospondyli'],['column','Turiasauria Camarasauridae Eusauropoda Sauropoda'],
 ['longTorso','Riojasauridae Sauropodiformes Plateosauridae'],['slenderNeck','Massospondylidae Sauropodomorpha'],
 ['browRidge','Daspletosaurus Gorgosaurus Albertosaurinae'],['deepJaw','Tyrannosaurinae Tyrannosauridae'],
 ['snoutCrest','Spinosaurus_mirabilis'],['riverJaw','Baryonychinae Ceratosuchopsini'],
 ['sail','Spinosauridae'],['lowBrow','Carcharodontosauridae'],['highSpine','Metriacanthosauridae'],
 ['brow','Allosauroidea Neovenatoridae'],['blunt','Abelisauridae'],
 ['tailPlume','Zhenyuanlong Wulong Microraptorinae Unenlagiinae'],['raptor','Dromaeosauridae'],
 ['shag','Therizinosauria'],['plume','Ornithomimosauria'],
 ['shortFan','Caudipterygidae'],['smallCap','Caenagnathidae Ingeniinae'],
 ['casque','Oviraptoridae Oviraptorosauria'],['streamer','Eopengornis Protopteryx Confuciusornis Shanweiniao Yuanchuavis Parapengornis'],
 ['diver','Hesperornithes Hesperornithiformes Hesperornithidae Baptornithidae Brodavis'],
 ['longBill','Longipterygidae Ichthyornithidae Yanornithidae'],
 ['shortBill','Bohaiornithidae Avisauridae'],['wingBars','Enantiornithes'],
 ['fan','Ornithuromorpha Ornithurae'],['flight','Avialae'],
 ['forewing','Anchiornithidae Troodontidae Scansoriopterygidae Paraves'],
 ['brush','Dilong Sciurumimus Shuvuuia Alvarezsauridae Alvarezsauroidea Compsognathidae'],
 ['lowRidge','Sinotyrannus Kileskus Proceratosauridae Dracovenator Sinosaurus'],
 ['deepJaw','Megalosauridae Megaraptoridae Tyrannosauroidea'],['slimJaw','Coelophysoidea Noasauridae'],
 ['slender','Herrerasauridae Theropoda Sauropodomorpha Ornithischia']
].map(([id,groups])=>[id,new Set(groups.split(' '))]);
const art=s=>crypto.createHash('sha256').update('field-art/1/'+s).digest();
const out=['name\tlineage\tmodel\tcrest\thead\tneck\tback\tchest\ttail\ttip\taccent\tpattern'];
for(const n of names){
 const path=lineage(n);path.unshift(n.replace(/ /g,'_'));
 const rule=rules.find(([,g])=>path.some(x=>g.has(x)));
 const model=rule?rule[0]:'general';
 const taxon=path.find(x=>x.endsWith('idae'))||path[3]||path[2]||'Dinosauria';
 const genus=art(n.split(' ')[0]),sp=art(n);
 const dims=Array.from({length:7},(_,i)=>Math.round(((genus[i]-127.5)*.45+(sp[i]-127.5)*.55)*.78));
 out.push([n,taxon,model,...dims,sp[7]%12,sp[8]%8].join('\t'));
}
fs.writeFileSync('data/portraits.tsv',out.join('\n')+'\n');
console.log(names.length,'species',new Set(out.slice(1).map(s=>s.split('\t')[2])).size,'groups');
