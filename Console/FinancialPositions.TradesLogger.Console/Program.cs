using FinancialPositions.Infrastructure.MessageBus.RabbitMq;
using FinancialPositions.TradesLogger;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSerilog((_, lc) => lc.ReadFrom.Configuration(builder.Configuration));

builder.Services.AddRabbitMqMessageBus(builder.Configuration, consumerGroup: "trades-logger");
builder.Services.AddHostedService<TradesLoggerService>();

await builder.Build().RunAsync();
