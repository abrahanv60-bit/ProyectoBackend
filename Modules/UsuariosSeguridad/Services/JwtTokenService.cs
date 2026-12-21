using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace Backend.Modules.UsuariosSeguridad.Services;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    [MinLength(32, ErrorMessage = "Jwt:Key debe tener al menos 32 caracteres.")]
    public string Key { get; set; } = string.Empty;

    [Required]
    public string Issuer { get; set; } = string.Empty;

    [Required]
    public string Audience { get; set; } = string.Empty;

    [Range(1, 43200)]
    public int ExpirationMinutes { get; set; } = 480;
}

public sealed class AuthUser
{
    private static readonly HashSet<string> PlatformAdminRoleNames = new(StringComparer.OrdinalIgnoreCase)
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

    /// <summary>Roles asignados exclusivamente con ámbito PLATAFORMA.</summary>
    public IReadOnlyList<string> RolesPlataforma { get; init; } = [];

    /// <summary>Roles asignados exclusivamente con ámbito EMPRESA en empresas activas.</summary>
    public IReadOnlyList<string> RolesEmpresa { get; init; } = [];

    public IReadOnlySet<long> EmpresasIds { get; init; } = new HashSet<long>();
    public IReadOnlySet<long> TiendasIds { get; init; } = new HashSet<long>();

    /// <summary>Solo un rol de ámbito PLATAFORMA otorga privilegios administrativos globales.</summary>
    public bool EsAdminPlataforma => RolesPlataforma.Any(r => PlatformAdminRoleNames.Contains(r));

    public bool EsVendedor => EmpresasIds.Count > 0;

    public bool TieneAlgunRolPlataforma(IEnumerable<string> rolesRequeridos) =>
        rolesRequeridos.Any(req => RolesPlataforma.Any(r => string.Equals(r, req, StringComparison.OrdinalIgnoreCase)));

    public bool PuedeGestionarEmpresa(long empresaId) =>
        EsAdminPlataforma || EmpresasIds.Contains(empresaId);

    public bool PuedeGestionarTienda(long tiendaId) =>
        EsAdminPlataforma || TiendasIds.Contains(tiendaId);

    public ClaimsPrincipal ToClaimsPrincipal()
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, UsuarioId.ToString()),
            new(ClaimTypes.Email, Email),
            new(ClaimTypes.Name, NombreCompleto)
        };

        foreach (var role in RolesPlataforma)
            claims.Add(new Claim(ClaimTypes.Role, role));

        foreach (var companyRole in RolesEmpresa)
            claims.Add(new Claim("rol_empresa", companyRole));

        foreach (var empresaId in EmpresasIds)
            claims.Add(new Claim("empresa_id", empresaId.ToString()));

        foreach (var tiendaId in TiendasIds)
            claims.Add(new Claim("tienda_id", tiendaId.ToString()));

        var identity = new ClaimsIdentity(claims, "AppBearer");
        return new ClaimsPrincipal(identity);
    }
}

public sealed class JwtTokenService
{
    private static readonly string HeaderB64 =
        Base64UrlEncode("""{"alg":"HS256","typ":"JWT"}"""u8);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly byte[] _keyBytes;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly int _expirationMinutes;

    public JwtTokenService(IOptions<JwtOptions> options)
    {
        var opts = options.Value;
        if (string.IsNullOrWhiteSpace(opts.Key) || Encoding.UTF8.GetByteCount(opts.Key) < 32)
            throw new InvalidOperationException("La configuración 'Jwt:Key' es obligatoria y debe tener al menos 32 bytes.");

        if (string.IsNullOrWhiteSpace(opts.Issuer) || string.IsNullOrWhiteSpace(opts.Audience))
            throw new InvalidOperationException("Las configuraciones 'Jwt:Issuer' y 'Jwt:Audience' son obligatorias.");

        _keyBytes = Encoding.UTF8.GetBytes(opts.Key);
        _issuer = opts.Issuer;
        _audience = opts.Audience;
        _expirationMinutes = opts.ExpirationMinutes > 0 ? opts.ExpirationMinutes : 480;
    }

    public (string Token, DateTime ExpiraEnUtc) GenerarToken(
        long usuarioId,
        string email,
        string nombreCompleto,
        IEnumerable<string> rolesPlataforma,
        IEnumerable<string> rolesEmpresa,
        IEnumerable<long> empresasIds,
        IEnumerable<long> tiendasIds)
    {
        var ahora = DateTimeOffset.UtcNow;
        var expira = ahora.AddMinutes(_expirationMinutes);

        var payload = new JwtPayload
        {
            Sub = usuarioId.ToString(),
            Email = email,
            Name = nombreCompleto,
            RolesPlataforma = rolesPlataforma.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            RolesEmpresa = rolesEmpresa.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            EmpresasIds = empresasIds.Distinct().ToList(),
            TiendasIds = tiendasIds.Distinct().ToList(),
            Iss = _issuer,
            Aud = _audience,
            Iat = ahora.ToUnixTimeSeconds(),
            Exp = expira.ToUnixTimeSeconds()
        };

        var payloadJson = JsonSerializer.SerializeToUtf8Bytes(payload, JsonOptions);
        var payloadB64 = Base64UrlEncode(payloadJson);
        var signingInput = $"{HeaderB64}.{payloadB64}";

        using var hmac = new HMACSHA256(_keyBytes);
        var signature = hmac.ComputeHash(Encoding.UTF8.GetBytes(signingInput));
        var signatureB64 = Base64UrlEncode(signature);

        return ($"{signingInput}.{signatureB64}", expira.UtcDateTime);
    }

    public (bool Valido, string? Error, long UsuarioId) ValidarToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return (false, "El token está vacío.", 0);

        var parts = token.Split('.');
        if (parts.Length != 3)
            return (false, "Formato de token JWT inválido.", 0);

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
            using var hmac = new HMACSHA256(_keyBytes);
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

            if (!string.Equals(payload.Iss, _issuer, StringComparison.Ordinal)
                || !string.Equals(payload.Aud, _audience, StringComparison.Ordinal))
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

    private static string Base64UrlEncode(ReadOnlySpan<byte> bytes) =>
        Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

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
        public List<string> RolesPlataforma { get; set; } = [];
        public List<string> RolesEmpresa { get; set; } = [];
        public List<long> EmpresasIds { get; set; } = [];
        public List<long> TiendasIds { get; set; } = [];
        public string Iss { get; set; } = string.Empty;
        public string Aud { get; set; } = string.Empty;
        public long Iat { get; set; }
        public long Exp { get; set; }
    }
}
