using BenchmarkDotNet.Attributes;
using UnionResult;

namespace UnionResult.Benchmarks;

/// <summary>
/// Compares the three packages when T is a reference type (Product). Neither package
/// needs to box a reference type, so this isolates the pure wrapping/reading overhead
/// of each Result shape from the boxing cost measured in <see cref="ValueTypeResultBenchmarks"/>.
/// FluentResults.Result&lt;Product&gt; is a class, so its create path allocates the result
/// object itself on top of the reasons list its failures carry.
/// Ardalis.Result.Result&lt;Product&gt; is also a class, so its create path allocates the
/// result object too, and its failure carries an allocated array of error strings. It has
/// no exception payload, so the failure path is read as the first entry of <c>Errors</c>.
/// Create and Read are benchmarked separately for the same reason as the value-type case:
/// it keeps the two costs (producing vs consuming a Result) from being conflated. Both use
/// the non-boxing accessor (AsValue()/.Value), matching normal API usage.
/// </summary>
[Config(typeof(InProcessConfig))]
public class ReferenceTypeResultBenchmarks
{
    private static readonly Product SuccessValue = new(1, "Keyboard", 199.90m);
    private static readonly InvalidOperationException FailureException = new("boom");
    private static readonly string FailureMessage = "boom";

    private Result<Product> _unionSuccess;
    private Result<Product> _unionFailure;
    private OperationResult.Result<Product> _operationSuccess;
    private OperationResult.Result<Product> _operationFailure;
    private FluentResults.Result<Product>? _fluentSuccess;
    private FluentResults.Result<Product>? _fluentFailure;
    private Ardalis.Result.Result<Product>? _ardalisSuccess;
    private Ardalis.Result.Result<Product>? _ardalisFailure;

    [GlobalSetup]
    public void Setup()
    {
        _unionSuccess = Result<Product>.Success(SuccessValue);
        _unionFailure = Result<Product>.Failure(FailureException);
        _operationSuccess = OperationResult.Result.Success(SuccessValue);
        _operationFailure = OperationResult.Result.Error<Product>(FailureException);
        _fluentSuccess = FluentResults.Result.Ok(SuccessValue);
        _fluentFailure = FluentResults.Result.Fail<Product>(FailureMessage);
        _ardalisSuccess = Ardalis.Result.Result<Product>.Success(SuccessValue);
        _ardalisFailure = Ardalis.Result.Result<Product>.Error(FailureMessage);
    }

    [Benchmark]
    public Product UnionResultCreateSuccess() => Result<Product>.Success(SuccessValue).AsValue();

    [Benchmark]
    public Product OperationResultCreateSuccess() => OperationResult.Result.Success(SuccessValue).GetValueOrDefault()!;

    [Benchmark]
    public Exception UnionResultCreateFailure() => Result<Product>.Failure(FailureException).AsException();

    [Benchmark]
    public Exception OperationResultCreateFailure() => OperationResult.Result.Error<Product>(FailureException).Exception!;

    [Benchmark]
    public Product UnionResultReadSuccess() => _unionSuccess.AsValue();

    [Benchmark]
    public Product OperationResultReadSuccess() => _operationSuccess.GetValueOrDefault()!;

    [Benchmark]
    public Exception UnionResultReadFailure() => _unionFailure.AsException();

    [Benchmark]
    public Exception OperationResultReadFailure() => _operationFailure.Exception!;

    [Benchmark]
    public Product FluentResultsCreateSuccess() => FluentResults.Result.Ok(SuccessValue).Value;

    [Benchmark]
    public FluentResults.IReason FluentResultsCreateFailure() => FluentResults.Result.Fail<Product>(FailureMessage).Reasons[0];

    [Benchmark]
    public Product FluentResultsReadSuccess() => _fluentSuccess!.Value!;

    [Benchmark]
    public FluentResults.IReason FluentResultsReadFailure() => _fluentFailure!.Reasons[0];

    [Benchmark]
    public Product ArdalisResultCreateSuccess() => Ardalis.Result.Result<Product>.Success(SuccessValue).Value;

    [Benchmark]
    public string ArdalisResultCreateFailure() => Ardalis.Result.Result<Product>.Error(FailureMessage).Errors.First();

    [Benchmark]
    public Product ArdalisResultReadSuccess() => _ardalisSuccess!.Value!;

    [Benchmark]
    public string ArdalisResultReadFailure() => _ardalisFailure!.Errors.First();
}
