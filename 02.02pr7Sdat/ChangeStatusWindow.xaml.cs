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
    /// Логика взаимодействия для ChangeStatusWindow.xaml
    /// </summary>
    public partial class ChangeStatusWindow : Window
    {
        public ChangeStatusWindow()
        {
            InitializeComponent();
        }

        public int TicketId { get; set; }
        public bool IsChanged { get; private set; }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            NewStatusComboBox.ItemsSource = Enum.GetValues(typeof(Status));

            using var db = new _02pr7Context();
            ChangedByComboBox.ItemsSource = db.Employees.Where(emp => !emp.IsDeleted).ToList();

            LoadData();
        }

        private void LoadData()
        {
            using var db = new _02pr7Context();
            var ticket = db.Tickets.FirstOrDefault(t => t.Id == TicketId);
            if (ticket == null) return;

            HeaderLabel.Content = $"Заявка {ticket.Id}: {ticket.Title}";
            CurrentStatusLabel.Content = $"Текущий статус: {ticket.Status}";

            // История статусов
            HistoryDataGrid.ItemsSource = db.TicketStatusHistories
                .Where(h => h.TicketId == TicketId)
                .OrderByDescending(h => h.ChangedAt)
                .Select(h => new
                {
                    h.ChangedAt,
                    FromStatus = h.FromStatus ?? "—",
                    h.ToStatus,
                    EmployeeName = db.Employees
                        .Where(e => e.Id == h.ChangedById)
                        .Select(e => e.LastName + " " + e.Name)
                        .FirstOrDefault()
                })
                .ToList();

            // Комментарии
            CommentsDataGrid.ItemsSource = db.Comments
                .Where(c => c.TicketId == TicketId)
                .OrderByDescending(c => c.CreatedAt)
                .Select(c => new
                {
                    c.CreatedAt,
                    AuthorName = db.Employees
                        .Where(e => e.Id == c.AuthorId)
                        .Select(e => e.LastName + " " + e.Name)
                        .FirstOrDefault(),
                    c.Text
                })
                .ToList();
        }

        private void ApplyStatusButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (NewStatusComboBox.SelectedItem is not Status newStatus ||
                    ChangedByComboBox.SelectedValue is not int changedById)
                {
                    MessageBox.Show("Выберите новый статус и сотрудника.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                using var db = new _02pr7Context();
                var ticket = db.Tickets.FirstOrDefault(t => t.Id == TicketId);
                if (ticket == null)
                    throw new NotFoundException("Заявка не найдена.");

                var currentStatus = Enum.Parse<Status>(ticket.Status);
                var validator = new StatusTransitionValidator();

                // Проверка по матрице переходов из HelpDesk.Core
                if (!validator.IsTransitionAllowed(currentStatus, newStatus))
                    throw new DomainException($"Недопустимый переход статуса из {currentStatus} в {newStatus}.");

                using var transaction = db.Database.BeginTransaction();

                var history = new TicketStatusHistory
                {
                    TicketId = ticket.Id,
                    FromStatus = ticket.Status,
                    ToStatus = newStatus.ToString(),
                    ChangedAt = DateTime.UtcNow,
                    ChangedById = changedById
                };

                ticket.Status = newStatus.ToString();
                db.TicketStatusHistories.Add(history);
                db.SaveChanges();

                transaction.Commit();

                IsChanged = true;
                LoadData();
                MessageBox.Show("Статус успешно обновлён.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (DomainException ex)
            {
                MessageBox.Show(ex.Message, "Недопустимый переход", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (NotFoundException ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Системная ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddCommentButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NewCommentTextBox.Text) || ChangedByComboBox.SelectedValue is not int authorId)
            {
                MessageBox.Show("Выберите сотрудника и введите текст комментария.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            using var db = new _02pr7Context();
            db.Comments.Add(new Comment
            {
                TicketId = TicketId,
                AuthorId = authorId,
                Text = NewCommentTextBox.Text.Trim(),
                CreatedAt = DateTime.UtcNow
            });
            db.SaveChanges();

            NewCommentTextBox.Clear();
            LoadData();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = IsChanged;
            Close();
        }
    }
}
