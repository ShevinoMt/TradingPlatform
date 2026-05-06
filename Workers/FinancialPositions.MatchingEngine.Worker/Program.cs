using FinancialPositions.MatchingEngine.Services;
using FinancialPositions.MatchingEngine.Services.Core;
using FinancialPositions.Infrastructure.MessageBus.RabbitMq;
using Serilog;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSerilog((_, lc) => lc.ReadFrom.Configuration(builder.Configuration));

builder.Services.AddFusionCache();
builder.Services.AddSingleton<IPriceCache, HybridPriceCache>();
builder.Services.AddSingleton<IMatchingService, MatchingService>();

builder.Services.AddRabbitMqMessageBus(builder.Configuration, consumerGroup: "matching-engine");
builder.Services.AddHostedService<MatchingEngineHostedService>();

await builder.Build().RunAsync();
