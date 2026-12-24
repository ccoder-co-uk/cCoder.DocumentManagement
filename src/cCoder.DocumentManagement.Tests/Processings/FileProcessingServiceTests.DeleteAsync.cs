// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System;
using System.Linq;
using System.Threading.Tasks;

using Moq;
using Xunit;


namespace cCoder.Core.Services.Tests.DMS.Processings;

public partial class FileProcessingServiceTests
{
    [Fact]
    public async Task ShouldDelegateToFoundationServiceWhenDeleteAsync()
    {
        // Given
        Guid id = Guid.NewGuid();
        cCoder.Data.Models.DMS.File file = CreateRandomFile(id: id);

        fileServiceMock.Setup(expression: x => x.GetAll(ignoreFilters: true))
            .Returns(value: new[] { file }.AsQueryable());

        fileEventServiceMock
            .Setup(expression: x => x.RaiseFileDeleteEventAsync(entity: file))
            .Returns(value: ValueTask.CompletedTask);

        fileContentProcessingServiceMock
            .Setup(expression: x => x.DeleteAllForFileAsync(fileId: id))
            .Returns(value: ValueTask.CompletedTask);

        fileServiceMock.Setup(expression: x => x.DeleteAsync(fileId: id))
            .Returns(value: ValueTask.CompletedTask);

        // When
        await fileProcessingService.DeleteAsync(fileId: id);

        // Then
        fileServiceMock.Verify(expression: x => x.GetAll(ignoreFilters: true), times: Times.Once);
        fileServiceMock.Verify(expression: x => x.DeleteAsync(fileId: id), times: Times.Once);

        fileEventServiceMock.Verify(
            expression: x => x.RaiseFileDeleteEventAsync(entity: file),
            times: Times.Once);

        fileContentProcessingServiceMock.Verify(
            expression: x => x.DeleteAllForFileAsync(fileId: id),
            times: Times.Once);

        fileServiceMock.VerifyNoOtherCalls();
        fileEventServiceMock.VerifyNoOtherCalls();
        fileContentProcessingServiceMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ShouldDeleteFileContentsBeforeDeletingFileWhenDeleteAsync()
    {
        // Given
        Guid id = Guid.NewGuid();
        cCoder.Data.Models.DMS.File file = CreateRandomFile(id: id);
        MockSequence sequence = new();

        fileServiceMock.Setup(expression: x => x.GetAll(ignoreFilters: true))
            .Returns(value: new[] { file }.AsQueryable());

        fileEventServiceMock
            .InSequence(sequence: sequence)
            .Setup(expression: x => x.RaiseFileDeleteEventAsync(entity: file))
            .Returns(value: ValueTask.CompletedTask);

        fileContentProcessingServiceMock
            .InSequence(sequence: sequence)
            .Setup(expression: x => x.DeleteAllForFileAsync(fileId: id))
            .Returns(value: ValueTask.CompletedTask);

        fileServiceMock
            .InSequence(sequence: sequence)
            .Setup(expression: x => x.DeleteAsync(fileId: id))
            .Returns(value: ValueTask.CompletedTask);

        // When
        await fileProcessingService.DeleteAsync(fileId: id);

        // Then

        fileContentProcessingServiceMock.Verify(
            expression: x => x.DeleteAllForFileAsync(fileId: id),
            times: Times.Once);

        fileServiceMock.Verify(expression: x => x.DeleteAsync(fileId: id), times: Times.Once);
    }

    [Fact]
    public async Task ShouldDeleteAppPathFileContentsBeforeDeletingFileWhenDropAppPathAsync()
    {
        // Given
        const int appId = 1;
        const string path = "root/file.txt";
        cCoder.Data.Models.DMS.File file = CreateRandomFile(appId: appId, path: path);
        MockSequence sequence = new();

        currentUser = ToLocalUser(user: TestUsers.WithPrivilege(privilege: "app_admin", appId: appId));

        authorizationBrokerMock.Setup(expression: x => x.GetCurrentUser())
            .Returns(valueFunction: () => currentUser);

        fileServiceMock
            .Setup(expression: x => x.GetByPathWithFolderRolesAndContents(
                appId: appId,
                path: path,
                ignoreFilters: true))
            .Returns(value: file);

        fileServiceMock
            .InSequence(sequence: sequence)
            .Setup(expression: x => x.GetAll(ignoreFilters: true))
            .Returns(value: new[] { file }.AsQueryable());

        fileEventServiceMock
            .InSequence(sequence: sequence)
            .Setup(expression: x => x.RaiseFileDeleteEventAsync(entity: file))
            .Returns(value: ValueTask.CompletedTask);

        fileContentProcessingServiceMock
            .InSequence(sequence: sequence)
            .Setup(expression: x => x.DeleteAllForFileAsync(fileId: file.Id))
            .Returns(value: ValueTask.CompletedTask);

        fileServiceMock
            .InSequence(sequence: sequence)
            .Setup(expression: x => x.DeleteAsync(fileId: file.Id))
            .Returns(value: ValueTask.CompletedTask);

        // When
        await fileProcessingService.DropAppPathAsync(appId: appId, path: path, version: 0);

        // Then

        fileContentProcessingServiceMock.Verify(
            expression: x => x.DeleteAllForFileAsync(fileId: file.Id),
            times: Times.Once);

        fileServiceMock.Verify(expression: x => x.DeleteAsync(fileId: file.Id), times: Times.Once);
    }

}