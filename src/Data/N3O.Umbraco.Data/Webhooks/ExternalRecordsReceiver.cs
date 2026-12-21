using AsyncKeyedLock;
using N3O.Umbraco.Constants;
using N3O.Umbraco.Data.Entities;
using N3O.Umbraco.Data.Models;
using N3O.Umbraco.Entities;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Json;
using N3O.Umbraco.Utilities;
using N3O.Umbraco.Webhooks;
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
using static N3O.Umbraco.Data.DataConstants.Webhooks;

namespace N3O.Umbraco.Data.Webhooks;

[WebhookReceiver(HookIds.ExternalRecords)]
public class ExternalRecordsReceiver : WebhookReceiver {
    private readonly IJsonProvider _jsonProvider;
    private readonly AsyncKeyedLocker<string> _locker;
    private readonly IReadOnlyList<IExternalRecordReceivedHandler> _receivedHandlers;
    private readonly IRepository<ExternalRecord> _repository;
    private readonly ExternalRecordsSettings _settings;

    public ExternalRecordsReceiver(IJsonProvider jsonProvider,
                                   AsyncKeyedLocker<string> locker,
                                   IEnumerable<IExternalRecordReceivedHandler> receivedHandlers,
                                   IRepository<ExternalRecord> repository,
                                   ExternalRecordsSettings settings) {
        _jsonProvider = jsonProvider;
        _locker = locker;
        _receivedHandlers = receivedHandlers.ToList();
        _repository = repository;
        _settings = settings;
    }

    protected override async Task ProcessAsync(WebhookPayload payload, CancellationToken cancellationToken) {
        var eventType = payload.GetEventType();
        var webhookExternalRecord = payload.GetBody<WebhookExternalRecord>(_jsonProvider);

        Validate(eventType, webhookExternalRecord);

        var source = webhookExternalRecord.Source;
        var key = webhookExternalRecord.Key;
        var data = webhookExternalRecord.Data;
        var id = ExternalRecord.GetId(source, key);
        var lockKey = LockKey.Generate<ExternalRecordsReceiver>(id);

        using (await _locker.LockAsync(lockKey, cancellationToken)) {
            var externalRecord = await _repository.GetAsync(id, cancellationToken);

            if (IsUnpublished(eventType)) {
                await UnpublishAsync(externalRecord);
            } else {
                externalRecord = await PublishAsync(externalRecord, source, key, data);
            }

            if (externalRecord != null) {
                foreach (var receivedHandler in _receivedHandlers) {
                    await receivedHandler.HandleAsync(externalRecord, cancellationToken);
                }
            }
        }
    }

    protected override Task<bool> AuthoriseAsync(WebhookPayload payload) {
        var suppliedSecret = payload.GetHeader(WebhooksConstants.HttpHeaders.WebhookSecret);
        var isAuthorised = _settings.SharedSecret.HasValue() && suppliedSecret.EqualsSecret(_settings.SharedSecret);

        return Task.FromResult(isAuthorised);
    }

    private bool IsPublished(string eventType) {
        return !eventType.HasValue() ||
               eventType.EndsWith(EventTypeSuffixes.Published, StringComparison.InvariantCultureIgnoreCase);
    }

    private bool IsUnpublished(string eventType) {
        return eventType.HasValue() &&
               eventType.EndsWith(EventTypeSuffixes.Unpublished, StringComparison.InvariantCultureIgnoreCase);
    }

    private bool IsValidIdPart(string value) {
        return value.HasValue() && !value.Contains(StringSeparators.Data);
    }

    private async Task<ExternalRecord> PublishAsync(ExternalRecord externalRecord,
                                                    string source,
                                                    string key,
                                                    JObject data) {
        if (externalRecord == null) {
            externalRecord = ExternalRecord.Create(source, key, data);

            await _repository.InsertAsync(externalRecord);
        } else {
            externalRecord.Publish(data);

            await _repository.UpdateAsync(externalRecord);
        }

        return externalRecord;
    }

    private async Task UnpublishAsync(ExternalRecord externalRecord) {
        if (externalRecord != null) {
            externalRecord.Unpublish();

            await _repository.UpdateAsync(externalRecord);
        }
    }

    private void Validate(string eventType, WebhookExternalRecord webhookExternalRecord) {
        if (!IsPublished(eventType) && !IsUnpublished(eventType)) {
            throw new Exception($"Invalid event type {eventType.Quote()} specified");
        }

        if (webhookExternalRecord == null) {
            throw new Exception("No external record specified");
        }

        if (!IsValidIdPart(webhookExternalRecord.Source)) {
            throw new Exception("Invalid source specified");
        }

        if (!IsValidIdPart(webhookExternalRecord.Key)) {
            throw new Exception("Invalid key specified");
        }

        if (IsPublished(eventType) && webhookExternalRecord.Data == null) {
            throw new Exception("No record data specified");
        }
    }
}
