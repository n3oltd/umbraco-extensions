using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Extensions;
using N3O.Umbraco.Cloud.Platforms.Models;
using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Cloud.Platforms.Projects.Entities;
using N3O.Umbraco.Cloud.Platforms.Projects.Extensions;
using N3O.Umbraco.Cloud.Platforms.Projects.Lookups;
using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using N3O.Umbraco.Cloud.Platforms.Projects.Options;
using N3O.Umbraco.Content;
using N3O.Umbraco.Context;
using N3O.Umbraco.Entities;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations;
using N3O.Umbraco.Giving.Allocations.Extensions;
using N3O.Umbraco.Giving.Allocations.Lookups;
using N3O.Umbraco.Giving.Allocations.Models;
using N3O.Umbraco.Lookups;
using N3O.Umbraco.Media;
using NodaTime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AllocationType = N3O.Umbraco.Cloud.Platforms.Clients.AllocationType;
using FeedbackScheme = N3O.Umbraco.Giving.Allocations.Lookups.FeedbackScheme;
using FundDimensionValues = N3O.Umbraco.Giving.Allocations.Models.FundDimensionValues;
using Price = N3O.Umbraco.Giving.Allocations.Models.Price;

namespace N3O.Umbraco.Cloud.Platforms.Projects;

public class ProjectDonationButtons : IProjectDonationButtons {
    private readonly IBaseCurrencyAccessor _baseCurrencyAccessor;
    private readonly IClock _clock;
    private readonly IContentLocator _contentLocator;
    private readonly ILogger<ProjectDonationButtons> _logger;
    private readonly ILookups _lookups;
    private readonly IMediaUrl _mediaUrl;
    private readonly IPlatformsMediaUrlBuilder _mediaUrlBuilder;
    private readonly ProjectsOptions _options;
    private readonly IPriceCalculator _priceCalculator;
    private readonly IProjectAvailability _projectAvailability;
    private readonly IProjectRecords _projectRecords;
    private readonly IRepository<ProjectClaims> _repository;

    public ProjectDonationButtons(IBaseCurrencyAccessor baseCurrencyAccessor,
                                  IClock clock,
                                  IContentLocator contentLocator,
                                  ILogger<ProjectDonationButtons> logger,
                                  ILookups lookups,
                                  IMediaUrl mediaUrl,
                                  IPlatformsMediaUrlBuilder mediaUrlBuilder,
                                  IOptions<ProjectsOptions> options,
                                  IPriceCalculator priceCalculator,
                                  IProjectAvailability projectAvailability,
                                  IProjectRecords projectRecords,
                                  IRepository<ProjectClaims> repository) {
        _baseCurrencyAccessor = baseCurrencyAccessor;
        _clock = clock;
        _contentLocator = contentLocator;
        _logger = logger;
        _lookups = lookups;
        _mediaUrl = mediaUrl;
        _mediaUrlBuilder = mediaUrlBuilder;
        _options = options.Value;
        _priceCalculator = priceCalculator;
        _projectAvailability = projectAvailability;
        _projectRecords = projectRecords;
        _repository = repository;
    }

    public async Task<ProjectDonationButtonResult> GetAsync(ProjectContent project,
                                                            CancellationToken cancellationToken = default) {
        var projectRecord = await _projectRecords.GetAsync(project, cancellationToken);

        if (projectRecord == null) {
            return ProjectDonationButtonResult.ForUnavailable("its record was not found", null, null);
        }

        if (!projectRecord.IsPublished) {
            return ProjectDonationButtonResult.ForUnavailable("its record is not published", null, null);
        }

        if (projectRecord.Schemes.None()) {
            return ProjectDonationButtonResult.ForUnavailable("its record names no feedback scheme", null, null);
        }

        ProjectsOptions.EnsureConfigured(nameof(ProjectsOptions.ButtonText), _options.ButtonText);
        ProjectsOptions.EnsureConfigured(nameof(ProjectsOptions.CodeFieldAlias), _options.CodeFieldAlias);

        var projectClaims = await _repository.GetAsync(ProjectClaims.GetId(project.Code), cancellationToken);

        return GetDonationButton(project, projectRecord, projectClaims);
    }

