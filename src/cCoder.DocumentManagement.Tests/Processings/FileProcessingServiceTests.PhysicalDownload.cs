// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System;
using System.IO;
using System.Security;
using System.Text;

using cCoder.Data.Models.DMS;
using cCoder.DocumentManagement.Models;
using cCoder.DocumentManagement.Models.Exceptions;
using FluentAssertions;
using Moq;
using Xunit;

namespace cCoder.Core.Services.Tests.DMS.Processings;

public partial class FileProcessingServiceTests
{
    [Fact]
    public void ShouldDenyPhysicalFileToGuestWithAppAdminRole()
    {
        // Given
        currentUser = ToLocalUser(user: TestUsers.WithPrivilege(privilege: "app_admin", appId: 1));
        configuration.FolderIndexingAllowedPaths = [@"\\nas.example.test\"];
        currentUser.Id = "Guest";

        authorizationBrokerMock.Setup(expression: broker => broker.GetCurrentUser())
            .Returns(valueFunction: () => currentUser);

        folderServiceMock.Setup(expression: service => service.GetByPathWithRoles(
            appId: 1, path: "nas/docs", ignoreFilters: false))
            .Returns(value: new Folder { AppId = 1, PhysicalPath = @"\\nas.example.test\Docs" });

        // When
        Action download = () => fileProcessingService.GetPhysicalFile(appId: 1, path: "nas/docs/readme.txt");

        // Then
        download.Should()
            .Throw<DocumentManagementServiceException>()
            .WithInnerException<SecurityException>();

        physicalFileBrokerMock.VerifyNoOtherCalls();
    }

    [Fact]
    public void ShouldStreamPhysicalFileFromAnApprovedShare()
    {
        // Given
        const string root = @"\\nas.example.test\";
        const string directory = @"\\nas.example.test\Docs";
        const string physicalFile = @"\\nas.example.test\Docs\README";
        const string path = "nas/docs/README";
        configuration.FolderIndexingAllowedPaths = [root];
        currentUser = ToLocalUser(user: TestUsers.WithPrivilege(privilege: "app_admin", appId: 1));

        authorizationBrokerMock.Setup(expression: broker => broker.GetCurrentUser())
            .Returns(valueFunction: () => currentUser);

        folderServiceMock.Setup(expression: service => service.GetByPathWithRoles(
            appId: 1, path: "nas/docs", ignoreFilters: false))
            .Returns(value: new Folder { AppId = 1, PhysicalPath = directory });

        physicalFileBrokerMock.Setup(expression: broker => broker.GetFullPath(path: directory))
            .Returns(value: directory);

        physicalFileBrokerMock.Setup(expression: broker => broker.CombinePath(directory: directory, name: "README"))
            .Returns(value: physicalFile);

        physicalFileBrokerMock.Setup(expression: broker => broker.GetAttributes(path: directory))
            .Returns(value: FileAttributes.Directory);

        physicalFileBrokerMock.Setup(expression: broker => broker.GetAttributes(path: physicalFile))
            .Returns(value: FileAttributes.Normal);

        physicalFileBrokerMock.Setup(expression: broker => broker.OpenRead(path: physicalFile))
            .Returns(value: new MemoryStream(buffer: Encoding.UTF8.GetBytes(s: "NAS file")));

        // When
        DMSResult result = fileProcessingService.GetPhysicalFile(appId: 1, path: path);

        // Then
        using StreamReader reader = new(stream: result.Data, encoding: Encoding.UTF8);

        reader.ReadToEnd()
            .Should()
            .Be(expected: "NAS file");

        result.IsPrivate.Should()
            .BeTrue();
    }

    [Fact]
    public void ShouldDenyPhysicalFileWithoutFolderPermission()
    {
        // Given
        const string directory = @"\\nas.example.test\Docs";
        const string path = "nas/docs/readme.txt";
        configuration.FolderIndexingAllowedPaths = [@"\\nas.example.test\"];

        authorizationBrokerMock.Setup(expression: broker => broker.GetCurrentUser())
            .Returns(valueFunction: () => currentUser);

        folderServiceMock.Setup(expression: service => service.GetByPathWithRoles(
            appId: 1, path: "nas/docs", ignoreFilters: false))
            .Returns(value: new Folder { AppId = 1, PhysicalPath = directory, Roles = [] });

        // When
        Action download = () => fileProcessingService.GetAppPath(appId: 1, path: path, version: 0);

        // Then
        download.Should()
            .Throw<DocumentManagementServiceException>()
            .WithInnerException<SecurityException>();

        physicalFileBrokerMock.VerifyNoOtherCalls();
    }

    [Fact]
    public void ShouldListPhysicalFileNamesUnderAuthorizedFolder()
    {
        // Given
        const string directory = @"\\nas.example.test\Docs";
        Folder folder = new() { Id = Guid.NewGuid(), AppId = 1, Path = "nas/docs", PhysicalPath = directory };
        configuration.FolderIndexingAllowedPaths = [@"\\nas.example.test\"];
        currentUser = ToLocalUser(user: TestUsers.WithPrivilege(privilege: "app_admin", appId: 1));

        authorizationBrokerMock.Setup(expression: broker => broker.GetCurrentUser())
            .Returns(valueFunction: () => currentUser);

        folderServiceMock.Setup(expression: service => service.GetWithRoles(folderId: folder.Id, ignoreFilters: false))
            .Returns(value: folder);

        physicalFileBrokerMock.Setup(expression: broker => broker.GetFullPath(path: directory))
            .Returns(value: directory);

        physicalFileBrokerMock.Setup(expression: broker => broker.GetAttributes(path: directory))
            .Returns(value: FileAttributes.Directory);

        physicalFileBrokerMock.Setup(expression: broker => broker.EnumerateFileNames(path: directory))
            .Returns(value: ["first.txt", "second.txt"]);

        // When
        cCoder.Data.Models.DMS.File[] files = fileProcessingService.GetPhysicalFiles(folderId: folder.Id, offset: 1);

        // Then
        files.Should()
            .ContainSingle()
            .Which.Path.Should()
            .Be(expected: "nas/docs/second.txt");

        physicalFileBrokerMock.Verify(
            expression: broker => broker.OpenRead(path: It.IsAny<string>()),
            times: Times.Never);
    }
}