<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="./assets/readme/hero-dark.ja.webp">
    <img src="./assets/readme/hero-light.ja.webp" width="100%" alt="BD2VoiceRestore — 『ブラウンダスト2』3.5周年スタンドアロンPCクライアントの旧ボイス復元MOD。ゲーム内の設定画面からそのまま切り替え可能">
  </picture>
</p>

<p align="center">
  <a href="./README.md">中文</a> ·
  <a href="./README.en.md">English</a> ·
  <b>日本語</b> ·
  <a href="./README.ko.md">한국어</a>
</p>

<p align="center">
  <a href="https://github.com/Haoo-7/BD2VoiceRestore/releases"><img src="https://img.shields.io/github/v/release/Haoo-7/BD2VoiceRestore?label=%E3%83%80%E3%82%A6%E3%83%B3%E3%83%AD%E3%83%BC%E3%83%89&color=047857&labelColor=454545&style=flat" alt="ダウンロード"></a> <img src="https://img.shields.io/badge/%E5%AF%BE%E5%BF%9C%E3%82%B2%E3%83%BC%E3%83%A0-3.5%E5%91%A8%E5%B9%B4%20PC%E7%89%88%20v2.40.15-be123c?style=flat&labelColor=454545" alt="対応ゲーム: 3.5周年 PC版 v2.40.15"> <img src="https://img.shields.io/badge/%E5%8B%95%E4%BD%9C%E7%92%B0%E5%A2%83-Windows%20%28x64%29-1d4ed8?style=flat&labelColor=454545" alt="動作環境: Windows (x64)">
  <br>
  <img src="https://img.shields.io/badge/%E5%BF%85%E9%A0%88%E7%92%B0%E5%A2%83-BepInEx%205%20%28x64%29-c2410c?style=flat&labelColor=454545" alt="必須環境: BepInEx 5 (x64)"> <img src="https://img.shields.io/badge/%E5%88%87%E6%9B%BF%E3%83%A2%E3%83%BC%E3%83%89-%E5%8E%9F%E7%89%88%20%7C%20%E6%B7%B7%E6%90%AD%20%7C%20%E5%AE%98%E6%96%B9-4d7c0f?style=flat&labelColor=454545" alt="切替モード: 原版 | 混搭 | 官方"> <a href="https://github.com/Haoo-7/BD2VoiceRestore/blob/main/LICENSE"><img src="https://img.shields.io/badge/MIT-a16207?style=flat" alt="MIT"></a>
</p>

**『ブラウンダスト2』3.5周年スタンドアロンPCクライアント**では、日本語キャラクターボイスパック 88 個のうち 80 個が `1.4 KB` の空ファイル（ダミー）に差し替えられています。この MOD を導入すると、旧声優のボイスがすべて戻ってきます。
<sub>対応ゲーム Ver. v2.40.15 · Mod v1.2.5</sub>

<p align="center">
  <img src="./assets/readme/settings.webp" width="100%" alt="実機スクリーンショット：ゲーム内の「設定 → 言語」画面。青枠で囲まれた「ボイスパック（语音包）」の行が追加され、原版 / 混搭 / 官方の3モードを切り替え可能">
</p>

<p align="center"><sub>実機スクリーンショット · 青枠の行のみ MOD によって追加されており、それ以外はゲーム純正の UI です（現在の MOD 内ボタン表記は中国語：原版 / 混搭 / 官方）</sub></p>

## できること

旧クライアントの音声ファイルを持ち込んだり、再パックしたり、ゲームファイルを上書きしたりは一切しません——実行時にバンドルの読み込み先を公式 CDN 上のオリジナルパックへリダイレクトするだけです。

そのため、旧声優のボイスを聴きながら**スタンドアロンPC版ならではの R18 ビジュアルと演出をそのまま維持**できます。シークレットイベント／ふれあい（心契之约）の日本語ボイスもそのまま残り、コード上でミュートされていたストーリーカセットの会話ボイスも再び再生されるようになります。

## インストール方法

**① BepInEx 5 (x64) を導入する**

