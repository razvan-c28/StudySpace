using StudySpace.Core.Exceptions;
using StudySpace.Core.Models;
using StudySpace.Core.Services;

namespace StudySpace.UnitTests;

public class FeeEstimatorTests
{
    private readonly FeeEstimator _estimator = new();
    private readonly DateOnly _today = new(2026, 10, 1);

    private static StudyRoom GroupRoom => new()
    {
        Id = 3,
        Code = "B201",
        Name = "B201 - Team Room North",
        Category = SpaceCategory.GroupRoom,
        HourlyRate = 40m,
        Capacity = 6
    };

    // boundary tests for valid session lengths (1h min, normal 3h, 6h max)
    [Theory]
    [InlineData(8, 9, 1, 40)]
    [InlineData(10, 13, 3, 120)]
    [InlineData(16, 22, 6, 240)]
    public void Estimate_ValidDurationAndHours_ReturnsExpectedTotal(int start, int end, int expectedHours, decimal expectedFee)
    {
        var result = _estimator.Estimate(GroupRoom, _today.AddDays(1), start, end, attendees: 2, includeEquipmentKit: false, isStudent: false, voucherCode: null, _today);

        Assert.Equal(expectedHours, result.DurationHours);
        Assert.Equal(expectedFee, result.RoomFee);
        Assert.Equal(expectedFee, result.TotalFee);
        Assert.Null(result.DiscountLabel);
    }

    // boundary tests for invalid operating hours and duration (before 8, after 22, 0h, 7h)
    [Theory]
    [InlineData(7, 9)]
    [InlineData(20, 23)]
    [InlineData(12, 12)]
    [InlineData(14, 12)]
    [InlineData(10, 17)]
    public void Estimate_InvalidHoursOrDuration_ThrowsValidationException(int start, int end)
    {
        Assert.Throws<ReservationValidationException>(() =>
            _estimator.Estimate(GroupRoom, _today.AddDays(1), start, end, attendees: 2, includeEquipmentKit: false, isStudent: false, voucherCode: null, _today));
    }

    // advance booking boundaries: yesterday (-1) and 31 days ahead are rejected
    [Theory]
    [InlineData(-1)]
    [InlineData(31)]
    public void Estimate_DateOutsideAllowedRange_ThrowsValidationException(int offsetDays)
    {
        Assert.Throws<ReservationValidationException>(() =>
            _estimator.Estimate(GroupRoom, _today.AddDays(offsetDays), 10, 12, attendees: 2, includeEquipmentKit: false, isStudent: false, voucherCode: null, _today));
    }

    [Theory]
    [InlineData(0)]  // today boundary
    [InlineData(30)] // max 30 days ahead boundary
    public void Estimate_DateOnValidBoundaries_Succeeds(int offsetDays)
    {
        var result = _estimator.Estimate(GroupRoom, _today.AddDays(offsetDays), 10, 12, attendees: 2, includeEquipmentKit: false, isStudent: false, voucherCode: null, _today);

        Assert.Equal(80m, result.TotalFee);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    [InlineData(7)] // above room capacity (6)
    public void Estimate_InvalidAttendeesCount_ThrowsValidationException(int attendees)
    {
        Assert.Throws<ReservationValidationException>(() =>
            _estimator.Estimate(GroupRoom, _today.AddDays(1), 10, 12, attendees, includeEquipmentKit: false, isStudent: false, voucherCode: null, _today));
    }

    [Fact]
    public void Estimate_WithEquipmentKitAndStudentDiscount_Applies20PercentOffSubtotal()
    {
        // room 2h * 40 = 80, kit = 15 -> subtotal 95, 20% off = 19, total = 76
        var result = _estimator.Estimate(GroupRoom, _today.AddDays(2), 10, 12, attendees: 4, includeEquipmentKit: true, isStudent: true, voucherCode: null, _today);

        Assert.Equal(80m, result.RoomFee);
        Assert.Equal(15m, result.EquipmentFee);
        Assert.Equal(19m, result.DiscountAmount);
        Assert.Equal(76m, result.TotalFee);
        Assert.Equal("Student ID (20%)", result.DiscountLabel);
    }

    [Theory]
    [InlineData("study10", 10, 12, 8, 72)]
    [InlineData(" STUDY10 ", 10, 12, 8, 72)]
    [InlineData("EXAM25", 10, 13, 30, 90)] // exact 3-hour minimum boundary for EXAM25
    public void Estimate_ValidVoucherCodes_AppliesDiscount(string voucher, int start, int end, decimal expectedDiscount, decimal expectedTotal)
    {
        var result = _estimator.Estimate(GroupRoom, _today.AddDays(2), start, end, attendees: 2, includeEquipmentKit: false, isStudent: false, voucherCode: voucher, _today);

        Assert.Equal(expectedDiscount, result.DiscountAmount);
        Assert.Equal(expectedTotal, result.TotalFee);
    }

    [Fact]
    public void Estimate_Exam25UnderThreeHours_ThrowsValidationException()
    {
        Assert.Throws<ReservationValidationException>(() =>
            _estimator.Estimate(GroupRoom, _today.AddDays(2), 10, 12, attendees: 2, includeEquipmentKit: false, isStudent: false, voucherCode: "EXAM25", _today));
    }

    [Fact]
    public void Estimate_UnknownVoucher_ThrowsValidationException()
    {
        Assert.Throws<ReservationValidationException>(() =>
            _estimator.Estimate(GroupRoom, _today.AddDays(2), 10, 12, attendees: 2, includeEquipmentKit: false, isStudent: false, voucherCode: "NOPE50", _today));
    }

    [Fact]
    public void Estimate_StudentAndExam25_DoesNotStack_PicksHigherDiscount()
    {
        // student is 20% and EXAM25 is 25%, so only 25% should apply (30 RON off 120)
        var result = _estimator.Estimate(GroupRoom, _today.AddDays(2), 10, 13, attendees: 3, includeEquipmentKit: false, isStudent: true, voucherCode: "EXAM25", _today);

        Assert.Equal(30m, result.DiscountAmount);
        Assert.Equal(90m, result.TotalFee);
        Assert.Equal("Voucher EXAM25 (25%)", result.DiscountLabel);
    }
}
