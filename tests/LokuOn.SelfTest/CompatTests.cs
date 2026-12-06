using LokuOn.Core;

namespace LokuOn.SelfTest;

/// <summary>LokuOnX の Profiles\*.json の読み込み(ProfileCompat)と、旧 Presets フォルダの移行の確認。</summary>
static class CompatTests
{
    // LokuOnX の ProfileData を模した JSON(項目名は LokuOnX と同じ。LokuOn に無い項目も含める)
    private const string XJson = """
    {
      "Name": "X側の名前",
      "Format": "opus", "Bitrate": 128, "SampleRate": 48000, "Channels": 1, "Compression": 7,
      "Inputs": [
        { "Key": "capture:default", "GainDb": 3.5, "Enabled": true, "GainMode": 1, "GainRDb": 2, "Balance": 0.3 },
        { "Key": "render:{0.0.0.00000000}.{abc}", "GainDb": -6, "Enabled": true },
        { "Key": "capture:{dead}", "GainDb": 5, "Enabled": false },
        { "Key": "asio:FlexASIO|3|2", "GainDb": 0, "Enabled": true }
      ],
      "SeparateFiles": true, "SplitSeconds": 1800,
      "Template": "日時形式", "Pattern": "{Date}_{No}.{ext}", "DateFolder": false, "DateFolderFormat": "{yyyy}{MM}",
      "Tags": { "Title": "題", "Artist": "誰", "Album": "", "Genre": "", "Year": "2026", "Comment": "", "TrackNumber": true },
      "Outputs": [
        { "Name": "ヘッドホン", "DeviceId": "default", "VolumeDb": -3,
          "Sends": [ { "On": true, "Db": 1 }, { "On": false, "Db": -2, "Free": true } ],
          "Fx": { "Bypass": false, "EqOn": true, "HpfHz": 80, "LimiterOn": true, "CeilingDb": -3, "ReverbOn": true } },
        { "Name": "配信", "DeviceId": "{endpoint-1}", "VolumeDb": 0, "Sends": [] }
      ],
      "InputNames": ["マイク", "", "x", "y"],
      "InputEffects": [ { "GateOn": true, "GateThresholdDb": -50, "ToRecording": true, "HpfHz": 100, "Bands": [1,2,3,4,5,6,7,8,9,10] }, {}, {}, {} ]
    }
    """;

