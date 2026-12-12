// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System;
using System.Collections.Generic;

using cCoder.CodeAnalysis.Exposures;
using cCoder.DocumentManagement.Dependencies;

namespace cCoder.DocumentManagement.Brokers;

internal interface ISmbNetworkIdentityBroker
{
    TResult Run<TResult>(Func<TResult> operation);
    IEnumerable<string> Enumerate(Func<IEnumerable<string>> operation);
}

internal sealed class SmbNetworkIdentityBroker(SmbNetworkIdentityDependency dependency)
    : ISmbNetworkIdentityBroker, IUtilityBroker
{
    public TResult Run<TResult>(Func<TResult> operation) =>
        dependency.Run(operation: operation);

    public IEnumerable<string> Enumerate(Func<IEnumerable<string>> operation) =>
        dependency.Enumerate(operation: operation);
}