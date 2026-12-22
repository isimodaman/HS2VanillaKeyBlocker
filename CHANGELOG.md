# Changelog / 変更履歴

## v0.3.0.0 — 2026-12-22

### Added / 追加

- `General` > `Enable Plugin` turns the plugin on or off. Off = every key reaches the vanilla game again; the `Keys` list is kept.
  `General` > `Enable Plugin` でプラグインのオンオフを切り替える。オフにするとすべてのキーがバニラに届く。`Keys` の一覧は残る。

### Changed / 変更

- The settings file moved to `<GameRoot>\UserData\setting_VanillaKeyBlocker\com.isimodaman.hs2.vanillakeyblocker.cfg`. An existing `BepInEx\config\com.isimodaman.hs2.vanillakeyblocker.cfg` is moved there on the first launch, so settings are kept.
  設定ファイルを `<GameRoot>\UserData\setting_VanillaKeyBlocker\com.isimodaman.hs2.vanillakeyblocker.cfg` に移した。既存の `BepInEx\config\com.isimodaman.hs2.vanillakeyblocker.cfg` は初回起動時にそちらへ移すので、設定は引き継がれる。

## v0.2.0.0 — 2026-12-13

### Added / 追加

- Block any key for the vanilla game: `Block Keys` > `Keys` is a list you add keys to (comma-separated, `Ctrl+` / `Shift+` / `Alt+` supported). `9` and `-` are registered by default.
  任意のキーをバニラに対して無効化する。`Block Keys` > `Keys` に追加していく登録式（カンマ区切り、`Ctrl+` / `Shift+` / `Alt+` 付きも可）。既定で `9` と `-` が登録済み。
- ConfigurationManager: **Add by pressing a key** registers the next key you press (with Ctrl / Shift / Alt if held), **Remove last** removes the last entry, and a **Blocking** line shows what is blocked, with unknown names in red. While waiting for a key, no key reaches the vanilla game.
  ConfigurationManager に **Add by pressing a key**（次に押したキーを登録。Ctrl / Shift / Alt を押していれば組み合わせで）、**Remove last**（最後の1つを消す）、**Blocking** 行（無効化中のキーを表示し、読めない名前は赤字）を追加。待ち受け中はバニラにどのキーも渡さない。
- Common short names are accepted in `Keys`: `Numpad0`–`Numpad9` / `Num0`, `NumpadPlus`, `Esc`, `Del`, `Ins`, `PgUp`, `PgDn`, `Enter`, `Ctrl`, `Shift`, `Alt` and so on.
  `Keys` でよく使う略称も通る：`Numpad0`〜`Numpad9` / `Num0`、`NumpadPlus`、`Esc`、`Del`、`Ins`、`PgUp`、`PgDn`、`Enter`、`Ctrl`、`Shift`、`Alt` など。
- Also loads in Studio (`StudioNEOV2`) and VR (`HoneySelect2VR`).
  スタジオ（`StudioNEOV2`）と VR（`HoneySelect2VR`）でも読み込む。

### Changed / 変更

- Blocking now applies to every place the vanilla game reads keys (Assembly-CSharp / Assembly-CSharp-firstpass / IL, 92 methods), not only the H scene shortcuts. A blocked `9` therefore also stops the vanilla background-image switch (`ChangeScreenTexture`, keys 8/9).
  無効化の範囲を H シーンのショートカットから、バニラがキーを読むすべての場所（Assembly-CSharp / Assembly-CSharp-firstpass / IL の 92 メソッド）へ広げた。このため `9` を塞ぐと背景画像の切り替え（`ChangeScreenTexture`、8/9 キー）も止める。
- The `Block 9` / `Block -` switches are replaced by the `Keys` list. Blocking is now on by default for `9` and `-`; remove them from the list (or empty it) to stop blocking.
  `Block 9` / `Block -` のオンオフは `Keys` の一覧に統合した。既定で `9` と `-` が無効化される。止めたいときは一覧から消す（空にすれば何も塞がない）。

## v0.1.1.0 — 2026-10-29

### Changed / 変更

- The blocked key is now `9` (fluid effect) instead of `0` (fluids on/off).
  無効化の対象を `0`（汁の表示/非表示）から `9`（汁表現の切り替え）に変更。

## v0.1.0.0 — 2026-10-20

### Added / 追加

- First version: block the vanilla H scene shortcuts `0` and `-` individually from ConfigurationManager.
  初版。H シーンのバニラショートカット `0` と `-` を ConfigurationManager で個別に無効化。
