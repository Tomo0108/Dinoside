<p align="center">
  <img src="docs/assets/icon.png" width="128" alt="Dinoside のアイコン">
</p>

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/assets/logo-dark.png">
    <img src="docs/assets/logo-light.png" width="432" alt="Dinoside">
  </picture>
</p>

<p align="center">画面の端で、恐竜たちが暮らしている。</p>

<p align="center">
  <a href="https://github.com/Tomo0108/Dinoside/releases/latest"><img src="https://img.shields.io/github/v/release/Tomo0108/Dinoside?style=flat-square&amp;label=release&amp;color=99572f" alt="最新リリース"></a>
  <img src="https://img.shields.io/badge/platform-Windows-4f6d7a?style=flat-square" alt="Platform: Windows">
  <img src="https://img.shields.io/badge/C%23-5-5b7b65?style=flat-square" alt="C# 5">
  <img src="https://img.shields.io/badge/.NET%20Framework-4-6b5b7b?style=flat-square" alt=".NET Framework 4">
</p>

<p align="center">
  <img src="docs/assets/desktop.gif" width="832" alt="画面の上端に Dinoside を置き、その下のエディターでコードを書いている様子">
</p>

Dinoside は、デスクトップの端に置いておくだけの放置型ドット絵ゲームです。作業をしている間も、細長い窓の中で恐竜たちが食べ、眠り、子を育てます。

窓はタスクバーと同じ仕組みで場所を確保します。ほかのウィンドウを最大化しても重なりません。

<p align="center">
  <a href="https://github.com/Tomo0108/Dinoside/releases/latest/download/Dinoside.exe"><img src="docs/assets/download.png" width="372" alt="Windows 版をダウンロード"></a><br>
  <sub>約 114 MB・インストール不要</sub>
</p>

## 見どころ

### 群れで生きる

仲間と川を渡り、並んで眠り、親は幼い子を連れて歩きます。狩りや争いが起こり、卵がかえり、世代が移り変わります。

<p align="center">
  <img src="docs/assets/herd.gif" width="832" alt="浅瀬を渡るセントロサウルスの群れ">
</p>

### 空も大地も移り変わる

昼と夜、四季がめぐります。嵐や山火事、噴火が起こり、夜空にオーロラがかかることもあります。静かに眺めたいときは「穏やかに過ごす」で、災害と狩りを止められます。

<p align="center">
  <img src="docs/assets/rain.gif" width="832" alt="嵐の中のティラノサウルスとトリケラトプス">
</p>

### 1,629 種の恐竜

化石の記録をもとに、年代と産地の合う恐竜が一緒に現れます。ドット絵は 1 種ずつ用意しています。

<p align="center">
  <img src="docs/assets/lineup.png" width="832" alt="全長の比較。ヴェロキラプトル 1.8 m、アンキロサウルス 7 m、トリケラトプス 9 m、パラサウロロフス 11 m、ティラノサウルス 12 m、アラモサウルス 21 m"><br>
  <sub>全長の比率で並べた 6 種。ゲーム内では見やすい大きさに調整しています</sub>
</p>

### 出会いを残す観察手帳

出会った恐竜は観察手帳に加わります。大きさや解説のほか、いま暮らしている個体の成長や親子関係も確かめられます。

<p align="center">
  <img src="docs/assets/journal.gif" width="576" alt="観察手帳のティラノサウルスのページ">
</p>

## はじめかた

1. [Dinoside.exe をダウンロード](https://github.com/Tomo0108/Dinoside/releases/latest/download/Dinoside.exe)し、書き込みのできるフォルダーに置きます。
2. 開くと、画面の下端で世界が動き始めます。
3. 好きな辺までドラッグして、置き場所を決めます。上下左右のどこにでも置けます。

続きは 30 秒ごとに同じフォルダーへ自動保存されます。プレイ中の通信はありません。64 ビット版の Windows と .NET Framework 4 系で動きます。

### 「Windows によって PC が保護されました」と出たら

exe に署名がないため、初回に表示されます。「詳細情報」を押し、続けて「実行」を押すと起動します。

<p align="center">
  <img src="docs/assets/smartscreen.gif" width="480" alt="詳細情報を押してから実行を押す手順">
</p>

<details>
<summary>プロパティから許可する方法</summary>

exe を右クリックして「プロパティ」を開き、「全般」タブの下にある「許可する」にチェックを入れて「OK」を押します。

</details>

## 操作

何もしなくても進みます。キーは、窓を一度クリックしてから使えます。

| 操作 | できること |
| :-- | :-- |
| ドラッグ、<kbd>↑</kbd> <kbd>↓</kbd> <kbd>←</kbd> <kbd>→</kbd> | 置く辺を変える |
| ホイール | 窓の太さを変える |
| <kbd>J</kbd>、ダブルクリック | 観察手帳を開く |
| <kbd>T</kbd>、右クリック | 鑑賞設定を開く |
| <kbd>N</kbd> | 次の時代と場所へ移る |
| <kbd>S</kbd> | 写真を撮る |
| <kbd>Space</kbd> | 一時停止と再開 |
| <kbd>Esc</kbd> | 終了 |

場面ごとの見どころや細かな設定は [ガイド](docs/guide.md) にまとめています。

## ビルド

```bat
build.cmd
```

Windows 付属の C# コンパイラだけで Dinoside.exe ができます。画面用のドットフォントはリポジトリに含めていません。なくてもビルドでき、入れ方は [assets/README.md](assets/README.md) で説明しています。

## データとクレジット

| | |
| :-- | :-- |
| 化石の産出記録と分類 | [Paleobiology Database](https://paleobiodb.org/) |
| 全長と体重 | 査読論文や博物館の資料など。[種ごとの出典](data/size-sources.tsv)、[資料のない種の扱い](data/sizes.md) |
| フォント | x12y12pxMaruMinya と x14y24pxHeadUpDaisy（hicc）、EnkaDotGothic24、Melonano、魔導太丸ゴシック |

景観、体色、行動には創作を含みます。
