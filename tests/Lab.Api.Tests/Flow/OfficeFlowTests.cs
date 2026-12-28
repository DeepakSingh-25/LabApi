using Lab.Api.Tests.Support;
using Lab.Domain.Constants;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Lab.Api.Tests.Flow;

[Collection(EndpointCollection.Name)]
public class OfficeFlowTests
{
    [Fact]
    public async Task Staff_AddEditDeactivate()
    {
        using var factory = new ApiFactory();
        var owner = await LabDriver.LoginAsync(factory, 1021);
        object Body(string email = "ravi@example.com", string role = Roles.LabTechnician, bool isActive = true, string? mobile = "9833300033") =>
            new { firstName = "Ravi", lastName = "Kumar", email, mobileNo = mobile, role, department = "Hematology", isActive };

        var added = await owner.PostAsync("staff", Body());
        Assert.False(added.GetProperty("hasSignedIn").GetBoolean());
        Assert.Contains("Forgot password", Assert.Single(factory.Email.Sent, x => x.To == "ravi@example.com").Body);
        await owner.FailAsync(HttpStatusCode.Conflict, HttpMethod.Post, "staff", Body(mobile: "9833300034"));
        await owner.FailAsync(HttpStatusCode.Conflict, HttpMethod.Post, "staff", Body("other@example.com"));
        await owner.FailAsync(HttpStatusCode.BadRequest, HttpMethod.Post, "staff", Body("x@example.com", "Boss", mobile: null));

        var url = $"staff/{added.Id()}";
        Assert.Equal("ravi2@example.com", (await owner.PutAsync(url, Body("ravi2@example.com"))).Text("email"));
        var me = (await owner.SearchAsync("staff/search", new { })).Single(x => x.GetProperty("isYou").GetBoolean());
        Assert.Contains("your own role", await owner.FailAsync(HttpStatusCode.Conflict, HttpMethod.Put, $"staff/{me.Id()}",
            Body(me.Text("email")!, isActive: true, mobile: null)));

        // Role badalte hi purana session band
        var technician = await LabDriver.LoginAsync(factory, 1022, Roles.LabTechnician, owner);
        var person = (await owner.SearchAsync("staff/search", new { })).Single(x => x.Text("fullName") == "Lab Technician 1022");
        Assert.Contains("can't be changed", await owner.FailAsync(HttpStatusCode.Conflict, HttpMethod.Put, $"staff/{person.Id()}", Body("new@example.com", mobile: null)));
        await owner.PutAsync($"staff/{person.Id()}", Body(person.Text("email")!, isActive: false, mobile: null));
        Assert.Equal(HttpStatusCode.Unauthorized, (await technician.SendAsync(HttpMethod.Post, "auth/refresh")).Status);

        var other = await LabDriver.LoginAsync(factory, 1023);
        await other.FailAsync(HttpStatusCode.NotFound, HttpMethod.Put, url, Body("ravi2@example.com"));
        Assert.Single(await other.SearchAsync("staff/search", new { }));
    }

    [Fact]
    public async Task Settings_EachPageKeepsTheOthers_AndEverythingIsLogged()
    {
        using var factory = new ApiFactory();
        var owner = await LabDriver.LoginAsync(factory, 1031);
        const string logo = "data:image/png;base64,iVBORw0KGgo=";
        await owner.PutAsync("settings/general", new { taxPercent = 18, invoiceNote = "Note" });
        await owner.PutAsync("settings/profile", new { labName = "Sun Labs", logo, city = "Jaipur", pincode = "302001", phone = "0141 222333" });
        var saved = await owner.GetAsync("settings");
        Assert.Equal(18, saved.Number("taxPercent"));
        Assert.Equal("Sun Labs", saved.Text("labName"));
        Assert.True(saved.GetProperty("requireApproval").GetBoolean());
        foreach (var bad in new[] { "data:image/svg+xml;base64,PHN2Zz4=", "data:image/png;base64,***", "http://x/y.png" })
            Assert.Contains("logo", await owner.FailAsync(HttpStatusCode.BadRequest, HttpMethod.Put, "settings/profile", new { labName = "Sun Labs", logo = bad }));

        await owner.PatientAsync("Secretname", "9844400044");
        var category = await owner.CategoryAsync();
        var test = await owner.TestAsync(category, "CBC", 350);
        await owner.PutAsync($"tests/{test}", new { code = "CBC", name = "CBC test", categoryId = category, sampleType = "Whole Blood", price = 400 });
        var logs = await owner.SearchAsync("settings/audit-logs/search", new { });
        Assert.Contains(logs, x => x.Text("module") == "Tests" && x.Text("action") == "Updated" && x.Text("details")!.Contains("Price: 350 → 400"));
        Assert.Contains(logs, x => x.Text("module") == "Patients" && x.Text("record") == "PAT-1001");
        Assert.DoesNotContain(logs, x => x.GetRawText().Contains("Secretname") || x.GetRawText().Contains("iVBOR"));
        Assert.Single(await owner.SearchAsync("settings/audit-logs/search", new { module = "Tests", text = "Price" }));
        Assert.Empty(await owner.SearchAsync("settings/audit-logs/search", new { to = LabDriver.Today.AddDays(-1) }));

        var other = await LabDriver.LoginAsync(factory, 1032);
        Assert.Empty(await other.SearchAsync("settings/audit-logs/search", new { module = "Tests" }));
        Assert.Equal(0, (await other.GetAsync("settings")).Number("taxPercent"));
    }

