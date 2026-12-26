using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using PlayerAvoidList.Data;
using PlayerAvoidList.Models;
using PlayerAvoidList.Services;
using System.Net;
using System.Security.Claims;

DotNetEnv.Env.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto |
        ForwardedHeaders.XForwardedHost;

    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

var configConnection = builder.Configuration
    .GetConnectionString("DefaultConnection");

var envConnection = Environment.GetEnvironmentVariable(
    "ConnectionStrings__DefaultConnection");

Console.WriteLine($"Config connection string exists: {!string.IsNullOrEmpty(configConnection)}");
Console.WriteLine($"Environment connection string exists: {!string.IsNullOrEmpty(envConnection)}");
Console.WriteLine($"Config matches environment: {configConnection == envConnection}");
Console.WriteLine($"Config connection string: {configConnection?.Replace("Password=root", "Password=[HIDDEN]")}");

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddHttpClient<SteamService>()
    .RemoveAllLoggers();
builder.Services.AddSingleton<SteamNameSyncService>();

builder.Services.AddHostedService(provider =>
    provider.GetRequiredService<SteamNameSyncService>());

// Authentication configuration
builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
    })
    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddOpenIdConnect(OpenIdConnectDefaults.AuthenticationScheme, options =>
    {
        //options.RequireHttpsMetadata = false;

        options.Authority = builder.Environment.IsDevelopment()
            ? "https://localhost:7227/"
            : "https://sso.kaifahmi.dev/";

        //if (!builder.Environment.IsDevelopment())
        //{
        //    options.MetadataAddress =
        //        "http://sso:8080/.well-known/openid-configuration";
        //}

        options.ClientId = "pal";
        options.ClientSecret = Environment.GetEnvironmentVariable(
            "PAL_OIDC_CLIENT_SECRET");

        options.ResponseType = "code";
        options.UsePkce = true;

        options.SaveTokens = true;

        options.SignedOutCallbackPath = "/signout-callback-oidc";

        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("profile");
        options.Scope.Add("email");

        options.GetClaimsFromUserInfoEndpoint = true;

        //For JIT User Registration
        options.Events.OnTicketReceived = async context =>
        {
            var db = context.HttpContext.RequestServices
                .GetRequiredService<ApplicationDbContext>();

            var principal = context.Principal!;

            // Retrieve SSO identity
            var subject = principal.FindFirst("sub")?.Value
                ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            var issuer = options.Authority!;

            if (string.IsNullOrEmpty(subject))
            {
                throw new Exception("SSO subject claim is missing.");
            }

            // Check whether user already exists in PAL
            var user = await db.PalUsers.FirstOrDefaultAsync(u =>
                u.Issuer == issuer &&
                u.SsoSubject == subject);

            // Register user if this is their first login
            if (user == null)
            {
                user = new PalUser
                {
                    Issuer = issuer,
                    SsoSubject = subject,
                    Email = principal.FindFirst(ClaimTypes.Email)?.Value
                        ?? principal.FindFirst("email")?.Value,
                    DisplayName = principal.FindFirst(ClaimTypes.Name)?.Value
                        ?? principal.FindFirst("name")?.Value
                };

                db.PalUsers.Add(user);

                await db.SaveChangesAsync();
            }

            // Synchronize user information from SSO
            user.Email = principal.FindFirst(ClaimTypes.Email)?.Value
                ?? principal.FindFirst("email")?.Value;

            user.DisplayName = principal.FindFirst(ClaimTypes.Name)?.Value
                ?? principal.FindFirst("name")?.Value;

            await db.SaveChangesAsync();
        };
    });

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();

app.UseForwardedHeaders();

//Line to auto apply migrations when program starts (for old laptop that can't run the command line tools)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<ApplicationDbContext>();

    db.Database.Migrate();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Players}/{action=Index}/{id?}");

app.Run();
