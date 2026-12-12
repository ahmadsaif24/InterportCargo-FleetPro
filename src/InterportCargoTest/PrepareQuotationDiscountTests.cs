using InterportCargo.BusinessLogic.Entities;
using InterportCargo.BusinessLogic.Services;
using InterportCargo.DataAccess.Interfaces;
using InterportCargo.Pages;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;

namespace InterportCargoTest
{
    [TestClass]
    public class PrepareQuotationDiscountTests
    {
        private static Quotation CreateDraftQuotation()
        {
            var request = new QuotationRequest
            {
                Id = 11,
                RequestID = "QR1005001",
                CustomerId = 1005,
                SourceLocation = "Brisbane, QLD",
                DestinationLocation = "Melbourne, VIC",
                NumberOfContainers = 6,
                PackageNature = "Heavy freight",
                RequiresQuarantine = true,
                RequiresFumigation = true
            };

            return new Quotation
            {
                Id = 30,
                QuotationNumber = "QN-TEST-001",
                CustomerId = request.CustomerId,
                QuotationRequestId = request.Id,
                QuotationRequest = request,
                DateIssued = DateTime.Now,
                Status = QuotationStatus.Draft,
                LineItems = new List<QuotationLineItem>(),
                AdditionalCharges = new List<QuotationAdditionalCharge>(),
                Discounts = new List<QuotationDiscount>()
            };
        }

        private static PrepareQuotationModel CreatePageModel(
            IQuotationRepository repository)
        {
            var httpContext = new DefaultHttpContext();
            httpContext.Session = new TestSession();
            httpContext.Session.SetString("UserRole", "Quotation Officer");

            return new PrepareQuotationModel(repository, new DiscountSuggestionService())
            {
                PageContext = new PageContext
                {
                    HttpContext = httpContext
                },
                TempData = new TempDataDictionary(
                    httpContext,
                    Mock.Of<ITempDataProvider>())
            };
        }

        [TestMethod]
        public async Task OnPostSaveDraftAsync_WhenDiscountIsSelected_RecalculatesQuotationTotals()
        {
            // Arrange
            var quotation = CreateDraftQuotation();
            Quotation? updatedQuotation = null;

            var repositoryMock = new Mock<IQuotationRepository>();

            repositoryMock
                .Setup(r => r.GetByIdAsync(quotation.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(quotation);

            repositoryMock
                .Setup(r => r.UpdateAsync(It.IsAny<Quotation>(), It.IsAny<CancellationToken>()))
                .Callback<Quotation, CancellationToken>((q, _) => updatedQuotation = q)
                .Returns(Task.CompletedTask);

            var pageModel = CreatePageModel(repositoryMock.Object);
            pageModel.Input = new PrepareQuotationInput
            {
                TwentyFootCount = 6,
                FortyFootCount = 0,
                Discounts = new List<ChargeInput>
                {
                    new()
                    {
                        Description = "Quantity Discount",
                        Amount = 50m
                    }
                }
            };

            // Act
            var result = await pageModel.OnPostSaveDraftAsync(quotation.Id, CancellationToken.None);

            // Assert
            Assert.IsInstanceOfType(result, typeof(RedirectToPageResult));

            repositoryMock.Verify(
                r => r.UpdateAsync(It.IsAny<Quotation>(), It.IsAny<CancellationToken>()),
                Times.Once);

            Assert.IsNotNull(updatedQuotation);
            Assert.AreEqual(6, updatedQuotation.TwentyFootCount);
            Assert.AreEqual(0, updatedQuotation.FortyFootCount);
            Assert.AreEqual(1, updatedQuotation.Discounts.Count);
            Assert.AreEqual("Quantity Discount", updatedQuotation.Discounts.First().Description);
            Assert.AreEqual(50m, updatedQuotation.DiscountTotal);
            Assert.AreEqual(updatedQuotation.Subtotal - 50m, updatedQuotation.Total);
            Assert.AreEqual("Draft saved.", pageModel.TempData["SuccessMessage"]);
        }

        [TestMethod]
        public async Task OnPostSendAsync_WhenContainerAllocationDoesNotMatchRequest_DoesNotUpdateQuotation()
        {
            // Arrange
            var quotation = CreateDraftQuotation();

            var repositoryMock = new Mock<IQuotationRepository>();

            repositoryMock
                .Setup(r => r.GetByIdAsync(quotation.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(quotation);

            var pageModel = CreatePageModel(repositoryMock.Object);
            pageModel.Input = new PrepareQuotationInput
            {
                TwentyFootCount = 5,
                FortyFootCount = 0,
                Discounts = new List<ChargeInput>
                {
                    new()
                    {
                        Description = "Quantity Discount",
                        Amount = 50m
                    }
                }
            };

            // Act
            var result = await pageModel.OnPostSendAsync(quotation.Id, CancellationToken.None);

            // Assert
            Assert.IsInstanceOfType(result, typeof(PageResult));

            repositoryMock.Verify(
                r => r.UpdateAsync(It.IsAny<Quotation>(), It.IsAny<CancellationToken>()),
                Times.Never);

            Assert.IsFalse(pageModel.ModelState.IsValid);
        }
    }
}
