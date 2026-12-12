using System.Net;
using System.Text;
using InterportCargo.Application.Interfaces;
using InterportCargo.Application.Services;
using InterportCargo.Application.Utils;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;

namespace InterportCargoTest;

[TestClass]
public sealed class HrApiEmployeeIdentityServiceTests
{
    private const string HrHost = "https://hr.example.com";
    private const string EmployeesEndpoint = "/api/employees";

    private const string OneEmployeeJson =
        """[{"EmployeeId":42,"FirstName":"Alice","LastName":"Smith","Email":"alice@example.com","JobTitle":"Quotation Officer","DepartmentName":"Quotations"}]""";

    private Mock<HttpMessageHandler> _handler = null!;
    private Mock<IEmployeeKeyGenerator> _generator = null!;
    private Mock<ILogger<HrApiEmployeeIdentityService>> _logger = null!;

    [TestInitialize]
    public void Initialize()
    {
        _handler = new Mock<HttpMessageHandler>();
        _generator = new Mock<IEmployeeKeyGenerator>();
        _logger = new Mock<ILogger<HrApiEmployeeIdentityService>>();
    }

    private static IConfiguration BuildConfig(string? host)
    {
        var data = new Dictionary<string, string?>();
        if (host is not null)
        {
            data["External:HRSystemHost"] = host;
        }

        return new ConfigurationBuilder()
            .AddInMemoryCollection(data)
            .Build();
    }

    private void SetupHttpResponse(string json, HttpStatusCode status = HttpStatusCode.OK)
    {
        _handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = status,
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            });
    }

    private HrApiEmployeeIdentityService CreateService(string? host = HrHost)
    {
        var httpClient = new HttpClient(_handler.Object);
        return new HrApiEmployeeIdentityService(
            httpClient,
            _generator.Object,
            _logger.Object,
            BuildConfig(host));
    }

    [TestMethod]
    public void Constructor_Throws_When_HrSystemHost_Missing()
    {
        Assert.ThrowsException<InvalidOperationException>(() => CreateService(host: null));
    }

    [TestMethod]
    public async Task Authenticate_Returns_Success_When_Email_And_Key_Match()
    {
        SetupHttpResponse(OneEmployeeJson);
        _generator.Setup(g => g.Encode(42, "alice@example.com")).Returns("deadbeef");

        var result = await CreateService().Authenticate("alice@example.com", "deadbeef");

        Assert.IsTrue(result.Success);
        Assert.IsNotNull(result.Employee);
        Assert.IsNull(result.Failure);
    }

    [TestMethod]
    public async Task Authenticate_Calls_Generator_With_Matched_Employee_Id_And_Email()
    {
        SetupHttpResponse(OneEmployeeJson);
        _generator.Setup(g => g.Encode(42, "alice@example.com")).Returns("deadbeef");

        await CreateService().Authenticate("alice@example.com", "deadbeef");

        _generator.Verify(g => g.Encode(42, "alice@example.com"), Times.Once);
    }

    [TestMethod]
    public async Task Authenticate_Hits_Configured_Host_And_Endpoint_With_Get()
    {
        HttpRequestMessage? captured = null;
        _handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>((req, _) => captured = req)
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent("[]", Encoding.UTF8, "application/json"),
            });

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => CreateService().Authenticate("nobody@example.com", "k"));

        Assert.IsNotNull(captured);
        Assert.AreEqual(HttpMethod.Get, captured!.Method);
        Assert.AreEqual($"{HrHost}{EmployeesEndpoint}", captured.RequestUri!.ToString());
    }

    [TestMethod]
    public async Task Authenticate_Throws_UnauthorizedAccess_When_Email_Not_Found()
    {
        SetupHttpResponse(OneEmployeeJson);

        var ex = await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => CreateService().Authenticate("nobody@example.com", "k"));

        StringAssert.Contains(ex.Message, "nobody@example.com");
    }

    [TestMethod]
    public async Task Authenticate_Throws_UnauthorizedAccess_When_Key_Does_Not_Match()
    {
        SetupHttpResponse(OneEmployeeJson);
        _generator.Setup(g => g.Encode(42, "alice@example.com")).Returns("expected");

        var ex = await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => CreateService().Authenticate("alice@example.com", "wrong"));

        StringAssert.Contains(ex.Message, "wrong");
    }

    [TestMethod]
    public async Task Authenticate_Throws_InvalidOperation_When_Body_Is_Null()
    {
        SetupHttpResponse("null");

        var ex = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => CreateService().Authenticate("alice@example.com", "k"));

        StringAssert.Contains(ex.Message, "Failed to fetch");
    }

    [TestMethod]
    public async Task Authenticate_Honours_CancellationToken()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        _handler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Returns<HttpRequestMessage, CancellationToken>((_, ct) =>
            {
                ct.ThrowIfCancellationRequested();
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("[]", Encoding.UTF8, "application/json"),
                });
            });

        await Assert.ThrowsExceptionAsync<TaskCanceledException>(
            () => CreateService().Authenticate("alice@example.com", "k", cts.Token));
    }
}
