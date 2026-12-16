using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Mcp;

// "Authorization: Bearer vk_..." başlığını okuyup kullanıcıyı (rolleriyle birlikte) tanıyan doğrulama şeması
public class McpTokenHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string Sema = "McpToken";

    private readonly IMcpTokenService _tokenService;
    private readonly IUserClaimsPrincipalFactory<IdentityUser> _principalFabrikasi;

    public McpTokenHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IMcpTokenService tokenService,
        IUserClaimsPrincipalFactory<IdentityUser> principalFabrikasi)
        : base(options, logger, encoder)
    {
        _tokenService = tokenService;
        _principalFabrikasi = principalFabrikasi;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var baslik = Request.Headers.Authorization.ToString();
        if (!baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var kullanici = await _tokenService.DogrulaAsync(baslik["Bearer ".Length..].Trim());
        if (kullanici == null)
            return AuthenticateResult.Fail("Geçersiz veya iptal edilmiş MCP token'ı.");

        // Identity'nin kendi fabrikası: Id, e-posta ve ROL claim'lerini ekler -> [Authorize(Roles=...)] çalışır
        var asil = await _principalFabrikasi.CreateAsync(kullanici);
        var kimlik = new ClaimsIdentity(asil.Claims, Scheme.Name);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(kimlik), Scheme.Name));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";
        return Task.CompletedTask;
    }
}
