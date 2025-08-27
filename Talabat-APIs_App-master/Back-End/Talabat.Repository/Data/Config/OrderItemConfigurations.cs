using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Talabat.Core.Entities.Order_Aggregate;

namespace Talabat.Repository.Data.Config
{
    internal class OrderItemConfigurations : IEntityTypeConfiguration<OrderItem>
    {
        public void Configure(EntityTypeBuilder<OrderItem> builder)
        {
            //relationshiip between OrderItem and ProductItemOrdered is 1:1 [Total] and Product mapped with OrderItem
            builder.OwnsOne(OrderItem => OrderItem.Product, Product => Product.WithOwner());// 1:1 [Total]


            builder.Property(OrderItem => OrderItem.Price)
                .HasColumnType("decimal(18,2)");

            builder.HasOne(oi => oi.Order)
        .WithMany(o => o.Items)
        .HasForeignKey(oi => oi.OrderId)
        .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
