// Copyright (c) 2026 Phoenix Contact GmbH & Co. KG
// Licensed under the Apache License, Version 2.0

using Microsoft.AspNetCore.Mvc.Controllers;
using Moryx.AspNetCore;
using Moryx.Launcher;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Localization;
using System.Globalization;
using Moryx.AbstractionLayer.Resources.Endpoints;

namespace StartProject.Asp;

// ASP.NET Core apps use a Startup class, which is named Startup by convention. The Startup class includes
// a Configure() method to create the app's request processing pipeline.  It can also include an optional
// ConfigureServices() method to configure the app's services. A "service" is a reusable component that provides
// app functionality. Services are registered in ConfigureServices and consumed across the app via dependency
// injection (DI) or ApplicationServices. ConfigureServices() and Configure() are called by the ASP.NET Core
// runtime when the application starts. See this link for more information:
// https://docs.microsoft.com/en-us/aspnet/core/fundamentals/startup?view=aspnetcore-3.1
public class Startup
{
    // ConfigureServices() is called by the host before the Configure() method and will configure the app's
    // services. By convention, this where configuration options are set, and where services are added the container.
    // This method is optional for the Startup class.
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddMoryxLauncher();

        services.AddMoryxProblemDetails();

        services.AddLocalization();

        services.Configure<RequestLocalizationOptions>(options =>
        {
            var supportedCultures = new[]
            {
                new CultureInfo("de-De"),
                new CultureInfo("en-US"),
                new CultureInfo("it-It"),
                new CultureInfo("zh-Hans"),
                new CultureInfo("pl-PL")
            };

            options.DefaultRequestCulture = new RequestCulture(culture: "de-DE", uiCulture: "de-DE");
            options.SupportedCultures = supportedCultures;
            options.SupportedUICultures = supportedCultures;
        });

        services.AddCors(options =>
        {
            options.AddPolicy("CorsPolicy", builder => builder
                .WithOrigins("http://localhost:4200") // Angular app url for testing purposes
                .AllowAnyMethod()
                .AllowAnyHeader()
                .AllowCredentials());
        });

        services.AddRazorPages();

        services.AddControllers()
            .AddJsonOptions(jo => jo.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        services.AddSwaggerGen(c =>
        {
            c.CustomOperationIds(api => ((ControllerActionDescriptor)api.ActionDescriptor).MethodInfo.Name);

            //Include XML comments
            var xmlFile = $"{typeof(ResourceModificationController).Assembly.GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
                c.IncludeXmlComments(xmlPath);
        });

        //Authentification
        services.AddSingleton<IAuthorizationPolicyProvider, ExamplePolicyProvider>();

    }

    // Configure() is used to specify how the app responds to HTTP requests. The request pipeline is configured
    // by adding middleware components to an IApplicationBuilder instance. IApplicationBuilder is available to the
    // Configure method(), but it isn't registered in the service container. Hosting creates an IApplicationBuilder
    // and passes it directly to Configure().
    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {

        var config = app.ApplicationServices.GetRequiredService<IConfiguration>();

        var requiredPathBase = config.GetValue<string>("PathBase");
        if(!string.IsNullOrEmpty(requiredPathBase))
        {
            // enable prefix striping. The path base is removed from the path and witten to 
            // Context.Request.PathBase for later usage
            app.UsePathBase(requiredPathBase);
            
            // middleware to specifially block all traffic, that was does not have the path base set for testing.
            // This is not necessary for normal applications and only used for manual tests to ensure the information about the path base has been 
            // propagated through to all the razor pages and javascript applications that request data from the server.
            app.Use(new PathBaseTestMiddleware(requiredPathBase).BlockRequestsWithoutPathBase);
        }

        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();

            app.UseSwagger();
            app.UseSwaggerUI();
        }
        else
        {
            app.UseExceptionHandler();
        }

        app.UseRequestLocalization();

        app.UseStaticFiles();

        app.UseHttpsRedirection();

        app.UseRouting();

        if (env.IsDevelopment())
            app.UseCors("CorsPolicy");

        app.UseAuthorization();

        app.UseEndpoints(endpoints =>
        {
            var conventionBuilder = endpoints.MapControllers();
            endpoints.MapRazorPages();
            conventionBuilder.WithMetadata(new AllowAnonymousAttribute());
        });
    }
}

public class ExamplePolicyProvider : DefaultAuthorizationPolicyProvider
{
    public ExamplePolicyProvider(IOptions<AuthorizationOptions> options) : base(options)
    {
    }

    public override async Task<AuthorizationPolicy> GetPolicyAsync(string policyName)
    {
        var policy = await base.GetPolicyAsync(policyName);

        if (policy == null)
        {
            policy = new AuthorizationPolicyBuilder()
                .RequireClaim("Permission", policyName)
                .Build();
        }
        return policy;
    }
}
