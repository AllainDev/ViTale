using System.Runtime.CompilerServices;

// Expose internal helpers (e.g. OpenAiToolWire) to Application.Tests while
// keeping them hidden from production API consumers.
[assembly: InternalsVisibleTo("Application.Tests")]
