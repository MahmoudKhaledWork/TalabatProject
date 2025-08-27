using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Talabat.Core;
using Talabat.Core.Entities;
using Talabat.Core.Entities.Order_Aggregate;
using Talabat.Core.Repositories;
using Talabat.Core.Services;
using Talabat.Core.Specifications.Orders_Specs;

namespace Talabat.Service
{
    public class OrderService : IOrderService
    {
        private readonly IBasketRepository _basketRepo;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPaymentService _paymentService;

        //private readonly IGenericRepository<Product> _productsRepo;
        //private readonly IGenericRepository<DeliveryMethod> _deliveryMethodsRepo;
        //private readonly IGenericRepository<Order> _ordersRepo;

        public OrderService(IBasketRepository basketRepo,
            IUnitOfWork unitOfWork,IPaymentService paymentService)
            ///IGenericRepository<Product> productsRepo,
            ///IGenericRepository<DeliveryMethod> deliveryMethodsRepo,
            ///IGenericRepository<Order> ordersRepo)
        {
            _basketRepo = basketRepo;
            _unitOfWork = unitOfWork;
            _paymentService = paymentService;
            ///_productsRepo = productsRepo;
            ///_deliveryMethodsRepo = deliveryMethodsRepo;
            ///_ordersRepo = ordersRepo;
        }
        public async Task<Order?> CreateOrderAsync(string buyerEmail, string basketId, int deliveryMethodId, Address shippingAddress )
        {
            // Get Basket From Baskets Repo
            var basket = await _basketRepo.GetBasketAsync(basketId);
            
            //Get Selected Items at Basket from Products Repo

            var orderItems = new List<OrderItem>();

            if (basket?.Items?.Count > 0)
            {
                var productRepository =  _unitOfWork.Repository<Product>();
                foreach (var item in basket.Items)
                {
                    var product = await productRepository.GetByIdAsync(item.Id); 

                    var productItemOrdered = new ProductItemOrdered(item.Id , product.Name , product.PictureUrl);

                    var orderItem = new OrderItem(productItemOrdered , product.Price,item.Quantity);
                    orderItems.Add(orderItem);

                }

            }
            // calculate Subtotal
            var subtotal = orderItems.Sum(orderItem => orderItem.Price * orderItem.Quantity);

            // Get Delivery Method From DeliveryMethod Repo
            var deliveryMethod = await _unitOfWork.Repository<DeliveryMethod>().GetByIdAsync(deliveryMethodId);

            // Generate ordersRepository
            var ordersRepository = _unitOfWork.Repository<Order>();
            // Generate OrderSpec
            var orederSpecs = new OrderWithPaymentIntentSpecifications(basket.PaymentIntentId);

            var existingOrder = await ordersRepository.GetEntityWithSpecAsync(orederSpecs);
            // Delete Order if this Order With PaymentIntentId Already exist 
            if (existingOrder != null) 
            {
                ordersRepository.Delete(existingOrder);
                //Update PaymentIntent after Deleting Order
                await _paymentService.CreateOrUpdatePaymentIntent(basketId); 
            }


            //Create Order
            var order = new Order(buyerEmail , shippingAddress , deliveryMethod,orderItems,subtotal,basket.PaymentIntentId);

            await ordersRepository.AddAsync(order);
            // Save To Database [TODO]
            var result = await _unitOfWork.CompleteAsync();
            if (result<=0)
                return null;

            return order;



        }
        
        public async Task<IReadOnlyList<Order>> GetOrdersForUserAsync(string buyerEmail)
        {
            var ordersRepository = _unitOfWork.Repository<Order>();

            var spec = new OrderSpecifications(buyerEmail);

            var orders = await ordersRepository.GetAllWithSpecAsync(spec);

            return orders;
        }
        public Task<Order?> GetOrderByIdForUserAsync(int orderId, string buyerEmail)
        {
            var orderRepository = _unitOfWork.Repository<Order>();

            var spec = new OrderSpecifications(orderId, buyerEmail);

            var order = orderRepository.GetEntityWithSpecAsync(spec);

            return order;

        }

        public  Task<IReadOnlyList<DeliveryMethod>> GetDeliveryMethodsAsync()
        {
            var deliveryMethodsRepository =  _unitOfWork.Repository<DeliveryMethod>();

            var deliveryMethods = deliveryMethodsRepository.GetAllAsync();

            return deliveryMethods;


        }
    }
}
