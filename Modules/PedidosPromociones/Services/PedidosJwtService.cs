using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;

namespace Backend.Modules.PedidosPromociones.Services;

public sealed class PedidosAuthUser
{
    private static readonly HashSet<string> AdminRoleNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "ADMIN",
        "ADMINISTRADOR",
        "SUPERADMIN",
        "SUPER_ADMIN",
        "PLATFORM_ADMIN",
        "SOPORTE"
    };

    public long UsuarioId { get; init; }
    public string Email { get; init; } = string.Empty;
    public string NombreCompleto { get; init; } = string.Empty;
    public IReadOnlyList<string> Roles { get; init; } = [];
    public IReadOnlySet<long> EmpresasIds { get; init; } = new HashSet<long>();
    public IReadOnlySet<long> TiendasIds { get; init; } = new HashSet<long>();

    public bool EsAdmin => Roles.Any(r => AdminRoleNames.Contains(r));

    public bool TieneAlgunRol(IEnumerable<string> rolesRequeridos) =>
        rolesRequeridos.Any(req => Roles.Any(r => string.Equals(r, req, StringComparison.OrdinalIgnoreCase)));

    public ClaimsPrincipal ToClaimsPrincipal()
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, UsuarioId.ToString()),
            new(ClaimTypes.Email, Email),
            new(ClaimTypes.Name, NombreCompleto)
        };

        foreach (var role in Roles)
            claims.Add(new Claim(ClaimTypes.Role, role));

        foreach (var empresaId in EmpresasIds)
            claims.Add(new Claim("empresa_id", empresaId.ToString()));

        foreach (var tiendaId in TiendasIds)
            claims.Add(new Claim("tienda_id", tiendaId.ToString()));

        var identity = new ClaimsIdentity(claims, "PedidosBearer");
        return new ClaimsPrincipal(identity);
    }
}

internal static class PedidosJwtService
{
    private const string DefaultSecretKey = "PedidosPromociones_JwtSecret_2026_ClaveSegura_Minimo32Bytes!";
    private const string DefaultIssuer = "Backend.PedidosPromociones";
    private const string DefaultAudience = "Backend.PedidosPromociones";
    private const int DefaultExpirationMinutes = 480;

    private static readonly byte[] EncodedHeader =
        Encoding.UTF8.GetBytes(Base64UrlEncode("""{"alg":"HS256","typ":"JWT"}"""u8));

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static (string Token, DateTime ExpiraEnUtc) GenerarToken(
        IConfiguration? configuration,
        long usuarioId,
        string email,
        string nombreCompleto,
        IEnumerable<string> roles,
        IEnumerable<long> empresasIds,
        IEnumerable<long> tiendasIds)
    {
        var (keyBytes, issuer, audience, expirationMinutes) = LeerOpciones(configuration);
        var ahora = DateTimeOffset.UtcNow;
        var expira = ahora.AddMinutes(expirationMinutes);

        var payload = new JwtPayload
        {
            Sub = usuarioId.ToString(),
            Email = email,
            Name = nombreCompleto,
            Roles = roles.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            EmpresasIds = empresasIds.Distinct().ToList(),
            TiendasIds = tiendasIds.Distinct().ToList(),
            Iss = issuer,
            Aud = audience,
            Iat = ahora.ToUnixTimeSeconds(),
            Exp = expira.ToUnixTimeSeconds()
        };

        var payloadJson = JsonSerializer.SerializeToUtf8Bytes(payload, JsonOptions);
        var headerB64 = Encoding.ASCII.GetString(EncodedHeader);
        var payloadB64 = Base64UrlEncode(payloadJson);
        var signingInput = $"{headerB64}.{payloadB64}";

        using var hmac = new HMACSHA256(keyBytes);
        var signature = hmac.ComputeHash(Encoding.UTF8.GetBytes(signingInput));
        var signatureB64 = Base64UrlEncode(signature);

        return ($"{signingInput}.{signatureB64}", expira.UtcDateTime);
    }

