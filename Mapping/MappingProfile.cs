using System.Reflection;
using AutoMapper;
using WebApi.Dtos;
using WebApi.Models;

namespace WebApi.Mapping;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<Role, RoleDto>();
        CreateMap<User, UserDto>();
        CreateMap<User, UserShortDto>();
        CreateMap<Category, CategoryDto>();
        CreateMap<Product, ProductDto>();
        CreateMap<Product, ProductShortDto>();
        CreateMap<CartItem, CartItemDto>();
        CreateMap<Cart, CartDto>()
            .ForMember(d => d.User, o => o.MapFrom(s => s.IdUserNavigation))
            .ForMember(d => d.Items, o => o.MapFrom(s => s.CartItems));
        CreateMap<OrderItem, OrderItemDto>();
        CreateMap<Order, OrderDto>()
            .ForMember(d => d.User, o => o.MapFrom(s => s.IdUserNavigation))
            .ForMember(d => d.Items, o => o.MapFrom(s => s.OrderItems));
        CreateMap<Reservation, ReservationDto>()
            .ForMember(d => d.IsActive, o => o.MapFrom(s => s.ReleasedAt == null));

        MapRequests<Role, CreateRoleDto, UpdateRoleDto, PatchRoleDto>();
        MapRequests<User, CreateUserDto, UpdateUserDto, PatchUserDto>();
        MapRequests<Category, CreateCategoryDto, UpdateCategoryDto, PatchCategoryDto>();
        MapRequests<Product, CreateProductDto, UpdateProductDto, PatchProductDto>();
        MapRequests<Cart, CreateCartDto, UpdateCartDto, PatchCartDto>();
        MapRequests<CartItem, CreateCartItemDto, UpdateCartItemDto, PatchCartItemDto>();
        MapRequests<Order, CreateOrderDto, UpdateOrderDto, PatchOrderDto>();
        MapRequests<OrderItem, CreateOrderItemDto, UpdateOrderItemDto, PatchOrderItemDto>();
        MapToEntity<CreateReservationDto, Reservation>();
    }

    private void MapRequests<TEntity, TCreate, TUpdate, TPatch>()
    {
        MapToEntity<TCreate, TEntity>();
        MapToEntity<TUpdate, TEntity>();
        MapToEntity<TPatch, TEntity>(skipNulls: true);
    }

    private void MapToEntity<TSource, TEntity>(bool skipNulls = false) =>
        CreateMap<TSource, TEntity>().ForAllMembers(o =>
        {
            if (o.DestinationMember is PropertyInfo { GetMethod.IsVirtual: true })
                o.Ignore();
            else if (skipNulls && typeof(TSource).GetProperty(o.DestinationMember.Name) is { } source)
                o.PreCondition((TSource dto) => source.GetValue(dto) != null);
        });
}
