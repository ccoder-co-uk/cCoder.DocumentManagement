// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System;
using System.Threading.Tasks;

using cCoder.Data.Models.DMS;
using cCoder.Eventing.Models;
using Moq;
using Xunit;

namespace cCoder.Core.Services.Tests.DMS.Foundations.Events;

public partial class FolderEventServiceTests
{
    [Fact]
    public async Task ShouldPreservePhysicalPathOnFolderUpdateEvent()
    {
        // Given
        Folder folder = new()
        {
            Id = Guid.NewGuid(),
            AppId = 1,
            Name = "Nas",
            Path = "nas",
            PhysicalPath = @"\\nas.example.test\"
        };

        folderEventBrokerMock
            .Setup(expression: broker => broker.RaiseFolderUpdateEventAsync(
                message: It.IsAny<EventMessage<Folder>>()))
            .Returns(value: ValueTask.CompletedTask);

        // When
        await service.RaiseFolderUpdateEventAsync(folder: folder);

        // Then
        folderEventBrokerMock.Verify(expression: broker => broker.RaiseFolderUpdateEventAsync(
            message: It.Is<EventMessage<Folder>>(match: message =>
                message.Data.Id == folder.Id &&
                message.Data.Path == folder.Path &&
                message.Data.PhysicalPath == folder.PhysicalPath)), times: Times.Once);
    }
}