namespace SupportDesk.Application.Common;

public class Result
{
    private readonly Error? _error;

    private protected Result(Error? error) => _error = error;

    public static Result Success { get; } = new(null);

    public bool IsSuccess => _error is null;

    public Error Error => _error ?? throw new InvalidOperationException("A successful result has no error.");

    public static implicit operator Result(Error error) => new(error);
}
