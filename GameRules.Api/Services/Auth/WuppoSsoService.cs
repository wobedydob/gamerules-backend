using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;

namespace GameRules.Api.Services.Auth;

/// <summary>
/// Verifieert het gedeelde wuppo.dev SSO-cookie (RS256 JWT) tegen de publieke
/// sleutel(s) uit hello.wuppo.dev/.well-known/jwks.json. Geen gedeeld geheim —
/// alleen de publieke sleutel, opgehaald via JWKS en 1u gecachet.
/// </summary>
public interface IWuppoSsoService
{
    Task<(string Email, string Name)?> ValidateAsync(string? token);
}

public class WuppoSsoService : IWuppoSsoService
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly string _jwksUrl;
    private readonly string _issuer;

    private static IList<SecurityKey>? _keys;
    private static DateTime _fetchedAtUtc;
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static readonly TimeSpan Ttl = TimeSpan.FromHours(1);

    public WuppoSsoService(IHttpClientFactory httpFactory, IConfiguration config)
    {
        _httpFactory = httpFactory;
        _jwksUrl = config["WuppoSso:JwksUrl"] ?? "https://hello.wuppo.dev/.well-known/jwks.json";
        _issuer = config["WuppoSso:Issuer"] ?? "hello.wuppo.dev";
    }

    public async Task<(string Email, string Name)?> ValidateAsync(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };

        // Twee pogingen: bij een onbekende kid (sleutelrotatie) de JWKS vernieuwen.
        for (var attempt = 0; attempt < 2; attempt++)
        {
            IList<SecurityKey> keys;
            try
            {
                keys = await GetKeysAsync(forceRefresh: attempt == 1);
            }
            catch
            {
                return null; // JWKS onbereikbaar
            }

            var parameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = _issuer,
                ValidateAudience = false,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKeys = keys,
                ValidAlgorithms = new[] { SecurityAlgorithms.RsaSha256 }, // enkel RS256
                ClockSkew = TimeSpan.FromSeconds(30),
            };

            try
            {
                var principal = handler.ValidateToken(token, parameters, out _);
                var email = principal.FindFirst("email")?.Value?.Trim().ToLowerInvariant() ?? string.Empty;
                var name = principal.FindFirst("name")?.Value?.Trim() ?? string.Empty;
                return string.IsNullOrWhiteSpace(email) ? null : (email, name);
            }
            catch (SecurityTokenSignatureKeyNotFoundException)
            {
                continue; // kid niet gevonden → vernieuw en probeer opnieuw
            }
            catch
            {
                return null; // ongeldige handtekening / verlopen / verkeerd alg
            }
        }

        return null;
    }

    private async Task<IList<SecurityKey>> GetKeysAsync(bool forceRefresh)
    {
        if (!forceRefresh && _keys is not null && DateTime.UtcNow - _fetchedAtUtc < Ttl)
            return _keys;

        await Gate.WaitAsync();
        try
        {
            if (!forceRefresh && _keys is not null && DateTime.UtcNow - _fetchedAtUtc < Ttl)
                return _keys;

            var client = _httpFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(3);
            var json = await client.GetStringAsync(_jwksUrl);
            var jwks = new JsonWebKeySet(json);
            _keys = jwks.GetSigningKeys();
            _fetchedAtUtc = DateTime.UtcNow;
            return _keys;
        }
        finally
        {
            Gate.Release();
        }
    }
}
