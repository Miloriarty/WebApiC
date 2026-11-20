using AutoMapper;
using WebApi.Dtos;
using WebApi.Models;
using WebApi.Repositories;

namespace WebApi.Services;

public interface IReservationService : IReadService<ReservationDto>
{
    Task<ReservationDto> ReserveAsync(CreateReservationDto dto, CancellationToken ct);
    Task<ReservationDto?> CancelAsync(int id, CancellationToken ct);
}

public class ReservationService(IRepository<Reservation> repository, IMapper mapper)
    : ReadService<Reservation, ReservationDto>(repository, mapper), IReservationService
{
    public async Task<ReservationDto> ReserveAsync(CreateReservationDto dto, CancellationToken ct)
    {
        if (dto.Quantity <= 0)
            throw new InvalidOperationException("Quantity must be greater than zero.");

        await EnsureExistsAsync<User>(dto.UserId, $"User with Id {dto.UserId} was not found.", ct);

        var product = await Repo.FindAsync<Product>(dto.ProductId, ct)
            ?? throw new InvalidOperationException($"Product with Id {dto.ProductId} was not found.");

        if (product.Stock < dto.Quantity)
            throw new InvalidOperationException(
                $"Not enough \"{product.NameProduct}\" in stock: " +
                $"{product.Stock} available, {dto.Quantity} requested.");

        product.Stock -= dto.Quantity;

        var reservation = Mapper.Map<Reservation>(dto);
        reservation.ReservedAt = DateTime.Now;
        Repo.Add(reservation);

        await Repo.SaveChangesAsync();

        return await GetByIdAsync(reservation.Id, ct)
            ?? throw new InvalidOperationException("Failed to load the newly created reservation.");
    }

    public async Task<ReservationDto?> CancelAsync(int id, CancellationToken ct)
    {
        var reservation = await Repo.GetByIdAsync(id, ct);
        if (reservation is not { ReleasedAt: null }) return null;

        reservation.Product.Stock += reservation.Quantity;
        reservation.ReleasedAt = DateTime.Now;

        await Repo.SaveChangesAsync();

        return Mapper.Map<ReservationDto>(reservation);
    }
}
