// WebVella.Erp keeps a lot of state in process global statics: ErpSettings, SecurityContext,
// DbContext, the internal Api.Cache and the mapping StrategyRegistry. Test classes that mutate
// those must not run at the same time as classes that read them, so collections are run one
// after another instead of in parallel.
[assembly: CollectionBehavior(DisableTestParallelization = true)]