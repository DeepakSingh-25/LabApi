using Lab.Api.Tests.Support;
using Lab.Domain.Constants;
using System.Net;
using System.Text.Json;

namespace Lab.Api.Tests.Flow;

[Collection(EndpointCollection.Name)]
public class LaboratoryFlowTests
{
    [Fact]
    public async Task SampleToReport_FlagsComeFromTheServer()
    {
        using var factory = new ApiFactory();
        var owner = await LabDriver.LoginAsync(factory, 1011);
        await owner.PutAsync("settings/notifications", new { emailBooking = true, emailReport = true, emailCritical = true });
        var category = await owner.CategoryAsync();
        var cbc = await owner.TestAsync(category, "CBC", 350);
        var hb = await owner.ParameterAsync(cbc, "Hemoglobin", 7, 20);
        var wbc = await owner.ParameterAsync(cbc, "WBC");
        var group = await owner.ParameterAsync(cbc, "Blood group");
        await owner.PostAsync("tests/reference-ranges", new { parameterId = hb, gender = "Male", ageFrom = 0, ageUnit = "Years", minValue = 13, maxValue = 17 });
        await owner.PostAsync("tests/reference-ranges", new { parameterId = hb, gender = "Female", ageFrom = 18, ageUnit = "Years", minValue = 12, maxValue = 15 });
        await owner.PostAsync("tests/reference-ranges", new { parameterId = wbc, gender = "All", ageFrom = 0, ageUnit = "Years", minValue = 4000, maxValue = 11000 });
        var esr = await owner.TestAsync(category, "ESR", 100);
        var ecg = await owner.TestAsync(category, "ECG", 200, "No Sample", null);
        var patient = await owner.PatientAsync(email: "asha@example.com");
        var booking = await owner.BookAsync(patient, cbc, esr, ecg);
        var orders = booking.GetProperty("tests").EnumerateArray().ToDictionary(x => x.Text("testName")![..3], x => x.Id());

        Assert.Equal(2, Assert.Single(await owner.SearchAsync("samples/waiting", new { })).GetProperty("tests").GetArrayLength());
        var tube = Assert.Single((await owner.PostAsync("samples", LabDriver.Collect(booking))).EnumerateArray());
        Assert.Equal("SMP-1001-1", tube.Text("code"));
        Assert.Contains("updated by someone else", await owner.FailAsync(HttpStatusCode.Conflict, HttpMethod.Post, "samples", LabDriver.Collect(booking)));
        Assert.Contains("not been received", await owner.FailAsync(HttpStatusCode.Conflict, HttpMethod.Put, $"laboratory/{orders["CBC"]}/results",
            new { submit = false, results = Array.Empty<object>() }));
        await owner.PostAsync($"samples/{tube.Id()}/receive");
        await owner.FailAsync(HttpStatusCode.Conflict, HttpMethod.Post, $"samples/{tube.Id()}/receive");
        Assert.Equal(3, (await owner.SearchAsync("laboratory/search", new { stage = "entry" })).Count);

        // Mahila, 30 saal: 12 - 15 wali range
        var form = await owner.GetAsync($"laboratory/{orders["CBC"]}");
        Assert.Equal("12 - 15", form.GetProperty("lines")[0].Text("rangeText"));
        Assert.Contains("1 left", await owner.FailAsync(HttpStatusCode.BadRequest, HttpMethod.Put, $"laboratory/{orders["CBC"]}/results", new
        {
            submit = true, results = new[] { new { parameterId = hb, value = "6.5" }, new { parameterId = wbc, value = "1,20,000" }, new { parameterId = group, value = " " } }
        }));
        await owner.ResultsAsync(orders["CBC"], false, (wbc, "9000"));
        var submitted = await owner.ResultsAsync(orders["CBC"], true, (hb, "6.5"), (wbc, "12,000"), (group, "B+"));
        Assert.True(submitted.GetProperty("isCritical").GetBoolean());
        Assert.Equal("To verify", submitted.Text("status"));
        Assert.Contains(factory.Email.Sent, x => x.Subject.StartsWith("Critical result") && !x.Body.Contains("CBC"));
        await owner.FailAsync(HttpStatusCode.Conflict, HttpMethod.Put, $"laboratory/{orders["CBC"]}/results", new { submit = false, results = Array.Empty<object>() });
        await owner.FailAsync(HttpStatusCode.NotFound, HttpMethod.Get, $"reports/bookings/{booking.Id()}");

        var detail = await owner.GetAsync($"laboratory/{orders["CBC"]}");
        Assert.Equal("Hemoglobin:Critical Low,WBC:High,Blood group:", string.Join(",", detail.GetProperty("lines").EnumerateArray()
            .OrderBy(x => x.Text("name") == "WBC" ? 1 : x.Text("name") == "Blood group" ? 2 : 0).Select(x => $"{x.Text("name")}:{x.Text("flag")}")));

        Assert.Equal("Reason is required", await owner.FailAsync(HttpStatusCode.BadRequest, HttpMethod.Post, $"laboratory/{orders["CBC"]}/review", new { action = "return" }));
        Assert.Equal("Draft", (await owner.ReviewAsync(orders["CBC"], "return", "Check WBC")).Text("status"));
        await owner.ResultsAsync(orders["CBC"], true, (hb, "12.5"), (wbc, "9000"), (group, "B+"));
        Assert.Equal("To approve", (await owner.ReviewAsync(orders["CBC"], "accept", "ok")).Text("status"));
        Assert.Equal("Approved", (await owner.ReviewAsync(orders["CBC"], "accept")).Text("status"));
        Assert.DoesNotContain(factory.Email.Sent, x => x.Subject.Contains("report ready"));

        // Bina parameter wale test ek line ke; approval band ho to verify hi kaafi
        await owner.PutAsync("settings/reports", new { requireApproval = false, showRanges = true, highlightAbnormal = false, reportNote = "Computer generated" });
        foreach (var test in new[] { "ESR", "ECG" })
        {
            await owner.ResultsAsync(orders[test], true, (null, "Within normal limits"));
            Assert.Equal("Approved", (await owner.ReviewAsync(orders[test], "accept")).Text("status"));
        }
        Assert.Equal("Completed", Assert.Single(await owner.SearchAsync("bookings/search", new { })).Text("status"));
        Assert.Single(factory.Email.Sent, x => x.To == "asha@example.com" && x.Subject.Contains("report ready"));
        Assert.Single(factory.Email.Sent, x => x.To == "asha@example.com" && x.Subject.Contains("booking BK-1001"));
        Assert.Contains("already verified", await owner.FailAsync(HttpStatusCode.Conflict, HttpMethod.Post, $"bookings/{booking.Id()}/cancel", new { reason = "x" }));
        Assert.Contains("already verified", await owner.FailAsync(HttpStatusCode.Conflict, HttpMethod.Post, $"samples/{tube.Id()}/reject", new { reason = "Hemolyzed" }));

        await owner.PostAsync("reports/templates", new { name = "Blood", categoryId = category, pageSize = "A4", headerText = "Head", showLogo = true, showSignature = true });
        Assert.Contains("already used", await owner.FailAsync(HttpStatusCode.Conflict, HttpMethod.Post, "reports/templates",
            new { name = "Blood 2", categoryId = category, pageSize = "A4" }));
        var report = await owner.GetAsync($"reports/bookings/{booking.Id()}");
        var page = Assert.Single(report.GetProperty("pages").EnumerateArray());
        Assert.Equal("Head", page.GetProperty("template").Text("headerText"));
        Assert.Equal(3, page.GetProperty("tests").GetArrayLength());
        Assert.Equal("Computer generated", report.Text("note"));
        Assert.Equal("RPT-1001-1", page.GetProperty("tests")[0].Text("reportCode"));
        Assert.Single((await owner.GetAsync($"reports/bookings/{booking.Id()}?orderId={orders["ESR"]}")).GetProperty("pages")[0].GetProperty("tests").EnumerateArray());

        var visit = Assert.Single((await owner.GetAsync($"analytics/patients/{patient}/history")).GetProperty("visits").EnumerateArray());
        Assert.True(visit.GetProperty("hasReport").GetBoolean());
        var row = (await owner.GetAsync($"analytics/tests?from={LabDriver.Today:yyyy-MM-dd}&to={LabDriver.Today:yyyy-MM-dd}")).GetProperty("data").EnumerateArray().Single(x => x.Text("code") == "CBC");
        Assert.Equal(1.5, row.GetProperty("averageHours").GetDouble(), 0.1);

        // Approve ke baad correction: naya version, purana result history mein
        await owner.ReviewAsync(orders["CBC"], "retest", "Doubtful", newSample: true);
        Assert.Equal("In progress", Assert.Single(await owner.SearchAsync("bookings/search", new { })).Text("status"));
        Assert.Equal(1, Assert.Single(await owner.SearchAsync("samples/waiting", new { })).GetProperty("tests").GetArrayLength());
        var again = await owner.PostAsync("samples", new { bookingId = booking.Id(), orderIds = new[] { orders["CBC"] }, collectedOn = DateTime.UtcNow, collectedBy = "Ravi" });
        Assert.Equal("SMP-1001-2", again[0].Text("code"));
        await owner.PostAsync($"samples/{again[0].Id()}/receive");
        var repeat = await owner.GetAsync($"laboratory/{orders["CBC"]}");
        Assert.Equal("Doubtful", repeat.Text("retestReason"));
        Assert.Equal(JsonValueKind.Null, repeat.GetProperty("lines")[0].GetProperty("value").ValueKind);
        Assert.Equal("12.5", repeat.GetProperty("past")[0].GetProperty("results").EnumerateArray().Single(x => x.Text("name") == "Hemoglobin").Text("value"));
        await owner.ResultsAsync(orders["CBC"], true, (hb, "13"), (wbc, "9000"), (group, "B+"));
        Assert.Equal(2, (await owner.ReviewAsync(orders["CBC"], "accept")).GetProperty("reportVersion").GetInt32());
        Assert.Equal("Approved", Assert.Single(await owner.SearchAsync("laboratory/retests/search", new { text = "CBC" })).Text("status"));
    }

