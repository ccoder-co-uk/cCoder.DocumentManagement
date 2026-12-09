// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System.Threading.Tasks;

using cCoder.DocumentManagement.Brokers;
using cCoder.DocumentManagement.Brokers.Events;
using cCoder.Data.Models.DMS;
using cCoder.Eventing.Models;
using DataFolder = cCoder.Data.Models.DMS.Folder;


namespace cCoder.DocumentManagement.Services.Foundations.Events;

internal partial class FolderEventService(IFolderEventBroker folderEventBroker, IAuthInfoBroker authInfoBroker)
    : IFolderEventService
{
    public ValueTask RaiseFolderAddEventAsync(Folder folder)
=>
        TryCatch(operation: async () =>
        {
            ValidateInputs(inputs: [folder]);

            EventMessage<DataFolder> message = new()
            {
                AuthInfo = new EventAuthInfo { SSOUserId = authInfoBroker.GetCurrentSsoUserId() },
                Data = ToExternalFolder(folder: folder),
            };


            await folderEventBroker.RaiseFolderAddEventAsync(message: message);

        });

    public ValueTask RaiseFolderUpdateEventAsync(Folder folder)
=>
        TryCatch(operation: async () =>
        {
            ValidateInputs(inputs: [folder]);

            EventMessage<DataFolder> message = new()
            {
                AuthInfo = new EventAuthInfo { SSOUserId = authInfoBroker.GetCurrentSsoUserId() },
                Data = ToExternalFolder(folder: folder),
            };


            await folderEventBroker.RaiseFolderUpdateEventAsync(message: message);

        });

    public ValueTask RaiseFolderDeleteEventAsync(Folder folder)
=>
        TryCatch(operation: async () =>
        {
            ValidateInputs(inputs: [folder]);

            EventMessage<DataFolder> message = new()
            {
                AuthInfo = new EventAuthInfo { SSOUserId = authInfoBroker.GetCurrentSsoUserId() },
                Data = ToExternalFolder(folder: folder),
            };


            await folderEventBroker.RaiseFolderDeleteEventAsync(message: message);

        });

    private static DataFolder ToExternalFolder(Folder folder) =>
        folder == null
            ? null
            : new DataFolder
            {
                Id = folder.Id,
                AppId = folder.AppId,
                ParentId = folder.ParentId,
                Name = folder.Name,
                Path = folder.Path,
                PhysicalPath = folder.PhysicalPath,
                DeletedOn = folder.DeletedOn,
            };
}