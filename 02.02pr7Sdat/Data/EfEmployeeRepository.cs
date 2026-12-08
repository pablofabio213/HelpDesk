using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using _02._02pr7Sdat.Model;
using HelpDesk.Core;
using Microsoft.EntityFrameworkCore;

namespace _02._02pr7Sdat.Data
{
    public class EfEmployeeRepository : IEmployeeRepository
    {
        public async Task<EmployeeItem?> GetByIdAsync(int id)
        {
            using var db = new _02pr7Context();
            var emp = await db.Employees.FirstOrDefaultAsync(e => e.Id == id);
            if (emp == null) return null;

            return new EmployeeItem
            {
                Id = emp.Id,
                LastName = emp.LastName,
                Name = emp.Name,
                Surname = emp.Surname,
                Position = emp.Position,
                Department = emp.Department,
                IsDeleted = emp.IsDeleted
            };
        }

        public async Task<List<EmployeeItem>> GetActiveAsync()
        {
            using var db = new _02pr7Context();
            return await db.Employees
                .Where(e => !e.IsDeleted)
                .OrderBy(e => e.LastName)
                .Select(e => new EmployeeItem
                {
                    Id = e.Id,
                    LastName = e.LastName,
                    Name = e.Name,
                    Surname = e.Surname,
                    Position = e.Position,
                    Department = e.Department,
                    IsDeleted = e.IsDeleted
                })
                .ToListAsync();
        }

        public async Task SoftDeleteAsync(int id)
        {
            using var db = new _02pr7Context();
            using var transaction = await db.Database.BeginTransactionAsync();

            var emp = await db.Employees.FirstOrDefaultAsync(e => e.Id == id);
            if (emp != null)
            {
                emp.IsDeleted = true;
                await db.SaveChangesAsync();
            }

            await transaction.CommitAsync();
        }
    }
}
