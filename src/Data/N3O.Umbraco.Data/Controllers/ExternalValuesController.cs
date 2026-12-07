using Microsoft.AspNetCore.Mvc;
using N3O.Umbraco.Attributes;
using N3O.Umbraco.Data.Models;
using N3O.Umbraco.Data.Queries;
using N3O.Umbraco.Exceptions;
using N3O.Umbraco.Hosting;
using N3O.Umbraco.Mediator;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace N3O.Umbraco.Data.Controllers;

[ApiDocument(DataConstants.ApiNames.ExternalValues)]
public class ExternalValuesController : BackofficeAuthorizedApiController {
    private readonly IMediator _mediator;

    public ExternalValuesController(IMediator mediator) {
        _mediator = mediator;
    }

    [HttpGet("{contentId:guid}")]
    public async Task<ActionResult<IEnumerable<ExternalValueRes>>> GetForContent() {
        try {
            var res = await _mediator.SendAsync<GetExternalValuesQuery, None, IEnumerable<ExternalValueRes>>(
                None.Empty);

            return Ok(res);
        } catch (ResourceNotFoundException ex) {
            return NotFound(ex);
        }
    }
}
