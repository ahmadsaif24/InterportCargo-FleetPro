using InterportCargo.BusinessLogic.Entities;
using InterportCargo.DataAccess.Interfaces;
using InterportCargo.Pages;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Routing;
using Moq;

namespace InterportCargoTest;

[TestClass]
public sealed class QuotationsPageModelTests
{
    private Mock<IQuotationRepository> _repo = null!;

    [TestInitialize]
    public void Initialize()
    {
        _repo = new Mock<IQuotationRepository>();
        _repo.Setup(r => r.GetPagedAsync(
                It.IsAny<QuotationStatus?>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<Quotation>)Array.Empty<Quotation>(), 0));
    }

    private static QuotationsModel CreatePage(string? userRole, IQuotationRepository repo)
    {
        var httpContext = new DefaultHttpContext
        {
            Session = new FakeSession()
        };
        if (userRole is not null)
        {
            httpContext.Session.SetString("UserRole", userRole);
        }

        var pageContext = new PageContext
        {
            HttpContext = httpContext,
            RouteData = new RouteData(),
            ActionDescriptor = new Microsoft.AspNetCore.Mvc.RazorPages.CompiledPageActionDescriptor()
        };

        return new QuotationsModel(repo)
        {
            PageContext = pageContext
        };
    }

    [TestMethod]
    public async Task OnGet_Redirects_To_EmployeeLogin_When_No_Session_Role()
    {
        var page = CreatePage(userRole: null, _repo.Object);

        var result = await page.OnGetAsync(CancellationToken.None);

        var redirect = result as RedirectToPageResult;
        Assert.IsNotNull(redirect);
        Assert.AreEqual("/EmployeeLogin", redirect!.PageName);
    }

    [TestMethod]
    public async Task OnGet_Redirects_To_StaffDashboard_When_Role_Is_Not_Quotation_Officer()
    {
        var page = CreatePage(userRole: "Driver", _repo.Object);

        var result = await page.OnGetAsync(CancellationToken.None);

        var redirect = result as RedirectToPageResult;
        Assert.IsNotNull(redirect);
        Assert.AreEqual("/StaffDashboard", redirect!.PageName);
    }

    [TestMethod]
    public async Task OnGet_Redirects_Customers_Away()
    {
        var page = CreatePage(userRole: "Customer", _repo.Object);

        var result = await page.OnGetAsync(CancellationToken.None);

        var redirect = result as RedirectToPageResult;
        Assert.IsNotNull(redirect);
        Assert.AreEqual("/StaffDashboard", redirect!.PageName);
    }

    [TestMethod]
    public async Task OnGet_Returns_Page_When_Role_Is_Quotation_Officer()
    {
        var page = CreatePage(userRole: "Quotation Officer", _repo.Object);

        var result = await page.OnGetAsync(CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(PageResult));
    }

    [TestMethod]
    public async Task OnGet_Returns_Page_When_Role_Contains_Quotation()
    {
        var page = CreatePage(userRole: "Senior Quotation Specialist", _repo.Object);

        var result = await page.OnGetAsync(CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(PageResult));
    }

    [TestMethod]
    public async Task OnGet_Forwards_Status_Filter_And_Page_To_Repository()
    {
        var page = CreatePage(userRole: "Quotation Officer", _repo.Object);
        page.Status = QuotationStatus.Accepted;
        page.CurrentPage = 3;

        await page.OnGetAsync(CancellationToken.None);

        _repo.Verify(r => r.GetPagedAsync(
            QuotationStatus.Accepted,
            3,
            QuotationsModel.PageSize,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task OnGet_Coerces_Page_Below_One_To_One()
    {
        var page = CreatePage(userRole: "Quotation Officer", _repo.Object);
        page.CurrentPage = 0;

        await page.OnGetAsync(CancellationToken.None);

        Assert.AreEqual(1, page.CurrentPage);
        _repo.Verify(r => r.GetPagedAsync(
            It.IsAny<QuotationStatus?>(),
            1,
            QuotationsModel.PageSize,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task OnGet_Exposes_Items_And_TotalCount_From_Repo()
    {
        var acme = new Customer { Id = 10, FirstName = "Alice", FamilyName = "Carter", Email = "a@example.com", PhoneNumber = "1", Address = "x", PasswordHash = "h", CompanyName = "Acme" };
        var beta = new Customer { Id = 11, FirstName = "Ben", FamilyName = "Walsh", Email = "b@example.com", PhoneNumber = "1", Address = "x", PasswordHash = "h", CompanyName = "Beta" };
        var sample = new List<Quotation>
        {
            new() { Id = 1, QuotationNumber = "QR1", CustomerId = acme.Id, Customer = acme, DateIssued = new DateTime(2026, 1, 2), Status = QuotationStatus.Pending },
            new() { Id = 2, QuotationNumber = "QR2", CustomerId = beta.Id, Customer = beta, DateIssued = new DateTime(2026, 1, 3), Status = QuotationStatus.Accepted }
        };
        _repo.Setup(r => r.GetPagedAsync(
                It.IsAny<QuotationStatus?>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<Quotation>)sample, 17));

        var page = CreatePage(userRole: "Quotation Officer", _repo.Object);

        await page.OnGetAsync(CancellationToken.None);

        Assert.AreEqual(2, page.Items.Count);
        Assert.AreEqual(17, page.TotalCount);
        Assert.AreEqual(2, page.TotalPages);
    }

    [TestMethod]
    public void IsQuotationOfficer_Returns_False_For_Empty_Or_Unrelated_Roles()
    {
        Assert.IsFalse(QuotationsModel.IsQuotationOfficer(null));
        Assert.IsFalse(QuotationsModel.IsQuotationOfficer(""));
        Assert.IsFalse(QuotationsModel.IsQuotationOfficer("Customer"));
        Assert.IsFalse(QuotationsModel.IsQuotationOfficer("Officer"));
    }
}

internal sealed class FakeSession : ISession
{
    private readonly Dictionary<string, byte[]> _store = new();

    public bool IsAvailable => true;
    public string Id => "fake";
    public IEnumerable<string> Keys => _store.Keys;

    public void Clear() => _store.Clear();
    public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public void Remove(string key) => _store.Remove(key);
    public void Set(string key, byte[] value) => _store[key] = value;

    public bool TryGetValue(string key, out byte[] value)
    {
        if (_store.TryGetValue(key, out var v))
        {
            value = v;
            return true;
        }
        value = null!;
        return false;
    }
}