    [Fact]
    public async Task Inventory_PurchaseToStockOut()
    {
        using var factory = new ApiFactory();
        var store = await LabDriver.LoginAsync(factory, 1041, Roles.InventoryManager);
        var tube = await store.PostAsync("inventory/items", new { code = "tube", name = "EDTA tube", category = "Consumables", unit = "Box", minStock = 5, openingQuantity = 2 });
        Assert.Equal(2, tube.Number("quantity"));
        await store.FailAsync(HttpStatusCode.Conflict, HttpMethod.Post, "inventory/items", new { code = "TUBE", name = "x", category = "Other", unit = "Box", minStock = 0 });
        var kit = (await store.PostAsync("inventory/items", new { code = "KIT", name = "Dengue kit", category = "Test Kits", unit = "Kit", minStock = 1 })).Id();
        var supplier = (await store.PostAsync("inventory/suppliers", new { name = "Med Supply", contactPerson = "Anil", mobileNo = "9855500055" })).Id();

        var order = await store.PostAsync("inventory/purchase-orders", new
        {
            supplierId = supplier, orderDate = LabDriver.Today, lines = new[] { new { itemId = tube.Id(), quantity = 10, unitCost = 120.5m }, new { itemId = kit, quantity = 3, unitCost = 1000m } }
        });
        Assert.Equal("PO-1001", order.Text("code"));
        Assert.Equal(4205, order.Number("total"));
        var lines = order.GetProperty("lines").EnumerateArray().ToDictionary(x => x.Text("itemCode")!, x => x.Id());
        var receive = $"inventory/purchase-orders/{order.Id()}/receive";
        var expiry = LabDriver.Today.AddDays(20);
        object Receive(string item, decimal quantity) => new { receivedOn = LabDriver.Today, lines = new[] { new { lineId = lines[item], quantity, batchNumber = "b1", expiryDate = expiry } } };
        Assert.Contains("Only 10 Box", await store.FailAsync(HttpStatusCode.BadRequest, HttpMethod.Post, receive, Receive("TUBE", 11)));
        Assert.Equal("Partly received", (await store.PostAsync(receive, Receive("TUBE", 4))).Text("status"));
        await store.PostAsync(receive, Receive("TUBE", 6));
        Assert.Equal("Received", (await store.PostAsync(receive, Receive("KIT", 3))).Text("status"));
        await store.FailAsync(HttpStatusCode.Conflict, HttpMethod.Post, $"inventory/purchase-orders/{order.Id()}/cancel");

        object Out(decimal quantity, string batch = "B1", string note = "Used in lab") =>
            new { itemId = tube.Id(), isOut = true, quantity, batchNumber = batch, movedOn = LabDriver.Today, note };
        Assert.Contains("Only 10 Box left", await store.FailAsync(HttpStatusCode.BadRequest, HttpMethod.Post, "inventory/movements", Out(10.5m)));
        Assert.Contains("not found", await store.FailAsync(HttpStatusCode.BadRequest, HttpMethod.Post, "inventory/movements", Out(1, "B9")));
        await store.PostAsync("inventory/movements", Out(8));
        Assert.Contains(await (await LabDriver.LoginAsync(factory, 1043, sameLabAs: store)).SearchAsync("settings/audit-logs/search", new { module = "Stock" }), x => x.Text("record") == "EDTA tube out: 8");
        Assert.Contains("already in stock with expiry", await store.FailAsync(HttpStatusCode.Conflict, HttpMethod.Post, "inventory/movements",
            new { itemId = tube.Id(), isOut = false, quantity = 1, batchNumber = "B1", expiryDate = expiry.AddDays(5), movedOn = LabDriver.Today }));

        Assert.Equal(4, (await store.SearchAsync("inventory/items/search", new { })).Single(x => x.Text("code") == "TUBE").Number("quantity"));
        var batches = await store.SearchAsync("inventory/batches/search", new { });
        Assert.Equal(3, batches.Count);
        Assert.Equal(JsonValueKind.Null, batches[2].GetProperty("expiryDate").ValueKind);
        Assert.Equal(5, (await store.SearchAsync("inventory/movements/search", new { })).Count);
        Assert.Single(await store.SearchAsync("inventory/movements/search", new { isOut = true, text = "EDTA" }));

        var row = (await store.GetAsync($"analytics/inventory?from={LabDriver.Today:yyyy-MM-dd}&to={LabDriver.Today:yyyy-MM-dd}")).GetProperty("data").EnumerateArray().Single(x => x.Text("code") == "TUBE");
        Assert.Equal((0, 12, 8, 4, 482), (row.Number("opening"), row.Number("in"), row.Number("out"), row.Number("closing"), row.Number("value")));
        Assert.True(row.GetProperty("isLow").GetBoolean());
        Assert.Equal(1, row.GetProperty("expiring").GetInt32());

        await store.FailAsync(HttpStatusCode.Conflict, HttpMethod.Delete, $"inventory/items/{kit}");
        await store.FailAsync(HttpStatusCode.Conflict, HttpMethod.Delete, $"inventory/suppliers/{supplier}");
        var other = await LabDriver.LoginAsync(factory, 1042);
        Assert.Empty(await other.SearchAsync("inventory/items/search", new { }));
        await other.FailAsync(HttpStatusCode.NotFound, HttpMethod.Post, receive, Receive("TUBE", 1));
    }

