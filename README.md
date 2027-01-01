# JyxRemasterMod (Unity 5 / BepInEx 5 Asset, XML & UI Remaster Framework)

Unity 5 (Mono) 向けゲームを本体ファイル無改変のまま拡張するための、**BepInEx 5 + Harmony** ベースの C# プラグインおよび単体テストプロジェクトです。

> [!IMPORTANT]
> **著作権および免責事項**
> - 本リポジトリは非公式・非営利・技術学習目的のオープンソースプロジェクトです。
> - 原作 IP およびゲーム開発元とは一切関係ありません。
> - ゲーム本体バイナリ、アセンブリ DLL、逆コンパイルコード、元画像・音声・シナリオ XML、およびそれらの加工派生物は本リポジトリに一切含みません。
> - ビルドおよび動作検証には、利用者自身がローカルに保有するゲーム環境と BepInEx 5 (x86) が別途必要です。

## 主な機能（v0.5.3）

- **フォールバック付き外部グラフィック差し替え (`SpriteOverrideStore`)**
  - `Mod/Maps/`, `Mod/BattleBg/`, `Mod/CGs/`, `Mod/Heads/`, `Mod/Icons/`, `Mod/Items/`, `Mod/UI/` に配置された画像のみメモリ上で高解像度 `Sprite` として読み込み、未配置の素材は元ゲームのアセットへ自動フォールバックします。
- **ローカル XML 優先読み込み & オフライン起動対応 (`XmlOverrideStore`, `AssetBundlePatches`)**
  - `Mod/Scripts/{name}.xml` が存在する場合はローカル UTF-8 XML を優先返却し、`StreamingAssets/xml` のオフライン読み込みを強制します。
- **世界観A（宋版書閣 · 宣紙墨韻）UI リマスター & ゲーム内 MOD 設定 (`SystemPanelRedesignPatches`, `AudioVolumePatches`, `UiTextScalePatches`)**
  - オプション画面を宣紙・古銅枠・朱印基調へ刷新し、BGM / 効果音の個別音量スライダー・`文字大小`（标准 / 较大 / 超大 の全体連動）・`战斗倍速`・`周回经验`（自動補正 ON/OFF＋人物画面での倍率表示）・`箱子排序`・`奥义优先` をゲーム内から直接切り替えられます。
- **戦闘・進行・安定性バグ修正パッチ (`CombatBugFixPatches`, `BuffPatches`, `ProgressionPatches`, `SkillDataPatches`, `StabilityAndBugFixPatches`)**
  - 整数除算バグ・吸内定力逆流・バフ名誤記・特技バフ延長失敗・内傷逆回復・残章消費ミス・実績上限表示・死んだパッシブ 8 件を修正します。
  - 監査で判明したセーブ非アトミック削除（一時ファイル＋1世代 `.bak` 保護）・洗练時の辞書キー破壊・ランダム効果生成の無限ループ・内功未装備時の Null 参照クラッシュ・天賦の技名誤記（`易经伐髓`→`如来千手法`、`射雕英雄`/`玲珑璇玑`→`九阴神功`/`九阴白骨爪`）・移動範囲探索の重み付き Dijkstra 化を実装しています。
- **未実装コンテンツの補完 (`SkillDataPatches`, `LudingjiExpansionPatches`)**
  - 未実装奥義 `铁剑门绝学.银河落九天` と `铁血大旗功秘籍 / 真本` の正線・邪線配置を補完します。
  - ローカルの `StreamingAssets/xml` に同梱されつつ未接続だった鹿鼎記拡張ルート全編（全 39 シナリオ＋不足戦闘 6 件＋専用奥義 `神龙绝学.化骨绵掌`）を実行時に安全接続します。
- **奥義システム改善＆周回育成 QoL (`AoyiPatches`, `QualityOfLifePatches`)**
  - 無バフ奥義の親技バフ継承＋15% 補正、上位奥義優先、武学詳細での派生奥義・条件 `(√)/(×)`・実確率表示と奥義ピン留めを提供します。
  - 戦闘高速化・初階難易度残章ドロップ・松鼠旅館の箱容量拡張＆品種/レア度ソート・`一键存取`・`箱内全部取出`・2周目以降の自動経験値ブーストを備えています。

## ディレクトリ構成

```text
├── PRODUCT.md                         # プロダクト前提・制約・対象画面の定義
├── DESIGN.md                          # 世界観A（宋版書閣 · 宣紙墨韻）デザイントークン仕様
├── src/JyxRemasterMod/
│   ├── JyxRemasterMod.csproj          # .NET Framework 3.5 (Unity 5 Mono 互換) ビルド設定
│   ├── Plugin.cs                      # BepInEx エントリポイント
│   ├── Core/
│   │   ├── HarmonyPatchLoader.cs      # クラス単位 try/catch の安全な Harmony 登録
│   │   ├── OverrideConfig.cs          # BepInEx ConfigFile ラッパー（全機能 ON/OFF 管理）
│   │   ├── SpriteOverrideStore.cs     # ローカル PNG/JPG デコード＆Sprite キャッシュ
│   │   └── XmlOverrideStore.cs        # ローカル UTF-8 XML 上書きローダー
│   ├── Logic/                         # Unity 非依存の純粋 C# ロジック層（単体テスト対象）
│   │   ├── AtomicFileWriter.cs        # 一時ファイル＋.bak 保護付きセーブ書込
│   │   ├── ItemSortKey.cs             # 品種・レア度降順・名称ソート比較器
│   │   ├── MoveRangeSolver.cs         # 重み付き 11x4 盤面 Dijkstra 移動範囲探索
│   │   ├── TalentSkillMatcher.cs      # 天賦・技名不一致の補完ルール判定
│   │   └── UiTextScaleCalculator.cs   # グローバル文字サイズ倍率・上下限計算
│   ├── UI/
│   │   ├── ModTheme.cs                # 世界観A カラー定数＆手続き型 Sprite 生成
│   │   └── UiControlFactory.cs        # Unity 5.1 uGUI 共通ビルダー（宣紙枠・スライダー等）
│   ├── Services/
│   │   ├── AudioVolumeService.cs      # BGM / 効果音の個別音量永続化と反映
│   │   └── UiDisplaySettingsService.cs# グローバル文字サイズ永続化とリアルタイム更新
│   └── Patches/
│       ├── AssetBundlePatches.cs
│       ├── ResourcePatches.cs
│       ├── CombatBugFixPatches.cs
│       ├── BuffPatches.cs
│       ├── ProgressionPatches.cs
│       ├── SkillDataPatches.cs
│       ├── LudingjiExpansionPatches.cs
│       ├── AoyiPatches.cs
│       ├── QualityOfLifePatches.cs
│       ├── StabilityAndBugFixPatches.cs
│       ├── AudioVolumePatches.cs
│       ├── SystemPanelRedesignPatches.cs
│       └── UiTextScalePatches.cs
└── tests/JyxRemasterMod.Tests/
    ├── JyxRemasterMod.Tests.csproj    # .NET 8 単体テストランナー（Logic/ を直接検証）
    └── Program.cs
```

## ビルド・テスト手順（WSL2 Ubuntu / bash）

```bash
# プラグイン本体のビルド（ローカルのゲームフォルダを指定）
export JYX_GAME_DIR="/mnt/c/Users/<user>/.../game"
dotnet build src/JyxRemasterMod/JyxRemasterMod.csproj -c Release

# Unity 非依存 Logic 層の単体テスト実行
dotnet run --project tests/JyxRemasterMod.Tests/JyxRemasterMod.Tests.csproj -c Release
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
