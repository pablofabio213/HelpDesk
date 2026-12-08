using System;
using System.Collections.Generic;

namespace _02._02pr7Sdat.Model;

public partial class Employee
{
    public int Id { get; set; }

    public string LastName { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string? Surname { get; set; }

    public string Position { get; set; } = null!;

    public string Department { get; set; } = null!;

    public bool IsDeleted { get; set; }

    public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();

    public virtual ICollection<Ticket> TicketAuthors { get; set; } = new List<Ticket>();

    public virtual ICollection<Ticket> TicketEmployees { get; set; } = new List<Ticket>();

    public virtual ICollection<TicketStatusHistory> TicketStatusHistories { get; set; } = new List<TicketStatusHistory>();
}