    [Fact]
    public async Task RejectedSample_AsksForANewOne_AndKeepsOldResults()
    {
        using var factory = new ApiFactory();
        var owner = await LabDriver.LoginAsync(factory, 1012);
        var category = await owner.CategoryAsync();
        var cbc = await owner.TestAsync(category, "CBC", 350);
        var hb = await owner.ParameterAsync(cbc, "Hemoglobin");
        var urine = await owner.TestAsync(category, "URINE", 100, "Urine", null);
        var booking = await owner.BookAsync(await owner.PatientAsync(), cbc, urine);
        var samples = await owner.CollectAndReceiveAsync(booking);
        Assert.Equal(2, samples.Count);
        var order = booking.GetProperty("tests").EnumerateArray().Single(x => x.Text("testName") == "CBC test").Id();
        await owner.ResultsAsync(order, false, (hb, "12"));

        var blood = (await owner.SearchAsync("samples/search", new { })).Single(x => x.Text("sampleType") == "Whole Blood");
        Assert.Equal("Write the reason in Remarks", await owner.FailAsync(HttpStatusCode.BadRequest, HttpMethod.Post, $"samples/{blood.Id()}/reject", new { reason = "Other" }));
        await owner.PostAsync($"samples/{blood.Id()}/reject", new { reason = "Hemolyzed", remarks = "Red" });
        await owner.FailAsync(HttpStatusCode.Conflict, HttpMethod.Post, $"samples/{blood.Id()}/reject", new { reason = "Hemolyzed" });
        Assert.Equal("CBC test", Assert.Single(await owner.SearchAsync("samples/search", new { status = "Rejected" })).Text("testNames"));
        var detail = await owner.GetAsync($"laboratory/{order}");
        Assert.Equal("Awaiting sample", detail.GetProperty("order").Text("status"));
        Assert.Equal("Sample rejected: Hemolyzed", detail.Text("retestReason"));
        Assert.Equal("12", detail.GetProperty("past")[0].GetProperty("results")[0].Text("value"));
        Assert.Equal("CBC test", Assert.Single(Assert.Single(await owner.SearchAsync("samples/waiting", new { })).GetProperty("tests").EnumerateArray()).Text("testName"));
    }

