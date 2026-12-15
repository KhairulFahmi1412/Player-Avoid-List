using Microsoft.EntityFrameworkCore;
using PlayerAvoidList.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.HttpOverrides;
using System.Net;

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
