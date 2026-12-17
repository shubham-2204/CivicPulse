namespace CivicPulse.Infrastructure.Persistence.Seed;

/// <summary>
/// Fixed catalogue rows for the initial migration (DATABASE_SCHEMA §13.1–13.2, IMP-058).
/// Anonymous / admin / demo accounts are created at run time, not here.
/// </summary>
internal static class CatalogueSeed
{
    internal static object[] Departments { get; } =
    [
        new { Id = 1L, Code = "ROADS", Name = "Roads and Infrastructure", Enabled = true },
        new { Id = 2L, Code = "STREET_LIGHTING", Name = "Street Lighting", Enabled = true },
        new { Id = 3L, Code = "SANITATION", Name = "Sanitation", Enabled = true },
        new { Id = 4L, Code = "WATER_SERVICES", Name = "Water Services", Enabled = true },
        new { Id = 5L, Code = "SEWERAGE_DRAINAGE", Name = "Sewerage and Drainage", Enabled = true },
        new { Id = 6L, Code = "ANIMAL_CONTROL", Name = "Animal Control", Enabled = true },
        new { Id = 7L, Code = "ENFORCEMENT_VIGILANCE", Name = "Enforcement and Vigilance", Enabled = true },
        new { Id = 8L, Code = "HORTICULTURE", Name = "Horticulture", Enabled = true },
        new { Id = 9L, Code = "PUBLIC_HEALTH", Name = "Public Health", Enabled = true },
    ];

    internal static object[] Categories { get; } =
    [
        new { Id = 1L, Code = "ROADS", Name = "Roads", DepartmentId = 1L, IconCode = "road", TargetHours = 168 },
        new { Id = 2L, Code = "STREETLIGHTS", Name = "Streetlights", DepartmentId = 2L, IconCode = "streetlight", TargetHours = 48 },
        new { Id = 3L, Code = "GARBAGE", Name = "Garbage", DepartmentId = 3L, IconCode = "garbage", TargetHours = 24 },
        new { Id = 4L, Code = "WATER_SUPPLY", Name = "Water supply", DepartmentId = 4L, IconCode = "water", TargetHours = 48 },
        new { Id = 5L, Code = "DRAINAGE", Name = "Drainage", DepartmentId = 5L, IconCode = "drain", TargetHours = 72 },
        new { Id = 6L, Code = "SEWER_OVERFLOW", Name = "Sewer overflow", DepartmentId = 5L, IconCode = "sewer", TargetHours = 24 },
        new { Id = 7L, Code = "WATERLOGGING", Name = "Waterlogging", DepartmentId = 5L, IconCode = "waterlogging", TargetHours = 24 },
        new { Id = 8L, Code = "STRAY_ANIMALS", Name = "Stray animals", DepartmentId = 6L, IconCode = "animal", TargetHours = 48 },
        new { Id = 9L, Code = "DEAD_ANIMAL_REMOVAL", Name = "Dead animal removal", DepartmentId = 6L, IconCode = "carcass", TargetHours = 12 },
        new { Id = 10L, Code = "ENCROACHMENT", Name = "Encroachment", DepartmentId = 7L, IconCode = "encroachment", TargetHours = 168 },
        new { Id = 11L, Code = "ILLEGAL_HOARDINGS", Name = "Illegal hoardings", DepartmentId = 7L, IconCode = "hoarding", TargetHours = 120 },
        new { Id = 12L, Code = "PARKS_AND_GARDENS", Name = "Parks and gardens", DepartmentId = 8L, IconCode = "park", TargetHours = 168 },
        new { Id = 13L, Code = "FALLEN_TREES", Name = "Fallen trees", DepartmentId = 8L, IconCode = "tree", TargetHours = 24 },
        new { Id = 14L, Code = "PUBLIC_TOILETS", Name = "Public toilets", DepartmentId = 3L, IconCode = "toilet", TargetHours = 48 },
        new { Id = 15L, Code = "MOSQUITO_CONTROL", Name = "Mosquito control", DepartmentId = 9L, IconCode = "mosquito", TargetHours = 72 },
        new { Id = 16L, Code = "DAMAGED_FOOTPATHS", Name = "Damaged footpaths", DepartmentId = 1L, IconCode = "footpath", TargetHours = 168 },
    ];
}
