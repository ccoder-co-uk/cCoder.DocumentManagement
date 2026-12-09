// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System;

namespace cCoder.DocumentManagement.Services.Foundations;

internal sealed partial class FolderIndexingFoundationService
{
    private void ValidateInputs(params object[] inputs)
    {
        _ = inputs;

        if (configuration.FolderIndexingBatchSize is <= 0 ||
            configuration.FolderIndexingBatchDelay < TimeSpan.Zero ||
            configuration.FolderIndexingInterval <= TimeSpan.Zero)
        {
            throw new ArgumentException(message: "Invalid folder indexing throttle settings.");
        }
    }
}