using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuestBooking.Context.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("SET LOCAL search_path TO public");
            migrationBuilder.Sql("""
                CREATE TABLE users (
                    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                    full_name text NOT NULL,
                    phone text,
                    email text UNIQUE,
                    telegram_id bigint UNIQUE,
                    login text UNIQUE,
                    password_hash text,
                    -- Коды UserRole в приложении: 0 — клиент, 1 — администратор.
                    role integer NOT NULL DEFAULT 0 CHECK (role IN (0, 1)),
                    created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    created_by text,
                    updated_at timestamptz,
                    updated_by text,
                    deleted_at timestamptz,
                    deleted_by text
                );
                CREATE TABLE locations (
                    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                    name text NOT NULL,
                    city text NOT NULL,
                    address text NOT NULL,
                    metro text,
                    map_url text,
                    contact_phone text,
                    created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    created_by text,
                    updated_at timestamptz,
                    updated_by text,
                    deleted_at timestamptz,
                    deleted_by text
                );
                CREATE TABLE difficulties (
                    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                    name text NOT NULL UNIQUE,
                    created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    created_by text,
                    updated_at timestamptz,
                    updated_by text,
                    deleted_at timestamptz,
                    deleted_by text
                );
                CREATE TABLE genres (
                    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                    name text NOT NULL UNIQUE,
                    created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    created_by text,
                    updated_at timestamptz,
                    updated_by text,
                    deleted_at timestamptz,
                    deleted_by text
                );
                CREATE TABLE quests (
                    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                    location_id uuid NOT NULL REFERENCES locations (id),
                    difficulty_id uuid NOT NULL REFERENCES difficulties (id),
                    title text NOT NULL,
                    description text,
                    duration_minutes integer NOT NULL CHECK (duration_minutes > 0),
                    min_players integer NOT NULL CHECK (min_players > 0),
                    max_players integer NOT NULL CHECK (max_players >= min_players),
                    min_age integer NOT NULL DEFAULT 0 CHECK (min_age >= 0),
                    has_actors boolean NOT NULL DEFAULT false,
                    is_active boolean NOT NULL DEFAULT true,
                    created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    created_by text,
                    updated_at timestamptz,
                    updated_by text,
                    deleted_at timestamptz,
                    deleted_by text
                );
                CREATE TABLE quest_genres (
                    quest_id uuid NOT NULL REFERENCES quests (id),
                    genre_id uuid NOT NULL REFERENCES genres (id),
                    PRIMARY KEY (quest_id, genre_id)
                );
                CREATE TABLE sessions (
                    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                    quest_id uuid NOT NULL REFERENCES quests (id),
                    starts_at timestamptz NOT NULL,
                    price_kopecks bigint NOT NULL CHECK (price_kopecks >= 0),
                    is_open boolean NOT NULL DEFAULT true,
                    created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    created_by text,
                    updated_at timestamptz,
                    updated_by text,
                    deleted_at timestamptz,
                    deleted_by text
                );
                CREATE TABLE bookings (
                    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                    session_id uuid NOT NULL REFERENCES sessions (id),
                    user_id uuid NOT NULL REFERENCES users (id),
                    player_count integer NOT NULL CHECK (player_count > 0),
                    -- При создании брони приложение копирует сюда цену сеанса в копейках.
                    total_price bigint NOT NULL CHECK (total_price >= 0),
                    -- Коды BookingStatus: 0 — ожидает, 1 — подтверждена, 2 — отменена, 3 — завершена.
                    status integer NOT NULL DEFAULT 0 CHECK (status IN (0, 1, 2, 3)),
                    completed_at timestamptz,
                    created_at timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    created_by text,
                    updated_at timestamptz,
                    updated_by text,
                    deleted_at timestamptz,
                    deleted_by text
                );
                CREATE UNIQUE INDEX sessions_active_start
                    ON sessions (quest_id, starts_at)
                    WHERE deleted_at IS NULL;
                -- Отмена или мягкое удаление брони освобождает сеанс.
                CREATE UNIQUE INDEX one_booking_per_session
                    ON bookings (session_id)
                    WHERE status <> 2 AND deleted_at IS NULL;
                INSERT INTO difficulties (name) VALUES
                    ('Очень лёгкая'),
                    ('Лёгкая'),
                    ('Средняя'),
                    ('Сложная'),
                    ('Экспертная');
                INSERT INTO genres (name) VALUES
                    ('Детектив'),
                    ('Хоррор'),
                    ('Приключения'),
                    ('Мистика'),
                    ('Фантастика'),
                    ('Фэнтези'),
                    ('Исторический'),
                    ('Комедия');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bookings",
                schema: "public");

            migrationBuilder.DropTable(
                name: "quest_genres",
                schema: "public");

            migrationBuilder.DropTable(
                name: "sessions",
                schema: "public");

            migrationBuilder.DropTable(
                name: "users",
                schema: "public");

            migrationBuilder.DropTable(
                name: "genres",
                schema: "public");

            migrationBuilder.DropTable(
                name: "quests",
                schema: "public");

            migrationBuilder.DropTable(
                name: "difficulties",
                schema: "public");

            migrationBuilder.DropTable(
                name: "locations",
                schema: "public");
        }
    }
}
