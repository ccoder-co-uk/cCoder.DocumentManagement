// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System.Threading;

namespace cCoder.DocumentManagement.Dependencies;

internal sealed class FolderIndexingSignalDependency() : SemaphoreSlim(initialCount: 0, maxCount: 1)
{
    internal void Signal()
    {
        try
        {
            Release();
        }
        catch (SemaphoreFullException)
        {
            // A pending crawl already coalesces this notification.
        }
    }

    protected override void Dispose(bool disposing) =>
        base.Dispose(disposing: disposing);
}