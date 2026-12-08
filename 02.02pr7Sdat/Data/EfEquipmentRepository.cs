using _02._02pr7Sdat.Model;
using HelpDesk.Core;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _02._02pr7Sdat.Data
{
    public class EfEquipmentRepository : IEquipmentRepository
    {
        public async Task<EquipmentItem?> GetByIdAsync(int id)
        {
            using var db = new _02pr7Context();
            var eq = await db.Equipment.FirstOrDefaultAsync(e => e.Id == id);
            if (eq == null) return null;

            return new EquipmentItem
            {
                Id = eq.Id,
                InventoryNumber = eq.InventoryNumber,
                Name = eq.Name,
                Department = eq.Department,
                IsDeleted = eq.IsDeleted
            };
        }

        public async Task<List<EquipmentItem>> GetActiveAsync()
        {
            using var db = new _02pr7Context();
            return await db.Equipment
                .Where(e => !e.IsDeleted)
                .OrderBy(e => e.Name)
                .Select(e => new EquipmentItem
                {
                    Id = e.Id,
                    InventoryNumber = e.InventoryNumber,
                    Name = e.Name,
                    Department = e.Department,
                    IsDeleted = e.IsDeleted
                })
                .ToListAsync();
        }
    }
}
