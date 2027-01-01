using System.Collections.Generic;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Models;

public class ProjectDonationButtonRes {
    public IEnumerable<ProjectFundDimensionRes> FundDimensions { get; set; }
    public string Offered { get; set; }
    public string Places { get; set; }
    public string Price { get; set; }
    public string PriceSource { get; set; }
    public string Scheme { get; set; }
    public string Status { get; set; }
}
