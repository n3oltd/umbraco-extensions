using Refit;
using System.Threading;
using System.Threading.Tasks;

namespace N3O.Umbraco.Newsletters.Mailchimp.Clients;

public interface IMailchimpApiClient {
    [Put("/3.0/lists/{listId}/members/{subscriberHash}")]
    Task AddOrUpdateMemberAsync(string listId,
                                string subscriberHash,
                                [Body] ApiMemberReq member,
                                CancellationToken cancellationToken = default);
}
