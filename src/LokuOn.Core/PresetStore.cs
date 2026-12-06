using System.Text.Json;

namespace LokuOn.Core;

/// <summary>
/// プリセットを「Profiles\名前.json」で保存・読み込みする。exe と同じ場所の Profiles フォルダに置く(姉妹アプリ LokuOnX と同じ名前)。
/// 利用者がファイルをコピーして共有したり、削除したりできる。LokuOnX 形式のJSONも読める(ProfileCompat)。
/// 旧版の Presets フォルダは、起動時に Profiles へ移す(MigrateLegacyFolder)。
/// </summary>
public static class PresetStore
{
    public const string FolderName = "Profiles";
    public const string LegacyFolderName = "Presets";

    public static string FolderFor(string settingsPath)
        => Path.Combine(Path.GetDirectoryName(Path.GetFullPath(settingsPath)) ?? ".", FolderName);

    /// <summary>旧版の保存先(Presets)。</summary>
    public static string LegacyFolderFor(string settingsPath)
        => Path.Combine(Path.GetDirectoryName(Path.GetFullPath(settingsPath)) ?? ".", LegacyFolderName);

    /// <summary>
    /// 旧版の Presets フォルダの *.json を Profiles へ移す(同名が Profiles にあれば移さず残す)。空になったら Presets を消す。
    /// 失敗しても起動は続ける。移した件数を返す。
    /// </summary>
    public static int MigrateLegacyFolder(string settingsPath)
    {
        string legacy = LegacyFolderFor(settingsPath), dest = FolderFor(settingsPath);
        int moved = 0;
        try
        {
            if (!Directory.Exists(legacy)) return 0;
            foreach (var f in Directory.GetFiles(legacy, "*.json"))
            {
                string to = Path.Combine(dest, Path.GetFileName(f));
                if (File.Exists(to)) continue;
                Directory.CreateDirectory(dest);
                File.Move(f, to);
                moved++;
            }
            if (Directory.GetFileSystemEntries(legacy).Length == 0) Directory.Delete(legacy);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* 移せなくても、旧フォルダは残るだけ */ }
        return moved;
    }

    public static string FileFor(string folder, string name)
        => Path.Combine(folder, NameTemplate.Sanitize(name) + ".json");

    /// <summary>フォルダ内の *.json を全部読む。名前はファイル名から決める。読めないファイルは飛ばす。</summary>
    public static List<Preset> LoadAll(string folder, out List<string> problems)
    {
        problems = new List<string>();
        var list = new List<Preset>();
        if (!Directory.Exists(folder)) return list;
        foreach (var f in Directory.GetFiles(folder, "*.json").OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(f, System.Text.Encoding.UTF8));
                string name = Path.GetFileNameWithoutExtension(f);
                // LokuOnX 形式なら変換(元のファイルは書き換えない)。LokuOn 形式はそのまま読む
                var p = ProfileCompat.IsLokuOnX(doc.RootElement)
                    ? ProfileCompat.FromLokuOnX(doc.RootElement, name)
                    : doc.RootElement.Deserialize<Preset>(PresetJson.Options);
                if (p == null) throw new InvalidDataException(Loc.Get("eng.30"));
                p.Name = name;
                p.Normalize();
                list.Add(p);
            }
            catch (Exception ex)
            {
                problems.Add(Path.GetFileName(f) + ": " + ex.Message);
            }
        }
        return list;
    }

    public static void Save(string folder, Preset p)
    {
        Directory.CreateDirectory(folder);
        string path = FileFor(folder, p.Name);
        string tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(p, PresetJson.Options), new System.Text.UTF8Encoding(false));
        File.Move(tmp, path, true);
    }

    public static void Delete(string folder, string name)
    {
        string path = FileFor(folder, name);
        if (File.Exists(path)) File.Delete(path);
    }
}
