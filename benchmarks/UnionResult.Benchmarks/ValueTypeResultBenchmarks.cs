using BenchmarkDotNet.Attributes;
using UnionResult;

namespace UnionResult.Benchmarks;

/// <summary>
/// Compares the three packages when T is a value type (int). Result&lt;T&gt; stores T and
/// Exception in their own typed fields behind a tag (the union "non-boxing access
/// pattern" via TryGetValue), so AsValue()/AsException() never box; OperationResult.Result&lt;T&gt;
/// likewise stores T directly in a typed field. Both packages still expose a boxing
/// `object? Value` property (required by IUnion for UnionResult; OperationResult has no
/// such requirement but its own `.Value` is already unboxed for value types), but neither
/// AsValue() nor a normal consumer needs to go through it.
///
/// FluentResults.Result&lt;T&gt; is a class: its success value sits in a field, and a failure
/// carries an allocated List&lt;IReason&gt;, so its failure path allocates where the other two
/// packages do not.
///
/// Ardalis.Result.Result&lt;T&gt; is likewise a class, and its failure carries an allocated
/// array of string error messages, so it allocates on the failure path like FluentResults.
/// It has no exception payload, so the failure path is read as the first entry of
/// <c>Errors</c> rather than an <c>Exception</c>.
///
/// Create and Read are benchmarked separately so the cost of producing a Result isn't
/// conflated with the cost of consuming one. Both go through the non-boxing accessor
/// (AsValue()/.Value) so the numbers reflect how the API is actually meant to be used.
/// </summary>
[Config(typeof(InProcessConfig))]
public class ValueTypeResultBenchmarks
{
    private static readonly int SuccessValue = 42;
    private static readonly InvalidOperationException FailureException = new("boom");
    private static readonly string FailureMessage = "boom";

    private Result<int> _unionSuccess;
    private Result<int> _unionFailure;
    private OperationResult.Result<int> _operationSuccess;
    private OperationResult.Result<int> _operationFailure;
    private FluentResults.Result<int>? _fluentSuccess;
    private FluentResults.Result<int>? _fluentFailure;
    private Ardalis.Result.Result<int>? _ardalisSuccess;
    private Ardalis.Result.Result<int>? _ardalisFailure;

    [GlobalSetup]
    public void Setup()
    {
        _unionSuccess = Result<int>.Success(SuccessValue);
        _unionFailure = Result<int>.Failure(FailureException);
        _operationSuccess = OperationResult.Result.Success(SuccessValue);
        _operationFailure = OperationResult.Result.Error<int>(FailureException);
        _fluentSuccess = FluentResults.Result.Ok(SuccessValue);
        _fluentFailure = FluentResults.Result.Fail<int>(FailureMessage);
        _ardalisSuccess = Ardalis.Result.Result<int>.Success(SuccessValue);
        _ardalisFailure = Ardalis.Result.Result<int>.Error(FailureMessage);
    }

    [Benchmark]
    public int UnionResultCreateSuccess() => Result<int>.Success(SuccessValue).AsValue();

    [Benchmark]
    public int OperationResultCreateSuccess() => OperationResult.Result.Success(SuccessValue).GetValueOrDefault()!;

    [Benchmark]
    public Exception UnionResultCreateFailure() => Result<int>.Failure(FailureException).AsException();

    [Benchmark]
    public Exception OperationResultCreateFailure() => OperationResult.Result.Error<int>(FailureException).Exception!;

    [Benchmark]
    public int UnionResultReadSuccess() => _unionSuccess.AsValue();

    [Benchmark]
    public int OperationResultReadSuccess() => _operationSuccess.GetValueOrDefault()!;

    [Benchmark]
    public Exception UnionResultReadFailure() => _unionFailure.AsException();

    [Benchmark]
    public Exception OperationResultReadFailure() => _operationFailure.Exception!;

    [Benchmark]
    public int FluentResultsCreateSuccess() => FluentResults.Result.Ok(SuccessValue).Value;

    [Benchmark]
    public FluentResults.IReason FluentResultsCreateFailure() => FluentResults.Result.Fail<int>(FailureMessage).Reasons[0];

    [Benchmark]
    public int FluentResultsReadSuccess() => _fluentSuccess!.Value;

    [Benchmark]
    public FluentResults.IReason FluentResultsReadFailure() => _fluentFailure!.Reasons[0];

    [Benchmark]
    public int ArdalisResultCreateSuccess() => Ardalis.Result.Result<int>.Success(SuccessValue).Value;

    [Benchmark]
    public string ArdalisResultCreateFailure() => Ardalis.Result.Result<int>.Error(FailureMessage).Errors.First();

    [Benchmark]
    public int ArdalisResultReadSuccess() => _ardalisSuccess!.Value;

    [Benchmark]
    public string ArdalisResultReadFailure() => _ardalisFailure!.Errors.First();
}
