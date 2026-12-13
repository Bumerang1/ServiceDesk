-- Service Desk: initial database schema for MySQL 8.4.
-- Run on a new installation as a database administrator.
-- No personal data, passwords or sample accounts are included.
SET NAMES utf8mb4;
CREATE DATABASE IF NOT EXISTS servicedesk CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE servicedesk;

CREATE TABLE IF NOT EXISTS users (
    id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    username VARCHAR(50) NOT NULL,
    password_hash VARCHAR(255) NOT NULL,
    full_name VARCHAR(100) NOT NULL,
    role ENUM('admin','specialist','user') NOT NULL,
    created_at DATETIME DEFAULT CURRENT_TIMESTAMP,
    UNIQUE KEY username (username)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS tickets (
    id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    title VARCHAR(255) NOT NULL,
    priority VARCHAR(30) NOT NULL,
    status VARCHAR(30) NOT NULL,
    specialist VARCHAR(100) DEFAULT NULL,
    created_at DATETIME DEFAULT CURRENT_TIMESTAMP,
    created_by INT DEFAULT NULL,
    assigned_to INT DEFAULT NULL,
    deadline DATETIME DEFAULT NULL,
    completed_at DATETIME DEFAULT NULL,
    KEY created_by (created_by),
    KEY assigned_to (assigned_to),
    CONSTRAINT tickets_ibfk_1 FOREIGN KEY (created_by) REFERENCES users(id),
    CONSTRAINT tickets_ibfk_2 FOREIGN KEY (assigned_to) REFERENCES users(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS ticket_history (
    id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    ticket_id INT NOT NULL,
    user_id INT DEFAULT NULL,
    action VARCHAR(100) NOT NULL,
    old_value TEXT,
    new_value TEXT,
    changed_at DATETIME DEFAULT CURRENT_TIMESTAMP,
    KEY user_id (user_id),
    KEY ticket_id (ticket_id),
    CONSTRAINT ticket_history_ibfk_1 FOREIGN KEY (user_id) REFERENCES users(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

DELIMITER //
CREATE TRIGGER IF NOT EXISTS tickets_before_insert
BEFORE INSERT ON tickets FOR EACH ROW
BEGIN
    SET NEW.deadline = DATE_ADD(NEW.created_at, INTERVAL CASE NEW.priority
        WHEN 'Критичний' THEN 2
        WHEN 'Високий' THEN 8
        WHEN 'Середній' THEN 24
        WHEN 'Низький' THEN 48
        ELSE 24 END HOUR);
END//

CREATE TRIGGER IF NOT EXISTS tickets_before_update
BEFORE UPDATE ON tickets FOR EACH ROW
BEGIN
    IF NEW.priority <> OLD.priority THEN
        SET NEW.deadline = DATE_ADD(NEW.created_at, INTERVAL CASE NEW.priority
            WHEN 'Критичний' THEN 2
            WHEN 'Високий' THEN 8
            WHEN 'Середній' THEN 24
            WHEN 'Низький' THEN 48
            ELSE 24 END HOUR);
    END IF;
    IF NEW.status IN ('Виконана', 'Закрита') THEN
        SET NEW.completed_at = COALESCE(OLD.completed_at, NOW());
    ELSE
        SET NEW.completed_at = NULL;
    END IF;
END//
DELIMITER ;

-- Configure the servicedesk_app account separately before starting the app.

-- Equipment inventory
CREATE TABLE IF NOT EXISTS equipment (
    id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    inventory_number VARCHAR(50) NOT NULL UNIQUE,
    name VARCHAR(150) NOT NULL,
    category VARCHAR(50) NOT NULL,
    room VARCHAR(50) NOT NULL,
    employee VARCHAR(100),
    created_at DATETIME DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4
COLLATE=utf8mb4_unicode_ci;

-- Many-to-many relationship
CREATE TABLE IF NOT EXISTS ticket_equipment (
    ticket_id INT NOT NULL,
    equipment_id INT NOT NULL,
    PRIMARY KEY (ticket_id, equipment_id),
    FOREIGN KEY (ticket_id)
        REFERENCES tickets(id) ON DELETE CASCADE,
    FOREIGN KEY (equipment_id)
        REFERENCES equipment(id) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4
COLLATE=utf8mb4_unicode_ci;

-- Ticket comments
CREATE TABLE IF NOT EXISTS ticket_comments (
    id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    ticket_id INT NOT NULL,
    user_id INT NOT NULL,
    comment_text TEXT NOT NULL,
    created_at DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (ticket_id)
        REFERENCES tickets(id) ON DELETE CASCADE,
    FOREIGN KEY (user_id)
        REFERENCES users(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4
COLLATE=utf8mb4_unicode_ci;