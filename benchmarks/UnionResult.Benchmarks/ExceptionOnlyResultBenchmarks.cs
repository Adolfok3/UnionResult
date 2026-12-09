using BenchmarkDotNet.Attributes;
using UnionResult;

namespace UnionResult.Benchmarks;

/// <summary>
/// Compares the non-generic Result from each package: no payload, just a
/// success/failure signal plus (on failure) the causing exception. FluentResults keeps a
/// reasons list rather than an exception, so its failure payload is read as the first
/// <c>IReason</c> from <c>Reasons</c>. Ardalis.Result keeps a list of error strings
/// rather than an exception, so its failure payload is read as the first entry of
/// <c>Errors</c>.
/// </summary>
[Config(typeof(InProcessConfig))]
public class ExceptionOnlyResultBenchmarks
{
    private static readonly InvalidOperationException FailureException = new("boom");
    private static readonly string FailureMessage = "boom";

    private Result _unionSuccess;
    private Result _unionFailure;
    private OperationResult.Result _operationSuccess;
    private OperationResult.Result _operationFailure;
    private FluentResults.Result? _fluentSuccess;
    private FluentResults.Result? _fluentFailure;
    private Ardalis.Result.Result? _ardalisSuccess;
    private Ardalis.Result.Result? _ardalisFailure;

    [GlobalSetup]
    public void Setup()
    {
        _unionSuccess = Result.Success();
        _unionFailure = Result.Failure(FailureException);
        _operationSuccess = OperationResult.Result.Success();
        _operationFailure = OperationResult.Result.Error(FailureException);
        _fluentSuccess = FluentResults.Result.Ok();
        _fluentFailure = FluentResults.Result.Fail(FailureMessage);
        _ardalisSuccess = Ardalis.Result.Result.Success();
        _ardalisFailure = Ardalis.Result.Result.Error(FailureMessage);
    }

    [Benchmark]
    public bool UnionResultCreateSuccess() => Result.Success().IsSuccess;

    [Benchmark]
    public bool OperationResultCreateSuccess() => OperationResult.Result.Success().IsSuccess;

    [Benchmark]
    public Exception UnionResultCreateFailure() => Result.Failure(FailureException).AsException();

    [Benchmark]
    public Exception OperationResultCreateFailure() => OperationResult.Result.Error(FailureException).Exception!;

    [Benchmark]
    public bool UnionResultReadSuccess() => _unionSuccess.IsSuccess;

    [Benchmark]
    public bool OperationResultReadSuccess() => _operationSuccess.IsSuccess;

    [Benchmark]
    public Exception UnionResultReadFailure() => _unionFailure.AsException();

    [Benchmark]
    public Exception OperationResultReadFailure() => _operationFailure.Exception!;

    [Benchmark]
    public bool FluentResultsCreateSuccess() => FluentResults.Result.Ok().IsSuccess;

    [Benchmark]
    public FluentResults.IReason FluentResultsCreateFailure() => FluentResults.Result.Fail(FailureMessage).Reasons[0];

    [Benchmark]
    public bool FluentResultsReadSuccess() => _fluentSuccess!.IsSuccess;

    [Benchmark]
    public FluentResults.IReason FluentResultsReadFailure() => _fluentFailure!.Reasons[0];

    [Benchmark]
    public bool ArdalisResultCreateSuccess() => Ardalis.Result.Result.Success().IsSuccess;

    [Benchmark]
    public string ArdalisResultCreateFailure() => Ardalis.Result.Result.Error(FailureMessage).Errors.First();

    [Benchmark]
    public bool ArdalisResultReadSuccess() => _ardalisSuccess!.IsSuccess;

    [Benchmark]
    public string ArdalisResultReadFailure() => _ardalisFailure!.Errors.First();
}
