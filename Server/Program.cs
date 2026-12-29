using LumiaFoundation.AspNetCore.Commons.Extensions;
using LumiaFoundation.AspNetCore.HealthChecks;
using LumiaFoundation.EFRepository.Extensions;
using LumiaFoundation.Logger.Extensions;
using LumiaFoundation.Logger.LoggerService;
using NLog.Extensions.Logging;
using Persistence.Context;
using Persistence.Extensions;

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

#region Saúde
builder.Services
    .AddHealthChecks()
    .AddDbContextHealthCheck<AuthDbContext>("banco-de-autenticacao", tags: [LumiaHealthCheckTags.Ready]);
#endregion

var app = builder.Build();

app.MapLumiaHealthChecks();

app.Run();
