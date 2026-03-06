using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuoteClean.Application.Abstractions
{
    // ── CQRS Marker Interfaces ────────────────────────────────────────────────────

    /// <summary>A command that returns a result of type <typeparamref name="TResult"/>.</summary>
    public interface ICommand<TResult> { }

    /// <summary>A command that returns no result (fire-and-forget).</summary>
    public interface ICommand : ICommand<Unit> { }

    /// <summary>A query that returns <typeparamref name="TResult"/>.</summary>
    public interface IQuery<TResult> { }

    /// <summary>Handles a command that produces <typeparamref name="TResult"/>.</summary>
    public interface ICommandHandler<TCommand, TResult>
        where TCommand : ICommand<TResult>
    {
        Task<TResult> HandleAsync(TCommand command, CancellationToken ct = default);
    }

    /// <summary>Handles a command with no return value.</summary>
    public interface ICommandHandler<TCommand>
        where TCommand : ICommand
    {
        Task HandleAsync(TCommand command, CancellationToken ct = default);
    }

    /// <summary>Handles a query that produces <typeparamref name="TResult"/>.</summary>
    public interface IQueryHandler<TQuery, TResult>
        where TQuery : IQuery<TResult>
    {
        Task<TResult> HandleAsync(TQuery query, CancellationToken ct = default);
    }

    // ── Unit (void substitute) ────────────────────────────────────────────────────
    public sealed record Unit
    {
        public static readonly Unit Value = new();
    }
}
