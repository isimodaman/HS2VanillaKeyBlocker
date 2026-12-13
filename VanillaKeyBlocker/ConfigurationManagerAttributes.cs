namespace HS2_VanillaKeyBlocker
{
    /// <summary>
    /// ConfigurationManager に設定の描き方を伝えるためのクラス（BepInEx.ConfigurationManager の雛形から、使う欄だけ残したもの）。
    /// ConfigurationManager は型名と欄の名前で読むので、名前空間はどこでもよく、使わない欄は消してよい。
    /// ConfigurationManager が入っていない環境では誰にも読まれないだけで害は無い。
    /// </summary>
#pragma warning disable 0649
    internal sealed class ConfigurationManagerAttributes
    {
        /// <summary>既定の編集欄の代わりに描く OnGUI 処理。</summary>
        public System.Action<BepInEx.Configuration.ConfigEntryBase> CustomDrawer;
    }
#pragma warning restore 0649
}
