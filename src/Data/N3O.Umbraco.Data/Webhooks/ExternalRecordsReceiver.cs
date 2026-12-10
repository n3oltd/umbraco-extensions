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
using System;
using System.Threading;
using System.Threading.Tasks;
using static N3O.Umbraco.Data.DataConstants.Webhooks;

namespace N3O.Umbraco.Data.Webhooks;

[WebhookReceiver(HookIds.ExternalRecords)]
public class ExternalRecordsReceiver : WebhookReceiver {
    private readonly IJsonProvider _jsonProvider;
    private readonly AsyncKeyedLocker<string> _locker;
    private readonly IRepository<ExternalRecord> _repository;
    private readonly ExternalRecordsSettings _settings;

    public ExternalRecordsReceiver(IJsonProvider jsonProvider,
                                   AsyncKeyedLocker<string> locker,
                                   IRepository<ExternalRecord> repository,
                                   ExternalRecordsSettings settings) {
        _jsonProvider = jsonProvider;
        _locker = locker;
        _repository = repository;
        _settings = settings;
    }

    protected override async Task ProcessAsync(WebhookPayload payload, CancellationToken cancellationToken) {
        var webhookExternalRecord = payload.GetBody<WebhookExternalRecord>(_jsonProvider);

        Validate(webhookExternalRecord);

        var source = webhookExternalRecord.Source;
        var key = webhookExternalRecord.Key;
        var data = webhookExternalRecord.Data;
        var id = ExternalRecord.GetId(source, key);
        var lockKey = LockKey.Generate<ExternalRecordsReceiver>(id);

        using (await _locker.LockAsync(lockKey, cancellationToken)) {
            var externalRecord = await _repository.GetAsync(id, cancellationToken);

            if (externalRecord == null) {
                await _repository.InsertAsync(ExternalRecord.Create(source, key, data));
            } else {
                externalRecord.Update(data);

                await _repository.UpdateAsync(externalRecord);
            }
        }
    }

    protected override Task<bool> AuthoriseAsync(WebhookPayload payload) {
        var suppliedSecret = payload.GetHeader(Headers.ExternalRecordsKey);
        var isAuthorised = _settings.SharedSecret.HasValue() && suppliedSecret.EqualsSecret(_settings.SharedSecret);

        return Task.FromResult(isAuthorised);
    }

    private bool IsValidIdPart(string value) {
        return value.HasValue() && !value.Contains(StringSeparators.Data);
    }

    private void Validate(WebhookExternalRecord webhookExternalRecord) {
        if (webhookExternalRecord == null) {
            throw new Exception("No external record specified");
        }

        if (!IsValidIdPart(webhookExternalRecord.Source)) {
            throw new Exception("Invalid source specified");
        }

        if (!IsValidIdPart(webhookExternalRecord.Key)) {
            throw new Exception("Invalid key specified");
        }

        if (webhookExternalRecord.Data == null) {
            throw new Exception("No record data specified");
        }
    }
}
