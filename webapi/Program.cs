using System;
using System.Threading;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using webapi.Data;

namespace webapi
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var host = CreateHostBuilder(args).Build();
            ApplyMigrationsWithRetry(host);
            host.Run();
        }

        private static void ApplyMigrationsWithRetry(IHost host)
        {
            using (var scope = host.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                var logger = services.GetRequiredService<ILogger<Program>>();
                var context = services.GetRequiredService<AppDbContext>();

                const int maxAttempts = 20;
                for (var attempt = 1; attempt <= maxAttempts; attempt++)
                {
                    try
                    {
                        logger.LogInformation("Applying database migrations (attempt {Attempt}/{Max})...", attempt, maxAttempts);
                        context.Database.Migrate();
                        logger.LogInformation("Database migrations applied successfully.");
                        return;
                    }
                    catch (Exception ex)
                    {
                        if (attempt == maxAttempts)
                        {
                            logger.LogError(ex, "Database migration failed after {Max} attempts.", maxAttempts);
                            throw;
                        }
                        logger.LogWarning("Database not ready yet ({Message}). Retrying in 3s...", ex.Message);
                        Thread.Sleep(3000);
                    }
                }
            }
        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseStartup<Startup>();
                });
    }
}
