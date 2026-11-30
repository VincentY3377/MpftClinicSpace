using MpftClinicSpace.Web.Domain;

namespace MpftClinicSpace.Tests.Unit;

public class ClinicalSpaceRequestTests
{
    private static readonly DateTime NowUtc = new(2026, 6, 1, 9, 0, 0, DateTimeKind.Utc);

    private static ClinicalSpaceRequest NewRequest() => ClinicalSpaceRequest.Submit(
        requesterId: 1,
        costCode: "ABC123",
        budgetHolderName: "Dana Budget",
        budgetHolderEmail: "dana@test.example",
        buildingId: 1,
        startDateTime: new DateTime(2026, 6, 10, 9, 0, 0),
        endDateTime: new DateTime(2026, 6, 10, 12, 0, 0),
        sinkRequired: false,
        clinicalCouchRequired: true,
        additionalRequirements: null,
        nowUtc: NowUtc);

    [Fact]
    public void Submit_EndNotAfterStart_Throws()
    {
        var start = new DateTime(2026, 6, 10, 9, 0, 0);

        Assert.Throws<ArgumentException>(() => ClinicalSpaceRequest.Submit(
            1, "ABC123", "Dana", "dana@test.example", 1, start, start, false, false, null, NowUtc));
    }

    [Fact]
    public void Accept_SetsDecisionDetails()
    {
        var request = NewRequest();
        var originalStamp = request.ConcurrencyStamp;

        request.Accept(administratorId: 3, nowUtc: NowUtc.AddHours(1), notes: null);

        Assert.Equal(RequestStatus.Accepted, request.Status);
        Assert.Equal(3, request.DecidedById);
        Assert.Equal(NowUtc.AddHours(1), request.DecidedAtUtc);
        Assert.Equal(NowUtc.AddHours(1), request.UpdatedAtUtc);
        Assert.NotEqual(originalStamp, request.ConcurrencyStamp);
    }

    [Fact]
    public void Reject_WithoutReason_Throws()
    {
        var request = NewRequest();

        Assert.Throws<ArgumentException>(() => request.Reject(3, NowUtc, " "));
    }

    [Fact]
    public void Decide_Twice_Throws()
    {
        var request = NewRequest();
        request.Accept(3, NowUtc, null);

        Assert.Throws<InvalidOperationException>(() => request.Reject(3, NowUtc, "Too late"));
    }

    [Theory]
    [InlineData("CSR-000042", 42)]
    [InlineData("csr-42", 42)]
    [InlineData(" 42 ", 42)]
    public void RequestReference_TryParse_AcceptsCommonForms(string text, int expected)
    {
        Assert.True(RequestReference.TryParse(text, out var id));
        Assert.Equal(expected, id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("CSR-")]
    [InlineData("Harplands")]
    [InlineData("-5")]
    public void RequestReference_TryParse_RejectsOtherText(string text)
    {
        Assert.False(RequestReference.TryParse(text, out _));
    }
}
