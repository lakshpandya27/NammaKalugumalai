using MongoDB.Driver;
using NammaKalugumalai.Api.Services;
using System.Diagnostics;

namespace NammaKalugumalai.Api;

public class Startup
{
    public IConfiguration Configuration { get; }
    public IWebHostEnvironment Environment { get; }

    public Startup(IConfiguration configuration, IWebHostEnvironment environment)
    {
        Configuration = configuration;
        Environment = environment;
    }

    public void ConfigureServices(IServiceCollection services)
    {
        // 1. MVC & Core Utilities
        services.AddControllers();
        services.AddMemoryCache();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();

        // 2. MongoDB Client
        var mongoConn = Configuration["MongoDbSettings:ConnectionString"] 
                        ?? Configuration.GetConnectionString("MongoDb") 
                        ?? "mongodb://127.0.0.1:27017";

        // Only attach directConnection for local standalone instances, never for mongodb+srv://
        if (!mongoConn.StartsWith("mongodb+srv://", StringComparison.OrdinalIgnoreCase))
        {
            if (mongoConn.Contains("localhost"))
                mongoConn = mongoConn.Replace("localhost", "127.0.0.1");

            if (!mongoConn.Contains("directConnection"))
                mongoConn += (mongoConn.Contains("?") ? "&" : "?") + "directConnection=true";
        }

        services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoConn));
        services.AddScoped<IMongoDatabase>(sp =>
        {
            var client = sp.GetRequiredService<IMongoClient>();
            var dbName = Configuration["MongoDbSettings:DatabaseName"] ?? "NammaKalugumalaiDb";
            return client.GetDatabase(dbName);
        });

        // 3. Services
        services.AddHttpClient<IExpoNotificationService, ExpoNotificationService>(c => c.Timeout = TimeSpan.FromSeconds(10));
        services.AddHttpClient<IWhatsAppService, WhatsAppService>(c => c.Timeout = TimeSpan.FromSeconds(10));
        services.AddScoped<WhatsAppService>();
        services.AddHostedService<WhatsAppBotHostedService>();

        // 4. CORS
        services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy =>
            {
                policy.AllowAnyOrigin()
                      .AllowAnyHeader()
                      .AllowAnyMethod();
            });
        });
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env, IHostApplicationLifetime lifetime)
    {
        if (env.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();

            lifetime.ApplicationStarted.Register(() =>
            {
                try
                {
                    Process.Start(new ProcessStartInfo("http://localhost:5000/admin/dashboard") { UseShellExecute = true });
                }
                catch { }
            });
        }

        app.UseCors();
        app.UseStaticFiles();
        app.UseRouting();
        app.UseAuthorization();

        app.UseEndpoints(endpoints =>
        {
            endpoints.MapControllers();
        });
    }
}