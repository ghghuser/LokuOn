using System.Text.Json;

namespace LokuOn.Core;

/// <summary>
/// 別アプローチの姉妹アプリ LokuOnX の Profiles\*.json(ProfileData)を、LokuOn の Preset に変換する(読み込み専用)。
/// 対応表は docs/COMPAT-LokuOnX.txt。LokuOnX 側は変更しない。LokuOn に無い項目は読み捨て、LokuOn に無い値は既定にする。
/// 将来 LokuOn に機能が増えたときは、ここに対応を足す(未対応の項目は無視されるだけで、読み込みは壊れない)。
/// </summary>
public static class ProfileCompat
{
    /// <summary>JSON のルート(1件)が LokuOnX 形式か。LokuOnX は "Inputs" 配列を持ち、LokuOn は "Sources" 配列を持つ。</summary>
    public static bool IsLokuOnX(JsonElement el)
    {
        if (el.ValueKind != JsonValueKind.Object) return false;
        bool hasInputs = false, hasSources = false;
        foreach (var prop in el.EnumerateObject())
        {
            if (prop.NameEquals("Inputs") || string.Equals(prop.Name, "inputs", StringComparison.OrdinalIgnoreCase)) hasInputs = true;
            else if (string.Equals(prop.Name, "Sources", StringComparison.OrdinalIgnoreCase)) hasSources = true;
        }
        return hasInputs && !hasSources;
    }

    /// <summary>LokuOnX 形式の1件を Preset にする。名前は呼び出し側が決める(ファイル名など)。</summary>
    public static Preset FromLokuOnX(JsonElement el, string name)
    {
        var x = el.Deserialize<XProfile>(Opt) ?? new XProfile();
        var p = new Preset { Name = name };

        // 形式・音質
        p.Format = Enum.TryParse<AudioFormat>(x.Format ?? "", true, out var f) && Enum.IsDefined(f) ? f : AudioFormat.Flac;
        p.BitrateKbps = x.Bitrate > 0 ? x.Bitrate : p.BitrateKbps;
        p.SampleRate = x.SampleRate;          // 0(自動)や使えない値は Normalize で 48000 になる
        p.Channels = x.Channels == 1 ? 1 : 2;
        p.CompressionLevel = x.Compression;

        // 入力(最大4台)。LokuOnX の「使う」がオフの入力は、LokuOn では「未使用(空)」にする
        for (int i = 0; i < Preset.SourceSlots; i++) p.Sources[i] = new SourceSetting();
        var inputs = x.Inputs ?? new List<XInput>();
        for (int i = 0; i < Preset.SourceSlots && i < inputs.Count; i++)
        {
            var inp = inputs[i];
            p.Sources[i] = new SourceSetting
            {
                DeviceId = inp.Enabled ? MapInputKey(inp.Key ?? "") : "",
                GainDb = inp.GainDb,          // 左右別・バランス(GainMode 1/2)は LokuOn に無いので、左側の値のみ
            };
        }
        p.MixMode = x.SeparateFiles ? MixMode.Separate : MixMode.Mix;
        p.AutoSplitSeconds = x.SplitSeconds;

        // ファイル名・日付フォルダ・タグ
        p.FileNameTemplate = string.IsNullOrWhiteSpace(x.Pattern) ? p.FileNameTemplate : x.Pattern!;
        p.UseDateFolder = x.DateFolder;
        if (!string.IsNullOrWhiteSpace(x.DateFolderFormat)) p.DateFolderFormat = x.DateFolderFormat!;
        if (x.Tags != null)
        {
            p.Tags = new TagSettings
            {
                Title = x.Tags.Title ?? "", Artist = x.Tags.Artist ?? "", Album = x.Tags.Album ?? "",
                Genre = x.Tags.Genre ?? "", Year = x.Tags.Year ?? "", Comment = x.Tags.Comment ?? "",
            };
            p.WriteTrackTag = x.Tags.TrackNumber;
        }

        // 出力カード(項目が無い旧プロファイルは、LokuOn の既定の1枚のまま)
        if (x.Outputs is { Count: > 0 })
        {
            p.Outputs = new List<OutputSetting>();
            foreach (var o in x.Outputs.Take(Preset.MaxOutputs))
            {
                var os = new OutputSetting
                {
                    Name = o.Name ?? "",
                    DeviceId = MapOutputId(o.DeviceId ?? ""),
                    MasterGainDb = o.VolumeDb,
                    SendOn = new bool[Preset.SourceSlots],
                    SendGainDb = new double[Preset.SourceSlots],
                };
                for (int k = 0; k < Preset.SourceSlots; k++)
                {
                    var s = o.Sends != null && k < o.Sends.Count ? o.Sends[k] : null;
                    os.SendOn[k] = s?.On ?? true;
                    os.SendGainDb[k] = s?.Db ?? 0;
                }
                if (o.Fx.HasValue && o.Fx.Value.ValueKind == JsonValueKind.Object)
                    os.Fx = o.Fx.Value.Deserialize<OutputFxSetting>(Opt) ?? new OutputFxSetting();   // 同名の項目だけ読まれる
                p.Outputs.Add(os);
            }
        }

        // 入力の名前・入力ごとのエフェクト(項目名は両アプリで同じ。LokuOn に無い項目は読み捨て)
        if (x.InputNames != null)
            for (int i = 0; i < Preset.SourceSlots && i < x.InputNames.Count; i++) p.InputNames[i] = x.InputNames[i] ?? "";
        if (x.InputEffects != null)
            for (int i = 0; i < Preset.SourceSlots && i < x.InputEffects.Count; i++)
                if (x.InputEffects[i].ValueKind == JsonValueKind.Object)
                    p.Effects[i] = x.InputEffects[i].Deserialize<EffectSetting>(Opt) ?? new EffectSetting();

        p.Normalize();
        return p;
    }

