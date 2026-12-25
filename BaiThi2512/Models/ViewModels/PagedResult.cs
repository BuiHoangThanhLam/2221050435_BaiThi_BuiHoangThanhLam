namespace BaiThi2512.Models.ViewModels;

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int PageIndex,
    int PageSize,
    int TotalCount)
{
    public int PageCount => (int)Math.Ceiling(TotalCount / (double)PageSize);
}
