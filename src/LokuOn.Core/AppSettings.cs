namespace LokuOn.Core;

public sealed class ScheduleSettings
{
    public bool Enabled { get; set; } = false;
    public DateTime StartAt { get; set; } = DateTime.Today.AddDays(1);
    public int DurationMinutes { get; set; } = 60;
    public bool Daily { get; set; } = false;
}

/// <summary>アプリ全体の設定(プリセットに含まれないもの)と、現在の作業用プリセット、保存済みプリセット一覧。</summary>
/// <summary>背景の効果(Mica / アクリル)の決まりごと。</summary>
public static class BackdropRules
{
    public const int MinStrength = 30, MaxStrength = 100, DefaultStrength = 80;

    /// <summary>実際に使う背景の効果。ライトテーマでは、設定に関係なく「none」に固定する。</summary>
    public static string Effective(string? mode, bool dark)
    {
        if (!dark) return "none";
        string m = (mode ?? "").Trim().ToLowerInvariant();
        return m == "mica" || m == "acrylic" ? m : "none";
    }

    /// <summary>
    /// 効果の上に重ねる暗い色の濃さ(0〜1)。大きいほど無地に近く、背景の模様が目立たなくなる。
    /// アクリルは、Mica より透けるように 0.8 倍にする。
    /// </summary>
    public static double TintAlpha(string? mode, int strength)
    {
        double s = Math.Clamp(strength, MinStrength, MaxStrength) / 100.0;
        return string.Equals(mode, "acrylic", StringComparison.OrdinalIgnoreCase) ? s * 0.8 : s;
    }
}

/// <summary>名前を付けて保存したファイル名テンプレート。</summary>
public sealed class SavedTemplate
{
    public string Name { get; set; } = "";
    public string Template { get; set; } = "";
}

/// <summary>最初から入っているテンプレート(削除・上書きはできない)。</summary>
public static class TemplateLibrary
{
    /// <summary>一覧に出す名前。保存・判定に使う名前(日本語)は変えず、表示だけ言語に合わせる。</summary>
    public static string DisplayName(string name) => name switch
    {
        "日時形式" => Loc.Get("tpl.datetime"),
        "トラック形式" => Loc.Get("tpl.track"),
        _ => name,
    };

    public static readonly (string Name, string Template)[] BuiltIn =
    {
        ("日時形式", Preset.DefaultTemplate),
        ("トラック形式", Preset.TrackTemplate),
    };

    public static bool IsBuiltIn(string name) => BuiltIn.Any(b => string.Equals(b.Name, name, StringComparison.Ordinal));

    private static readonly System.Buffers.SearchValues<char> BadNameChars = System.Buffers.SearchValues.Create("[]\r\n\t");

    /// <summary>テンプレート名として使えるか(使えないときは理由を返す)。</summary>
    public static string? ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return Loc.Get("core.01");
        if (name.AsSpan().IndexOfAny(BadNameChars) >= 0) return Loc.Get("core.02");
        if (IsBuiltIn(name.Trim())) return Loc.Get("core.03");
        return null;
    }
}

/// <summary>表示言語。"ja"(既定)と "en"。</summary>
public static class LanguageRules
{
    public static readonly string[] Supported = { "ja", "en" };
    public static string Normalize(string? v)
    {
        string t = (v ?? "").Trim().ToLowerInvariant();
        return Array.IndexOf(Supported, t) >= 0 ? t : "ja";
    }
}

public sealed class AppSettings
{
    /// <summary>表示言語("ja" / "en")。変更は再起動後に反映。</summary>
    public string Language { get; set; } = "ja";

    /// <summary>次に使う録音ナンバー(録音が終わるたびに+1。アプリを閉じても保持)。</summary>
    public int No { get; set; } = 1;
    /// <summary>録音ごとのトラック番号の開始値(入力値をそのまま保持)。</summary>
    public int TrackStart { get; set; } = 1;
    public string LastPresetName { get; set; } = "";

    /// <summary>"dark" / "light" / "system"</summary>
    public string Theme { get; set; } = "system";
    public bool PreventSleep { get; set; } = true;
    /// <summary>録音していないときも入力のメーターと波形を表示する(入力確認)。</summary>
    public bool MonitorInput { get; set; } = true;
    public bool ConfirmCloseWhileRecording { get; set; } = true;
    /// <summary>最小化したとき: false=タスクバーに残す(既定) / true=タスクトレイにしまう</summary>
    public bool MinimizeToTray { get; set; } = false;
    /// <summary>背景の効果(Windows 11): "none" / "mica" / "acrylic"</summary>
    public string Backdrop { get; set; } = "none";
    /// <summary>背景の効果の上に重ねる色の濃さ(30〜100。大きいほど無地に近い)。</summary>
    public int BackdropStrength { get; set; } = BackdropRules.DefaultStrength;
    /// <summary>利用者が削除した、最初から入っているテンプレートの名前(「初期に戻す」で復活)。</summary>
    public List<string> HiddenTemplates { get; set; } = new();
    public bool HideToTrayWhileRecording { get; set; } = false;

