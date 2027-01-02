using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace SpartanGym.Tests.Support;

// Guarda categoría, mensaje, estado, scopes y excepción de cada log que pasa los filtros
public sealed class CapturingLoggerProvider : ILoggerProvider, ISupportExternalScope
{
    private IExternalScopeProvider _scopes = new LoggerExternalScopeProvider();

    public ConcurrentQueue<string> Entries { get; } = new();

    public ILogger CreateLogger(string categoryName) => new CapturingLogger(this, categoryName);

    public void SetScopeProvider(IExternalScopeProvider scopeProvider) => _scopes = scopeProvider;

    public void Dispose()
    {
    }

    private static string Describe(object? value) =>
        value is IEnumerable<KeyValuePair<string, object?>> pairs
            ? string.Join(';', pairs.Select(p => $"{p.Key}={p.Value}"))
            : value?.ToString() ?? string.Empty;

    private sealed class CapturingLogger(CapturingLoggerProvider provider, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => provider._scopes.Push(state);

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var scopes = new List<string>();
            provider._scopes.ForEachScope((scope, list) => list.Add(Describe(scope)), scopes);

            provider.Entries.Enqueue(
                $"{category} | {formatter(state, exception)} | {Describe(state)} | {string.Join('/', scopes)} | {exception}");
        }
    }
}
