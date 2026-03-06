using QuoteClean.Domain;
using QuoteClean.Domain.Enums;
using QuoteClean.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace QuoteClean.Application.Common
{
    /// <summary>
    /// Resolves margin using hierarchy: Individual → Group → Global.
    /// Lives in Application because it orchestrates domain repositories.
    /// </summary>
    public interface IMarginResolver
    {
        Task<(decimal MarginPercent, MarginLevel Level)> ResolveAsync(
            int userId, CancellationToken ct = default);
    }

    public sealed class MarginResolver : IMarginResolver
    {
        private readonly IUnitOfWork _uow;
        public MarginResolver(IUnitOfWork uow) => _uow = uow;

        public async Task<(decimal MarginPercent, MarginLevel Level)> ResolveAsync(
            int userId, CancellationToken ct = default)
        {
            var user = await _uow.Users.GetByIdAsync(userId, ct)
                ?? throw new InvalidOperationException($"User {userId} not found.");

            // 1. Individual
            var individual = await _uow.MarginConfigs.GetByUserIdAsync(userId, ct);
            if (individual is not null)
                return (individual.MarginPercent, MarginLevel.Individual);

            // 2. Group
            if (!string.IsNullOrEmpty(user.GroupId))
            {
                var group = await _uow.MarginConfigs.GetByGroupAsync(user.GroupId, ct);
                if (group is not null)
                    return (group.MarginPercent, MarginLevel.Group);
            }

            // 3. Global
            var global = await _uow.MarginConfigs.GetGlobalAsync(ct);
            if (global is not null)
                return (global.MarginPercent, MarginLevel.Global);

            return (0m, MarginLevel.None);
        }
    }
}
