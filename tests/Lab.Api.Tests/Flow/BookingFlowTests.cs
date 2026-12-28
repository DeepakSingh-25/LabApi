using Lab.Api.Tests.Support;
using Lab.Domain.Constants;
using System.Net;

namespace Lab.Api.Tests.Flow;

[Collection(EndpointCollection.Name)]
public class BookingFlowTests
{
    [Fact]
    public async Task Booking_Bill_Payment_Refund()
    {
        using var factory = new ApiFactory();
        var owner = await LabDriver.LoginAsync(factory, 1001);
        await owner.PutAsync("settings/general", new { taxPercent = 5, invoiceNote = "Thank you" });
        var category = await owner.CategoryAsync();
        var cbc = await owner.TestAsync(category, "CBC", 350);
        var tsh = await owner.TestAsync(category, "TSH", 400);
        var lipid = await owner.TestAsync(category, "LIPID", 900);
        var package = (await owner.PostAsync("packages", new { code = "PKG", name = "Full", price = 1000, testIds = new[] { tsh, lipid } })).Id();
        var patient = await owner.PatientAsync();
        var doctor = await owner.DoctorAsync();

        // Package ke andar wala test alag se nahi
        Assert.Equal("TSH test is already part of Full. Remove it from the tests.", await owner.FailAsync(HttpStatusCode.BadRequest,
            HttpMethod.Post, "bookings", LabDriver.Booking(patient, [tsh], [package])));
        Assert.Contains("more than the total", await owner.FailAsync(HttpStatusCode.BadRequest,
            HttpMethod.Post, "bookings", LabDriver.Booking(patient, [cbc], discount: 351)));
        Assert.Contains("more than the bill", await owner.FailAsync(HttpStatusCode.BadRequest,
            HttpMethod.Post, "bookings", LabDriver.Booking(patient, [cbc], paid: 400)));

        var booking = await owner.PostAsync("bookings", LabDriver.Booking(patient, [cbc], [package], discount: 150, paid: 500, doctorId: doctor));
        Assert.Equal("BK-1001", booking.Text("code"));
        Assert.Equal("INV-1001", booking.Text("invoiceCode"));
        Assert.Equal(1350, booking.Number("grossAmount"));
        Assert.Equal(60, booking.Number("taxAmount"));
        Assert.Equal(1260, booking.Number("netAmount"));
        Assert.Equal(760, booking.Number("balance"));
        Assert.Equal(3, booking.GetProperty("tests").GetArrayLength());
        Assert.Equal("Pending", booking.Text("status"));
        Assert.Equal("BK-1002", (await owner.BookAsync(patient, cbc)).Text("code"));

        // Daam badalne se purana bill nahi badalta
        await owner.PutAsync($"tests/{cbc}", new { code = "CBC", name = "CBC test", categoryId = category, sampleType = "Whole Blood", price = 999 });
        var invoice = await owner.GetAsync($"bookings/{booking.Id()}/invoice");
        Assert.Equal(1260, invoice.GetProperty("booking").Number("netAmount"));
        Assert.Equal("Thank you", invoice.Text("note"));
        Assert.Equal("RCP-1001-1", invoice.GetProperty("payments")[0].Text("code"));

        object Pay(decimal amount, string? reason = null) =>
            new { bookingId = booking.Id(), amount, method = "UPI", paidOn = LabDriver.Today, reference = "ref", refundReason = reason };
        Assert.Contains("At most Rs 760", await owner.FailAsync(HttpStatusCode.BadRequest, HttpMethod.Post, "billing/payments", Pay(761)));
        Assert.Contains("Nothing is left to refund", await owner.FailAsync(HttpStatusCode.Conflict, HttpMethod.Post, "billing/refunds", Pay(10, "x")));
        Assert.Equal("RCP-1001-2", (await owner.PostAsync("billing/payments", Pay(760))).Text("code"));
        Assert.Contains("already paid", await owner.FailAsync(HttpStatusCode.Conflict, HttpMethod.Post, "billing/payments", Pay(1)));
        // BK-1002 abhi baaki hai
        Assert.Equal("BK-1002", Assert.Single(await owner.SearchAsync("bookings/search", new { view = 1 })).Text("code"));

        await owner.PostAsync($"bookings/{booking.Id()}/cancel", new { reason = "Patient left" });
        Assert.Contains("cancelled", await owner.FailAsync(HttpStatusCode.Conflict, HttpMethod.Post, "billing/payments", Pay(1)));
        Assert.Equal("Refund Reason is required", await owner.FailAsync(HttpStatusCode.BadRequest, HttpMethod.Post, "billing/refunds", Pay(10)));
        Assert.Single(await owner.SearchAsync("bookings/search", new { view = 2 }));
        Assert.Equal("RFD-1001-3", (await owner.PostAsync("billing/refunds", Pay(1260, "Cancelled"))).Text("code"));
        Assert.Contains("Nothing is left", await owner.FailAsync(HttpStatusCode.Conflict, HttpMethod.Post, "billing/refunds", Pay(1, "x")));
        Assert.Equal(2, (await owner.SearchAsync("billing/payments/search", new { text = "INV-1001" })).Count);
        Assert.Single(await owner.SearchAsync("billing/payments/search", new { isRefund = true, text = "Asha" }));
        Assert.Empty(await owner.SearchAsync("billing/payments/search", new { isRefund = true, text = "BK-1002" }));
    }

