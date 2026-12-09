// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System.Linq;
using System.Threading.Tasks;
using cCoder.DocumentManagement.Models;

using cCoder.DocumentManagement.Services.Processings;
using cCoder.DocumentManagement.Exposures;
using DataFile = cCoder.Data.Models.DMS.File;
using LocalApp = cCoder.Data.Models.CMS.App;


namespace cCoder.DocumentManagement.Services.Aggregations;

internal partial class DmsAggregationService(
    ICurrentAppResolverProcessingService currentAppResolver,
    IFilePathOperationsExposure fileProcessingService,
    IFolderPathOperationsExposure folderProcessingService
) : IDmsAggregationService
{
    public DmsOperation GetFilesZippedDmsOperation(DmsOperation dmsOperation) =>
        TryCatch(operation: () =>
        {
            ValidateFilesZippedDmsOperationOnGet(inputs: [dmsOperation]);
            LocalApp app = currentAppResolver.ResolveCurrentApp();

            dmsOperation.Result =
                folderProcessingService.GetFilesZippedAppPath(
                appId: app.Id,
                paths: dmsOperation.Paths);

            return dmsOperation;

        });

    public DmsOperation GetDmsOperation(DmsOperation dmsOperation) =>
        TryCatch(operation: () =>
        {
            ValidateDmsOperationOnGet(inputs: [dmsOperation]);
            LocalApp app = currentAppResolver.ResolveCurrentApp();

            if (dmsOperation.PhysicalFileOnly)
            {
                dmsOperation.Result = fileProcessingService.GetPhysicalFile(appId: app.Id, path: dmsOperation.Path);
                return dmsOperation;
            }

            dmsOperation.Result = IsFilePath(path: dmsOperation.Path)
                ? fileProcessingService.GetAppPath(appId: app.Id, path: dmsOperation.Path, version: dmsOperation.Version)
                : folderProcessingService.GetAppPath(appId: app.Id, path: dmsOperation.Path, search: dmsOperation.Search);

            return dmsOperation;

        });

    public DmsOperation SearchFilesDmsOperation(DmsOperation dmsOperation) =>
        TryCatch(operation: () =>
        {
            ValidateInputs(inputs: [dmsOperation]);
            LocalApp app = currentAppResolver.ResolveCurrentApp();

            dmsOperation.Files =
                fileProcessingService.SearchApp(
                    appId: app.Id,
                    needle: dmsOperation.Needle)
                .Select(selector: ToExternalFile)
                .ToArray();

            return dmsOperation;
        });

    public ValueTask<DmsOperation> UnpackDmsOperationAsync(DmsOperation dmsOperation) =>
        TryCatch(operation: async () =>
        {
            ValidateInputs(inputs: [dmsOperation]);
            LocalApp app = currentAppResolver.ResolveCurrentApp();

            await folderProcessingService.UnpackAppPathAsync(
                appId: app.Id,
                path: dmsOperation.Path,
                content: dmsOperation.Content,
                ignoreArchiveRoot: dmsOperation.IgnoreArchiveRoot);

            return dmsOperation;

        });

    public ValueTask<DmsOperation> SaveDmsOperationAsync(DmsOperation dmsOperation) =>
        TryCatch(operation: async () =>
        {
            ValidateInputs(inputs: [dmsOperation]);
            LocalApp app = currentAppResolver.ResolveCurrentApp();

            if (IsFilePath(path: dmsOperation.Path))
            {
                await fileProcessingService.SaveAppPathAsync(
                    appId: app.Id,
                    path: dmsOperation.Path,
                    content: dmsOperation.Content);
            }
            else
            {
                await folderProcessingService.SaveAppPathAsync(appId: app.Id, path: dmsOperation.Path);
            }

            return dmsOperation;
        });

    public ValueTask<DmsOperation> DropDmsOperationAsync(DmsOperation dmsOperation) =>
        TryCatch(operation: async () =>
        {
            ValidateInputs(inputs: [dmsOperation]);
            LocalApp app = currentAppResolver.ResolveCurrentApp();

            if (IsFilePath(path: dmsOperation.Path))
            {
                await fileProcessingService.DropAppPathAsync(
                    appId: app.Id,
                    path: dmsOperation.Path,
                    version: dmsOperation.Version);
            }
            else
            {
                await folderProcessingService.DropAppPathAsync(appId: app.Id, path: dmsOperation.Path);
            }

            return dmsOperation;
        });

    public ValueTask<DmsOperation> CopyDmsOperationAsync(DmsOperation dmsOperation) =>
        TryCatch(operation: async () =>
        {
            ValidateInputs(inputs: [dmsOperation]);
            LocalApp app = currentAppResolver.ResolveCurrentApp();

            if (IsFilePath(path: dmsOperation.Path))
            {
                await fileProcessingService.CopyAppPathAsync(appId: app.Id, oldPath: dmsOperation.Path, newPath: dmsOperation.NewPath);
            }
            else
            {
                await folderProcessingService.CopyAppPathAsync(appId: app.Id, oldPath: dmsOperation.Path, newPath: dmsOperation.NewPath);
            }

            return dmsOperation;
        });

    public ValueTask<DmsOperation> MoveDmsOperationAsync(DmsOperation dmsOperation) =>
        TryCatch(operation: async () =>
        {
            ValidateInputs(inputs: [dmsOperation]);
            LocalApp app = currentAppResolver.ResolveCurrentApp();

            if (IsFilePath(path: dmsOperation.Path))
            {
                await fileProcessingService.MoveAppPathAsync(appId: app.Id, oldPath: dmsOperation.Path, newPath: dmsOperation.NewPath);
            }
            else
            {
                await folderProcessingService.MoveAppPathAsync(appId: app.Id, oldPath: dmsOperation.Path, newPath: dmsOperation.NewPath);
            }

            return dmsOperation;
        });

    private static bool IsFilePath(string path) =>
        path?
            .Split(separator: '/')
            .LastOrDefault()?
            .Contains(value: '.') == true;

    private static DataFile ToExternalFile(DataFile file) =>
        file is null
            ? null
            : new DataFile
            {
                Id = file.Id,
                FolderId = file.FolderId,
                Name = file.Name,
                Description = file.Description,
                Path = file.Path,
                MimeType = file.MimeType,
                CreatedBy = file.CreatedBy,
                Size = file.Size,
                CreatedOn = file.CreatedOn,
                DeletedOn = file.DeletedOn
            };
}