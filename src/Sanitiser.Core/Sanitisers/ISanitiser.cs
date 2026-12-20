using Umbraco.Cms.Core.Composing;

namespace Umbraco.Community.Sanitiser.Sanitisers;

public interface ISanitiser : IDiscoverable
{
    Task Sanitise(SanitisationContext context);

    bool IsEnabled();
}