    /// <summary>LokuOnX の入力 Key → LokuOn のデバイスID。</summary>
    public static string MapInputKey(string key)
    {
        if (key.Length == 0) return "";
        if (key.StartsWith("capture:", StringComparison.Ordinal)) return "wasapi-cap:" + key.Substring(8);
        if (key.StartsWith("render:", StringComparison.Ordinal)) return "wasapi-loop:" + key.Substring(7);
        if (key.StartsWith("asio:", StringComparison.OrdinalIgnoreCase)) return MapAsio(key);
        return key;   // すでに LokuOn の形式(wasapi-... / asio:...)ならそのまま
    }

    /// <summary>"asio:{ドライバ名}|{最初のch}|{ch数}" → "asio:{ドライバ名}|{最初のch(偶数に丸め)}"。ドライバ名に | があっても後ろ2つで分ける。</summary>
    private static string MapAsio(string key)
    {
        string rest = key.Substring(5);
        int b = rest.LastIndexOf('|');
        if (b < 1) return key;
        int a = rest.LastIndexOf('|', b - 1);
        if (a < 1) return key;      // LokuOn 形式("asio:名前|ch")はそのまま
        string driver = rest.Substring(0, a);
        if (!int.TryParse(rest.AsSpan(a + 1, b - a - 1), out int first) || first < 0) return key;
        return $"asio:{driver}|{first / 2 * 2}";
    }

    /// <summary>LokuOnX の出力先 Id("default" か Windows のデバイスID)→ LokuOn の "wasapi-out:..."。</summary>
    public static string MapOutputId(string id)
    {
        if (id.Length == 0) return "";
        if (id.StartsWith("wasapi-out:", StringComparison.Ordinal)) return id;
        return "wasapi-out:" + id;
    }

    private static readonly JsonSerializerOptions Opt = new() { PropertyNameCaseInsensitive = true };

    // ---- LokuOnX の JSON の形(読み取り用。項目が足りなくても読める)
    private sealed class XInput { public string? Key { get; set; } public double GainDb { get; set; } public bool Enabled { get; set; } = true; }
    private sealed class XSend { public bool On { get; set; } = true; public double Db { get; set; } }
    private sealed class XOutput
    {
        public string? Name { get; set; }
        public string? DeviceId { get; set; }
        public double VolumeDb { get; set; }
        public List<XSend>? Sends { get; set; }
        public JsonElement? Fx { get; set; }
    }
    private sealed class XTags
    {
        public string? Title { get; set; } public string? Artist { get; set; } public string? Album { get; set; }
        public string? Genre { get; set; } public string? Year { get; set; } public string? Comment { get; set; }
        public bool TrackNumber { get; set; }
    }
    private sealed class XProfile
    {
        public string? Format { get; set; }
        public int Bitrate { get; set; }
        public int SampleRate { get; set; }
        public int Channels { get; set; }
        public int Compression { get; set; } = -1;
        public List<XInput>? Inputs { get; set; }
        public bool SeparateFiles { get; set; }
        public int SplitSeconds { get; set; }
        public string? Pattern { get; set; }
        public bool DateFolder { get; set; } = true;
        public string? DateFolderFormat { get; set; }
        public XTags? Tags { get; set; }
        public List<XOutput>? Outputs { get; set; }
        public List<string?>? InputNames { get; set; }
        public List<JsonElement>? InputEffects { get; set; }
    }
}
