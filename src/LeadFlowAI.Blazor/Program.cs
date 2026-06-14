using System.Security.Claims;
using LeadFlowAI.Blazor.Components;
using LeadFlowAI.Blazor.Services;
using LeadFlowAI.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddLeadFlowInfrastructure(builder.Configuration);
builder.Services.AddSingleton<InternalUserStore>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "LeadFlowAI.Portal";
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/login";
        options.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<PortalAuthenticationMiddleware>();
app.UseAntiforgery();

app.MapPost("/auth/login", async (
    HttpContext context,
    InternalUserStore userStore) =>
{
    var form = await context.Request.ReadFormAsync();
    var userName = form["userName"].ToString();
    var password = form["password"].ToString();
    var returnUrl = NormalizeReturnUrl(form["returnUrl"].ToString());

    if (!userStore.ValidateCredentials(userName, password))
    {
        return Results.Redirect($"/login?error=1&returnUrl={Uri.EscapeDataString(returnUrl)}");
    }

    var claims = new List<Claim>
    {
        new(ClaimTypes.Name, userStore.UserName)
    };

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    var principal = new ClaimsPrincipal(identity);

    await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
    return Results.Redirect(returnUrl);
}).DisableAntiforgery();

app.MapPost("/auth/logout", async (HttpContext context) =>
{
    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/login?loggedOut=1");
}).DisableAntiforgery();

app.MapPost("/auth/change-password", async (
    HttpContext context,
    InternalUserStore userStore) =>
{
    if (context.User.Identity?.IsAuthenticated != true)
    {
        return Results.Redirect("/login?returnUrl=/change-password");
    }

    var form = await context.Request.ReadFormAsync();
    var currentPassword = form["currentPassword"].ToString();
    var newPassword = form["newPassword"].ToString();
    var confirmPassword = form["confirmPassword"].ToString();

    if (string.IsNullOrWhiteSpace(newPassword))
    {
        return Results.Redirect("/change-password?error=empty");
    }

    if (!string.Equals(newPassword, confirmPassword, StringComparison.Ordinal))
    {
        return Results.Redirect("/change-password?error=mismatch");
    }

    if (!userStore.ChangePassword(currentPassword, newPassword))
    {
        return Results.Redirect("/change-password?error=invalid");
    }

    return Results.Redirect("/change-password?success=1");
}).DisableAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

static string NormalizeReturnUrl(string? returnUrl)
{
    return string.IsNullOrWhiteSpace(returnUrl) || !returnUrl.StartsWith("/", StringComparison.Ordinal)
        ? "/"
        : returnUrl;
}

internal sealed class PortalAuthenticationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (IsPublicPath(context.Request.Path)
            || context.User.Identity?.IsAuthenticated == true)
        {
            await next(context);
            return;
        }

        var returnUrl = Uri.EscapeDataString(context.Request.Path + context.Request.QueryString);
        context.Response.Redirect($"/login?returnUrl={returnUrl}");
    }

    private static bool IsPublicPath(PathString path)
    {
        return path.StartsWithSegments("/login")
            || path.StartsWithSegments("/auth/login")
            || path.StartsWithSegments("/_framework")
            || path.StartsWithSegments("/_content")
            || path.StartsWithSegments("/css")
            || path.StartsWithSegments("/lib")
            || path.StartsWithSegments("/favicon.png");
    }
}
