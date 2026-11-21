using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using System.Net;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Extensions.DependencyInjection;
using OpenIddict.Validation.AspNetCore;
using OpenIddict.Server.AspNetCore;
using Municipality.Admin;
using Municipality.Citizen;
using Municipality.EntityFrameworkCore;
using Municipality.MultiTenancy;
using Municipality.HealthChecks;
using Microsoft.OpenApi;
using Volo.Abp;
using Volo.Abp.Studio;
using Volo.Abp.Account;
using Volo.Abp.Account.Web;
using Volo.Abp.AspNetCore.MultiTenancy;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Autofac;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Volo.Abp.UI.Navigation.Urls;
using Volo.Abp.VirtualFileSystem;
using Volo.Abp.AspNetCore.Mvc.UI.Bundling;
using Volo.Abp.AspNetCore.Mvc.UI.Theme.Shared;
using Volo.Abp.AspNetCore.Mvc.UI.Theme.LeptonXLite;
using Volo.Abp.AspNetCore.Mvc.UI.Theme.LeptonXLite.Bundling;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.Identity;
using Volo.Abp.OpenIddict;
using Volo.Abp.Swashbuckle;
using Volo.Abp.Studio.Client.AspNetCore;
using Volo.Abp.Security.Claims;

namespace Municipality;

[DependsOn(
    typeof(MunicipalityCitizenHttpApiModule),
    typeof(MunicipalityAdminHttpApiModule),
    typeof(MunicipalityCitizenApplicationModule),
    typeof(MunicipalityAdminApplicationModule),
    typeof(AbpStudioClientAspNetCoreModule),
    typeof(AbpAspNetCoreMvcUiLeptonXLiteThemeModule),
    typeof(AbpAutofacModule),
    typeof(AbpAspNetCoreMultiTenancyModule),
    typeof(MunicipalityEntityFrameworkCoreModule),
    typeof(AbpAccountWebOpenIddictModule),
    typeof(AbpSwashbuckleModule),
    typeof(AbpAspNetCoreSerilogModule)
    )]
public class MunicipalityHttpApiHostModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        var hostingEnvironment = context.Services.GetHostingEnvironment();
        var configuration = context.Services.GetConfiguration();

        PreConfigure<OpenIddictBuilder>(builder =>
        {
            builder.AddValidation(options =>
            {
                options.AddAudiences("Municipality");
                options.UseLocalServer();
                options.UseAspNetCore();
            });
        });

        // Tokens are signed with the project certificate in every environment. The ASP.NET Core
        // development certificate is not dependable: on this workstation its private key was
        // unreadable ("Keyset does not exist"), which breaks authorization-code issuance.
        // docs/local-development.md shows how to create openiddict.pfx.
        PreConfigure<AbpOpenIddictAspNetCoreOptions>(options =>
        {
            options.AddDevelopmentEncryptionAndSigningCertificate = false;
        });

        PreConfigure<OpenIddictServerBuilder>(serverBuilder =>
        {
            serverBuilder.AddProductionEncryptionAndSigningCertificate(
                "openiddict.pfx", configuration["AuthServer:CertificatePassPhrase"]!);

            if (!hostingEnvironment.IsDevelopment())
            {
                serverBuilder.SetIssuer(new Uri(configuration["AuthServer:Authority"]!));
            }
        });
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        var hostingEnvironment = context.Services.GetHostingEnvironment();

        if (!configuration.GetValue<bool>("App:DisablePII"))
        {
            Microsoft.IdentityModel.Logging.IdentityModelEventSource.ShowPII = true;
            Microsoft.IdentityModel.Logging.IdentityModelEventSource.LogCompleteSecurityArtifact = true;
        }

        if (!configuration.GetValue<bool>("AuthServer:RequireHttpsMetadata"))
        {
            Configure<OpenIddictServerAspNetCoreOptions>(options =>
            {
                options.DisableTransportSecurityRequirement = true;
            });
            
            Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedProto;
                options.KnownIPNetworks.Clear();
                options.KnownProxies.Clear();
            });
        }

        if (hostingEnvironment.IsDevelopment())
        {
            context.Services.AddRazorPages()
                .AddRazorRuntimeCompilation();
        }

        ConfigureStudio(hostingEnvironment);
        ConfigureAuthentication(context);
        ConfigureUrls(configuration);
        ConfigureBundles(hostingEnvironment);
        ConfigureConventionalControllers();
        ConfigureExceptionStatusCodes();
        ConfigureHealthChecks(context);
        ConfigureSwagger(context, configuration);
        ConfigureVirtualFileSystem(context);
        ConfigureCors(context, configuration);
    }

    private void ConfigureStudio(IHostEnvironment hostingEnvironment)
    {
        if (hostingEnvironment.IsProduction())
        {
            Configure<AbpStudioClientOptions>(options =>
            {
                options.IsLinkEnabled = false;
            });
        }
    }

    private void ConfigureAuthentication(ServiceConfigurationContext context)
    {
        context.Services.ForwardIdentityAuthenticationForBearer(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
        context.Services.Configure<AbpClaimsPrincipalFactoryOptions>(options =>
        {
            options.IsDynamicClaimsEnabled = true;
        });

        /* The Account module registers the cookie scheme as the default challenge, so an anonymous
         * call to /api/* used to answer 302 to an HTML login page. A hosted API answers 401 instead;
         * the redirect stays for the browser-only pages that still need it. */
        context.Services.PostConfigure<CookieAuthenticationOptions>(
            IdentityConstants.ApplicationScheme,
            options =>
            {
                var redirect = options.Events.OnRedirectToLogin;

                options.Events.OnRedirectToLogin = cookieContext =>
                {
                    if (cookieContext.Request.Path.StartsWithSegments("/api"))
                    {
                        cookieContext.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
                        return System.Threading.Tasks.Task.CompletedTask;
                    }

                    return redirect(cookieContext);
                };
            });
    }

    private void ConfigureUrls(IConfiguration configuration)
    {
        Configure<AppUrlOptions>(options =>
        {
            options.Applications["MVC"].RootUrl = configuration["App:SelfUrl"];
            options.RedirectAllowedUrls.AddRange(configuration["App:RedirectAllowedUrls"]?.Split(',') ?? Array.Empty<string>());
        });
    }

    private void ConfigureBundles(IHostEnvironment hostingEnvironment)
    {
        Configure<AbpBundlingOptions>(options =>
        {
            options.StyleBundles.Configure(
                LeptonXLiteThemeBundles.Styles.Global,
                bundle =>
                {
                    bundle.AddFiles("/global-styles.css");
                }
            );

            options.ScriptBundles.Configure(
                LeptonXLiteThemeBundles.Scripts.Global,
                bundle =>
                {
                    bundle.AddFiles("/global-scripts.js");
                    if (hostingEnvironment.IsDevelopment())
                    {
                        bundle.AddFiles("/dev-login-helper.js");
                    }
                }
            );
        });
    }


    private void ConfigureVirtualFileSystem(ServiceConfigurationContext context)
    {
        var hostingEnvironment = context.Services.GetHostingEnvironment();

        if (hostingEnvironment.IsDevelopment())
        {
            Configure<AbpVirtualFileSystemOptions>(options =>
            {
                options.FileSets.ReplaceEmbeddedByPhysical<MunicipalityDomainSharedModule>(Path.Combine(hostingEnvironment.ContentRootPath, $"..{Path.DirectorySeparatorChar}Common{Path.DirectorySeparatorChar}Municipality.Domain.Shared"));
                options.FileSets.ReplaceEmbeddedByPhysical<MunicipalityDomainModule>(Path.Combine(hostingEnvironment.ContentRootPath, $"..{Path.DirectorySeparatorChar}Common{Path.DirectorySeparatorChar}Municipality.Domain"));
                options.FileSets.ReplaceEmbeddedByPhysical<MunicipalityCitizenApplicationContractsModule>(Path.Combine(hostingEnvironment.ContentRootPath, $"..{Path.DirectorySeparatorChar}Citizen{Path.DirectorySeparatorChar}Municipality.Citizen.Application.Contracts"));
                options.FileSets.ReplaceEmbeddedByPhysical<MunicipalityCitizenApplicationModule>(Path.Combine(hostingEnvironment.ContentRootPath, $"..{Path.DirectorySeparatorChar}Citizen{Path.DirectorySeparatorChar}Municipality.Citizen.Application"));
                options.FileSets.ReplaceEmbeddedByPhysical<MunicipalityAdminApplicationContractsModule>(Path.Combine(hostingEnvironment.ContentRootPath, $"..{Path.DirectorySeparatorChar}Admin{Path.DirectorySeparatorChar}Municipality.Admin.Application.Contracts"));
                options.FileSets.ReplaceEmbeddedByPhysical<MunicipalityAdminApplicationModule>(Path.Combine(hostingEnvironment.ContentRootPath, $"..{Path.DirectorySeparatorChar}Admin{Path.DirectorySeparatorChar}Municipality.Admin.Application"));
            });
        }
    }

    private void ConfigureConventionalControllers()
    {
        Configure<AbpAspNetCoreMvcOptions>(options =>
        {
            options.ConventionalControllers.Create(
                typeof(MunicipalityCitizenApplicationModule).Assembly,
                opts => opts.RootPath = "citizen");

            options.ConventionalControllers.Create(
                typeof(MunicipalityAdminApplicationModule).Assembly,
                opts => opts.RootPath = "admin");
        });
    }

    private void ConfigureExceptionStatusCodes()
    {
        /* The scope layer answers an out-of-scope id and a missing id with the same error code, and
         * the code must leave the API as 404. UserFriendlyException defaults to 403, which would
         * confirm that the hidden record exists. */
        Configure<AbpExceptionHttpStatusCodeOptions>(options =>
        {
            options.Map(MunicipalityDomainErrorCodes.RecordNotFound, HttpStatusCode.NotFound);
            options.Map(MunicipalityDomainErrorCodes.SupervisorAlreadyAssignedToTeam, HttpStatusCode.Conflict);
            options.Map(MunicipalityDomainErrorCodes.SupervisorNotAssignedToTeam, HttpStatusCode.Conflict);

            /* A workflow step refused because the record is in another state: the client's request
             * was fine, the world was not. Without a map these would answer 403, which reads as a
             * permission problem. */
            options.Map(MunicipalityDomainErrorCodes.IssueCompleted, HttpStatusCode.Conflict);
            options.Map(MunicipalityDomainErrorCodes.IssueNotPendingForAssignment, HttpStatusCode.Conflict);
            options.Map(MunicipalityDomainErrorCodes.IssueNotInProgressForReassignment, HttpStatusCode.Conflict);
            options.Map(MunicipalityDomainErrorCodes.IssueNotInProgressForResolution, HttpStatusCode.Conflict);
            options.Map(MunicipalityDomainErrorCodes.IssueNotAwaitingVerification, HttpStatusCode.Conflict);
            options.Map(MunicipalityDomainErrorCodes.IssueResolutionAttemptOpen, HttpStatusCode.Conflict);
            options.Map(MunicipalityDomainErrorCodes.IssueTrackingNumberCollision, HttpStatusCode.Conflict);
            options.Map(MunicipalityDomainErrorCodes.SupportRequestAlreadyOpen, HttpStatusCode.Conflict);
            options.Map(MunicipalityDomainErrorCodes.SupportRequestNotPending, HttpStatusCode.Conflict);
            options.Map(MunicipalityDomainErrorCodes.SupportRequestNotAccepted, HttpStatusCode.Conflict);
            options.Map(MunicipalityDomainErrorCodes.CategoryNameAlreadyTaken, HttpStatusCode.Conflict);
            options.Map(MunicipalityDomainErrorCodes.SubCategoryNameAlreadyTaken, HttpStatusCode.Conflict);

            /* The request itself was unacceptable, whatever the state of the database. */
            options.Map(MunicipalityDomainErrorCodes.IssueSubCategoryMismatch, HttpStatusCode.BadRequest);
            options.Map(MunicipalityDomainErrorCodes.IssueCategoryInactive, HttpStatusCode.BadRequest);
            options.Map(MunicipalityDomainErrorCodes.IssueImageLimitExceeded, HttpStatusCode.BadRequest);
            options.Map(MunicipalityDomainErrorCodes.IssueFileNotAccepted, HttpStatusCode.BadRequest);
            options.Map(MunicipalityDomainErrorCodes.IssueTeamMismatch, HttpStatusCode.BadRequest);
            options.Map(MunicipalityDomainErrorCodes.IssueInactiveTeam, HttpStatusCode.BadRequest);
            options.Map(MunicipalityDomainErrorCodes.IssuePriorityNotSet, HttpStatusCode.BadRequest);
            options.Map(MunicipalityDomainErrorCodes.SupportRequestCompletedIssue, HttpStatusCode.BadRequest);
            options.Map(MunicipalityDomainErrorCodes.SupportRequestParentMismatch, HttpStatusCode.BadRequest);
            options.Map(MunicipalityDomainErrorCodes.BoundaryInvalid, HttpStatusCode.BadRequest);
            options.Map(MunicipalityDomainErrorCodes.BoundaryNotOnMunicipality, HttpStatusCode.BadRequest);
            options.Map(MunicipalityDomainErrorCodes.BoundaryOverlapsMunicipality, HttpStatusCode.Conflict);
            options.Map(MunicipalityDomainErrorCodes.LocationOutsideAnyMunicipality, HttpStatusCode.BadRequest);
        });
    }

    private static void ConfigureSwagger(ServiceConfigurationContext context, IConfiguration configuration)
    {
        context.Services.AddAbpSwaggerGenWithOidc(
            configuration["AuthServer:Authority"]!,
            ["Municipality"],
            [AbpSwaggerOidcFlows.AuthorizationCode],
            null,
            options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo { Title = "Municipality API", Version = "v1" });
                options.DocInclusionPredicate((docName, description) => true);
                options.CustomSchemaIds(type => type.FullName);
            });
    }

    private void ConfigureCors(ServiceConfigurationContext context, IConfiguration configuration)
    {
        context.Services.AddCors(options =>
        {
            options.AddDefaultPolicy(builder =>
            {
                builder
                    .WithOrigins(
                        configuration["App:CorsOrigins"]?
                            .Split(",", StringSplitOptions.RemoveEmptyEntries)
                            .Select(o => o.Trim().RemovePostFix("/"))
                            .ToArray() ?? Array.Empty<string>()
                    )
                    .WithAbpExposedHeaders()
                    .SetIsOriginAllowedToAllowWildcardSubdomains()
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials();
            });
        });
    }

    private void ConfigureHealthChecks(ServiceConfigurationContext context)
    {
        context.Services.AddMunicipalityHealthChecks();
    }


    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();
        var env = context.GetEnvironment();

        app.UseForwardedHeaders();

        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }

        app.UseAbpRequestLocalization();

        if (!env.IsDevelopment())
        {
            app.UseErrorPage();
        }

        app.UseRouting();
        app.MapAbpStaticAssets();
        app.UseAbpStudioLink();
        app.UseAbpSecurityHeaders();
        app.UseCors();
        app.UseAuthentication();
        app.UseAbpOpenIddictValidation();

        if (MultiTenancyConsts.IsEnabled)
        {
            app.UseMultiTenancy();
        }

        app.UseUnitOfWork();
        app.UseDynamicClaims();
        app.UseAuthorization();

        app.UseSwagger();
        app.UseAbpSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "Municipality API");

            var configuration = context.ServiceProvider.GetRequiredService<IConfiguration>();
            options.OAuthClientId(configuration["AuthServer:SwaggerClientId"]);
        });
        app.UseAuditing();
        app.UseAbpSerilogEnrichers();
        app.UseConfiguredEndpoints();
    }
}