    private ProjectDonationButtonResult GetDonationButton(ProjectContent project,
                                                          ProjectRecord projectRecord,
                                                          ProjectClaims projectClaims) {
        if (!projectRecord.Schemes.IsSingle()) {
            return Unavailable(project, "its record names more than one feedback scheme", null, null);
        }

        var projectScheme = projectRecord.Schemes.Single();
        var now = _clock.GetCurrentInstant();
        var availabilityStatus = _projectAvailability.Get(projectRecord, projectClaims, now);
        var placesLeft = _projectAvailability.GetPlacesLeft(projectRecord, projectClaims, now);

        if (availabilityStatus.UnavailableReason.HasValue()) {
            return Unavailable(project, availabilityStatus.UnavailableReason, availabilityStatus, placesLeft);
        }

        var scheme = _lookups.FindById<FeedbackScheme>(projectScheme.Id) ??
                     throw new Exception($"Project {project.Code.Quote()} names feedback scheme " +
                                         $"{projectScheme.Id.Quote()}, which was not found");

        var codeField = scheme.GetFeedbackCustomFieldDefinition(_options.CodeFieldAlias);

        if (codeField?.Type != FeedbackCustomFieldTypes.Text) {
            return Unavailable(project,
                               $"feedback scheme {scheme.Name.Quote()} has no text field " +
                               $"{_options.CodeFieldAlias.Quote()}",
                               availabilityStatus,
                               placesLeft);
        }

        if (codeField.TextMaxLength > 0 && project.Code.Length > codeField.TextMaxLength) {
            return Unavailable(project,
                               $"its code is longer than the {codeField.Name.Quote()} field of feedback scheme " +
                               $"{scheme.Name.Quote()} allows",
                               availabilityStatus,
                               placesLeft);
        }

        var fundDimensions = GetFixedFundDimensions(projectRecord.FundDimensions, scheme);
        var canHaveLockedPrice = scheme.CanHaveLockedPrice(fundDimensions);
        var schemePrice = _priceCalculator.InBaseCurrency(scheme.Pricing, fundDimensions);
        var amount = schemePrice?.Amount ?? project.Price;

        if (!canHaveLockedPrice && amount <= 0) {
            return Unavailable(project,
                               $"neither feedback scheme {scheme.Name.Quote()} nor its page has a price for it",
                               availabilityStatus,
                               placesLeft);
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

        if (!canHaveLockedPrice) {
            allocation.SetValueInBaseCurrency(_baseCurrencyAccessor, amount);
        }

        var campaign = _contentLocator.Single<ProjectsContent>()?.Campaign ??
                       throw new Exception("The projects container has no campaign, or its campaign was not found");

        var donationButton = new DonationButton(project.Content().Key,
                                                project.Title,
                                                _options.ButtonText,
                                                allocation,
                                                project.ToDonationFormContentReq(_mediaUrl, _mediaUrlBuilder),
                                                campaign,
                                                _options.ReserveFor == null
                                                    ? null
                                                    : Duration.FromTimeSpan(_options.ReserveFor.Value));

        return ProjectDonationButtonResult.ForAvailable(donationButton,
                                                        availabilityStatus,
                                                        placesLeft,
                                                        scheme,
                                                        GetPriceSource(canHaveLockedPrice, schemePrice));
    }

    private T GetFixed<T>(IReadOnlyList<string> names, IEnumerable<T> options, FeedbackScheme scheme)
        where T : FundDimensionValue<T> {
        if (names.IsSingle()) {
            var name = names.Single();
            var value = _lookups.FindByName<T>(name).SingleOrDefault() ??
                        throw new Exception($"{typeof(T).Name} {name.Quote()} was not found");

            if (options.HasAny() && !options.Contains(value)) {
                throw new Exception($"Feedback scheme {scheme.Name.Quote()} does not offer {typeof(T).Name} " +
                                    $"{name.Quote()}");
            }

            return value;
        } else {
            return null;
        }
    }

    private FundDimensionValues GetFixedFundDimensions(ProjectRecordFundDimensions fundDimensions,
                                                       FeedbackScheme scheme) {
        var options = scheme.FundDimensionOptions;

        return new FundDimensionValues(GetFixed(fundDimensions.Dimension1, options?.Dimension1, scheme),
                                       GetFixed(fundDimensions.Dimension2, options?.Dimension2, scheme),
                                       GetFixed(fundDimensions.Dimension3, options?.Dimension3, scheme),
                                       GetFixed(fundDimensions.Dimension4, options?.Dimension4, scheme));
    }

    private PriceSource GetPriceSource(bool canHaveLockedPrice, Price schemePrice) {
        if (canHaveLockedPrice) {
            return PriceSources.DonorChoice;
        } else if (schemePrice != null) {
            return PriceSources.Scheme;
        } else {
            return PriceSources.Page;
        }
    }

    private ProjectDonationButtonResult Unavailable(ProjectContent project,
                                                    string reason,
                                                    AvailabilityStatus availabilityStatus,
                                                    int? placesLeft) {
        _logger.LogWarning("Project {ProjectCode} has no donation button because {Reason}", project.Code, reason);

        return ProjectDonationButtonResult.ForUnavailable(reason, availabilityStatus, placesLeft);
    }
}
