<p align="center">
  <img src="docs/assets/icon.png" width="176" alt="Dinoside のアイコン">
</p>

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/assets/logo-dark.png">
    <img src="docs/assets/logo-light.png" width="432" alt="Dinoside">
  </picture>
</p>

<p align="center">画面の端で、恐竜たちが暮らしている。</p>

<p align="center">
  <img src="https://img.shields.io/badge/platform-Windows-4f6d7a?style=flat-square" alt="Platform: Windows">
  <img src="https://img.shields.io/badge/.NET%20Framework-4-6b5b7b?style=flat-square" alt=".NET Framework 4">
  <img src="https://img.shields.io/badge/C%23-5-5b7b65?style=flat-square" alt="C# 5">
  <img src="https://img.shields.io/github/last-commit/Tomo0108/Dinoside?style=flat-square&amp;color=99572f" alt="Last commit">
  <img src="https://img.shields.io/github/repo-size/Tomo0108/Dinoside?style=flat-square&amp;color=8a7a52" alt="Repo size">
</p>

<p align="center">
  <img src="docs/assets/desktop.gif" width="832" alt="画面の上端に Dinoside を置き、その下のエディターでコードを書いている様子">
</p>

Dinoside は、デスクトップの端に置く Windows 用の放置型ドット絵ゲームです。枠のない細長い窓の中で、恐竜たちが食べ、眠り、子を育てます。タスクバーと同じ仕組み（AppBar）で場所を確保するので、最大化したウィンドウとも重なりません。

## 特徴

- 上下左右どの辺にも吸着。太さはドラッグやホイールで調整
- 化石記録に基づく 1,629 種が、年代と産地の合う仲間と登場
- 体格に応じた捕食者の数、群れ、親子、世代交代
- 昼夜と四季、嵐、山火事、噴火、オーロラ
- 出会った種の解説、全長と体重、個体の系譜を残す観察手帳
- 30 秒ごとの自動保存。プレイ中の通信なし

<p align="center">
  <img src="docs/assets/herd.gif" width="832" alt="浅瀬を渡るセントロサウルスの群れ"><br>
  <sub>浅瀬を渡るセントロサウルスの群れ</sub>
</p>

<p align="center">
  <img src="docs/assets/rain.gif" width="832" alt="嵐の中のティラノサウルスとトリケラトプス"><br>
  <sub>嵐の中のティラノサウルスとトリケラトプス</sub>
</p>

<p align="center">
  <img src="docs/assets/journal.gif" width="576" alt="観察手帳のティラノサウルスのページ"><br>
  <sub>観察手帳</sub>
</p>

## 操作

|操作|動作|
|---|---|
|ドラッグ / 矢印キー|置く辺を変える|
|J / ダブルクリック|観察手帳|
|T / 右クリック|鑑賞設定|
|N|次の場面|
|Space|一時停止|
|Esc|終了|

ほかの操作と各場面の説明は [ガイド](docs/guide.md) にあります。

## 動作環境

64 ビット版 Windows と .NET Framework 4 系

## 初回起動時の警告

配布版の exe には署名がないため、初めて開くと「Windows によって PC が保護されました」と表示されます。「詳細情報」を押し、続けて「実行」を押すと起動します。

<p align="center">
  <img src="docs/assets/smartscreen.gif" width="480" alt="詳細情報を押してから実行を押す手順">
</p>

exe を右クリックして「プロパティ」を開き、「全般」タブの下にある「許可する」にチェックを入れて「OK」を押す方法もあります。

## ビルド

```bat
build.cmd
```

Windows 付属の C# コンパイラだけで、直下に Dinoside.exe ができます。画面用のドットフォントは同梱していません。入れ方は [assets/README.md](assets/README.md) を参照してください。なくてもビルドできます。

## データ・クレジット

- 化石の産出記録と分類: [Paleobiology Database](https://paleobiodb.org/)
- 全長と体重: 査読論文、博物館の資料など。種ごとの出典は [size-sources.tsv](data/size-sources.tsv)、資料のない種の扱いは [sizes.md](data/sizes.md)
- フォント: x12y12pxMaruMinya、x14y24pxHeadUpDaisy（hicc）、EnkaDotGothic24、Melonano、魔導太丸ゴシック

景観、体色、行動には創作を含みます。
