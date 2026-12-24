using System.Collections;
using System.Reflection;
using CivicPulse.Domain.Entities;

namespace CivicPulse.UnitTests.Domain;

/// <summary>
/// IMP-052 / IMP-053: each entity's scalar property count matches DATABASE_SCHEMA §8 column counts.
/// </summary>
public sealed class EntityColumnCountTests
{
    [Theory]
    [Trait("Req", "IMP-052")]
    [InlineData(typeof(Department), 4)]
    [InlineData(typeof(Category), 6)]
    [InlineData(typeof(User), 19)]
    [InlineData(typeof(LoginSession), 5)]
    public void Account_entity_scalar_property_count_matches_schema(Type entityType, int expectedColumns)
    {
        Assert.Equal(expectedColumns, CountScalarProperties(entityType));
    }

    [Theory]
    [Trait("Req", "IMP-053")]
    [InlineData(typeof(Complaint), 22)]
    [InlineData(typeof(ComplaintEvidence), 8)]
    [InlineData(typeof(EvidenceContent), 2)]
    [InlineData(typeof(ComplaintEvent), 10)]
    [InlineData(typeof(AdministrationEvent), 6)]
    [InlineData(typeof(ComplaintSupport), 3)]
    public void Complaint_entity_scalar_property_count_matches_schema(Type entityType, int expectedColumns)
    {
        Assert.Equal(expectedColumns, CountScalarProperties(entityType));
    }

    private static int CountScalarProperties(Type type)
    {
        return type
            .GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Count(IsScalarColumnProperty);
    }

    private static bool IsScalarColumnProperty(PropertyInfo property)
    {
        if (property.GetIndexParameters().Length > 0)
        {
            return false;
        }

        // Computed helpers (e.g. Complaint.IsDeleted) are not schema columns.
        if (property.SetMethod is null)
        {
            return false;
        }

        var type = property.PropertyType;
        if (type == typeof(string) || type == typeof(byte[]))
        {
            return true;
        }

        // EF navigations are not schema columns.
        if (type.IsClass)
        {
            return false;
        }

        return !typeof(IEnumerable).IsAssignableFrom(type);
    }
}
