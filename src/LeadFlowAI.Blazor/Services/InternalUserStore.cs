using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace LeadFlowAI.Blazor.Services;

public sealed class InternalUserStore
{
    private readonly object _lock = new();
    private readonly string _seedPassword;
    private readonly string _storePath;
    private string _passwordHash;

    public InternalUserStore(IWebHostEnvironment environment, IConfiguration configuration)
    {
        UserName = configuration["PortalAuth:UserName"] ?? "Admin";
        _seedPassword = configuration["PortalAuth:SeedPassword"] ?? "ChangeMe123!";
        _storePath = Path.Combine(environment.ContentRootPath, "App_Data", "internal-user.json");
        _passwordHash = LoadPasswordHash();
    }

    public string UserName { get; }

    public bool ValidateCredentials(string userName, string password)
    {
        lock (_lock)
        {
            return string.Equals(userName, UserName, StringComparison.OrdinalIgnoreCase)
                && string.Equals(HashPassword(password), _passwordHash, StringComparison.Ordinal);
        }
    }

    public bool ChangePassword(string currentPassword, string newPassword)
    {
        lock (_lock)
        {
            if (!string.Equals(HashPassword(currentPassword), _passwordHash, StringComparison.Ordinal))
            {
                return false;
            }

            _passwordHash = HashPassword(newPassword);
            SavePasswordHash();
            return true;
        }
    }

    private string LoadPasswordHash()
    {
        if (!File.Exists(_storePath))
        {
            var seededHash = HashPassword(_seedPassword);
            Directory.CreateDirectory(Path.GetDirectoryName(_storePath)!);
            File.WriteAllText(_storePath, JsonSerializer.Serialize(new UserStoreFile(seededHash)));
            return seededHash;
        }

        var content = File.ReadAllText(_storePath);
        var store = JsonSerializer.Deserialize<UserStoreFile>(content);
        return string.IsNullOrWhiteSpace(store?.PasswordHash)
            ? HashPassword(_seedPassword)
            : store.PasswordHash;
    }

    private void SavePasswordHash()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_storePath)!);
        File.WriteAllText(_storePath, JsonSerializer.Serialize(new UserStoreFile(_passwordHash)));
    }

    private static string HashPassword(string password)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(password);
        return Convert.ToBase64String(SHA256.HashData(bytes));
    }

    private sealed record UserStoreFile(string PasswordHash);
}