    public static (bool Valido, string? Error, long UsuarioId) ValidarToken(
        IConfiguration? configuration,
        string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return (false, "El token está vacío.", 0);

        var parts = token.Split('.');
        if (parts.Length != 3)
            return (false, "Formato de token JWT inválido.", 0);

        var (keyBytes, issuer, audience, _) = LeerOpciones(configuration);

        try
        {
            var headerBytes = Base64UrlDecode(parts[0]);
            using var headerDoc = JsonDocument.Parse(headerBytes);
            if (!headerDoc.RootElement.TryGetProperty("alg", out var algProp)
                || !string.Equals(algProp.GetString(), "HS256", StringComparison.Ordinal))
            {
                return (false, "Algoritmo JWT no soportado.", 0);
            }

            var signingInput = $"{parts[0]}.{parts[1]}";
            using var hmac = new HMACSHA256(keyBytes);
            var expectedSig = hmac.ComputeHash(Encoding.UTF8.GetBytes(signingInput));
            var actualSig = Base64UrlDecode(parts[2]);

            if (!CryptographicOperations.FixedTimeEquals(actualSig, expectedSig))
                return (false, "Firma del token inválida.", 0);

            var payloadBytes = Base64UrlDecode(parts[1]);
            var payload = JsonSerializer.Deserialize<JwtPayload>(payloadBytes, JsonOptions);
            if (payload is null)
                return (false, "Contenido del token inválido.", 0);

            var ahoraUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (payload.Exp <= ahoraUnix)
                return (false, "El token ha expirado.", 0);

            if (!string.Equals(payload.Iss, issuer, StringComparison.Ordinal)
                || !string.Equals(payload.Aud, audience, StringComparison.Ordinal))
            {
                return (false, "Emisor o audiencia del token inválidos.", 0);
            }

            if (!long.TryParse(payload.Sub, out var usuarioId) || usuarioId <= 0)
                return (false, "Identificador de usuario en el token inválido.", 0);

            return (true, null, usuarioId);
        }
        catch (Exception ex) when (ex is FormatException or JsonException or ArgumentException)
        {
            return (false, "Token JWT malformado.", 0);
        }
    }

    private static (byte[] KeyBytes, string Issuer, string Audience, int ExpirationMinutes) LeerOpciones(
        IConfiguration? configuration)
    {
        var key = configuration?["PedidosPromociones:Jwt:Key"]
            ?? configuration?["Jwt:Key"]
            ?? DefaultSecretKey;

        if (Encoding.UTF8.GetByteCount(key) < 32)
            key = key.PadRight(32, '_');

        var issuer = configuration?["PedidosPromociones:Jwt:Issuer"]
            ?? configuration?["Jwt:Issuer"]
            ?? DefaultIssuer;

        var audience = configuration?["PedidosPromociones:Jwt:Audience"]
            ?? configuration?["Jwt:Audience"]
            ?? DefaultAudience;

        var expStr = configuration?["PedidosPromociones:Jwt:ExpirationMinutes"]
            ?? configuration?["Jwt:ExpirationMinutes"];
        var expMinutes = int.TryParse(expStr, out var parsed) && parsed > 0
            ? parsed
            : DefaultExpirationMinutes;

        return (Encoding.UTF8.GetBytes(key), issuer, audience, expMinutes);
    }

    private static string Base64UrlEncode(ReadOnlySpan<byte> bytes)
    {
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static byte[] Base64UrlDecode(string input)
    {
        var padded = input.Replace('-', '+').Replace('_', '/');
        var mod = padded.Length % 4;
        if (mod == 2) padded += "==";
        else if (mod == 3) padded += "=";
        else if (mod != 0) throw new FormatException("Base64Url inválido.");

        return Convert.FromBase64String(padded);
    }

    private sealed class JwtPayload
    {
        public string Sub { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public List<string> Roles { get; set; } = [];
        public List<long> EmpresasIds { get; set; } = [];
        public List<long> TiendasIds { get; set; } = [];
        public string Iss { get; set; } = string.Empty;
        public string Aud { get; set; } = string.Empty;
        public long Iat { get; set; }
        public long Exp { get; set; }
    }
}
