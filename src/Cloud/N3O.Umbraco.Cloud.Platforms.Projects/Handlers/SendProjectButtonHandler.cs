using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using N3O.Umbraco.Cloud.Platforms.Projects.Commands;
using N3O.Umbraco.Cloud.Platforms.Projects.Content;
using N3O.Umbraco.Content;
using N3O.Umbraco.Mediator;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Handlers;

public class SendProjectButtonHandler : IRequestHandler<SendProjectButtonCommand, None, None> {
    private readonly IContentLocator _contentLocator;
    private readonly IDonationButtonSender _donationButtonSender;
    private readonly IProjectDonationButtons _projectDonationButtons;
    private readonly IWebHostEnvironment _webHostEnvironment;

    public SendProjectButtonHandler(IContentLocator contentLocator,
                                    IDonationButtonSender donationButtonSender,
                                    IProjectDonationButtons projectDonationButtons,
                                    IWebHostEnvironment webHostEnvironment) {
        _contentLocator = contentLocator;
        _donationButtonSender = donationButtonSender;
        _projectDonationButtons = projectDonationButtons;
        _webHostEnvironment = webHostEnvironment;
    }

    public async Task<None> Handle(SendProjectButtonCommand req, CancellationToken cancellationToken) {
        if (_webHostEnvironment.IsStaging()) {
            var project = req.ContentId.Run(id => _contentLocator.ById<ProjectContent>(id), false);
            var donationButton = project == null
                                     ? null
                                     : await _projectDonationButtons.GetAsync(project, cancellationToken);

            if (donationButton == null) {
                _donationButtonSender.Deactivate(req.ContentId.Value);
            } else {
                _donationButtonSender.Send(donationButton);
            }
        }

        return None.Empty;
    }
}
