# lib/ — Reference assemblies (not included)

The DLLs required to build this plugin belong to the game and to BepInEx, and are
**not redistributed here**. Copy them from your own installation into this folder.

このプラグインのビルドに必要な DLL は、ゲーム本体および BepInEx に属するものです。
**リポジトリには同梱していません。** 各自のインストール先からこのフォルダへコピーしてください。

## Required files / 必要なファイル

| File | Copy from / コピー元 |
|---|---|
| `UnityEngine.dll` | `<Game>\HoneySelect2_Data\Managed\` |
| `UnityEngine.CoreModule.dll` | `<Game>\HoneySelect2_Data\Managed\` |
| `UnityEngine.IMGUIModule.dll` | `<Game>\HoneySelect2_Data\Managed\` |
| `BepInEx.dll` | `<Game>\BepInEx\core\` |
| `0Harmony.dll` | `<Game>\BepInEx\core\` |

`<Game>` is your Honey Select 2 root, e.g. `D:\Games\HoneySelect2`.

`<Game>` は Honey Select 2 のインストール先（例: `D:\Games\HoneySelect2`）。

`Assembly-CSharp.dll` is **not** needed. The plugin finds the game's key-reading methods
by reflection at startup, so it never references game types at compile time.

`Assembly-CSharp.dll` は**不要**です。本プラグインはキーを読むゲーム側のメソッドを
起動時にリフレクションで探すため、コンパイル時にゲームの型を参照しません。

## Version note / バージョンについて

Built and tested against **BepInEx 5.4.23 (Mono x64)** on **HS2DX / Unity 2018.4.11f1**.
Other BepInEx 5.4.x releases are expected to work.

**BepInEx 5.4.23（Mono版 x64）** / **HS2DX（Unity 2018.4.11f1 ベース）** で
ビルド・動作確認しています。他の 5.4.x でも動作すると思われます。
