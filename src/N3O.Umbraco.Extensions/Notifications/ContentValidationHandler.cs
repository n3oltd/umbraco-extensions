using Microsoft.Extensions.Logging;
using N3O.Umbraco.Attributes;
using N3O.Umbraco.Content;
using N3O.Umbraco.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Extensions;

namespace N3O.Umbraco.Notifications;

[SkipDuringSync]
public class ContentValidationHandler : INotificationAsyncHandler<ContentSavingNotification> {
    private readonly ILogger _logger;
    private readonly IContentHelper _contentHelper;
    private readonly IReadOnlyList<IContentValidator> _contentValidators;

    public ContentValidationHandler(ILogger<ContentValidationHandler> logger,
                                    IContentHelper contentHelper,
                                    IEnumerable<IContentValidator> contentValidators) {
        _logger = logger;
        _contentHelper = contentHelper;
        _contentValidators = contentValidators.OrEmpty().ToList();
    }

    public Task HandleAsync(ContentSavingNotification notification, CancellationToken cancellationToken) {
        foreach (var content in notification.SavedEntities) {
            if (content.ContentType.VariesByCulture()) {
                foreach (var culture in GetCulturesToValidate(notification, content)) {
                    var contentProperties = _contentHelper.GetContentProperties(content, culture);

                    Validate(contentProperties, notification);
                }
            } else {
                var contentProperties = _contentHelper.GetContentProperties(content);

                Validate(contentProperties, notification);
            }
        }

        return Task.CompletedTask;
    }

    private IReadOnlyList<string> GetCulturesToValidate(ContentSavingNotification notification, IContent content) {
        if (!content.IsDirty()) {
            return content.EditedCultures.OrEmpty().ToList();
        }

        var cultures = content.AvailableCultures.OrEmpty();

        if (content.Properties.Any(IsInvariantEdit)) {
            return cultures.ToList();
        }

        return cultures.Where(x => notification.IsSavingCulture(content, x)).ToList();
    }

    private bool IsInvariantEdit(IProperty property) {
        return !property.PropertyType.VariesByCulture() && property.IsDirty();
    }

    private void Validate(ContentProperties content, ContentSavingNotification notification) {
        try {
            foreach (var contentValidator in _contentValidators) {
                if (contentValidator.IsValidator(content)) {
                    contentValidator.Validate(content);
                }
            }

            var elements = content.ElementsProperties.OrEmpty().SelectMany(x => x.AllElements).ToList();
            
            foreach (var element in elements) {
                Validate(element, notification);
            }
        } catch (ContentValidationErrorException error) {
            notification.CancelOperation(error.EventMessage);
        } catch (ContentValidationWarningException warning) {
            notification.Messages.Add(warning.EventMessage);
        } catch (Exception ex) {
            _logger.LogError(ex,
                             "Error whilst validating content of type {Type} with ID {ID}",
                             content.ContentTypeAlias,
                             content.Id);
        }
    }
}
