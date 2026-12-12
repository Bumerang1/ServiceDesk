
using System;
using System.Data;
using MySqlConnector;

namespace ServiceDesk
{
    internal static class Database
    {
        public static int CurrentUserId { get; private set; }
        public static string CurrentUserName { get; private set; } = "";
        public static string CurrentUserRole { get; private set; } = "";

        public static void SetCurrentUser(
            int id, string name, string role)
        {
            CurrentUserId = id;
            CurrentUserName = name;
            CurrentUserRole = role;
        }

        private static void RequireRole(params string[] roles)
        {
            if (CurrentUserId <= 0 ||
                Array.IndexOf(roles, CurrentUserRole) < 0)
            {
                throw new UnauthorizedAccessException(
                    "Недостатньо прав доступу!");
            }
        }

        public static MySqlConnection GetConnection()
        {
            string? password = Environment.GetEnvironmentVariable(
                "SERVICEDESK_DB_PASSWORD");

            if (string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    "Не налаштовано пароль бази даних.");
            }

            var builder = new MySqlConnectionStringBuilder
            {
                Server = "localhost",
                Port = 3306,
                Database = "servicedesk",
                UserID = "servicedesk_app",
                Password = password,
                ConnectionTimeout = 5
            };

            return new MySqlConnection(builder.ConnectionString);
        }

