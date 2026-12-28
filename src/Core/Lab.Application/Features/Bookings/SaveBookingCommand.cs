using FluentValidation;
using Lab.Application.Common;
using Lab.Application.Common.Exceptions;
using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using MediatR;
using System.Net;

namespace Lab.Application.Features.Bookings
{
    // 1. Request — add aur edit dono. Daam web se nahi aate; server khud test aur package se leta hai.
    // PaidNow sirf nayi booking par; baad ka paisa Billing se
    public record SaveBookingCommand(
        Guid? PatientId, Guid? DoctorId, DateOnly? BookingDate, bool IsHomeCollection, string? Notes,
        List<Guid>? TestIds, List<Guid>? PackageIds, decimal Discount = 0,
        decimal PaidNow = 0, string? PaymentMethod = null, string? PaymentReference = null)
        : IRequest<ApiResponse<BookingDto>>
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public Guid? Id { get; init; }
        public string? Notes { get; init; } = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim();
        public string? PaymentReference { get; init; } = string.IsNullOrWhiteSpace(PaymentReference) ? null : PaymentReference.Trim();
        public List<Guid> TestIds { get; init; } = [.. (TestIds ?? []).Distinct()];
        public List<Guid> PackageIds { get; init; } = [.. (PackageIds ?? []).Distinct()];
    }

    // 2. Validation
    public class SaveBookingCommandValidator : AbstractValidator<SaveBookingCommand>
    {
        public const int MaxItems = 100;

        public SaveBookingCommandValidator(TimeProvider clock)
        {
            RuleLevelCascadeMode = CascadeMode.Stop;

            RuleFor(x => x.PatientId).NotEmpty().WithMessage("Select a patient");
            RuleFor(x => x.BookingDate).NotNull().WithMessage("Booking Date is required")
                .Must(d => d >= clock.Today().AddYears(-1) && d <= clock.Today().AddYears(1))
                .WithMessage("Booking Date must be within one year of today");
            RuleFor(x => x.Notes).MaximumLength(500).WithMessage("Notes must be 500 characters or fewer");
            RuleFor(x => x).Must(x => x.TestIds.Count + x.PackageIds.Count > 0).WithMessage("Select at least one test or package")
                .Must(x => x.TestIds.Count + x.PackageIds.Count <= MaxItems).WithMessage($"A booking can have at most {MaxItems} items");
            RuleFor(x => x.Discount).Must(IsMoney).WithMessage("Discount must be 0 or more, with at most 2 decimal places");
            RuleFor(x => x.PaidNow).Must(IsMoney).WithMessage("Amount paid must be 0 or more, with at most 2 decimal places");
            RuleFor(x => x.PaymentMethod).Must(m => PaymentMethods.All.Contains(m)).When(x => x.PaidNow > 0)
                .WithMessage("Select a valid Payment Method");
            RuleFor(x => x.PaymentReference).MaximumLength(100).WithMessage("Reference must be 100 characters or fewer");
        }

        public static bool IsMoney(decimal amount) => amount >= 0 && decimal.Round(amount, 2) == amount;
    }

    // 3. Handler
    public class SaveBookingCommandHandler(
        ICurrentUserService currentUser,
        IBookingRepository bookings,
        IPatientRepository patients,
        IDoctorRepository doctors,
        ILabTestRepository tests,
        IPackageRepository packages,
        ISettingsRepository settings,
        IUnitOfWork unitOfWork,
        LabNotifier notifier,
        TimeProvider clock)
        : IRequestHandler<SaveBookingCommand, ApiResponse<BookingDto>>
    {
        private const int MaxNumberAttempts = 5;

        public async Task<ApiResponse<BookingDto>> Handle(SaveBookingCommand request, CancellationToken cancellationToken)
        {
            if (currentUser.CompanyId is null)
                return Fail("Company not linked. Please contact support.", HttpStatusCode.Conflict);

            var isNew = request.Id is null;
            var booking = isNew ? new Booking() : await bookings.GetFullAsync(request.Id!.Value, cancellationToken);
            if (booking is null) return Fail("Booking not found.", HttpStatusCode.NotFound);
            if (booking.IsCancelled) return Fail("This booking is cancelled and can't be changed.", HttpStatusCode.Conflict);

            var patient = await patients.GetByIdAsync(request.PatientId!.Value, cancellationToken);
            if (patient is null || (!patient.IsActive && booking.PatientId != patient.Id))
                return Fail("This patient is not available. Select another one.", HttpStatusCode.BadRequest);
            if (!isNew && booking.PatientId != patient.Id && !booking.CanChangeTests)
                return Fail("The patient can't be changed after work has started.", HttpStatusCode.Conflict);

            Doctor? doctor = null;
            if (request.DoctorId is { } doctorId)
            {
                doctor = await doctors.GetByIdAsync(doctorId, cancellationToken);
                if (doctor is null || (!doctor.IsActive && booking.DoctorId != doctor.Id))
                    return Fail("This doctor is not available. Select another one.", HttpStatusCode.BadRequest);
            }

            if (await SetItemsAsync(booking, request, cancellationToken) is { } problem) return problem;

            var gross = booking.Items.Sum(x => x.Price);
            if (request.Discount > gross)
                return Fail("The discount can't be more than the total.", HttpStatusCode.BadRequest);
            // Purani booking ka tax wahi rehta hai jo us din tha
            booking.SetAmounts(gross, request.Discount, isNew ? (await settings.GetAsync(cancellationToken)).TaxPercent : booking.TaxPercent);

            booking.PatientId = patient.Id;
            booking.Patient = patient;
            booking.DoctorId = doctor?.Id;
            booking.Doctor = doctor;
            booking.BookingDate = request.BookingDate!.Value;
            booking.IsHomeCollection = request.IsHomeCollection;
            booking.Notes = request.Notes;
            booking.RefreshStatus();

            if (isNew)
            {
                if (request.PaidNow > booking.NetAmount)
                    return Fail("The amount paid can't be more than the bill.", HttpStatusCode.BadRequest);
                if (request.PaidNow > 0)
                    booking.AddPayment(request.PaidNow, request.PaymentMethod!, clock.Today(), request.PaymentReference);
                booking.SetNumber(await bookings.NextNumberAsync(cancellationToken));
                await bookings.AddAsync(booking, cancellationToken);
            }

            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await unitOfWork.SaveChangesAsync(cancellationToken);
                    break;
                }
                // Do counter ek saath booking karein to dono ko ek hi number milta hai; doosra agla number leta hai
                catch (DuplicateKeyException ex) when (ex.IndexName is DbIndexes.BookingNumber && attempt < MaxNumberAttempts)
                {
                    booking.SetNumber(await bookings.NextNumberAsync(cancellationToken));
                }
            }

            if (isNew) await notifier.BookingMadeAsync(booking, cancellationToken);
            return ApiResponse<BookingDto>.Success(
                BookingDto.From(booking), isNew ? "Booking added." : "Booking updated.", isNew ? HttpStatusCode.Created : HttpStatusCode.OK);
        }

        // Bill ki lines aur unke tests. Galti ho to uska jawab, warna null
        private async Task<ApiResponse<BookingDto>?> SetItemsAsync(Booking booking, SaveBookingCommand request, CancellationToken cancellationToken)
        {
            var kept = booking.Items.Where(x =>
                (x.TestId is { } t && request.TestIds.Contains(t)) || (x.PackageId is { } p && request.PackageIds.Contains(p))).ToList();
            if (kept.Count == booking.Items.Count && kept.Count == request.TestIds.Count + request.PackageIds.Count) return null;
            if (!booking.CanChangeTests)
                return Fail("Tests can't be changed after work has started.", HttpStatusCode.Conflict);

            var chosenTests = await tests.GetByIdsAsync(request.TestIds, cancellationToken);
            var chosenPackages = await packages.GetByIdsAsync(request.PackageIds, cancellationToken);
            if (chosenTests.Count != request.TestIds.Count || chosenPackages.Count != request.PackageIds.Count)
                return Fail("A selected test or package is no longer available. Reload the page and select again.", HttpStatusCode.BadRequest);

            foreach (var name in chosenTests.Where(x => !x.IsActive && !kept.Exists(k => k.TestId == x.Id)).Select(x => x.Name)
                .Concat(chosenPackages.Where(x => !x.IsActive && !kept.Exists(k => k.PackageId == x.Id)).Select(x => x.Name)))
                return Fail($"{name} is inactive and can't be booked.", HttpStatusCode.BadRequest);
            foreach (var package in chosenPackages)
            {
                if (package.Tests.Find(t => !t.IsActive) is { } stopped && !kept.Exists(k => k.PackageId == package.Id))
                    return Fail($"{stopped.Name} in {package.Name} is no longer offered. Update the package first.", HttpStatusCode.BadRequest);
                // Warna mareez ek hi test ke do baar paise dega
                if (chosenTests.Find(t => package.Tests.Contains(t)) is { } twice)
                    return Fail($"{twice.Name} is already part of {package.Name}. Remove it from the tests.", HttpStatusCode.BadRequest);
            }

            foreach (var item in booking.Items.Except(kept).ToList())
            {
                booking.Items.Remove(item);
                bookings.Remove(item);
            }
            booking.Items.AddRange(chosenPackages.Where(x => !kept.Exists(k => k.PackageId == x.Id))
                .Select(x => new BookingItem { BookingId = booking.Id, PackageId = x.Id, Code = x.Code, Name = x.Name, Price = x.Price }));
            booking.Items.AddRange(chosenTests.Where(x => !kept.Exists(k => k.TestId == x.Id))
                .Select(x => new BookingItem { BookingId = booking.Id, TestId = x.Id, Code = x.Code, Name = x.Name, Price = x.Price }));

            var needed = chosenPackages.SelectMany(x => x.Tests).Concat(chosenTests).DistinctBy(x => x.Id).ToList();
            foreach (var order in booking.Orders.Where(o => !needed.Exists(t => t.Id == o.TestId)).ToList())
            {
                booking.Orders.Remove(order);
                bookings.Remove(order);
            }
            foreach (var test in needed.Where(t => !booking.Orders.Exists(o => o.TestId == t.Id)))
                booking.AddOrder(test);
            return null;
        }

        private static ApiResponse<BookingDto> Fail(string error, HttpStatusCode code) => ApiResponse<BookingDto>.Fail(error, code);
    }

    public record CancelBookingCommand(string Reason) : IRequest<ApiResponse<BookingDto>>
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public Guid Id { get; init; }
        public string Reason { get; init; } = (Reason ?? "").Trim();
    }

    public class CancelBookingCommandValidator : AbstractValidator<CancelBookingCommand>
    {
        public CancelBookingCommandValidator() =>
            RuleFor(x => x.Reason).Cascade(CascadeMode.Stop).NotEmpty().WithMessage("Reason is required")
                .MaximumLength(300).WithMessage("Reason must be 300 characters or fewer");
    }

    public class CancelBookingCommandHandler(IBookingRepository bookings, IUnitOfWork unitOfWork)
        : IRequestHandler<CancelBookingCommand, ApiResponse<BookingDto>>
    {
        public async Task<ApiResponse<BookingDto>> Handle(CancelBookingCommand request, CancellationToken cancellationToken)
        {
            var booking = await bookings.GetFullAsync(request.Id, cancellationToken);
            if (booking is null) return ApiResponse<BookingDto>.Fail("Booking not found.", HttpStatusCode.NotFound);
            if (booking.IsCancelled) return ApiResponse<BookingDto>.Fail("This booking is already cancelled.", HttpStatusCode.Conflict);
            if (booking.Orders.Exists(x => x.Status is OrderStatuses.Verified or OrderStatuses.Approved))
                return ApiResponse<BookingDto>.Fail("A result of this booking is already verified, so it can't be cancelled.", HttpStatusCode.Conflict);

            booking.Cancel(request.Reason);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return ApiResponse<BookingDto>.Success(BookingDto.From(booking), "Booking cancelled.");
        }
    }
}