    public bool HotkeysEnabled { get; set; } = false;
    public string HotkeyStartStop { get; set; } = "Ctrl+Alt+F9";
    public string HotkeySplit { get; set; } = "Ctrl+Alt+F10";
    public string HotkeyPause { get; set; } = "Ctrl+Alt+F11";

    public double DiskWarnGB { get; set; } = 1;
    public double DiskStopGB { get; set; } = 0.1;
    public string FfmpegPath { get; set; } = "";

    public ScheduleSettings Schedule { get; set; } = new();

    /// <summary>画面に出ている現在の設定(終了時に保存され、次回そのまま復元される)。</summary>
    public Preset Current { get; set; } = new();
    /// <summary>Profiles フォルダから読んだ保存済みプリセット(保存・削除は PresetStore で行う)。</summary>
    public List<Preset> Presets { get; set; } = new();
    /// <summary>読めなかったプリセットファイルの説明。</summary>
    public List<string> PresetProblems { get; set; } = new();

    /// <summary>保存したファイル名テンプレート(最初から入っているものは含まない)。</summary>
    public List<SavedTemplate> Templates { get; set; } = new();
}

public static class SettingsStore
{
    private const string Header =
        "LokuOn 設定ファイル (UTF-8)。テキストエディタで編集できます。アプリを終了した状態で編集してください。\n" +
        "[App]=全体設定 / [Current]=現在の画面の設定 / 保存済みプリセットは Profiles フォルダの「名前.json」です。バックアップはこのファイルと Profiles フォルダをコピーするだけです。";

    /// <summary>起動の最初(画面を作る前)に、settings.ini から表示言語だけを読む。読めなければ "ja"。</summary>
    public static string PeekLanguage(string path)
    {
        try
        {
            if (!File.Exists(path)) return "ja";
            return LanguageRules.Normalize(IniDocument.Load(path).Find("App")?.GetString("Language", "ja"));
        }
        catch { return "ja"; }
    }

    public static AppSettings Load(string path)
    {
        var s = new AppSettings();
        if (!File.Exists(path)) { s.Current.Normalize(); LoadPresets(s, path); return s; }
        IniDocument doc;
        try { doc = IniDocument.Load(path); }
        catch
        {
            // 壊れていたらバックアップを試す
            if (File.Exists(path + ".bak")) { try { doc = IniDocument.Load(path + ".bak"); } catch { LoadPresets(s, path); return s; } }
            else { LoadPresets(s, path); return s; }
        }
        var a = doc.Find("App");
        if (a != null)
        {
            var d = new AppSettings();
            s.No = Math.Max(0, a.GetInt("No", d.No));
            s.TrackStart = Math.Max(0, a.GetInt("TrackStart", d.TrackStart));
            s.LastPresetName = a.GetString("LastPresetName");
            s.Theme = a.GetString("Theme", d.Theme);
            s.PreventSleep = a.GetBool("PreventSleep", d.PreventSleep);
            s.MonitorInput = a.GetBool("MonitorInput", d.MonitorInput);
            s.ConfirmCloseWhileRecording = a.GetBool("ConfirmCloseWhileRecording", d.ConfirmCloseWhileRecording);
            s.MinimizeToTray = string.Equals(a.GetString("MinimizeBehavior", "taskbar"), "tray", StringComparison.OrdinalIgnoreCase);
            s.Language = LanguageRules.Normalize(a.GetString("Language", d.Language));
            s.Backdrop = a.GetString("Backdrop", d.Backdrop).Trim().ToLowerInvariant();
            if (s.Backdrop != "mica" && s.Backdrop != "acrylic") s.Backdrop = "none";
            s.BackdropStrength = Math.Clamp(a.GetInt("BackdropStrength", d.BackdropStrength), BackdropRules.MinStrength, BackdropRules.MaxStrength);
            s.HiddenTemplates = a.GetString("HiddenTemplates").Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            s.HideToTrayWhileRecording = a.GetBool("HideToTrayWhileRecording", d.HideToTrayWhileRecording);
            s.HotkeysEnabled = a.GetBool("HotkeysEnabled", d.HotkeysEnabled);
            s.HotkeyStartStop = a.GetString("HotkeyStartStop", d.HotkeyStartStop);
            s.HotkeySplit = a.GetString("HotkeySplit", d.HotkeySplit);
            s.HotkeyPause = a.GetString("HotkeyPause", d.HotkeyPause);
            s.DiskWarnGB = a.GetDouble("DiskWarnGB", d.DiskWarnGB);
            s.DiskStopGB = a.GetDouble("DiskStopGB", d.DiskStopGB);
            // 旧版の既定値(5GB/0.5GB)のままなら新しい既定値(1GB/100MB)にする
            if (Fp.Eq(s.DiskWarnGB, 5) && Fp.Eq(s.DiskStopGB, 0.5)) { s.DiskWarnGB = d.DiskWarnGB; s.DiskStopGB = d.DiskStopGB; }
            s.FfmpegPath = a.GetString("FfmpegPath");
        }
        var sc = doc.Find("Schedule");
        if (sc != null)
        {
            s.Schedule.Enabled = sc.GetBool("Enabled", false);
            if (DateTime.TryParse(sc.GetString("StartAt"), System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var dt)) s.Schedule.StartAt = dt;
            s.Schedule.DurationMinutes = Math.Max(1, sc.GetInt("DurationMinutes", 60));
            s.Schedule.Daily = sc.GetBool("Daily", false);
        }
        var cur = doc.Find("Current");
        if (cur != null) s.Current = Preset.ReadFrom(cur, "");
        // 旧版は settings.ini の [Preset:名前] に保存していた。Profiles フォルダに同名のファイルがなければ移す。
        PresetStore.MigrateLegacyFolder(path);   // さらに古い Presets フォルダがあれば Profiles へ
        string presetDir = PresetStore.FolderFor(path);
        foreach (var sec in doc.Sections)
        {
            if (!sec.Name.StartsWith("Preset:", StringComparison.OrdinalIgnoreCase)) continue;
            string name = sec.Name.Substring(7).Trim();
            if (name.Length == 0) continue;
            try
            {
                if (!File.Exists(PresetStore.FileFor(presetDir, name))) PresetStore.Save(presetDir, Preset.ReadFrom(sec, name));
            }
            catch { /* 移行に失敗しても起動は続ける */ }
        }
        LoadPresets(s, path);
        foreach (var sec in doc.Sections)
        {
            if (!sec.Name.StartsWith("Template:", StringComparison.OrdinalIgnoreCase)) continue;
            string name = sec.Name.Substring(9).Trim();
            string t = sec.GetString("Template");
            if (name.Length == 0 || t.Length == 0 || TemplateLibrary.IsBuiltIn(name)) continue;
            s.Templates.Add(new SavedTemplate { Name = name, Template = t });
        }
        return s;
    }

