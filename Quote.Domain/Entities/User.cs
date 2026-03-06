using QuoteClean.Domain.Enums;
using QuoteClean.Domain.Exceptions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuoteClean.Domain.Entities
{
    public class User : BaseEntity
    {
        public string Name { get; private set; } = string.Empty;
        public string Email { get; private set; } = string.Empty;
        public string PasswordHash { get; private set; } = string.Empty;
        public UserRole Role { get; private set; }
        public string? GroupId { get; private set; }
        public bool IsActive { get; private set; } = true;

        // Navigation
        public ICollection<Quote> Quotes { get; private set; } = new List<Quote>();
        public ICollection<AuditLog> AuditLogs { get; private set; } = new List<AuditLog>();

        private User() { } // EF

        public static User Create(string name, string email, string passwordHash,
            UserRole role, string? groupId = null)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new DomainException("Name is required.");
            if (string.IsNullOrWhiteSpace(email)) throw new DomainException("Email is required.");

            return new User
            {
                Name = name.Trim(),
                Email = email.Trim().ToLowerInvariant(),
                PasswordHash = passwordHash,
                Role = role,
                GroupId = groupId,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }

        public void Update(string name, UserRole? role, string? groupId, bool isActive)
        {
            Name = name.Trim();
            if (role.HasValue) Role = role.Value;
            GroupId = groupId;
            IsActive = isActive;
            Touch();
        }

        public void ToggleActive()
        {
            IsActive = !IsActive;
            Touch();
        }


    }
}
