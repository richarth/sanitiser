using Umbraco.Community.Sanitiser.Collections;

namespace Umbraco.Community.Sanitiser.Services;

public interface ISanitisationService
{
    Task Sanitise(SanitisersCollection sanitisers, CancellationToken cancellationToken = default);

    bool IsEnabled();
}
