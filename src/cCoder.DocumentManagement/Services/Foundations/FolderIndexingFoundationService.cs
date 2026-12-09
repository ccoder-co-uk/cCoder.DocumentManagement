// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System;
using System.Collections.Generic;
using cCoder.DocumentManagement.Brokers;
using cCoder.DocumentManagement.Brokers.Loggings;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using cCoder.Data.Models.DMS;
using cCoder.DocumentManagement.Brokers.Storage;
using cCoder.DocumentManagement.Models;


namespace cCoder.DocumentManagement.Services.Foundations;

internal interface IFolderIndexingFoundationService
{
    Task RunAsync(CancellationToken stoppingToken);
}

internal sealed partial class FolderIndexingFoundationService(
    IFolderIndexingBroker broker,
    ISmbShareBroker smbShareBroker,
    IFolderIndexingSignalBroker indexingSignalBroker,
    ISmbNetworkIdentityBroker smbNetworkIdentityBroker,
    DocumentManagementConfiguration configuration,
    ILoggingBroker loggingBroker) : IFolderIndexingFoundationService
{
    public Task RunAsync(CancellationToken stoppingToken) =>
        TryCatch(operation: async () =>
        {
            ValidateInputs(inputs: [stoppingToken]);

            await RunCrawlAsync(stoppingToken: stoppingToken);
        });

    private async Task RunCrawlAsync(CancellationToken stoppingToken)
    {
        if (!stoppingToken.CanBeCanceled)
        {
            throw new ArgumentException(message: "Hosted indexing requires a cancellable token.");
        }


        while (!stoppingToken.IsCancellationRequested)
        {
            foreach (Guid mountId in configuration.FolderIndexingMounts)
            {
                await IndexMountAsync(mountId: mountId, cancellationToken: stoppingToken);
            }

            await indexingSignalBroker.WaitAsync(
                interval: configuration.FolderIndexingInterval ?? TimeSpan.FromMinutes(value: 15),
                cancellationToken: stoppingToken);
        }
    }

    private async Task IndexMountAsync(Guid mountId, CancellationToken cancellationToken)
    {
        try
        {
            Folder mount = await broker.SelectMountAsync(folderId: mountId, cancellationToken: cancellationToken);

            if (mount is null || mount.PhysicalPath is null
                || !(configuration.FolderIndexingAllowedPaths?.Contains(value: mount.PhysicalPath, comparer: StringComparer.OrdinalIgnoreCase) ?? false)
                || !CanCrawl(path: mount.PhysicalPath))
            {
                return;
            }

            Stack<Folder> pending = new();
            pending.Push(item: mount);

            while (pending.TryPop(result: out Folder parent))
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (CanCrawl(path: parent.PhysicalPath))
                {
                    await IndexChildrenAsync(parentFolder: parent, pending: pending, cancellationToken: cancellationToken);
                }
            }
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            loggingBroker.LogWarning(exception: exception, message: "Folder indexing failed for mount {MountId}.", args: mountId);
        }
    }

    private bool CanCrawl(string path) =>
        smbShareBroker.IsServerRoot(path: path)
        || smbNetworkIdentityBroker.Run(operation: () => broker.SelectDirectoryRoot(path: path));

    private async Task IndexChildrenAsync(
        Folder parentFolder,
        Stack<Folder> pending,
        CancellationToken cancellationToken)
    {
        IEnumerable<string> directories = smbShareBroker.IsServerRoot(path: parentFolder.PhysicalPath)
            ? smbNetworkIdentityBroker.Enumerate(operation: () => smbShareBroker.EnumerateShares(path: parentFolder.PhysicalPath))
            : smbNetworkIdentityBroker.Enumerate(operation: () => broker.SelectDirectories(path: parentFolder.PhysicalPath));

        foreach (string[] batch in directories.Chunk(size: configuration.FolderIndexingBatchSize ?? 50))
        {
            cancellationToken.ThrowIfCancellationRequested();
            Dictionary<string, string> paths = new(comparer: StringComparer.OrdinalIgnoreCase);

            foreach (string directory in batch)
            {
                string name = broker.SelectDirectoryName(path: directory);
                paths.TryAdd(key: parentFolder.Path + "/" + name.ToLowerInvariant(), value: directory);
            }

            List<Folder> children = await broker.SelectChildrenAsync(
                appId: parentFolder.AppId,
                paths: [.. paths.Keys],
                cancellationToken: cancellationToken);

            List<Folder> newFolders = [];

            foreach ((string path, string physicalPath) in paths)
            {
                Folder existing = children.Find(match: item =>
                    string.Equals(a: item.Path, b: path, comparisonType: StringComparison.OrdinalIgnoreCase));

                if (existing is null)
                {
                    Folder child = new()
                    {
                        Id = Guid.NewGuid(),
                        AppId = parentFolder.AppId,
                        ParentId = parentFolder.Id,
                        Name = broker.SelectDirectoryName(path: physicalPath),
                        Path = path,
                        PhysicalPath = physicalPath
                    };

                    newFolders.Add(item: child);
                    pending.Push(item: child);
                }
                else if (existing.DeletedOn is null && existing.ParentId == parentFolder.Id &&
                    string.Equals(a: existing.PhysicalPath, b: physicalPath, comparisonType: StringComparison.OrdinalIgnoreCase))
                {
                    pending.Push(item: existing);
                }
            }

            if (newFolders.Count > 0)
            {
                await broker.InsertChildrenAsync(newFolders: [.. newFolders], cancellationToken: cancellationToken);
            }


            await Task.Delay(delay: configuration.FolderIndexingBatchDelay ?? TimeSpan.FromSeconds(value: 1), cancellationToken: cancellationToken);
        }
    }
}