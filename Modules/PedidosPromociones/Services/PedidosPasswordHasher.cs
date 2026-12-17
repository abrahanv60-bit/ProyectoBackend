using System.Security.Cryptography;
using System.Text;

namespace Backend.Modules.PedidosPromociones.Services;

internal static class PedidosPasswordHasher
{
    private const string Prefix = "PBKDF2";
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 100_000;

    public static string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            KeySize);

        return $"{Prefix}${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public static bool VerifyPassword(string password, string storedHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(storedHash))
            return false;

        if (storedHash.StartsWith($"{Prefix}$", StringComparison.Ordinal))
        {
            var parts = storedHash.Split('$');
            if (parts.Length != 4
                || !int.TryParse(parts[1], out var iterations)
                || iterations <= 0)
            {
                return false;
            }

            try
            {
                var salt = Convert.FromBase64String(parts[2]);
                var expectedHash = Convert.FromBase64String(parts[3]);
                var actualHash = Rfc2898DeriveBytes.Pbkdf2(
                    password,
                    salt,
                    iterations,
                    HashAlgorithmName.SHA256,
                    expectedHash.Length);

                return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        // Compatibilidad con SHA-256 hex (64 caracteres) si algún usuario fue creado externamente así
        if (storedHash.Length == 64 && IsHex(storedHash))
        {
            var shaBytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
            var actualHex = Convert.ToHexString(shaBytes);
            return FixedTimeEqualsString(actualHex, storedHash.ToUpperInvariant());
        }

        // Compatibilidad con contraseñas en texto plano creadas desde UsuariosController en desarrollo
        return FixedTimeEqualsString(password, storedHash);
    }

    private static bool IsHex(string value)
    {
        foreach (var c in value)
        {
            var isHexChar = (c >= '0' && c <= '9')
                || (c >= 'a' && c <= 'f')
                || (c >= 'A' && c <= 'F');
            if (!isHexChar)
                return false;
        }
        return true;
    }

    private static bool FixedTimeEqualsString(string left, string right)
    {
        var leftBytes = Encoding.UTF8.GetBytes(left);
        var rightBytes = Encoding.UTF8.GetBytes(right);
        return CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
    }
}
