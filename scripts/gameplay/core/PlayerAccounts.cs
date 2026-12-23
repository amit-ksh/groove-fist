using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace GrooveFist.Gameplay.Core;

/// <summary>One registered player: a display name and a salted PBKDF2-SHA256 hash of the password (never the password).</summary>
public sealed record PlayerAccount(string Name, string Salt, string Hash, int Iterations);

public enum RegisterResult
{
    Created,
    InvalidName,
    InvalidPassword,
    NameTaken,
    /// <summary>The save file could not be written, so the name was not claimed.</summary>
    SaveFailed
}

/// <summary>
/// Arcade-cabinet accounts (BUILD_PLAN Step 34), kept in the local save: a name is claimed by the first player who
/// sets a password for it. Names compare case-insensitively, so "Amit" and "AMIT" are the same player.
/// </summary>
public sealed class PlayerAccounts
{
    public const int MinPasswordLength = 4;
    public const int MaxPasswordLength = 32;
    public const int Iterations = 100_000;
    private const int SaltBytes = 16;
    private const int HashBytes = 32;

    private readonly Dictionary<string, PlayerAccount> _accounts = new(StringComparer.OrdinalIgnoreCase);

    public PlayerAccounts(IEnumerable<PlayerAccount>? accounts = null)
    {
        foreach (var account in accounts ?? Array.Empty<PlayerAccount>())
        {
            if (NormalizeName(account.Name) is { } name && IsWellFormed(account))
            {
                _accounts.TryAdd(name, account with { Name = name });
            }
        }
    }

    public IReadOnlyCollection<PlayerAccount> All => _accounts.Values.ToArray();

    /// <summary>The trimmed name if it is 3 to 10 characters (the leaderboard's rule), otherwise null.</summary>
    public static string? NormalizeName(string? name) => name?.Trim() is { Length: >= 3 and <= 10 } trimmed ? trimmed : null;

    public static bool IsValidPassword(string? password) =>
        password is { Length: >= MinPasswordLength and <= MaxPasswordLength };

    /// <summary>The registered display name for <paramref name="name"/> (its original casing), or null.</summary>
    public string? Find(string? name) =>
        NormalizeName(name) is { } key && _accounts.TryGetValue(key, out var account) ? account.Name : null;

    public RegisterResult Register(string? name, string? password)
    {
        if (NormalizeName(name) is not { } key)
        {
            return RegisterResult.InvalidName;
        }

        if (!IsValidPassword(password))
        {
            return RegisterResult.InvalidPassword;
        }

        if (_accounts.ContainsKey(key))
        {
            return RegisterResult.NameTaken;
        }

        var salt = RandomNumberGenerator.GetBytes(SaltBytes);
        _accounts[key] = new PlayerAccount(key, Convert.ToBase64String(salt), Convert.ToBase64String(Derive(password!, salt, Iterations)), Iterations);
        return RegisterResult.Created;
    }

    public bool Verify(string? name, string? password)
    {
        if (NormalizeName(name) is not { } key || password is null || !_accounts.TryGetValue(key, out var account))
        {
            return false;
        }

        var expected = Convert.FromBase64String(account.Hash);
        var actual = Derive(password, Convert.FromBase64String(account.Salt), account.Iterations);
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }

    private static byte[] Derive(string password, byte[] salt, int iterations) =>
        Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, iterations, HashAlgorithmName.SHA256, HashBytes);

    /// <summary>Drops damaged records from a hand-edited save instead of failing every login.</summary>
    private static bool IsWellFormed(PlayerAccount account)
    {
        try
        {
            return account.Iterations is >= 1_000 and <= 10_000_000 &&
                   Convert.FromBase64String(account.Salt).Length >= 8 &&
                   Convert.FromBase64String(account.Hash).Length == HashBytes;
        }
        catch (Exception error) when (error is FormatException or ArgumentNullException)
        {
            return false;
        }
    }
}
