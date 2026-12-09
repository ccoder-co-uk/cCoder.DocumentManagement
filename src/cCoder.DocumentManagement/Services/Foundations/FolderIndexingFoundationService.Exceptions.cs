// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using System;
using System.Threading.Tasks;

using cCoder.DocumentManagement.Models.Exceptions;

namespace cCoder.DocumentManagement.Services.Foundations;

internal sealed partial class FolderIndexingFoundationService
{
    private static async Task TryCatch(Func<Task> operation)
    {
        try
        {
            await operation();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (ArgumentException innerException)
        {
            throw new DocumentManagementValidationException(innerException: innerException);
        }
        catch (DocumentManagementDependencyException innerException)
        {
            throw new DocumentManagementDependencyException(innerException: innerException);
        }
        catch (Exception innerException)
        {
            throw new DocumentManagementServiceException(innerException: innerException);
        }
    }
}