# SecretMassacreDoom

RJ01389782のゲーム内PCでDOOMを遊べるBepInEx plugin

## 前提

- RJ01389782 (Unity 2022.3 / IL2CPP / Windows x64)
- [BepInEx 6.0.0-be.755 (IL2CPP)](https://builds.bepinex.dev/projects/bepinex_be)

## インストール

- BepInExをRJ01389782のゲームディレクトリに展開
- `SecretMassacreDoom-v*.zip` の内容を `<game>/BepInEx/plugins/SecretMassacreDoom/`に展開
- DOOMのWADを`<game>/BepInEx/plugins/SecretMassacreDoom/`に配置
  - 以下のファイル名を上から順に探索し、最初に見つかったものを使用する
    - `DOOM1.WAD`
    - `FREEDOOM1.WAD`
    - `DOOM.WAD`
    - `DOOM2.WAD`
    - `FREEDOOM2.WAD`

## 遊び方

- ゲーム内のPCを起動 → メニューに追加された「DOOMで遊ぶ」ボタンで起動
- **F12**, メニューの「DOOMで遊ぶ」を再度選択: DOOM離脱

### 開発者向けホットキー

- **F11**: UV調整 (矢印 / Shift+矢印 / S で保存 / R でリセット)

## 開発

submoduleを使用しているので`--recursive`をつけてcloneする

### interop

interopを`game/BepInEx/interop/`に展開する（ゲームをgame/においてbepinexを入れて起動するのが手っ取り早い）

### ビルド

```sh
dotnet build src/SecretMassacreDoom -c Release
```

### WAD

- DOOMのWADを`game/BepInEx/plugins/SecretMassacreDoom/`に配置

### フォーマット

[CSharpier](https://csharpier.com/) で体裁を整え、`dotnet format`で`.editorconfig`のルールに従って修正する。

```sh
# 初回のみ
dotnet tool restore
```

```sh
dotnet csharpier format .
dotnet format
```

## リリース

1. `src/SecretMassacreDoom/SecretMassacreDoom.csproj`の`<Version>`をbumpしてcommit
2. ```sh
   ./tools/release.ps1
   ```

- release.ps1は
  1. csprojのversionを読んでtag
  2. plugin zip とsubmodule込みsource tar.gzを`dist/`に生成
  3. `gh release create`でGitHub Releases にアップロード
- を行う
- `-DryRun` で tag/push せず成果物だけ確認可能。

## ライセンス

GPLv2 ([sinshu/managed-doom](https://github.com/sinshu/managed-doom) をsubmoduleで取り込んでいるため)
