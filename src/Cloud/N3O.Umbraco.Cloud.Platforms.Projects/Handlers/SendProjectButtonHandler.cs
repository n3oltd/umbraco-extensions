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

    public SendProjectButtonHandler(IContentLocator contentLocator,
                                    IDonationButtonSender donationButtonSender,
                                    IProjectDonationButtons projectDonationButtons) {
        _contentLocator = contentLocator;
        _donationButtonSender = donationButtonSender;
        _projectDonationButtons = projectDonationButtons;
    }

    public async Task<None> Handle(SendProjectButtonCommand req, CancellationToken cancellationToken) {
        var project = req.ContentId.Run(id => _contentLocator.ById<ProjectContent>(id), false);
        var donationButtonResult = project == null
                                       ? null
                                       : await _projectDonationButtons.GetAsync(project, cancellationToken);

        if (donationButtonResult?.DonationButton == null) {
            await _donationButtonSender.DeactivateAsync(req.ContentId.Value, cancellationToken);
        } else {
            await _donationButtonSender.SendAsync(donationButtonResult.DonationButton, cancellationToken);
        }

        return None.Empty;
    }
}
