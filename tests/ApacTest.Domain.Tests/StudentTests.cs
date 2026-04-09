using ApacTest.Domain.Entities;
using FluentAssertions;

namespace ApacTest.Domain.Tests;

[TestFixture]
public class StudentTests
{
    [Test]
    public void HasAllergenConflict_WhenMatchingAllergen_ShouldReturnTrue()
    {
        var student = new Student(Guid.NewGuid(), "Tom", Guid.NewGuid(), new[] { "nuts" });

        student.HasAllergenConflict(new[] { "Nuts", "Dairy" }).Should().BeTrue();
    }

    [Test]
    public void HasAllergenConflict_WhenNoMatchingAllergen_ShouldReturnFalse()
    {
        var student = new Student(Guid.NewGuid(), "Tom", Guid.NewGuid(), new[] { "nuts" });

        student.HasAllergenConflict(new[] { "dairy", "gluten" }).Should().BeFalse();
    }

    [Test]
    public void HasAllergenConflict_WhenStudentHasNoAllergens_ShouldReturnFalse()
    {
        var student = new Student(Guid.NewGuid(), "Tom", Guid.NewGuid());

        student.HasAllergenConflict(new[] { "nuts" }).Should().BeFalse();
    }

    [Test]
    public void HasAllergenConflict_CaseInsensitive_ShouldReturnTrue()
    {
        var student = new Student(Guid.NewGuid(), "Tom", Guid.NewGuid(), new[] { "DAIRY" });

        student.HasAllergenConflict(new[] { "dairy" }).Should().BeTrue();
    }
}
