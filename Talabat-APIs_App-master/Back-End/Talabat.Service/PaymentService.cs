using Microsoft.Extensions.Configuration;
using Stripe;
using Talabat.Core.Entities.Order_Aggregate;
using Talabat.Core.Entities;
using Talabat.Core.Repositories;
using Talabat.Core.Services;
using Talabat.Core.Specifications.Orders_Specs;
using Talabat.Core;
using Product = Talabat.Core.Entities.Product;

public class PaymentService : IPaymentService
{
    private readonly IConfiguration _configuration;
    private readonly IBasketRepository _basketRepository;
    private readonly IUnitOfWork _unitOfWork;

    public PaymentService(IConfiguration configuration,
                          IBasketRepository basketRepository,
                          IUnitOfWork unitOfWork)
    {
        // Inject configuration, basket repository, and UnitOfWork
        _configuration = configuration;
        _basketRepository = basketRepository;
        _unitOfWork = unitOfWork;

        // Initialize Stripe with the secret key
        StripeConfiguration.ApiKey = _configuration["StripeSettings:Secretkey"];
    }

    public async Task<CustomerBasket?> CreateOrUpdatePaymentIntent(string basketId)
    {
        // Retrieve the current basket from Redis using the basket Id
        var basket = await _basketRepository.GetBasketAsync(basketId);
        if (basket is null) return null;

        // Set the shipping price depending on chosen delivery method
        var shippingPrice = await UpdateShippingPriceAsync(basket);

        // Update the prices of items to ensure they are in sync with database
        await UpdateProductPricesAsync(basket);

        // Compute Stripe amount in cents (total items + shipping cost)
        var totalAmount = CalculateTotalAmount(basket, shippingPrice);

        // If no payment intent exists -> Create new one
        if (string.IsNullOrEmpty(basket.PaymentIntentId))
        {
            await CreatePaymentIntentAsync(basket, totalAmount);
        }
        // Otherwise update existing intent with new total
        else
        {
            await UpdatePaymentIntentAsync(basket, totalAmount);
        }

        // Save the updated basket back to Redis
        await _basketRepository.UpdateBasketAsync(basket);
        return basket;
    }

    public async Task<Order> UpdatePaymentIntentToSucceededOrFailed(string paymentIntentId, bool isSucceeded)
    {
        // Fetch the relevant Order using a specification on PaymentIntentId
        var spec = new OrderWithPaymentIntentSpecifications(paymentIntentId);
        var order = await _unitOfWork.Repository<Order>().GetEntityWithSpecAsync(spec);

        if (order is null) throw new InvalidOperationException("Order not found for the provided PaymentIntent ID.");

        // Change order status based on the outcome (success/failed)
        order.Status = isSucceeded ? OrderStatus.PaymentReceived : OrderStatus.PaymentFailed;

        // Persist changes to database via UnitOfWork
        _unitOfWork.Repository<Order>().Update(order);
        await _unitOfWork.CompleteAsync();

        return order;
    }

    #region Private Helpers

    // Calculates based on selected delivery method and updates basket shipping price
    private async Task<decimal> UpdateShippingPriceAsync(CustomerBasket basket)
    {
        if (basket.DeliveryMethodId.HasValue)
        {
            var deliveryMethod = await _unitOfWork.Repository<DeliveryMethod>()
                                                  .GetByIdAsync(basket.DeliveryMethodId.Value);
            if (deliveryMethod != null)
            {
                basket.ShippingPrice = deliveryMethod.Cost;
                return deliveryMethod.Cost;
            }
        }
        return 0m;
    }

    // Ensures each item’s price matches the database price (in case prices changed on server)
    private async Task UpdateProductPricesAsync(CustomerBasket basket)
    {
        foreach (var item in basket.Items)
        {
            var product = await _unitOfWork.Repository<Product>().GetByIdAsync(item.Id);
            if (product != null && item.Price != product.Price)
            {
                item.Price = product.Price;
            }
        }
    }

    // Computes total price in cents
    private long CalculateTotalAmount(CustomerBasket basket, decimal shippingPrice)
    {
        var itemsTotal = basket.Items.Sum(item => item.Price * item.Quantity);
        return (long)((itemsTotal + shippingPrice) * 100);
    }

    // Calls Stripe to create a PaymentIntent and fills its Id + client secret into the basket
    private async Task CreatePaymentIntentAsync(CustomerBasket basket, long amount)
    {
        var paymentIntentService = new PaymentIntentService();
        var createOptions = new PaymentIntentCreateOptions
        {
            Amount = amount,
            Currency = "usd",
            PaymentMethodTypes = new List<string> { "card" }
        };

        var paymentIntent = await paymentIntentService.CreateAsync(createOptions);
        basket.PaymentIntentId = paymentIntent.Id;
        basket.ClientSecret = paymentIntent.ClientSecret;
    }

    // Calls Stripe to update an existing PaymentIntent with a new amount
    private async Task UpdatePaymentIntentAsync(CustomerBasket basket, long amount)
    {
        var paymentIntentService = new PaymentIntentService();
        var updateOptions = new PaymentIntentUpdateOptions
        {
            Amount = amount
        };

        await paymentIntentService.UpdateAsync(basket.PaymentIntentId, updateOptions);
    }

    #endregion
}
