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
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static N3O.Umbraco.Cloud.Platforms.Projects.PlatformsProjectsConstants.Webhooks;

namespace N3O.Umbraco.Cloud.Platforms.Projects.Webhooks;

[WebhookReceiver(HookIds.ProjectCartReservations, CloudConstants.Configuration.WebhookSecret)]
public class CartReservationsReceiver : IWebhookReceiver {
    private readonly IJsonProvider _jsonProvider;
    private readonly AsyncKeyedLocker<string> _locker;
    private readonly ILogger<CartReservationsReceiver> _logger;
    private readonly ProjectsOptions _options;
    private readonly IRepository<ProjectClaims> _repository;

    public CartReservationsReceiver(IJsonProvider jsonProvider,
                                    AsyncKeyedLocker<string> locker,
                                    ILogger<CartReservationsReceiver> logger,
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

        if (!eventType.EqualsInvariant(EventTypes.CartReservationsUpdated)) {
            _logger.LogWarning("Cart reservations webhook carried the unhandled event type {EventType}, so nothing " +
                               "was reserved",
                               eventType);

            return;
        }

        ProjectsOptions.EnsureConfigured(nameof(ProjectsOptions.CodeFieldAlias), _options.CodeFieldAlias);

        var cartReservations = payload.GetBody<WebhookCartReservations>(_jsonProvider);

        if (cartReservations == null) {
            throw new Exception("No cart reservations specified");
        }

        var reservationsByCode = cartReservations.Reservations.OrEmpty().GroupBy(x => GetCode(x.CartItem));

        foreach (var codeReservations in reservationsByCode.Where(x => x.Key.HasValue())) {
            var reservations = codeReservations.Select(x => new ProjectReservation(x.CartItem.Id, x.ReservedUntil))
                                               .ToList();

            await UpdateAsync(codeReservations.Key, reservations, cancellationToken);
        }
    }

    private string GetCode(WebhookCartItem cartItem) {
        var entries = cartItem.NewDonation?.SelectToken("allocation.feedback.new.customFields.entries");
        var projectCode = entries.OrEmpty().FirstOrDefault(IsProjectCode);

        return projectCode?.Value<string>("text");
    }

    private bool IsProjectCode(JToken entry) {
        return entry.Value<string>("alias").EqualsInvariant(_options.CodeFieldAlias);
    }

    private async Task UpdateAsync(string code,
                                   IReadOnlyList<ProjectReservation> reservations,
                                   CancellationToken cancellationToken) {
        var id = ProjectClaims.GetId(code);

        using (await _locker.LockAsync(LockKey.Generate<ProjectClaims>(id), cancellationToken)) {
            var projectClaims = await _repository.GetAsync(id, cancellationToken);

            if (projectClaims == null) {
                projectClaims = ProjectClaims.Create(code);
                projectClaims.UpdateReservations(reservations);

                await _repository.InsertAsync(projectClaims);
            } else {
                projectClaims.UpdateReservations(reservations);

                await _repository.UpdateAsync(projectClaims);
            }
        }
    }
}
