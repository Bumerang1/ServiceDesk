
using System;
using System.Drawing;
using System.Windows.Forms;
using MySqlConnector;

namespace ServiceDesk
{
    internal class LoginForm : Form
    {
        private readonly TextBox usernameBox = new();
        private readonly TextBox passwordBox = new();

        public int UserId { get; private set; }
        public string FullName { get; private set; } = "";
        public string UserRole { get; private set; } = "";

        public LoginForm()
        {
            Text = "Service Desk — Авторизація";
            ClientSize = new Size(420, 350);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.FromArgb(240, 244, 248);
            Font = new Font("Segoe UI", 11);

            Label header = new Label
            {
                Text = "Service Desk",
                Location = new Point(0, 0),
                Size = new Size(420, 75),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 24, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            };

            Label subtitle = new Label
            {
                Text = "Вхід до системи IT-підтримки",
                Location = new Point(20, 90),
                Size = new Size(380, 30),
                TextAlign = ContentAlignment.MiddleCenter
            };

            Label usernameLabel = new Label
            {
                Text = "Логін",
                Location = new Point(50, 130),
                AutoSize = true
            };

            usernameBox.Location = new Point(50, 155);
            usernameBox.Width = 320;
            usernameBox.MaxLength = 50;
            usernameBox.PlaceholderText = "Введіть логін";

            Label passwordLabel = new Label
            {
                Text = "Пароль",
                Location = new Point(50, 195),
                AutoSize = true
            };

            passwordBox.Location = new Point(50, 220);
            passwordBox.Width = 320;
            passwordBox.UseSystemPasswordChar = true;

            Button loginButton = new Button
            {
                Text = "Увійти",
                Location = new Point(50, 275),
                Size = new Size(320, 45),
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };

            loginButton.FlatAppearance.BorderSize = 0;
            loginButton.Click += Login;

            Controls.AddRange(new Control[]
            {
                header,
                subtitle,
                usernameLabel,
                usernameBox,
                passwordLabel,
                passwordBox,
                loginButton
            });

            AcceptButton = loginButton;
        }

        private void Login(object? sender, EventArgs e)
        {
            string username = usernameBox.Text.Trim();
            string password = passwordBox.Text;

            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Введіть логін та пароль!");
                return;
            }

            try
            {
                using var connection = Database.GetConnection();
                connection.Open();

                string sql = @"SELECT id, password_hash,
                               full_name, role
                               FROM users
                               WHERE username = @username
                               LIMIT 1";

                using var command =
                    new MySqlCommand(sql, connection);

                command.Parameters.AddWithValue(
                    "@username", username);

                using var reader = command.ExecuteReader();

                if (!reader.Read())
                {
                    ShowLoginError();
                    return;
                }

                string hash = reader.GetString("password_hash");

                if (!BCrypt.Net.BCrypt.Verify(password, hash))
                {
                    ShowLoginError();
                    return;
                }

                UserId = reader.GetInt32("id");
                FullName = reader.GetString("full_name");
                UserRole = reader.GetString("role");

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception)
            {
                MessageBox.Show(
                    "Не вдалося виконати вхід. Перевірте підключення до бази даних.",
                    "Помилка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void ShowLoginError()
        {
            MessageBox.Show(
                "Неправильний логін або пароль!",
                "Помилка авторизації",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            passwordBox.Clear();
            passwordBox.Focus();
        }
    }
}
