using System.ComponentModel.DataAnnotations;

namespace Sankra.HsnFinder.Api.Models;

public sealed record HsnClassificationRequest
{
    [Required]
    [StringLength(200, MinimumLength = 2)]
    public required string ProductName { get; init; }
}
