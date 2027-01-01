using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using N3O.Umbraco.Attributes;
using N3O.Umbraco.Cloud.Platforms.Clients;
using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Cloud.Platforms.Projects.Lookups;
using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using N3O.Umbraco.Cloud.Platforms.Projects.Options;
using N3O.Umbraco.Content;
using N3O.Umbraco.Context;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Giving.Allocations;
using N3O.Umbraco.Giving.Allocations.Lookups;
using N3O.Umbraco.Hosting;
using N3O.Umbraco.Localization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Controllers;

[ApiDocument(PlatformsProjectsConstants.BackOfficeApiName)]
public class ProjectsBackOfficeController : BackofficeAuthorizedApiController {
    private static readonly string ProjectAlias = AliasHelper<ProjectContent>.ContentTypeAlias();

    private readonly IBaseCurrencyAccessor _baseCurrencyAccessor;
    private readonly IContentLocator _contentLocator;
    private readonly IFormatter _formatter;
    private readonly IFundStructureAccessor _fundStructureAccessor;
    private readonly ProjectsOptions _options;
    private readonly IProjectDonationButtons _projectDonationButtons;

    public ProjectsBackOfficeController(IBaseCurrencyAccessor baseCurrencyAccessor,
                                        IContentLocator contentLocator,
                                        IFormatter formatter,
                                        IFundStructureAccessor fundStructureAccessor,
                                        IOptions<ProjectsOptions> options,
                                        IProjectDonationButtons projectDonationButtons) {
        _baseCurrencyAccessor = baseCurrencyAccessor;
        _contentLocator = contentLocator;
        _formatter = formatter;
        _fundStructureAccessor = fundStructureAccessor;
        _options = options.Value;
        _projectDonationButtons = projectDonationButtons;
    }

    [HttpGet("donationButton/{contentId:guid}")]
    public async Task<ActionResult<ProjectDonationButtonRes>> GetDonationButton([FromRoute] Guid contentId) {
        if (!_options.ManageProjects) {
            return null;
        }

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

        res.Offered = GetOffered(donationButtonResult);
        res.Places = GetPlaces(donationButtonResult.AvailabilityStatus, donationButtonResult.PlacesLeft);
        res.PriceSource = donationButtonResult.PriceSource?.Name;
        res.Scheme = donationButtonResult.Scheme?.Name;
        res.Status = donationButtonResult.AvailabilityStatus?.Name;

        if (donationButtonResult.DonationButton != null) {
            var allocation = donationButtonResult.DonationButton.Allocation;

            res.FundDimensions = GetFundDimensions(allocation.FundDimensions);
            res.Price = GetPrice(allocation.Value);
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
}
