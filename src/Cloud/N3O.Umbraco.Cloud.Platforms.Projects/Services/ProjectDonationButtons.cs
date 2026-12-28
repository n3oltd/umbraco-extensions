using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Cloud.Platforms.Models;
using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Cloud.Platforms.Projects.Extensions;
using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using N3O.Umbraco.Cloud.Platforms.Projects.Options;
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
    private const string ProjectCodeAlias = "projectCode";

    private readonly IBaseCurrencyAccessor _baseCurrencyAccessor;
    private readonly ILogger<ProjectDonationButtons> _logger;
    private readonly ILookups _lookups;
    private readonly IMediaUrl _mediaUrl;
    private readonly IPlatformsMediaUrlBuilder _mediaUrlBuilder;
    private readonly ProjectsOptions _options;
    private readonly IPriceCalculator _priceCalculator;
    private readonly IProjectRecords _projectRecords;

    public ProjectDonationButtons(IBaseCurrencyAccessor baseCurrencyAccessor,
                                  ILogger<ProjectDonationButtons> logger,
                                  ILookups lookups,
                                  IMediaUrl mediaUrl,
                                  IPlatformsMediaUrlBuilder mediaUrlBuilder,
                                  IOptions<ProjectsOptions> options,
                                  IPriceCalculator priceCalculator,
                                  IProjectRecords projectRecords) {
        _baseCurrencyAccessor = baseCurrencyAccessor;
        _logger = logger;
        _lookups = lookups;
        _mediaUrl = mediaUrl;
        _mediaUrlBuilder = mediaUrlBuilder;
        _options = options.Value;
        _priceCalculator = priceCalculator;
        _projectRecords = projectRecords;
    }

    public async Task<DonationButton> GetAsync(ProjectContent project, CancellationToken cancellationToken = default) {
        if (!_options.ButtonText.HasValue()) {
            throw new Exception($"{ProjectsOptions.SectionName}:{nameof(ProjectsOptions.ButtonText)} is not configured");
        }

        var projectRecord = await _projectRecords.GetAsync(project, cancellationToken);

        if (projectRecord?.IsPublished != true || projectRecord.Schemes.None()) {
            return null;
        }

        var allocation = GetAllocation(project, projectRecord);

        if (allocation == null) {
            return null;
        }

        return new DonationButton(project.Content().Key,
                                  project.Title,
                                  _options.ButtonText,
                                  allocation,
                                  project.ToDonationFormContentReq(_mediaUrl, _mediaUrlBuilder));
    }

    private AllocationIntentWithOptionalValueReq GetAllocation(ProjectContent project, ProjectRecord projectRecord) {
        var scheme = projectRecord.Schemes.IsSingle()
                         ? _lookups.FindById<FeedbackScheme>(projectRecord.Schemes.Single().Id)
                         : null;

        if (scheme == null) {
            return Unavailable(project, "its record does not name a single feedback scheme that is published");
        }

        if (scheme.CustomFields.None(x => x.Alias.EqualsInvariant(ProjectCodeAlias))) {
            return Unavailable(project, $"feedback scheme {scheme.Name.Quote()} has no {ProjectCodeAlias.Quote()} field");
        }

        if (!TryGetFixedFundDimensions(projectRecord.FundDimensions, out var fundDimensions)) {
            return Unavailable(project, "its record names a fund dimension value that does not exist");
        }

        var price = _priceCalculator.InBaseCurrency(scheme.Pricing, fundDimensions);
        var amount = price?.Amount ?? project.Price;

        if (amount <= 0) {
            return Unavailable(project, $"neither feedback scheme {scheme.Name.Quote()} nor its page has a price for it");
        }

        var projectCode = new NewFeedbackIntentCustomFieldReq();
        projectCode.Alias = ProjectCodeAlias;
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

    private bool TryGetFixed<T>(IReadOnlyList<string> names, out T value) where T : FundDimensionValue<T> {
        value = names.IsSingle() ? _lookups.FindByName<T>(names.Single()).SingleOrDefault() : null;

        return value != null || !names.IsSingle();
    }

    private bool TryGetFixedFundDimensions(ProjectRecordFundDimensions names, out FundDimensionValues fundDimensions) {
        var areKnown = TryGetFixed<FundDimension1Value>(names.Dimension1, out var dimension1) &
                       TryGetFixed<FundDimension2Value>(names.Dimension2, out var dimension2) &
                       TryGetFixed<FundDimension3Value>(names.Dimension3, out var dimension3) &
                       TryGetFixed<FundDimension4Value>(names.Dimension4, out var dimension4);

        fundDimensions = new FundDimensionValues(dimension1, dimension2, dimension3, dimension4);

        return areKnown;
    }

    private AllocationIntentWithOptionalValueReq Unavailable(ProjectContent project, string reason) {
        _logger.LogWarning("Project {ProjectCode} has no donation button because {Reason}", project.Code, reason);

        return null;
    }
}
