using ErrorOr;
using Microsoft.AspNetCore.Mvc;
using Sankra.HsnFinder.Api.Models;
using Sankra.HsnFinder.Api.Services;

namespace Sankra.HsnFinder.Api.Controllers;

[ApiController]
[Route("api/hsn-classifications")]
public sealed class HsnClassificationsController : ControllerBase
{
    private const string InvalidProviderResponseCode = "HsnClassification.InvalidProviderResponse";
    private const string ProviderTimeoutCode = "HsnClassification.ProviderTimeout";
    private const string ProviderUnavailableCode = "HsnClassification.ProviderUnavailable";
    private const string CancelledCode = "HsnClassification.Cancelled";

    private readonly IHsnClassificationService _classificationService;

    public HsnClassificationsController(IHsnClassificationService classificationService)
    {
        _classificationService = classificationService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(HsnClassificationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status504GatewayTimeout)]
    public async Task<ActionResult<HsnClassificationResponse>> ClassifyAsync(
        [FromBody] HsnClassificationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _classificationService.ClassifyAsync(request, cancellationToken);
        if (!result.IsError)
            return Ok(result.Value);

        return ToActionResult(result.Errors);
    }

    private ActionResult<HsnClassificationResponse> ToActionResult(IEnumerable<Error> errors)
    {
        var errorList = errors.ToArray();
        if (errorList.Length == 0)
        {
            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "An unexpected classification error occurred.");
        }

        if (errorList.Any(static error => error.Type == ErrorType.Validation))
        {
            var validationErrors = errorList
                .Where(static error => error.Type == ErrorType.Validation)
                .GroupBy(static error => GetValidationKey(error.Code))
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(static error => error.Description).ToArray());

            var problem = new ValidationProblemDetails(validationErrors)
            {
                Status = StatusCodes.Status400BadRequest,
            };

            return new BadRequestObjectResult(problem);
        }

        var primaryError = errorList[0];
        return primaryError.Code switch
        {
            ProviderTimeoutCode => Problem(
                statusCode: StatusCodes.Status504GatewayTimeout,
                title: "The AI provider timed out.",
                detail: primaryError.Description),
            InvalidProviderResponseCode or ProviderUnavailableCode => Problem(
                statusCode: StatusCodes.Status502BadGateway,
                title: "The AI provider returned an invalid response.",
                detail: primaryError.Description),
            CancelledCode => Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "The request was cancelled.",
                detail: primaryError.Description),
            _ => Problem(
                statusCode: StatusCodes.Status502BadGateway,
                title: "The AI provider returned an invalid response.",
                detail: primaryError.Description),
        };
    }

    private static string GetValidationKey(string errorCode)
        => errorCode.EndsWith("InvalidProductName", StringComparison.Ordinal)
            ? nameof(HsnClassificationRequest.ProductName)
            : errorCode;
}
