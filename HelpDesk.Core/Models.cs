using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HelpDesk.Core
{
    public class EquipmentItem
    {
        public int Id { get; set; }
        public string InventoryNumber { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public bool IsDeleted { get; set; }
    }

    public class EmployeeItem
    {
        public int Id { get; set; }
        public string LastName { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Surname { get; set; }
        public string Position { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public bool IsDeleted { get; set; }
    }

    public class TicketItem
    {
        public int Id { get; set; }
        public int AuthorId { get; set; }
        public int EquipmentId { get; set; }
        public int? EmployeesId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public Priority Priority { get; set; }
        public Status Status { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset DueAt { get; set; }

        // Нужен для задачи отладки B4 (Watch: ticket.StatusHistory.Count)
        public List<StatusHistoryItem> StatusHistory { get; set; } = new();
    }

    public class StatusHistoryItem
    {
        public int Id { get; set; }
        public int TicketId { get; set; }
        public Status? FromStatus { get; set; }
        public Status ToStatus { get; set; }
        public DateTimeOffset ChangedAt { get; set; }
        public int ChangedById { get; set; }
    }

    public class TicketStatistics
    {
        public Dictionary<Status, int> CountByStatus { get; set; } = new();
        public TimeSpan? AverageResolutionTime { get; set; }
        public int OverdueCount { get; set; }
    }
}
