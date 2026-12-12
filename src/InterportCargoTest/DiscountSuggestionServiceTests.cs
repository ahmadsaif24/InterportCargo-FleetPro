using InterportCargo.BusinessLogic.Entities;
using InterportCargo.BusinessLogic.Services;

namespace InterportCargoTest
{
    [TestClass]
    public class DiscountSuggestionServiceTests
    {
        private static QuotationRequest CreateRequest(
            int numberOfContainers,
            bool requiresQuarantine,
            bool requiresFumigation)
        {
            return new QuotationRequest
            {
                RequestID = "QR-DISCOUNT-001",
                CustomerId = 1003,
                SourceLocation = "Brisbane, QLD",
                DestinationLocation = "Port of Brisbane",
                NumberOfContainers = numberOfContainers,
                PackageNature = "Heavy freight",
                RequiresQuarantine = requiresQuarantine,
                RequiresFumigation = requiresFumigation
            };
        }

        private static Quotation CreateQuotation(QuotationRequest request)
        {
            return new Quotation
            {
                Id = 20,
                QuotationNumber = "QN-DISCOUNT-001",
                CustomerId = request.CustomerId,
                QuotationRequest = request,
                Subtotal = 1500m,
                AdditionalChargesTotal = 500m,
                Status = QuotationStatus.Draft
            };
        }

        [TestMethod]
        public void GetEligibleDiscountRate_WhenMoreThanFiveContainersAndQuarantineOnly_ReturnsTwoPointFivePercent()
        {
            // Arrange
            var request = CreateRequest(
                numberOfContainers: 6,
                requiresQuarantine: true,
                requiresFumigation: false);

            // Act
            var rate = DiscountSuggestionService.GetEligibleDiscountRate(request);

            // Assert
            Assert.AreEqual(0.025m, rate);
        }

        [TestMethod]
        public void GetEligibleDiscountRate_WhenMoreThanFiveContainersAndFumigationOnly_ReturnsTwoPointFivePercent()
        {
            // Arrange
            var request = CreateRequest(
                numberOfContainers: 6,
                requiresQuarantine: false,
                requiresFumigation: true);

            // Act
            var rate = DiscountSuggestionService.GetEligibleDiscountRate(request);

            // Assert
            Assert.AreEqual(0.025m, rate);
        }

        [TestMethod]
        public void GetEligibleDiscountRate_WhenMoreThanFiveContainersAndBothRequirements_ReturnsFivePercent()
        {
            // Arrange
            var request = CreateRequest(
                numberOfContainers: 6,
                requiresQuarantine: true,
                requiresFumigation: true);

            // Act
            var rate = DiscountSuggestionService.GetEligibleDiscountRate(request);

            // Assert
            Assert.AreEqual(0.05m, rate);
        }

        [TestMethod]
        public void GetEligibleDiscountRate_WhenMoreThanTenContainersAndBothRequirements_ReturnsTenPercent()
        {
            // Arrange
            var request = CreateRequest(
                numberOfContainers: 11,
                requiresQuarantine: true,
                requiresFumigation: true);

            // Act
            var rate = DiscountSuggestionService.GetEligibleDiscountRate(request);

            // Assert
            Assert.AreEqual(0.10m, rate);
        }

        [TestMethod]
        public void GetEligibleDiscountRate_WhenExactlyFiveContainersAndBothRequirements_ReturnsZero()
        {
            // Arrange
            var request = CreateRequest(
                numberOfContainers: 5,
                requiresQuarantine: true,
                requiresFumigation: true);

            // Act
            var rate = DiscountSuggestionService.GetEligibleDiscountRate(request);

            // Assert
            Assert.AreEqual(0m, rate);
        }

        [TestMethod]
        public void GetEligibleDiscountRate_WhenMoreThanTenContainersAndQuarantineOnly_ReturnsTwoPointFivePercent()
        {
            // Arrange
            var request = CreateRequest(
                numberOfContainers: 11,
                requiresQuarantine: true,
                requiresFumigation: false);

            // Act
            var rate = DiscountSuggestionService.GetEligibleDiscountRate(request);

            // Assert
            Assert.AreEqual(0.025m, rate);
        }

        [TestMethod]
        public async Task GetSuggestionsAsync_WhenQuotationIsEligible_ReturnsQuantityDiscountSuggestion()
        {
            // Arrange
            var request = CreateRequest(
                numberOfContainers: 11,
                requiresQuarantine: true,
                requiresFumigation: true);
            var quotation = CreateQuotation(request);
            var service = new DiscountSuggestionService();

            // Act
            var suggestions = await service.GetSuggestionsAsync(quotation);

            // Assert
            Assert.AreEqual(1, suggestions.Count);
            Assert.AreEqual("Quantity Discount", suggestions[0].Description);
            Assert.AreEqual(0.10m, suggestions[0].Percentage);
            Assert.AreEqual(200m, suggestions[0].Amount);
            StringAssert.Contains(suggestions[0].Reason, "11 containers");
        }

        [TestMethod]
        public async Task GetSuggestionsAsync_WhenQuotationHasNoLinkedRequest_ReturnsNoSuggestions()
        {
            // Arrange
            var quotation = new Quotation
            {
                Id = 21,
                QuotationNumber = "QN-DISCOUNT-002",
                CustomerId = 1003,
                Subtotal = 1500m,
                AdditionalChargesTotal = 500m,
                Status = QuotationStatus.Draft
            };
            var service = new DiscountSuggestionService();

            // Act
            var suggestions = await service.GetSuggestionsAsync(quotation);

            // Assert
            Assert.AreEqual(0, suggestions.Count);
        }
    }
}
