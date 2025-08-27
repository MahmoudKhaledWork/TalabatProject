using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Stripe.Forwarding;
using Stripe;
using Talabat.Core.Entities;
using Talabat.Core.Services;
using Talabat.Service;
using Talabat_APIs.Dtos;
using Talabat_APIs.Errors;
using Stripe.V2;
using Talabat.Core.Entities.Order_Aggregate;

namespace Talabat_APIs.Controllers
{    
    public class PaymentsController : BaseController
    {
        private readonly IPaymentService _paymentService;
        private readonly ILogger<PaymentsController> _logger;
        private const string _WebhookSecret = "whsec_d725a2516b6ef8eeb13a6c7c2715abf29d8d51f04b8fe076395eab3b971e6823";

        public PaymentsController(IPaymentService paymentService,
            ILogger<PaymentsController> logger )
        {
            _paymentService = paymentService;
            _logger = logger;
        }
        [Authorize]
        [ProducesResponseType(typeof(CustomerBasket), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [HttpPost("{basketId}")]
        public async Task<ActionResult<CustomerBasket>> CreateOrUpdatePaymentIntent(string basketId)
        {
            var basket = await _paymentService.CreateOrUpdatePaymentIntent(basketId);

            if (basket is null)
                return BadRequest(new ApiResponse(400, "an Error With Your Basket"));

            return Ok(basket);
        }

        #region WebHook
        [HttpPost("webhook")]
        public async Task<IActionResult> StripeWebhook()
        {

            var json = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync();

            var stripeEvent = EventUtility.ConstructEvent(
                json,
                Request.Headers["Stripe-Signature"], _WebhookSecret);
            var paymentIntent = (PaymentIntent)stripeEvent.Data.Object;

            Order order;

            switch (stripeEvent.Type)
            {
                case "payment_intent.succeeded":
                    order = await _paymentService.UpdatePaymentIntentToSucceededOrFailed(paymentIntent.Id, true);
                    _logger.LogInformation("Payment is Succeeded ", paymentIntent.Id);

                    break;

                case "payment_intent.failed":
                    order = await _paymentService.UpdatePaymentIntentToSucceededOrFailed(paymentIntent.Id, false);
                    _logger.LogInformation("Payment is Failed ", paymentIntent.Id);

                    break;
            }
            return Ok();
        }

        #endregion
    }
}




