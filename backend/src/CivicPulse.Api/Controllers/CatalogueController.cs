using CivicPulse.Api.Contracts;
using CivicPulse.Application.Catalogue;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CivicPulse.Api.Controllers;

/// <summary>Service catalogue of departments and categories.</summary>
[ApiController]
[Route("api/v1")]
public sealed class CatalogueController : ControllerBase
{
    private readonly GetCatalogue _getCatalogue;

    public CatalogueController(GetCatalogue getCatalogue)
    {
        _getCatalogue = getCatalogue;
    }

    [HttpGet("catalogue")]
    [AllowAnonymous]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await _getCatalogue.ExecuteAsync(cancellationToken);
        Response.Headers.CacheControl = "public, max-age=300";
        return Ok(new CatalogueResponse(result.Departments, result.Categories));
    }
}
