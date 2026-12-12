using InterportCargo.BusinessLogic.Entities;
using InterportCargo.DataAccess.Data;
using InterportCargo.DataAccess.Interfaces;
using InterportCargo.Pages;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace InterportCargoTest
{
    [TestClass]
    public class NewQuotationRequestTests
    {
        private static InterportCargoDbContext CreateDbContext(string databaseName)
        {
            var options = new DbContextOptionsBuilder<InterportCargoDbContext>()
                .UseInMemoryDatabase(databaseName)
                .Options;

            return new InterportCargoDbContext(options);
        }

        private static Customer SeedCustomer(InterportCargoDbContext context)
        {
            var customer = new Customer
            {
                Id = 1003,
                FirstName = "Sam",
                FamilyName = "White",
                Email = "sam@example.com",
                PhoneNumber = "0491570003",
                CompanyName = "ABC Logistics",
                Address = "Brisbane, QLD",
                PasswordHash = "test-password-hash"
            };

            context.Customers.Add(customer);
            context.SaveChanges();

            return customer;
        }

        private static NewQuotationRequestModel CreatePageModel(
            InterportCargoDbContext context,
            IQuotationRequestRepository repository,
            int customerId)
        {
            var httpContext = new DefaultHttpContext();
            httpContext.Session = new TestSession();
            httpContext.Session.SetString("UserRole", "Customer");
            httpContext.Session.SetInt32("CustomerId", customerId);

            var pageModel = new NewQuotationRequestModel(context, repository)
            {
                PageContext = new PageContext
                {
                    HttpContext = httpContext
                },
                TempData = new TempDataDictionary(
                    httpContext,
                    Mock.Of<ITempDataProvider>())
            };

            return pageModel;
        }

        private static NewQuotationRequestModel.QuotationRequestInput ValidInput()
        {
            return new NewQuotationRequestModel.QuotationRequestInput
            {
                SourceLocation = "Brisbane, QLD",
                DestinationLocation = "Port of Brisbane",
                NumberOfContainers = 3,
                PackageNature = "Heavy freight",
                IsExport = true,
                RequiresPacking = true,
                RequiresQuarantine = true,
                RequiresFumigation = false,
                SpecialRequirements = "Fragile item"
            };
        }

        [TestMethod]
        public async Task OnPostSaveDraftAsync_WhenCustomerIsLoggedIn_AddsDraftQuotationRequest()
        {
            // Arrange
            using var context = CreateDbContext(nameof(OnPostSaveDraftAsync_WhenCustomerIsLoggedIn_AddsDraftQuotationRequest));
            var customer = SeedCustomer(context);

            QuotationRequest? savedRequest = null;

            var repositoryMock = new Mock<IQuotationRequestRepository>();

            repositoryMock
                .Setup(r => r.AddAsync(It.IsAny<QuotationRequest>(), It.IsAny<CancellationToken>()))
                .Callback<QuotationRequest, CancellationToken>((request, _) => savedRequest = request)
                .Returns(Task.CompletedTask);

            var pageModel = CreatePageModel(context, repositoryMock.Object, customer.Id);
            pageModel.Input = ValidInput();

            // Act
            var result = await pageModel.OnPostSaveDraftAsync(CancellationToken.None);

            // Assert
            Assert.IsInstanceOfType(result, typeof(RedirectToPageResult));

            var redirect = (RedirectToPageResult)result;
            Assert.AreEqual("/QuotationRequests", redirect.PageName);

            repositoryMock.Verify(
                r => r.AddAsync(It.IsAny<QuotationRequest>(), It.IsAny<CancellationToken>()),
                Times.Once);

            repositoryMock.Verify(
                r => r.UpdateAsync(It.IsAny<QuotationRequest>(), It.IsAny<CancellationToken>()),
                Times.Never);

            Assert.IsNotNull(savedRequest);
            Assert.AreEqual(customer.Id, savedRequest.CustomerId);
            Assert.AreEqual(QuotationRequestStatus.NotSubmitted, savedRequest.Status);
            Assert.AreEqual("Brisbane, QLD", savedRequest.SourceLocation);
            Assert.AreEqual("Port of Brisbane", savedRequest.DestinationLocation);
            Assert.AreEqual(3, savedRequest.NumberOfContainers);
            Assert.AreEqual("Heavy freight", savedRequest.PackageNature);
            Assert.IsTrue(savedRequest.IsExport);
            Assert.IsTrue(savedRequest.RequiresPacking);
            Assert.IsTrue(savedRequest.RequiresQuarantine);
            Assert.AreEqual("Fragile item", savedRequest.SpecialRequirements);
            Assert.AreEqual("Quotation request draft saved successfully.", pageModel.TempData["SuccessMessage"]);
        }

        [TestMethod]
        public async Task OnPostSubmitAsync_WhenInputIsValid_AddsSubmittedQuotationRequest()
        {
            // Arrange
            using var context = CreateDbContext(nameof(OnPostSubmitAsync_WhenInputIsValid_AddsSubmittedQuotationRequest));
            var customer = SeedCustomer(context);

            QuotationRequest? savedRequest = null;

            var repositoryMock = new Mock<IQuotationRequestRepository>();

            repositoryMock
                .Setup(r => r.AddAsync(It.IsAny<QuotationRequest>(), It.IsAny<CancellationToken>()))
                .Callback<QuotationRequest, CancellationToken>((request, _) => savedRequest = request)
                .Returns(Task.CompletedTask);

            var pageModel = CreatePageModel(context, repositoryMock.Object, customer.Id);
            pageModel.Input = ValidInput();

            // Act
            var result = await pageModel.OnPostSubmitAsync(CancellationToken.None);

            // Assert
            Assert.IsInstanceOfType(result, typeof(RedirectToPageResult));

            var redirect = (RedirectToPageResult)result;
            Assert.AreEqual("/QuotationRequests", redirect.PageName);

            repositoryMock.Verify(
                r => r.AddAsync(It.IsAny<QuotationRequest>(), It.IsAny<CancellationToken>()),
                Times.Once);

            Assert.IsNotNull(savedRequest);
            Assert.AreEqual(customer.Id, savedRequest.CustomerId);
            Assert.AreEqual(QuotationRequestStatus.PendingApproval, savedRequest.Status);
            Assert.AreEqual("Brisbane, QLD", savedRequest.SourceLocation);
            Assert.AreEqual("Port of Brisbane", savedRequest.DestinationLocation);
            Assert.AreEqual(3, savedRequest.NumberOfContainers);
            Assert.AreEqual("Heavy freight", savedRequest.PackageNature);
            Assert.IsTrue(savedRequest.IsExport);
            Assert.IsTrue(savedRequest.RequiresPacking);
            Assert.IsTrue(savedRequest.RequiresQuarantine);
            Assert.AreEqual("Quotation request submitted successfully.", pageModel.TempData["SuccessMessage"]);
        }

        [TestMethod]
        public async Task OnPostSubmitAsync_WhenEditingDraft_UpdatesExistingQuotationRequest()
        {
            // Arrange
            using var context = CreateDbContext(nameof(OnPostSubmitAsync_WhenEditingDraft_UpdatesExistingQuotationRequest));
            var customer = SeedCustomer(context);

            var existingDraft = new QuotationRequest
            {
                Id = 10,
                RequestID = "QR1003001",
                CustomerId = customer.Id,
                Status = QuotationRequestStatus.NotSubmitted,
                SourceLocation = "Old Source",
                DestinationLocation = "Old Destination",
                NumberOfContainers = 1,
                PackageNature = "Old Package",
                CreatedAt = DateTime.Now.AddDays(-1)
            };

            QuotationRequest? updatedRequest = null;

            var repositoryMock = new Mock<IQuotationRequestRepository>();

            repositoryMock
                .Setup(r => r.GetByIdForCustomerAsync(
                    existingDraft.Id,
                    customer.Id,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(existingDraft);

            repositoryMock
                .Setup(r => r.UpdateAsync(It.IsAny<QuotationRequest>(), It.IsAny<CancellationToken>()))
                .Callback<QuotationRequest, CancellationToken>((request, _) => updatedRequest = request)
                .Returns(Task.CompletedTask);

            var pageModel = CreatePageModel(context, repositoryMock.Object, customer.Id);
            pageModel.Id = existingDraft.Id;
            pageModel.Mode = "edit";
            pageModel.Input = ValidInput();

            // Act
            var result = await pageModel.OnPostSubmitAsync(CancellationToken.None);

            // Assert
            Assert.IsInstanceOfType(result, typeof(RedirectToPageResult));

            repositoryMock.Verify(
                r => r.UpdateAsync(It.IsAny<QuotationRequest>(), It.IsAny<CancellationToken>()),
                Times.Once);

            repositoryMock.Verify(
                r => r.AddAsync(It.IsAny<QuotationRequest>(), It.IsAny<CancellationToken>()),
                Times.Never);

            Assert.IsNotNull(updatedRequest);
            Assert.AreEqual(existingDraft.Id, updatedRequest.Id);
            Assert.AreEqual("QR1003001", updatedRequest.RequestID);
            Assert.AreEqual(customer.Id, updatedRequest.CustomerId);
            Assert.AreEqual(QuotationRequestStatus.PendingApproval, updatedRequest.Status);
            Assert.AreEqual("Brisbane, QLD", updatedRequest.SourceLocation);
            Assert.AreEqual("Port of Brisbane", updatedRequest.DestinationLocation);
            Assert.AreEqual(3, updatedRequest.NumberOfContainers);
            Assert.AreEqual("Heavy freight", updatedRequest.PackageNature);
        }

        [TestMethod]
        public async Task OnPostSubmitAsync_WhenExistingRequestIsAlreadySubmitted_DoesNotUpdateRequest()
        {
            // Arrange
            using var context = CreateDbContext(nameof(OnPostSubmitAsync_WhenExistingRequestIsAlreadySubmitted_DoesNotUpdateRequest));
            var customer = SeedCustomer(context);

            var submittedRequest = new QuotationRequest
            {
                Id = 20,
                RequestID = "QR1003002",
                CustomerId = customer.Id,
                Status = QuotationRequestStatus.PendingApproval,
                SourceLocation = "Brisbane",
                DestinationLocation = "Sydney",
                NumberOfContainers = 2,
                PackageNature = "General cargo",
                CreatedAt = DateTime.Now.AddDays(-2)
            };

            var repositoryMock = new Mock<IQuotationRequestRepository>();

            repositoryMock
                .Setup(r => r.GetByIdForCustomerAsync(
                    submittedRequest.Id,
                    customer.Id,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(submittedRequest);

            var pageModel = CreatePageModel(context, repositoryMock.Object, customer.Id);
            pageModel.Id = submittedRequest.Id;
            pageModel.Mode = "edit";
            pageModel.Input = ValidInput();

            // Act
            var result = await pageModel.OnPostSubmitAsync(CancellationToken.None);

            // Assert
            Assert.IsInstanceOfType(result, typeof(RedirectToPageResult));

            var redirect = (RedirectToPageResult)result;
            Assert.AreEqual("/QuotationRequests", redirect.PageName);

            repositoryMock.Verify(
                r => r.UpdateAsync(It.IsAny<QuotationRequest>(), It.IsAny<CancellationToken>()),
                Times.Never);

            repositoryMock.Verify(
                r => r.AddAsync(It.IsAny<QuotationRequest>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [TestMethod]
        public async Task OnPostSubmitAsync_WhenCustomerIsNotLoggedIn_RedirectsToCustomerLogin()
        {
            // Arrange
            using var context = CreateDbContext(nameof(OnPostSubmitAsync_WhenCustomerIsNotLoggedIn_RedirectsToCustomerLogin));

            var repositoryMock = new Mock<IQuotationRequestRepository>();

            var httpContext = new DefaultHttpContext();
            httpContext.Session = new TestSession();

            var pageModel = new NewQuotationRequestModel(context, repositoryMock.Object)
            {
                PageContext = new PageContext
                {
                    HttpContext = httpContext
                },
                TempData = new TempDataDictionary(
                    httpContext,
                    Mock.Of<ITempDataProvider>())
            };

            pageModel.Input = ValidInput();

            // Act
            var result = await pageModel.OnPostSubmitAsync(CancellationToken.None);

            // Assert
            Assert.IsInstanceOfType(result, typeof(RedirectToPageResult));

            var redirect = (RedirectToPageResult)result;
            Assert.AreEqual("/CustomerLogin", redirect.PageName);

            repositoryMock.Verify(
                r => r.AddAsync(It.IsAny<QuotationRequest>(), It.IsAny<CancellationToken>()),
                Times.Never);

            repositoryMock.Verify(
                r => r.UpdateAsync(It.IsAny<QuotationRequest>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }
    }
}