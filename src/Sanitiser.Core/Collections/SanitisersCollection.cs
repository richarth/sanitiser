using Umbraco.Cms.Core.Composing;
using Umbraco.Community.Sanitiser.Sanitisers;

namespace Umbraco.Community.Sanitiser.Collections;

public class SanitisersCollection(Func<IEnumerable<ISanitiser>> items)
    : BuilderCollectionBase<ISanitiser>(items);
