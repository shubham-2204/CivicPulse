using CivicPulse.Application.Catalogue;

namespace CivicPulse.Api.Contracts;

public sealed record CatalogueResponse(
    IReadOnlyList<CatalogueDepartment> Departments,
    IReadOnlyList<CatalogueCategory> Categories);
