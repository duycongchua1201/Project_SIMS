namespace SIMS.Application.Common;

    // Represents expected business outcomes without throwing for common failures such as duplicate codes or full classes.
public class Result
{
    public bool Succeeded { get; protected set; }
    public string? Error { get; protected set; }

    public static Result Success() => new() { Succeeded = true };
    public static Result Fail(string error) => new() { Succeeded = false, Error = error };
}

public class Result<T> : Result
{
    public T? Data { get; private set; }

    public static Result<T> Success(T data) => new() { Succeeded = true, Data = data };
    public new static Result<T> Fail(string error) => new() { Succeeded = false, Error = error };
}
