namespace WebApi
{
    public interface IHasId
    {
        int Id { get; }
    }
}

namespace WebApi.Models
{
    public partial class Cart : IHasId;
    public partial class CartItem : IHasId;
    public partial class Category : IHasId;
    public partial class Order : IHasId;
    public partial class OrderItem : IHasId;
    public partial class Product : IHasId;
    public partial class Reservation : IHasId;
    public partial class Role : IHasId;
    public partial class User : IHasId;
}
