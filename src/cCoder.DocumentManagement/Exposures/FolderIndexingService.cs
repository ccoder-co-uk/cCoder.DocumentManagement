// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System.Threading;
using System.Threading.Tasks;

using cCoder.DocumentManagement.Services.Foundations;
using Microsoft.Extensions.Hosting;

namespace cCoder.DocumentManagement.Exposures;

internal sealed class FolderIndexingService(IFolderIndexingFoundationService folderIndexingFoundationService)
    : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        folderIndexingFoundationService.RunAsync(stoppingToken: stoppingToken);
}