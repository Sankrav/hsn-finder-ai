namespace Sankra.HsnFinder.Api.Models;

public sealed record HsnClassificationResponse(
    string ProductName,
    string[] Hsn,
    decimal TaxPercentage);
