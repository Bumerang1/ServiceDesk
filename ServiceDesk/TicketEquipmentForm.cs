using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MySqlConnector;

namespace ServiceDesk
{
    internal class TicketEquipmentForm : Form
    {
        private readonly int ticketId;
        private readonly CheckedListBox equipmentList = new();
        private readonly Button saveButton = new();

        public TicketEquipmentForm(int id)
        {
            ticketId = id;

            Text = $"Обладнання заявки №{ticketId}";
            Size = new Size(750, 500);
            MinimumSize = new Size(550, 350);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 11);
            BackColor = Color.FromArgb(240, 244, 248);

            var header = new Label
            {
                Text = $"Обладнання заявки №{ticketId}",
                Dock = DockStyle.Top,
                Height = 60,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 18, FontStyle.Bold)
            };

            var instruction = new Label
            {
                Text = "Позначте обладнання, пов'язане із заявкою:",
                Dock = DockStyle.Top,
                Height = 45,
                TextAlign = ContentAlignment.MiddleLeft
            };

            equipmentList.Dock = DockStyle.Fill;
            equipmentList.CheckOnClick = true;

            saveButton.Text = "Зберегти";
            saveButton.Dock = DockStyle.Bottom;
            saveButton.Height = 45;
            saveButton.BackColor = Color.FromArgb(37, 99, 235);
            saveButton.ForeColor = Color.White;
            saveButton.FlatStyle = FlatStyle.Flat;
            saveButton.Enabled = false;

            saveButton.Click += (s, e) => SaveEquipment();

            Controls.Add(equipmentList);
            Controls.Add(saveButton);
            Controls.Add(instruction);
            Controls.Add(header);

            Shown += (s, e) => LoadEquipment();
        }

        private class EquipmentItem
        {
            public int Id { get; set; }
            public string Name { get; set; } = "";

            public override string ToString()
            {
                return Name;
            }
        }

        private void LoadEquipment()
        {
            saveButton.Enabled = false;

            if (Database.CurrentUserRole != "admin")
            {
                MessageBox.Show("Недостатньо прав доступу.");
                Close();
                return;
            }

            try
            {
                equipmentList.Items.Clear();

                using var connection = Database.GetConnection();

                if (connection.State != ConnectionState.Open)
                    connection.Open();

                string sql = @"
                    SELECT e.id,
                           e.inventory_number,
                           e.name,
                           e.room,
                           CASE WHEN te.equipment_id IS NULL
                                THEN 0 ELSE 1 END AS linked
                    FROM equipment e
                    LEFT JOIN ticket_equipment te
                        ON e.id = te.equipment_id
                        AND te.ticket_id = @ticketId
                    ORDER BY e.name";

                using var command =
                    new MySqlCommand(sql, connection);

                command.Parameters.AddWithValue(
                    "@ticketId", ticketId);

                using var reader = command.ExecuteReader();

                while (reader.Read())
                {
                    var item = new EquipmentItem
                    {
                        Id = reader.GetInt32("id"),
                        Name =
                            reader.GetString("inventory_number") +
                            " | " +
                            reader.GetString("name") +
                            " | Кабінет " +
                            reader.GetString("room")
                    };

                    equipmentList.Items.Add(
                        item,
                        reader.GetInt32("linked") == 1);
                }

                saveButton.Enabled = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Помилка завантаження: " + ex.Message);
            }
        }

        private void SaveEquipment()
        {
            if (Database.CurrentUserRole != "admin" ||
                !saveButton.Enabled)
                return;

            try
            {
                using var connection = Database.GetConnection();

                if (connection.State != ConnectionState.Open)
                    connection.Open();

                using var transaction =
                    connection.BeginTransaction();

                using var deleteCommand = new MySqlCommand(
                    @"DELETE FROM ticket_equipment
                      WHERE ticket_id = @ticketId",
                    connection, transaction);

                deleteCommand.Parameters.AddWithValue(
                    "@ticketId", ticketId);

                deleteCommand.ExecuteNonQuery();

                foreach (var selected in equipmentList.CheckedItems)
                {
                    if (selected is not EquipmentItem item)
                        continue;

                    using var insertCommand = new MySqlCommand(
                        @"INSERT INTO ticket_equipment
                          (ticket_id, equipment_id)
                          VALUES (@ticketId, @equipmentId)",
                        connection, transaction);

                    insertCommand.Parameters.AddWithValue(
                        "@ticketId", ticketId);

                    insertCommand.Parameters.AddWithValue(
                        "@equipmentId", item.Id);

                    insertCommand.ExecuteNonQuery();
                }

                transaction.Commit();

                MessageBox.Show(
                    "Обладнання заявки успішно збережено!");

                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Помилка збереження: " + ex.Message);
            }
        }
    }
}