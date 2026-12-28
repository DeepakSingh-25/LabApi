using Lab.Domain.Common;
using Lab.Domain.Constants;

namespace Lab.Domain.Entities
{
    // Booking ka ek test: sample se report tak. Test ka naam us din ka hai
    public class TestOrder : BaseEntity, ICompanyOwned
    {
        public Guid CompanyId { get; set; }
        public Guid BookingId { get; set; }
        public Booking? Booking { get; set; }
        public int Sequence { get; set; }
        public string Code { get; set; } = string.Empty;
        public Guid TestId { get; set; }
        public string TestCode { get; set; } = string.Empty;
        public string TestName { get; set; } = string.Empty;
        public Guid CategoryId { get; set; }
        public string SampleType { get; set; } = string.Empty;
        public string? Container { get; set; }
        public int? DueHours { get; set; }

        public string Status { get; set; } = OrderStatuses.AwaitingSample;
        public string Priority { get; set; } = Priorities.Normal;
        // SQL mein kram lagane ke liye; Priority ke saath hi badalta hai
        public int PriorityRank { get; set; }
        public Guid? SampleId { get; set; }
        public Sample? Sample { get; set; }
        public Guid? TechnicianId { get; set; }
        public User? Technician { get; set; }

        // Pehli baar 1; har retest par +1. Purane attempt ke results rehte hain
        public int Attempt { get; set; } = 1;
        public string? Remarks { get; set; }
        public string? EnteredBy { get; set; }
        public DateTime? EnteredOn { get; set; }
        public string? VerifiedBy { get; set; }
        public DateTime? VerifiedOn { get; set; }
        public string? VerifierRemarks { get; set; }
        public string? ApprovedBy { get; set; }
        public DateTime? ApprovedOn { get; set; }
        // 0 = abhi approve nahi hui; approve hone ke baad retest ho to 2, 3...
        public int ReportVersion { get; set; }

        public List<TestResult> Results { get; set; } = [];
        public List<Retest> Retests { get; set; } = [];

        public string ReportCode => Code.Replace("ORD-", "RPT-");
        public bool HasStarted => Attempt > 1 || SampleId is not null ||
            Status is not (OrderStatuses.AwaitingSample or OrderStatuses.Ready or OrderStatuses.Cancelled);

        public void SetPriority(string priority)
        {
            Priority = priority;
            PriorityRank = Priorities.Rank(priority);
        }

        public void Approve(string by, DateTime on)
        {
            Status = OrderStatuses.Approved;
            ApprovedBy = by;
            ApprovedOn = on;
            ReportVersion++;
        }

        // Purane results us attempt ke saath rehte hain. newSample: mareez se dobara sample lena hai
        public void RequestRetest(string reason, string by, bool newSample)
        {
            Attempt++;
            if (newSample && SampleType != SampleTypes.None)
            {
                Status = OrderStatuses.AwaitingSample;
                SampleId = null;
                Sample = null;
            }
            else
            {
                Status = OrderStatuses.Ready;
            }
            Remarks = null;
            VerifierRemarks = null;
            Retests.Add(new Retest { OrderId = Id, Attempt = Attempt, Reason = reason, RequestedBy = by });
        }
    }

    public class TestResult : BaseEntity, ICompanyOwned
    {
        public Guid CompanyId { get; set; }
        public Guid OrderId { get; set; }
        public int Attempt { get; set; }
        public int Position { get; set; }
        // Null = test ke parameter nahi hain, ek hi line ka result
        public Guid? ParameterId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Unit { get; set; }
        public string Value { get; set; } = string.Empty;
        // ResultFlags; null = range nahi thi ya value number nahi
        public string? Flag { get; set; }
        public string? RangeText { get; set; }
    }

    public class Retest : BaseEntity, ICompanyOwned
    {
        public Guid CompanyId { get; set; }
        public Guid OrderId { get; set; }
        public TestOrder? Order { get; set; }
        // Is retest ka attempt number
        public int Attempt { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string RequestedBy { get; set; } = string.Empty;
    }

    // Ek tube / container. Barcode mein yahi Code chhapta hai
    public class Sample : BaseEntity, ICompanyOwned
    {
        public Guid CompanyId { get; set; }
        public Guid BookingId { get; set; }
        public Booking? Booking { get; set; }
        public int Sequence { get; set; }
        public string Code { get; set; } = string.Empty;
        public string SampleType { get; set; } = string.Empty;
        public string? Container { get; set; }
        // Is tube ke tests; sample reject hone par order alag ho jaata hai, naam yahan rehte hain
        public string TestNames { get; set; } = string.Empty;
        public string Status { get; set; } = SampleStatuses.Collected;
        public bool IsHomeCollection { get; set; }
        public DateTime CollectedOn { get; set; }
        public string CollectedBy { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public DateTime? ReceivedOn { get; set; }
        public string? ReceivedBy { get; set; }
        public DateTime? RejectedOn { get; set; }
        public string? RejectedBy { get; set; }
        public string? RejectReason { get; set; }
        public string? RejectRemarks { get; set; }
    }
}
