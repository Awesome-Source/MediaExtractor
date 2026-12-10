// Every test works on its own in-memory file system, so tests can run in parallel.
[assembly: Parallelize(Scope = ExecutionScope.MethodLevel)]
