using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Umbraco.Community.Sanitiser.Configuration;

namespace Umbraco.Community.Sanitiser.Replacement;

public class TemplatePersonalDataReplacer : IPersonalDataReplacer
{
    private const string IndexToken = "{index}";

    private readonly TemplateReplacementOptions _options;

    public TemplatePersonalDataReplacer(
        IOptions<TemplateReplacementOptions> options,
        ILogger<TemplatePersonalDataReplacer>? logger = null)
    {
        _options = options.Value;
        WarnIfNotUnique(_options, logger ?? NullLogger<TemplatePersonalDataReplacer>.Instance);
    }

    public Task<PersonalData> Replace(PersonalData original, int index, CancellationToken cancellationToken = default)
        => Task.FromResult(Apply(_options, index));

    /// <summary>
    /// Builds the replacement for a record by filling <c>{index}</c> into each configured template. Shared with
    /// replacer packages (for example Sanitiser.AI) so their fallback values honour the same configuration.
    /// </summary>
    public static PersonalData Apply(TemplateReplacementOptions options, int index)
    {
        var indexValue = index.ToString();

        return new PersonalData(
            options.NameTemplate.Replace(IndexToken, indexValue),
            options.EmailTemplate.Replace(IndexToken, indexValue),
            options.UserNameTemplate.Replace(IndexToken, indexValue));
    }

    /// <summary>
    /// Logs a warning for each email/username template that lacks <c>{index}</c>. Those values are unique per
    /// record in Umbraco, so without the token every record would get an identical value and all but the first
    /// would fail to save.
    /// </summary>
    public static void WarnIfNotUnique(TemplateReplacementOptions options, ILogger logger)
    {
        WarnIfNotUnique(logger, nameof(TemplateReplacementOptions.EmailTemplate), options.EmailTemplate);
        WarnIfNotUnique(logger, nameof(TemplateReplacementOptions.UserNameTemplate), options.UserNameTemplate);
    }

    private static void WarnIfNotUnique(ILogger logger, string templateName, string template)
    {
        if (!template.Contains(IndexToken, StringComparison.Ordinal))
        {
            logger.LogWarning(
                "Sanitiser:Replacement:{templateName} ('{template}') does not contain {token}, so every record " +
                "would be given the same value. Records with a unique email/username constraint will fail to " +
                "save after the first.", templateName, template, IndexToken);
        }
    }
}
