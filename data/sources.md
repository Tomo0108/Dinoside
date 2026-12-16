# 化石記録と植物の出典

データ提供は [Paleobiology Database](https://paleobiodb.org/) および各入力者・原著者。取得したデータを絞り込み、分類と古地理を結合して加工しています。原著の照合には data/species.tsv の9列目の reference_no と元CSVを使用できます。

- [恐竜の出現記録](https://paleobiodb.org/data1.2/occs/list.csv?base_name=Dinosauria%5EAves&interval=Mesozoic&show=class,loc,ecospace,strat) → data/raw/occurrences.csv
- [古地理](https://paleobiodb.org/data1.2/occs/list.csv?base_name=Dinosauria%5EAves&interval=Mesozoic&show=paleoloc) → data/raw/geo.csv
- [分類](https://paleobiodb.org/data1.2/taxa/list.csv?base_name=Dinosauria&rel=all_children&show=parent) → data/raw/tree.csv
- [維管束植物](https://paleobiodb.org/data1.2/occs/list.csv?base_name=Tracheophyta&interval=Mesozoic&show=class,loc,strat) → data/raw/plants.csv
- [地質年代と植物の参考資料](https://www.nps.gov/subjects/geology/time-scale.htm)
