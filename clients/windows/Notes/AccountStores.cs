using System.Security.Cryptography;
using System.Text;

namespace Notes;

// The lookup hint only selects a directory. Rust checks the authenticated owner.
internal static class AccountStores
{
    private static string Profiles => Path.Combine(App.BaseDirectoryForNotes(), "profiles");

    private static string Hint(string server, string email)
    {
        var endpoint = new Uri(server.Trim(), UriKind.Absolute).AbsoluteUri.TrimEnd('/');
        return Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes(endpoint + "\n" + email.Trim().ToLowerInvariant())));
    }

    private static string Resolve(string id)
    {
        if (id == "original") return App.BaseDirectoryForNotes();
        if (id.Length != 64 || !id.All(Uri.IsHexDigit))
            throw new InvalidDataException("Mã kho không hợp lệ.");
        return Path.Combine(Profiles, id);
    }

    internal static string Active()
    {
        var path = Path.Combine(Profiles, "active");
        return Resolve(File.Exists(path) ? File.ReadAllText(path) : "original");
    }

    internal static string Select(SyncStatusDto? current, string server, string email)
    {
        if (current is null) throw new InvalidOperationException("Chưa đọc được chủ kho.");
        if (current.UserId.Length == 0) return Active();
        var prior = Hint(current.ServerUrl, current.Email);
        var next = Hint(server, email);
        if (prior == next) return Active();
        Directory.CreateDirectory(Profiles);
        var original = Path.Combine(Profiles, "original");
        if (Active() == App.BaseDirectoryForNotes()) File.WriteAllText(original, prior);
        return Resolve(File.Exists(original) && File.ReadAllText(original) == next ? "original" : next);
    }

    internal static void Activate(string root)
    {
        var id = root == App.BaseDirectoryForNotes() ? "original" : Path.GetFileName(root);
        if (Resolve(id) != root) throw new InvalidDataException("Đường dẫn kho không hợp lệ.");
        var temp = Path.Combine(Profiles, Guid.NewGuid().ToString("N"));
        File.WriteAllText(temp, id);
        File.Move(temp, Path.Combine(Profiles, "active"), true);
    }
}
