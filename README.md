# DathBomb

[![Build and Release](https://github.com/denpadokei/DathBomb/actions/workflows/build-and-release.yml/badge.svg)](https://github.com/denpadokei/DathBomb/actions/workflows/build-and-release.yml)

譜面のノートを爆弾に置き換え、斬る（またはミスする）と指定したテキストや画像を空間に飛ばす、スタッフロール演出用の MOD です。`Staff.json` に表示内容を並べて、イベントのエンディングやクレジットを譜面に合わせて流せます。

## 機能

- 通常ノートを爆弾メッシュに置き換えて表示（ノートの色を引き継ぐ）
- ノートを斬ったとき／ミスしたときに、テキストと画像を `TargetPos` の位置へ飛ばして `ViewTime` 秒表示
- `UserData/DathBomb/Staff.json` の `GroupingID` 順・`Index` 順でノートに割り当て
- グループ間の待ち時間を `Interval`（秒）で調整
- `UserData/DathBomb/Images` の PNG を画像として読み込み（ファイル名で参照）
- テキストは TextMeshPro のリッチテキストに対応（`<size=120%>` など）
- 日本語表示用に M PLUS 1m medium のフォントアセットを同梱
- ゲーム内の Mod Settings の **DathBomb** タブで機能の有効／無効を切り替え
- NoodleExtensions の Ghost ノートは対象外

## 動作環境

| 項目 | 内容 |
| --- | --- |
| Beat Saber | 1.47.0 |
| 依存 MOD | BSIPA 4.3.6 / SiraUtil 3.2.0 / BeatSaberMarkupLanguage 1.12.5 / SongCore 3.15.3 |

## インストール

1. Beat Saber を 1.47.0 に合わせる (BSManager などのバージョン管理ツールを推奨)
2. BSIPA と上記の依存 MOD をインストールする
3. [Releases](https://github.com/denpadokei/DathBomb/releases) から `DathBomb-4.0.0-bs1.47.0.zip` をダウンロードし、`Plugins` と `UserData` フォルダをゲームフォルダへ上書きコピーする

## 使い方

1. 表示したい画像を `UserData/DathBomb/Images` に PNG で置きます（JPEG には対応していません）。
2. `UserData/DathBomb/Staff.json` を編集します。ファイルが無い場合は、`Images` 内の PNG から簡易的なスタッフ一覧が初回起動時に自動生成されます。
3. 譜面をプレイすると、ノートが爆弾になり、斬る／ミスするたびに `Staff` の内容が先頭から順に表示されます。

`Staff.json` の各パラメーター:

| パラメーター | 型 | 説明 |
| --- | --- | --- |
| Index | int | 同じグループ内での表示順 |
| GroupingID | int | グループ番号。小さい順に消費され、同じグループ内では `Interval` の影響を受けない |
| Text | string | 表示するテキスト。空なら画像のみ表示 |
| FontSize | float | テキストのサイズ（既定 5） |
| ImageName | string | 表示する画像のファイル名（`Images` フォルダ内）。空なら画像なし |
| ImageScale | float | 画像の大きさの倍率（既定 0.005） |
| ViewTime | float | 表示し続ける秒数（既定 7） |
| Interval | float | 次のグループを送り出すまでの秒数（既定 5） |
| TargetPos | object | 表示位置。`{"x": 0, "y": 1.8, "z": 4}` のように指定し、1 で約 1m |

## 設定

設定は `UserData/DathBomb.json` に保存されます。

| 項目 | 型 | 既定値 | 説明 |
| --- | --- | --- | --- |
| IsBombEnable | bool | true | 爆弾とスタッフ表示を有効にする |

## ビルド

```powershell
git clone https://github.com/denpadokei/DathBomb.git
cd DathBomb
dotnet build .\DathBomb\DathBomb.csproj -c Release
```

`BeatSaberDir` に Beat Saber のインストール先を設定すると、ゲームの参照アセンブリを解決できます。

GitHub Actions の `build-and-release.yml` が push ごとにビルドし、`X.X.X` 形式のタグを push するとリリースを作成します。

## ライセンス

MIT License（`LICENSE`）。
