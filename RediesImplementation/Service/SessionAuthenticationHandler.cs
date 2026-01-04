using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace RediesImplementation.Service
{
  public class SessionAuthenticationHandler
    : AuthenticationHandler<AuthenticationSchemeOptions>
  {
    private readonly Redies_Service _redisService;

    public SessionAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        ISystemClock clock,
        Redies_Service redisService)
        : base(options, logger, encoder, clock)
    {
      _redisService = redisService;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
      if (!Request.Headers.ContainsKey("Authorization"))
        return AuthenticateResult.NoResult();

      var header = Request.Headers["Authorization"].ToString();

      if (!header.StartsWith("Session "))
        return AuthenticateResult.Fail("Invalid scheme");

      var sessionId = header.Substring("Session ".Length);

      var userId = await _redisService.GetSessionUserAsync(sessionId);

      if (userId == null)
        return AuthenticateResult.Fail("Invalid or expired session");

      var claims = new[]
      {
            new Claim(ClaimTypes.NameIdentifier, userId)
        };

      var identity = new ClaimsIdentity(claims, Scheme.Name);
      var principal = new ClaimsPrincipal(identity);
      var ticket = new AuthenticationTicket(principal, Scheme.Name);

      return AuthenticateResult.Success(ticket);
    }
  }
}
