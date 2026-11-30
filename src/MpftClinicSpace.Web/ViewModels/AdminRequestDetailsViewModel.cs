using MpftClinicSpace.Web.Services;

namespace MpftClinicSpace.Web.ViewModels;

public sealed class AdminRequestDetailsViewModel
{
    public RequestDetails Request { get; init; } = null!;

    public DecisionInputModel DecisionForm { get; init; } = new();
}