[BepInEx Releases](https://github.com/BepInEx/BepInEx/releases) から `BepInEx_win_x64_5.4.23.x.zip` をダウンロードし、ゲームのルートフォルダ（`BrownDust II.exe` と同じ階層）に解凍します（`winhttp.dll` と `BepInEx` フォルダが配置されていることを確認してください）。

一度ゲームを起動して設定ファイルを生成させた後、`BepInEx\config\BepInEx.cfg` を開き、`[Chainloader]` セクションの下記項目を `true` に変更します：

```ini
[Chainloader]
HideManagerGameObject = true
```

> [!IMPORTANT]
> この設定は**必ず有効にしてください**。Unity 2022 ではシーン遷移時にプラグインマネージャーの GameObject が破棄されるため、有効にしないとシーン移動後に MOD が機能しなくなります。

**② プラグインを配置する**

[Releases](https://github.com/Haoo-7/BD2VoiceRestore/releases) から `BD2VoiceRestore.dll` をダウンロードし、以下に配置します：

```text
<ゲームルート>\BepInEx\plugins\BD2VoiceRestore\BD2VoiceRestore.dll
```

**③ ゲームを起動する**

初回読み込み時や日本語ボイスへ切り替えた際、未キャッシュのオリジナルボイスパックがゲーム内蔵の Addressables を通じて公式 CDN から自動ダウンロードされます。**初回のみ数秒かかりますが**、以降はローカルキャッシュから即座に読み込まれます。

**アンインストール**：`BepInEx\plugins\BD2VoiceRestore` フォルダごと削除するだけで、即座に元の状態へ戻ります（ゲームファイルへの書き込み・置換は一切行いません）。

### お手軽導入：AI エージェントに任せる

ローカルコマンドを実行できる AI エージェント（Antigravity、Claude Code、Codex、Cursor など）をお使いの場合、リポジトリの URL と以下のプロンプトをそのまま渡せば、ゲームフォルダの特定からダウンロード・設定まで自動で完了できます：

```text
このリポジトリの手順に従って、『ブラウンダスト2』スタンドアロンPCクライアント用の旧ボイス復元プラグイン BD2VoiceRestore をインストールしてください：
https://github.com/Haoo-7/BD2VoiceRestore

要件：
1. この PC 上のゲームインストールディレクトリ（BrownDust II.exe があるフォルダ）を特定し、現在ゲームが起動していないことを確認する。
2. ゲームディレクトリに BepInEx 5 (win_x64) が未導入の場合、BepInEx Releases からダウンロードしてゲームルートに展開する。
3. このリポジトリの Releases から最新の BD2VoiceRestore.dll をダウンロードし（またはソースを取得して scripts/build.ps1 でビルドし）、<ゲームルート>\BepInEx\plugins\BD2VoiceRestore\BD2VoiceRestore.dll に配置する。
4. <ゲームルート>\BepInEx\config\BepInEx.cfg の [Chainloader] 配下で HideManagerGameObject = true になっていることを確認する（ファイルが未生成の場合は、一度ゲームを起動するよう案内するか設定ファイルを事前作成する）。
5. 完了後、確認結果と実施した手順を報告する。
```

## ゲーム内での切り替え（3モード）

切り替えオプションは公式 UI と同じデザインでゲーム内の設定画面に直接組み込まれています。ショートカットキーを覚えたり、外部ウィンドウを開いたりする必要はありません。

**設定 → 言語** の「音声言語」の下に、**ボイスパック**（画面上は `语音包`）の行が追加されます：

| モード | 挙動 | おすすめの用途 |
| --- | --- | --- |
| **オリジナル版 (`原版`)** `FullOriginal` | オリジナルパックが存在するすべてのキャラ・絆の客・NPC・ストーリーで旧声優を使用。旧パックが存在しない完全新規キャラ（例：`021001`）は自動で新版にフォールバック | 従来の声を楽しみたいとき（デフォルト） |
| **ハイブリッド (`混搭`)** `HybridFallback` | `1.4 KB` の空ファイルに差し替えられたパックのみ旧版を復元。公式で新録ボイスが実装済みのキャラは新声優をそのまま使用 | 公式の新規収録分は活かしたいとき |
| **公式版 (`官方`)** `OfficialR18` | 3.5周年公式のデフォルトボイスをそのまま使用 | その場で A/B 比較したいとき |

横の **`?`** ボタンをクリックすると、いつでも 3 モードの説明ポップアップを確認できます。切り替え後、**キャラクターボイスは即座にホットリロード**されます。ストーリーや絆の客は一度退出して入り直すことで反映されます。

## 対応範囲

| コンテンツ | 公式ストア版 | スタンドアロンPC版（初期状態） | 本プラグイン導入後 |
| --- | --- | --- | --- |
| **キャラクターボイス** | 既存ボイス | 順次再録中（日本語パック 88 個中 80 個が空ダミー） | 全員の旧ボイスを復元（完全新規キャラは自動フォールバック） |
| **ストーリー／カセットボイス** | 既存ボイス | 未提供（コード上で `VoiceVersion == 1` によりミュート） | 会話およびカットシーン Timeline のミュート制限を解除 |
| **絆の客ボイス** | 既存ボイス | 順次再録中（日本語パック 16 個がすべて空ダミー） | 旧ボイスを復元（ハイブリッド時は実装状況に応じて補完） |
| **シークレットイベント（心契之约）** | 日本語ボイスなし | 日本語ボイスあり | 専用パススルー保護により完全維持 |
| **R18 ビジュアル** | 通常仕様 | R18 仕様 | スタンドアロンPC版の R18 グラフィック・演出を完全維持 |

## 動作原理

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="./assets/readme/how-it-works-dark.ja.svg">
    <img src="./assets/readme/how-it-works.ja.svg" width="100%" alt="動作フロー：Addressables の file.json を読み込んでパック名とバイト数のインデックスを作成し、選択モードに応じてバンドルパスをオリジナルパックへリダイレクトして FMOD に渡す。アンロード時も同一のマッピングを使用">
  </picture>
</p>

起動時に `persistentDataPath\com.unity.addressables\file.json` を一度読み込み、**パック名 → バイト数** のインデックスを構築します（読み取り専用・更新日時キャッシュ付き）。その後、Harmony で `SoundManager` のロード／アンロード処理をフックし、要求パスを `オリジナル` / `_R18` の 2 候補に正規化して、現在のモードに応じた方を返します。

意図的な設計上のポイント：

- **ロードとアンロードで同一のマッピングを使用**：そうしないとアンロード時に一度もロードしていないパスを解放しようとして、バンクのリークや誤アンロードが発生します。
- **`VoiceVersion` を強制的に `0` にして**カセットのミュート判定を解除しつつ、`IsCanPlayVoiceSound` 内部ではネスト深度カウンターによるパススルー制御を行っているため、**シークレットイベント（心契之约）の日本語ボイスが誤って消えることはありません**。
- **`OfficialR18` モードではパス書き換えを一切行わない**ため、純粋な比較対象（コントロール群）として機能します。

## 設定項目

初回起動後に `BepInEx\config\com.bd2.voicerestore.cfg` が生成されます：

| 設定項目 | デフォルト値 | 説明 |
| --- | --- | --- |
| `Mode` | `FullOriginal` | `FullOriginal` / `HybridFallback` / `OfficialR18` |
| `StubThresholdBytes` | `51200` | ハイブリッドモードで空ダミーを判定するサイズ閾値（デフォルト 50 KB、空ファイルは約 1.4 KB） |
| `EnableDebugLogs` | `true` | パスのリダイレクト履歴を `BepInEx\LogOutput.log` に出力するか |
| `ShowFloatingButton` | `false` | 画面上の独立フローティングバーを表示するか（デフォルト OFF、純正設定画面を使用） |
| `ToggleHotkey` | `F8` | `ShowFloatingButton = true` のとき、フローティングバーの表示／非表示を切り替え |

## よくある質問（FAQ）

<details>
<summary><b>導入したのに音がまったく出ない場合は？</b></summary>

順に確認してください：① `BepInEx.cfg` の `HideManagerGameObject` が `true` になっているか、② `LogOutput.log` に `[BD2 Voice Restore] Loaded` のログが出ているか、③ DLL を `plugins\` 直下ではなく `plugins\BD2VoiceRestore\` サブフォルダに配置しているか。
</details>

<details>
<summary><b>ゲームのアップデート後にプラグインが動かなくなった場合は？</b></summary>

本プラグインは `SoundManager` や Addressables の内部構造をフックしているため、メジャーアップデート後にシグネチャが一致しなくなる場合があります。まず [Releases](https://github.com/Haoo-7/BD2VoiceRestore/releases) に新バージョン対応版が出ていないか確認し、DLL を差し替えてください。**BepInEx の再インストールは不要**で、ボイスパックの再ダウンロードも不要です（ローカルキャッシュはそのまま残ります）。ログに `Target method not found, skipping patch` と出ている場合がこの状態です。
</details>

<details>
<summary><b>モードを切り替えても変化がない場合は？</b></summary>

キャラクターボイスは即座にホットリロードされますが、**ストーリーや絆の客は一度退出して入り直すことで**ボイスパックが再読み込みされます。また、特定のモードへ初めて切り替えた直後は CDN から未キャッシュのパックを取得しているため、少し待ってから再度お試しください。
</details>

<details>
<summary><b>ログはどこにありますか？</b></summary>

`<ゲームルート>\BepInEx\LogOutput.log` です。`EnableDebugLogs` が有効な場合、すべてのパスリダイレクトが `[AddOrLoadBank] (FullOriginal) 元のパス -> 新しいパス` の形式で記録されます。切り分け時は `->` で検索してください。
</details>

## 開発者向け：ローカルビルド

フルの .NET SDK は不要で、PowerShell 7 内蔵の Roslyn を使ってゲームディレクトリに対して直接コンパイルできます：

```powershell
# 1. ビルド（ゲームディレクトリを自動検出。$env:BD2_GAME_DIR または -GameDir で指定も可）
pwsh -NoProfile -File .\scripts\build.ps1

# 2. ローカルの実 file.json と Assembly-CSharp.dll を使った自動テストを実行
pwsh -NoProfile -File .\scripts\test.ps1

# 3. ゲームディレクトリへ配置（BepInEx 5 導入済み、または -BepInExSource <パス> を指定）
pwsh -NoProfile -File .\scripts\install.ps1

# プラグインのみアンインストール（BepInEx は残す）
pwsh -NoProfile -File .\scripts\install.ps1 -Uninstall

# プラグインと BepInEx を完全にアンインストール
pwsh -NoProfile -File .\scripts\install.ps1 -Uninstall -RemoveBepInEx

# （任意）公式 CDN からオリジナルボイスパックをオフラインバックアップ
pwsh -NoProfile -File .\scripts\backup-voices.ps1 -OutDir .\BD2_VoiceBackup -Language JP
```

コード構成：

| ファイル | 役割 |
| --- | --- |
| `Plugin.cs` | エントリーポイント、設定バインド、Harmony 初期化 |
| `VoiceBundleIndex.cs` | `file.json` の解析、3 モードのパック選択ロジック |
| `VoiceRestorePatches.cs` | パスリダイレクト、ミュート解除、ホットリロード |
| `NativeSettingUIIntegration.cs` | ゲーム純正設定画面への UI 注入 |
| `VoiceSwitcherUI.cs` | 任意表示のフローティングバー（`ShowFloatingButton`） |

## ロードマップ

- [x] オリジナル／ハイブリッド／公式の 3 モード切り替え＆即時ホットリロード
- [x] スタンドアロンPC版におけるカセットストーリーのミュート解除、シークレットイベント日本語ボイスおよび R18 ビジュアルの保持
- [x] ゲーム純正設定画面へのシームレス統合（`設定 → 言語 → ボイスパック [?]`）および公式風ツールチップ
- [x] 公式 CDN からのオリジナルボイスパック無劣化オフライン抽出・バックアップスクリプト（`scripts/backup-voices.ps1`）
- [ ] **`LocalVoiceBackupDir` ローカルオフライン直接読み込み**：将来的に公式のサービス終了や CDN からの旧ボイスパック削除が起きた場合に備え、ローカルバックアップフォルダを優先読み込みするロジックを追加予定——`FMODUnity.RuntimeManager.LoadBankFile` でローカルの `.bytes` を直接読み込み、CDN ダウンロードをスキップすることでオフラインバックアップを永久に利用可能にします。

## 適用範囲と免責事項

- ローカルの FMOD ボイスパスルーティング、ストーリーのミュート判定、設定画面 UI のみを変更し、**ネットワーク通信・ステータス数値・戦闘ロジックには一切触れません**。
- オンラインゲームにおけるクライアントへのあらゆるインジェクションは、理論上、公式の利用規約（ToS）に違反する可能性があります。自己責任でご使用ください。
- 本プロジェクトのソースコードは [MIT License](./LICENSE) のもとで公開されています。
