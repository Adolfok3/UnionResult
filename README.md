<div align="center">
  <img src="https://raw.githubusercontent.com/Adolfok3/UnionResult/main/assets/icon.png" alt="UnionResult">
</div>

# UnionResult

[![NuGet](https://img.shields.io/nuget/v/UnionResult.svg)](https://www.nuget.org/packages/UnionResult/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](./LICENSE)
[![.NET 11](https://img.shields.io/badge/.NET-11.0-512BD4)](https://dotnet.microsoft.com/)
[![C# union types](https://img.shields.io/badge/C%23-union%20types-informational)](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/union)
[![main](https://github.com/Adolfok3/UnionResult/actions/workflows/main.yml/badge.svg?branch=main)](https://github.com/Adolfok3/UnionResult/actions/workflows/main.yml)
[![tests](https://img.shields.io/github/actions/workflow/status/Adolfok3/UnionResult/main.yml?branch=main&label=tests)](https://github.com/Adolfok3/UnionResult/actions/workflows/main.yml)
[![tests count](https://img.shields.io/badge/tests-34%20passing-brightgreen)](./tests/UnionResult.Tests)
[![codecov](https://codecov.io/gh/Adolfok3/UnionResult/branch/main/graph/badge.svg)](https://codecov.io/gh/Adolfok3/UnionResult)

A Result pattern implementation for .NET, built on top of C#'s new native `union` types.

## Why

`UnionResult` isn't about functional programming for its own sake - it exists to avoid unnecessary exception overhead in everyday application code. Throwing and catching exceptions is expensive and meant for truly exceptional situations, not for outcomes an operation can expect and a caller should routinely handle (validation failures, "not found", a downstream call that failed). `Result`/`Result<T>` let a method return both possible outcomes explicitly, so the caller decides how to react instead of wrapping every call in `try`/`catch`.

Several packages already implement this pattern for .NET. What sets `UnionResult` apart is the implementation: instead of a hand-rolled discriminated-union struct, it's built directly on top of C#'s new native `union` type (introduced as a language feature in .NET 11) - success/failure is a real, compiler-recognized union with exhaustive pattern-matching support, not a struct that merely looks like one.

## Requirements

Union types are a **C# 15 feature**. To use this package your project needs:

```xml
<TargetFramework>net11.0</TargetFramework>
```

## Installation

```bash
dotnet add package UnionResult
```

Or via the Package Manager Console:

```powershell
Install-Package UnionResult
```

## Usage

### `Result<T>` - an operation that returns a value

```csharp
using UnionResult;

Result<int> Divide(int a, int b) =>
    b == 0
        ? Result<int>.Failure(new DivideByZeroException())
        : Result<int>.Success(a / b);

var result = Divide(10, 2);

var message = result.IsSuccess
    ? $"Result: {result.AsValue()}"
    : $"Failed: {result.AsException().Message}";
```

### `Result` - an operation with no return value

```csharp
using UnionResult;

Result Save(User user) =>
    repository.TrySave(user, out var error)
        ? Result.Success()
        : Result.Failure(error);

var result = Save(user);

if (result.IsFailure)
{
    logger.LogError(result.AsException(), "Failed to save user");
}
```

### Implicit conversions

`Success`/`Failure` aren't the only way to build a result - since `Result<T>` and `Result` are real C# unions, a value of a case type converts implicitly, so you can just `return` it directly:

```csharp
using UnionResult;

Result<int> Divide(int a, int b)
{
    if (b == 0)
    {
        return new DivideByZeroException(); // implicitly converts to Result<int>
    }

    return a / b; // implicitly converts to Result<int>
}

Result<int> r = 42; // same conversion, assigned directly
```

The same applies to the failure case of the non-generic `Result` (there's no implicit conversion for "success with no value", so that side still calls `Result.Success()` explicitly):

```csharp
Result Save(User user)
{
    if (!repository.TrySave(user, out var error))
    {
        return error; // implicitly converts to Result
    }

    return Result.Success();
}
```

### A more realistic example: replacing exceptions at a service boundary

```csharp
public interface IUserRepository
{
    Result<User> GetById(int id);
}

public class UserService(IUserRepository repository)
{
    public string GetDisplayName(int id)
    {
        var result = repository.GetById(id);
        return result.IsSuccess ? result.AsValue().Name : "Unknown user";
    }
}
```

Here `GetById` communicates "this can fail" through its return type. The caller isn't forced to guess whether the repository throws, and no `try`/`catch` is needed just to keep the app running when a lookup fails.

### Pattern matching

Because `Result<T>` is a real C# union, it also supports exhaustive pattern matching:

```csharp
var message = result switch
{
    int value => $"Result: {value}",
    Exception ex => $"Failed: {ex.Message}",
};
```

### API reference

| Member                                                          | Description                                                                                        |
| --------------------------------------------------------------- | -------------------------------------------------------------------------------------------------- |
| `Result<T>.Success(T value)` / `Result.Success()`               | Creates a successful result.                                                                       |
| `Result<T>.Failure(Exception)` / `Result.Failure(Exception)`    | Creates a failed result. Throws `ArgumentNullException` if `exception` is `null`.                  |
| `IsSuccess` / `IsFailure`                                       | Whether the result is a success or a failure.                                                      |
| `AsValue()` _(`Result<T>` only)_                                | Returns the success value, or throws `InvalidOperationException` if the result is a failure.       |
| `AsException()`                                                 | Returns the failure's exception, or throws `InvalidOperationException` if the result is a success. |
| `TryGetValue(out T value)` / `TryGetValue(out Exception value)` | Non-throwing variants of `AsValue()`/`AsException()`.                                              |
| `HasValue`                                                      | Whether the result holds any case at all (`false` only for `default(Result<T>)`).                  |

## Benchmarks

`UnionResult` was benchmarked against three Result-pattern packages - [`Divino.OperationResult`](https://github.com/victorDivino/operationResult), [`FluentResults`](https://github.com/marcinmax43/FluentResults) and [`Ardalis.Result`](https://github.com/ardalis/Result) - across three scenarios: a value-type payload (`int`), a reference-type payload (`Product`), and no payload at all. Each scenario measures creating a result (`Create`) and reading an already-built one (`Read`), for both the success and failure paths. Allocation is shown in parentheses where a path allocates.

**Environment:** BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10075), AMD Ryzen 7 7800X3D 4.20GHz, .NET SDK 11.0.101, in-process toolchain. **Packages tested:** `UnionResult`, `Divino.OperationResult` 5.0.0, `FluentResults` 4.0.0, `Ardalis.Result` 10.1.0.

| Category                     | Operation      | UnionResult | OperationResult |      FluentResults |   Ardalis.Result | Winner                              |
| ---------------------------- | -------------- | ----------: | --------------: | -----------------: | ---------------: | ----------------------------------- |
| **Value type (int)**         | Create Success |   0.0036 ns |       0.6095 ns | 24.8315 ns (160 B) |        0.0000 ns | tie (noise)                         |
|                              | Create Failure |   0.2188 ns |       0.2153 ns | 28.9154 ns (240 B) | 8.4313 ns (32 B) | UnionResult / OperationResult       |
|                              | Read Success   |   0.4117 ns |       0.2136 ns |   9.2892 ns (48 B) |        0.0368 ns | Ardalis.Result                      |
|                              | Read Failure   |   0.6252 ns |       0.6201 ns |          0.8222 ns |        9.7418 ns | UnionResult / OperationResult       |
| **Reference type (Product)** | Create Success |   0.2177 ns |       0.2291 ns | 28.9520 ns (160 B) |        0.2191 ns | tie                                 |
|                              | Create Failure |   0.2405 ns |       0.2156 ns | 29.4747 ns (240 B) | 8.2395 ns (32 B) | OperationResult                     |
|                              | Read Success   |   0.6232 ns |       0.8378 ns |   9.8408 ns (48 B) |        0.2200 ns | Ardalis.Result                      |
|                              | Read Failure   |   0.6124 ns |       0.6265 ns |          0.8316 ns |        9.8236 ns | UnionResult                         |
| **No payload**               | Create Success |   0.0013 ns |       0.2164 ns |  12.2644 ns (80 B) |        0.0023 ns | tie (noise)                         |
|                              | Create Failure |   0.5648 ns |       0.1585 ns | 34.3582 ns (240 B) | 8.5554 ns (32 B) | OperationResult                     |
|                              | Read Success   |   0.0064 ns |       0.2106 ns |   9.2483 ns (48 B) |        0.2066 ns | UnionResult                         |
|                              | Read Failure   |   0.6137 ns |       0.6137 ns |          0.8155 ns |        9.4791 ns | tie (UnionResult / OperationResult) |

**Takeaways:**

- The two struct-based packages (`UnionResult`, `OperationResult`) never allocate; the two class-based ones (`FluentResults`, `Ardalis.Result`) allocate the result object on every `Create` (80-160 B on success, 32-240 B on failure), which is why they are an order of magnitude slower to create.
- `UnionResult` and `OperationResult` are neck-and-neck in the sub-nanosecond range across most scenarios - neither is consistently ahead, and the gaps between them are within measurement noise.
- `FluentResults` allocates on `Read Success` too (48 B): its `Value` getter enumerates the reasons list, so reading a success costs ~9 ns. `Ardalis.Result` reads a success in ~0.2 ns (the value is a plain field) but reading a failure costs ~9-10 ns, because `Errors.First()` walks an allocated array.
- `UnionResult` is the fastest reader of a failure in the reference-type and no-payload scenarios, and the fastest reader of a success when there is no payload.
- Values under ~0.03 ns aren't meaningful differences - that's the measurement floor of the benchmark itself.

The benchmark source lives in [`benchmarks/UnionResult.Benchmarks`](./benchmarks/UnionResult.Benchmarks).

## License

MIT - see [LICENSE](./LICENSE).
