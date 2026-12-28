using Lab.Domain.Common;
using Lab.Domain.Constants;

namespace Lab.Domain.Entities
{
    // Ek mareez ki ek visit. Bill (invoice) bhi yahi hai, isliye dono ka number ek hi rehta hai: BK-1001, INV-1001
    public class Booking : BaseEntity, ICompanyOwned
    {
        public Guid CompanyId { get; set; }
        public Company? Company { get; set; }
        // Lab ke andar 1001 se kram mein
        public int Number { get; set; }
        public Guid PatientId { get; set; }
        public Patient? Patient { get; set; }
        // Null = mareez khud aaya (Self)
        public Guid? DoctorId { get; set; }
        public Doctor? Doctor { get; set; }
        public DateOnly BookingDate { get; set; }
        public bool IsHomeCollection { get; set; }
        public string Status { get; set; } = BookingStatuses.Pending;
        public string? Notes { get; set; }
        public string? CancelReason { get; set; }

        public decimal GrossAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TaxPercent { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal NetAmount { get; set; }
        // Jama hua, refund ghata kar
        public decimal PaidAmount { get; set; }

        // Aakhri order ka number; hataye gaye order ka number dobara nahi milta
        public int OrderSequence { get; set; }

        public List<BookingItem> Items { get; set; } = [];
        public List<TestOrder> Orders { get; set; } = [];
        public List<Sample> Samples { get; set; } = [];
        public List<Payment> Payments { get; set; } = [];

        public string Code => $"BK-{Number}";
        public string InvoiceCode => $"INV-{Number}";
        public bool IsCancelled => Status == BookingStatuses.Cancelled;
        public decimal Balance => IsCancelled ? 0 : Math.Max(0, NetAmount - PaidAmount);
        // Cancel hui to poora, warna sirf bill se zyada jama hua paisa
        public decimal Refundable => IsCancelled ? PaidAmount : Math.Max(0, PaidAmount - NetAmount);
        // Kaam shuru hone ke baad tests nahi badalte
        public bool CanChangeTests => !IsCancelled && Samples.Count == 0 && Orders.TrueForAll(x => !x.HasStarted);

        // Do counter ek saath save karein to number dobara lena padta hai; saare code usi se bante hain
        public void SetNumber(int number)
        {
            Number = number;
            foreach (var order in Orders) order.Code = $"ORD-{number}-{order.Sequence}";
            foreach (var payment in Payments) payment.SetCode(number);
        }

        public void SetAmounts(decimal gross, decimal discount, decimal taxPercent)
        {
            GrossAmount = gross;
            DiscountAmount = discount;
            TaxPercent = taxPercent;
            TaxAmount = decimal.Round((gross - discount) * taxPercent / 100, 2, MidpointRounding.AwayFromZero);
            NetAmount = gross - discount + TaxAmount;
        }

        public void AddOrder(LabTest test)
        {
            var sequence = ++OrderSequence;
            Orders.Add(new TestOrder
            {
                BookingId = Id, Sequence = sequence, Code = $"ORD-{Number}-{sequence}",
                TestId = test.Id, TestCode = test.Code, TestName = test.Name, CategoryId = test.CategoryId,
                SampleType = test.SampleType, Container = test.Container,
                DueHours = test.TurnaroundHours,
                Status = test.SampleType == SampleTypes.None ? OrderStatuses.Ready : OrderStatuses.AwaitingSample
            });
        }

        public Payment AddPayment(decimal amount, string method, DateOnly paidOn, string? reference, string? refundReason = null)
        {
            var payment = new Payment
            {
                BookingId = Id, Sequence = Payments.Count + 1, Amount = amount, Method = method, PaidOn = paidOn,
                Reference = reference, IsRefund = refundReason is not null, Reason = refundReason
            };
            payment.SetCode(Number);
            Payments.Add(payment);
            PaidAmount += payment.IsRefund ? -amount : amount;
            return payment;
        }

        // Har order badalne ke baad bulana hai
        public void RefreshStatus()
        {
            if (IsCancelled) return;
            Status = Orders.Count > 0 && Orders.TrueForAll(x => x.Status == OrderStatuses.Approved) ? BookingStatuses.Completed
                : Orders.Exists(x => x.HasStarted) ? BookingStatuses.InProgress
                : BookingStatuses.Pending;
        }

        public void Cancel(string reason)
        {
            Status = BookingStatuses.Cancelled;
            CancelReason = reason;
            foreach (var order in Orders) order.Status = OrderStatuses.Cancelled;
        }
    }

    // Bill ki ek line. Naam aur daam us din ke hain; baad mein test ka daam badle to purana bill nahi badalta
    public class BookingItem
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid BookingId { get; set; }
        // Dono mein se ek
        public Guid? TestId { get; set; }
        public Guid? PackageId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
    }

    // Jama ya refund. Badalta ya delete nahi hota; galti ho to ulti entry
    public class Payment : BaseEntity, ICompanyOwned
    {
        public Guid CompanyId { get; set; }
        public Guid BookingId { get; set; }
        public Booking? Booking { get; set; }
        public int Sequence { get; set; }
        // RCP-1001-1 ya RFD-1001-2
        public string Code { get; set; } = string.Empty;
        public bool IsRefund { get; set; }
        public decimal Amount { get; set; }
        public string Method { get; set; } = string.Empty;
        public DateOnly PaidOn { get; set; }
        public string? Reference { get; set; }
        public string? Reason { get; set; }

        public void SetCode(int bookingNumber) => Code = $"{(IsRefund ? "RFD" : "RCP")}-{bookingNumber}-{Sequence}";
    }
}
