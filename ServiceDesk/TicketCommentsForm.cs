using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MySqlConnector;

namespace ServiceDesk
{
    internal class TicketCommentsForm : Form
    {
        private readonly int ticketId;
        private readonly RichTextBox historyBox = new();
        private readonly RichTextBox commentBox = new();
        private readonly Button sendButton = new();

        public TicketCommentsForm(int id)
        {
            ticketId = id;

            Text = $"Коментарі до заявки №{ticketId}";
            Size = new Size(850, 650);
            MinimumSize = new Size(600, 450);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(240, 244, 248);
            Font = new Font("Segoe UI", 11);

            var header = new Label
            {
                Text = $"Переписка за заявкою №{ticketId}",
                Dock = DockStyle.Top,
                Height = 60,
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 18, FontStyle.Bold)
            };

            historyBox.Dock = DockStyle.Fill;
            historyBox.ReadOnly = true;
            historyBox.BackColor = Color.White;
            historyBox.Font = new Font("Segoe UI", 11);

            commentBox.Dock = DockStyle.Bottom;
            commentBox.Height = 100;
            commentBox.MaxLength = 4000;

            var label = new Label
            {
                Text = "Новий коментар:",
                Dock = DockStyle.Bottom,
                Height = 30
            };

            sendButton.Text = "Надіслати коментар";
            sendButton.Dock = DockStyle.Bottom;
            sendButton.Height = 45;
            sendButton.BackColor = Color.FromArgb(37, 99, 235);
            sendButton.ForeColor = Color.White;
            sendButton.FlatStyle = FlatStyle.Flat;
            sendButton.Enabled = false;

            sendButton.Click += (s, e) => AddComment();

            Controls.Add(historyBox);
            Controls.Add(label);
            Controls.Add(commentBox);
            Controls.Add(sendButton);
            Controls.Add(header);

            Shown += (s, e) => LoadComments();
        }

        private bool CanAccess(MySqlConnection connection)
        {
            using var command = new MySqlCommand(
                @"SELECT COUNT(*) FROM tickets
                  WHERE id = @ticketId
                  AND (
                      @role = 'admin'
                      OR (@role = 'specialist'
                          AND assigned_to = @userId)
                      OR (@role = 'user'
                          AND created_by = @userId)
                  )", connection);

            command.Parameters.AddWithValue(
                "@ticketId", ticketId);
            command.Parameters.AddWithValue(
                "@role", Database.CurrentUserRole);
            command.Parameters.AddWithValue(
                "@userId", Database.CurrentUserId);

            return Convert.ToInt32(
                command.ExecuteScalar()) > 0;
        }

        private void LoadComments()
        {
            sendButton.Enabled = false;
            historyBox.Clear();

            try
            {
                using var connection = Database.GetConnection();

                if (connection.State != ConnectionState.Open)
                    connection.Open();

                if (!CanAccess(connection))
                {
                    MessageBox.Show("Недостатньо прав доступу.");
                    Close();
                    return;
                }

                string sql = @"
                    SELECT c.comment_text,
                           c.created_at,
                           u.full_name
                    FROM ticket_comments c
                    INNER JOIN users u ON u.id = c.user_id
                    WHERE c.ticket_id = @ticketId
                    ORDER BY c.created_at, c.id";

                using var command =
                    new MySqlCommand(sql, connection);

                command.Parameters.AddWithValue(
                    "@ticketId", ticketId);

                using var reader = command.ExecuteReader();

                while (reader.Read())
                {
                    string author = reader.GetString("full_name");
                    string date = reader.GetDateTime("created_at")
                        .ToString("dd.MM.yyyy HH:mm");

                    historyBox.SelectionStart = historyBox.TextLength;
                    historyBox.SelectionColor = Color.RoyalBlue;

                    historyBox.AppendText(
                        $"[{date}] {author}\n");

                    historyBox.SelectionColor = Color.Black;

                    historyBox.AppendText(
                        reader.GetString("comment_text") +
                        "\n\n");
                }

                if (historyBox.TextLength == 0)
                {
                    historyBox.AppendText(
                        "Коментарів поки немає.");
                }

                historyBox.SelectionStart = historyBox.TextLength;
                historyBox.ScrollToCaret();

                sendButton.Enabled = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Помилка завантаження: " + ex.Message);
            }
        }

        private void AddComment()
        {
            string comment = commentBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(comment))
            {
                MessageBox.Show("Введіть текст коментаря!");
                return;
            }

            try
            {
                using var connection = Database.GetConnection();

                if (connection.State != ConnectionState.Open)
                    connection.Open();

                if (!CanAccess(connection))
                {
                    MessageBox.Show("Недостатньо прав доступу.");
                    return;
                }

                string sql = @"
                    INSERT INTO ticket_comments
                    (ticket_id, user_id, comment_text)
                    VALUES (@ticketId, @userId, @comment)";

                using var command =
                    new MySqlCommand(sql, connection);

                command.Parameters.AddWithValue(
                    "@ticketId", ticketId);

                command.Parameters.AddWithValue(
                    "@userId", Database.CurrentUserId);

                command.Parameters.AddWithValue(
                    "@comment", comment);

                command.ExecuteNonQuery();

                commentBox.Clear();
                LoadComments();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Помилка збереження: " + ex.Message);
            }
        }
    }
}