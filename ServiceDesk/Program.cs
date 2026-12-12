
using System;
using System.Windows.Forms;

namespace ServiceDesk
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            try
            {
                UserSetup.CreateUsers();
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception)
            {
                MessageBox.Show(
                    "Не вдалося налаштувати користувачів. Перевірте підключення до бази даних.",
                    "Помилка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                return;
            }

            using var loginForm = new LoginForm();

            if (loginForm.ShowDialog() == DialogResult.OK)
            {
                Database.SetCurrentUser(
                    loginForm.UserId,
                    loginForm.FullName,
                    loginForm.UserRole);

                Application.Run(new Form1());
            }
        }
    }
}
