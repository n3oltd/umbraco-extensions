using N3O.Umbraco.Templates;
using N3O.Umbraco.Templates.Models;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace N3O.Umbraco.Cloud.Platforms.Templates;

public class PersonalLinkMergeModelProvider : MergeModelsProvider {
    private readonly IPersonalLinkRecords _personalLinkRecords;

    public PersonalLinkMergeModelProvider(IPersonalLinkRecords personalLinkRecords) {
        _personalLinkRecords = personalLinkRecords;
    }

    public override Task<bool> IsProviderForAsync(IPublishedContent content) => Task.FromResult(true);

    protected override async Task PopulateModelsAsync(IPublishedContent content,
                                                      Dictionary<string, object> mergeModels,
                                                      CancellationToken cancellationToken = default) {
        foreach (var (key, model) in await _personalLinkRecords.GetModelsAsync()) {
            mergeModels[key] = PlainText.ForModel(model);
        }
    }
}
