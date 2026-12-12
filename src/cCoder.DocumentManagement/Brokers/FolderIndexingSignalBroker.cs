// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System;
using System.Threading;
using System.Threading.Tasks;

using cCoder.CodeAnalysis.Exposures;
using cCoder.DocumentManagement.Dependencies;

namespace cCoder.DocumentManagement.Brokers;

internal interface IFolderIndexingSignalBroker
{
    void Signal();
    Task WaitAsync(TimeSpan interval, CancellationToken cancellationToken);
}

internal sealed class FolderIndexingSignalBroker(FolderIndexingSignalDependency dependency)
    : IFolderIndexingSignalBroker, IUtilityBroker
{
    public void Signal() =>
        dependency.Signal();

    public Task WaitAsync(TimeSpan interval, CancellationToken cancellationToken) =>
        dependency.WaitAsync(timeout: interval, cancellationToken: cancellationToken);
}