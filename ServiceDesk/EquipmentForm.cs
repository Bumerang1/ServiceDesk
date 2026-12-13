using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MySqlConnector;

namespace ServiceDesk
{
    internal class EquipmentForm : Form
    {
        private readonly DataGridView grid = new();
        private readonly TextBox inventory = new();
        private readonly TextBox equipmentName = new();
        private readonly ComboBox category = new();
        private readonly TextBox room = new();
        private readonly TextBox employee = new();

        public EquipmentForm()
        {
            Text = "Інвентаризація обладнання";
            Size = new Size(1100, 650);
            MinimumSize = new Size(900, 550);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 10);

            var panel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 180,
                Padding = new Padding(10),
                AutoScroll = true
            };

            inventory.MaxLength = 50;
            equipmentName.MaxLength = 150;
            room.MaxLength = 50;
            employee.MaxLength = 100;

            category.DropDownStyle =
                ComboBoxStyle.DropDownList;

            category.Items.AddRange(new object[]
            {
                "Комп'ютер",
                "Принтер",
                "Ліцензія ПЗ",
                "Інше"
            });

            category.SelectedIndex = 0;

            AddField(panel, "Інвентарний номер", inventory);
            AddField(panel, "Назва обладнання", equipmentName);
            AddField(panel, "Категорія", category);
            AddField(panel, "Кабінет", room);
            AddField(panel, "Співробітник", employee);

            var addButton = new Button
            {
                Text = "Додати",
                Width = 120,
                Height = 35,
                Enabled = Database.CurrentUserRole == "admin"
            };

            var refreshButton = new Button
            {
                Text = "Оновити",
                Width = 120,
                Height = 35
            };

            addButton.Click += (s, e) => AddEquipment();
            refreshButton.Click += (s, e) => LoadEquipment();

            panel.Controls.Add(addButton);
            panel.Controls.Add(refreshButton);

            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.SelectionMode =
                DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;
            grid.BackgroundColor = Color.White;

            Controls.Add(grid);
            Controls.Add(panel);

            Shown += (s, e) => LoadEquipment();
        }

        private void AddField(
            FlowLayoutPanel panel,
            string title,
            Control control)
        {
            var field = new Panel
            {
                Width = 195,
                Height = 65
            };

            var label = new Label
            {
                Text = title,
                Dock = DockStyle.Top,
                Height = 25
            };

            control.Dock = DockStyle.Bottom;
            control.Height = 30;

            field.Controls.Add(label);
            field.Controls.Add(control);
            panel.Controls.Add(field);
        }

        private void LoadEquipment()
        {
            try
            {
                using var connection =
                    Database.GetConnection();

                if (connection.State != ConnectionState.Open)
                    connection.Open();

                string sql = @"
                    SELECT id AS 'ID',
                    inventory_number AS 'Інвентарний номер',
                    name AS 'Назва',
                    category AS 'Категорія',
                    room AS 'Кабінет',
                    employee AS 'Співробітник'
                    FROM equipment
                    ORDER BY id DESC";

                using var adapter =
                    new MySqlDataAdapter(sql, connection);

                var table = new DataTable();
                adapter.Fill(table);
                grid.DataSource = table;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Помилка завантаження: " + ex.Message);
            }
        }

        private void AddEquipment()
        {
            if (Database.CurrentUserRole != "admin")
            {
                MessageBox.Show("Недостатньо прав доступу.");
                return;
            }

            if (string.IsNullOrWhiteSpace(inventory.Text) ||
                string.IsNullOrWhiteSpace(equipmentName.Text) ||
                string.IsNullOrWhiteSpace(room.Text) ||
                category.SelectedItem == null)
            {
                MessageBox.Show(
                    "Заповніть усі обов'язкові поля.");
                return;
            }

            try
            {
                using var connection =
                    Database.GetConnection();

                if (connection.State != ConnectionState.Open)
                    connection.Open();

                string sql = @"
                    INSERT INTO equipment
                    (inventory_number, name, category,
                     room, employee)
                    VALUES
                    (@number, @name, @category,
                     @room, @employee)";

                using var command =
                    new MySqlCommand(sql, connection);

                command.Parameters.AddWithValue(
                    "@number", inventory.Text.Trim());

                command.Parameters.AddWithValue(
                    "@name", equipmentName.Text.Trim());

                command.Parameters.AddWithValue(
                    "@category", category.Text);

                command.Parameters.AddWithValue(
                    "@room", room.Text.Trim());

                command.Parameters.AddWithValue(
                    "@employee", employee.Text.Trim());

                command.ExecuteNonQuery();

                inventory.Clear();
                equipmentName.Clear();
                room.Clear();
                employee.Clear();

                LoadEquipment();

                MessageBox.Show("Обладнання успішно додано!");
            }
            catch (MySqlException ex) when (ex.Number == 1062)
            {
                MessageBox.Show(
                    "Такий інвентарний номер вже існує.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Помилка збереження: " + ex.Message);
            }
        }
    }
}