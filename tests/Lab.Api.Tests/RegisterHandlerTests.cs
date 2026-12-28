using Lab.Api.Tests.Support;
using Lab.Application.Common;
using Lab.Application.Common.Exceptions;
using Lab.Application.Features.Auth;
using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using Lab.Domain.Configurations;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using System.Net;
using System.Text.RegularExpressions;

namespace Lab.Api.Tests;

public class RegisterHandlerTests
{
    private readonly IUserRepository users = Substitute.For<IUserRepository>();
    private readonly ICompanyRepository companies = Substitute.For<ICompanyRepository>();
    private readonly IPendingSignupRepository signups = Substitute.For<IPendingSignupRepository>();
    private readonly IPasswordHasher hasher = Substitute.For<IPasswordHasher>();
    private readonly IUnitOfWork uow = Substitute.For<IUnitOfWork>();
    private readonly IEmailSender email = Substitute.For<IEmailSender>();
    private readonly CollectingLogger<PendingSignups> logger = new();

    private readonly List<PendingSignup> added = [];
    private readonly List<string> bodies = [];

    public RegisterHandlerTests()
    {
        hasher.Hash(Arg.Any<string>()).Returns("HASHED");
        signups.AddAsync(Arg.Do<PendingSignup>(added.Add), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        signups.GetLatestCreatedOnAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((DateTime?)null);
        email.SendAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Do<string>(bodies.Add), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
    }

    private Task<ApiResponse<OtpSentDto>> Run(RegisterCommand cmd) =>
        new RegisterCommandHandler(new PendingSignups(signups, users, companies, uow, email,
                Options.Create(new AuthConfig()), TimeProvider.System, logger), hasher)
            .Handle(cmd, CancellationToken.None);

    [Fact]
    public async Task Handle_ValidCommand_Returns201AndSavesOnlyPendingSignup()
    {
        var result = await Run(RegisterData.Valid());

        Assert.Equal(HttpStatusCode.Created, result.Code);
        var signup = Assert.Single(added);
        Assert.Equal("HASHED", signup.PasswordHash);
        Assert.Null(signup.ConsumedOn);
        await users.DidNotReceive().AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
        await companies.DidNotReceive().AddAsync(Arg.Any<Company>(), Arg.Any<CancellationToken>());
        await uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        Assert.Equal(signup.Id, result.Response!.OtpId);
        Assert.Equal("d****k@demotraders.in", result.Response.SentTo);
    }

    [Fact]
    public async Task Handle_ValidCommand_StoresOnlyHashOfEmailedCode()
    {
        await Run(RegisterData.Valid());

        var body = Assert.Single(bodies);
        var code = Regex.Match(body, @"Your code is (\d{6})\.").Groups[1].Value;
        Assert.Equal(6, code.Length);
        var signup = Assert.Single(added);
        Assert.Equal(OtpGenerator.Hash(signup.Id, code), signup.CodeHash);

        // Plain code row ke kisi string field me nahi (exact match)
        var stringValues = signup.GetType().GetProperties()
            .Where(p => p.PropertyType == typeof(string)).Select(p => (string?)p.GetValue(signup)).ToList();
        Assert.NotEmpty(stringValues);
        Assert.DoesNotContain(code, stringValues);
    }

    [Fact]
    public async Task Handle_EmailAlreadyRegistered_Returns409WithoutSaving()
    {
        users.EmailExistsAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(true);

        var result = await Run(RegisterData.Valid());

        Assert.Equal(HttpStatusCode.Conflict, result.Code);
        Assert.Equal("Email is already registered. Please log in.", result.Error);
        await uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_MobileAlreadyRegistered_Returns409WithoutSaving()
    {
        users.MobileExistsAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(true);

        var result = await Run(RegisterData.Valid());

        Assert.Equal(HttpStatusCode.Conflict, result.Code);
        Assert.Equal("Mobile number is already registered.", result.Error);
        await uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_LabinAlreadyRegistered_Returns409WithoutSaving()
    {
        companies.LabinExistsAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(true);

        var result = await Run(RegisterData.Valid());

        Assert.Equal(HttpStatusCode.Conflict, result.Code);
        Assert.Equal("A company with this GSTIN is already registered.", result.Error);
        await uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_MixedCaseEmailAndLowerLabin_SavesNormalized()
    {
        var cmd = RegisterData.Valid(email: "  DEEPAK@X.IN ", labin: "08aabcd1234e1z5");

        await Run(cmd);

        var signup = Assert.Single(added);
        Assert.Equal("deepak@x.in", signup.Email);
        Assert.Equal("08AABCD1234E1Z5", signup.Labin);
    }

    [Fact]
    public async Task Handle_EmailSenderThrows_StillReturns201AndLogsError()
    {
        email.SendAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("smtp down"));

        var result = await Run(RegisterData.Valid());

        Assert.Equal(HttpStatusCode.Created, result.Code);
        var entry = Assert.Single(logger.Entries, e => e.Level == LogLevel.Error);
        Assert.Null(entry.Exception); // exception object log me nahi (recipient quote ho sakta hai)
        Assert.Contains("InvalidOperationException", entry.Message);
        Assert.DoesNotContain("deepak@demotraders.in", entry.Message); // raw email log me nahi
    }

    [Fact]
    public async Task Handle_ParallelSignupForSameEmail_Returns429()
    {
        uow.SaveChangesAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new DuplicateKeyException(DbIndexes.PendingSignupOpen, new Exception("x")));

        var result = await Run(RegisterData.Valid());

        Assert.Equal(HttpStatusCode.TooManyRequests, result.Code);
        Assert.Empty(bodies);
    }

    [Fact]
    public async Task Handle_SaveThrowsUnknownIndex_ExceptionPropagates()
    {
        uow.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new DuplicateKeyException("IX_other", new Exception("x")));

        await Assert.ThrowsAsync<DuplicateKeyException>(() => Run(RegisterData.Valid()));
    }
}
