
using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace ServiceDesk
{
    public partial class Form1 : Form
    {
        private readonly DataGridView tickets = new();
        private readonly TextBox titleBox = new();
        private readonly TextBox searchBox = new();
        private readonly ComboBox priorityBox = new();
        private readonly ComboBox statusBox = new();
        private readonly ComboBox specialistBox = new();


        public Form1()
        {
            InitializeComponent();
            CreateInterface();

            Shown += (sender, e) =>
            {
                ConfigurePermissions();
                LoadTickets();
            };
            var slaTimer = new System.Windows.Forms.Timer();

            slaTimer.Interval = 60000;

            slaTimer.Tick += (sender, e) =>
            {
                if (Enabled && !IsDisposed)
                    tickets.Invalidate();
            };

            Shown += (sender, e) => slaTimer.Start();

            FormClosed += (sender, e) => slaTimer.Dispose();
            tickets.CellFormatting += (sender, e) =>
            {
                if (e.RowIndex < 0)
                    return;

                var row = tickets.Rows[e.RowIndex];
                if (tickets.Columns[e.ColumnIndex].Name == "SLA")
                {
                    if (Convert.ToString(e.Value) == "В межах терміну" &&
                        DateTime.TryParseExact(
                            Convert.ToString(row.Cells["Deadline"].Value),
                            "dd.MM.yyyy HH:mm",
                            System.Globalization.CultureInfo.InvariantCulture,
                            System.Globalization.DateTimeStyles.None,
                            out DateTime deadline))
                    {
                        if (DateTime.Now > deadline)
                        {
                            e.Value = "Прострочено";
                            e.CellStyle.BackColor = Color.LightCoral;
                            e.FormattingApplied = true;
                        }
                    }
                }

                string status =
                    Convert.ToString(row.Cells["Status"].Value) ?? "";

                if (status != "Нова" && status != "Призначена")
                    return;

                if (DateTime.TryParseExact(
                    Convert.ToString(row.Cells["Date"].Value),
                    "dd.MM.yyyy HH:mm",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None,
                    out DateTime createdAt))
                {
                    if (DateTime.Now > createdAt.AddHours(24))
                        e.CellStyle.BackColor = Color.LightCoral;
                }
            };
        }

        private void ConfigurePermissions()
        {
            string role = Database.CurrentUserRole;

            bool isAdmin = role == "admin";
            bool isSpecialist = role == "specialist";
            bool isUser = role == "user";

            foreach (Control control in Controls)
            {
                if (control is FlowLayoutPanel panel)
                {
                    foreach (Control item in panel.Controls)
                    {
                        if (item is Button button)
                        {
                            button.Enabled = button.Text switch
                            {
                                "Створити заявку" => isAdmin || isUser,
                                "Редагувати" => isAdmin,
                                "Видалити" => isAdmin,
                                "Призначити" => isAdmin,
                                "Змінити статус" => isAdmin || isSpecialist,
                                "Оновити" => true,
                                "Історія змін" => isAdmin,
                                "Статистика" => isAdmin,
                                "Обладнання" => isAdmin || isSpecialist,
                                "Обладнання заявки" => isAdmin,
                                "Коментарі" => true,
                                _ => false
                            };
                        }
                    }
                }
            }

            titleBox.ReadOnly = !(isAdmin || isUser);
            priorityBox.Enabled = isAdmin || isUser;
            specialistBox.Enabled = isAdmin;
            statusBox.Enabled = isAdmin || isSpecialist;

            specialistBox.Items.Clear();
            specialistBox.Items.Add("Не призначено");
            specialistBox.SelectedIndex = 0;

            if (isAdmin)
            {
                try
                {
                    DataTable specialists = Database.GetSpecialists();

                    foreach (DataRow row in specialists.Rows)
                    {
                        specialistBox.Items.Add(
                            Convert.ToString(row["full_name"]) ?? "");
                    }
                }
                catch (Exception ex)
                {
                    ShowError(ex);
                }
            }

            string roleName = role switch
            {
                "admin" => "Адміністратор",
                "specialist" => "Спеціаліст",
                "user" => "Користувач",
                _ => "Невідома роль"
            };

            foreach (Control control in Controls)
            {
                if (control is Label label)
                {
                    label.Text = "Service Desk | " +
                        Database.CurrentUserName +
                        " (" + roleName + ")";

                    label.Font = new Font(
                        "Segoe UI", 16, FontStyle.Bold);
                }
            }
        }



        private void CreateInterface()
        {
            Text = "Service Desk — IT-підтримка";
            Size = new Size(1250, 750);
            MinimumSize = new Size(1000, 600);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(240, 244, 248);
            Font = new Font("Segoe UI", 11);

            Label header = new Label
            {
                Text = "Service Desk | Управління заявками",
                Dock = DockStyle.Top,
                Height = 65,
                Font = new Font("Segoe UI", 20, FontStyle.Bold),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter
            };

            FlowLayoutPanel createPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 65,
                Padding = new Padding(12),
                AutoScroll = true,
                WrapContents = false
            };

            titleBox.Width = 280;
            titleBox.MaxLength = 255;
            titleBox.PlaceholderText = "Назва проблеми";

            priorityBox.Width = 150;
            priorityBox.DropDownStyle = ComboBoxStyle.DropDownList;

            priorityBox.Items.AddRange(new string[]
            {
                "Низький",
                "Середній",
                "Високий",
                "Критичний"
            });

            priorityBox.SelectedIndex = 1;

            createPanel.Controls.Add(titleBox);
            createPanel.Controls.Add(priorityBox);
            createPanel.Controls.Add(
                MakeButton("Створити заявку", AddTicket));
            createPanel.Controls.Add(
                MakeButton("Редагувати", EditTicket));
            createPanel.Controls.Add(
                MakeButton("Видалити", DeleteTicket, true));

            FlowLayoutPanel managePanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 65,
                Padding = new Padding(12),
                AutoScroll = true,
                WrapContents = false
            };

            specialistBox.Width = 180;
            specialistBox.DropDownStyle =
                ComboBoxStyle.DropDownList;

            specialistBox.Items.AddRange(new string[]
            {
                "Не призначено",
                "Адміністратор",
                "Мережевий спеціаліст",
                "Інженер IT-підтримки"
            });

            specialistBox.SelectedIndex = 0;

            statusBox.Width = 150;
            statusBox.DropDownStyle =
                ComboBoxStyle.DropDownList;

            statusBox.Items.AddRange(new string[]
            {
                "Нова",
                "Призначена",
                "В роботі",
                "Виконана",
                "Закрита"
            });

            statusBox.SelectedIndex = 0;

            managePanel.Controls.Add(specialistBox);
            managePanel.Controls.Add(
                MakeButton("Призначити", AssignSpecialist));

            managePanel.Controls.Add(statusBox);
            managePanel.Controls.Add(
                MakeButton("Змінити статус", ChangeStatus));

            searchBox.Width = 200;
            searchBox.PlaceholderText = "Пошук заявок...";
            searchBox.TextChanged += (sender, e) => ApplySearch();

            managePanel.Controls.Add(searchBox);
            managePanel.Controls.Add(
                MakeButton("Оновити", (sender, e) => LoadTickets()));

            if (Database.CurrentUserRole == "admin")
            {
                managePanel.Controls.Add(
                    MakeButton("Історія змін", (sender, e) =>
                    {
                        using var historyForm = new HistoryForm();
                        historyForm.ShowDialog(this);
                    }));
                managePanel.Controls.Add(
    MakeButton("Статистика", (sender, e) =>
    {
        using var statisticsForm = new StatisticsForm();
        statisticsForm.ShowDialog(this);
    }));
            }
            if (Database.CurrentUserRole == "admin" ||
    Database.CurrentUserRole == "specialist")
            {
                managePanel.Controls.Add(
                    MakeButton("Обладнання", (sender, e) =>
                    {
                        using var equipmentForm = new EquipmentForm();
                        equipmentForm.ShowDialog(this);
                    }));
            }
            if (Database.CurrentUserRole == "admin")
            {
                managePanel.Controls.Add(
                    MakeButton("Обладнання заявки", (sender, e) =>
                    {
                        var row = GetSelectedRow();

                        if (row == null)
                            return;

                        int id = Convert.ToInt32(row.Cells["Id"].Value);

                        using var form = new TicketEquipmentForm(id);
                        form.ShowDialog(this);
                    }));
            }
            managePanel.Controls.Add(
    MakeButton("Коментарі", (sender, e) =>
    {
        var row = GetSelectedRow();

        if (row == null)
            return;

        int id = Convert.ToInt32(row.Cells["Id"].Value);

        using var form = new TicketCommentsForm(id);
        form.ShowDialog(this);
    }));
            tickets.Dock = DockStyle.Fill;
            tickets.BackgroundColor = Color.White;
            tickets.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;

            tickets.AllowUserToAddRows = false;
            tickets.AllowUserToDeleteRows = false;
            tickets.ReadOnly = true;
            tickets.RowHeadersVisible = false;
            tickets.MultiSelect = false;

            tickets.SelectionMode =
                DataGridViewSelectionMode.FullRowSelect;

            tickets.ColumnHeadersHeight = 40;
            tickets.RowTemplate.Height = 35;
            tickets.EnableHeadersVisualStyles = false;

            tickets.ColumnHeadersDefaultCellStyle.BackColor =
                Color.FromArgb(30, 41, 59);

            tickets.ColumnHeadersDefaultCellStyle.ForeColor =
                Color.White;

            tickets.AlternatingRowsDefaultCellStyle.BackColor =
                Color.FromArgb(241, 245, 249);

            tickets.Columns.Add("Id", "№");
            tickets.Columns.Add("Title", "Назва заявки");
            tickets.Columns.Add("Priority", "Пріоритет");
            tickets.Columns.Add("Status", "Статус");
            tickets.Columns.Add("Specialist", "Спеціаліст");
            tickets.Columns.Add("Date", "Дата створення");
            tickets.Columns.Add("Deadline", "Термін виконання");
            tickets.Columns.Add("SLA", "Стан SLA");

            tickets.Columns["Id"]!.FillWeight = 30;
            tickets.Columns["Title"]!.FillWeight = 200;

            tickets.CellClick += LoadSelectedTicket;

            Controls.Add(tickets);
            Controls.Add(managePanel);
            Controls.Add(createPanel);
            Controls.Add(header);
        }

        private Button MakeButton(
            string text,
            EventHandler action,
            bool danger = false)
        {
            Button button = new Button
            {
                Text = text,
                AutoSize = true,
                Height = 36,
                Padding = new Padding(8, 0, 8, 0),
                BackColor = danger
                    ? Color.FromArgb(220, 38, 38)
                    : Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };

            button.FlatAppearance.BorderSize = 0;
            button.Click += action;

            return button;
        }

        private void ShowError(Exception ex)
        {
            MessageBox.Show(
                "Помилка роботи з базою даних:\n" + ex.Message,
                "Помилка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        private void LoadTickets()
        {
            try
            {
                DataTable table = Database.GetTickets();

                tickets.Rows.Clear();

                foreach (DataRow item in table.Rows)
                {

                    DateTime? deadline = item.IsNull("deadline")
                        ? null
                        : Convert.ToDateTime(item["deadline"]);

                    DateTime? completed = item.IsNull("completed_at")
                        ? null
                        : Convert.ToDateTime(item["completed_at"]);

                    string sla;
                    Color slaColor;

                    if (!deadline.HasValue)
                    {
                        sla = "Не визначено";
                        slaColor = Color.White;
                    }
                    else if (completed.HasValue)
                    {
                        if (completed.Value <= deadline.Value)
                        {
                            sla = "Виконано вчасно";
                            slaColor = Color.LightBlue;
                        }
                        else
                        {
                            sla = "Виконано із запізненням";
                            slaColor = Color.PeachPuff;
                        }
                    }
                    else if (DateTime.Now > deadline.Value)
                    {
                        sla = "Прострочено";
                        slaColor = Color.LightCoral;
                    }
                    else
                    {
                        sla = "В межах терміну";
                        slaColor = Color.Honeydew;
                    }

                    int index = tickets.Rows.Add(
                        item["id"],
                        item["title"],
                        item["priority"],
                        item["status"],
                        item.IsNull("specialist")
                            ? "Не призначено"
                            : item["specialist"],
                        item.IsNull("created_at")
                            ? ""
                            : Convert.ToDateTime(item["created_at"])
                                .ToString("dd.MM.yyyy HH:mm"),
                        deadline?.ToString("dd.MM.yyyy HH:mm") ?? "",
                        sla
                    );

                    ColorPriority(tickets.Rows[index]);

                    tickets.Rows[index].Cells["SLA"].Style.BackColor = slaColor;
                    if (!item.IsNull("created_at"))
                    {
                        DateTime createdAt =
                            Convert.ToDateTime(item["created_at"]);

                        string currentStatus =
                            Convert.ToString(item["status"]) ?? "";

                        if ((currentStatus == "Нова" ||
                             currentStatus == "Призначена") &&
                            DateTime.Now > createdAt.AddHours(24))
                        {
                            tickets.Rows[index].DefaultCellStyle.BackColor =
                                Color.LightCoral;
                        }
                    }

                }

                ApplySearch();

                Text = "Service Desk — IT-підтримка | MySQL";
            }
            catch (Exception ex)
            {
                tickets.Rows.Clear();
                Text = "Service Desk — помилка завантаження";
                ShowError(ex);
            }
        }

        private DataGridViewRow? GetSelectedRow()
        {
            if (tickets.SelectedRows.Count == 0)
            {
                MessageBox.Show("Оберіть заявку в таблиці!");
                return null;
            }

            return tickets.SelectedRows[0];
        }

        private bool ValidateTicket()
        {
            if (string.IsNullOrWhiteSpace(titleBox.Text))
            {
                MessageBox.Show("Введіть назву заявки!");
                return false;
            }

            if (priorityBox.SelectedItem == null)
            {
                MessageBox.Show("Оберіть пріоритет!");
                return false;
            }

            return true;
        }

        private void AddTicket(object? sender, EventArgs e)
        {
            if (!ValidateTicket())
                return;

            try
            {
                Database.AddTicket(
                    titleBox.Text.Trim(),
                    priorityBox.Text);

                titleBox.Clear();
                LoadTickets();
                titleBox.Focus();
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void EditTicket(object? sender, EventArgs e)
        {
            var row = GetSelectedRow();

            if (row == null || !ValidateTicket())
                return;

            try
            {
                int id = Convert.ToInt32(row.Cells["Id"].Value);

                Database.UpdateTicket(
                    id,
                    titleBox.Text.Trim(),
                    priorityBox.Text);

                LoadTickets();

                MessageBox.Show("Зміни збережено в базі даних!");
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void DeleteTicket(object? sender, EventArgs e)
        {
            var row = GetSelectedRow();

            if (row == null)
                return;

            DialogResult result = MessageBox.Show(
                "Ви дійсно бажаєте видалити заявку?",
                "Підтвердження",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result != DialogResult.Yes)
                return;

            try
            {
                int id = Convert.ToInt32(row.Cells["Id"].Value);

                Database.DeleteTicket(id);

                titleBox.Clear();
                LoadTickets();
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void AssignSpecialist(object? sender, EventArgs e)
        {
            var row = GetSelectedRow();

            if (row == null)
                return;

            if (specialistBox.SelectedIndex <= 0)
            {
                MessageBox.Show("Оберіть спеціаліста!");
                return;
            }

            try
            {
                int id = Convert.ToInt32(row.Cells["Id"].Value);

                Database.AssignSpecialist(id, specialistBox.Text);

                LoadTickets();

                MessageBox.Show("Спеціаліста призначено!");
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void ChangeStatus(object? sender, EventArgs e)
        {
            var row = GetSelectedRow();

            if (row == null)
                return;

            if (statusBox.SelectedItem == null)
            {
                MessageBox.Show("Оберіть статус!");
                return;
            }

            string specialist =
                Convert.ToString(row.Cells["Specialist"].Value)
                ?? "";

            if (statusBox.Text != "Нова" &&
                (string.IsNullOrWhiteSpace(specialist) ||
                 specialist == "Не призначено"))
            {
                MessageBox.Show(
                    "Спочатку призначте спеціаліста!");
                return;
            }

            try
            {
                int id = Convert.ToInt32(row.Cells["Id"].Value);

                Database.ChangeStatus(id, statusBox.Text);

                LoadTickets();

                MessageBox.Show("Статус заявки змінено!");
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }

        private void LoadSelectedTicket(
            object? sender,
            DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            var row = tickets.Rows[e.RowIndex];

            titleBox.Text =
                Convert.ToString(row.Cells["Title"].Value);

            priorityBox.Text =
                Convert.ToString(row.Cells["Priority"].Value);

            specialistBox.Text =
                Convert.ToString(row.Cells["Specialist"].Value);

            statusBox.Text =
                Convert.ToString(row.Cells["Status"].Value);
        }

        private void ApplySearch()
        {
            string query = searchBox.Text.Trim();

            tickets.CurrentCell = null;
            tickets.ClearSelection();

            foreach (DataGridViewRow row in tickets.Rows)
            {
                string title =
                    Convert.ToString(row.Cells["Title"].Value)
                    ?? "";

                row.Visible = title.Contains(
                    query,
                    StringComparison.OrdinalIgnoreCase);
            }
        }

        private void ColorPriority(DataGridViewRow row)
        {
            string priority =
                Convert.ToString(row.Cells["Priority"].Value)
                ?? "";

            row.Cells["Priority"].Style.BackColor =
                priority switch
                {
                    "Критичний" => Color.LightCoral,
                    "Високий" => Color.PeachPuff,
                    "Середній" => Color.LightYellow,
                    "Низький" => Color.Honeydew,
                    _ => Color.White
                };
        }
    }
}
