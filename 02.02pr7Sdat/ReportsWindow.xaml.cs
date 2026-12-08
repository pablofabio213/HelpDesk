using _02._02pr7Sdat.Model;
using HelpDesk.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace _02._02pr7Sdat
{
    /// <summary>
    /// Логика взаимодействия для ReportsWindow.xaml
    /// </summary>
    public partial class ReportsWindow : Window
    {
        public ReportsWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            LoadReports();
        }

        private void LoadReports()
        {
            using var db = new _02pr7Context();
            var now = DateTime.UtcNow;

            var allTickets = db.Tickets.ToList();

            // 1. Количество заявок по каждому из 5 статусов
            var statusStats = Enum.GetNames(typeof(Status))
                .Select(st => new
                {
                    Status = st,
                    Count = allTickets.Count(t => t.Status == st)
                })
                .ToList();

            StatusStatsDataGrid.ItemsSource = statusStats;

            // 2. Среднее время решения (по истории перехода в Resolved)
            var resolvedHistory = db.TicketStatusHistories
                .Where(h => h.ToStatus == Status.Resolved.ToString())
                .ToList();

            var durations = new List<TimeSpan>();
            foreach (var h in resolvedHistory)
            {
                var ticket = allTickets.FirstOrDefault(t => t.Id == h.TicketId);
                if (ticket != null && h.ChangedAt >= ticket.CreatedAt)
                {
                    durations.Add(h.ChangedAt - ticket.CreatedAt);
                }
            }

            if (durations.Count > 0)
            {
                var avg = TimeSpan.FromTicks((long)durations.Average(d => d.Ticks));
                AvgTimeLabel.Content = $"{(int)avg.TotalHours} ч. {avg.Minutes} мин.";
            }
            else
            {
                AvgTimeLabel.Content = "Нет решённых заявок";
            }

            // 3. Просроченные заявки (DueAt < now и статус не завершён)
            var overdueList = allTickets
                .Where(t => t.DueAt < now
                            && t.Status != Status.Resolved.ToString()
                            && t.Status != Status.Closed.ToString()
                            && t.Status != Status.Cancelled.ToString())
                .OrderBy(t => t.DueAt)
                .Select(t => new
                {
                    t.Id,
                    t.Title,
                    t.Priority,
                    t.Status,
                    ExecutorName = t.EmployeesId == null
                        ? "Не назначен"
                        : db.Employees
                            .Where(e => e.Id == t.EmployeesId)
                            .Select(e => e.LastName + " " + e.Name)
                            .FirstOrDefault(),
                    t.DueAt
                })
                .ToList();

            OverdueCountLabel.Content = overdueList.Count.ToString();
            OverdueTicketsDataGrid.ItemsSource = overdueList;
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadReports();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
