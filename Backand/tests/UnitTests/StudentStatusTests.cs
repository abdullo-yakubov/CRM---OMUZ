using Domain.Entities;
using Domain.Enums;

namespace UnitTests;

public sealed class StudentStatusTests
{
    [Fact]
    public void Enrolled_can_become_active_and_records_history()
    {
        var actor = Guid.NewGuid();
        var student = NewStudent(StudentStatus.Enrolled);
        student.ChangeStatus(StudentStatus.Active, "Registration approved", actor);
        Assert.Equal(StudentStatus.Active, student.Status);
        var change = Assert.Single(student.StatusHistory);
        Assert.Equal(StudentStatus.Enrolled, change.OldStatus);
        Assert.Equal(actor, change.ChangedBy);
    }

    [Theory]
    [InlineData(StudentStatus.Enrolled, StudentStatus.Finished)]
    [InlineData(StudentStatus.Finished, StudentStatus.Active)]
    [InlineData(StudentStatus.Active, StudentStatus.Enrolled)]
    public void Invalid_transition_is_rejected(StudentStatus current, StudentStatus next)
    {
        var student = NewStudent(current);
        Assert.Throws<InvalidOperationException>(() => student.ChangeStatus(next, "invalid", Guid.NewGuid()));
        Assert.Equal(current, student.Status);
        Assert.Empty(student.StatusHistory);
    }

    private static Student NewStudent(StudentStatus status) => new() { FirstName = "Test", LastName = "Student", BranchId = Guid.NewGuid(), Status = status };
}
