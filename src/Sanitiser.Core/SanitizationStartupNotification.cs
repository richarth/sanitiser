using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Community.Sanitiser.Collections;
using Umbraco.Community.Sanitiser.Services;

namespace Umbraco.Community.Sanitiser;

public class SanitizationStartupNotification(
    ISanitisationService sanitizationService,
    SanitisersCollection sanitisers)
    : INotificationAsyncHandler<UmbracoApplicationStartingNotification>
{
    public async Task HandleAsync(UmbracoApplicationStartingNotification notification, CancellationToken cancellationToken)
    {
        await sanitizationService.Sanitise(sanitisers, cancellationToken);
    }
}
