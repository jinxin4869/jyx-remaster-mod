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
  - グラフィック上書き・XML 上書き・オフラインロード・詳細ログ出力・各バグ修正・QoL 機能を個別に切り替えられます。
- **戦闘・進行バグ修正パッチ (`CombatBugFixPatches`, `BuffPatches`, `ProgressionPatches`, `SkillDataPatches`)**
  - 整数除算による確率バフ 0% 化・吸内系の定力除算逆流バグ・バフ名誤記・特技のバフ延長失敗・内傷の逆回復・アイテム欄からの残章消費ミス・実績の武功上限表示漏れ・技／内功の死んだパッシブ 9 件を Harmony パッチで安全に修正します。
  - プレイヤー有利な良性バグ（回復/集気の二重適用・寒冰真気・2周目以降の初回ストーリー解放ボーナスなど）はデフォルト維持とし、設定ファイルで厳密修正モードへ切り替えられます。
- **未実装コンテンツの補完 (`SkillDataPatches`, `LudingjiExpansionPatches`)**
  - `铁血大旗功` Lv16 が参照する未実装奥義 `铁剑门绝学.银河落九天`（`碧落苍穹`・`碧落苍穹.落九天`・`铁剑剑法` 起動）を実行時 XML パッチで補完し、碧血剣の正線・邪線双方のストーリーライン上で `铁血大旗功秘籍` / 未配置だった `铁血大旗功真本` と上限解放を入手できるようにします。
  - ローカルの `StreamingAssets/xml` に同梱されつつ未接続だった鹿鼎記拡張ルート全編（全 39 シナリオ：序章・新仲間 `双儿` 加入・朝廷分岐・少林寺出家・太后戦・嵩山胖頭陀戦・神龍島決戦＆蘇荃会話イベント・神龍教主ルート）と不足戦闘 6 件・NPC 定義・新奥義 `神龙绝学.化骨绵掌`・上位天賦書報酬を実行時に安全接続します。
- **奥義システム改善・発動ロック＆UI 表示 (`AoyiPatches`)**
  - バフなし奥義（14 種）が親技のバフを消去する問題を修正し、親技バフ継承＋15% 威力補正を付与します。
  - 上位奥義・厳条件奥義を優先抽選するよう改善し、武学詳細画面へ **派生奥義・条件 `(√)/(×)`・現在発動確率** の表示および **奥義ロック切替ボタン** を追加します。
- **v1.0.0.6 相当＆周回育成 QoL 機能 (`QualityOfLifePatches`)**
  - 戦闘加速倍率の引き上げ（デフォルト `4.5x`）・初階難易度での残章ドロップ追加・松鼠旅館の箱容量拡張＆品種/レア度ソート・ワンクリック出し入れ＆一括取出・2 周目以降の経験値/武功熟練度ブーストを設定ファイルで調整できます。

## ディレクトリ構成

```text
src/JyxRemasterMod/
├── JyxRemasterMod.csproj         # .NET Framework 3.5 (Unity 5 Mono 互換) ビルド設定
├── Plugin.cs                     # BepInEx エントリポイント
├── Core/
│   ├── OverrideConfig.cs         # BepInEx ConfigFile ラッパー（全機能 ON/OFF 管理）
│   ├── SpriteOverrideStore.cs    # ローカル PNG/JPG デコード＆Sprite キャッシュ
│   └── XmlOverrideStore.cs       # ローカル UTF-8 XML 上書きローダー
└── Patches/
    ├── AssetBundlePatches.cs     # AssetBundleManager 向け Harmony パッチ
    ├── ResourcePatches.cs        # Resource 向け Harmony パッチ
    ├── CombatBugFixPatches.cs    # 戦闘ロジック向け IL Transpiler / Postfix パッチ
    ├── BuffPatches.cs            # ターン経過バフ・デバフ修正パッチ
    ├── ProgressionPatches.cs     # 残章・周回武功上限・シナリオタイポ修正パッチ
    ├── SkillDataPatches.cs       # 技・内功の死んだパッシブ＆鉄剣門未実装奥義の実行時パッチ
    ├── LudingjiExpansionPatches.cs # 鹿鼎記・未公開拡張ルート全編（全39シナリオ＋専用奥義）の実行時接続パッチ
    ├── AoyiPatches.cs            # 奥義優先抽選・奥義ロック切替・条件/実確率 UI 表示・無バフ奥義補正
    └── QualityOfLifePatches.cs   # 戦闘高速化・初階残章ドロップ・箱ソート/一括取出・周回経験値ブースト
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
