using DotnetStudy.Components;
using DotnetStudy.Security;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Antiforgery;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents();




// AuthorizeViewなどで認証状態を参照するために使用します。
builder.Services.AddCascadingAuthenticationState();

builder.Services.AddAuthorization();

builder.Services
    .AddAuthentication(
        CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "__Host-CookieAuthSample.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.Path = "/";

        options.LoginPath = "/login";
        options.AccessDeniedPath = "/forbidden";

        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

// サンプル用のインメモリユーザーストアです。
builder.Services.AddSingleton<DemoUserStore>();




var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
// app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();



app.MapPost("/auth/login", LoginAsync)
    .AllowAnonymous();

app.MapPost("/auth/logout", LogoutAsync)
    .RequireAuthorization();



app.MapRazorComponents<App>();

app.Run();



static async Task<IResult> LoginAsync(
    HttpContext context,
    IAntiforgery antiforgery,
    DemoUserStore users)
{
    // Cookie認証のPOSTなのでCSRF検証を行います。
    if (!await antiforgery.IsRequestValidAsync(context))
    {
        return Results.BadRequest();
    }

    var form = await context.Request.ReadFormAsync(
        context.RequestAborted);

    var userName = form["UserName"].ToString().Trim();
    var password = form["Password"].ToString();

    var rememberMe = string.Equals(
        form["RememberMe"].ToString(),
        "true",
        StringComparison.OrdinalIgnoreCase);

    var returnUrl = NormalizeReturnUrl(
        form["ReturnUrl"].ToString());

    var user = users.Validate(userName, password);

    if (user is null)
    {
        var encodedReturnUrl =
            Uri.EscapeDataString(returnUrl);

        return Results.LocalRedirect(
            $"/login?error=invalid&returnUrl={encodedReturnUrl}");
    }

    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, user.Id),
        new(ClaimTypes.Name, user.UserName),
        new("display_name", user.DisplayName),
        new(ClaimTypes.Role, user.Role)
    };

    var identity = new ClaimsIdentity(
        claims,
        CookieAuthenticationDefaults.AuthenticationScheme);

    var principal = new ClaimsPrincipal(identity);

    var properties = new AuthenticationProperties
    {
        IsPersistent = rememberMe,
        AllowRefresh = true,

        // RememberMeが有効な場合だけ、ブラウザーを閉じた後も保持します。
        ExpiresUtc = rememberMe
            ? DateTimeOffset.UtcNow.AddDays(14)
            : null
    };

    await context.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        principal,
        properties);

    return Results.LocalRedirect(returnUrl);
}

static async Task<IResult> LogoutAsync(
    HttpContext context,
    IAntiforgery antiforgery)
{
    if (!await antiforgery.IsRequestValidAsync(context))
    {
        return Results.BadRequest();
    }

    await context.SignOutAsync(
        CookieAuthenticationDefaults.AuthenticationScheme);

    return Results.LocalRedirect("/");
}

static string NormalizeReturnUrl(string? returnUrl)
{
    if (string.IsNullOrWhiteSpace(returnUrl))
    {
        return "/";
    }

    // 外部サイトへのオープンリダイレクトを防止します。
    if (!returnUrl.StartsWith('/'))
    {
        return "/";
    }

    if (returnUrl.StartsWith("//", StringComparison.Ordinal) ||
        returnUrl.StartsWith("/\\", StringComparison.Ordinal))
    {
        return "/";
    }

    return returnUrl;
}