        public static bool TestConnection(out string error)
        {
            try
            {
                using var connection = GetConnection();
                connection.Open();
                error = "";
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static DataTable GetTickets()
        {
            RequireRole("admin", "specialist", "user");

            using var connection = GetConnection();
            connection.Open();

            string sql = @"SELECT t.id, t.title, t.priority,
                           t.status,
                           COALESCE(u.full_name, t.specialist,
                           'Не призначено') AS specialist,
                           t.created_at,
t.deadline,
t.completed_at
                           FROM tickets t
                           LEFT JOIN users u ON t.assigned_to = u.id";

            if (CurrentUserRole == "user")
            {
                sql += " WHERE t.created_by = @userId";
            }
            else if (CurrentUserRole == "specialist")
            {
                sql += " WHERE t.assigned_to = @userId";
            }

            sql += " ORDER BY t.id";

            using var command = new MySqlCommand(sql, connection);

            if (CurrentUserRole != "admin")
            {
                command.Parameters.AddWithValue(
                    "@userId", CurrentUserId);
            }

            using var reader = command.ExecuteReader();

            DataTable table = new DataTable();
            table.Load(reader);

            return table;
        }

        public static DataTable GetSpecialists()
        {
            RequireRole("admin");

            using var connection = GetConnection();
            connection.Open();

            string sql = @"SELECT id, full_name
                           FROM users
                           WHERE role = 'specialist'
                           ORDER BY full_name";

            using var command = new MySqlCommand(sql, connection);
            using var reader = command.ExecuteReader();

            DataTable table = new DataTable();
            table.Load(reader);

            return table;
        }


        public static void AddTicket(string title, string priority)
        {
            RequireRole("admin", "user");

            using var connection = GetConnection();
            connection.Open();

            using var transaction = connection.BeginTransaction();

            string sql = @"INSERT INTO tickets
                   (title, priority, status,
                    specialist, created_by)
                   VALUES
                   (@title, @priority, 'Нова',
                    'Не призначено', @userId)";

            using var command = new MySqlCommand(
                sql, connection, transaction);

            command.Parameters.AddWithValue("@title", title);
            command.Parameters.AddWithValue("@priority", priority);
            command.Parameters.AddWithValue("@userId", CurrentUserId);

            command.ExecuteNonQuery();

            int ticketId = checked((int)command.LastInsertedId);

            AddHistory(
                connection,
                transaction,
                ticketId,
                "Створення заявки",
                null,
                title + " | Пріоритет: " + priority);

            transaction.Commit();
        }



        public static void UpdateTicket(
            int id, string title, string priority)
        {
            RequireRole("admin");

            using var connection = GetConnection();
            connection.Open();

            using var transaction = connection.BeginTransaction();

            string oldTitle;
            string oldPriority;

            string selectSql = @"SELECT title, priority
                         FROM tickets
                         WHERE id = @id
                         FOR UPDATE";

            using (var selectCommand = new MySqlCommand(
                selectSql, connection, transaction))
            {
                selectCommand.Parameters.AddWithValue("@id", id);

                using var reader = selectCommand.ExecuteReader();

                if (!reader.Read())
                {
                    throw new InvalidOperationException(
                        "Заявку не знайдено.");
                }

                oldTitle = reader.GetString(0);
                oldPriority = reader.GetString(1);
            }

            string sql = @"UPDATE tickets
                   SET title = @title,
                       priority = @priority
                   WHERE id = @id";

            using var command = new MySqlCommand(
                sql, connection, transaction);

            command.Parameters.AddWithValue("@id", id);
            command.Parameters.AddWithValue("@title", title);
            command.Parameters.AddWithValue("@priority", priority);

            command.ExecuteNonQuery();

            if (oldTitle != title)
            {
                AddHistory(
                    connection,
                    transaction,
                    id,
                    "Зміна назви",
                    oldTitle,
                    title);
            }

            if (oldPriority != priority)
            {
                AddHistory(
                    connection,
                    transaction,
                    id,
                    "Зміна пріоритету",
                    oldPriority,
                    priority);
            }

            transaction.Commit();
        }



        public static void DeleteTicket(int id)
        {
            RequireRole("admin");

            using var connection = GetConnection();
            connection.Open();

            using var transaction = connection.BeginTransaction();

            string oldTitle;

            using (var selectCommand = new MySqlCommand(
                "SELECT title FROM tickets WHERE id = @id FOR UPDATE",
                connection, transaction))
            {
                selectCommand.Parameters.AddWithValue("@id", id);

                object? result = selectCommand.ExecuteScalar();

                if (result == null || result == DBNull.Value)
                {
                    throw new InvalidOperationException(
                        "Заявку не знайдено.");
                }

                oldTitle = Convert.ToString(result) ?? "";
            }

            string sql = "DELETE FROM tickets WHERE id = @id";

            using var command = new MySqlCommand(
                sql, connection, transaction);

            command.Parameters.AddWithValue("@id", id);

            command.ExecuteNonQuery();

            AddHistory(
                connection,
                transaction,
                id,
                "Видалення заявки",
                oldTitle,
                null);

            transaction.Commit();
        }



        public static void AssignSpecialist(
            int id, string specialist)
        {
            RequireRole("admin");

            using var connection = GetConnection();
            connection.Open();

            using var transaction = connection.BeginTransaction();

            string oldSpecialist;
            string oldStatus;

            string selectSql = @"SELECT
        COALESCE(specialist, 'Не призначено'),
        status
        FROM tickets
        WHERE id = @id
        FOR UPDATE";

            using (var selectCommand = new MySqlCommand(
                selectSql, connection, transaction))
            {
                selectCommand.Parameters.AddWithValue("@id", id);

                using var reader = selectCommand.ExecuteReader();

                if (!reader.Read())
                {
                    throw new InvalidOperationException(
                        "Заявку не знайдено.");
                }

                oldSpecialist = reader.GetString(0);
                oldStatus = reader.GetString(1);
            }

            string sql = @"UPDATE tickets t
                   JOIN users u
                   ON u.full_name = @specialist
                   AND u.role = 'specialist'
                   SET t.assigned_to = u.id,
                       t.specialist = u.full_name,
                       t.status = CASE
                           WHEN t.status = 'Нова'
                           THEN 'Призначена'
                           ELSE t.status
                       END
                   WHERE t.id = @id";

            using var command = new MySqlCommand(
                sql, connection, transaction);

            command.Parameters.AddWithValue("@id", id);
            command.Parameters.AddWithValue(
                "@specialist", specialist);

            if (command.ExecuteNonQuery() == 0)
            {
                throw new InvalidOperationException(
                    "Не знайдено заявку або спеціаліста.");
            }

            if (oldSpecialist != specialist)
            {
                AddHistory(
                    connection,
                    transaction,
                    id,
                    "Призначення спеціаліста",
                    oldSpecialist,
                    specialist);
            }

            if (oldStatus == "Нова")
            {
                AddHistory(
                    connection,
                    transaction,
                    id,
                    "Зміна статусу",
                    oldStatus,
                    "Призначена");
            }

            transaction.Commit();
        }



        public static void ChangeStatus(int id, string status)
        {
            RequireRole("admin", "specialist");

            string[] allowedStatuses =
            {
        "Нова",
        "Призначена",
        "В роботі",
        "Виконана",
        "Закрита"
    };

            if (Array.IndexOf(allowedStatuses, status) < 0)
            {
                throw new InvalidOperationException(
                    "Неприпустимий статус.");
            }

            using var connection = GetConnection();
            connection.Open();

            using var transaction = connection.BeginTransaction();

            string condition = @" WHERE id = @id
        AND (@status = 'Нова'
        OR assigned_to IS NOT NULL)";

            if (CurrentUserRole == "specialist")
            {
                condition += " AND assigned_to = @userId";
            }

            string oldStatus;

            using (var selectCommand = new MySqlCommand(
                "SELECT status FROM tickets" +
                condition + " FOR UPDATE",
                connection, transaction))
            {
                selectCommand.Parameters.AddWithValue("@id", id);
                selectCommand.Parameters.AddWithValue("@status", status);

                if (CurrentUserRole == "specialist")
                {
                    selectCommand.Parameters.AddWithValue(
                        "@userId", CurrentUserId);
                }

                object? result = selectCommand.ExecuteScalar();

                if (result == null || result == DBNull.Value)
                {
                    throw new InvalidOperationException(
                        "Заявку не знайдено або зміна статусу заборонена.");
                }

                oldStatus = Convert.ToString(result) ?? "";
            }

            if (oldStatus == status)
            {
                transaction.Commit();
                return;
            }

            string sql = "UPDATE tickets SET status = @status"
                         + condition;

            using var command = new MySqlCommand(
                sql, connection, transaction);

            command.Parameters.AddWithValue("@id", id);
            command.Parameters.AddWithValue("@status", status);

            if (CurrentUserRole == "specialist")
            {
                command.Parameters.AddWithValue(
                    "@userId", CurrentUserId);
            }

            if (command.ExecuteNonQuery() == 0)
            {
                throw new InvalidOperationException(
                    "Заявку не знайдено або зміна статусу заборонена.");
            }

            AddHistory(
                connection,
                transaction,
                id,
                "Зміна статусу",
                oldStatus,
                status);

            transaction.Commit();
        }


        private static void AddHistory(
            MySqlConnection connection,
            MySqlTransaction transaction,
            int ticketId,
            string action,
            string? oldValue,
            string? newValue)
        {
            string sql = @"INSERT INTO ticket_history
                   (ticket_id, user_id, action,
                    old_value, new_value)
                   VALUES
                   (@ticketId, @userId, @action,
                    @oldValue, @newValue)";

            using var command = new MySqlCommand(
                sql, connection, transaction);

            command.Parameters.AddWithValue(
                "@ticketId", ticketId);

            command.Parameters.AddWithValue(
                "@userId", CurrentUserId);

            command.Parameters.AddWithValue(
                "@action", action);

            command.Parameters.AddWithValue(
                "@oldValue", (object?)oldValue ?? DBNull.Value);

            command.Parameters.AddWithValue(
                "@newValue", (object?)newValue ?? DBNull.Value);

            command.ExecuteNonQuery();
        }

        public static DataTable GetHistory()
        {
            RequireRole("admin");

            using var connection = GetConnection();
            connection.Open();

            string sql = @"SELECT
        h.id,
        h.ticket_id,
        COALESCE(u.full_name, 'Невідомо') AS user_name,
        h.action,
        h.old_value,
        h.new_value,
        h.changed_at
        FROM ticket_history h
        LEFT JOIN users u ON h.user_id = u.id
        ORDER BY h.changed_at DESC, h.id DESC";

            using var command = new MySqlCommand(sql, connection);
            using var reader = command.ExecuteReader();

            DataTable table = new DataTable();
            table.Load(reader);

            return table;
        }

    }
}
