using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.Extensions.Options;

namespace Mortar.Web.Authentication;

/// <summary>
/// Sign-in for Mortar: a cookie that carries Mortar's own user, Google as the external provider, and the
/// endpoints that set and clear the cookie, which an interactive component cannot do.
/// </summary>
public static class AuthenticationExtensions
{
    /// <summary>
    /// The welcome page, for a visitor who is not signed in. It also answers at <see cref="SignInPath"/>.
    /// </summary>
    public const string WelcomePath = "/";

    public const string SignInPath = "/sign-in";

    /// <summary>
    /// Where a signed-in user starts.
    /// </summary>
    public const string InboxPath = "/inbox";

    private const string GoogleProvider = "google";

    private static readonly ExternalLogin _developmentLogin = new("development", "local", "Local developer", "developer@localhost", null);

    /// <summary>
    /// Adds the cookie, and Google when its client ID and secret are configured. Without them the app still starts,
    /// and only the development sign-in works.
    /// </summary>
    public static void AddMortarAuthentication(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var authentication = builder.Services
            .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "Mortar.Auth";
                options.LoginPath = SignInPath;
                options.AccessDeniedPath = SignInPath;
                options.ReturnUrlParameter = "returnUrl";
                options.ExpireTimeSpan = TimeSpan.FromDays(30);
                options.SlidingExpiration = true;
                options.Events.OnValidatePrincipal = RejectUnknownUserAsync;
            });

        var clientId = builder.Configuration["Authentication:Google:ClientId"];
        var clientSecret = builder.Configuration["Authentication:Google:ClientSecret"];

        if (!string.IsNullOrWhiteSpace(clientId) && !string.IsNullOrWhiteSpace(clientSecret))
        {
            authentication.AddGoogle(options =>
            {
                options.ClientId = clientId;
                options.ClientSecret = clientSecret;
                options.ClaimActions.MapJsonKey(MortarPrincipal.AvatarClaimType, "picture");
                options.Events.OnTicketReceived = ReplaceWithMortarUserAsync;
                options.Events.OnRemoteFailure = context =>
                {
                    context.Response.Redirect($"{SignInPath}?error=failed");
                    context.HandleResponse();

                    return Task.CompletedTask;
                };
            });
        }

        builder.Services.AddAuthorization();
        builder.Services.AddCascadingAuthenticationState();
    }

    /// <summary>
    /// Maps <c>/auth/sign-in</c>, <c>/auth/sign-out</c>, <c>/auth/demo</c> while the demo is on and,
    /// in Development only, <c>/auth/dev-sign-in</c>.
    /// </summary>
    public static void MapAuthenticationEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var group = app.MapGroup("/auth");

        group.MapGet("/sign-in", async (string? returnUrl, IAuthenticationSchemeProvider schemes) =>
        {
            if (await schemes.GetSchemeAsync(GoogleDefaults.AuthenticationScheme) is null)
            {
                return Results.LocalRedirect($"{SignInPath}?error=not-configured");
            }

            var properties = new AuthenticationProperties { RedirectUri = LocalUrlOrInbox(returnUrl), IsPersistent = true };

            return Results.Challenge(properties, [GoogleDefaults.AuthenticationScheme]);
        }).AllowAnonymous();

        group.MapPost("/sign-out", async (HttpContext httpContext, IAntiforgery antiforgery) =>
        {
            if (!await antiforgery.IsRequestValidAsync(httpContext))
            {
                return Results.BadRequest("The sign-out request did not come from Mortar's own page.");
            }

            await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            return Results.LocalRedirect(WelcomePath);
        }).AllowAnonymous();

        if (app.Services.GetRequiredService<IOptions<DemoOptions>>().Value.Enabled)
        {
            // Signs the visitor in as the one demo user, read only, until the browser closes. It creates nothing,
            // so a crawler or a browser that loads the link ahead of a click does no harm.
            group.MapGet("/demo", async (HttpContext httpContext, DemoService demoService, CancellationToken token) =>
            {
                var user = await demoService.GetUserAsync(token);

                if (user is null) return Results.LocalRedirect($"{SignInPath}?error=demo-not-ready");

                await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, MortarPrincipal.Create(user, isReadOnly: true));

                return Results.LocalRedirect(InboxPath);
            }).AllowAnonymous();
        }

        if (app.Environment.IsDevelopment())
        {
            group.MapGet("/dev-sign-in", async (string? returnUrl, HttpContext httpContext, UserService userService, CancellationToken token) =>
            {
                var user = await userService.SignInAsync(_developmentLogin, token);
                var properties = new AuthenticationProperties { IsPersistent = true };
                await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, MortarPrincipal.Create(user), properties);

                return Results.LocalRedirect(LocalUrlOrInbox(returnUrl));
            }).AllowAnonymous();
        }
    }

    /// <summary>
    /// Returns the address when it stays on this site, and the inbox otherwise, so a link cannot send a
    /// freshly signed-in user somewhere else. The welcome page counts as the inbox: it would only send them on.
    /// </summary>
    public static string LocalUrlOrInbox(string? url)
    {
        if (url is not ['/', _, ..]) return InboxPath;
        if (url.StartsWith("//", StringComparison.Ordinal) || url.StartsWith("/\\", StringComparison.Ordinal)) return InboxPath;

        return url;
    }

    // A cookie can outlive its user, when the database was recreated for one: such a visitor is signed out.
    private static async Task RejectUnknownUserAsync(CookieValidatePrincipalContext context)
    {
        var userId = context.Principal?.GetUserId();
        var userService = context.HttpContext.RequestServices.GetRequiredService<UserService>();

        if (userId is null || !await userService.ExistsAsync(userId.Value, context.HttpContext.RequestAborted))
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
    }

    private static async Task ReplaceWithMortarUserAsync(TicketReceivedContext context)
    {
        var principal = context.Principal;
        var providerKey = principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var email = principal?.FindFirstValue(ClaimTypes.Email);

        if (principal is null || string.IsNullOrEmpty(providerKey) || string.IsNullOrEmpty(email))
        {
            context.Fail("Google did not return an id and an email address.");
            return;
        }

        var login = new ExternalLogin(
            GoogleProvider,
            providerKey,
            principal.FindFirstValue(ClaimTypes.Name) ?? email,
            email,
            principal.FindFirstValue(MortarPrincipal.AvatarClaimType));

        var userService = context.HttpContext.RequestServices.GetRequiredService<UserService>();
        var user = await userService.SignInAsync(login, context.HttpContext.RequestAborted);

        context.Principal = MortarPrincipal.Create(user);
    }
}