
using ECommerceRevision_API.Data;
using ECommerceRevision_API.DTOs.Order;
using ECommerceRevision_API.Models;
using ECommerceRevision_API.Repositories.Interfaces;
using ECommerceRevision_API.Services.Interfaces;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ECommerceRevision_API.Services;

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly ApplicationDbContext _context;
    private readonly ILogger<OrderService> _logger;

    public OrderService(
        IOrderRepository orderRepository,
        ApplicationDbContext context,
        ILogger<OrderService> logger)
    {
        _orderRepository = orderRepository;
        _context = context;
        _logger = logger;
    }

    // 1. Checkout: Convert cart items into an order.
    public async Task<OrderResponseDto> CheckoutAsync(
        string userId,
        CheckoutRequestDto dto)
    {
        _logger.LogInformation(
            "Checkout started.");

        if (string.IsNullOrWhiteSpace(dto.DeliveryAddress))
        {
            throw new InvalidOperationException(
                "Delivery address is required.");
        }

        if (dto.DeliveryAddress.Trim().Length > 500)
        {
            throw new InvalidOperationException(
                "Delivery address cannot exceed 500 characters.");
        }

        string paymentMethod = dto.PaymentMethod.Trim();

        string[] supportedMethods =
        {
            "CashOnDelivery",
            "UPI",
            "Card"
        };

        if (!supportedMethods.Contains(
            paymentMethod,
            StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Unsupported payment method.");
        }

        // Start database transaction.
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            // Get customer's cart with products.
            var cart = await _orderRepository
                .GetCartByUserIdAsync(userId);

            if (cart == null || !cart.CartItems.Any())
            {
                throw new InvalidOperationException(
                    "Your cart is empty.");
            }

            decimal totalAmount = 0;

            // Validate products and inventory stock.
            foreach (var cartItem in cart.CartItems)
            {
                var product = cartItem.Product;

                if (!product.IsActive)
                {
                    throw new InvalidOperationException(
                        $"{product.ProductName} is no longer available.");
                }

                if (cartItem.Quantity <= 0)
                {
                    throw new InvalidOperationException(
                        "Invalid product quantity.");
                }

                // Load or create the related Inventory record.
                var inventory = await GetOrCreateInventoryAsync(product);

                if (product.StockQuantity != inventory.AvailableStock)
                {
                    throw new InvalidOperationException(
                        $"Stock mismatch for {product.ProductName}. " +
                        "Please contact the administrator.");
                }

                if (product.StockQuantity < cartItem.Quantity ||
                    inventory.AvailableStock < cartItem.Quantity)
                {
                    throw new InvalidOperationException(
                        $"Insufficient stock for {product.ProductName}. " +
                        $"Available stock: {inventory.AvailableStock}.");
                }

                // Calculate total using current product price.
                totalAmount += product.Price * cartItem.Quantity;
            }

            // Create new order.
            var order = new Order
            {
                UserId = userId,
                OrderDate = DateTime.UtcNow,
                TotalAmount = totalAmount,
                OrderStatus = "Pending",
                DeliveryAddress = dto.DeliveryAddress.Trim()
            };

            // Create order items and capture historical prices.
            foreach (var cartItem in cart.CartItems)
            {
                var product = cartItem.Product;
                var inventory = product.Inventory;

                var orderItem = new OrderItem
                {
                    ProductId = product.ProductId,
                    Product = product,
                    Quantity = cartItem.Quantity,
                    UnitPrice = product.Price
                };

                order.OrderItems.Add(orderItem);

                // Reduce both product and inventory stock.
                product.StockQuantity -= cartItem.Quantity;
                inventory.AvailableStock -= cartItem.Quantity;
                inventory.LastUpdated = DateTime.UtcNow;
            }

            // Simulate payment processing.
            string paymentStatus =
                paymentMethod.Equals(
                    "CashOnDelivery",
                    StringComparison.OrdinalIgnoreCase)
                    ? "Pending"
                    : "Successful";

            order.Payment = new Payment
            {
                PaymentMethod = paymentMethod,
                Amount = totalAmount,
                PaymentStatus = paymentStatus
            };

            // Add order to database context.
            await _orderRepository.AddAsync(order);

            // Remove purchased items from customer's cart.
            _context.CartItems.RemoveRange(cart.CartItems);

            cart.UpdatedAt = DateTime.UtcNow;

            // Save order, items, payment, stock and cart changes.
            await _context.SaveChangesAsync();

            // Commit transaction.
            await transaction.CommitAsync();

            _logger.LogInformation(
                "Checkout completed successfully. OrderId: {OrderId}, TotalAmount: {TotalAmount}",
                order.OrderId,
                totalAmount);

            return MapToDto(order);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Checkout failed. Database transaction will be rolled back.");

            await transaction.RollbackAsync();

            throw;
        }
    }

    // 2. Get customer's order history.
    public async Task<List<OrderResponseDto>> GetMyOrdersAsync(
        string userId)
    {
        var orders = await _orderRepository
            .GetOrdersByUserIdAsync(userId);

        return orders.Select(MapToDto).ToList();
    }

    // 3. Get one order belonging to the customer.
    public async Task<OrderResponseDto?> GetMyOrderByIdAsync(
        string userId,
        int orderId)
    {
        var order = await _orderRepository.GetByIdAsync(orderId);

        if (order == null || order.UserId != userId)
        {
            return null;
        }

        return MapToDto(order);
    }

    // 4. Cancel an eligible customer order.
    public async Task<OrderResponseDto?> CancelOrderAsync(
        string userId,
        int orderId)
    {
        _logger.LogInformation(
            "Order cancellation started. OrderId: {OrderId}",
            orderId);

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            var order = await _orderRepository.GetByIdAsync(orderId);

            // Check order ownership.
            if (order == null || order.UserId != userId)
            {
                _logger.LogWarning(
                    "Order cancellation rejected because the order was not found or did not belong to the customer. OrderId: {OrderId}",
                    orderId);

                return null;
            }

            // Only pending orders can be cancelled.
            if (order.OrderStatus != "Pending")
            {
                throw new InvalidOperationException(
                    "Only Pending orders can be cancelled.");
            }

            // Restore both product and inventory stock.
            foreach (var item in order.OrderItems)
            {
                var product = item.Product;

                var inventory = await GetOrCreateInventoryAsync(product);

                product.StockQuantity += item.Quantity;
                inventory.AvailableStock += item.Quantity;
                inventory.LastUpdated = DateTime.UtcNow;
            }

            order.OrderStatus = "Cancelled";

            // Update payment status.
            if (order.Payment != null)
            {
                order.Payment.PaymentStatus =
                    order.Payment.PaymentStatus == "Successful"
                        ? "Refunded"
                        : "Cancelled";
            }

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            _logger.LogInformation(
                "Order cancelled successfully and stock restored. OrderId: {OrderId}",
                orderId);

            return MapToDto(order);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Order cancellation failed. OrderId: {OrderId}. Database transaction will be rolled back.",
                orderId);

            await transaction.RollbackAsync();

            throw;
        }
    }

    // 5. Get all orders for Admin.
    public async Task<List<OrderResponseDto>> GetAllOrdersAsync()
    {
        var orders = await _orderRepository.GetAllOrdersAsync();

        return orders.Select(MapToDto).ToList();
    }

    // 6. Admin updates order status.
    public async Task<OrderResponseDto?> UpdateOrderStatusAsync(
        int orderId,
        UpdateOrderStatusDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.OrderStatus))
        {
            throw new InvalidOperationException(
                "Order status is required.");
        }

        var order = await _orderRepository.GetByIdAsync(orderId);

        if (order == null)
        {
            return null;
        }

        string newStatus = dto.OrderStatus.Trim();

        // Validate order status transitions.
        bool validTransition = (order.OrderStatus, newStatus) switch
        {
            ("Pending", "Processing") => true,
            ("Processing", "Shipped") => true,
            ("Shipped", "Delivered") => true,
            _ => false
        };

        if (!validTransition)
        {
            throw new InvalidOperationException(
                $"Cannot change order status from " +
                $"{order.OrderStatus} to {newStatus}.");
        }

        string previousStatus = order.OrderStatus;

        order.OrderStatus = newStatus;

        await _orderRepository.SaveChangesAsync();

        _logger.LogInformation(
            "Order status updated. OrderId: {OrderId}, PreviousStatus: {PreviousStatus}, NewStatus: {NewStatus}",
            orderId,
            previousStatus,
            newStatus);

        return MapToDto(order);
    }

    // Load Inventory for a product.
    // Create it if it does not exist.
    private async Task<Inventory> GetOrCreateInventoryAsync(
        Product product)
    {
        await _context.Entry(product)
            .Reference(product => product.Inventory)
            .LoadAsync();

        if (product.Inventory == null)
        {
            var inventory = new Inventory
            {
                ProductId = product.ProductId,
                Product = product,
                AvailableStock = product.StockQuantity,
                ReorderLevel = 5,
                LastUpdated = DateTime.UtcNow
            };

            product.Inventory = inventory;

            await _context.Inventories.AddAsync(inventory);
        }

        return product.Inventory;
    }

    // 7. Convert Order entity into response DTO.
    private static OrderResponseDto MapToDto(Order order)
    {
        return new OrderResponseDto
        {
            OrderId = order.OrderId,
            OrderDate = order.OrderDate,
            TotalAmount = order.TotalAmount,
            OrderStatus = order.OrderStatus,
            DeliveryAddress = order.DeliveryAddress,

            PaymentMethod =
                order.Payment?.PaymentMethod ?? string.Empty,

            PaymentStatus =
                order.Payment?.PaymentStatus ?? string.Empty,

            Items = order.OrderItems.Select(item =>
                new OrderItemResponseDto
                {
                    OrderItemId = item.OrderItemId,
                    ProductId = item.ProductId,
                    ProductName = item.Product.ProductName,
                    SKU = item.Product.SKU,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    SubTotal = item.UnitPrice * item.Quantity
                }).ToList()
        };
    }
}
