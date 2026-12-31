using AsyncKeyedLock;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using N3O.Umbraco.Cloud.Platforms.Projects.Entities;
using N3O.Umbraco.Cloud.Platforms.Projects.Models;
using N3O.Umbraco.Cloud.Platforms.Projects.Options;
using N3O.Umbraco.Entities;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Json;
using N3O.Umbraco.Utilities;
using N3O.Umbraco.Webhooks.Attributes;
using N3O.Umbraco.Webhooks.Extensions;
using N3O.Umbraco.Webhooks.Models;
using N3O.Umbraco.Webhooks.Receivers;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static N3O.Umbraco.Cloud.Platforms.Projects.PlatformsProjectsConstants.Webhooks;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Webhooks;

[WebhookReceiver(HookIds.ProjectFeedbacks, CloudConstants.Configuration.WebhookSecret)]
public class ProjectFeedbacksReceiver : IWebhookReceiver {
    private readonly IJsonProvider _jsonProvider;
    private readonly AsyncKeyedLocker<string> _locker;
    private readonly ILogger<ProjectFeedbacksReceiver> _logger;
    private readonly ProjectsOptions _options;
    private readonly IRepository<ProjectClaims> _repository;

    public ProjectFeedbacksReceiver(IJsonProvider jsonProvider,
                                    AsyncKeyedLocker<string> locker,
                                    ILogger<ProjectFeedbacksReceiver> logger,
                                    IOptions<ProjectsOptions> options,
                                    IRepository<ProjectClaims> repository) {
        _jsonProvider = jsonProvider;
        _locker = locker;
        _logger = logger;
        _options = options.Value;
        _repository = repository;
    }

    public async Task HandleAsync(WebhookPayload payload, CancellationToken cancellationToken) {
        var eventType = payload.GetEventType();

        if (!EventTypes.Feedbacks.Contains(eventType, true)) {
            _logger.LogWarning("Project feedbacks webhook carried the unhandled event type {EventType}, so no gift " +
                               "was stored",
                               eventType);

            return;
        }

        ProjectsOptions.EnsureConfigured(nameof(ProjectsOptions.CodeFieldAlias), _options.CodeFieldAlias);

        var feedback = payload.GetBody<WebhookFeedback>(_jsonProvider);

        if (feedback?.Reference == null) {
            throw new Exception("No feedback specified");
        }

        var projectCode = feedback.CustomFields
                                  .OrEmpty()
                                  .FirstOrDefault(x => x.Alias.EqualsInvariant(_options.CodeFieldAlias));
        var code = projectCode?.Text;

        if (code.HasValue()) {
            var gift = new ProjectGift(feedback.Reference.Number,
                                       feedback.ProjectId,
                                       IsCancelled(eventType, feedback),
                                       feedback.Link?.AdditionalIds,
                                       feedback.UpdatedAt);

            await UpdateAsync(code, gift, cancellationToken);
        }
    }

    private bool IsCancelled(string eventType, WebhookFeedback feedback) {
        return eventType.EqualsInvariant(EventTypes.FeedbackDeleted) ||
               feedback.Status?.Id.EqualsInvariant(PlatformsProjectsConstants.FeedbackStatuses.Cancelled) == true;
    }

    private async Task UpdateAsync(string code, ProjectGift gift, CancellationToken cancellationToken) {
        var id = ProjectClaims.GetId(code);

        using (await _locker.LockAsync(LockKey.Generate<ProjectClaims>(id), cancellationToken)) {
            var projectClaims = await _repository.GetAsync(id, cancellationToken);

            if (projectClaims == null) {
                projectClaims = ProjectClaims.Create(code);
                projectClaims.UpdateGift(gift);

                await _repository.InsertAsync(projectClaims);
            } else {
                projectClaims.UpdateGift(gift);

                await _repository.UpdateAsync(projectClaims);
            }
        }
    }
}
