
using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace ServiceDesk
{
    internal class StatisticsForm : Form
    {
        private readonly Label[] values = new Label[6];
        private readonly ProgressBar[] bars = new ProgressBar[5];
        private readonly Label[] counts = new Label[5];

        private readonly string[] statuses =
        {
            "Нова",
            "Призначена",
            "В роботі",
            "Виконана",
            "Закрита"
        };

        public StatisticsForm()
        {
            Text = "Service Desk — Статистика";
            Size = new Size(1000, 700);
            MinimumSize = new Size(850, 650);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(240, 244, 248);
            Font = new Font("Segoe UI", 11);

            Label header = new Label
            {
                Text = "Статистика заявок",
                Dock = DockStyle.Top,
                Height = 65,
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 20, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            };

            TableLayoutPanel cards = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 220,
                ColumnCount = 3,
                RowCount = 2,
                Padding = new Padding(10)
            };

            for (int i = 0; i < 3; i++)
                cards.ColumnStyles.Add(
                    new ColumnStyle(SizeType.Percent, 33.33f));

            for (int i = 0; i < 2; i++)
                cards.RowStyles.Add(
                    new RowStyle(SizeType.Percent, 50));

            string[] names =
            {
                "Усього заявок",
                "Нові заявки",
                "В роботі",
                "Виконані та закриті",
                "Прострочені",
                "Дотримання SLA"
            };

            Color[] colors =
            {
                Color.SlateGray,
                Color.RoyalBlue,
                Color.DarkOrange,
                Color.SeaGreen,
                Color.Firebrick,
                Color.SeaGreen
            };

            for (int i = 0; i < names.Length; i++)
            {
                Panel card = new Panel
                {
                    Dock = DockStyle.Fill,
                    BackColor = Color.White,
                    Margin = new Padding(6)
                };

                Label name = new Label
                {
                    Text = names[i],
                    Dock = DockStyle.Top,
                    Height = 30,
                    TextAlign = ContentAlignment.MiddleCenter
                };

                values[i] = new Label
                {
                    Text = "0",
                    Dock = DockStyle.Fill,
                    ForeColor = colors[i],
                    Font = new Font("Segoe UI", 25, FontStyle.Bold),
                    TextAlign = ContentAlignment.MiddleCenter
                };

                card.Controls.Add(values[i]);
                card.Controls.Add(name);

                cards.Controls.Add(card, i % 3, i / 3);
            }

            TableLayoutPanel chart = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 6,
                Padding = new Padding(20)
            };

            chart.ColumnStyles.Add(
                new ColumnStyle(SizeType.Absolute, 150));

            chart.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 100));

            chart.ColumnStyles.Add(
                new ColumnStyle(SizeType.Absolute, 60));

            Label chartTitle = new Label
            {
                Text = "Розподіл заявок за статусами",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 14, FontStyle.Bold)
            };

            chart.Controls.Add(chartTitle, 0, 0);
            chart.SetColumnSpan(chartTitle, 3);

            for (int i = 0; i < 6; i++)
                chart.RowStyles.Add(
                    new RowStyle(SizeType.Percent, 100f / 6));

            for (int i = 0; i < statuses.Length; i++)
            {
                Label statusLabel = new Label
                {
                    Text = statuses[i],
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleLeft
                };

                bars[i] = new ProgressBar
                {
                    Dock = DockStyle.Fill,
                    Minimum = 0,
                    Maximum = 100,
                    Margin = new Padding(5, 10, 5, 10)
                };

                counts[i] = new Label
                {
                    Text = "0",
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter
                };

                chart.Controls.Add(statusLabel, 0, i + 1);
                chart.Controls.Add(bars[i], 1, i + 1);
                chart.Controls.Add(counts[i], 2, i + 1);
            }

            Button refreshButton = new Button
            {
                Text = "Оновити статистику",
                Dock = DockStyle.Bottom,
                Height = 45,
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            refreshButton.FlatAppearance.BorderSize = 0;
            refreshButton.Click += (sender, e) => LoadStatistics();

            Controls.Add(chart);
            Controls.Add(cards);
            Controls.Add(refreshButton);
            Controls.Add(header);

            Shown += (sender, e) => LoadStatistics();
        }

        private void LoadStatistics()
        {
            try
            {
                if (Database.CurrentUserRole != "admin")
                {
                    MessageBox.Show("Доступ заборонено.");
                    Close();
                    return;
                }

                DataTable table = Database.GetTickets();

                int total = table.Rows.Count;
                int[] statusCounts = new int[5];

                int overdue = 0;
                int completed = 0;
                int evaluated = 0;
                int onTime = 0;

                foreach (DataRow row in table.Rows)
                {
                    string status =
                        Convert.ToString(row["status"]) ?? "";

                    int index = Array.IndexOf(statuses, status);

                    if (index >= 0)
                        statusCounts[index]++;

                    bool isCompleted =
                        status == "Виконана" ||
                        status == "Закрита";

                    DateTime? deadline =
                        row.IsNull("deadline")
                        ? null
                        : Convert.ToDateTime(row["deadline"]);

                    DateTime? completedAt =
                        row.IsNull("completed_at")
                        ? null
                        : Convert.ToDateTime(row["completed_at"]);

                    if (isCompleted)
                    {
                        completed++;

                        if (deadline.HasValue &&
                            completedAt.HasValue)
                        {
                            evaluated++;

                            if (completedAt.Value <= deadline.Value)
                                onTime++;
                        }
                    }
                    else if (deadline.HasValue &&
                             DateTime.Now > deadline.Value)
                    {
                        overdue++;
                    }
                }

                values[0].Text = total.ToString();
                values[1].Text = statusCounts[0].ToString();
                values[2].Text = statusCounts[2].ToString();
                values[3].Text = completed.ToString();
                values[4].Text = overdue.ToString();

                values[5].Text = evaluated == 0
                    ? "—"
                    : (100.0 * onTime / evaluated)
                        .ToString("0.#") + "%";

                for (int i = 0; i < statuses.Length; i++)
                {
                    counts[i].Text = statusCounts[i].ToString();

                    bars[i].Value = total == 0
                        ? 0
                        : (int)(100.0 * statusCounts[i] / total);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Помилка завантаження статистики:\n" +
                    ex.Message,
                    "Помилка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}
