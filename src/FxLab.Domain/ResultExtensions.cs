namespace FxLab.Domain;

public static class ResultExtensions
{
    public static Result<TOut> Map<T, TOut>(this Result<T> result, Func<T, TOut> map)
        => result.IsSuccess
            ? Result<TOut>.Success(map(result.Value))
            : Result<TOut>.Failure(result.Error);

    public static Result<TOut> Bind<T, TOut>(this Result<T> result, Func<T, Result<TOut>> bind)
        => result.IsSuccess
            ? bind(result.Value)
            : Result<TOut>.Failure(result.Error);
}