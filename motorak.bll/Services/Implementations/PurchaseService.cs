using AutoMapper;
using motorak.dal.Entites;
using Motorak.BLL.ModelVM.Purchases;
using Motorak.BLL.Services.Abstractions;
using Motorak.DAl.Repo.Abstractions;
using Motorak.DAL.Entities;
using Motorak.DAL.Repo.Abstractions;

namespace Motorak.BLL.Services.Implementations
{
    public class PurchaseService : IPurchaseService
    {
        private readonly IPurchaseRepo _repo;
        private readonly IMapper _mapper;
        private readonly ICarRebo _carRebo;

        public PurchaseService(IPurchaseRepo repo, IMapper mapper,ICarRebo carRebo)
        {
            _repo = repo;
            _mapper = mapper;
            _carRebo = carRebo;
        }

        public async Task<List<PurchaseReadDto>> GetAllAsync()
        {
            var entities = await _repo.GetAllAsync();
            return entities.Select(p => _mapper.Map<PurchaseReadDto>(p)).ToList();
        }

        public async Task<PurchaseReadDto?> GetByIdAsync(int id)
        {
            var entity = await _repo.GetByIdAsync(id);
            return entity == null ? null : _mapper.Map<PurchaseReadDto>(entity);
        }

        public async Task<int> CreateAsync(PurchaseCreateDto dto)
        {
            var car = await _carRebo.GetByIdAsync(dto.CarId);
            if (car == null)
            {
                throw new InvalidOperationException($"Car with ID {dto.CarId} not found.");
            }

            if (dto.TotalPrice < car.Price)
            {
                throw new InvalidOperationException($"Total price ({dto.TotalPrice}) is less than the required price ({car.Price}) for {car.Model}.");
            }

            var purchase = new Purchase(dto.SellerName, dto.PaymentMethod, dto.TotalPrice, dto.CustomerId, dto.CarId);
            await _repo.AddAsync(purchase);
            return purchase.Id;
        }

        public async Task UpdateAsync(PurchaseUpdateDto dto)
        {
            var existing = await _repo.GetByIdAsync(dto.Id);
            if (existing == null)
                throw new InvalidOperationException("Purchase not found");

            existing.UpdateTransaction(dto.PaymentMethod, dto.TotalPrice, dto.Status);
            await _repo.UpdateAsync(existing);
        }
        // In PurchaseService.cs
        public async Task<decimal?> GetCarPriceAsync(int carId)
        {
            var car = await _carRebo.GetByIdAsync(carId);
            return car?.Price;
        }
        public async Task DeleteAsync(int id)
        {
            await _repo.DeleteAsync(id);
        }
    }
}