using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Cloud.Platforms.Models;
using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Cloud.Platforms.Projects.Extensions;
using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using N3O.Umbraco.Cloud.Platforms.Projects.Options;
using N3O.Umbraco.Content;
using N3O.Umbraco.Context;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations;
using N3O.Umbraco.Giving.Allocations.Lookups;
using N3O.Umbraco.Giving.Allocations.Models;
using N3O.Umbraco.Lookups;
using N3O.Umbraco.Media;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AllocationType = N3O.Umbraco.Cloud.Platforms.Clients.AllocationType;
using FeedbackScheme = N3O.Umbraco.Giving.Allocations.Lookups.FeedbackScheme;
using FundDimensionValues = N3O.Umbraco.Giving.Allocations.Models.FundDimensionValues;

namespace N3O.Umbraco.Cloud.Platforms.Projects;

public class ProjectDonationButtons : IProjectDonationButtons {
    private readonly IBaseCurrencyAccessor _baseCurrencyAccessor;
    private readonly IContentLocator _contentLocator;
    private readonly ILogger<ProjectDonationButtons> _logger;
    private readonly ILookups _lookups;
    private readonly IMediaUrl _mediaUrl;
    private readonly IPlatformsMediaUrlBuilder _mediaUrlBuilder;
    private readonly ProjectsOptions _options;
    private readonly IPriceCalculator _priceCalculator;
    private readonly IProjectRecords _projectRecords;

    public ProjectDonationButtons(IBaseCurrencyAccessor baseCurrencyAccessor,
                                  IContentLocator contentLocator,
                                  ILogger<ProjectDonationButtons> logger,
                                  ILookups lookups,
                                  IMediaUrl mediaUrl,
                                  IPlatformsMediaUrlBuilder mediaUrlBuilder,
                                  IOptions<ProjectsOptions> options,
                                  IPriceCalculator priceCalculator,
                                  IProjectRecords projectRecords) {
        _baseCurrencyAccessor = baseCurrencyAccessor;
        _contentLocator = contentLocator;
        _logger = logger;
        _lookups = lookups;
        _mediaUrl = mediaUrl;
        _mediaUrlBuilder = mediaUrlBuilder;
        _options = options.Value;
        _priceCalculator = priceCalculator;
        _projectRecords = projectRecords;
    }

    public async Task<DonationButton> GetAsync(ProjectContent project, CancellationToken cancellationToken = default) {
        var projectRecord = await _projectRecords.GetAsync(project, cancellationToken);

        if (projectRecord?.IsPublished != true || projectRecord.Schemes.None()) {
            return null;
        }

        EnsureConfigured(nameof(ProjectsOptions.ButtonText), _options.ButtonText);
        EnsureConfigured(nameof(ProjectsOptions.CodeFieldAlias), _options.CodeFieldAlias);

        var allocation = GetAllocation(project, projectRecord);

        if (allocation == null) {
            return null;
        }

        var campaign = _contentLocator.Single<ProjectsContent>()?.Campaign ??
                       throw new Exception("The projects container has no campaign, or its campaign was not found");

        return new DonationButton(project.Content().Key,
                                  project.Title,
                                  _options.ButtonText,
                                  allocation,
                                  project.ToDonationFormContentReq(_mediaUrl, _mediaUrlBuilder),
                                  campaign);
    }

    private void EnsureConfigured(string name, string value) {
        if (!value.HasValue()) {
            throw new Exception($"{ProjectsOptions.SectionName}:{name} is not configured");
        }
    }

    private AllocationIntentWithOptionalValueReq GetAllocation(ProjectContent project, ProjectRecord projectRecord) {
        if (!projectRecord.Schemes.IsSingle()) {
            return Unavailable(project, "its record names more than one feedback scheme");
        }

        var schemeId = projectRecord.Schemes.Single().Id;
        var scheme = _lookups.FindById<FeedbackScheme>(schemeId) ??
                     throw new Exception($"Project {project.Code.Quote()} names feedback scheme {schemeId.Quote()}, which was not found");

        if (scheme.CustomFields.None(x => x.Alias.EqualsInvariant(_options.CodeFieldAlias))) {
            return Unavailable(project, $"feedback scheme {scheme.Name.Quote()} has no {_options.CodeFieldAlias.Quote()} field");
        }

        var fundDimensions = GetFixedFundDimensions(projectRecord.FundDimensions);
        var price = _priceCalculator.InBaseCurrency(scheme.Pricing, fundDimensions);
        var amount = price?.Amount ?? project.Price;

        if (amount <= 0) {
            return Unavailable(project, $"neither feedback scheme {scheme.Name.Quote()} nor its page has a price for it");
        }

        var projectCode = new NewFeedbackIntentCustomFieldReq();
        projectCode.Alias = _options.CodeFieldAlias;
        projectCode.Text = project.Code;

        var allocation = new AllocationIntentWithOptionalValueReq();
        allocation.Type = AllocationType.Feedback;

        allocation.FundDimensions = new OptionalFundDimensionValuesReq();
        allocation.FundDimensions.Dimension1 = fundDimensions.Dimension1?.Name;
        allocation.FundDimensions.Dimension2 = fundDimensions.Dimension2?.Name;
        allocation.FundDimensions.Dimension3 = fundDimensions.Dimension3?.Name;
        allocation.FundDimensions.Dimension4 = fundDimensions.Dimension4?.Name;

        allocation.Feedback = new FeedbackIntentReq();
        allocation.Feedback.New = new NewFeedbackIntentReq();
        allocation.Feedback.New.Scheme = scheme.Id;
        allocation.Feedback.New.CustomFields = new NewFeedbackIntentCustomFieldsReq();
        allocation.Feedback.New.CustomFields.Entries = [projectCode];

        if (price?.Locked != true) {
            allocation.SetValueInBaseCurrency(_baseCurrencyAccessor, amount);
        }

        return allocation;
    }

    private T GetFixed<T>(IReadOnlyList<string> names) where T : FundDimensionValue<T> {
        if (names.IsSingle()) {
            var name = names.Single();

            return _lookups.FindByName<T>(name).SingleOrDefault() ??
                   throw new Exception($"{typeof(T).Name} {name.Quote()} was not found");
        } else {
            return null;
        }
    }

    private FundDimensionValues GetFixedFundDimensions(ProjectRecordFundDimensions fundDimensions) {
        return new FundDimensionValues(GetFixed<FundDimension1Value>(fundDimensions.Dimension1),
                                       GetFixed<FundDimension2Value>(fundDimensions.Dimension2),
                                       GetFixed<FundDimension3Value>(fundDimensions.Dimension3),
                                       GetFixed<FundDimension4Value>(fundDimensions.Dimension4));
    }

    private AllocationIntentWithOptionalValueReq Unavailable(ProjectContent project, string reason) {
        _logger.LogWarning("Project {ProjectCode} has no donation button because {Reason}", project.Code, reason);

        return null;
    }
}
