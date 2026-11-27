// Integration tests each boot a full in-process host; run them sequentially so
// the hosts (and their rate limiters / databases) don't contend under parallelism.
[assembly: Xunit.CollectionBehavior(DisableTestParallelization = true)]
