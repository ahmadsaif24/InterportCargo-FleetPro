using InterportCargo.BusinessLogic.Entities;
using InterportCargo.DataAccess.Interfaces;
using InterportCargo.Pages;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Moq;

namespace InterportCargoTest;

[TestClass]
public sealed class CustomerQuotationDetailPageModelTests
{
    private const int CustomerId = 42;
    private const int OtherCustomerId = 99;
    private const int QuotationId = 7;

    private Mock<IQuotationRepository> _repo = null!;

    [TestInitialize]
    public void Initialize()
    {
        _repo = new Mock<IQuotationRepository>();
    }

    private static CustomerQuotationDetailModel CreatePage(string? userRole, int? customerId, IQuotationRepository repo)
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

        var tempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());

        return new CustomerQuotationDetailModel(repo)
        {
            PageContext = pageContext,
            TempData = tempData
        };
    }

    private static Quotation BuildQuotation(QuotationStatus status, int customerId = CustomerId, string? responseMessage = null)
    {
        var customer = new Customer
        {
            Id = customerId,
            FirstName = "Cara", FamilyName = "Lee", Email = "c@example.com", PhoneNumber = "1",
            Address = "x", PasswordHash = "h", CompanyName = "Co"
        };
        return new Quotation
        {
            Id = QuotationId,
            QuotationNumber = "QN-TEST-1",
            CustomerId = customerId,
            Customer = customer,
            DateIssued = new DateTime(2026, 5, 30),
            Status = status,
            CustomerResponseMessage = responseMessage
        };
    }

    // ----- OnGetAsync -----

    [TestMethod]
    public async Task OnGet_Redirects_To_CustomerLogin_When_No_Session()
    {
        var page = CreatePage(userRole: null, customerId: null, _repo.Object);

        var result = await page.OnGetAsync(QuotationId, CancellationToken.None);

        var redirect = result as RedirectToPageResult;
        Assert.IsNotNull(redirect);
        Assert.AreEqual("/CustomerLogin", redirect!.PageName);
    }

    [TestMethod]
    public async Task OnGet_Redirects_To_CustomerLogin_When_Role_Is_Not_Customer()
    {
        var page = CreatePage(userRole: "Quotation Officer", customerId: CustomerId, _repo.Object);

        var result = await page.OnGetAsync(QuotationId, CancellationToken.None);

        var redirect = result as RedirectToPageResult;
        Assert.IsNotNull(redirect);
        Assert.AreEqual("/CustomerLogin", redirect!.PageName);
    }

    [TestMethod]
    public async Task OnGet_Redirects_To_CustomerLogin_When_CustomerId_Missing()
    {
        var page = CreatePage(userRole: "Customer", customerId: null, _repo.Object);

        var result = await page.OnGetAsync(QuotationId, CancellationToken.None);

        var redirect = result as RedirectToPageResult;
        Assert.IsNotNull(redirect);
        Assert.AreEqual("/CustomerLogin", redirect!.PageName);
    }

    [TestMethod]
    public async Task OnGet_Returns_NotFound_When_Quotation_Does_Not_Belong_To_Customer()
    {
        _repo.Setup(r => r.GetByIdForCustomerAsync(QuotationId, CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Quotation?)null);
        var page = CreatePage(userRole: "Customer", customerId: CustomerId, _repo.Object);

        var result = await page.OnGetAsync(QuotationId, CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(NotFoundResult));
    }

    [TestMethod]
    public async Task OnGet_Returns_NotFound_When_Quotation_Is_Draft()
    {
        _repo.Setup(r => r.GetByIdForCustomerAsync(QuotationId, CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(BuildQuotation(QuotationStatus.Draft));
        var page = CreatePage(userRole: "Customer", customerId: CustomerId, _repo.Object);

        var result = await page.OnGetAsync(QuotationId, CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(NotFoundResult));
    }

    [TestMethod]
    public async Task OnGet_Returns_Page_For_Pending_Quotation_And_Exposes_Model()
    {
        var quotation = BuildQuotation(QuotationStatus.Pending);
        _repo.Setup(r => r.GetByIdForCustomerAsync(QuotationId, CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(quotation);
        var page = CreatePage(userRole: "Customer", customerId: CustomerId, _repo.Object);

        var result = await page.OnGetAsync(QuotationId, CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(PageResult));
        Assert.AreSame(quotation, page.Quotation);
    }

    [TestMethod]
    public async Task OnGet_Prefills_ResponseMessage_From_Existing_CustomerResponseMessage()
    {
        var quotation = BuildQuotation(QuotationStatus.Rejected, responseMessage: "Too expensive");
        _repo.Setup(r => r.GetByIdForCustomerAsync(QuotationId, CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(quotation);
        var page = CreatePage(userRole: "Customer", customerId: CustomerId, _repo.Object);

        await page.OnGetAsync(QuotationId, CancellationToken.None);

        Assert.AreEqual("Too expensive", page.ResponseMessage);
    }

    // ----- OnPostAcceptAsync -----

    [TestMethod]
    public async Task OnPostAccept_Redirects_To_CustomerLogin_When_Not_Customer()
    {
        var page = CreatePage(userRole: null, customerId: null, _repo.Object);

        var result = await page.OnPostAcceptAsync(QuotationId, CancellationToken.None);

        var redirect = result as RedirectToPageResult;
        Assert.IsNotNull(redirect);
        Assert.AreEqual("/CustomerLogin", redirect!.PageName);
        _repo.Verify(r => r.UpdateAsync(It.IsAny<Quotation>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task OnPostAccept_Returns_NotFound_When_Quotation_Missing()
    {
        _repo.Setup(r => r.GetByIdForCustomerAsync(QuotationId, CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Quotation?)null);
        var page = CreatePage(userRole: "Customer", customerId: CustomerId, _repo.Object);

        var result = await page.OnPostAcceptAsync(QuotationId, CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(NotFoundResult));
        _repo.Verify(r => r.UpdateAsync(It.IsAny<Quotation>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task OnPostAccept_Returns_NotFound_When_Quotation_Is_Draft()
    {
        _repo.Setup(r => r.GetByIdForCustomerAsync(QuotationId, CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(BuildQuotation(QuotationStatus.Draft));
        var page = CreatePage(userRole: "Customer", customerId: CustomerId, _repo.Object);

        var result = await page.OnPostAcceptAsync(QuotationId, CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(NotFoundResult));
        _repo.Verify(r => r.UpdateAsync(It.IsAny<Quotation>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task OnPostAccept_Does_Not_Write_When_Status_Already_Accepted()
    {
        var quotation = BuildQuotation(QuotationStatus.Accepted);
        _repo.Setup(r => r.GetByIdForCustomerAsync(QuotationId, CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(quotation);
        var page = CreatePage(userRole: "Customer", customerId: CustomerId, _repo.Object);

        var result = await page.OnPostAcceptAsync(QuotationId, CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(PageResult));
        _repo.Verify(r => r.UpdateAsync(It.IsAny<Quotation>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.AreEqual(QuotationStatus.Accepted, quotation.Status); // unchanged
    }

    [TestMethod]
    public async Task OnPostAccept_Sets_Status_And_Persists_When_Pending()
    {
        var quotation = BuildQuotation(QuotationStatus.Pending);
        _repo.Setup(r => r.GetByIdForCustomerAsync(QuotationId, CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(quotation);
        var page = CreatePage(userRole: "Customer", customerId: CustomerId, _repo.Object);
        page.ResponseMessage = "Looks good";

        var result = await page.OnPostAcceptAsync(QuotationId, CancellationToken.None);

        Assert.AreEqual(QuotationStatus.Accepted, quotation.Status);
        Assert.AreEqual("Looks good", quotation.CustomerResponseMessage);
        Assert.IsNotNull(quotation.RespondedAt);
        _repo.Verify(r => r.UpdateAsync(quotation, It.IsAny<CancellationToken>()), Times.Once);

        var redirect = result as RedirectToPageResult;
        Assert.IsNotNull(redirect);
        Assert.IsNull(redirect!.PageName); // redirect-to-self
        Assert.AreEqual(QuotationId, redirect.RouteValues!["id"]);
    }

    [TestMethod]
    public async Task OnPostAccept_Trims_ResponseMessage()
    {
        var quotation = BuildQuotation(QuotationStatus.Pending);
        _repo.Setup(r => r.GetByIdForCustomerAsync(QuotationId, CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(quotation);
        var page = CreatePage(userRole: "Customer", customerId: CustomerId, _repo.Object);
        page.ResponseMessage = "  thanks  ";

        await page.OnPostAcceptAsync(QuotationId, CancellationToken.None);

        Assert.AreEqual("thanks", quotation.CustomerResponseMessage);
    }

    [TestMethod]
    public async Task OnPostAccept_Stores_Null_When_ResponseMessage_Blank()
    {
        var quotation = BuildQuotation(QuotationStatus.Pending);
        _repo.Setup(r => r.GetByIdForCustomerAsync(QuotationId, CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(quotation);
        var page = CreatePage(userRole: "Customer", customerId: CustomerId, _repo.Object);
        page.ResponseMessage = "   ";

        await page.OnPostAcceptAsync(QuotationId, CancellationToken.None);

        Assert.IsNull(quotation.CustomerResponseMessage);
    }

    [TestMethod]
    public async Task OnPostAccept_Sets_TempData_Success_Message()
    {
        var quotation = BuildQuotation(QuotationStatus.Pending);
        _repo.Setup(r => r.GetByIdForCustomerAsync(QuotationId, CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(quotation);
        var page = CreatePage(userRole: "Customer", customerId: CustomerId, _repo.Object);

        await page.OnPostAcceptAsync(QuotationId, CancellationToken.None);

        var success = page.TempData["SuccessMessage"] as string;
        Assert.IsNotNull(success);
        StringAssert.Contains(success, "QN-TEST-1");
        StringAssert.Contains(success, "accepted");
    }

    // ----- OnPostRejectAsync -----

    [TestMethod]
    public async Task OnPostReject_Redirects_To_CustomerLogin_When_Not_Customer()
    {
        var page = CreatePage(userRole: null, customerId: null, _repo.Object);
        page.ResponseMessage = "no";

        var result = await page.OnPostRejectAsync(QuotationId, CancellationToken.None);

        var redirect = result as RedirectToPageResult;
        Assert.IsNotNull(redirect);
        Assert.AreEqual("/CustomerLogin", redirect!.PageName);
        _repo.Verify(r => r.UpdateAsync(It.IsAny<Quotation>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task OnPostReject_Returns_NotFound_When_Quotation_Missing()
    {
        _repo.Setup(r => r.GetByIdForCustomerAsync(QuotationId, CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Quotation?)null);
        var page = CreatePage(userRole: "Customer", customerId: CustomerId, _repo.Object);
        page.ResponseMessage = "no";

        var result = await page.OnPostRejectAsync(QuotationId, CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(NotFoundResult));
    }

    [TestMethod]
    public async Task OnPostReject_Returns_NotFound_When_Quotation_Is_Draft()
    {
        _repo.Setup(r => r.GetByIdForCustomerAsync(QuotationId, CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(BuildQuotation(QuotationStatus.Draft));
        var page = CreatePage(userRole: "Customer", customerId: CustomerId, _repo.Object);
        page.ResponseMessage = "no";

        var result = await page.OnPostRejectAsync(QuotationId, CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(NotFoundResult));
    }

    [TestMethod]
    public async Task OnPostReject_Does_Not_Write_When_Status_Already_Rejected()
    {
        var quotation = BuildQuotation(QuotationStatus.Rejected);
        _repo.Setup(r => r.GetByIdForCustomerAsync(QuotationId, CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(quotation);
        var page = CreatePage(userRole: "Customer", customerId: CustomerId, _repo.Object);
        page.ResponseMessage = "still no";

        var result = await page.OnPostRejectAsync(QuotationId, CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(PageResult));
        _repo.Verify(r => r.UpdateAsync(It.IsAny<Quotation>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task OnPostReject_Adds_ModelState_Error_When_Message_Blank()
    {
        var quotation = BuildQuotation(QuotationStatus.Pending);
        _repo.Setup(r => r.GetByIdForCustomerAsync(QuotationId, CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(quotation);
        var page = CreatePage(userRole: "Customer", customerId: CustomerId, _repo.Object);
        page.ResponseMessage = "   ";

        var result = await page.OnPostRejectAsync(QuotationId, CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(PageResult));
        Assert.IsFalse(page.ModelState.IsValid);
        Assert.IsTrue(page.ModelState.ContainsKey(nameof(CustomerQuotationDetailModel.ResponseMessage)));
        _repo.Verify(r => r.UpdateAsync(It.IsAny<Quotation>(), It.IsAny<CancellationToken>()), Times.Never);
        Assert.AreEqual(QuotationStatus.Pending, quotation.Status); // unchanged
    }

    [TestMethod]
    public async Task OnPostReject_Adds_ModelState_Error_When_Message_Null()
    {
        var quotation = BuildQuotation(QuotationStatus.Pending);
        _repo.Setup(r => r.GetByIdForCustomerAsync(QuotationId, CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(quotation);
        var page = CreatePage(userRole: "Customer", customerId: CustomerId, _repo.Object);
        page.ResponseMessage = null;

        var result = await page.OnPostRejectAsync(QuotationId, CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(PageResult));
        Assert.IsFalse(page.ModelState.IsValid);
        _repo.Verify(r => r.UpdateAsync(It.IsAny<Quotation>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task OnPostReject_Sets_Status_And_Persists_When_Message_Provided()
    {
        var quotation = BuildQuotation(QuotationStatus.Pending);
        _repo.Setup(r => r.GetByIdForCustomerAsync(QuotationId, CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(quotation);
        var page = CreatePage(userRole: "Customer", customerId: CustomerId, _repo.Object);
        page.ResponseMessage = "  Total too high  ";

        var result = await page.OnPostRejectAsync(QuotationId, CancellationToken.None);

        Assert.AreEqual(QuotationStatus.Rejected, quotation.Status);
        Assert.AreEqual("Total too high", quotation.CustomerResponseMessage);
        Assert.IsNotNull(quotation.RespondedAt);
        _repo.Verify(r => r.UpdateAsync(quotation, It.IsAny<CancellationToken>()), Times.Once);

        var redirect = result as RedirectToPageResult;
        Assert.IsNotNull(redirect);
        Assert.AreEqual("/CustomerQuotations", redirect!.PageName);
    }

    [TestMethod]
    public async Task OnPostReject_Sets_TempData_Success_Message()
    {
        var quotation = BuildQuotation(QuotationStatus.Pending);
        _repo.Setup(r => r.GetByIdForCustomerAsync(QuotationId, CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(quotation);
        var page = CreatePage(userRole: "Customer", customerId: CustomerId, _repo.Object);
        page.ResponseMessage = "No thanks";

        await page.OnPostRejectAsync(QuotationId, CancellationToken.None);

        var success = page.TempData["SuccessMessage"] as string;
        Assert.IsNotNull(success);
        StringAssert.Contains(success, "QN-TEST-1");
        StringAssert.Contains(success, "rejected");
    }

    [TestMethod]
    public async Task OnPostReject_Repository_Lookup_Is_Scoped_To_Session_Customer()
    {
        var quotation = BuildQuotation(QuotationStatus.Pending);
        _repo.Setup(r => r.GetByIdForCustomerAsync(QuotationId, CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(quotation);
        var page = CreatePage(userRole: "Customer", customerId: CustomerId, _repo.Object);
        page.ResponseMessage = "no";

        await page.OnPostRejectAsync(QuotationId, CancellationToken.None);

        _repo.Verify(r => r.GetByIdForCustomerAsync(QuotationId, CustomerId, It.IsAny<CancellationToken>()), Times.Once);
        _repo.Verify(r => r.GetByIdForCustomerAsync(QuotationId, OtherCustomerId, It.IsAny<CancellationToken>()), Times.Never);
    }
}
