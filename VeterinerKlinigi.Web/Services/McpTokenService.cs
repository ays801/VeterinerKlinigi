using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;

namespace VeterinerKlinigi.Web.Services;

public record McpTokenBilgisi(string Onek, DateTime OlusturmaTarihi);

// Her kullanıcının MCP istemcisine (Claude Desktop, VS Code, MCP Inspector) verdiği kişisel erişim anahtarı.
// Token'ın kendisi saklanmaz; sadece SHA-256 özeti Identity'nin AspNetUserTokens tablosunda tutulur
// (ayrı tablo/migration gerekmez). Kullanıcı token'ı sadece oluşturduğu anda bir kez görür.
public interface IMcpTokenService
{
    Task<string> YeniTokenOlusturAsync(IdentityUser kullanici);
    Task IptalEtAsync(IdentityUser kullanici);
    Task<McpTokenBilgisi?> BilgiGetirAsync(IdentityUser kullanici);
    Task<IdentityUser?> DogrulaAsync(string token);
}

public class McpTokenService : IMcpTokenService
{
    private const string Saglayici = "VeterinerMcp";
    private const string HashAdi = "AnahtarHash";
    private const string OnekAdi = "Onek";
    private const string TarihAdi = "Olusturma";
    private const string TokenOnEki = "vk_";

    private readonly UserManager<IdentityUser> _userManager;
    private readonly ApplicationDbContext _db;

    public McpTokenService(UserManager<IdentityUser> userManager, ApplicationDbContext db)
    {
        _userManager = userManager;
        _db = db;
    }

    public async Task<string> YeniTokenOlusturAsync(IdentityUser kullanici)
    {
        // 32 bayt kriptografik rastgele değer -> tahmin edilemez
        var token = TokenOnEki + WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

        // Eski token varsa üzerine yazılır (eski token geçersiz olur)
        await _userManager.SetAuthenticationTokenAsync(kullanici, Saglayici, HashAdi, Ozet(token));
        await _userManager.SetAuthenticationTokenAsync(kullanici, Saglayici, OnekAdi, token[..10]);
        await _userManager.SetAuthenticationTokenAsync(kullanici, Saglayici, TarihAdi, DateTime.Now.ToString("o", CultureInfo.InvariantCulture));
        return token;
    }

    public async Task IptalEtAsync(IdentityUser kullanici)
    {
        await _userManager.RemoveAuthenticationTokenAsync(kullanici, Saglayici, HashAdi);
        await _userManager.RemoveAuthenticationTokenAsync(kullanici, Saglayici, OnekAdi);
        await _userManager.RemoveAuthenticationTokenAsync(kullanici, Saglayici, TarihAdi);
    }

    public async Task<McpTokenBilgisi?> BilgiGetirAsync(IdentityUser kullanici)
    {
        var onek = await _userManager.GetAuthenticationTokenAsync(kullanici, Saglayici, OnekAdi);
        if (onek == null) return null;
        var tarih = await _userManager.GetAuthenticationTokenAsync(kullanici, Saglayici, TarihAdi);
        return new McpTokenBilgisi(onek, DateTime.TryParse(tarih, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var t) ? t : DateTime.MinValue);
    }

    public async Task<IdentityUser?> DogrulaAsync(string token)
    {
        if (string.IsNullOrWhiteSpace(token) || !token.StartsWith(TokenOnEki)) return null;

        var ozet = Ozet(token.Trim());
        var kayit = await _db.UserTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.LoginProvider == Saglayici && t.Name == HashAdi && t.Value == ozet);

        return kayit == null ? null : await _userManager.FindByIdAsync(kayit.UserId);
    }

    private static string Ozet(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
