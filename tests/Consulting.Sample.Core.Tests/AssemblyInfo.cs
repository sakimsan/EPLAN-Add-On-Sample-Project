// The user-facing language (Consulting.Sample.Core.Localization.Text) is process-wide state; tests that switch it must not
// run beside tests that read texts. The whole suite runs in well under a second, so it simply runs sequentially.
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]
