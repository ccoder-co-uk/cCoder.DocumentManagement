// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using cCoder.Data;
using cCoder.Data.Models.DMS;
using cCoder.Data.Models.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace cCoder.DocumentManagement.Brokers.Storage;

internal interface IFolderIndexingBroker
{
    bool SelectDirectoryRoot(string path);
    string SelectDirectoryName(string path);
    IEnumerable<string> SelectDirectories(string path);
    Task<Folder> SelectMountAsync(Guid folderId, CancellationToken cancellationToken);
    Task<List<Folder>> SelectChildrenAsync(int appId, string[] paths, CancellationToken cancellationToken);
    Task InsertChildrenAsync(Folder[] newFolders, CancellationToken cancellationToken);
}

internal sealed class FolderIndexingBroker(IServiceScopeFactory scopeFactory) : IFolderIndexingBroker
{
    public bool SelectDirectoryRoot(string path) =>
        Path.IsPathFullyQualified(path: path)
        && (System.IO.File.GetAttributes(path: path) & FileAttributes.ReparsePoint) == 0;

    public string SelectDirectoryName(string path)
    {
        string directory = path.TrimEnd(trimChars: ['\\', '/']);
        int separator = directory.LastIndexOfAny(anyOf: ['\\', '/']);

        return directory[(separator + 1)..];
    }

    public IEnumerable<string> SelectDirectories(string path) =>
        Directory.EnumerateDirectories(
            path: path,
            searchPattern: "*",
            enumerationOptions: new EnumerationOptions { AttributesToSkip = FileAttributes.ReparsePoint });

    public async Task<Folder> SelectMountAsync(Guid folderId, CancellationToken cancellationToken)
    {
        using IServiceScope scope = scopeFactory.CreateScope();

        using CoreDataContext context = scope.ServiceProvider.GetRequiredService<ICoreContextFactory>()
            .CreateCoreContext();

        return await context.Folders
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                predicate: folder => folder.Id == folderId && folder.DeletedOn == null,
                cancellationToken: cancellationToken);
    }

    public async Task<List<Folder>> SelectChildrenAsync(int appId, string[] paths, CancellationToken cancellationToken)
    {
        using IServiceScope scope = scopeFactory.CreateScope();

        using CoreDataContext context = scope.ServiceProvider.GetRequiredService<ICoreContextFactory>()
            .CreateCoreContext();

        return await context.Folders
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(predicate: folder => folder.AppId == appId && paths.Contains(value: folder.Path))
            .ToListAsync(cancellationToken: cancellationToken);
    }

    public async Task InsertChildrenAsync(Folder[] newFolders, CancellationToken cancellationToken)
    {
        using IServiceScope scope = scopeFactory.CreateScope();

        using CoreDataContext context = scope.ServiceProvider.GetRequiredService<ICoreContextFactory>()
            .CreateCoreContext();

        Guid?[] parentIds = [.. newFolders.Select(selector: folder => folder.ParentId)];

        var parentRoles = await context.FolderRoles
            .IgnoreQueryFilters()
            .Where(predicate: role => parentIds.Contains(value: (Guid?)role.FolderId))
            .Select(selector: role => new { role.FolderId, role.RoleId, role.Role.AppId })
            .ToListAsync(cancellationToken: cancellationToken);

        var inheritedRoles = newFolders.SelectMany(selector: folder => parentRoles
            .Where(predicate: parentRole => parentRole.FolderId == folder.ParentId && parentRole.AppId == folder.AppId)
            .Select(selector: parentRole => new FolderRole
            {
                FolderId = folder.Id,
                RoleId = parentRole.RoleId
            }));

        context.Folders.AddRange(entities: newFolders);
        context.FolderRoles.AddRange(entities: inheritedRoles);
        await context.SaveChangesAsync(cancellationToken: cancellationToken);
    }
}