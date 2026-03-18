using Microsoft.AspNetCore.Mvc;
using Orchestrator.Models.DTOs;
using Orchestrator.Services.SearchEngine;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace Orchestrator.Controllers;

[ApiController]
[Route("api/search")]
public class SearchController : ControllerBase
{
    private readonly ISearchEngineClient _searchEngine;

    public SearchController(ISearchEngineClient searchEngine)
    {
        _searchEngine = searchEngine;
    }

    [HttpPost]
    public async Task<ActionResult<SearchResult>> Search([FromBody] SearchRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var result = await _searchEngine.SearchAsync(request.Query, cancellationToken);
        return Ok(result);
    }
}