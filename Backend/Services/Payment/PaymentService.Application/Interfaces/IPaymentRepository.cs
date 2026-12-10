using PaymentService.Domain.Entities;

namespace PaymentService.Application.Interfaces
{
    public interface IPaymentRepository
    {
        Task<Payment> GetByIdAsync(Guid id);

        Task<Payment?> GetByOrderIdAsync(Guid orderId);

        Task<List<Payment>> GetByUserIdAsync(Guid userId);

        Task AddAsync (Payment payment);

        Task UpdateAsync (Payment payment);
    }
}
