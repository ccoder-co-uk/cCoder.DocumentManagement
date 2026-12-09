// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Linq;
using cCoder.Eventing;
using cCoder.Data.Models.DMS;
using cCoder.DocumentManagement.Brokers;
using cCoder.DocumentManagement.Models;

using System.Text.RegularExpressions;
using System.Text.Json;
using cCoder.Data.Exposures;
using cCoder.DocumentManagement.Exposures.Middleware;
using cCoder.DocumentManagement.Services.Foundations;


namespace cCoder.DocumentManagement;

public static partial class WebApplicationExtensions
{
    private const string MetadataScope = "DocumentManagement";
    private static readonly Regex DmsRouteRegex = new(pattern: @"^\/api\/dms.*", options: RegexOptions.Compiled);
    private static readonly Regex WebDavRouteRegex = new(pattern: @"^\/api\/webdav.*", options: RegexOptions.Compiled);

    public static WebApplication StartDocumentManagementWeb(
        this WebApplication app,
        ILogger log = null) =>
        app.UseDocumentManagementExposure(log: log);

    public static WebApplication StartDocumentManagementHostedServices(
        this WebApplication app)
    {
        PopulateMetadataTypeCache(app: app);

        DocumentManagementConfiguration configuration = app.Services.GetRequiredService<DocumentManagementConfiguration>();

        if (configuration.FolderIndexingMounts is { Length: > 0 })
        {
            app.Services.GetRequiredService<IEventHub>()
                .ListenToFolderIndexingEvents(configuration: configuration);
        }

        return app;
    }

    private static WebApplication UseDocumentManagementExposure(
        this WebApplication app,
        ILogger log = null
    )
    {
        log?.LogInformation(message: "Initialising Document Management");
        PopulateMetadataTypeCache(app: app);

        app.MapWhen(
            predicate: context => DmsRouteRegex.IsMatch(input: context.Request.Path.Value?.ToLower() ?? string.Empty),
            configuration: branch => branch.UseMiddleware<DMSMiddleware>()
        );

        app.MapWhen(
            predicate: context => WebDavRouteRegex.IsMatch(input: context.Request.Path.Value?.ToLower() ?? string.Empty),
            configuration: branch => branch.UseMiddleware<WebDavMiddleware>()
        );

        return app;
    }

    private static void PopulateMetadataTypeCache(WebApplication app)
    {
        IMetadataTypeCache metadataTypeCache = app.Services.GetRequiredService<IMetadataTypeCache>();

        if (!metadataTypeCache.Contains(scope: MetadataScope))
        {
            metadataTypeCache.Set(
                scope: MetadataScope,
                typeSetPayloads: app.Services
                    .GetRequiredService<IDocumentManagementMetadataTypeService>()
                    .GetKnownMetadata()
                    .Select(selector: static metadata => JsonSerializer.Serialize(value: metadata)));
        }
    }
}