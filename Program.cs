using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using EduControl.Server.Controllers;
using EduControl.Server.Models;
using EduControl.Server.Repositories;
using EduControl.Server.Services;
using EduControl.Server.Validations;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.HttpOverrides;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
});
builder.Services.AddOpenApi();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("A conexão DefaultConnection não foi configurada.");
builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));
builder.Services.AddSingleton<Database>();
builder.Services.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddSingleton<IXmlRepository, PostgresDataProtectionKeyRepository>();
builder.Services.AddOptions<KeyManagementOptions>()
    .Configure<IXmlRepository>((options, repository) => options.XmlRepository = repository);
builder.Services.AddDataProtection().SetApplicationName("EduControl.Server");

builder.Services.AddScoped<UsuarioRepository>();
builder.Services.AddScoped<TurmaRepository>();
builder.Services.AddScoped<AlunoRepository>();
builder.Services.AddScoped<AtividadeRepository>();
builder.Services.AddScoped<LancamentoRepository>();
builder.Services.AddScoped<RecuperacaoRepository>();
builder.Services.AddScoped<NotificacaoRepository>();
builder.Services.AddScoped<AuditoriaRepository>();
builder.Services.AddScoped<SolicitacaoSuporteRepository>();

builder.Services.AddScoped<AccessService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<UsuarioService>();
builder.Services.AddScoped<TurmaService>();
builder.Services.AddScoped<AlunoService>();
builder.Services.AddScoped<AtividadeService>();
builder.Services.AddScoped<LancamentoService>();
builder.Services.AddScoped<RecuperacaoService>();
builder.Services.AddScoped<SolicitacaoSuporteService>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "educontrol.session";
        options.Cookie.HttpOnly = true;
        options.Cookie.IsEssential = true;
        options.Cookie.SameSite = SameSiteMode.None;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromDays(30);
        options.Cookie.MaxAge = TimeSpan.FromDays(30);
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;

            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;

            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Director", policy => policy.RequireRole(CargoUsuario.Diretor.ToString()));

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
    policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
builder.Services.AddRateLimiter(options => options.AddPolicy("login", context =>
    RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        })));

var app = builder.Build();
await app.Services.GetRequiredService<Database>().MigrateAsync();
app.UseForwardedHeaders();
app.UseMiddleware<ApiExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHttpsRedirection();
}
app.UseCors("Frontend");
app.UseRateLimiter();
app.UseMiddleware<CsrfProtectionMiddleware>();
app.UseCookiePolicy(new CookiePolicyOptions
{
    MinimumSameSitePolicy = SameSiteMode.None,
    Secure = CookieSecurePolicy.SameAsRequest,
    OnAppendCookie = context =>
    {
        if (context.CookieOptions.Secure &&
            !context.CookieOptions.Extensions.Contains("Partitioned"))
        {
            context.CookieOptions.Extensions.Add("Partitioned");
        }
    }
});
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "EduControl.Server" }))
    .AllowAnonymous().WithTags("Sistema");
app.MapAuthEndpoints();
app.MapUsuarioEndpoints();
app.MapTurmaEndpoints();
app.MapAlunoEndpoints();
app.MapAtividadeEndpoints();
app.MapLancamentoEndpoints();
app.MapRecuperacaoEndpoints();
app.MapNotificacaoEndpoints();
app.MapSolicitacaoSuporteEndpoints();

await app.RunAsync();

public partial class Program;
