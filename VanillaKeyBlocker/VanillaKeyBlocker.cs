using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace HS2_VanillaKeyBlocker
{
    /// <summary>
    /// ゲーム本体（バニラ）に対してだけ、指定したキーの入力を無かったことにする。
    /// プラグインのホットキーには影響しないので、塞いだキーを別の用途に割り当て直せる。
    ///
    /// 仕組み:
    ///   起動時にゲーム本体の DLL（Assembly-CSharp / Assembly-CSharp-firstpass / IL）の全メソッドの
    ///   IL を走査し、Input.GetKey / GetKeyDown / GetKeyUp を呼んでいるメソッドを探す
    ///   （2026-12-10 の実測で 92 メソッド・323 か所。ジェネリックは無し）。
    ///   見つけたメソッドだけに Transpiler を当て、その呼び出しを Filtered* に差し替える。
    ///   Filtered* は塞いだキーなら false を返し、それ以外は元の Input をそのまま呼ぶ。
    ///   Input 自体には触れないので、プラグインが同じキーを読む分には素通しになる。
    ///
    ///   呼び出し元を実行時に調べる方式（スタックを辿る）は、キー判定が毎フレーム数百回
    ///   呼ばれるため重すぎるので採らない。差し替えは起動時の1回だけで、実行時の負担はほぼ無い。
    ///
    /// 塞げないもの:
    ///   Input.anyKey / anyKeyDown（「何かキーで閉じる」系）、Input.GetAxis / GetButton
    ///   （InputManager の仮想軸）、uGUI の InputField への文字入力。これらはキーを区別しない
    ///   か、Input.GetKey を経由しないため対象外。
    /// </summary>
    [BepInPlugin(PLUGIN_GUID, PLUGIN_NAME, PLUGIN_VERSION)]
    [BepInProcess("HoneySelect2"), BepInProcess("HoneySelect2VR"), BepInProcess("StudioNEOV2")]
    public class VanillaKeyBlockerPlugin : BaseUnityPlugin
    {
        // === VERSION / GUID DEFINITION ===
        // ここ1箇所のみ。ログ文字列等にハードコードしないこと。
        // Properties/AssemblyInfo.cs の AssemblyVersion / AssemblyFileVersion とは
        // 手動で同期させる必要がある。
        // 注意: 設定ファイルは <GameRoot>\UserData\setting_VanillaKeyBlocker\<GUID>.cfg（v0.3.0.0〜）。
        public const string PLUGIN_GUID    = "com.isimodaman.hs2.vanillakeyblocker";
        public const string PLUGIN_NAME    = "HS2-Vanilla Key Blocker";
        public const string PLUGIN_VERSION = "0.3.0.0";

        // 差し替え対象とするゲーム本体のアセンブリ
        private static readonly string[] TargetAssemblies = { "Assembly-CSharp", "Assembly-CSharp-firstpass", "IL" };

        /// <summary>
        /// 設定フォルダ。&lt;GameRoot&gt;\UserData\ の下に置く（HS2ツール開発規則 §7、名前は 2026-12-14 作者指定）。
        /// 配布後は変えない（変えると利用者の設定が読まれなくなる）。
        /// </summary>
        internal const string SettingFolderName = "setting_VanillaKeyBlocker";

        // === Config項目 ===
        // 注意: セクション名・項目名は配布後に変えないこと（cfg が読まれなくなる）。
        // v0.1 の "Block 9" / "Block -"（bool）は未配布のうちに Keys へ統合した。
        // 既定値に 9 と - を入れてあるので、v0.1 で両方オンにしていた環境は挙動が変わらない。
        // 全キーを塞ぐ Strict Mode（Block All Keys / Keep Keys）も試作したが、ConfigurationManager で
        // プラグイン自体のオンオフと見誤って全ショートカットが死ぬ事故が起きたので、配布前に外した（2026-12-11）。
        internal static ConfigEntry<bool> EnablePlugin;
        internal static ConfigEntry<string> BlockKeys;

        // EnablePlugin.Value の写し。判定は毎フレーム数百回呼ばれるので ConfigEntry を毎回引かない
        private static bool pluginEnabled = true;

        internal static ManualLogSource Log;

        // Config から組み立てた判定用のルール。SettingChanged で作り直す。
        private static List<KeyRule> blockRules = new List<KeyRule>();

        // 元の Input メソッド → 差し替え先
        private static readonly Dictionary<MethodInfo, MethodInfo> Replacements = new Dictionary<MethodInfo, MethodInfo>();

        private void Awake()
        {
            Log = Logger;

            // Bind より前に設定ファイルを UserData\setting_VanillaKeyBlocker\ へ差し替える
            UseSettingFolderConfig();

            EnablePlugin = Config.Bind("General", "Enable Plugin", true,
                "Turn the plugin on or off. Off = every key reaches the vanilla game again (the Keys list is kept).");

            BlockKeys = Config.Bind("Block Keys", "Keys", "9, -", new ConfigDescription(
                "Keys to ignore in the vanilla game. Plugins can still use them. Add or remove keys freely; empty = block nothing." +
                " Default: 9 (H scene: fluid effect none / detailed / simple) and - (H scene: urine effect none / detailed / simple)." +
                " Easiest: press 'Add by pressing a key' and then the key you want to block." +
                " To type by hand, separate keys with commas and use Unity KeyCode names (e.g. M, F, Alpha0, Keypad5, UpArrow, Mouse3)." +
                " Digits 0-9 and '-' may be written as they are, and common names such as Numpad0, Esc or Del are accepted too." +
                " Add Ctrl+ / Shift+ / Alt+ to match only while that modifier is held (e.g. Ctrl+0).",
                null, new ConfigurationManagerAttributes { CustomDrawer = DrawKeysSetting }));

            RebuildRules();
            // 読めない名前の警告は起動時だけ出す（設定画面で1文字打つたびに出さないため。画面には赤字で出る）
            foreach (string bad in ParseRules(BlockKeys.Value).Unknown)
                Log.LogWarning("[VanillaKeyBlocker] Keys: unknown key '" + bad + "' (ignored)");
            Config.SettingChanged += (sender, e) => RebuildRules();

            PatchVanillaKeyReads();
            Log.LogInfo("=== " + PLUGIN_NAME + " v" + PLUGIN_VERSION + " loaded ===");
        }

        // ------------------------------------------------------------------
        // 判定
        // ------------------------------------------------------------------

        private struct KeyRule
        {
            public KeyCode Key;
            public bool Ctrl;
            public bool Shift;
            public bool Alt;

            public bool Matches(KeyCode key)
            {
                // 修飾キーの判定は元の Input を直接呼ぶ（差し替え先を経由しない）
                return Key == key
                    && (!Ctrl || Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                    && (!Shift || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
                    && (!Alt || Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt));
            }
        }

        private static void RebuildRules()
        {
            pluginEnabled = EnablePlugin.Value;
            blockRules = ParseRules(BlockKeys.Value).Rules;
        }

        // ------------------------------------------------------------------
        // 設定ファイルの置き場所
        // ------------------------------------------------------------------

        /// <summary>
        /// プラグインの Config を &lt;GameRoot&gt;\UserData\setting_VanillaKeyBlocker\&lt;GUID&gt;.cfg に差し替える。
        ///
        /// BaseUnityPlugin.Config は getter だけの自動プロパティで、コンストラクタで
        /// BepInEx\config\&lt;GUID&gt;.cfg に固定される（BepInEx 5.4.23 を逆コンパイルして確認、2026-12-14）。
        /// ConfigurationManager はこのプロパティを読んで設定画面を作るので、別の ConfigFile を
        /// 自前で持つだけでは画面に出ない。そこでバッキングフィールドを書き換える。
        /// 元の ConfigFile は saveOnInit: false なので、差し替え後に旧パスへ書き出されることはない。
        ///
        /// 旧パス（v0.2.0.0 まで）に cfg があり新パスに無ければ、移して値を引き継ぐ。
        /// どこかで失敗したら差し替えず、従来の BepInEx\config のまま動く。
        /// </summary>
        private void UseSettingFolderConfig()
        {
            try
            {
                string folder = Path.Combine(Path.Combine(Paths.GameRootPath, "UserData"), SettingFolderName);
                string newPath = Path.Combine(folder, PLUGIN_GUID + ".cfg");
                string oldPath = Path.Combine(Paths.ConfigPath, PLUGIN_GUID + ".cfg");

                Directory.CreateDirectory(folder);
                if (!File.Exists(newPath) && File.Exists(oldPath))
                {
                    File.Move(oldPath, newPath);
                    Log.LogInfo("[VanillaKeyBlocker] Moved settings from BepInEx\\config to UserData\\" + SettingFolderName);
                }
                else if (File.Exists(oldPath))
                {
                    Log.LogWarning("[VanillaKeyBlocker] Old settings file " + oldPath + " is no longer used (settings are in UserData\\" + SettingFolderName + ")");
                }

                FieldInfo field = AccessTools.Field(typeof(BaseUnityPlugin), "<Config>k__BackingField");
                if (field == null)
                {
                    foreach (FieldInfo f in typeof(BaseUnityPlugin).GetFields(BindingFlags.Instance | BindingFlags.NonPublic))
                    {
                        if (f.FieldType == typeof(ConfigFile)) { field = f; break; }
                    }
                }
                if (field == null)
                {
                    Log.LogWarning("[VanillaKeyBlocker] Could not redirect settings; using BepInEx\\config");
                    return;
                }
                field.SetValue(this, new ConfigFile(newPath, true, MetadataHelper.GetMetadata(this)));
            }
            catch (Exception ex)
            {
                Log.LogWarning("[VanillaKeyBlocker] Could not use UserData\\" + SettingFolderName + " for settings (" + ex.Message + "); using BepInEx\\config");
            }
        }

        private sealed class ParseResult
        {
            public readonly List<KeyRule> Rules = new List<KeyRule>();
            public readonly List<string> Unknown = new List<string>();
        }

        private static ParseResult ParseRules(string text)
        {
            var result = new ParseResult();
            if (string.IsNullOrEmpty(text)) return result;

            foreach (string raw in text.Split(','))
            {
                string entry = raw.Trim();
                if (entry.Length == 0) continue;

                KeyRule rule;
                if (TryParseEntry(entry, out rule)) result.Rules.Add(rule);
                else result.Unknown.Add(entry);
            }
            return result;
        }

        /// <summary>"Ctrl+0" のような1項目を読む。</summary>
        private static bool TryParseEntry(string entry, out KeyRule rule)
        {
            rule = new KeyRule();
            string[] parts = entry.Split('+');
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i].Trim();
                bool isLast = i == parts.Length - 1;
                string lower = part.ToLowerInvariant();

                if (isLast) return TryParseKey(part, out rule.Key);
                if (lower == "ctrl" || lower == "control") rule.Ctrl = true;
                else if (lower == "shift") rule.Shift = true;
                else if (lower == "alt") rule.Alt = true;
                else return false;
            }
            return false;
        }

        /// <summary>
        /// KeyCode の正式名を知らなくても書けるようにする別名。キーは小文字・空白なしで引く。
        /// '+' と ',' は区切り文字なので、テンキーの + 等は名前（NumpadPlus 等）でしか書けない。
        /// </summary>
        private static readonly Dictionary<string, KeyCode> Aliases = BuildAliases();

        private static Dictionary<string, KeyCode> BuildAliases()
        {
            var a = new Dictionary<string, KeyCode>();
            for (int i = 0; i <= 9; i++)
            {
                a["numpad" + i] = KeyCode.Keypad0 + i;
                a["num" + i] = KeyCode.Keypad0 + i;
                a["kp" + i] = KeyCode.Keypad0 + i;
            }
            foreach (string p in new[] { "numpad", "num", "kp" })
            {
                a[p + "plus"] = KeyCode.KeypadPlus;
                a[p + "add"] = KeyCode.KeypadPlus;
                a[p + "minus"] = KeyCode.KeypadMinus;
                a[p + "subtract"] = KeyCode.KeypadMinus;
                a[p + "multiply"] = KeyCode.KeypadMultiply;
                a[p + "*"] = KeyCode.KeypadMultiply;
                a[p + "divide"] = KeyCode.KeypadDivide;
                a[p + "/"] = KeyCode.KeypadDivide;
                a[p + "period"] = KeyCode.KeypadPeriod;
                a[p + "decimal"] = KeyCode.KeypadPeriod;
                a[p + "."] = KeyCode.KeypadPeriod;
                a[p + "enter"] = KeyCode.KeypadEnter;
            }
            a["esc"] = KeyCode.Escape;
            a["enter"] = KeyCode.Return;
            a["del"] = KeyCode.Delete;
            a["ins"] = KeyCode.Insert;
            a["bs"] = KeyCode.Backspace;
            a["pgup"] = KeyCode.PageUp;
            a["pgdn"] = KeyCode.PageDown;
            a["pagedn"] = KeyCode.PageDown;
            a["up"] = KeyCode.UpArrow;
            a["down"] = KeyCode.DownArrow;
            a["left"] = KeyCode.LeftArrow;
            a["right"] = KeyCode.RightArrow;
            a["ctrl"] = KeyCode.LeftControl;
            a["lctrl"] = KeyCode.LeftControl;
            a["leftctrl"] = KeyCode.LeftControl;
            a["rctrl"] = KeyCode.RightControl;
            a["rightctrl"] = KeyCode.RightControl;
            a["shift"] = KeyCode.LeftShift;
            a["lshift"] = KeyCode.LeftShift;
            a["rshift"] = KeyCode.RightShift;
            a["alt"] = KeyCode.LeftAlt;
            a["lalt"] = KeyCode.LeftAlt;
            a["ralt"] = KeyCode.RightAlt;
            a["="] = KeyCode.Equals;
            a["["] = KeyCode.LeftBracket;
            a["]"] = KeyCode.RightBracket;
            a[";"] = KeyCode.Semicolon;
            a[":"] = KeyCode.Colon;
            a["'"] = KeyCode.Quote;
            a["."] = KeyCode.Period;
            a["/"] = KeyCode.Slash;
            a["\\"] = KeyCode.Backslash;
            a["`"] = KeyCode.BackQuote;
            a["@"] = KeyCode.At;
            a["^"] = KeyCode.Caret;
            return a;
        }

        /// <summary>設定欄に書かれたキー名を KeyCode にする。</summary>
        private static bool TryParseKey(string name, out KeyCode key)
        {
            key = KeyCode.None;
            if (name.Length == 1)
            {
                char c = name[0];
                if (c >= '0' && c <= '9') { key = KeyCode.Alpha0 + (c - '0'); return true; }
                if (c == '-') { key = KeyCode.Minus; return true; }
            }
            // Enum.Parse は "48" のような数値も受け付けてしまうので弾く
            if (name.Length == 0) return false;
            KeyCode alias;
            if (Aliases.TryGetValue(name.Replace(" ", "").ToLowerInvariant(), out alias)) { key = alias; return true; }
            if (char.IsDigit(name[0])) return false;
            try
            {
                key = (KeyCode)Enum.Parse(typeof(KeyCode), name, true);
                return key != KeyCode.None;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        /// <summary>
        /// Input.GetKey(string) 系の名前（Unity の入力名）を KeyCode にする。
        /// バニラが使っているのは "up" "down" "left" "right" "pause" だけ（2026-12-10 dnSpy で確認）だが、
        /// よく使われる名前は一通り受ける。分からない名前は塞がずに素通しする。
        /// </summary>
        private static bool TryParseUnityKeyName(string name, out KeyCode key)
        {
            key = KeyCode.None;
            if (string.IsNullOrEmpty(name)) return false;
            string n = name.Trim().ToLowerInvariant();

            switch (n)
            {
                case "up": key = KeyCode.UpArrow; return true;
                case "down": key = KeyCode.DownArrow; return true;
                case "left": key = KeyCode.LeftArrow; return true;
                case "right": key = KeyCode.RightArrow; return true;
                case "enter": key = KeyCode.KeypadEnter; return true;
                case "page up": key = KeyCode.PageUp; return true;
                case "page down": key = KeyCode.PageDown; return true;
                case "left shift": key = KeyCode.LeftShift; return true;
                case "right shift": key = KeyCode.RightShift; return true;
                case "left ctrl": key = KeyCode.LeftControl; return true;
                case "right ctrl": key = KeyCode.RightControl; return true;
                case "left alt": key = KeyCode.LeftAlt; return true;
                case "right alt": key = KeyCode.RightAlt; return true;
                case "-": key = KeyCode.Minus; return true;
                case "=": key = KeyCode.Equals; return true;
                case "[": key = KeyCode.LeftBracket; return true;
                case "]": key = KeyCode.RightBracket; return true;
                case ";": key = KeyCode.Semicolon; return true;
                case "'": key = KeyCode.Quote; return true;
                case ",": key = KeyCode.Comma; return true;
                case ".": key = KeyCode.Period; return true;
                case "/": key = KeyCode.Slash; return true;
                case "\\": key = KeyCode.Backslash; return true;
                case "`": key = KeyCode.BackQuote; return true;
            }
            // テンキー: "[0"〜"[9]"
            if (n.Length == 3 && n[0] == '[' && n[2] == ']' && n[1] >= '0' && n[1] <= '9')
            {
                key = KeyCode.Keypad0 + (n[1] - '0');
                return true;
            }
            return TryParseKey(n.Replace(" ", ""), out key);
        }

        internal static bool IsBlocked(KeyCode key)
        {
            // キー登録の待ち受け中は、押したキーがバニラに届かないようにする（F1 でオプションが開く等を防ぐ）。
            // マウスの左右中ボタンは設定画面の操作に使うので通す。
            if (captureState != CaptureState.Idle && (key < KeyCode.Mouse0 || key > KeyCode.Mouse2)) return true;
            if (!pluginEnabled) return false;
            for (int i = 0; i < blockRules.Count; i++)
            {
                if (blockRules[i].Matches(key)) return true;
            }
            return false;
        }

        private static bool IsBlocked(string name)
        {
            KeyCode key;
            return ((pluginEnabled && blockRules.Count > 0) || captureState != CaptureState.Idle) && TryParseUnityKeyName(name, out key) && IsBlocked(key);
        }

        // ------------------------------------------------------------------
        // 差し替え先。バニラの Input.GetKey* 呼び出しはすべてここへ来る。
        // ------------------------------------------------------------------

        public static bool FilteredGetKey(KeyCode key) { return !IsBlocked(key) && Input.GetKey(key); }
        public static bool FilteredGetKeyDown(KeyCode key) { return !IsBlocked(key) && Input.GetKeyDown(key); }
        public static bool FilteredGetKeyUp(KeyCode key) { return !IsBlocked(key) && Input.GetKeyUp(key); }
        public static bool FilteredGetKey(string name) { return !IsBlocked(name) && Input.GetKey(name); }
        public static bool FilteredGetKeyDown(string name) { return !IsBlocked(name) && Input.GetKeyDown(name); }
        public static bool FilteredGetKeyUp(string name) { return !IsBlocked(name) && Input.GetKeyUp(name); }

        // ------------------------------------------------------------------
        // ConfigurationManager の Keys 欄。「キーを押して追加」ボタンと、認識結果の表示。
        // ------------------------------------------------------------------

        private enum CaptureState { Idle, Waiting, WaitRelease }

        private static CaptureState captureState = CaptureState.Idle;
        private static KeyCode pendingModifier = KeyCode.None;
        private static float captureStartedAt;
        private const float CaptureTimeout = 10f;

        // 待ち受けで拾うキー。マウスの左右中ボタンは設定画面の操作と区別できないので外す
        private static readonly KeyCode[] CaptureKeys = BuildCaptureKeys();

        private static KeyCode[] BuildCaptureKeys()
        {
            var list = new List<KeyCode>();
            foreach (KeyCode k in Enum.GetValues(typeof(KeyCode)))
            {
                if (k == KeyCode.None) continue;
                if (k >= KeyCode.Mouse0 && k <= KeyCode.Mouse2) continue;
                if (k >= KeyCode.JoystickButton0) continue;
                if (!list.Contains(k)) list.Add(k);
            }
            return list.ToArray();
        }

        private static bool IsModifier(KeyCode k)
        {
            return k == KeyCode.LeftControl || k == KeyCode.RightControl
                || k == KeyCode.LeftShift || k == KeyCode.RightShift
                || k == KeyCode.LeftAlt || k == KeyCode.RightAlt;
        }

        private void Update()
        {
            if (captureState == CaptureState.Idle) return;

            if (captureState == CaptureState.WaitRelease)
            {
                // 押したキーを離すまではバニラに渡さない（離した瞬間の GetKeyUp も含めて止める）
                for (int i = 0; i < CaptureKeys.Length; i++)
                {
                    if (Input.GetKey(CaptureKeys[i])) return;
                }
                captureState = CaptureState.Idle;
                return;
            }

            // Waiting。キーそのものは DrawKeysSetting で IMGUI のイベントから拾う。
            // ConfigurationManager は設定ウィンドウの上にマウスがある間、毎フレーム Input.ResetInputAxes() を呼ぶ
            // （自前のホットキー登録中だけは止める。CM v19 を逆コンパイルして確認、2026-12-13）。
            // そのため Update で Input.GetKeyDown を見ても何も取れない。IMGUI のイベントはこのリセットの影響を受けない。
            if (Time.unscaledTime - captureStartedAt > CaptureTimeout) EndCapture();
        }

        /// <summary>待ち受け中に Keys 欄の描画から呼ぶ。押されたキーを IMGUI のイベントから拾う。</summary>
        private static void HandleCaptureEvent(Event ev)
        {
            if (ev == null) return;

            if (ev.type == EventType.KeyDown)
            {
                KeyCode k = ev.keyCode;
                // Windows では1回の押下で keyCode 付きと文字だけ（keyCode = None）の2つのイベントが来る
                if (k == KeyCode.None) { ev.Use(); return; }
                if (k == KeyCode.Escape) { ev.Use(); EndCapture(); return; }
                if (IsModifier(k))
                {
                    pendingModifier = k;
                    ev.Use();
                    return;
                }
                AddRule(new KeyRule { Key = k, Ctrl = ev.control, Shift = ev.shift, Alt = ev.alt });
                ev.Use();
                EndCapture();
                return;
            }

            // 修飾キーだけを押して離したら、その修飾キー自体を登録する
            if (ev.type == EventType.KeyUp && pendingModifier != KeyCode.None && ev.keyCode == pendingModifier)
            {
                AddRule(new KeyRule { Key = pendingModifier });
                ev.Use();
                EndCapture();
                return;
            }

            // マウスのサイドボタン（4番目以降）。左右中は設定画面の操作に使うので拾わない
            if (ev.type == EventType.MouseDown && ev.button >= 3 && ev.button <= 6)
            {
                AddRule(new KeyRule { Key = KeyCode.Mouse0 + ev.button, Ctrl = ev.control, Shift = ev.shift, Alt = ev.alt });
                ev.Use();
                EndCapture();
            }
        }

        private static void StartCapture()
        {
            captureState = CaptureState.Waiting;
            pendingModifier = KeyCode.None;
            captureStartedAt = Time.unscaledTime;
        }

        private static void EndCapture()
        {
            captureState = CaptureState.WaitRelease;
            pendingModifier = KeyCode.None;
        }

        /// <summary>設定欄に書く形。0〜9 と - はそのまま、ほかは KeyCode 名。</summary>
        private static string FormatRule(KeyRule rule)
        {
            var sb = new StringBuilder();
            if (rule.Ctrl) sb.Append("Ctrl+");
            if (rule.Shift) sb.Append("Shift+");
            if (rule.Alt) sb.Append("Alt+");
            if (rule.Key >= KeyCode.Alpha0 && rule.Key <= KeyCode.Alpha9) sb.Append((char)('0' + (rule.Key - KeyCode.Alpha0)));
            else if (rule.Key == KeyCode.Minus) sb.Append('-');
            else sb.Append(rule.Key.ToString());
            return sb.ToString();
        }

        private static bool SameRule(KeyRule a, KeyRule b)
        {
            return a.Key == b.Key && a.Ctrl == b.Ctrl && a.Shift == b.Shift && a.Alt == b.Alt;
        }

        private static void AddRule(KeyRule rule)
        {
            foreach (KeyRule existing in ParseRules(BlockKeys.Value).Rules)
            {
                if (SameRule(existing, rule)) return;
            }
            string current = (BlockKeys.Value ?? "").Trim().TrimEnd(',').Trim();
            BlockKeys.Value = current.Length == 0 ? FormatRule(rule) : current + ", " + FormatRule(rule);
        }

        private static void RemoveLastEntry()
        {
            var entries = new List<string>();
            foreach (string raw in (BlockKeys.Value ?? "").Split(','))
            {
                if (raw.Trim().Length > 0) entries.Add(raw.Trim());
            }
            if (entries.Count == 0) return;
            entries.RemoveAt(entries.Count - 1);
            BlockKeys.Value = string.Join(", ", entries.ToArray());
        }

        // 認識結果の表示は文字列が変わったときだけ作り直す
        private static string drawnText;
        private static string recognizedLabel;
        private static GUIStyle recognizedStyle;
        private static bool drawWaiting;

        private static void DrawKeysSetting(ConfigEntryBase entry)
        {
            if (recognizedStyle == null)
                recognizedStyle = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true };

            // 入力欄より先に見る（入力欄にフォーカスが残っていると、キーをそちらに取られるため）
            if (captureState == CaptureState.Waiting)
            {
                GUIUtility.keyboardControl = 0;
                HandleCaptureEvent(Event.current);
            }

            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));

            string text = BlockKeys.Value ?? "";
            string edited = GUILayout.TextField(text, GUILayout.ExpandWidth(true));
            if (edited != text) BlockKeys.Value = edited;

            GUILayout.BeginHorizontal();

            // ボタンの数（1つか2つか）は Layout の時点の状態で決める。Layout とその後のイベントで
            // 部品の数が変わると IMGUI がエラーを出すため（キーを拾うのは KeyDown のイベント中）
            if (Event.current.type == EventType.Layout) drawWaiting = captureState == CaptureState.Waiting;

            if (drawWaiting)
            {
                int left = Mathf.CeilToInt(CaptureTimeout - (Time.unscaledTime - captureStartedAt));
                if (GUILayout.Button("Press the key to block... (Esc = cancel, " + left + ")", GUILayout.ExpandWidth(true)))
                    EndCapture();
            }
            else
            {
                if (GUILayout.Button("Add by pressing a key", GUILayout.ExpandWidth(true)))
                    StartCapture();
                if (GUILayout.Button("Remove last", GUILayout.ExpandWidth(false)))
                    RemoveLastEntry();
            }
            GUILayout.EndHorizontal();

            if (drawnText != BlockKeys.Value)
            {
                drawnText = BlockKeys.Value;
                recognizedLabel = BuildRecognizedLabel(drawnText);
            }
            GUILayout.Label(recognizedLabel, recognizedStyle);

            GUILayout.EndVertical();
        }

        private static string BuildRecognizedLabel(string text)
        {
            ParseResult parsed = ParseRules(text);
            if (parsed.Rules.Count == 0 && parsed.Unknown.Count == 0) return "Blocking: (nothing)";

            var parts = new List<string>();
            foreach (KeyRule rule in parsed.Rules)
            {
                var sb = new StringBuilder();
                if (rule.Ctrl) sb.Append("Ctrl+");
                if (rule.Shift) sb.Append("Shift+");
                if (rule.Alt) sb.Append("Alt+");
                sb.Append(rule.Key.ToString());
                parts.Add(sb.ToString());
            }
            foreach (string bad in parsed.Unknown)
                parts.Add("<color=#ff6060>" + bad.Replace("<", "").Replace(">", "") + " (unknown)</color>");
            return "Blocking: " + string.Join(", ", parts.ToArray());
        }

        // ------------------------------------------------------------------
        // パッチ
        // ------------------------------------------------------------------

        private void PatchVanillaKeyReads()
        {
            foreach (string methodName in new[] { "GetKey", "GetKeyDown", "GetKeyUp" })
            {
                foreach (Type argType in new[] { typeof(KeyCode), typeof(string) })
                {
                    MethodInfo original = AccessTools.Method(typeof(Input), methodName, new[] { argType });
                    MethodInfo replacement = AccessTools.Method(typeof(VanillaKeyBlockerPlugin), "Filtered" + methodName, new[] { argType });
                    Replacements[original] = replacement;
                }
            }

            var stopwatch = Stopwatch.StartNew();
            var harmony = new Harmony(PLUGIN_GUID);
            var transpiler = new HarmonyMethod(AccessTools.Method(typeof(VanillaKeyBlockerPlugin), nameof(Transpiler)));
            int patched = 0;
            int failed = 0;

            foreach (string assemblyName in TargetAssemblies)
            {
                Assembly assembly;
                try
                {
                    assembly = Assembly.Load(assemblyName);
                }
                catch (Exception ex)
                {
                    Log.LogWarning("[VanillaKeyBlocker] Could not load " + assemblyName + ": " + ex.Message);
                    continue;
                }

                foreach (MethodBase method in FindKeyReaders(assembly))
                {
                    try
                    {
                        harmony.Patch(method, transpiler: transpiler);
                        patched++;
                    }
                    catch (Exception ex)
                    {
                        failed++;
                        Log.LogWarning("[VanillaKeyBlocker] Failed to patch " + method.DeclaringType.FullName + "." + method.Name + ": " + ex.Message);
                    }
                }
            }

            Log.LogInfo("[VanillaKeyBlocker] Patched " + patched + " vanilla methods that read keys" +
                (failed > 0 ? " (" + failed + " failed)" : "") + " in " + stopwatch.ElapsedMilliseconds + " ms");
        }

        /// <summary>
        /// Input.GetKey* を呼んでいるメソッドを、IL のバイト列から探す。
        /// 全メソッドを Harmony で読むと遅いので、call 命令（0x28）の直後のトークンだけを見る。
        /// バイト列を命令単位でなく1バイトずつ見るため誤検出の余地はあるが、
        /// その場合も Transpiler 側で何も置き換わらないだけで害は無い。
        /// </summary>
        private static IEnumerable<MethodBase> FindKeyReaders(Assembly assembly)
        {
            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = Array.FindAll(ex.Types, t => t != null);
            }

            Module module = assembly.ManifestModule;
            var tokenCache = new Dictionary<int, bool>();
            const BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static |
                                       BindingFlags.Public | BindingFlags.NonPublic;

            foreach (Type type in types)
            {
                // オープンなジェネリック型は Harmony で当てられない（実測では該当なし）
                if (type.ContainsGenericParameters) continue;

                var methods = new List<MethodBase>(type.GetMethods(flags));
                methods.AddRange(type.GetConstructors(flags));

                foreach (MethodBase method in methods)
                {
                    if (method.IsAbstract || method.ContainsGenericParameters) continue;

                    byte[] il;
                    try
                    {
                        MethodBody body = method.GetMethodBody();
                        if (body == null) continue;
                        il = body.GetILAsByteArray();
                    }
                    catch
                    {
                        continue;
                    }

                    if (CallsKeyRead(il, module, tokenCache)) yield return method;
                }
            }
        }

        private static bool CallsKeyRead(byte[] il, Module module, Dictionary<int, bool> tokenCache)
        {
            for (int i = 0; i + 4 < il.Length; i++)
            {
                if (il[i] != 0x28) continue; // call

                int token = BitConverter.ToInt32(il, i + 1);
                if ((token >> 24) != 0x0A) continue; // MemberRef（外部アセンブリのメソッド）

                bool hit;
                if (!tokenCache.TryGetValue(token, out hit))
                {
                    try
                    {
                        hit = module.ResolveMethod(token) is MethodInfo resolved && Replacements.ContainsKey(resolved);
                    }
                    catch
                    {
                        hit = false;
                    }
                    tokenCache[token] = hit;
                }
                if (hit) return true;
            }
            return false;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            foreach (CodeInstruction instruction in instructions)
            {
                MethodInfo replacement;
                if (instruction.operand is MethodInfo called && Replacements.TryGetValue(called, out replacement)
                    && (instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = replacement;
                }
                yield return instruction;
            }
        }
    }
}
