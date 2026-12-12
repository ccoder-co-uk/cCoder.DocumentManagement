// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System;
using System.Threading.Tasks;
using cCoder.DocumentManagement.Models.Exceptions;

using System.Security;
using cCoder.Data.Models.DMS;
using FluentAssertions;
using Moq;
using Xunit;
using DataFolder = cCoder.Data.Models.DMS.Folder;


namespace cCoder.Core.Services.Tests.DMS.Foundations;

public partial class FolderServiceTests
{
    [Fact]
    public async Task ShouldDelegateToBrokerWhenUserIsAuthorizedForAddAsync()
    {
        // Given
        Folder folder = CreateRandomFolder(appId: 7);

        Folder submitted = null;

        folderBrokerMock.Setup(expression: x => x.SelectAppId(folder: It.IsAny<DataFolder>()))
            .Returns(value: (int?)7);

        authorizationBrokerMock.Setup(expression: x => x.GetCurrentUser())
            .Returns(value: CreateAuthorizedUser(appId: 7, privilege: "Folder_create"));

        folderBrokerMock
            .Setup(expression: x =>
                x.InsertFolderAsync(newFolder: It.Is<DataFolder>(match: candidate => !ReferenceEquals(objA: candidate, objB: folder)))
            )
            .Callback<DataFolder>(action: candidate =>
                submitted = new Folder
                {
                    Id = candidate.Id,
                    AppId = candidate.AppId,
                    ParentId = candidate.ParentId,
                    Name = candidate.Name,
                    Path = candidate.Path,
                    PhysicalPath = candidate.PhysicalPath,
                    DeletedOn = candidate.DeletedOn,
                }
            )
            .ReturnsAsync(valueFunction: (DataFolder value) => value);

        // When
        Folder result = await folderService.AddFolderAsync(newFolder: folder);

        // Then
        result.Should()
            .BeSameAs(expected: folder);

        submitted.Should()
            .NotBeNull();

        submitted.Should()
            .NotBeSameAs(unexpected: folder);

        result.Should()
            .NotBeSameAs(unexpected: submitted);

        submitted
            .Should()
            .BeEquivalentTo(expectation: folder, config: options => options.Excluding(expression: candidate => candidate.Id));

        result
            .Should()
            .BeEquivalentTo(expectation: folder, config: options => options.Excluding(expression: candidate => candidate.Id));

        folderBrokerMock.Verify(
            expression: x => x.InsertFolderAsync(newFolder: It.Is<DataFolder>(match: candidate => !ReferenceEquals(objA: candidate, objB: folder))),
            times: Times.Once
        );

        folderBrokerMock.Verify(expression: x => x.SelectAppId(folder: It.IsAny<DataFolder>()), times: Times.AtMostOnce());
        folderBrokerMock.VerifyNoOtherCalls();
        authorizationBrokerMock.Verify(expression: x => x.GetCurrentUser(), times: Times.Once);
        authorizationBrokerMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ShouldThrowSecurityExceptionWhenUserLacksCreatePrivilegeForAddAsync()
    {
        // Given
        Folder folder = CreateRandomFolder(appId: 7);

        authorizationBrokerMock.Setup(expression: x => x.GetCurrentUser())
            .Returns(value: null);

        // When
        Func<Task> action = async () => await folderService.AddFolderAsync(newFolder: folder);

        // Then
        await action.Should()
            .ThrowAsync<DocumentManagementServiceException>()
            .WithInnerException(innerException: typeof(SecurityException));

        folderBrokerMock.Verify(expression: x => x.SelectAppId(folder: It.IsAny<DataFolder>()), times: Times.AtMostOnce());
        folderBrokerMock.VerifyNoOtherCalls();
        authorizationBrokerMock.Verify(expression: x => x.GetCurrentUser(), times: Times.Once);
        authorizationBrokerMock.VerifyNoOtherCalls();
    }

}