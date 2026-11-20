using AutoMapper;
using Microsoft.AspNetCore.Identity;
using WebApi.Dtos;
using WebApi.Models;
using WebApi.Repositories;

namespace WebApi.Services;

public class RoleService(IRepository<Role> repository, IMapper mapper)
    : CrudService<Role, RoleDto, CreateRoleDto, UpdateRoleDto, PatchRoleDto>(repository, mapper);

public class CategoryService(IRepository<Category> repository, IMapper mapper)
    : CrudService<Category, CategoryDto, CreateCategoryDto, UpdateCategoryDto, PatchCategoryDto>(repository, mapper);

public class UserService(IRepository<User> repository, IMapper mapper, IPasswordHasher<User> passwordHasher)
    : CrudService<User, UserDto, CreateUserDto, UpdateUserDto, PatchUserDto>(repository, mapper)
{
    protected override void OnMapped(object dto, User user)
    {
        var password = dto switch
        {
            CreateUserDto create => create.Password,
            UpdateUserDto update => update.Password,
            PatchUserDto patch => patch.Password,
            _ => null
        };
        if (password is not null)
            user.PasswordHash = passwordHasher.HashPassword(user, password);
    }

    protected override void OnCreating(User user) => user.CreatedAt = DateTime.Now;

    protected override Task ValidateAsync(User user, CancellationToken ct) =>
        EnsureExistsAsync<Role>(user.RoleId, $"Role with Id {user.RoleId} was not found.", ct);
}

public interface IProductService
    : ICrudService<ProductDto, CreateProductDto, UpdateProductDto, PatchProductDto>
{
    Task<(List<ProductDto> Items, int TotalCount)> SearchAsync(
        int? categoryId, string? search, int page, int pageSize, CancellationToken ct);
}

public class ProductService(IRepository<Product> repository, IMapper mapper)
    : CrudService<Product, ProductDto, CreateProductDto, UpdateProductDto, PatchProductDto>(repository, mapper),
      IProductService
{
    public Task<(List<ProductDto> Items, int TotalCount)> SearchAsync(
        int? categoryId, string? search, int page, int pageSize, CancellationToken ct)
    {
        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        if (categoryId is null && search is null)
            return GetAllAsync(page, pageSize, ct);

        return GetPageAsync(
            p => (categoryId == null || p.CategoryId == categoryId) &&
                 (search == null || p.NameProduct.Contains(search) ||
                  (p.DescriptionProduct != null && p.DescriptionProduct.Contains(search))),
            page, pageSize, ct);
    }

    protected override void OnCreating(Product product) => product.CreatedAt = DateTime.Now;

    protected override Task ValidateAsync(Product product, CancellationToken ct) =>
        EnsureExistsAsync<Category>(product.CategoryId, $"Category with Id {product.CategoryId} was not found.", ct);
}

public interface ICartService : ICrudService<CartDto, CreateCartDto, UpdateCartDto, PatchCartDto>
{
    Task<CartDto> GetOrCreateForUserAsync(int userId, CancellationToken ct);
}

public class CartService(IRepository<Cart> repository, IMapper mapper)
    : CrudService<Cart, CartDto, CreateCartDto, UpdateCartDto, PatchCartDto>(repository, mapper), ICartService
{
    public async Task<CartDto> GetOrCreateForUserAsync(int userId, CancellationToken ct)
    {
        var cart = await Repo.FirstOrDefaultAsync(c => c.IdUser == userId, ct);
        return cart is not null ? Mapper.Map<CartDto>(cart) : await CreateAsync(new CreateCartDto(userId), ct);
    }

    protected override void OnCreating(Cart cart) => cart.CreatedAt = DateTime.Now;

    protected override Task ValidateAsync(Cart cart, CancellationToken ct) =>
        EnsureExistsAsync<User>(cart.IdUser, $"User with Id {cart.IdUser} was not found.", ct);
}

public class CartItemService(IRepository<CartItem> repository, IMapper mapper)
    : CrudService<CartItem, CartItemDto, CreateCartItemDto, UpdateCartItemDto, PatchCartItemDto>(repository, mapper)
{
    protected override async Task ValidateAsync(CartItem item, CancellationToken ct)
    {
        await EnsureExistsAsync<Cart>(item.CartId, $"Cart with Id {item.CartId} was not found.", ct);
        await EnsureExistsAsync<Product>(item.ProductId, $"Product with Id {item.ProductId} was not found.", ct);
    }
}

public interface IOrderService : ICrudService<OrderDto, CreateOrderDto, UpdateOrderDto, PatchOrderDto>
{
    Task<(List<OrderDto> Items, int TotalCount)> GetForUserAsync(
        int userId, int page, int pageSize, CancellationToken ct);

    Task<OrderDto> CheckoutAsync(int userId, CancellationToken ct);
}

public class OrderService(
    IRepository<Order> repository,
    IRepository<Cart> carts,
    IRepository<CartItem> cartItems,
    IMapper mapper)
    : CrudService<Order, OrderDto, CreateOrderDto, UpdateOrderDto, PatchOrderDto>(repository, mapper), IOrderService
{
    public const string InitialStatus = "Created";

    public Task<(List<OrderDto> Items, int TotalCount)> GetForUserAsync(
        int userId, int page, int pageSize, CancellationToken ct) =>
        GetPageAsync(o => o.IdUser == userId, page, pageSize, ct);

    public async Task<OrderDto> CheckoutAsync(int userId, CancellationToken ct)
    {
        var cart = await carts.FirstOrDefaultAsync(c => c.IdUser == userId, ct);
        if (cart is null || cart.CartItems.Count == 0)
            throw new InvalidOperationException("The cart is empty.");

        var order = new Order
        {
            IdUser = userId,
            OrderDate = DateTime.Now,
            OrderStatus = InitialStatus
        };

        foreach (var item in cart.CartItems.ToList())
        {
            var product = item.Product;
            if (product.Stock < item.Quantity)
                throw new InvalidOperationException(
                    $"Not enough \"{product.NameProduct}\" in stock: " +
                    $"{product.Stock} available, {item.Quantity} in the cart.");

            product.Stock -= item.Quantity;
            
            order.OrderItems.Add(new OrderItem
            {
                ProductId = product.Id,
                Quantity = item.Quantity,
                Price = product.Price
            });
            order.TotalAmount += product.Price * item.Quantity;
            cartItems.Remove(item);
        }

        Repo.Add(order);
        
        await Repo.SaveChangesAsync();

        return await GetByIdAsync(order.Id, ct)
            ?? throw new InvalidOperationException("Failed to load the newly placed order.");
    }

    protected override void OnCreating(Order order) => order.OrderDate = DateTime.Now;

    protected override Task ValidateAsync(Order order, CancellationToken ct) =>
        EnsureExistsAsync<User>(order.IdUser, $"User with Id {order.IdUser} was not found.", ct);
}

public class OrderItemService(IRepository<OrderItem> repository, IMapper mapper)
    : CrudService<OrderItem, OrderItemDto, CreateOrderItemDto, UpdateOrderItemDto, PatchOrderItemDto>(repository, mapper)
{
    protected override async Task ValidateAsync(OrderItem item, CancellationToken ct)
    {
        await EnsureExistsAsync<Order>(item.OrderId, $"Order with Id {item.OrderId} was not found.", ct);
        await EnsureExistsAsync<Product>(item.ProductId, $"Product with Id {item.ProductId} was not found.", ct);
    }
}
