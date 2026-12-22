# Vanilla Key Blocker

A BepInEx plugin for **Honey Select 2 / Honey Select 2 Libido DX** that makes the
**vanilla game ignore the keys you choose**, while **plugins still see them**.
Kill shortcuts you never use, then reuse those keys for your plugin hotkeys.

Honey Select 2 / Honey Select 2 Libido DX 向けの BepInEx プラグイン。
**指定したキーをゲーム本体（バニラ）にだけ無視させ、プラグインには素通し**します。
使わないショートカットを殺し、空いたキーをプラグインのホットキーに転用できます。

> **Version 0.3.0.0 (beta)** — see [Known limitations](#known-limitations--既知の制限).
> **v0.3.0.0（β版）** — [既知の制限](#known-limitations--既知の制限) を確認してください。

**Author / 作者**: isimodaman（いしもだマン）

---

## Concept / コンセプト

Some vanilla shortcuts are just in the way. In H scenes, `9` cycles the fluid effect and
`-` cycles the urine effect — easy to hit by accident, and many players never want them.
Those keys are also perfectly good hotkeys, but assigning a plugin to them means the vanilla
action fires too.

バニラのショートカットには、邪魔なだけのものがあります。H シーンの `9`（汁表現の切り替え）と
`-`（尿表現の切り替え）は誤爆しやすく、使わない人も多いはずです。しかもキーとしては押しやすい
位置にあり、プラグインに割り当てたくても、押せばバニラの機能まで一緒に動いてしまいます。

**This plugin takes a key away from the vanilla game only.** Plugins that read the same key
keep working, so the key becomes yours to reassign.

**本プラグインは、キーをバニラからだけ取り上げます。** 同じキーを読むプラグインはそのまま
動くので、そのキーを自由に割り当て直せます。

---

## What it does / 何ができるか

| | |
|---|---|
| **Block a list of keys** / キーの一覧を無効化 | Add any keys to `Keys`. `9` and `-` are registered by default / `Keys` に好きなキーを追加。既定で `9` と `-` が登録済み |
| **Add by pressing a key** / キーを押して登録 | Press the button in ConfigurationManager, then the key. No need to know its name / ConfigurationManager のボタンを押してからキーを押すだけ。名前を調べる必要はない |
| **Modifier-aware entries** / 修飾キー付きの指定 | `Ctrl+0` blocks `0` only while Ctrl is held / `Ctrl+0` なら Ctrl を押している間の `0` だけを無効化 |
| **Plugins unaffected** / プラグインは影響なし | Only the game's own code is redirected / ゲーム本体のコードだけを差し替える |
| **On/off switch** / オンオフ | `Enable Plugin` turns blocking off without emptying the list / `Enable Plugin` で、一覧を消さずに無効化だけを止められる |
| **Live changes** / 即時反映 | Edits apply immediately, no restart / 設定の変更は再起動なしで反映 |
| **One settings folder** / 設定は1か所 | The settings file lives in `UserData\setting_VanillaKeyBlocker\`. Back up that folder and you are done / 設定ファイルは `UserData\setting_VanillaKeyBlocker\` に置く。バックアップはこのフォルダを写すだけ |

It covers every place the vanilla game reads a key, in every scene — not only H scenes.

H シーンに限らず、バニラがキーを読むすべての場所・すべてのシーンが対象です。

---

## Requirements / 動作環境

| | |
|---|---|
| Game / ゲーム | Honey Select 2, Honey Select 2 Libido DX |
| Platform | Unity 2018.4.11f1 base |
| BepInEx | **5.4.23 (Mono x64)** — built and tested / ビルド・動作確認 |
| Recommended / 推奨 | [ConfigurationManager](https://github.com/BepInEx/BepInEx.ConfigurationManager) |

ConfigurationManager makes editing the key list easy. Without it, edit the `.cfg` file directly.

ConfigurationManager があればキーの一覧を簡単に編集できます。無い場合は `.cfg` を直接編集します。

---

## Installation / インストール

1. Place `HS2_VanillaKeyBlocker.dll` in `BepInEx\plugins\VanillaKeyBlocker\`.
   `HS2_VanillaKeyBlocker.dll` を `BepInEx\plugins\VanillaKeyBlocker\` に置きます。
2. Launch the game. The settings file `UserData\setting_VanillaKeyBlocker\com.isimodaman.hs2.vanillakeyblocker.cfg`
   is created in the game folder (not in `BepInEx\config`).
   ゲームを起動すると、ゲームフォルダに設定ファイル `UserData\setting_VanillaKeyBlocker\com.isimodaman.hs2.vanillakeyblocker.cfg`
   が作られます（`BepInEx\config` ではありません）。

> **Updating from v0.2.0.0 or earlier:** the old `BepInEx\config\com.isimodaman.hs2.vanillakeyblocker.cfg`
> is moved to the new folder on the first launch, so your key list is kept.
>
> **v0.2.0.0 以前からの更新：** 初回起動時に旧 `BepInEx\config\com.isimodaman.hs2.vanillakeyblocker.cfg`
> を新しいフォルダへ移すので、キーの一覧はそのまま引き継がれます。

> ⚠ **`9` and `-` are blocked as soon as you install it.** Remove them from `Keys` if you
> want those vanilla shortcuts back.
>
> ⚠ **導入した時点で `9` と `-` は無効になります。** バニラのショートカットに戻したい場合は、
> `Keys` から消してください。

When it loads, the BepInEx log shows a line like
`Patched 92 vanilla methods that read keys in 120 ms`.

読み込まれると、BepInEx のログに `Patched 92 vanilla methods that read keys in 120 ms`
のような行が出ます。

---

## Usage / 使い方

### Block keys / キーを無効化する

Open ConfigurationManager and find **HS2-Vanilla Key Blocker** > `Block Keys` > `Keys`.

ConfigurationManager で **HS2-Vanilla Key Blocker** > `Block Keys` > `Keys` を開きます。

```
Keys   [ 9, -                                   ]
       [ Add by pressing a key ]  [ Remove last ]
       Blocking: Alpha9, Minus
```

1. Click **Add by pressing a key**, then press the key you want to block. Hold Ctrl / Shift / Alt
   with it to register a combination such as `Ctrl+Keypad0`. To register a modifier key on its
   own, press and release it alone. `Esc` cancels; after 10 seconds it cancels by itself.
   **Add by pressing a key** を押してから、無効化したいキーを押します。Ctrl / Shift / Alt を押しながらなら
   `Ctrl+Keypad0` のような組み合わせで登録されます。修飾キーそのものを登録するときは、それだけを押して離します。
   `Esc` で取り消し、10 秒たつと自動で取り消します。
2. **Remove last** removes the last entry in the list.
   **Remove last** で一覧の最後の1つを消します。
3. The **Blocking** line shows what is actually blocked. A name it cannot read appears in red.
   **Blocking** の行に、実際に無効化しているキーが出ます。読めない名前は赤字で出ます。

While it waits for a key, every key is withheld from the vanilla game, so pressing `F1` there
does not open the options screen.

キーの待ち受け中はバニラにどのキーも渡さないので、そこで `F1` を押してもオプション画面は開きません。

You can also type into the field directly. Separate keys with commas.

入力欄に直接書くこともできます。キーはカンマで区切ります。

```
9, -, M, Ctrl+0, Numpad0
```

Then assign the freed keys to whichever plugin you like. That plugin will react; the vanilla
game will not.

空いたキーを、好きなプラグインのホットキーに割り当てます。プラグインは反応し、バニラは反応しません。

### How to write keys / キーの書き方

| Write / 書き方 | Meaning / 意味 |
|---|---|
| `M`, `F`, `Space` | Unity `KeyCode` names, case-insensitive / Unity の `KeyCode` 名（大文字小文字は問わない） |
| `9`, `0` | Digits are the top-row number keys (`Alpha9`, `Alpha0`) / 数字は上段の数字キー |
| `-` | The minus key (`Minus`; the「ほ」key on JIS layouts) / マイナスキー（JIS 配列の「ほ」） |
| `Keypad5`, `UpArrow`, `F11`, `Mouse3` | Any other `KeyCode` name / その他の `KeyCode` 名 |
| `Numpad0`, `Num5`, `Esc`, `Del`, `PgUp`, `Enter` | Common short names are accepted too / よく使う略称も通る |
| `Ctrl+0`, `Shift+M`, `Alt+F` | Blocks only while that modifier is held (left or right) / その修飾キーを押している間だけ無効化（左右は区別しない） |

A plain entry such as `0` blocks the key with or without modifiers. An unknown name is skipped,
shown in red on the **Blocking** line, and reported in the BepInEx log at startup.
`+` and `,` separate entries, so keypad `+` must be written as `NumpadPlus` (or registered with the button).

`0` のように修飾キーを付けない指定は、修飾キーの有無に関係なく無効化します。
読めない名前は無視され、**Blocking** の行に赤字で出るほか、起動時に BepInEx のログにも警告が出ます。
`+` と `,` は区切り文字なので、テンキーの `+` は `NumpadPlus` と書きます（ボタンで登録しても構いません）。

The full list of names is Unity's
[KeyCode](https://docs.unity3d.com/2018.4/Documentation/ScriptReference/KeyCode.html).

名前の一覧は Unity の
[KeyCode](https://docs.unity3d.com/2018.4/Documentation/ScriptReference/KeyCode.html) を参照してください。

---

## Configuration / 設定項目

| Section | Key | Default | Notes / 備考 |
|---|---|---|---|
| General | Enable Plugin | `true` | Off = every key reaches the vanilla game again. The `Keys` list is kept / オフにするとすべてのキーがバニラに届く。`Keys` の一覧は残る |
| Block Keys | Keys | `9, -` | Keys the vanilla game ignores. Empty = block nothing / バニラに無視させるキー。空なら何も無効化しない |

ConfigurationManager lists sections alphabetically, so `Block Keys` appears above `General`.

ConfigurationManager はセクションを名前順に並べるので、`Block Keys` が `General` より上に出ます。

---

## Known limitations / 既知の制限

- **A blocked key is blocked in every scene.** Blocking `9` also stops the vanilla background
  image switch (keys `8`/`9`), not only the H scene shortcut. There is no per-scene setting.
  **無効化したキーは全シーンで無効です。** `9` を無効化すると、H シーンのショートカットだけでなく、
  背景画像の切り替え（`8`/`9` キー）も止まります。シーンごとの設定はありません。

- **"Press any key" checks are not blocked.** Some popups and loading screens close on any key
  (`Input.anyKey` / `anyKeyDown`). Those checks do not say which key, so a blocked key still
  triggers them.
  **「何かキーを押す」系の判定は止まりません。** 一部のポップアップや読み込み画面は、どのキーでも
  閉じます（`Input.anyKey` / `anyKeyDown`）。どのキーかを区別しない判定なので、無効化したキーでも反応します。

- **Virtual axes, buttons and text input are not blocked.** Input that goes through Unity's
  InputManager (`GetAxis` / `GetButton`) and typing into the game's text fields does not pass
  through the key checks this plugin redirects.
  **仮想軸・ボタン・文字入力は止まりません。** Unity の InputManager（`GetAxis` / `GetButton`）を
  経由する入力と、ゲームの入力欄への文字入力は、本プラグインが差し替えるキー判定を通りません。

- **Plugins that read keys through vanilla code are blocked too.** A plugin that calls the
  game's own key-handling methods goes through the redirected code. Ordinary plugin hotkeys
  (including those bound in ConfigurationManager) read keys themselves and are unaffected.
  **バニラのコードを経由してキーを読むプラグインは、一緒に止まります。** ゲームのキー処理メソッドを
  呼ぶプラグインは、差し替えたコードを通るためです。ふつうのプラグインのホットキー
  （ConfigurationManager で割り当てるものを含む）は自前でキーを読むので影響しません。

- **Studio and VR are untested.** The plugin also loads in `StudioNEOV2` and `HoneySelect2VR`
  and uses the same method there, but only the main game has been tested.
  **スタジオと VR は未検証です。** `StudioNEOV2` と `HoneySelect2VR` でも読み込まれ、同じ方式で動きますが、
  動作を確認したのは本編だけです。

---

## For developers / 開発者向け仕様解説

This section is for people (and AI tools) reading the source. It describes the current design
and the reasons for it. History is in [CHANGELOG.md](CHANGELOG.md).

ソースを読む人（と AI ツール）向けの章です。現在の設計とその理由を書きます。
経緯は [CHANGELOG.md](CHANGELOG.md) にあります。

### Architecture / 構成

1. **Startup scan.** `PatchVanillaKeyReads()` loads `Assembly-CSharp`, `Assembly-CSharp-firstpass`
   and `IL`, and walks the IL of every method. `CallsKeyRead()` looks for `call` instructions
   whose token resolves to `Input.GetKey` / `GetKeyDown` / `GetKeyUp` (both the `KeyCode` and
   `string` overloads). On HS2DX this finds 92 methods.
   **起動時の走査。** `PatchVanillaKeyReads()` が上記3アセンブリを読み込み、全メソッドの IL を
   走査します。`CallsKeyRead()` は、トークンが `Input.GetKey` / `GetKeyDown` / `GetKeyUp`
   （`KeyCode` 版と `string` 版）を指す `call` 命令を探します。HS2DX では 92 メソッドが見つかります。
2. **Transpile.** Each found method gets a Harmony transpiler that swaps those calls for
   `FilteredGetKey*`.
   **差し替え。** 見つかったメソッドに Harmony の Transpiler を当て、その呼び出しを `FilteredGetKey*` に置き換えます。
3. **Filter at runtime.** `FilteredGetKey*` returns `false` when `IsBlocked()` says so, and
   otherwise calls the real `Input` method.
   **実行時の判定。** `FilteredGetKey*` は `IsBlocked()` が真なら `false` を返し、それ以外は本物の `Input` を呼びます。
4. **Rules.** `RebuildRules()` parses the config into `KeyRule` lists and copies `Enable Plugin`.
   It runs at startup and on every `Config.SettingChanged`, which is why changes apply live.
   **ルール。** `RebuildRules()` が設定を `KeyRule` の一覧に変換し、`Enable Plugin` を写します。起動時と
   `Config.SettingChanged` のたびに走るので、変更が即時に反映されます。
5. **Settings folder.** Before any `Config.Bind`, `UseSettingFolderConfig()` points the plugin's
   `Config` at `UserData\setting_VanillaKeyBlocker\<GUID>.cfg`, moving the old file from
   `BepInEx\config` if needed. If that fails, it stays on `BepInEx\config`.
   **設定フォルダ。** `Config.Bind` より前に、`UseSettingFolderConfig()` がプラグインの `Config` を
   `UserData\setting_VanillaKeyBlocker\<GUID>.cfg` に向け直します。必要なら旧ファイルを `BepInEx\config` から移します。
   失敗したときは `BepInEx\config` のまま動きます。

### Source map / ソースの地図

| File | Role / 役割 |
|---|---|
| `VanillaKeyBlocker/VanillaKeyBlocker.cs` | The whole plugin: config, rule parsing, filters, scan and patching / 本体のすべて（設定・ルールの解析・判定・走査・パッチ） |
| `VanillaKeyBlocker/ConfigurationManagerAttributes.cs` | Tells ConfigurationManager to use the custom `Keys` editor (`DrawKeysSetting`) / ConfigurationManager に `Keys` 欄の自作の描画（`DrawKeysSetting`）を使わせる |
| `VanillaKeyBlocker/Properties/AssemblyInfo.cs` | DLL metadata. Keep the version in sync with `PLUGIN_VERSION` / DLL のメタデータ。版数は `PLUGIN_VERSION` と揃える |
| `VanillaKeyBlocker/lib/` | Reference DLLs you supply (see `lib/README.md`) / 各自が用意する参照 DLL |
| `tools/make_release.py` | Builds the distribution zip into `release/` / 配布 zip を `release/` に作る |

Source files are UTF-8 without BOM, LF line endings. `.gitattributes` disables line-ending
conversion so the published files stay byte-identical.

ソースは UTF-8（BOM なし）・LF。`.gitattributes` で改行の自動変換を無効にし、公開したファイルを
バイト単位でそのまま保ちます。

### Data formats / 保存形式

The only stored data is the BepInEx-format config file
`<GameRoot>\UserData\setting_VanillaKeyBlocker\com.isimodaman.hs2.vanillakeyblocker.cfg`
(see [Configuration](#configuration--設定項目)). Key lists are plain comma-separated strings.
Up to v0.2.0.0 the file was `BepInEx\config\com.isimodaman.hs2.vanillakeyblocker.cfg`; it is moved
on the first launch only when the new file does not exist yet.

保存するのは BepInEx 形式の設定ファイル
`<GameRoot>\UserData\setting_VanillaKeyBlocker\com.isimodaman.hs2.vanillakeyblocker.cfg` だけです
（[設定項目](#configuration--設定項目) を参照）。キーの一覧はカンマ区切りの文字列です。
v0.2.0.0 までは `BepInEx\config\com.isimodaman.hs2.vanillakeyblocker.cfg` でした。新しい側にまだファイルが無いときだけ、初回起動時に移します。

### Interfaces / 外部との接点

| Item | Value | Note / 備考 |
|---|---|---|
| Plugin GUID | `com.isimodaman.hs2.vanillakeyblocker` | **Do not change** — it names the config file / **変更禁止**。設定ファイル名になる |
| Settings folder | `UserData\setting_VanillaKeyBlocker` | **Do not rename** — users' settings would be lost / **改名禁止**。ユーザーの設定が読まれなくなる |
| Config sections / keys | `General` > `Enable Plugin`, `Block Keys` > `Keys` | **Do not rename** — users' settings would be lost / **改名禁止**。ユーザーの設定が読まれなくなる |
| DLL name | `HS2_VanillaKeyBlocker.dll` | |

There is no public API. `FilteredGetKey*` are `public` only because patched game code has to
call them.

公開 API はありません。`FilteredGetKey*` が `public` なのは、差し替えたゲーム側のコードから呼ぶためだけです。

### Design decisions / 設計上の判断

- **Redirect the call sites, not `Input` itself.** Patching `Input.GetKey*` globally would block
  plugins too. Telling callers apart at runtime (walking the stack) would be far too slow:
  the game calls these hundreds of times per frame. Rewriting the vanilla call sites once at
  startup costs nothing per frame.
  **`Input` 自体ではなく、呼び出し元を差し替える。** `Input.GetKey*` を丸ごとパッチするとプラグインまで止まります。
  呼び出し元を実行時に見分ける（スタックを辿る）方式は、ゲームが毎フレーム数百回呼ぶため重すぎます。
  起動時に一度だけバニラ側の呼び出しを書き換えれば、実行時の負担はほぼありません。
- **Find call sites by scanning IL bytes.** Reading every method through Harmony would be slow.
  Checking only the token after each `call` opcode (`0x28`) is fast. A false match is harmless:
  the transpiler simply finds nothing to replace.
  **IL のバイト列を走査して呼び出し元を探す。** 全メソッドを Harmony で読むと遅いので、`call`（`0x28`）
  直後のトークンだけを見ます。誤検出しても、Transpiler が何も置き換えないだけで害はありません。
- **Modifiers are read from the real `Input`.** `KeyRule.Matches()` calls `Input.GetKey` directly
  for Ctrl/Shift/Alt, so blocking a modifier key never breaks modifier-aware entries.
  **修飾キーは本物の `Input` から読む。** `KeyRule.Matches()` は Ctrl/Shift/Alt を `Input.GetKey` で直接読むので、
  修飾キー自体を無効化しても修飾キー付きの指定は壊れません。
- **Key capture reads IMGUI events, not `Input`.** The `Keys` editor picks up the next
  `KeyDown` event (and mouse buttons 4+ via `MouseDown`) while drawing. While waiting, and until
  every key is released, `IsBlocked()` returns `true` for all keys except the left / right /
  middle mouse buttons, so the key press never reaches the game. Left / right / middle clicks
  cannot be captured: they are needed to operate the settings window.
  **キーの待ち受けは `Input` ではなく IMGUI のイベントで拾う。** `Keys` 欄の描画中に、次の `KeyDown`
  （マウスの4番目以降のボタンは `MouseDown`）を拾います。待ち受け中と、押したキーを全部離すまでは、
  `IsBlocked()` がマウスの左右中ボタン以外のすべてのキーで `true` を返し、押したキーがゲームに届かないようにします。
  左右中クリックは設定画面の操作に要るので登録できません。
- **Unknown names are logged only at startup.** `Keys` changes on every keystroke while typing,
  so the warning is shown in red under the field instead.
  **読めない名前のログは起動時だけ。** 入力中は1文字ごとに `Keys` が変わるので、警告は入力欄の下に赤字で出します。
- **The settings file is redirected by replacing `Config` itself.** `BaseUnityPlugin.Config` is a
  getter-only property fixed to `BepInEx\config\<GUID>.cfg` in the constructor, and
  ConfigurationManager builds its window from that property. A separate `ConfigFile` would not show
  up there, so `UseSettingFolderConfig()` writes the new `ConfigFile` into the backing field
  `<Config>k__BackingField`. The original one was created with `saveOnInit: false`, so nothing is
  written to the old path afterwards.
  **設定ファイルの差し替えは `Config` そのものを入れ替える。** `BaseUnityPlugin.Config` は getter だけの
  プロパティで、コンストラクタで `BepInEx\config\<GUID>.cfg` に固定されます。ConfigurationManager は
  このプロパティから設定画面を作るので、別の `ConfigFile` を持つだけでは画面に出ません。そこで
  `UseSettingFolderConfig()` がバッキングフィールド `<Config>k__BackingField` に新しい `ConfigFile` を入れます。
  元のものは `saveOnInit: false` で作られているので、その後に旧パスへ書き出されることはありません。
- **`Enable Plugin` does not affect key capture.** Even when the plugin is off, "Add by pressing a
  key" still keeps the pressed key from reaching the game, so registering a key never fires a
  vanilla shortcut.
  **`Enable Plugin` はキー登録の待ち受けには効かない。** オフのときでも「Add by pressing a key」の
  待ち受け中は押したキーをゲームに渡さないので、登録の操作でバニラのショートカットが動くことはありません。

### Pitfalls / 落とし穴

- **ConfigurationManager resets `Input` every frame.** While the mouse is over its window, it
  calls `Input.ResetInputAxes()` each frame (except while capturing its own hotkey), so
  `Input.GetKeyDown` in `Update()` never sees a key. Capture keys from IMGUI events instead.
  **ConfigurationManager は毎フレーム `Input` を消す。** 設定ウィンドウの上にマウスがある間、自前のホットキー登録中を除いて
  毎フレーム `Input.ResetInputAxes()` を呼ぶため、`Update()` の `Input.GetKeyDown` ではキーを拾えません。
  キーは IMGUI のイベントから拾います。
- **IMGUI layout must not change between events.** The editor decides how many buttons to draw
  during `EventType.Layout` only. A key captured during `KeyDown` changes the state, and drawing a
  different number of controls in that same pass would make IMGUI throw.
  **IMGUI の部品の数はイベント間で変えない。** ボタンをいくつ描くかは `EventType.Layout` の時点だけで決めます。
  `KeyDown` の処理中にキーを拾うと状態が変わるため、同じ回で部品の数を変えると IMGUI がエラーを出します。

- **`Enum.Parse` accepts numbers.** `"48"` would parse as a `KeyCode` value. `TryParseKey()`
  rejects names that start with a digit, and maps single digits to `Alpha0`–`Alpha9` itself.
  **`Enum.Parse` は数値も受け付ける。** `"48"` が `KeyCode` の値として通ってしまうため、`TryParseKey()` は
  数字で始まる名前を弾き、1文字の数字は自前で `Alpha0`〜`Alpha9` に変換します。
- **The game also uses `Input.GetKey(string)`.** A few vanilla calls pass names such as `"up"` or
  `"pause"`. `TryParseUnityKeyName()` maps Unity's input names to `KeyCode`; unknown names pass through.
  **ゲームは `Input.GetKey(string)` も使う。** バニラには `"up"` や `"pause"` を渡す呼び出しがあります。
  `TryParseUnityKeyName()` が Unity の入力名を `KeyCode` に変換し、分からない名前は素通しにします。
- **Studio ships a different `Assembly-CSharp.dll`.** The file is not identical to the main game's.
  The scan runs on whatever is loaded, so nothing is hard-coded per executable.
  **スタジオの `Assembly-CSharp.dll` は本編と別ファイル。** 中身が本編と同一ではありません。
  走査は読み込まれたものに対して行うので、実行ファイルごとの決め打ちはしていません。

---

## Building from source / ソースからのビルド

Game and BepInEx assemblies are **not redistributed** in this repository. Copy the five
required DLLs into `VanillaKeyBlocker\lib\` first — see
[`lib/README.md`](VanillaKeyBlocker/lib/README.md).

ゲーム本体および BepInEx のアセンブリは**同梱していません**。
必要な5つの DLL を `VanillaKeyBlocker\lib\` へコピーしてください。詳細は
[`lib/README.md`](VanillaKeyBlocker/lib/README.md) にあります。

```bash
dotnet build VanillaKeyBlocker.sln -c Release
```

Optionally deploy straight into your game folder:
ゲームフォルダへ直接配置する場合:

```bash
dotnet build VanillaKeyBlocker.sln -c Release -p:HS2GameDir="D:\Games\HoneySelect2"
```

To build the distribution zip (output: `release/`):
配布 zip を作る場合（出力先: `release/`）:

```bash
python tools/make_release.py
```

Target framework is .NET Framework 4.6, C# 7.3. The plugin is a single source file.

ターゲットは .NET Framework 4.6 / C# 7.3。実装は単一ソースファイルです。

---

## Credits / クレジット

- Design, specification — **isimodaman**
  企画・仕様策定 — **いしもだマン**
- Implementation — **Claude (Anthropic)**
  コーディング・実装 — **Claude (Anthropic)**
- Testing — **isimodaman**
  動作確認・テスト — **いしもだマン**

---

## License / ライセンス

MIT License — see [LICENSE](LICENSE).

Note that this licence covers **this plugin's source code only**. Game and BepInEx assemblies
referenced at build time remain the property of their respective owners and are not covered.

このライセンスが及ぶのは**本プラグインのソースコードのみ**です。
ビルド時に参照するゲーム側・BepInEx のアセンブリは各権利者に帰属し、対象外です。
