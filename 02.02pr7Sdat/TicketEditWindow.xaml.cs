using _02._02pr7Sdat.Data;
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
    /// Логика взаимодействия для TicketEditWindow.xaml
    /// </summary>
    public partial class TicketEditWindow : Window
    {
        public int? TicketId { get; set; }

        public TicketEditWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            using var db = new _02pr7Context();

            PriorityComboBox.ItemsSource = Enum.GetValues(typeof(Priority));
            PriorityComboBox.SelectedItem = Priority.Normal;

            var employees = db.Employees.Where(emp => !emp.IsDeleted).ToList();
            AuthorComboBox.ItemsSource = employees;
            if (employees.Count > 0) AuthorComboBox.SelectedIndex = 0;

            var executors = new List<Employee>
            {
                new Employee { Id = 0, LastName = "(Не назначен)" }
            };
            executors.AddRange(employees);
            ExecutorComboBox.ItemsSource = executors;
            ExecutorComboBox.SelectedIndex = 0;

            var equipment = db.Equipment.Where(eq => !eq.IsDeleted).ToList();
            EquipmentComboBox.ItemsSource = equipment;
            if (equipment.Count > 0) EquipmentComboBox.SelectedIndex = 0;

            var ticket = db.Tickets.FirstOrDefault(t => t.Id == TicketId.Value);

            if (ticket != null)
             {
                 AuthorComboBox.SelectedValue = ticket.AuthorId;
                 AuthorComboBox.IsEnabled = false;
                 EquipmentComboBox.SelectedValue = ticket.EquipmentId;
                 PriorityComboBox.SelectedItem = Enum.Parse<Priority>(ticket.Priority);
                 ExecutorComboBox.SelectedValue = ticket.EmployeesId ?? 0;
                 TitleTextBox.Text = ticket.Title;
                 DescriptionTextBox.Text = ticket.Description;
             }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (AuthorComboBox.SelectedValue is not int authorId ||
                    EquipmentComboBox.SelectedValue is not int equipmentId ||
                    PriorityComboBox.SelectedItem is not Priority priority)
                {
                    MessageBox.Show("Заполните обязательные поля.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Валидация по правилам HelpDesk.Core
                if (string.IsNullOrWhiteSpace(TitleTextBox.Text))
                    throw new DomainException("Title не может быть пустым.");
                if (TitleTextBox.Text.Length > 200)
                    throw new DomainException("Title не может превышать 200 символов.");
                if (DescriptionTextBox.Text?.Length > 2000)
                    throw new DomainException("Description не может превышать 2000 символов.");

                int? executorId = ExecutorComboBox.SelectedValue is int empId && empId > 0 ? empId : null;

                using var db = new _02pr7Context();

                if (TicketId.HasValue)
                {
                    // Редактирование
                    var ticket = db.Tickets.FirstOrDefault(t => t.Id == TicketId.Value);
                    if (ticket == null)
                        throw new NotFoundException("Заявка не найдена.");

                    ticket.EquipmentId = equipmentId;
                    ticket.Priority = priority.ToString();
                    ticket.EmployeesId = executorId;
                    ticket.Title = TitleTextBox.Text.Trim();
                    ticket.Description = DescriptionTextBox.Text;
                }
                else
                {
                    // Создание + расчёт SLA через SlaCalculator из HelpDesk.Core
                    var now = DateTimeOffset.UtcNow;
                    var sla = new SlaCalculator();

                    var newTicket = new Ticket
                    {
                        AuthorId = authorId,
                        EquipmentId = equipmentId,
                        EmployeesId = executorId,
                        Title = TitleTextBox.Text.Trim(),
                        Description = DescriptionTextBox.Text,
                        Priority = priority.ToString(),
                        Status = Status.New.ToString(),
                        CreatedAt = now.UtcDateTime,
                        DueAt = sla.CalculateSlaDeadline(now, priority).UtcDateTime
                    };

                    db.Tickets.Add(newTicket);
                }

                db.SaveChanges();
                DialogResult = true;
                Close();
            }
            catch (DomainException ex)
            {
                MessageBox.Show(ex.Message, "Ошибка проверки данных", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (NotFoundException ex)
            {
                MessageBox.Show(ex.Message, "Объект не найден", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Системная ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}

