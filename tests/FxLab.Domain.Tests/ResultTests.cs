namespace FxLab.Domain.Tests;

public class ResultTests
{
    private static readonly Error Boom = new("test.boom", "Something went wrong.");

    private static Result<int> Half(int n) =>
        n % 2 == 0
            ? Result<int>.Success(n / 2)
            : Result<int>.Failure(new Error("test.odd", "Odd number.", "n"));

    [Fact]
    public void Success_HoldsValue()
    {
        var result = Result<int>.Success(42);

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void Failure_HoldsError()
    {
        var result = Result<int>.Failure(Boom);

        Assert.True(result.IsFailure);
        Assert.False(result.IsSuccess);
        Assert.Equal(Boom, result.Error);
    }

    [Fact]
    public void Failure_WithNullError_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => Result<int>.Failure(null!));
    }

    [Fact]
    public void Value_OnFailure_Throws()
    {
        var result = Result<int>.Failure(Boom);

        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void Error_OnSuccess_Throws()
    {
        var result = Result<int>.Success(1);

        Assert.Throws<InvalidOperationException>(() => result.Error);
    }

    [Fact]
    public void DefaultResult_IsFailure_NotSuccess()
    {
        var result = default(Result<int>);

        Assert.True(result.IsFailure);
        Assert.Equal("result.uninitialised", result.Error.Code);
    }

    [Fact]
    public void Match_OnSuccess_RunsSuccessBranch()
    {
        var text = Result<int>.Success(5).Match(v => $"ok {v}", e => $"fail {e.Code}");

        Assert.Equal("ok 5", text);
    }

    [Fact]
    public void Match_OnFailure_RunsFailureBranch()
    {
        var text = Result<int>.Failure(Boom).Match(v => $"ok {v}", e => $"fail {e.Code}");

        Assert.Equal("fail test.boom", text);
    }

    [Fact]
    public void Map_OnSuccess_TransformsValue()
    {
        var result = Result<int>.Success(21).Map(x => x * 2);

        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void Map_OnFailure_KeepsErrorAndSkipsFunction()
    {
        var called = false;

        var result = Result<int>.Failure(Boom).Map(x =>
        {
            called = true;
            return x * 2;
        });

        Assert.False(called);
        Assert.Equal(Boom, result.Error);
    }

    [Fact]
    public void Bind_OnSuccess_ChainsToNextResult()
    {
        var result = Result<int>.Success(8).Bind(Half).Bind(Half);

        Assert.Equal(2, result.Value);
    }

    [Fact]
    public void Bind_WhenSecondStepFails_ReturnsThatError()
    {
        var result = Result<int>.Success(6).Bind(Half).Bind(Half);

        Assert.True(result.IsFailure);
        Assert.Equal("test.odd", result.Error.Code);
    }

    [Fact]
    public void Bind_WhenFirstStepFails_SkipsRemainingSteps()
    {
        var steps = 0;

        var result = Result<int>.Failure(Boom).Bind(x =>
        {
            steps++;
            return Half(x);
        });

        Assert.Equal(0, steps);
        Assert.Equal(Boom, result.Error);
    }

    [Fact]
    public void Unit_AllValuesAreEqual()
    {
        Assert.Equal(default(Unit), Unit.Value);
    }
}