using AssetManagement.Domain.Enums;

namespace AssetManagement.Application.Common.Models;

public class Result
{
    public HttpStatus Status { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool Succeeded { get; set; }

    public static Result Success(string? message = null, HttpStatus status = HttpStatus.OK) =>
        new() { Succeeded = true, Message = message ?? string.Empty, Status = status };

    public static Result Fail(string message, HttpStatus status = HttpStatus.BadRequest) =>
        new() { Succeeded = false, Message = message, Status = status };
}

public class Result<T> : Result
{
    public T Data { get; set; } = default!;

    public static Result<T> Success(T data, string? message = null, HttpStatus status = HttpStatus.OK) =>
        new() { Succeeded = true, Data = data, Message = message ?? string.Empty, Status = status };

    public static new Result<T> Fail(string message, HttpStatus status = HttpStatus.BadRequest) =>
        new() { Succeeded = false, Message = message, Status = status };

    public static Result<T> NotFound(string message) => Fail(message, HttpStatus.NotFound);

    public Result<TOut> Map<TOut>(Func<T, TOut> selector) => new()
    {
        Succeeded = Succeeded,
        Message = Message,
        Status = Status,
        Data = Succeeded && Data is not null ? selector(Data) : default!
    };
}
