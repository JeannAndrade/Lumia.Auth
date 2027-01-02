using LumiaFoundation.AspNetCore.Commons.Extensions;
using LumiaFoundation.AspNetCore.HealthChecks;
using LumiaFoundation.EFRepository.Extensions;
using LumiaFoundation.Logger.Extensions;
using LumiaFoundation.Logger.LoggerService;
using NLog.Extensions.Logging;
using Persistence.Context;
using Persistence.Extensions;
using Server.Extensions;
using Server.OpenId;
using Server.Seguranca;

var builder = WebApplication.CreateBuilder(args);

#region Persistência
builder.Services.AddPersistence(builder.Configuration);
#endregion

#region Logs
LoggerManager.LoadConfigurationFromFile(
    Path.Combine(builder.Environment.ContentRootPath, "nlog.config"));
builder.Services.ConfigureLoggerService();
builder.Logging.ClearProviders();
builder.Logging.AddNLog();
#endregion

#region Contas
builder.Services.AdicionarContas();
builder.Services.AdicionarLimiteDeTentativas();
builder.Services.AddRazorPages();
#endregion

#region OpenID Connect
builder.AdicionarOpenId();
builder.AdicionarProxyReverso();
#endregion

#region Saúde
builder.Services
    .AddHealthChecks()
    .AddDbContextHealthCheck<AuthDbContext>("banco-de-autenticacao", tags: [LumiaHealthCheckTags.Ready]);
#endregion

var app = builder.Build();

// Precisa vir antes de tudo: define o IP e o esquema vistos pelo restante do pipeline.
app.UsarProxyReverso();
app.UseExceptionHandler("/erro");
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();
app.MapearOpenId();
app.MapLumiaHealthChecks();

app.Run();
