using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HelpDesk.Core
{
    public interface ITicketRepository
    {
        Task<TicketItem?> GetByIdAsync(int id);
        Task<List<TicketItem>> GetAllAsync();
        Task<int> CreateAsync(TicketItem ticket);
        Task UpdateAsync(TicketItem ticket);
        Task ChangeStatusWithHistoryAsync(TicketItem ticket, StatusHistoryItem historyEntry);
        Task<bool> HasOpenTicketsForEmployeeAsync(int employeeId);
    }

    public interface IEmployeeRepository
    {
        Task<EmployeeItem?> GetByIdAsync(int id);
        Task<List<EmployeeItem>> GetActiveAsync();
        Task SoftDeleteAsync(int id);
    }

    public interface IEquipmentRepository
    {
        Task<EquipmentItem?> GetByIdAsync(int id);
        Task<List<EquipmentItem>> GetActiveAsync();
    }
}
