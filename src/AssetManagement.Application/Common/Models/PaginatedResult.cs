using AssetManagement.Application.Common.Constants;
using AssetManagement.Domain.Enums;

namespace AssetManagement.Application.Common.Models;

public class PaginatedResult<T> : Result
{
    public List<T>? Data { get; set; }
    public int CurrentPage { get; set; }
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
    public int PageSize { get; set; }
    public bool HasPreviousPage => CurrentPage > 1;
    public bool HasNextPage => CurrentPage < TotalPages;

    public static PaginatedResult<T> Success(List<T> data, int count, int page, int pageSize) => new()
    {
        Succeeded = true,
        Data = data,
        CurrentPage = page,
        PageSize = pageSize,
        TotalCount = count,
        TotalPages = (int)Math.Ceiling(count / (double)pageSize),
        Status = HttpStatus.OK,
        Message = data.Count > 0 ? ApplicationConstants.MessageResponse.Got : string.Empty
    };

    public PaginatedResult<TOut> Map<TOut>(Func<T, TOut> selector) => new()
    {
        Succeeded = Succeeded,
        Message = Message,
        Status = Status,
        Data = Data?.Select(selector).ToList(),
        CurrentPage = CurrentPage,
        TotalPages = TotalPages,
        TotalCount = TotalCount,
        PageSize = PageSize
    };

    public static new PaginatedResult<T> Fail(string message, HttpStatus status = HttpStatus.InternalServerError) =>
        new() { Succeeded = false, Message = message, Status = status };
}
