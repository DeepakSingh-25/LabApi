using Lab.Application.Features.Auth;
using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Configurations;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Lab.Api.Tests.Support;

// Jin handler tests ka pending signup se kaam nahi: koi pending signup milta hi nahi
internal static class PendingSignupsFake
{
    public static PendingSignups None() => new(
        Substitute.For<IPendingSignupRepository>(), Substitute.For<IUserRepository>(), Substitute.For<ICompanyRepository>(),
        Substitute.For<IUnitOfWork>(), Substitute.For<IEmailSender>(),
        Options.Create(new AuthConfig()), TimeProvider.System, NullLogger<PendingSignups>.Instance);
}