    public static void Run(string tmp, CheckFn check, Action<string> section)
    {
        section("LokuOnX 互換");
        string dir = Path.Combine(tmp, "compat-test");
        Directory.CreateDirectory(Path.Combine(dir, "Profiles"));
        string ini = Path.Combine(dir, "settings.ini");
        File.WriteAllText(Path.Combine(dir, "Profiles", "x.json"), XJson);

        var list = PresetStore.LoadAll(PresetStore.FolderFor(ini), out var problems);
        check(list.Count == 1 && problems.Count == 0, "LokuOnX 形式のJSONを Profiles から読める", string.Join(";", problems));
        var p = list[0];
        check(p.Name == "x", "名前はファイル名");
        check(p.Format == AudioFormat.Opus && p.BitrateKbps == 128 && p.Channels == 1 && p.CompressionLevel == 7, "形式・音質の変換");
        check(p.MixMode == MixMode.Separate && p.AutoSplitSeconds == 1800, "別ファイル・自動分割(秒)");
        check(p.Sources[0].DeviceId == "wasapi-cap:default" && Math.Abs(p.Sources[0].GainDb - 3.5) < 1e-9, "入力キー capture: → wasapi-cap:");
        check(p.Sources[1].DeviceId == "wasapi-loop:{0.0.0.00000000}.{abc}" && Math.Abs(p.Sources[1].GainDb + 6) < 1e-9, "入力キー render: → wasapi-loop:");
        check(p.Sources[2].DeviceId == "", "使わない入力は空(未使用)");
        check(p.Sources[3].DeviceId == "asio:FlexASIO|2", "ASIO のキー(最初のchを偶数へ)");
        check(p.FileNameTemplate == "{Date}_{No}.{ext}" && !p.UseDateFolder && p.DateFolderFormat == "{yyyy}{MM}", "ファイル名・日付フォルダ");
        check(p.Tags.Title == "題" && p.Tags.Year == "2026" && p.WriteTrackTag, "タグ・トラック番号タグ");
        check(p.Outputs.Count == 2 && p.Outputs[0].DeviceId == "wasapi-out:default" && p.Outputs[1].DeviceId == "wasapi-out:{endpoint-1}", "出力先ID");
        check(Math.Abs(p.Outputs[0].MasterGainDb + 3) < 1e-9 && p.Outputs[0].SendOn[0] && !p.Outputs[0].SendOn[1]
              && Math.Abs(p.Outputs[0].SendGainDb[1] + 2) < 1e-9 && p.Outputs[0].SendOn[2], "出力の音量・送り(足りない分は既定)");
        check(p.Outputs[0].Fx.EqOn && p.Outputs[0].Fx.HpfHz == 80 && p.Outputs[0].Fx.LimiterOn && p.Outputs[0].Fx.CeilingDb == -3, "出力FX(同名の項目)");
        check(p.InputNames[0] == "マイク" && p.InputNames[2] == "x", "入力の名前");
        check(p.Effects[0].GateOn && p.Effects[0].GateThresholdDb == -50 && p.Effects[0].ToRecording && p.Effects[0].HpfHz == 100
              && p.Effects[0].Bands[9] == 10, "入力エフェクト(同名の項目)");

        // LokuOn 形式はそのまま、保存は Profiles へ
        var own = new Preset { Name = "own", Format = AudioFormat.Mp3 };
        PresetStore.Save(PresetStore.FolderFor(ini), own);
        var again = PresetStore.LoadAll(PresetStore.FolderFor(ini), out _);
        check(again.Count == 2 && again.Any(x => x.Name == "own" && x.Format == AudioFormat.Mp3), "LokuOn 形式と LokuOnX 形式が同じフォルダで共存");
        check(!ProfileCompat.IsLokuOnX(System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(own, PresetJson.Options)).RootElement), "LokuOn 形式は LokuOnX と判定しない");

        // 取り込み(Import)は X の1件JSONと、LokuOn の書き出しの両方を読める
        var imp = PresetJson.Import(Path.Combine(dir, "Profiles", "x.json"));
        check(imp.Count == 1 && imp[0].Format == AudioFormat.Opus, "Import: LokuOnX の1件JSON");

        // 旧 Presets フォルダ → Profiles へ移す(同名が Profiles にあれば移さない)
        string old = Path.Combine(tmp, "legacy-test");
        Directory.CreateDirectory(Path.Combine(old, "Presets"));
        string oini = Path.Combine(old, "settings.ini");
        File.WriteAllText(Path.Combine(old, "Presets", "a.json"), "{\"Name\":\"a\"}");
        File.WriteAllText(Path.Combine(old, "Presets", "b.json"), "{\"Name\":\"b\"}");
        Directory.CreateDirectory(Path.Combine(old, "Profiles"));
        File.WriteAllText(Path.Combine(old, "Profiles", "b.json"), "{\"Name\":\"bNew\"}");
        int moved = PresetStore.MigrateLegacyFolder(oini);
        check(moved == 1 && File.Exists(Path.Combine(old, "Profiles", "a.json")) && File.ReadAllText(Path.Combine(old, "Profiles", "b.json")).Contains("bNew")
              && File.Exists(Path.Combine(old, "Presets", "b.json")), "旧 Presets の移行(同名は残す)", moved.ToString());
        File.Delete(Path.Combine(old, "Presets", "b.json"));
        PresetStore.MigrateLegacyFolder(oini);
        check(!Directory.Exists(Path.Combine(old, "Presets")), "空になった旧 Presets フォルダを消す");
    }
}