    [Fact]
    public async Task Assign_OnlyOwnLabStaff_UrgentFirst()
    {
        using var factory = new ApiFactory();
        var owner = await LabDriver.LoginAsync(factory, 1013);
        await LabDriver.LoginAsync(factory, 1014, Roles.LabTechnician, owner);
        await LabDriver.LoginAsync(factory, 1015, Roles.Receptionist, owner);
        var other = await LabDriver.LoginAsync(factory, 1016);
        var category = await owner.CategoryAsync();
        var ecg = await owner.TestAsync(category, "ECG", 200, "No Sample", null);
        var eeg = await owner.TestAsync(category, "EEG", 200, "No Sample", null);
        var orders = (await owner.BookAsync(await owner.PatientAsync(), ecg, eeg)).GetProperty("tests").EnumerateArray().Select(x => x.Id()).ToList();

        var people = await owner.SearchAsync("lookups/technicians", new { });
        Assert.Equal(2, people.Count);
        var technician = people.Single(x => x.Text("hint") == Roles.LabTechnician).Id();
        var stranger = (await other.SearchAsync("lookups/technicians", new { }))[0].Id();
        await owner.FailAsync(HttpStatusCode.BadRequest, HttpMethod.Put, $"laboratory/{orders[1]}/assign", new { technicianId = stranger, priority = "Normal" });
        var assigned = await owner.PutAsync($"laboratory/{orders[1]}/assign", new { technicianId = technician, priority = "STAT" });
        Assert.Equal("Lab Technician 1014", assigned.Text("technicianName"));
        Assert.Equal(orders[1], (await owner.SearchAsync("laboratory/search", new { stage = "worklist" }))[0].Id());
    }
}
