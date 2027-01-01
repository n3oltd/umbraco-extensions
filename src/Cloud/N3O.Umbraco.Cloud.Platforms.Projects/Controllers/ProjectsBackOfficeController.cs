using Microsoft.AspNetCore.Mvc;
using N3O.Umbraco.Attributes;
using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Cloud.Platforms.Projects.Entities;
using N3O.Umbraco.Cloud.Platforms.Projects.Lookups;
using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using N3O.Umbraco.Content;
using N3O.Umbraco.Context;
using N3O.Umbraco.Entities;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations;
using N3O.Umbraco.Giving.Allocations.Lookups;
using N3O.Umbraco.Giving.Allocations.Models;
using N3O.Umbraco.Hosting;
using N3O.Umbraco.Localization;
using N3O.Umbraco.Lookups;
using NodaTime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FeedbackScheme = N3O.Umbraco.Giving.Allocations.Lookups.FeedbackScheme;
using FundDimensionValues = N3O.Umbraco.Giving.Allocations.Models.FundDimensionValues;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Controllers;

[ApiDocument(PlatformsProjectsConstants.BackOfficeApiName)]
public class ProjectsBackOfficeController : BackofficeAuthorizedApiController {
    private static readonly string ProjectAlias = AliasHelper<ProjectContent>.ContentTypeAlias();

    private readonly IBaseCurrencyAccessor _baseCurrencyAccessor;
    private readonly IClock _clock;
    private readonly IContentLocator _contentLocator;
    private readonly IFormatter _formatter;
    private readonly IFundStructureAccessor _fundStructureAccessor;
    private readonly ILookups _lookups;
    private readonly IPriceCalculator _priceCalculator;
    private readonly IProjectAvailability _projectAvailability;
    private readonly IProjectDonationButtons _projectDonationButtons;
    private readonly IProjectRecords _projectRecords;
    private readonly IRepository<ProjectClaims> _repository;

    public ProjectsBackOfficeController(IBaseCurrencyAccessor baseCurrencyAccessor,
                                        IClock clock,
                                        IContentLocator contentLocator,
                                        IFormatter formatter,
                                        IFundStructureAccessor fundStructureAccessor,
                                        ILookups lookups,
                                        IPriceCalculator priceCalculator,
                                        IProjectAvailability projectAvailability,
                                        IProjectDonationButtons projectDonationButtons,
                                        IProjectRecords projectRecords,
                                        IRepository<ProjectClaims> repository) {
        _baseCurrencyAccessor = baseCurrencyAccessor;
        _clock = clock;
        _contentLocator = contentLocator;
        _formatter = formatter;
        _fundStructureAccessor = fundStructureAccessor;
        _lookups = lookups;
        _priceCalculator = priceCalculator;
        _projectAvailability = projectAvailability;
        _projectDonationButtons = projectDonationButtons;
        _projectRecords = projectRecords;
        _repository = repository;
    }

    [HttpGet("donationButton/{contentId:guid}")]
    public async Task<ActionResult<ProjectDonationButtonRes>> GetDonationButton([FromRoute] Guid contentId) {
        var project = _contentLocator.ById<ProjectContent>(contentId);
        var res = new ProjectDonationButtonRes();

        if (project == null) {
            res.Offered = "No, the page is not published";

            return Ok(res);
        }

        if (!project.Content().ContentType.Alias.EqualsInvariant(ProjectAlias)) {
            return null;
        }

        var donationButtonResult = await _projectDonationButtons.GetAsync(project);
        var projectRecord = await _projectRecords.GetAsync(project);
        var projectClaims = await _repository.GetAsync(ProjectClaims.GetId(project.Code));
        var now = _clock.GetCurrentInstant();
        var availabilityStatus = _projectAvailability.Get(projectRecord, projectClaims, now);
        var placesLeft = _projectAvailability.GetPlacesLeft(projectRecord, projectClaims, now);

        res.Offered = GetOffered(donationButtonResult);
        res.Places = GetPlaces(availabilityStatus, placesLeft);
        res.Status = availabilityStatus?.Name;

        if (donationButtonResult.DonationButton != null) {
            var allocation = donationButtonResult.DonationButton.Allocation;
            var scheme = _lookups.FindById<FeedbackScheme>(allocation.Feedback.New.Scheme);

            res.FundDimensions = GetFundDimensions(allocation.FundDimensions);
            res.Price = GetPrice(allocation.Value);
            res.PriceSource = GetPriceSource(scheme, allocation);
            res.Scheme = scheme.Name;
        }

        return Ok(res);
    }

    private ProjectFundDimensionRes GetFundDimension(IFundDimension dimension, string value) {
        if (value == null) {
            return null;
        }

        var fundDimension = new ProjectFundDimensionRes();
        fundDimension.Dimension = dimension.Name;
        fundDimension.Value = value;

        return fundDimension;
    }

    private IReadOnlyList<ProjectFundDimensionRes> GetFundDimensions(OptionalFundDimensionValuesReq values) {
        var fundStructure = _fundStructureAccessor.GetFundStructure();

        var fundDimensions = new[] {
            GetFundDimension(fundStructure.Dimension1, values.Dimension1),
            GetFundDimension(fundStructure.Dimension2, values.Dimension2),
            GetFundDimension(fundStructure.Dimension3, values.Dimension3),
            GetFundDimension(fundStructure.Dimension4, values.Dimension4)
        };

        return fundDimensions.ExceptNull().ToList();
    }

    private T GetFundDimensionValue<T>(string name) where T : FundDimensionValue<T> {
        return name.IfNotNull(x => _lookups.FindByName<T>(x).SingleOrDefault());
    }

    private FundDimensionValues GetFundDimensionValues(OptionalFundDimensionValuesReq values) {
        return new FundDimensionValues(GetFundDimensionValue<FundDimension1Value>(values.Dimension1),
                                       GetFundDimensionValue<FundDimension2Value>(values.Dimension2),
                                       GetFundDimensionValue<FundDimension3Value>(values.Dimension3),
                                       GetFundDimensionValue<FundDimension4Value>(values.Dimension4));
    }

    private string GetOffered(ProjectDonationButtonResult donationButtonResult) {
        if (donationButtonResult.DonationButton != null) {
            return "Yes";
        } else if (donationButtonResult.UnavailableReason.HasValue()) {
            return $"No, {donationButtonResult.UnavailableReason}";
        } else {
            return "No";
        }
    }

    private string GetPlaces(AvailabilityStatus availabilityStatus, int? placesLeft) {
        if (availabilityStatus == null) {
            return null;
        } else if (placesLeft.HasValue) {
            return _formatter.Number.Format(placesLeft);
        } else {
            return "No limit";
        }
    }

    private string GetPrice(MoneyReq value) {
        if (value == null) {
            return null;
        }

        var baseCurrency = _baseCurrencyAccessor.GetBaseCurrency();

        return _formatter.Number.FormatMoney((decimal) value.Amount, baseCurrency);
    }

    private string GetPriceSource(FeedbackScheme scheme, AllocationIntentWithOptionalValueReq allocation) {
        if (allocation.Value == null) {
            return "The scheme, when the donor gives";
        }

        var fundDimensions = GetFundDimensionValues(allocation.FundDimensions);

        if (_priceCalculator.InBaseCurrency(scheme.Pricing, fundDimensions) != null) {
            return "The scheme";
        } else {
            return "The page";
        }
    }
}
