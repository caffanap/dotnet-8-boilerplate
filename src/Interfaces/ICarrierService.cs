using Contact.DTOs;

namespace Contact.Interfaces;

public interface ICarrierService
{
    Task<IEnumerable<CarrierResponseDto>> GetAllCarriersAsync();
    Task<IEnumerable<CarrierResponseDto>> GetCarriersByUserIdAsync(int userId);
    Task<CarrierResponseDto?> GetCarrierByIdAsync(int id);
    Task<CarrierResponseDto> CreateCarrierAsync(CreateCarrierDto carrierDto, int userId);
    Task<CarrierResponseDto?> UpdateCarrierAsync(int id, UpdateCarrierDto carrierDto);
    Task<bool> DeleteCarrierAsync(int id);
    Task<IEnumerable<CarrierResponseDto>> GetCurrentJobsAsync();
    Task<IEnumerable<CarrierResponseDto>> GetCarrierHistoryByUserIdAsync(int userId);
}