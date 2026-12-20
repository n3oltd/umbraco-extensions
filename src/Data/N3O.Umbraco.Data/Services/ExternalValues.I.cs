using N3O.Umbraco.Data.DataTypes;
using System.Threading.Tasks;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace N3O.Umbraco.Data;

public interface IExternalValues {
    Task<T> GetAsync<T>(IPublishedContent content, string alias);
    Task<object> GetRecordValueAsync(ExternalValueConfiguration configuration, string key);
    Task<bool> IsRecordPublishedAsync(IPublishedContent content, string alias);
}
