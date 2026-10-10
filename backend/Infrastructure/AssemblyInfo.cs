using System.Runtime.CompilerServices;

// V-23c fix (Option A): expose internal constants to Application.Tests so
// sanity tests can verify HanoiKnowledgeService.MinRankThreshold. Keeps the
// constant internal to hide it from production API consumers.
[assembly: InternalsVisibleTo("Application.Tests")]
