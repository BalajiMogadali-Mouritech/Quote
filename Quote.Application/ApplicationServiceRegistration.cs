using Microsoft.Extensions.DependencyInjection;
using QuoteClean.Application.Common;
using QuoteClean.Application.Features.Auth.Commands;
using QuoteClean.Application.Features.Customers.Queries;
using QuoteClean.Application.Features.MasterComponents;
using QuoteClean.Application.Features.Margins;
using QuoteClean.Application.Features.Quotes.Commands;
using QuoteClean.Application.Features.Quotes.Queries;
using QuoteClean.Application.Features.Users;
using QuoteClean.Application.Abstractions;
using QuoteClean.Application.DTOs;


namespace QuoteClean.Application
{
    public static class ApplicationServiceRegistration
    {
        /// <summary>
        /// Registers all Application-layer services — handlers, resolvers, etc.
        /// No MediatR. Each handler is registered individually so the DI container
        /// directly dispatches to the right handler.
        /// </summary>
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            // ── Margin resolver ────────────────────────────────────────────────────
            services.AddScoped<IMarginResolver, MarginResolver>();

            // ── Auth handlers ──────────────────────────────────────────────────────
            services.AddScoped<ICommandHandler<LoginCommand, LoginResponse>,
                LoginCommandHandler>();

            // ── User handlers ──────────────────────────────────────────────────────
            services.AddScoped<IQueryHandler<GetAllUsersQuery, List<UserDto>>,
                GetAllUsersHandler>();
            services.AddScoped<IQueryHandler<GetUserByIdQuery, UserDto>,
                GetUserByIdHandler>();
            services.AddScoped<ICommandHandler<CreateUserCommand, UserDto>,
                CreateUserHandler>();
            services.AddScoped<ICommandHandler<UpdateUserCommand, UserDto>,
                UpdateUserHandler>();
            services.AddScoped<ICommandHandler<ToggleUserActiveCommand, bool>,
                ToggleUserActiveHandler>();

            // ── Customer handlers ──────────────────────────────────────────────────
            services.AddScoped<IQueryHandler<GetCustomersQuery, List<CustomerDto>>,
                GetCustomersHandler>();

            // ── Quote handlers ─────────────────────────────────────────────────────
            services.AddScoped<IQueryHandler<GetAllQuotesQuery, List<QuoteSummaryDto>>,
                GetAllQuotesHandler>();
            services.AddScoped<IQueryHandler<GetQuoteByIdQuery, QuoteDto>,
                GetQuoteByIdHandler>();
            services.AddScoped<IQueryHandler<GetVersionsQuery, VersionCompareDto>,
                GetVersionsHandler>();
            services.AddScoped<IQueryHandler<GetQuoteMarginQuery, MarginInfoDto>,
                GetQuoteMarginHandler>();
            services.AddScoped<ICommandHandler<CreateQuoteCommand, QuoteDto>,
                CreateQuoteHandler>();
            services.AddScoped<ICommandHandler<AddLineItemCommand, QuoteDto>,
                AddLineItemHandler>();
            services.AddScoped<ICommandHandler<RemoveLineItemCommand, QuoteDto>,
                RemoveLineItemHandler>();
            services.AddScoped<ICommandHandler<CreateVersionCommand, QuoteDto>,
                CreateVersionHandler>();
            services.AddScoped<ICommandHandler<FinalizeQuoteCommand, QuoteDto>,
                FinalizeQuoteHandler>();
            services.AddScoped<ICommandHandler<SubmitQuoteCommand, QuoteDto>,
                SubmitQuoteHandler>();
            services.AddScoped<ICommandHandler<ApproveQuoteCommand, QuoteDto>,
                ApproveQuoteHandler>();
            services.AddScoped<ICommandHandler<ExportQuoteCommand, byte[]>,
                ExportQuoteHandler>();

            // ── Master component handlers ──────────────────────────────────────────
            services.AddScoped<IQueryHandler<GetMasterComponentsQuery, List<MasterComponentDto>>,
                GetMasterComponentsHandler>();
            services.AddScoped<ICommandHandler<CreateMasterComponentCommand, MasterComponentDto>,
                CreateMasterComponentHandler>();
            services.AddScoped<ICommandHandler<UpdateMasterComponentCommand, MasterComponentDto>,
                UpdateMasterComponentHandler>();

            // ── Margin config handlers ─────────────────────────────────────────────
            services.AddScoped<IQueryHandler<GetAllMarginsQuery, List<MarginConfigDto>>,
                GetAllMarginsHandler>();
            services.AddScoped<ICommandHandler<UpsertMarginCommand, MarginConfigDto>,
                UpsertMarginHandler>();
            services.AddScoped<ICommandHandler<DeleteMarginCommand>,
                DeleteMarginHandler>();

            return services;
        }
    }

}
