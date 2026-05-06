using FinancialPositions.Infrastructure.MessageBus.RabbitMq;
using FinancialPositions.PriceFeed.Services;
using Serilog;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSerilog((_, lc) => lc.ReadFrom.Configuration(builder.Configuration));

builder.Services.Configure<PriceFeedOptions>(builder.Configuration.GetSection(PriceFeedOptions.SectionName));
builder.Services.AddRabbitMqMessageBus(builder.Configuration, consumerGroup: "price-feed");
builder.Services.AddHostedService<PriceSimulationWorker>();

await builder.Build().RunAsync();