    [Fact]
    public async Task Edit_BeforeWork_ChangesTests_AfterWork_Refused()
    {
        using var factory = new ApiFactory();
        var owner = await LabDriver.LoginAsync(factory, 1002);
        var category = await owner.CategoryAsync();
        var cbc = await owner.TestAsync(category, "CBC", 350);
        var tsh = await owner.TestAsync(category, "TSH", 400);
        var patient = await owner.PatientAsync();
        var booking = await owner.BookAsync(patient, cbc);
        var url = $"bookings/{booking.Id()}";

        var edited = await owner.PutAsync(url, LabDriver.Booking(patient, [tsh], discount: 50));
        Assert.Equal(350, edited.Number("netAmount"));
        // Hataye gaye test ka number dobara nahi milta
        Assert.Equal("ORD-1001-2", Assert.Single(edited.GetProperty("tests").EnumerateArray()).Text("code"));

        await owner.CollectAndReceiveAsync(edited);
        Assert.Contains("after work has started", await owner.FailAsync(HttpStatusCode.Conflict, HttpMethod.Put, url, LabDriver.Booking(patient, [cbc])));
        // Discount phir bhi badal sakta hai
        Assert.Equal(300, (await owner.PutAsync(url, LabDriver.Booking(patient, [tsh], discount: 100))).Number("netAmount"));

        foreach (var used in new[] { $"tests/{tsh}", $"patients/{patient}" })
            Assert.Contains("has bookings", await owner.FailAsync(HttpStatusCode.Conflict, HttpMethod.Delete, used));
        Assert.Empty(await owner.SearchAsync("bookings/search", new { text = "nobody" }));
        foreach (var text in new[] { "bk-1001", "9811100011", "+91 98111 00011", "Asha Verma", "PAT-1001", "1001" })
            Assert.Single(await owner.SearchAsync("bookings/search", new { text }));
    }

    [Fact]
    public async Task EachRole_SeesOnlyItsWork_AndEachLabOnlyItsOwn()
    {
        using var factory = new ApiFactory();
        var owner = await LabDriver.LoginAsync(factory, 1003);
        var category = await owner.CategoryAsync();
        var cbc = await owner.TestAsync(category, "CBC", 350);
        var patient = await owner.PatientAsync();
        var booking = await owner.BookAsync(patient, cbc);
        var order = booking.GetProperty("tests")[0].Id();

        var reception = await LabDriver.LoginAsync(factory, 1004, Roles.Receptionist, owner);
        var technician = await LabDriver.LoginAsync(factory, 1005, Roles.LabTechnician, owner);
        var accountant = await LabDriver.LoginAsync(factory, 1006, Roles.Accountant, owner);
        var store = await LabDriver.LoginAsync(factory, 1007, Roles.InventoryManager, owner);
        Assert.Single(await reception.SearchAsync("lookups/tests", new { }));
        Assert.Equal(0, (await reception.GetAsync("bookings/tax-percent")).GetDecimal());
        Assert.Single(await accountant.SearchAsync("bookings/search", new { }));

        async Task Denied(LabDriver who, HttpMethod method, string url, object? body = null) =>
            Assert.Equal(HttpStatusCode.Forbidden, (await who.SendAsync(method, url, body ?? new { })).Status);
        await Denied(technician, HttpMethod.Post, "bookings/search");
        await Denied(accountant, HttpMethod.Post, "bookings", LabDriver.Booking(patient, [cbc]));
        await Denied(reception, HttpMethod.Post, "billing/refunds");
        await Denied(accountant, HttpMethod.Post, "samples/search");
        await Denied(reception, HttpMethod.Post, "laboratory/search");
        await Denied(technician, HttpMethod.Post, $"laboratory/{order}/review", new { action = "accept" });
        await Denied(store, HttpMethod.Post, "reports/search");
        await Denied(reception, HttpMethod.Post, "reports/templates");
        await Denied(accountant, HttpMethod.Post, "inventory/items/search");
        await Denied(accountant, HttpMethod.Post, "lookups/tests");
        await Denied(technician, HttpMethod.Post, "lookups/doctors");
        await Denied(reception, HttpMethod.Post, "lookups/suppliers");
        await Denied(reception, HttpMethod.Post, "lookups/technicians");
        await Denied(store, HttpMethod.Post, "lookups/packages");
        await Denied(reception, HttpMethod.Post, "staff/search");
        await Denied(reception, HttpMethod.Get, "staff/role-counts");
        await Denied(reception, HttpMethod.Get, "settings");
        await Denied(technician, HttpMethod.Get, "analytics/revenue?from=2026-01-01&to=2026-01-31");
        await Denied(accountant, HttpMethod.Get, "analytics/inventory?from=2026-01-01&to=2026-01-31");
        var dashboard = await technician.GetAsync("dashboard/summary");
        Assert.Equal(System.Text.Json.JsonValueKind.Null, dashboard.GetProperty("todayRevenue").ValueKind);
        Assert.Empty(dashboard.GetProperty("recentBookings").EnumerateArray());

        var other = await LabDriver.LoginAsync(factory, 1008);
        Assert.Empty(await other.SearchAsync("bookings/search", new { }));
        Assert.Empty(await other.SearchAsync("samples/waiting", new { }));
        await other.FailAsync(HttpStatusCode.NotFound, HttpMethod.Get, $"bookings/{booking.Id()}/invoice");
        await other.FailAsync(HttpStatusCode.NotFound, HttpMethod.Get, $"laboratory/{order}");
        await other.FailAsync(HttpStatusCode.NotFound, HttpMethod.Get, $"analytics/patients/{patient}/history");
        await other.FailAsync(HttpStatusCode.NotFound, HttpMethod.Post, $"bookings/{booking.Id()}/cancel", new { reason = "x" });
        Assert.Empty(await other.SearchAsync("lookups/tests", new { }));
        // Doosri lab ka number bhi 1001 se
        Assert.Equal("BK-1001", (await other.BookAsync(await other.PatientAsync(), await other.TestAsync(await other.CategoryAsync(), "CBC", 1))).Text("code"));
    }
}
