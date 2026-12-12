// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System;
using System.Linq;

using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Web.AcceptanceTests.Tests.DocumentManagement;

public sealed partial class FileControllerTests
{
    [Fact]
    public void Physical_RouteIsRegisteredWithAuthorization()
    {
        // Given
        EndpointDataSource source = fixture.Factory.Services.GetRequiredService<EndpointDataSource>();

        // When
        RouteEndpoint[] endpoints = source.Endpoints
            .OfType<RouteEndpoint>()
            .Where(predicate: endpoint =>
                endpoint.Metadata.GetMetadata<ControllerActionDescriptor>()?.MethodInfo.Name == "GetPhysical")
            .ToArray();

        // Then
        endpoints.Should()
            .Contain(predicate: endpoint =>
                endpoint.RoutePattern.RawText.Contains(value: "File/Physical(", comparisonType: StringComparison.OrdinalIgnoreCase)
                && endpoint.Metadata.GetMetadata<IAuthorizeData>() != null);
    }
}