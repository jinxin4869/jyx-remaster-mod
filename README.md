# JyxRemasterMod (Unity 5 / BepInEx 5 Asset & XML Override Framework)

Unity 5 (Mono) 向けゲームを本体ファイル無改変のまま拡張するための、**BepInEx 5 + Harmony** ベースの C# プラグインおよび補助ツールです。

> [!IMPORTANT]
> **著作権および免責事項**
> - 本リポジトリは非公式・非営利・技術学習目的のオープンソースプロジェクトです。
> - 原作 IP およびゲーム開発元とは一切関係ありません。
> - ゲーム本体バイナリ、アセンブリ DLL、逆コンパイルコード、元画像・音声・シナリオ XML、およびそれらの加工派生物は本リポジトリに一切含みません。
> - ビルドおよび動作検証には、利用者自身がローカルに保有するゲーム環境と BepInEx 5 (x86) が別途必要です。

## 主な機能

- **フォールバック付き外部グラフィック差し替え (`SpriteOverrideStore`)**
  - `Mod/Maps/`, `Mod/BattleBg/`, `Mod/CGs/`, `Mod/Heads/`, `Mod/Icons/`, `Mod/Items/` 等に配置された画像のみメモリ上で高解像度 `Sprite` として読み込み、未配置の素材は元ゲームのアセットへ自動フォールバックします。
  - 一度デコードした `Sprite` はキャッシュし、不要なディスク I/O を抑えます。
- **ローカル XML 優先読み込み & オフライン起動対応 (`XmlOverrideStore`, `AssetBundlePatches`)**
  - `Mod/Scripts/{name}.xml` が存在する場合はローカル UTF-8 XML を優先返却します。
  - `xml` AssetBundle の取得先をローカル `StreamingAssets/xml` へ向けることで、オフライン環境でも安定動作します。
- **設定ファイルによる機能 ON/OFF (`BepInEx/config/com.jyx.remaster.cfg`)**
  - グラフィック上書き・XML 上書き・オフラインロード・詳細ログ出力を個別に切り替えられます。

## ディレクトリ構成

```text
src/JyxRemasterMod/
├── JyxRemasterMod.csproj      # .NET Framework 3.5 (Unity 5 Mono 互換) ビルド設定
├── Plugin.cs                  # BepInEx エントリポイント
├── Core/
│   ├── OverrideConfig.cs      # BepInEx ConfigFile ラッパー
│   ├── SpriteOverrideStore.cs # ローカル PNG/JPG デコード＆Sprite キャッシュ
│   └── XmlOverrideStore.cs    # ローカル UTF-8 XML 上書きローダー
└── Patches/
    ├── AssetBundlePatches.cs  # AssetBundleManager 向け Harmony パッチ
    └── ResourcePatches.cs     # Resource 向け Harmony パッチ
```

## ビルド手順（WSL2 Ubuntu / bash）

環境変数 `JYX_GAME_DIR` にローカルのゲーム作業フォルダ（BepInEx 5 x86 導入済み）を指定してビルドします。

```bash
export JYX_GAME_DIR="/mnt/c/Users/<user>/.../game"
dotnet build src/JyxRemasterMod/JyxRemasterMod.csproj -c Release
```

ビルド出力の `JyxRemasterMod.dll` を `$(JYX_GAME_DIR)/BepInEx/plugins/JyxRemasterMod/` に配置してゲームを起動します。

## Unity 5.1.x 向け BepInEx 設定の注意点

Unity 5.1.3f1 では BepInEx 5 の既定エントリポイント（`UnityEngine.Application:.cctor`）が `MonoManager::ReloadAssembly` 完了前に実行されてクラッシュするため、`BepInEx/config/BepInEx.cfg` の `[Preloader.Entrypoint]` を以下のように設定します。

```ini
[Preloader.Entrypoint]
Assembly = Assembly-CSharp.dll
Type = LoadingUI
Method = Start
```
