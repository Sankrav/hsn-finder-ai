using ErrorOr;
using Sankra.HsnFinder.Api.Models;

namespace Sankra.HsnFinder.Api.Services;

public interface IHsnClassificationService
{
    Task<ErrorOr<HsnClassificationResponse>> ClassifyAsync(
        HsnClassificationRequest request,
        CancellationToken cancellationToken);
}
