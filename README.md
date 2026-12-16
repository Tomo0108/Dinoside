<div align="center">

<img src="docs/assets/icon.png" width="144" alt="Dinoside のアイコン">

<br><br>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/logo-dark.png">
  <img src="docs/assets/logo-light.png" width="360" alt="Dinoside">
</picture>

<p>画面の端で、恐竜たちが暮らしている。</p>

<p>
  <a href="https://github.com/Tomo0108/Dinoside/releases/latest"><img src="https://img.shields.io/github/v/release/Tomo0108/Dinoside?style=flat-square&label=release&color=99572f" alt="Release"></a>
  <img src="https://img.shields.io/badge/platform-Windows-4f6d7a?style=flat-square" alt="Platform: Windows">
  <img src="https://img.shields.io/badge/.NET%20Framework-4-6b5b7b?style=flat-square" alt=".NET Framework 4">
  <img src="https://img.shields.io/badge/C%23-5-5b7b65?style=flat-square" alt="C# 5">
  <img src="https://img.shields.io/github/last-commit/Tomo0108/Dinoside?style=flat-square&color=8a7a52" alt="Last commit">
</p>

<p>
  <a href="https://github.com/Tomo0108/Dinoside/releases/latest"><b>ダウンロード</b></a>
  &nbsp;·&nbsp; <a href="#特徴">特徴</a>
  &nbsp;·&nbsp; <a href="#はじめかた">はじめかた</a>
  &nbsp;·&nbsp; <a href="#操作">操作</a>
  &nbsp;·&nbsp; <a href="docs/guide.md">ガイド</a>
</p>

<br>

<img src="docs/assets/desktop.gif" width="820" alt="画面の上端に Dinoside を置き、その下のエディターでコードを書いている様子">

</div>

<br>

Dinoside は、デスクトップの端に置いて眺める、Windows 用の放置型ドット絵ゲームです。

細長い窓の中で、恐竜たちが食べ、眠り、群れをつくり、子を育てます。タスクバーと同じ仕組み（AppBar）で場所を確保するので、作業中のウィンドウとは重なりません。

<br>

## 特徴

|見どころ|内容|
|:--|:--|
|画面の端に住む|上下左右どの辺にも吸着。太さはドラッグかホイールで調整|
|化石記録に基づく生き物|1,629 種が、年代と産地の合う仲間と一緒に現れる|
|生態系として動く|体格に応じた捕食者の数、群れ、親子、世代交代|
|移り変わる景色|昼夜と四季、嵐、山火事、噴火、オーロラ|
|観察手帳|出会った種の解説、全長と体重、個体の系譜を記録|
|静かに続く|30 秒ごとに自動保存。プレイ中の通信なし|

<br>

<div align="center">

<img src="docs/assets/herd.gif" width="820" alt="浅瀬を渡るセントロサウルスの群れ"><br>
<sub>浅瀬を渡るセントロサウルスの群れ</sub>

<br><br>

<img src="docs/assets/rain.gif" width="820" alt="嵐の中のティラノサウルスとトリケラトプス"><br>
<sub>嵐の中のティラノサウルスとトリケラトプス</sub>

<br><br>

<img src="docs/assets/journal.gif" width="600" alt="観察手帳のティラノサウルスのページ"><br>
<sub>観察手帳。人と並べて大きさを比べられる</sub>

</div>

<br>

## はじめかた

1. [Releases](https://github.com/Tomo0108/Dinoside/releases/latest) から `Dinoside.exe` をダウンロード
2. 書き込みできる好きなフォルダに置く
3. ダブルクリックで起動。インストールは不要

設定とセーブデータは exe と同じフォルダに保存されます。動作環境は 64 ビット版 Windows と .NET Framework 4 系です。

<details>
<summary>初回起動時に「Windows によって PC が保護されました」と出たら</summary>

<br>

exe に署名がないため、初回は必ずこの警告が出ます。「詳細情報」を押し、続けて「実行」を押すと起動します。

<p align="center">
  <img src="docs/assets/smartscreen.gif" width="440" alt="詳細情報を押してから実行を押す手順">
</p>

exe を右クリックして「プロパティ」を開き、「全般」タブの下にある「許可する」にチェックを入れて「OK」を押す方法もあります。

</details>

<br>

## 操作

|キー|マウス|動作|
|:--|:--|:--|
|<kbd>←</kbd> <kbd>↑</kbd> <kbd>→</kbd> <kbd>↓</kbd>|ドラッグ|置く辺を変える|
|<kbd>J</kbd>|ダブルクリック|観察手帳|
|<kbd>T</kbd>|右クリック|鑑賞設定|
|<kbd>N</kbd>||次の場面|
|<kbd>Space</kbd>||一時停止|
|<kbd>Esc</kbd>||終了|

ほかの操作と各場面の説明は [ガイド](docs/guide.md) にあります。

<br>

## ビルド

```bat
build.cmd
```

Windows 付属の C# コンパイラだけでビルドでき、直下に `Dinoside.exe` ができます。画面用のドットフォントはリポジトリに含めていません。なくてもビルドできますが、入れ方は [assets/README.md](assets/README.md) にあります。

<br>

## データとクレジット

- 化石の産出記録と分類　[Paleobiology Database](https://paleobiodb.org/)
- 全長と体重　査読論文、博物館の資料など。種ごとの出典は [size-sources.tsv](data/size-sources.tsv)、資料のない種の扱いは [sizes.md](data/sizes.md)
- フォント　x12y12pxMaruMinya、x14y24pxHeadUpDaisy（hicc）、EnkaDotGothic24、Melonano、魔導太丸ゴシック

<br>

<p align="center"><sub>景観、体色、行動には創作を含みます。</sub></p>
