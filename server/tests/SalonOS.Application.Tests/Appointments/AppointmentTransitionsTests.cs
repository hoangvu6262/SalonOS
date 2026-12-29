using SalonOS.Domain.Appointments;
using Xunit;

namespace SalonOS.Application.Tests.Appointments;

public sealed class AppointmentTransitionsTests
{
    private static readonly TimeZoneInfo Tokyo = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tokyo");
    private static readonly TimeZoneInfo NewYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

    [Fact]
    public void CreateStatusRulesMatchSpecification()
    {
        Assert.Equal(AppointmentStatus.PendingAssignment, AppointmentTransitions.ForCreate(null, confirm: false));
        Assert.Null(AppointmentTransitions.ForCreate(null, confirm: true));
        Assert.Equal(AppointmentStatus.PendingConfirmation, AppointmentTransitions.ForCreate(Guid.NewGuid(), confirm: false));
        Assert.Equal(AppointmentStatus.Confirmed, AppointmentTransitions.ForCreate(Guid.NewGuid(), confirm: true));
    }

    [Fact]
    public void AssignConfirmMoveAndCancelRespectTerminalState()
    {
        Assert.Equal(AppointmentStatus.PendingConfirmation, AppointmentTransitions.ForAssign(AppointmentStatus.PendingAssignment, false));
        Assert.Equal(AppointmentStatus.Confirmed, AppointmentTransitions.ForAssign(AppointmentStatus.PendingAssignment, true));
        Assert.Equal(AppointmentStatus.Confirmed, AppointmentTransitions.ForAssign(AppointmentStatus.Confirmed, false));
        Assert.Null(AppointmentTransitions.ForAssign(AppointmentStatus.Cancelled, false));

        Assert.True(AppointmentTransitions.CanConfirm(AppointmentStatus.PendingConfirmation));
        Assert.False(AppointmentTransitions.CanConfirm(AppointmentStatus.PendingAssignment));
        Assert.False(AppointmentTransitions.CanConfirm(AppointmentStatus.Confirmed));
        Assert.False(AppointmentTransitions.CanConfirm(AppointmentStatus.Cancelled));

        Assert.True(AppointmentTransitions.CanMove(AppointmentStatus.PendingAssignment));
        Assert.True(AppointmentTransitions.CanMove(AppointmentStatus.PendingConfirmation));
        Assert.True(AppointmentTransitions.CanMove(AppointmentStatus.Confirmed));
        Assert.False(AppointmentTransitions.CanMove(AppointmentStatus.Cancelled));

        Assert.True(AppointmentTransitions.CanCancel(AppointmentStatus.PendingAssignment));
        Assert.True(AppointmentTransitions.CanCancel(AppointmentStatus.PendingConfirmation));
        Assert.True(AppointmentTransitions.CanCancel(AppointmentStatus.Confirmed));
        Assert.False(AppointmentTransitions.CanCancel(AppointmentStatus.Cancelled));
    }

    [Fact]
    public void ResolvesExplicitEndAndRejectsInvalidEnds()
    {
        var start = new DateTime(2026, 12, 29, 10, 0, 0, DateTimeKind.Unspecified);

        var omitted = AppointmentTime.ResolveDurationMinutes(start, null, Tokyo);
        Assert.True(omitted.IsValid);
        Assert.Null(omitted.Minutes);

        var valid = AppointmentTime.ResolveDurationMinutes(start, new DateTime(2026, 12, 29, 11, 30, 0), Tokyo);
        Assert.True(valid.IsValid);
        Assert.Equal(90, valid.Minutes);

        var midnightCross = AppointmentTime.ResolveDurationMinutes(
            new DateTime(2026, 12, 29, 23, 30, 0),
            new DateTime(2026, 12, 30, 0, 30, 0),
            Tokyo);
        Assert.True(midnightCross.IsValid);
        Assert.Equal(60, midnightCross.Minutes);

        Assert.Equal(AppointmentTimeError.InvalidEnd, AppointmentTime.ResolveDurationMinutes(start, start, Tokyo).Error);
        Assert.Equal(AppointmentTimeError.InvalidEnd, AppointmentTime.ResolveDurationMinutes(start, start.AddMinutes(-15), Tokyo).Error);
        Assert.Equal(AppointmentTimeError.InvalidEnd, AppointmentTime.ResolveDurationMinutes(start, start.AddSeconds(30), Tokyo).Error);
        Assert.Equal(AppointmentTimeError.InvalidStart, AppointmentTime.ResolveDurationMinutes(new DateTime(2026, 3, 8, 2, 30, 0), null, NewYork).Error);
        Assert.Equal(AppointmentTimeError.InvalidEnd, AppointmentTime.ResolveDurationMinutes(
            new DateTime(2026, 11, 1, 0, 30, 0),
            new DateTime(2026, 11, 1, 1, 30, 0),
            NewYork).Error);
    }
}
