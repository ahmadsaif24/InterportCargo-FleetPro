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
public sealed class CustomerQuotationsPageModelTests
{
    private Mock<IQuotationRepository> _repo = null!;

    [TestInitialize]
    public void Initialize()
    {
        _repo = new Mock<IQuotationRepository>();
        _repo.Setup(r => r.GetPagedByCustomerAsync(
                It.IsAny<int>(),
                It.IsAny<QuotationStatus?>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<Quotation>)Array.Empty<Quotation>(), 0));
    }

    private static CustomerQuotationsModel CreatePage(string? userRole, int? customerId, IQuotationRepository repo)
    {
        var httpContext = new DefaultHttpContext
        {
            Session = new FakeSession()
        };
        if (userRole is not null)
        {
            httpContext.Session.SetString("UserRole", userRole);
        }
        if (customerId is not null)
        {
            httpContext.Session.SetInt32("CustomerId", customerId.Value);
        }

        var pageContext = new PageContext
        {
            HttpContext = httpContext,
            RouteData = new RouteData(),
            ActionDescriptor = new CompiledPageActionDescriptor()
        };

        return new CustomerQuotationsModel(repo)
        {
            PageContext = pageContext
        };
    }

    [TestMethod]
    public async Task OnGet_Redirects_To_CustomerLogin_When_No_Session_Role()
    {
        var page = CreatePage(userRole: null, customerId: null, _repo.Object);

        var result = await page.OnGetAsync(CancellationToken.None);

        var redirect = result as RedirectToPageResult;
        Assert.IsNotNull(redirect);
        Assert.AreEqual("/CustomerLogin", redirect!.PageName);
    }

    [TestMethod]
    public async Task OnGet_Redirects_To_CustomerLogin_When_Role_Is_Not_Customer()
    {
        var page = CreatePage(userRole: "Quotation Officer", customerId: 1, _repo.Object);

        var result = await page.OnGetAsync(CancellationToken.None);

        var redirect = result as RedirectToPageResult;
        Assert.IsNotNull(redirect);
        Assert.AreEqual("/CustomerLogin", redirect!.PageName);
    }

    [TestMethod]
    public async Task OnGet_Redirects_To_CustomerLogin_When_CustomerId_Missing()
    {
        var page = CreatePage(userRole: "Customer", customerId: null, _repo.Object);

        var result = await page.OnGetAsync(CancellationToken.None);

        var redirect = result as RedirectToPageResult;
        Assert.IsNotNull(redirect);
        Assert.AreEqual("/CustomerLogin", redirect!.PageName);
    }

    [TestMethod]
    public async Task OnGet_Returns_Page_When_Customer_Authenticated()
    {
        var page = CreatePage(userRole: "Customer", customerId: 42, _repo.Object);

        var result = await page.OnGetAsync(CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(PageResult));
    }

    [TestMethod]
    public async Task OnGet_Forwards_CustomerId_And_Page_To_Repository()
    {
        var page = CreatePage(userRole: "Customer", customerId: 42, _repo.Object);
        page.CurrentPage = 2;

        await page.OnGetAsync(CancellationToken.None);

        _repo.Verify(r => r.GetPagedByCustomerAsync(
            42,
            It.IsAny<QuotationStatus?>(),
            2,
            CustomerQuotationsModel.PageSize,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task OnGet_Coerces_Page_Below_One_To_One()
    {
        var page = CreatePage(userRole: "Customer", customerId: 42, _repo.Object);
        page.CurrentPage = 0;

        await page.OnGetAsync(CancellationToken.None);

        Assert.AreEqual(1, page.CurrentPage);
        _repo.Verify(r => r.GetPagedByCustomerAsync(
            42,
            It.IsAny<QuotationStatus?>(),
            1,
            CustomerQuotationsModel.PageSize,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task OnGet_Filter_All_Sends_Null_Status_To_Repo()
    {
        var page = CreatePage(userRole: "Customer", customerId: 42, _repo.Object);
        page.StatusFilter = "all";

        await page.OnGetAsync(CancellationToken.None);

        _repo.Verify(r => r.GetPagedByCustomerAsync(
            42,
            (QuotationStatus?)null,
            It.IsAny<int>(),
            It.IsAny<int>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task OnGet_Filter_Pending_Maps_To_Pending_Status()
    {
        var page = CreatePage(userRole: "Customer", customerId: 42, _repo.Object);
        page.StatusFilter = "pending";

        await page.OnGetAsync(CancellationToken.None);

        _repo.Verify(r => r.GetPagedByCustomerAsync(
            42,
            QuotationStatus.Pending,
            It.IsAny<int>(),
            It.IsAny<int>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task OnGet_Filter_Accepted_Maps_To_Accepted_Status()
    {
        var page = CreatePage(userRole: "Customer", customerId: 42, _repo.Object);
        page.StatusFilter = "accepted";

        await page.OnGetAsync(CancellationToken.None);

        _repo.Verify(r => r.GetPagedByCustomerAsync(
            42,
            QuotationStatus.Accepted,
            It.IsAny<int>(),
            It.IsAny<int>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task OnGet_Filter_Rejected_Maps_To_Rejected_Status()
    {
        var page = CreatePage(userRole: "Customer", customerId: 42, _repo.Object);
        page.StatusFilter = "rejected";

        await page.OnGetAsync(CancellationToken.None);

        _repo.Verify(r => r.GetPagedByCustomerAsync(
            42,
            QuotationStatus.Rejected,
            It.IsAny<int>(),
            It.IsAny<int>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task OnGet_Filter_Unknown_Falls_Back_To_All()
    {
        var page = CreatePage(userRole: "Customer", customerId: 42, _repo.Object);
        page.StatusFilter = "garbage";

        await page.OnGetAsync(CancellationToken.None);

        _repo.Verify(r => r.GetPagedByCustomerAsync(
            42,
            (QuotationStatus?)null,
            It.IsAny<int>(),
            It.IsAny<int>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task OnGet_Empty_StatusFilter_Normalises_To_All()
    {
        var page = CreatePage(userRole: "Customer", customerId: 42, _repo.Object);
        page.StatusFilter = "   ";

        await page.OnGetAsync(CancellationToken.None);

        Assert.AreEqual("all", page.StatusFilter);
    }

    [TestMethod]
    public async Task OnGet_Trims_And_Lowercases_StatusFilter()
    {
        var page = CreatePage(userRole: "Customer", customerId: 42, _repo.Object);
        page.StatusFilter = "  ACCEPTED  ";

        await page.OnGetAsync(CancellationToken.None);

        Assert.AreEqual("accepted", page.StatusFilter);
    }

    [TestMethod]
    public async Task OnGet_Exposes_Items_And_TotalCount_From_Repo()
    {
        var customer = new Customer { Id = 42, FirstName = "Cara", FamilyName = "Lee", Email = "c@example.com", PhoneNumber = "1", Address = "x", PasswordHash = "h", CompanyName = "Co" };
        var sample = new List<Quotation>
        {
            new() { Id = 1, QuotationNumber = "QN-1", CustomerId = customer.Id, Customer = customer, DateIssued = new DateTime(2026, 1, 2), Status = QuotationStatus.Pending },
            new() { Id = 2, QuotationNumber = "QN-2", CustomerId = customer.Id, Customer = customer, DateIssued = new DateTime(2026, 1, 3), Status = QuotationStatus.Accepted }
        };
        _repo.Setup(r => r.GetPagedByCustomerAsync(
                42,
                It.IsAny<QuotationStatus?>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<Quotation>)sample, 23));

        var page = CreatePage(userRole: "Customer", customerId: 42, _repo.Object);

        await page.OnGetAsync(CancellationToken.None);

        Assert.AreEqual(2, page.Items.Count);
        Assert.AreEqual(23, page.TotalCount);
        Assert.AreEqual(3, page.TotalPages);
    }

    [TestMethod]
    public async Task OnGet_Coerces_CurrentPage_Above_TotalPages_Back_To_TotalPages()
    {
        _repo.Setup(r => r.GetPagedByCustomerAsync(
                42,
                It.IsAny<QuotationStatus?>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<Quotation>)Array.Empty<Quotation>(), 15));

        var page = CreatePage(userRole: "Customer", customerId: 42, _repo.Object);
        page.CurrentPage = 99;

        await page.OnGetAsync(CancellationToken.None);

        Assert.AreEqual(2, page.CurrentPage);
        _repo.Verify(r => r.GetPagedByCustomerAsync(
            42,
            It.IsAny<QuotationStatus?>(),
            2,
            It.IsAny<int>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public void GetStatusLabel_Returns_Human_Readable_Strings()
    {
        Assert.AreEqual("Pending", CustomerQuotationsModel.GetStatusLabel(QuotationStatus.Pending));
        Assert.AreEqual("Accepted", CustomerQuotationsModel.GetStatusLabel(QuotationStatus.Accepted));
        Assert.AreEqual("Rejected", CustomerQuotationsModel.GetStatusLabel(QuotationStatus.Rejected));
        Assert.AreEqual("Draft", CustomerQuotationsModel.GetStatusLabel(QuotationStatus.Draft));
    }

    [TestMethod]
    public void GetStatusCssClass_Returns_Css_Tokens()
    {
        Assert.AreEqual("pending", CustomerQuotationsModel.GetStatusCssClass(QuotationStatus.Pending));
        Assert.AreEqual("accepted", CustomerQuotationsModel.GetStatusCssClass(QuotationStatus.Accepted));
        Assert.AreEqual("rejected", CustomerQuotationsModel.GetStatusCssClass(QuotationStatus.Rejected));
        Assert.AreEqual("not-submitted", CustomerQuotationsModel.GetStatusCssClass(QuotationStatus.Draft));
    }
}
