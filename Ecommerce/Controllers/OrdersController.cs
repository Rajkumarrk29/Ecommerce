using Ecommerce.Data;
using Ecommerce.Entities;
using Ecommerce.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Controllers;

[Authorize]
[ApiController]
[Route("api/orders")]
public class OrdersController(AppDbContext context, ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetOrders()
    {
        var orders = await context.Orders
            .AsNoTracking()
            .Include(x => x.Items)
            .Where(x => x.UserId == currentUser.UserId)
            .OrderByDescending(x => x.OrderDate)
            .ToListAsync();

        var productIds = orders
            .SelectMany(x => x.Items)
            .Select(x => x.ProductId)
            .Distinct()
            .ToList();

        var productImages = await context.Products
            .AsNoTracking()
            .Where(x => productIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.ImageUrl);

        return Ok(orders.Select(order => new
        {
            order.Id,
            order.OrderDate,
            order.Status,
            order.TotalAmount,
            order.FullName,
            order.Email,
            order.PhoneNumber,
            order.Address,
            order.City,
            order.State,
            order.Pincode,
            Items = order.Items.Select(item => new
            {
                item.ProductId,
                item.ProductName,
                item.Price,
                item.Quantity,
                item.TotalPrice,
                ImageUrl = productImages.GetValueOrDefault(item.ProductId, string.Empty)
            })
        }));
    }

    [HttpPost("place")]
    public async Task<IActionResult> PlaceOrder(PlaceOrderRequest request)
    {
        var cartItems = await context.CartItems
            .Include(x => x.Product)
            .Where(x => x.UserId == currentUser.UserId)
            .ToListAsync();

        if (cartItems.Count == 0)
        {
            return BadRequest(new { message = "Cart is empty." });
        }

        var order = new Order
        {
            UserId = currentUser.UserId,
            FullName = request.FullName,
            Email = request.Email,
            PhoneNumber = request.PhoneNumber,
            Address = request.Address,
            City = request.City,
            State = request.State,
            Pincode = request.Pincode,
            TotalAmount = cartItems.Sum(x => x.Product.Price * x.Quantity),
            OrderDate = DateTime.UtcNow,
            Items = cartItems.Select(x => new OrderItem
            {
                ProductId = x.ProductId,
                ProductName = x.Product.Name,
                Price = x.Product.Price,
                Quantity = x.Quantity,
                TotalPrice = x.Product.Price * x.Quantity
            }).ToList()
        };

        context.Orders.Add(order);
        context.CartItems.RemoveRange(cartItems);
        await context.SaveChangesAsync();

        return Ok(new
        {
            orderId = order.Id,
            email = order.Email,
            phoneNumber = order.PhoneNumber,
            totalAmount = order.TotalAmount,
            message = "Your order was placed successfully. Your cart has been cleared."
        });
    }
}

public sealed record PlaceOrderRequest(
    string FullName,
    string Email,
    string PhoneNumber,
    string Address,
    string City,
    string State,
    string Pincode);
