using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Ploc.Ploud.Api.Code.ModelBinders;
using System.Text.Json.Serialization;

namespace Ploc.Ploud.Api
{
    public class Startup
    {
        public IConfiguration Configuration { get; }

        public Startup(IConfiguration configuration)
        {
            this.Configuration = configuration;
        }

        public void ConfigureServices(IServiceCollection services)
        {
            services.AddSingleton<IAuthenticationService, AuthenticationService>();
            services.AddSingleton<ISignatureService, SignatureService>();
            services.AddSingleton<INotificationService, NotificationService>();
            services.AddSingleton<IDashboardService, DashboardService>();
            services.AddSingleton<ISyncService, SyncService>();
            services.Configure<PloudSettings>(this.Configuration.GetSection("Ploud"));
            services.Configure<ApiBehaviorOptions>(options =>
            {
                options.SuppressModelStateInvalidFilter = true;
            });
            services.AddSingleton<PloudSettings>(serviceProvider => serviceProvider.GetService<IOptions<PloudSettings>>().Value);
            services.AddControllers(options =>
            {
                options.ModelBinderProviders.Insert(0, new SyncObjectsBinderProvider());

            }).AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
            });

            services.AddMemoryCache();
            services.AddPloudV2();
            services.AddApplicationInsightsTelemetry();
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }

            app.UsePloudV2Errors();
            app.UsePloudV2Cors();
            app.UsePloudFeatures();
            app.UseHttpsRedirection();
            app.UseRouting();
            app.UseCors();
            app.UseAuthorization();
            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers().SecurePloudV2();
            });
        }
    }
}
