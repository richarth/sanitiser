using Umbraco.Cms.Core.Composing;
using Umbraco.Community.Sanitiser.Sanitisers;

namespace Umbraco.Community.Sanitiser.Collections;

public class
    SanitisersCollectionBuilder : LazyCollectionBuilderBase<SanitisersCollectionBuilder, SanitisersCollection,
    ISanitiser>
{
    protected override SanitisersCollectionBuilder This => this;
}
