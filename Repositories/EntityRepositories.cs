using Microsoft.EntityFrameworkCore;
using WebApi.Models;

namespace WebApi.Repositories;


public class UserRepository(AppDbContext context) : Repository<User>(context)
{
    protected override IQueryable<User> Query => base.Query.Include(u => u.Role);
}

public class ProductRepository(AppDbContext context) : Repository<Product>(context)
{
    protected override IQueryable<Product> Query => base.Query.Include(p => p.Category);
}

public class CartRepository(AppDbContext context) : Repository<Cart>(context)
{
    protected override IQueryable<Cart> Query => base.Query
        .Include(c => c.IdUserNavigation)
        .Include(c => c.CartItems).ThenInclude(i => i.Product)
        .AsSplitQuery();
}

public class CartItemRepository(AppDbContext context) : Repository<CartItem>(context)
{
    protected override IQueryable<CartItem> Query => base.Query.Include(i => i.Product);
}

public class OrderRepository(AppDbContext context) : Repository<Order>(context)
{
    protected override IQueryable<Order> Query => base.Query
        .Include(o => o.IdUserNavigation)
        .Include(o => o.OrderItems).ThenInclude(i => i.Product)
        .AsSplitQuery();
}

public class OrderItemRepository(AppDbContext context) : Repository<OrderItem>(context)
{
    protected override IQueryable<OrderItem> Query => base.Query.Include(i => i.Product);
}

public class ReservationRepository(AppDbContext context) : Repository<Reservation>(context)
{
    protected override IQueryable<Reservation> Query => base.Query
        .Include(r => r.User)
        .Include(r => r.Product);
}
