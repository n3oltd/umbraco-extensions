using AsyncKeyedLock;
using N3O.Umbraco.Constants;
using N3O.Umbraco.Data.Entities;
using N3O.Umbraco.Data.Models;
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
using static N3O.Umbraco.Data.DataConstants.Webhooks;

namespace N3O.Umbraco.Data.Webhooks;

[WebhookReceiver(HookIds.ExternalRecords, DataConstants.Configuration.ExternalRecordsSecret)]
public class ExternalRecordsReceiver : IWebhookReceiver {
    private readonly IJsonProvider _jsonProvider;
    private readonly AsyncKeyedLocker<string> _locker;
    private readonly IRepository<ExternalRecord> _repository;

    public ExternalRecordsReceiver(IJsonProvider jsonProvider,
                                   AsyncKeyedLocker<string> locker,
                                   IRepository<ExternalRecord> repository) {
        _jsonProvider = jsonProvider;
        _locker = locker;
        _repository = repository;
    }

    public async Task HandleAsync(WebhookPayload payload, CancellationToken cancellationToken) {
        var eventType = payload.GetEventType();
        var webhookExternalRecord = payload.GetBody<WebhookExternalRecord>(_jsonProvider);

        Validate(eventType, webhookExternalRecord);

        var source = webhookExternalRecord.Source;
        var key = webhookExternalRecord.Key;
        var previousKeys = webhookExternalRecord.PreviousKeys;
        var data = webhookExternalRecord.Data;
        var lockKey = LockKey.Generate<ExternalRecordsReceiver>(source);

        using (await _locker.LockAsync(lockKey, cancellationToken)) {
            var externalRecord = await GetExternalRecordAsync(source, key, previousKeys, cancellationToken);

            if (IsUnpublished(eventType)) {
                await UnpublishAsync(externalRecord);
            } else {
                await PublishAsync(externalRecord, source, key, data);
            }
        }
    }

    private async Task<ExternalRecord> GetExternalRecordAsync(string source,
                                                              string key,
                                                              IEnumerable<string> previousKeys,
                                                              CancellationToken cancellationToken) {
        foreach (var recordKey in previousKeys.OrEmpty().Prepend(key)) {
            var id = ExternalRecord.GetId(source, recordKey);
            var externalRecord = await _repository.GetAsync(id, cancellationToken);

            if (externalRecord != null) {
                return externalRecord;
            }
        }

        return null;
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

    private async Task PublishAsync(ExternalRecord externalRecord, string source, string key, JObject data) {
        if (externalRecord == null) {
            await _repository.InsertAsync(ExternalRecord.Create(source, key, data));
        } else {
            externalRecord.Publish(data);

            await _repository.UpdateAsync(externalRecord);
        }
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

        if (!webhookExternalRecord.PreviousKeys.OrEmpty().All(IsValidIdPart)) {
            throw new Exception("Invalid previous key specified");
        }

        if (IsPublished(eventType) && webhookExternalRecord.Data == null) {
            throw new Exception("No record data specified");
        }
    }
}
