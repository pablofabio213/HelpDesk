using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HelpDesk.Core
{
    public class TicketService
    {
        private readonly ITicketRepository _ticketRepo;
        private readonly IEmployeeRepository _employeeRepo;
        private readonly IEquipmentRepository _equipmentRepo;
        private readonly SlaCalculator _slaCalculator;
        private readonly StatusTransitionValidator _transitionValidator;

        public TicketService(
            ITicketRepository ticketRepo,
            IEmployeeRepository employeeRepo,
            IEquipmentRepository equipmentRepo,
            SlaCalculator? slaCalculator = null,
            StatusTransitionValidator? transitionValidator = null)
        {
            _ticketRepo = ticketRepo;
            _employeeRepo = employeeRepo;
            _equipmentRepo = equipmentRepo;
            _slaCalculator = slaCalculator ?? new SlaCalculator();
            _transitionValidator = transitionValidator ?? new StatusTransitionValidator();
        }

        //Создание заявки
        public async Task<int> CreateTicketAsync(
            int authorId,
            int equipmentId,
            string title,
            string? description,
            Priority priority,
            int? employeesId = null,
            DateTimeOffset? createdAt = null)
        {
            //Валидация входных данных (требование A3 и C4)
            if (string.IsNullOrWhiteSpace(title))
                throw new DomainException("Title не может быть пустым.");

            if (title.Length > 200)
                throw new DomainException("Title не может превышать 200 символов.");

            if (description != null && description.Length > 2000)
                throw new DomainException("Description не может превышать 2000 символов.");

            if (!Enum.IsDefined(typeof(Priority), priority))
                throw new DomainException($"Неизвестный приоритет: {priority}.");

            //Проверка существования автора, оборудования и исполнителя
            var author = await _employeeRepo.GetByIdAsync(authorId);
            if (author == null || author.IsDeleted)
                throw new NotFoundException($"Автор с ID={authorId} не найден или удалён.");

            var equipment = await _equipmentRepo.GetByIdAsync(equipmentId);
            if (equipment == null || equipment.IsDeleted)
                throw new NotFoundException($"Оборудование с ID={equipmentId} не найдено или удалено.");

            if (employeesId.HasValue)
            {
                var executor = await _employeeRepo.GetByIdAsync(employeesId.Value);
                if (executor == null || executor.IsDeleted)
                    throw new NotFoundException($"Исполнитель с ID={employeesId.Value} не найден или удалён.");
            }

            //Формирование заявки и расчёт срока сдачи
            var now = createdAt ?? DateTimeOffset.UtcNow;
            var ticket = new TicketItem
            {
                AuthorId = authorId,
                EquipmentId = equipmentId,
                EmployeesId = employeesId,
                Title = title.Trim(),
                Description = description,
                Priority = priority,
                Status = Status.New,
                CreatedAt = now,
                DueAt = _slaCalculator.CalculateSlaDeadline(now, priority)
            };

            return await _ticketRepo.CreateAsync(ticket);
        }

        // МЕТОД 2: Назначение исполнителя
        public async Task AssignExecutorAsync(int ticketId, int employeesId)
        {
            var ticket = await _ticketRepo.GetByIdAsync(ticketId);
            if (ticket == null)
                throw new NotFoundException($"Заявка с ID={ticketId} не найдена.");

            if (ticket.Status == Status.Closed || ticket.Status == Status.Cancelled)
                throw new DomainException("Нельзя назначить исполнителя на закрытую или отменённую заявку.");

            var executor = await _employeeRepo.GetByIdAsync(employeesId);
            if (executor == null || executor.IsDeleted)
                throw new NotFoundException($"Сотрудник с ID={employeesId} не найден или удалён.");

            ticket.EmployeesId = employeesId;
            await _ticketRepo.UpdateAsync(ticket);
        }


        // МЕТОД 3: Смена статуса с проверкой матрицы и записью в историю
        public async Task ChangeStatusAsync(
           int ticketId,
           Status newStatus,
           int changedById,
           DateTimeOffset? changedAt = null)
        {
            var ticket = await _ticketRepo.GetByIdAsync(ticketId);
            if (ticket == null)
                throw new NotFoundException($"Заявка с ID={ticketId} не найдена.");

            var employee = await _employeeRepo.GetByIdAsync(changedById);
            if (employee == null || employee.IsDeleted)
                throw new NotFoundException($"Сотрудник с ID={changedById} не найден или удалён.");

            // Проверка матрицы переходов (требование A3, B4, C1, C4)
            if (!_transitionValidator.IsTransitionAllowed(ticket.Status, newStatus))
                throw new DomainException($"Недопустимый переход статуса из {ticket.Status} в {newStatus}.");

            var historyEntry = new StatusHistoryItem
            {
                TicketId = ticket.Id,
                FromStatus = ticket.Status,
                ToStatus = newStatus,
                ChangedAt = changedAt ?? DateTimeOffset.UtcNow,
                ChangedById = changedById
            };

            ticket.Status = newStatus;
            ticket.StatusHistory.Add(historyEntry);

            await _ticketRepo.ChangeStatusWithHistoryAsync(ticket, historyEntry);
        }

        // МЕТОД 4: Получение списка просроченных заявок
        public async Task<List<TicketItem>> GetOverdueTicketsAsync(DateTimeOffset? currentTime = null)
        {
            var now = currentTime ?? DateTimeOffset.UtcNow;
            var allTickets = await _ticketRepo.GetAllAsync();

            return allTickets
                .Where(t => t.DueAt < now
                            && t.Status != Status.Resolved
                            && t.Status != Status.Closed
                            && t.Status != Status.Cancelled)
                .OrderBy(t => t.DueAt).ToList();
        }

        // МЕТОД 5: Расчёт статистики (по статусам, среднее время решения, просроченные)
        public async Task<TicketStatistics> GetStatisticsAsync(DateTimeOffset? currentTime = null)
        {
            var now = currentTime ?? DateTimeOffset.UtcNow;
            var allTickets = await _ticketRepo.GetAllAsync();

            var stats = new TicketStatistics();

            // Инициализируем все 5 статусов нулями (чтобы при пустом списке не было ошибок)
            foreach (Status status in Enum.GetValues(typeof(Status)))
            {
                stats.CountByStatus[status] = 0;
            }

            var resolutionDurations = new List<TimeSpan>();

            // Цикл подсчёта (удобен для задачи отладки B3: Hit Count + Tracepoint)
            foreach (var ticket in allTickets)
            {
                stats.CountByStatus[ticket.Status]++;

                if (ticket.DueAt < now
                    && ticket.Status != Status.Resolved
                    && ticket.Status != Status.Closed
                    && ticket.Status != Status.Cancelled)
                {
                    stats.OverdueCount++;
                }

                // Считаем время решения по истории перехода в Resolved
                var resolvedEntry = ticket.StatusHistory
                    .FirstOrDefault(h => h.ToStatus == Status.Resolved);

                if (resolvedEntry != null && resolvedEntry.ChangedAt >= ticket.CreatedAt)
                {
                    resolutionDurations.Add(resolvedEntry.ChangedAt - ticket.CreatedAt);
                }
            }

            if (resolutionDurations.Count > 0)
            {
                double avgTicks = resolutionDurations.Average(d => d.Ticks);
                stats.AverageResolutionTime = TimeSpan.FromTicks((long)avgTicks);
            }

            return stats;
        }

        // МЕТОД 6: Мягкое удаление сотрудника (с запретом при наличии незакрытых заявок)
        public async Task SoftDeleteEmployeeAsync(int employeeId)
        {
            var employee = await _employeeRepo.GetByIdAsync(employeeId);
            if (employee == null || employee.IsDeleted)
                throw new NotFoundException($"Сотрудник с ID={employeeId} не найден или уже удалён.");

            bool hasOpenTickets = await _ticketRepo.HasOpenTicketsForEmployeeAsync(employeeId);
            if (hasOpenTickets)
                throw new DomainException("Нельзя удалить сотрудника, так как на него назначены незакрытые заявки.");

            await _employeeRepo.SoftDeleteAsync(employeeId);
        }
    }
}