    [Fact]
    public async Task Dashboard_And_Analytics_AddUp()
    {
        using var factory = new ApiFactory();
        var owner = await LabDriver.LoginAsync(factory, 1051);
        var category = await owner.CategoryAsync();
        var cbc = await owner.TestAsync(category, "CBC", 1000);
        var asha = await owner.PatientAsync();
        var ravi = await owner.PatientAsync("Ravi", "9866600066", "Male");
        var doctor = await owner.DoctorAsync();
        var today = LabDriver.Today;
        await owner.PostAsync("bookings", LabDriver.Booking(asha, [cbc], date: today.AddDays(-1), doctorId: doctor));
        await owner.PostAsync("bookings", LabDriver.Booking(asha, [cbc], discount: 100, paid: 500, doctorId: doctor));
        await owner.PostAsync("bookings", LabDriver.Booking(ravi, [cbc], paid: 1000));
        var gone = await owner.PostAsync("bookings", LabDriver.Booking(ravi, [cbc]));
        await owner.PostAsync($"bookings/{gone.Id()}/cancel", new { reason = "x" });

        var dashboard = await owner.GetAsync("dashboard/summary");
        Assert.Equal((2, 2, 2, 3), (dashboard.Number("totalPatients"), dashboard.Number("todayPatients"), dashboard.Number("todayBookings"), dashboard.Number("pendingSamples")));
        Assert.Equal(1500, dashboard.Number("todayRevenue"));
        var daily = dashboard.GetProperty("dailyPatients").GetProperty("values");
        Assert.Equal((7, 1, 2), (daily.GetArrayLength(), daily[5].GetInt32(), daily[6].GetInt32()));
        Assert.Equal(1.5m, dashboard.GetProperty("monthlyRevenue").GetProperty("values")[11].GetDecimal());
        Assert.Equal("[3,0,0,1]", dashboard.GetProperty("bookingStatusDistribution").GetProperty("values").GetRawText());
        Assert.Equal(4, dashboard.GetProperty("recentBookings").GetArrayLength());
        Assert.Equal(3, dashboard.GetProperty("pendingSampleCollections").GetArrayLength());

        var range = $"from={today.AddDays(-10):yyyy-MM-dd}&to={today:yyyy-MM-dd}";
        var billed = await owner.GetAsync($"analytics/revenue?{range}");
        var revenue = billed.GetProperty("data");
        Assert.Equal(2, revenue.GetArrayLength());
        Assert.Equal((2, 2000, 100, 1900, 1500, 400), (revenue[0].Number("bookings"), revenue[0].Number("gross"), revenue[0].Number("discount"),
            revenue[0].Number("net"), revenue[0].Number("collected"), revenue[0].Number("due")));
        // Ek page mein ek hi row, par jod aur ginti poori list ki
        var second = await owner.GetAsync($"analytics/revenue?{range}&skip=1&take=1");
        Assert.Equal((2, 1, revenue[1].Text("period")), (second.Number("totalCount"), second.GetProperty("data").GetArrayLength(), second.GetProperty("data")[0].Text("period")));
        Assert.Equal((3, 2900), (second.GetProperty("total").Number("bookings"), second.GetProperty("total").Number("net")));
        var patients = (await owner.GetAsync($"analytics/patients?{range}")).GetProperty("data");
        Assert.Equal((1, 1, 2, 1), (patients[0].Number("newPatients"), patients[0].Number("repeatPatients"), patients[0].Number("visits"), patients[0].Number("referred")));
        var months = await owner.GetAsync($"analytics/revenue?{range}&byMonth=true");
        Assert.Equal(2900, months.GetProperty("data").EnumerateArray().Sum(x => x.Number("net")));
        var referral = Assert.Single((await owner.GetAsync($"analytics/referrals?{range}")).GetProperty("data").EnumerateArray());
        Assert.Equal((2, 1900), (referral.Number("bookings"), referral.Number("revenue")));
        await owner.FailAsync(HttpStatusCode.BadRequest, HttpMethod.Get, "analytics/revenue?from=2026-02-01&to=2026-01-01");

        // Khaali lab par bhi chalna chahiye
        var fresh = await LabDriver.LoginAsync(factory, 1052);
        Assert.Equal(0, (await fresh.GetAsync("dashboard/summary")).Number("totalPatients"));
        Assert.Equal(0, (await fresh.GetAsync($"analytics/tests?{range}")).Number("totalCount"));
    }
}
