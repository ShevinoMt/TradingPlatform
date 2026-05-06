using FinancialPositions.PositionsServices.Repositories.EF;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace FinancialPositions.PositionsServices.API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllers();
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new() { Title = "Andre Cassar - Positions Service API", Version = "v1" });
                foreach (var name in Directory.GetFiles(AppContext.BaseDirectory, "*.xml", SearchOption.AllDirectories))
                {
                    c.IncludeXmlComments(name);
                }
            });

            builder.Services.PopulateApiServices(builder.Configuration);

            builder.Host.UseSerilog((ctx, lc) => lc.ReadFrom.Configuration(ctx.Configuration));

            var app = builder.Build();

            EnsureDatabaseCreated(app);

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseAuthorization();
            app.MapControllers();

            app.Logger.LogInformation("Positions Service started on {Urls}",
                app.Configuration["ASPNETCORE_URLS"] ?? "5002");

            app.Run();
        }

        private static void EnsureDatabaseCreated(WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var ctx = scope.ServiceProvider.GetRequiredService<PositionsDbContext>();
            ctx.Database.EnsureCreated();
        }
    }
}
