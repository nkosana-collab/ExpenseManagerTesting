# Expense Manager: testing and debugging practice

Needs the .NET 8 SDK. The first `dotnet test` needs internet to download NUnit.

```
dotnet test
dotnet run --project src/ExpenseManager.Cli
```

The two starter tests pass. The code contains hidden bugs; docs/DESIGN.md says how it should behave.

## The loop
1. Pick one scenario from docs/DESIGN.md.
2. Write a test for it, named like `Approve_TeamLeadAtThreshold_Succeeds`.
3. Run it. If it fails, check the test matches the scenario.
4. Set a breakpoint and step into the code (VS Code: "Debug Test" with the C# Dev Kit).
5. Fix the smallest thing, then run all tests.
6. Commit: one bug per commit.

## Suggested order
1. CostSplitter (C): pure functions
2. Submit (S): use FixedClock
3. Workflow (W)
4. Reports (R)
5. Persistence and export (P): integration tests with real temp files

Boundary values matter: test just below, on, and just above each limit.
