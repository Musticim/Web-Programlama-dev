using System.Net.Http.Headers;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetKlinik.Models;

namespace VetKlinik.Identity;

// MCP Inspector ve API istekleri için Basic Auth (email:şifre) doğrulaması
public class McpBasicAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IUserClaimsPrincipalFactory<ApplicationUser> _claimsFactory;

    public McpBasicAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        UserManager<ApplicationUser> userManager,
        IUserClaimsPrincipalFactory<ApplicationUser> claimsFactory)
        : base(options, logger, encoder)
    {
        _userManager = userManager;
        _claimsFactory = claimsFactory;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var headerValues))
        {
            return AuthenticateResult.NoResult();
        }

        if (!AuthenticationHeaderValue.TryParse(headerValues.ToString(), out var header) ||
            !string.Equals(header.Scheme, "Basic", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(header.Parameter))
        {
            return AuthenticateResult.NoResult();
        }

        string decoded;
        try
        {
            var bytes = Convert.FromBase64String(header.Parameter);
            decoded = Encoding.UTF8.GetString(bytes);
        }
        catch
        {
            return AuthenticateResult.Fail("Geçersiz kimlik bilgisi biçimi.");
        }

        var ayirici = decoded.IndexOf(':');
        if (ayirici <= 0)
        {
            return AuthenticateResult.Fail("Geçersiz kimlik bilgisi biçimi.");
        }

        var email = decoded[..ayirici].Trim();
        var sifre = decoded[(ayirici + 1)..];

        var kullanici = await _userManager.FindByEmailAsync(email);
        if (kullanici == null || !await _userManager.CheckPasswordAsync(kullanici, sifre))
        {
            return AuthenticateResult.Fail("E-posta veya şifre hatalı.");
        }

        var principal = await _claimsFactory.CreateAsync(kullanici);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);
        return AuthenticateResult.Success(ticket);
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Basic realm=\"VetKlinik MCP\", charset=\"UTF-8\"";
        return Task.CompletedTask;
    }
}
