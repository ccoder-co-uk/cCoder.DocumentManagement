// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System.Threading.Tasks;

using cCoder.Data.Models.DMS;
using FluentAssertions;
using Moq;
using Xunit;

namespace cCoder.Core.Services.Tests.DMS.Processings;

public partial class FolderProcessingServiceTests
{
    [Fact]
    public async Task ShouldSaveApprovedPhysicalMountAndRaiseFolderUpdateEvent()
    {
        // Given
        const string physicalPath = @"\\nas.example.test\";
        Folder persistedFolder = CreateRandomFolder();
        configuration.FolderIndexingMounts = [persistedFolder.Id];
        configuration.FolderIndexingAllowedPaths = [physicalPath];
        currentUser = ToLocalUser(user: TestUsers.WithPrivilege(privilege: "app_admin", appId: persistedFolder.AppId));

        authorizationBrokerMock.Setup(expression: broker => broker.GetCurrentUser())
            .Returns(valueFunction: () => currentUser);

        folderServiceMock.Setup(expression: service => service.GetForUpdate(folderId: persistedFolder.Id, ignoreFilters: true))
            .Returns(value: persistedFolder);

        folderServiceMock.Setup(expression: service => service.UpdateFolderAsync(updatedFolder: persistedFolder))
            .ReturnsAsync(value: persistedFolder);

        Folder request = new() { Id = persistedFolder.Id, PhysicalPath = physicalPath };

        // When
        Folder result = await folderProcessingService.UpdateFolderAsync(updatedFolder: request);

        // Then
        result.PhysicalPath.Should()
            .Be(expected: physicalPath);

        folderEventServiceMock.Verify(
            expression: service => service.RaiseFolderUpdateEventAsync(folder: persistedFolder));
    }
}