    /// <summary>Profiles フォルダの内容を読む(ファイルがない場合や settings.ini がない場合も呼ぶ)。</summary>
    public static void LoadPresets(AppSettings s, string settingsPath)
    {
        PresetStore.MigrateLegacyFolder(settingsPath);
        s.Presets = PresetStore.LoadAll(PresetStore.FolderFor(settingsPath), out var problems);
        s.PresetProblems = problems;
    }

    public static void Save(string path, AppSettings s)
    {
        var doc = new IniDocument { HeaderComment = Header };
        var a = doc.Section("App");
        a.Set("No", s.No, "次の録音ナンバー({No})。録音が終わると+1されます");
        a.Set("TrackStart", s.TrackStart, "トラック番号({Track})の開始値");
        a.Set("LastPresetName", s.LastPresetName);
        a.Set("Language", s.Language, "表示言語(再起動後に反映): ja / en");
        a.Set("Theme", s.Theme, "dark / softdark(ニューモーフィズム・ダーク) / light / system");
        a.Set("PreventSleep", s.PreventSleep, "録音中にPCがスリープしないようにする");
        a.Set("MonitorInput", s.MonitorInput, "録音していないときも入力のメーターと波形を表示する(入力確認)");
        a.Set("ConfirmCloseWhileRecording", s.ConfirmCloseWhileRecording);
        a.Set("MinimizeBehavior", s.MinimizeToTray ? "tray" : "taskbar", "最小化したとき: taskbar=タスクバーに残す / tray=タスクトレイにしまう");
        a.Set("Backdrop", s.Backdrop, "背景の効果(Windows 11、ダークテーマのときだけ有効): none / mica / acrylic");
        a.Set("BackdropStrength", s.BackdropStrength, "背景の効果の上に重ねる色の濃さ 30〜100(大きいほど無地に近く、背景の模様が目立たない)");
        a.Set("HiddenTemplates", string.Join("|", s.HiddenTemplates), "削除した最初のテンプレート名(「初期に戻す」で復活)");
        a.Set("HideToTrayWhileRecording", s.HideToTrayWhileRecording);
        a.Set("HotkeysEnabled", s.HotkeysEnabled, "グローバルホットキー(他のアプリ使用中でも操作可)");
        a.Set("HotkeyStartStop", s.HotkeyStartStop);
        a.Set("HotkeySplit", s.HotkeySplit);
        a.Set("HotkeyPause", s.HotkeyPause);
        a.Set("DiskWarnGB", s.DiskWarnGB, "空き容量がこれ未満になったら警告(GB)");
        a.Set("DiskStopGB", s.DiskStopGB, "空き容量がこれ未満になったら安全に録音を停止(GB)");
        a.Set("FfmpegPath", s.FfmpegPath, "空欄=ffmpegフォルダ内のffmpeg.exeを自動検出");

        var sc = doc.Section("Schedule");
        sc.Set("Enabled", s.Schedule.Enabled);
        sc.Set("StartAt", s.Schedule.StartAt.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture));
        sc.Set("DurationMinutes", s.Schedule.DurationMinutes);
        sc.Set("Daily", s.Schedule.Daily);

        s.Current.WriteTo(doc.Section("Current"), true, includeSaveFolder: true);
        foreach (var t in s.Templates)
            doc.Section("Template:" + t.Name).Set("Template", t.Template);
        doc.Save(path);
    }
}
