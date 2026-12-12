
using System;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using MySqlConnector;

namespace ServiceDesk
{
    internal static class UserSetup
    {
        public static void CreateUsers()
        {
            using var connection = Database.GetConnection();
            connection.Open();

            using var transaction = connection.BeginTransaction();

            CreateUser(connection, transaction,
                "admin", "Адміністратор", "admin");

            CreateUser(connection, transaction,
                "specialist", "Інженер IT-підтримки", "specialist");

            CreateUser(connection, transaction,
                "user", "Користувач", "user");

            transaction.Commit();
        }

        private static void CreateUser(
            MySqlConnection connection,
            MySqlTransaction transaction,
            string username,
            string fullName,
            string role)
        {
            string checkSql = @"SELECT COUNT(*)
                                FROM users
                                WHERE username = @username";

            using var checkCommand =
                new MySqlCommand(checkSql, connection, transaction);

            checkCommand.Parameters.AddWithValue(
                "@username", username);

            int count = Convert.ToInt32(
                checkCommand.ExecuteScalar());

            if (count > 0)
                return;

            string password = RequestPassword(username);

            string hash = BCrypt.Net.BCrypt.HashPassword(password);

            string sql = @"INSERT INTO users
                           (username, password_hash, full_name, role)
                           VALUES
                           (@username, @password, @fullName, @role)";

            using var command =
                new MySqlCommand(sql, connection, transaction);

            command.Parameters.AddWithValue("@username", username);
            command.Parameters.AddWithValue("@password", hash);
            command.Parameters.AddWithValue("@fullName", fullName);
            command.Parameters.AddWithValue("@role", role);

            command.ExecuteNonQuery();
        }

        private static string RequestPassword(string username)
        {
            using Form dialog = new Form
            {
                Text = "Створення користувача",
                ClientSize = new Size(420, 200),
                StartPosition = FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                Font = new Font("Segoe UI", 11)
            };

            Label label = new Label
            {
                Text = "Створіть пароль для: " + username,
                Location = new Point(20, 20),
                AutoSize = true
            };

            TextBox passwordBox = new TextBox
            {
                Location = new Point(20, 60),
                Width = 380,
                UseSystemPasswordChar = true
            };

            Label hint = new Label
            {
                Text = "Мінімум 12 символів",
                Location = new Point(20, 95),
                AutoSize = true
            };

            Button saveButton = new Button
            {
                Text = "Зберегти",
                Location = new Point(20, 140),
                Size = new Size(380, 40)
            };

            saveButton.Click += (sender, e) =>
            {
                if (passwordBox.Text.Length < 12 ||
                    Encoding.UTF8.GetByteCount(passwordBox.Text) > 72 ||
                    string.IsNullOrWhiteSpace(passwordBox.Text))
                {
                    MessageBox.Show(
                        "Пароль має містити щонайменше 12 символів і не більше 72 байтів UTF-8.");
                    return;
                }

                dialog.DialogResult = DialogResult.OK;
            };

            dialog.Controls.AddRange(new Control[]
            {
                label,
                passwordBox,
                hint,
                saveButton
            });

            dialog.AcceptButton = saveButton;

            if (dialog.ShowDialog() != DialogResult.OK)
            {
                throw new OperationCanceledException(
                    "Створення користувачів скасовано.");
            }

            return passwordBox.Text;
        }
    }
}
