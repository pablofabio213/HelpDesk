
using HelpDesk.Core;

namespace HelpDesk.Tests.Unit
{
    public class FakeTicketRepository : ITicketRepository
    {
        public List<TicketItem> Tickets { get; set; } = new();
        public TicketItem? CreatedTicket { get; private set; }

        public Task<TicketItem?> GetByIdAsync(int id)
        {
            return Task.FromResult(Tickets.FirstOrDefault(t => t.Id == id));
        }

        public Task<List<TicketItem>> GetAllAsync()
        {
            return Task.FromResult(Tickets);
        }

        public Task<int> CreateAsync(TicketItem ticket)
        {
            ticket.Id = Tickets.Count + 1;
            CreatedTicket = ticket;
            Tickets.Add(ticket);
            return Task.FromResult(ticket.Id);
        }

        public Task UpdateAsync(TicketItem ticket)
        {
            return Task.CompletedTask;
        }

        public Task ChangeStatusWithHistoryAsync(
            TicketItem ticket, StatusHistoryItem historyEntry)
        {
            return Task.CompletedTask;
        }

        public Task<bool> HasOpenTicketsForEmployeeAsync(int employeeId)
        {
            return Task.FromResult(Tickets.Any(t =>
                t.EmployeesId == employeeId &&
                t.Status != Status.Closed &&
                t.Status != Status.Cancelled));
        }
    }

    public class FakeEmployeeRepository : IEmployeeRepository
    {
        public List<EmployeeItem> Employees { get; set; } = new();

        public Task<EmployeeItem?> GetByIdAsync(int id)
        {
            return Task.FromResult(Employees.FirstOrDefault(e => e.Id == id));
        }

        public Task<List<EmployeeItem>> GetActiveAsync()
        {
            return Task.FromResult(Employees.Where(e => !e.IsDeleted).ToList());
        }

        public Task SoftDeleteAsync(int id)
        {
            var employee = Employees.FirstOrDefault(e => e.Id == id);

            if (employee != null)
                employee.IsDeleted = true;

            return Task.CompletedTask;
        }
    }

    public class FakeEquipmentRepository : IEquipmentRepository
    {
        public List<EquipmentItem> Equipment { get; set; } = new();

        public Task<EquipmentItem?> GetByIdAsync(int id)
        {
            return Task.FromResult(Equipment.FirstOrDefault(e => e.Id == id));
        }

        public Task<List<EquipmentItem>> GetActiveAsync()
        {
            return Task.FromResult(Equipment.Where(e => !e.IsDeleted).ToList());
        }
    }
}
