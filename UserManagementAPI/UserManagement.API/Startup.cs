using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using AutoMapper;
using DataAccess.EFCore;
using DataAccess.EFCore.Repositories;
using DataAccess.EFCore.UnitOfWorks;
using Domain.Entities;
using Domain.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using UserManagementAPI.Helpers;
using UserManagementAPI.MiddlewareConfiguration;
using UserManagementAPI.Services;

namespace UserManagementAPI
{
    /// <summary>
    /// Application composition root: registers DI services, JWT authentication, EF Core, and AutoMapper.
    /// </summary>
    public class Startup
    {
        /// <summary>
        /// Initializes startup with configuration from <c>appsettings.json</c>, environment variables, and user secrets.
        /// </summary>
        /// <param name="configuration">Application configuration (connection strings, JWT secret, etc.).</param>
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        /// <summary>
        /// Application configuration bound at startup.
        /// </summary>
        public IConfiguration Configuration { get; }

        /// <summary>
        /// Registers services for dependency injection: CORS, controllers, EF Core, AutoMapper, JWT bearer auth, and application services.
        /// </summary>
        /// <param name="services">The service collection to populate.</param>
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddCorsOrigin();
            services.AddHealthChecks();
            services.AddControllers();
            services.AddDbContext<ApplicationContext>(options =>
                options.UseSqlServer(
                    Configuration.GetConnectionString("DefaultConnection")));
            services.AddAutoMapper(typeof(Startup));
            var key = Encoding.ASCII.GetBytes( Configuration["JwtSecret"]);
            services.AddAuthentication(x =>
                {
                    x.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                    x.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                })
                .AddJwtBearer(x =>
                {
                    x.RequireHttpsMetadata = false;
                    x.SaveToken = true;
                    x.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(key),
                        ValidateIssuer = false,
                        ValidateAudience = false
                    };
                });
            
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped<UsersService>();
            services.AddScoped<AuthService>();
            services.AddScoped<JwtHelper>();
        }

        /// <summary>
        /// Configures the HTTP request pipeline: CORS, HTTPS redirection (except in Testing), routing, authentication, authorization, and controller endpoints.
        /// </summary>
        /// <param name="app">The application builder.</param>
        /// <param name="env">Hosting environment (Development, Testing, Production).</param>
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            app.UseCorsOrigin();
            if (!env.IsEnvironment("Testing"))
            {
                app.UseHttpsRedirection();
            }

            app.UseRouting();

            app.UseAuthentication();

            app.UseAuthorization();
            

            app.UseEndpoints(endpoints =>
            {
                // Plain-text liveness contract: HealthLiveness, scripts/health.sh, verify-stack.sh, ApiIntegrationTests.Health_ReturnsOkWithoutAuthentication
                endpoints.MapHealthChecks("/health", new HealthCheckOptions
                {
                    ResponseWriter = WritePlainTextHealthResponse
                });
                endpoints.MapControllers();
            });
        }

        private static Task WritePlainTextHealthResponse(HttpContext context, HealthReport report)
        {
            context.Response.ContentType = HealthLiveness.ContentType;
            context.Response.StatusCode = report.Status == HealthStatus.Healthy
                ? StatusCodes.Status200OK
                : StatusCodes.Status503ServiceUnavailable;

            var message = report.Status == HealthStatus.Healthy
                ? HealthLiveness.HealthyBody
                : HealthLiveness.UnhealthyBody;
            return context.Response.WriteAsync(message);
        }
    }
}