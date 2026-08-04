using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Primitives;
using DotnetStudy.Components.Account.Pages;
using DotnetStudy.Security;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Microsoft.AspNetCore.Routing;

internal static class IdentityComponentsEndpointRouteBuilderExtensions
{
    // These endpoints are required by the Identity Razor components defined in the /Components/Account/Pages directory of this project.
    public static IEndpointConventionBuilder MapAdditionalIdentityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var accountGroup = endpoints.MapGroup("/Account");

        accountGroup.MapPost("/LoginEx", LoginAsync)
            .AllowAnonymous();

        accountGroup.MapPost("/Logout", LogoutAsync)
            .RequireAuthorization();

        return accountGroup;
    }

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
                $"/Account/Login?error=invalid&returnUrl={encodedReturnUrl}");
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
}
