
using HelpDesk.Core;
using Xunit;

namespace HelpDesk.Tests.Unit
{
    public class TicketServiceTests
    {
        private readonly FakeTicketRepository ticketRepo = new();
        private readonly FakeEmployeeRepository employeeRepo = new();
        private readonly FakeEquipmentRepository equipmentRepo = new();
        private readonly TicketService service;

        public TicketServiceTests()
        {
            employeeRepo.Employees.Add(new EmployeeItem
            {
                Id = 1,
                LastName = "Иванов",
                Name = "Иван"
            });

            employeeRepo.Employees.Add(new EmployeeItem
            {
                Id = 2,
                LastName = "Петров",
                Name = "Пётр"
            });

            equipmentRepo.Equipment.Add(new EquipmentItem
            {
                Id = 1,
                Name = "Компьютер"
            });

            service = new TicketService(
                ticketRepo,
                employeeRepo,
                equipmentRepo);
        }

        [Fact]
        public async Task CreateTicketAsync_ValidData_CreatesTicket()
        {
            var id = await service.CreateTicketAsync(
                1, 1, "Не работает компьютер",
                "Не включается", Priority.Normal);

            Assert.Equal(1, id);
            Assert.NotNull(ticketRepo.CreatedTicket);
            Assert.Equal(Status.New, ticketRepo.CreatedTicket!.Status);
        }

        [Fact]
        public async Task CreateTicketAsync_EmptyTitle_ThrowsDomainException()
        {
            await Assert.ThrowsAsync<DomainException>(() =>
                service.CreateTicketAsync(
                    1, 1, " ", "Описание", Priority.Normal));
        }

        [Fact]
        public async Task CreateTicketAsync_LongTitle_ThrowsDomainException()
        {
            await Assert.ThrowsAsync<DomainException>(() =>
                service.CreateTicketAsync(
                    1, 1, new string('A', 201),
                    "Описание", Priority.Normal));
        }

        [Fact]
        public async Task CreateTicketAsync_LongDescription_ThrowsDomainException()
        {
            await Assert.ThrowsAsync<DomainException>(() =>
                service.CreateTicketAsync(
                    1, 1, "Заявка",
                    new string('A', 2001), Priority.Normal));
        }

        [Fact]
        public async Task CreateTicketAsync_DeletedAuthor_ThrowsNotFoundException()
        {
            employeeRepo.Employees[0].IsDeleted = true;

            await Assert.ThrowsAsync<NotFoundException>(() =>
                service.CreateTicketAsync(
                    1, 1, "Заявка", "Описание", Priority.Normal));
        }

        [Fact]
        public async Task CreateTicketAsync_DeletedEquipment_ThrowsNotFoundException()
        {
            equipmentRepo.Equipment[0].IsDeleted = true;

            await Assert.ThrowsAsync<NotFoundException>(() =>
                service.CreateTicketAsync(
                    1, 1, "Заявка", "Описание", Priority.Normal));
        }

        [Fact]
        public async Task CreateTicketAsync_InvalidPriority_ThrowsDomainException()
        {
            await Assert.ThrowsAsync<DomainException>(() =>
                service.CreateTicketAsync(
                    1, 1, "Заявка", "Описание", (Priority)999));
        }

        [Fact]
        public async Task AssignExecutorAsync_ValidData_AssignsExecutor()
        {
            ticketRepo.Tickets.Add(new TicketItem
            {
                Id = 1,
                Status = Status.New
            });

            await service.AssignExecutorAsync(1, 2);

            Assert.Equal(2, ticketRepo.Tickets[0].EmployeesId);
        }

        [Fact]
        public async Task ChangeStatusAsync_ValidTransition_ChangesStatus()
        {
            ticketRepo.Tickets.Add(new TicketItem
            {
                Id = 1,
                Status = Status.New
            });

            await service.ChangeStatusAsync(1, Status.InProgress, 1);

            Assert.Equal(Status.InProgress, ticketRepo.Tickets[0].Status);
            Assert.Single(ticketRepo.Tickets[0].StatusHistory);
        }

        [Fact]
        public async Task ChangeStatusAsync_InvalidTransition_ThrowsDomainException()
        {
            ticketRepo.Tickets.Add(new TicketItem
            {
                Id = 1,
                Status = Status.New
            });

            await Assert.ThrowsAsync<DomainException>(() =>
                service.ChangeStatusAsync(1, Status.Closed, 1));
        }

        [Fact]
        public async Task GetOverdueTicketsAsync_ReturnsOnlyOverdueActiveTickets()
        {
            var now = DateTimeOffset.UtcNow;

            ticketRepo.Tickets.Add(new TicketItem
            {
                Id = 1,
                Status = Status.New,
                DueAt = now.AddHours(-2)
            });

            ticketRepo.Tickets.Add(new TicketItem
            {
                Id = 2,
                Status = Status.Resolved,
                DueAt = now.AddHours(-2)
            });

            ticketRepo.Tickets.Add(new TicketItem
            {
                Id = 3,
                Status = Status.New,
                DueAt = now.AddHours(2)
            });

            var result = await service.GetOverdueTicketsAsync(now);

            Assert.Single(result);
            Assert.Equal(1, result[0].Id);
        }

        [Fact]
        public async Task SoftDeleteEmployeeAsync_WithoutOpenTickets_DeletesEmployee()
        {
            await service.SoftDeleteEmployeeAsync(1);

            Assert.True(employeeRepo.Employees[0].IsDeleted);
        }

        [Fact]
        public async Task SoftDeleteEmployeeAsync_WithOpenTickets_ThrowsDomainException()
        {
            ticketRepo.Tickets.Add(new TicketItem
            {
                Id = 1,
                EmployeesId = 1,
                Status = Status.InProgress
            });

            await Assert.ThrowsAsync<DomainException>(() =>
                service.SoftDeleteEmployeeAsync(1));
        }
    }
}
