// ---------------------------------------------------------------
// Copyright (c) Paul.Ward@ccoder.co.uk
// ---------------------------------------------------------------

using Microsoft.AspNetCore.Http;

using System;
using System.Linq;
using System.Threading.Tasks;

using cCoder.CodeAnalysis.Exposures;
using cCoder.DocumentManagement.Brokers.Loggings;
using cCoder.DocumentManagement.Models.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Formatter;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using LocalFile = cCoder.Data.Models.DMS.File;


namespace cCoder.DocumentManagement.Exposures.Controllers;

public partial class FileController(
    IFileManager service,
    ILoggingBroker loggingBroker
) : ODataController, ICompositionExposure
{

    [HttpGet]
    [Authorize]
    [ActionName("Physical")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult GetPhysical([FromODataUri] Guid folderId, [FromODataUri] int offset)
    {
        try
        {
            return Ok(value: service.GetPhysicalFiles(folderId: folderId, offset: offset));
        }
        catch (DocumentManagementServiceException exception) when (exception.InnerException is System.Security.SecurityException)
        {
            loggingBroker.LogWarning(exception: exception, message: "Physical file listing authorization failed.");

            return StatusCode(statusCode: StatusCodes.Status403Forbidden, value: "Authorization failed.");
        }
        catch (DocumentManagementValidationException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Physical file listing request was rejected.");

            return BadRequest(error: "The document management request is invalid.");
        }
        catch (Exception exception)
        {
            loggingBroker.LogError(exception: exception, message: "Physical file listing failed.");

            return StatusCode(statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    [HttpGet]
    [EnableQuery(
        AllowedArithmeticOperators = AllowedArithmeticOperators.All,
        AllowedFunctions = AllowedFunctions.AllFunctions,
        AllowedLogicalOperators = AllowedLogicalOperators.All,
        AllowedQueryOptions = AllowedQueryOptions.All,
        MaxAnyAllExpressionDepth = 5,
        MaxExpansionDepth = 5
    )]
    [ActionName("Get")]
    public IActionResult GetAll(ODataQueryOptions<LocalFile> queryOptions)
    {
        try
        {
            IQueryable<LocalFile> result = service.GetAll();
            loggingBroker.LogInformation(message: "Controller request succeeded.");

            return Ok(value: result);
        }
        catch (DocumentManagementValidationException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller request was rejected.");

            return BadRequest(error: "The document management request is invalid.");
        }
        catch (ArgumentException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller request was rejected.");

            return BadRequest(error: "The request is invalid.");
        }
        catch (System.Security.Authentication.AuthenticationException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller authentication failed.");

            return Unauthorized(value: "Authentication failed.");
        }
        catch (UnauthorizedAccessException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller authorization failed.");

            return StatusCode(statusCode: StatusCodes.Status403Forbidden, value: "Authorization failed.");
        }
        catch (System.Security.SecurityException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller authorization failed.");

            return StatusCode(statusCode: StatusCodes.Status403Forbidden, value: "Authorization failed.");
        }
        catch (Exception exception)
        {
            loggingBroker.LogError(exception: exception, message: "Controller request failed.");

            return StatusCode(statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    [HttpGet]
    [AllowAnonymous]
    [EnableQuery(
        AllowedArithmeticOperators = AllowedArithmeticOperators.All,
        AllowedFunctions = AllowedFunctions.AllFunctions,
        AllowedLogicalOperators = AllowedLogicalOperators.All,
        AllowedQueryOptions = AllowedQueryOptions.All,
        MaxAnyAllExpressionDepth = 3,
        MaxExpansionDepth = 3
    )]
    public IActionResult Get([FromRoute] Guid key)
    {
        try
        {
            LocalFile result = service.Get(fileId: key);

            if (result is null)
            {
                loggingBroker.LogWarning(message: "Controller resource was not found.");

                return NotFound();
            }

            loggingBroker.LogInformation(message: "Controller request succeeded.");
            return Ok(value: result);
        }
        catch (DocumentManagementValidationException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller request was rejected.");

            return BadRequest(error: "The document management request is invalid.");
        }
        catch (ArgumentException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller request was rejected.");

            return BadRequest(error: "The request is invalid.");
        }
        catch (System.Security.Authentication.AuthenticationException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller authentication failed.");

            return Unauthorized(value: "Authentication failed.");
        }
        catch (UnauthorizedAccessException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller authorization failed.");

            return StatusCode(statusCode: StatusCodes.Status403Forbidden, value: "Authorization failed.");
        }
        catch (System.Security.SecurityException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller authorization failed.");

            return StatusCode(statusCode: StatusCodes.Status403Forbidden, value: "Authorization failed.");
        }
        catch (Exception exception)
        {
            loggingBroker.LogError(exception: exception, message: "Controller request failed.");

            return StatusCode(statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    [HttpPost]
    [EnableQuery(
        AllowedArithmeticOperators = AllowedArithmeticOperators.All,
        AllowedFunctions = AllowedFunctions.AllFunctions,
        AllowedLogicalOperators = AllowedLogicalOperators.All,
        AllowedQueryOptions = AllowedQueryOptions.All,
        MaxAnyAllExpressionDepth = 5,
        MaxExpansionDepth = 5
    )]
    public async Task<IActionResult> Post([FromBody] LocalFile entity)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                loggingBroker.LogWarning(message: "Controller request model was invalid.");

                return BadRequest(error: "The request is invalid.");
            }

            LocalFile addedFile = await service.AddFileAsync(newFile: entity);
            loggingBroker.LogInformation(message: "Controller request succeeded.");

            return StatusCode(statusCode: StatusCodes.Status201Created, value: addedFile);
        }
        catch (DocumentManagementValidationException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller request was rejected.");

            return BadRequest(error: "The document management request is invalid.");
        }
        catch (ArgumentException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller request was rejected.");

            return BadRequest(error: "The request is invalid.");
        }
        catch (System.Security.Authentication.AuthenticationException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller authentication failed.");

            return Unauthorized(value: "Authentication failed.");
        }
        catch (UnauthorizedAccessException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller authorization failed.");

            return StatusCode(statusCode: StatusCodes.Status403Forbidden, value: "Authorization failed.");
        }
        catch (System.Security.SecurityException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller authorization failed.");

            return StatusCode(statusCode: StatusCodes.Status403Forbidden, value: "Authorization failed.");
        }
        catch (Exception exception)
        {
            loggingBroker.LogError(exception: exception, message: "Controller request failed.");

            return StatusCode(statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    [HttpPut]
    [EnableQuery(
        AllowedArithmeticOperators = AllowedArithmeticOperators.All,
        AllowedFunctions = AllowedFunctions.AllFunctions,
        AllowedLogicalOperators = AllowedLogicalOperators.All,
        AllowedQueryOptions = AllowedQueryOptions.All,
        MaxAnyAllExpressionDepth = 5,
        MaxExpansionDepth = 5
    )]
    public async Task<IActionResult> Put([FromRoute] Guid key, [FromBody] LocalFile entity)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                loggingBroker.LogWarning(message: "Controller request model was invalid.");

                return BadRequest(error: "The request is invalid.");
            }

            entity.Id = key;

            LocalFile result = await service.UpdateFileAsync(updatedFile: entity);
            loggingBroker.LogInformation(message: "Controller request succeeded.");

            return Ok(value: result);
        }
        catch (DocumentManagementValidationException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller request was rejected.");

            return BadRequest(error: "The document management request is invalid.");
        }
        catch (ArgumentException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller request was rejected.");

            return BadRequest(error: "The request is invalid.");
        }
        catch (System.Security.Authentication.AuthenticationException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller authentication failed.");

            return Unauthorized(value: "Authentication failed.");
        }
        catch (UnauthorizedAccessException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller authorization failed.");

            return StatusCode(statusCode: StatusCodes.Status403Forbidden, value: "Authorization failed.");
        }
        catch (System.Security.SecurityException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller authorization failed.");

            return StatusCode(statusCode: StatusCodes.Status403Forbidden, value: "Authorization failed.");
        }
        catch (Exception exception)
        {
            loggingBroker.LogError(exception: exception, message: "Controller request failed.");

            return StatusCode(statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    [HttpDelete]
    public async Task<IActionResult> Delete([FromRoute] Guid key)
    {
        try
        {
            await service.DeleteAsync(fileId: key);
            loggingBroker.LogInformation(message: "Controller request succeeded.");

            return NoContent();
        }
        catch (DocumentManagementValidationException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller request was rejected.");

            return BadRequest(error: "The document management request is invalid.");
        }
        catch (ArgumentException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller request was rejected.");

            return BadRequest(error: "The request is invalid.");
        }
        catch (System.Security.Authentication.AuthenticationException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller authentication failed.");

            return Unauthorized(value: "Authentication failed.");
        }
        catch (UnauthorizedAccessException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller authorization failed.");

            return StatusCode(statusCode: StatusCodes.Status403Forbidden, value: "Authorization failed.");
        }
        catch (System.Security.SecurityException exception)
        {
            loggingBroker.LogWarning(exception: exception, message: "Controller authorization failed.");

            return StatusCode(statusCode: StatusCodes.Status403Forbidden, value: "Authorization failed.");
        }
        catch (Exception exception)
        {
            loggingBroker.LogError(exception: exception, message: "Controller request failed.");

            return StatusCode(statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}