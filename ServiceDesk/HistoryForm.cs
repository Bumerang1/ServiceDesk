
using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace ServiceDesk
{
    internal class HistoryForm : Form
    {
        private readonly DataGridView history = new();

        public HistoryForm()
        {
            Text = "Service Desk — Історія змін";
            Size = new Size(1250, 650);
            MinimumSize = new Size(900, 450);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(240, 244, 248);
            Font = new Font("Segoe UI", 11);

            Label header = new Label
            {
                Text = "Історія змін заявок",
                Dock = DockStyle.Top,
                Height = 65,
                Font = new Font("Segoe UI", 20, FontStyle.Bold),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter
            };

            Button refreshButton = new Button
            {
                Text = "Оновити історію",
                Dock = DockStyle.Top,
                Height = 40,
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            refreshButton.FlatAppearance.BorderSize = 0;
            refreshButton.Click += (sender, e) => LoadHistory();

            history.Dock = DockStyle.Fill;
            history.ReadOnly = true;
            history.AllowUserToAddRows = false;
            history.AllowUserToDeleteRows = false;
            history.RowHeadersVisible = false;
            history.BackgroundColor = Color.White;
            history.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;

            history.SelectionMode =
                DataGridViewSelectionMode.FullRowSelect;

            history.EnableHeadersVisualStyles = false;
            history.ColumnHeadersHeight = 45;
            history.RowTemplate.Height = 40;
            history.DefaultCellStyle.WrapMode =
    DataGridViewTriState.True;

            history.AutoSizeRowsMode =
                DataGridViewAutoSizeRowsMode.AllCells;
            history.ColumnHeadersDefaultCellStyle.BackColor =
                Color.FromArgb(30, 41, 59);

            history.ColumnHeadersDefaultCellStyle.ForeColor =
                Color.White;

            history.AlternatingRowsDefaultCellStyle.BackColor =
                Color.FromArgb(241, 245, 249);

            Controls.Add(history);
            Controls.Add(refreshButton);
            Controls.Add(header);

            Shown += (sender, e) => LoadHistory();
        }


        private void LoadHistory()
        {
            try
            {
                history.DataSource = Database.GetHistory();

                foreach (DataGridViewColumn column in history.Columns)
                {
                    switch (column.Name)
                    {
                        case "id":
                            column.HeaderText = "№";
                            column.FillWeight = 30;
                            break;

                        case "ticket_id":
                            column.HeaderText = "№ заявки";
                            column.FillWeight = 55;
                            break;

                        case "user_name":
                            column.HeaderText = "Користувач";
                            break;

                        case "action":
                            column.HeaderText = "Дія";
                            break;

                        case "old_value":
                            column.HeaderText = "Старе значення";
                            break;

                        case "new_value":
                            column.HeaderText = "Нове значення";
                            break;

                        case "changed_at":
                            column.HeaderText = "Дата та час";
                            column.DefaultCellStyle.Format =
                                "dd.MM.yyyy HH:mm:ss";
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Помилка завантаження історії:\n" + ex.Message,
                    "Помилка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

    }
}
