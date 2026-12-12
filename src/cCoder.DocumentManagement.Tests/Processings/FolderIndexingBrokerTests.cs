// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using cCoder.DocumentManagement.Brokers.Storage;
using FluentAssertions;
using Xunit;


namespace cCoder.Core.Services.Tests.DMS.Processings;

public sealed partial class FolderIndexingBrokerTests
{
    [Theory]
    [InlineData(@"\\nas.example.test\Downloads", "Downloads")]
    [InlineData(@"\\nas.example.test\Downloads\", "Downloads")]
    [InlineData(@"\\nas.example.test\Downloads\Archive", "Archive")]
    public void ShouldSelectDirectoryNameFromUncPath(string path, string expectedName)
    {
        // Given
        FolderIndexingBroker broker = new(scopeFactory: null);

        // When
        string name = broker.SelectDirectoryName(path: path);

        // Then
        name.Should()
            .Be(expected: expectedName);
    }
}