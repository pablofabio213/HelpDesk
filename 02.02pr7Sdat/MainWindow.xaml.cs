using _02._02pr7Sdat.Model;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using HelpDesk;

namespace _02._02pr7Sdat
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        _02pr7Context _dataBase = new _02pr7Context();

        private void TicketsDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (TicketsDataGrid.SelectedItem == null) return;

            dynamic selectedRow = TicketsDataGrid.SelectedItem;

            var window = new TicketEditWindow
            {
                Owner = this,
                TicketId = selectedRow.Id
            };

            if (window.ShowDialog() == true)
            {
                LoadTickets();
            }
        }

        private void SeadchFulterButton_Click(object sender, RoutedEventArgs e)
        {
            LoadTickets();
        }

        private void ResetFulterButton_Click(object sender, RoutedEventArgs e)
        {
            FilterComboBox.SelectedIndex = 0;
            PriorityFilterComboBox.SelectedIndex = 0;
            EmployeeFilterComboBox.SelectedIndex = -1;
            DateFromPicker.SelectedDate = null;
            DateToPicker.SelectedDate = null;
            LoadTickets();
        }

        private void CreatedTicketsButton_Click(object sender, RoutedEventArgs e)
        {
            var window = new CreateTicketWindow { Owner = this };
            if (window.ShowDialog() == true)
            {
                LoadTickets();
            }
        }

        private void TicketsDataGrid_Loaded(object sender, RoutedEventArgs e)
        {
            FilterComboBox.ItemsSource = new List<string> { "Все", "New", "InProgress", "Resolved", "Closed", "Cancelled" };
            FilterComboBox.SelectedIndex = 0;

            PriorityFilterComboBox.ItemsSource = new List<string> { "Все", "Low", "Normal", "High", "Critical" };
            PriorityFilterComboBox.SelectedIndex = 0;

            EmployeeFilterComboBox.ItemsSource = _dataBase.Employees.Where(emp => !emp.IsDeleted).ToList();

            // 2. Подгружаем заявки в DataGrid
            LoadTickets();
        }

        private void LoadTickets()
        {
            var query = _dataBase.Tickets.AsQueryable();

            // Фильтр по статусу
            if (FilterComboBox.SelectedItem is string status && status != "Все")
            {
                query = query.Where(t => t.Status == status);
            }

            // Фильтр по приоритету
            if (PriorityFilterComboBox.SelectedItem is string priority && priority != "Все")
            {
                query = query.Where(t => t.Priority == priority);
            }

            // Фильтр по исполнителю
            if (EmployeeFilterComboBox.SelectedValue is int empId)
            {
                query = query.Where(t => t.EmployeesId == empId);
            }

            // Фильтр по периоду
            if (DateFromPicker.SelectedDate.HasValue)
            {
                var fromUtc = DateTime.SpecifyKind(DateFromPicker.SelectedDate.Value.Date, DateTimeKind.Utc);
                query = query.Where(t => t.CreatedAt >= fromUtc);
            }

            if (DateToPicker.SelectedDate.HasValue)
            {
                var toUtc = DateTime.SpecifyKind(DateToPicker.SelectedDate.Value.Date.AddDays(1), DateTimeKind.Utc);
                query = query.Where(t => t.CreatedAt < toUtc);
            }

            // Получаем реальные имена вместо ID
            var result = query
                .OrderByDescending(t => t.Id)
                .Select(t => new
                {
                    t.Id,
                    AuthorName = _dataBase.Employees
                        .Where(e => e.Id == t.AuthorId)
                        .Select(e => e.LastName + " " + e.Name)
                        .FirstOrDefault(),
                    EquipmentName = _dataBase.Equipment
                        .Where(eq => eq.Id == t.EquipmentId)
                        .Select(eq => eq.Name)
                        .FirstOrDefault(),
                    ExecutorName = t.EmployeesId == null
                        ? "Не назначен"
                        : _dataBase.Employees
                            .Where(e => e.Id == t.EmployeesId)
                            .Select(e => e.LastName + " " + e.Name)
                            .FirstOrDefault(),
                    t.Title,
                    t.Description,
                    t.Priority,
                    t.Status,
                    t.CreatedAt,
                    t.DueAt
                })
                .ToList();

            TicketsDataGrid.ItemsSource = result.ToList();
        }


        private void ReportsButton_Click(object sender, RoutedEventArgs e)
        {
            var window = new ReportsWindow { Owner = this };
            window.ShowDialog();
        }

        private void ChangeStatusButton_Click(object sender, RoutedEventArgs e)
        {
            if (TicketsDataGrid.SelectedItem == null)
            {
                MessageBox.Show("Выберите заявку из списка.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            dynamic selectedRow = TicketsDataGrid.SelectedItem;
            var window = new ChangeStatusWindow
            {
                Owner = this,
                TicketId = selectedRow.Id
            };

            if (window.ShowDialog() == true)
            {
                LoadTickets();
            }
        }
    }
}