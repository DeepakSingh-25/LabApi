using Lab.Api.Tests.Support;
using Lab.Domain.Constants;
using System.Net;
using System.Text.Json;

namespace Lab.Api.Tests.Flow;

// Har list ek page ke hisaab se, aur har dropdown ka lookup
[Collection(EndpointCollection.Name)]
public class ListsFlowTests
{
    [Fact]
    public async Task Lists_SendOnePageAtATime_InTheSameOrder()
    {
        using var factory = new ApiFactory();
        var owner = await LabDriver.LoginAsync(factory, 1061);
        for (var i = 1; i <= 7; i++)
            await owner.PostAsync("doctors", new { name = $"Doctor {i}", specialization = i % 2 == 0 ? "Surgeon" : "Physician", hospital = "City Clinic", mobileNo = $"981110000{i}", isActive = i != 7 });

        var pages = new List<string>();
        for (var skip = 0; skip < 9; skip += 3)
        {
            var page = await owner.PostAsync("doctors/search", new { skip, take = 3 });
            Assert.Equal(7, page.Number("totalCount"));
            pages.Add(Names(page));
        }
        Assert.Equal(["Doctor 1,Doctor 2,Doctor 3", "Doctor 4,Doctor 5,Doctor 6", "Doctor 7"], pages);
        Assert.Equal("", Names(await owner.PostAsync("doctors/search", new { skip = 30, take = 3 })));

        Assert.Equal("Doctor 2,Doctor 4,Doctor 6", Names(await owner.PostAsync("doctors/search", new { text = " Surgeon " })));
        Assert.Equal("Doctor 5", Names(await owner.PostAsync("doctors/search", new { text = "+91 98111 00005" })));
        Assert.Equal("Doctor 5", Names(await owner.PostAsync("doctors/search", new { text = "Dr. Doctor 5" })));
        Assert.Equal("Doctor 7", Names(await owner.PostAsync("doctors/search", new { isActive = false })));
        await owner.FailAsync(HttpStatusCode.BadRequest, HttpMethod.Post, "doctors/search", new { take = 101 });
        await owner.FailAsync(HttpStatusCode.BadRequest, HttpMethod.Post, "doctors/search", new { skip = -1 });
    }

    [Fact]
    public async Task TestLists_FilterOnTheServer()
    {
        using var factory = new ApiFactory();
        var owner = await LabDriver.LoginAsync(factory, 1062);
        var (blood, urine) = (await owner.CategoryAsync(), await owner.CategoryAsync("URI"));
        var cbc = await owner.TestAsync(blood, "CBC", 350);
        var rft = await owner.TestAsync(urine, "RFT", 500, "Urine");
        var hb = await owner.ParameterAsync(cbc, "Hemoglobin");
        await owner.ParameterAsync(cbc, "WBC");
        await owner.ParameterAsync(rft, "Protein");
        await owner.PostAsync("tests/reference-ranges", new { parameterId = hb, gender = "All", ageFrom = 0, ageUnit = "Years", minValue = 13, maxValue = 17 });
        await owner.PostAsync("packages", new { code = "FULL", name = "Full body", price = 700, testIds = new[] { cbc, rft } });

        Assert.Equal("RFT test", Names(await owner.PostAsync("tests/search", new { categoryId = urine })));
        Assert.Equal("CBC test", Names(await owner.PostAsync("tests/search", new { text = "HEM cat" })));
        Assert.Equal("Full body", Names(await owner.PostAsync("packages/search", new { text = "RFT" })));
        Assert.Equal("URI category", Names(await owner.PostAsync("tests/categories/search", new { text = "URI" })));

        var parameters = await owner.PostAsync("tests/parameters/search", new { testId = cbc });
        Assert.Equal("Hemoglobin,WBC", Names(parameters));
        var row = parameters.GetProperty("data")[0];
        Assert.Equal(("CBC", "HEM category", 1), (row.Text("testCode"), row.Text("categoryName"), row.Number("rangeCount")));

        // Jiski range nahi bani wo bhi dikhta hai
        async Task<string> Ranges(object body) => string.Join(',', (await owner.SearchAsync("tests/reference-ranges/search", body))
            .Select(x => $"{x.GetProperty("parameter").Text("name")}:{x.GetProperty("ranges").GetArrayLength()}"));
        Assert.Equal("Hemoglobin:1,WBC:0,Protein:0", await Ranges(new { }));
        Assert.Equal("WBC:0,Protein:0", await Ranges(new { withoutRange = true }));
        Assert.Equal("Hemoglobin:1", await Ranges(new { parameterId = hb }));
        Assert.Equal("Protein:0", await Ranges(new { testId = rft }));
    }

