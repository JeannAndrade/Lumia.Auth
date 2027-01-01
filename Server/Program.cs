using LumiaFoundation.AspNetCore.Commons.Extensions;
using LumiaFoundation.AspNetCore.HealthChecks;
using LumiaFoundation.EFRepository.Extensions;
using LumiaFoundation.Logger.Extensions;
using LumiaFoundation.Logger.LoggerService;
using NLog.Extensions.Logging;
using Persistence.Context;
using Persistence.Extensions;
using Server.Comandos;
using Server.Extensions;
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

#region Saúde
builder.Services
    .AddHealthChecks()
    .AddDbContextHealthCheck<AuthDbContext>("banco-de-autenticacao", tags: [LumiaHealthCheckTags.Ready]);
#endregion

var app = builder.Build();

if (args.Contains(MigrarBanco.Nome))
{
    using var cancelamento = new CancellationTokenSource();
    Console.CancelKeyPress += (_, evento) =>
    {
        evento.Cancel = true;
        cancelamento.Cancel();
    };

    await MigrarBanco.ExecutarAsync(app.Services, cancelamento.Token);
    return;
}

app.UseExceptionHandler("/erro");
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();
app.MapLumiaHealthChecks();

app.Run();
