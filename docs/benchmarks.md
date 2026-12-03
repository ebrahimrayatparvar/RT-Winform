# Benchmark harness
Run Release builds on Windows:
```powershell
dotnet run --project src/RT.WinForms.Benchmarks -c Release -f net10.0-windows -- 10000 100000 1000000
```
The harness reports seven measured repetitions after one warm-up, median/p95 elapsed time and median current-thread allocated bytes, with OS/runtime metadata. Workloads include filtering/sorting, summaries, group counts and XLSX export (up to 100k input rows). P95 with seven samples is the maximum and is exploratory, not a statistically robust estimate. These are data-engine benchmarks, not UI frame latency measurements. No DevExpress performance claim is supported until comparable workloads are run. Results have not yet been collected.