    [Fact]
    public async Task StoreAndStaffLists_FilterOnTheServer()
    {
        using var factory = new ApiFactory();
        var owner = await LabDriver.LoginAsync(factory, 1063);
        await LabDriver.LoginAsync(factory, 1064, Roles.LabTechnician, owner);
        async Task<Guid> Item(string code, string category, decimal opening) => (await owner.PostAsync("inventory/items",
            new { code, name = $"{code} item", category, unit = "Piece", minStock = 5, openingQuantity = opening })).Id();
        await Item("AAA", "Reagents", 50);
        var low = await Item("BBB", "Consumables", 5);
        async Task In(string batchNumber, DateOnly expiryDate) => await owner.PostAsync("inventory/movements",
            new { itemId = low, isOut = false, quantity = 0.5, batchNumber, expiryDate, movedOn = LabDriver.Today });
        await owner.PostAsync("inventory/suppliers", new { name = "MediSupply", contactPerson = "Karan", mobileNo = "9833300033" });

        Assert.Equal("BBB item", Names(await owner.PostAsync("inventory/items/search", new { onlyLow = true })));
        Assert.Equal("AAA item", Names(await owner.PostAsync("inventory/items/search", new { category = "Reagents" })));
        Assert.Equal("MediSupply", Names(await owner.PostAsync("inventory/suppliers/search", new { text = "Karan", isActive = true })));

        await In("SOON", LabDriver.Today.AddDays(10));
        await In("LATE", LabDriver.Today.AddDays(90));
        async Task<string> Batches(object body) => string.Join(',', (await owner.SearchAsync("inventory/batches/search", body)).Select(x => x.Text("batchNumber")));
        Assert.Equal("SOON,LATE,OPENING,OPENING", await Batches(new { }));
        Assert.Equal("SOON", await Batches(new { expiresFrom = LabDriver.Today, expiresTo = LabDriver.Today.AddDays(30) }));
        Assert.Equal("", await Batches(new { expiresTo = LabDriver.Today.AddDays(-1) }));
        Assert.Equal("LATE", await Batches(new { text = "LATE" }));

        // Batch ka dropdown: sirf us item ke, jaldi expire hone wala pehle
        Assert.Equal("SOON,LATE,OPENING", Names(await owner.PostAsync("lookups/stock-batches", new { parentId = low })));
        var item = (await owner.SearchAsync("lookups/inventory-items", new { text = "BBB" }))[0];
        Assert.Equal(("Piece", 6), (item.Text("unit"), item.Number("quantity")));

        Assert.Equal("Lab Technician 1064", Assert.Single(await owner.SearchAsync("staff/search", new { role = Roles.LabTechnician })).Text("fullName"));
        Assert.Equal("{\"Lab Technician\":1,\"Owner / Admin\":1}",
            JsonSerializer.Serialize((await owner.GetAsync("staff/role-counts")).EnumerateObject().OrderBy(x => x.Name).ToDictionary(x => x.Name, x => x.Value.GetInt32())));
    }

    [Fact]
    public async Task Lookups_OfferActiveOnes_ButFindTheChosenOne()
    {
        using var factory = new ApiFactory();
        var owner = await LabDriver.LoginAsync(factory, 1065);
        var category = await owner.CategoryAsync();
        var cbc = await owner.TestAsync(category, "CBC", 350);
        var esr = await owner.TestAsync(category, "ESR", 100);
        var hb = await owner.ParameterAsync(cbc, "Hemoglobin", 7, 20);
        await owner.PostAsync("packages", new { code = "DUO", name = "Duo", price = 400, testIds = new[] { cbc, esr } });

        var package = Assert.Single(await owner.SearchAsync("lookups/packages", new { }));
        Assert.Equal(new[] { cbc, esr }.Order(), package.GetProperty("testIds").EnumerateArray().Select(x => x.GetGuid()).Order());
        var parameter = Assert.Single(await owner.SearchAsync("lookups/test-parameters", new { parentId = cbc }));
        Assert.Equal(("CBC test", "g/dL", 7, 20), (parameter.Text("hint"), parameter.Text("unit"), parameter.Number("criticalLow"), parameter.Number("criticalHigh")));
        Assert.Empty(await owner.SearchAsync("lookups/test-parameters", new { parentId = esr }));

        var page = await owner.PostAsync("lookups/tests", new { take = 1 });
        Assert.Equal(("CBC test", 2), (Names(page), page.Number("totalCount")));

        await owner.PutAsync($"tests/{esr}", new { code = "ESR", name = "ESR test", categoryId = category, sampleType = "Whole Blood", price = 100, isActive = false });
        Assert.Equal("CBC test", Names(await owner.PostAsync("lookups/tests", new { })));
        Assert.Equal("CBC test,ESR test", Names(await owner.PostAsync("lookups/tests", new { includeInactive = true })));
        Assert.Equal("ESR test", Names(await owner.PostAsync("lookups/tests", new { id = esr, text = "anything" })));
        // Band test wala package booking mein nahi bikta
        Assert.Empty(await owner.SearchAsync("lookups/packages", new { }));

        // Doosri lab ko id se bhi nahi milta
        var other = await LabDriver.LoginAsync(factory, 1066);
        Assert.Empty(await other.SearchAsync("lookups/tests", new { id = cbc }));
        Assert.Empty(await other.SearchAsync("lookups/test-parameters", new { id = hb }));
        var me = (await owner.SearchAsync("lookups/technicians", new { }))[0].Id();
        Assert.Empty(await other.SearchAsync("lookups/technicians", new { id = me }));
    }

    private static string Names(JsonElement page) => string.Join(',', page.GetProperty("data").EnumerateArray().Select(x => x.Text("name")));
}
