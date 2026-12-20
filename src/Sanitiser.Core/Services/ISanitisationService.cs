using Umbraco.Community.Sanitiser.Collections;

namespace Umbraco.Community.Sanitiser.Services;

public interface ISanitisationService
{
    public Task Sanitise(SanitisersCollection sanitisers, CancellationToken cancellationToken = default);

    public bool IsEnabled();
}
