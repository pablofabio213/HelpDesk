using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HelpDesk.Core;
using Microsoft.EntityFrameworkCore;
using _02._02pr7Sdat.Model;

namespace _02._02pr7Sdat.Data
{
    public class EfTicketRepository : ITicketRepository
    {
        public async Task<TicketItem?> GetByIdAsync(int id)
        {
            using var db = new _02pr7Context();
            var t = await db.Tickets
                .Include(x => x.TicketStatusHistories)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (t == null) return null;
            return MapToCore(t);
        }

        public async Task<List<TicketItem>> GetAllAsync()
        {
            using var db = new _02pr7Context();
            var list = await db.Tickets
                .Include(x => x.TicketStatusHistories)
                .OrderByDescending(x => x.Id)
                .ToListAsync();

            return list.Select(MapToCore).ToList();
        }

        public async Task<int> CreateAsync(TicketItem ticket)
        {
            using var db = new _02pr7Context();
            var entity = new Ticket
            {
                AuthorId = ticket.AuthorId,
                EquipmentId = ticket.EquipmentId,
                EmployeesId = ticket.EmployeesId,
                Title = ticket.Title,
                Description = ticket.Description,
                Priority = ticket.Priority.ToString(),
                Status = ticket.Status.ToString(),
                CreatedAt = ticket.CreatedAt.UtcDateTime,
                DueAt = ticket.DueAt.UtcDateTime
            };

            db.Tickets.Add(entity);
            await db.SaveChangesAsync();
            return entity.Id;
        }

        public async Task UpdateAsync(TicketItem ticket)
        {
            using var db = new _02pr7Context();
            var entity = await db.Tickets.FirstOrDefaultAsync(x => x.Id == ticket.Id);
            if (entity == null) return;

            entity.EquipmentId = ticket.EquipmentId;
            entity.EmployeesId = ticket.EmployeesId;
            entity.Title = ticket.Title;
            entity.Description = ticket.Description;
            entity.Priority = ticket.Priority.ToString();

            await db.SaveChangesAsync();
        }

        public async Task ChangeStatusWithHistoryAsync(TicketItem ticket, StatusHistoryItem historyEntry)
        {
            using var db = new _02pr7Context();
            // Операция смены статуса в транзакции (требование A4)
            using var transaction = await db.Database.BeginTransactionAsync();

            var entity = await db.Tickets.FirstOrDefaultAsync(x => x.Id == ticket.Id);
            if (entity != null)
            {
                entity.Status = ticket.Status.ToString();
            }

            var history = new TicketStatusHistory
            {
                TicketId = historyEntry.TicketId,
                FromStatus = historyEntry.FromStatus?.ToString(),
                ToStatus = historyEntry.ToStatus.ToString(),
                ChangedAt = historyEntry.ChangedAt.UtcDateTime,
                ChangedById = historyEntry.ChangedById
            };

            db.TicketStatusHistories.Add(history);
            await db.SaveChangesAsync();

            await transaction.CommitAsync();
        }

        public async Task<bool> HasOpenTicketsForEmployeeAsync(int employeeId)
        {
            using var db = new _02pr7Context();
            return await db.Tickets.AnyAsync(t =>
                t.EmployeesId == employeeId &&
                t.Status != "Resolved" &&
                t.Status != "Closed" &&
                t.Status != "Cancelled");
        }

        private static TicketItem MapToCore(Ticket t)
        {
            return new TicketItem
            {
                Id = t.Id,
                AuthorId = t.AuthorId,
                EquipmentId = t.EquipmentId,
                EmployeesId = t.EmployeesId,
                Title = t.Title,
                Description = t.Description,
                Priority = Enum.Parse<Priority>(t.Priority),
                Status = Enum.Parse<Status>(t.Status),
                CreatedAt = new DateTimeOffset(DateTime.SpecifyKind(t.CreatedAt, DateTimeKind.Utc)),
                DueAt = new DateTimeOffset(DateTime.SpecifyKind(t.DueAt, DateTimeKind.Utc)),
                StatusHistory = t.TicketStatusHistories.Select(h => new StatusHistoryItem
                {
                    Id = h.Id,
                    TicketId = h.TicketId,
                    FromStatus = string.IsNullOrEmpty(h.FromStatus) ? null : Enum.Parse<Status>(h.FromStatus),
                    ToStatus = Enum.Parse<Status>(h.ToStatus),
                    ChangedAt = new DateTimeOffset(DateTime.SpecifyKind(h.ChangedAt, DateTimeKind.Utc)),
                    ChangedById = h.ChangedById
                }).ToList()
            };
        }
    }
}
