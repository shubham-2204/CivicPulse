using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CivicPulse.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "departments",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    code = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false),
                    enabled = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_departments", x => x.id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "categories",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    code = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false),
                    department_id = table.Column<long>(type: "bigint", nullable: false),
                    icon_code = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    target_hours = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_categories", x => x.id);
                    table.CheckConstraint("CK_categories_target_hours_min", "target_hours >= 1");
                    table.ForeignKey(
                        name: "FK_categories_departments",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    email = table.Column<string>(type: "varchar(190)", maxLength: 190, nullable: false),
                    password_hash = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    display_name = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false),
                    role = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    enabled = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    department_id = table.Column<long>(type: "bigint", nullable: true),
                    date_of_birth = table.Column<DateOnly>(type: "date", nullable: true),
                    phone = table.Column<string>(type: "varchar(24)", maxLength: 24, nullable: true),
                    address = table.Column<string>(type: "varchar(250)", maxLength: 250, nullable: true),
                    city = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: true),
                    postal_code = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: true),
                    neighbourhood = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true),
                    home_latitude = table.Column<double>(type: "double", nullable: true),
                    home_longitude = table.Column<double>(type: "double", nullable: true),
                    language = table.Column<string>(type: "char(2)", fixedLength: true, maxLength: 2, nullable: false, defaultValue: "en"),
                    theme = table.Column<string>(type: "varchar(8)", maxLength: 8, nullable: false, defaultValue: "system"),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    updated_at = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.id);
                    table.CheckConstraint("CK_users_home_latitude_range", "home_latitude BETWEEN -90 AND 90");
                    table.CheckConstraint("CK_users_home_longitude_range", "home_longitude BETWEEN -180 AND 180");
                    table.CheckConstraint("CK_users_home_pair", "(home_latitude IS NULL) = (home_longitude IS NULL)");
                    table.CheckConstraint("CK_users_language_values", "language IN ('en','hi')");
                    table.CheckConstraint("CK_users_officer_department", "(role = 'OFFICER') = (department_id IS NOT NULL)");
                    table.CheckConstraint("CK_users_role_values", "role IN ('CITIZEN','OFFICER','ADMINISTRATOR')");
                    table.CheckConstraint("CK_users_theme_values", "theme IN ('light','dark','system')");
                    table.ForeignKey(
                        name: "FK_users_departments",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "administration_events",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    event_code = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    actor_user_id = table.Column<long>(type: "bigint", nullable: false),
                    target_user_id = table.Column<long>(type: "bigint", nullable: false),
                    note = table.Column<string>(type: "varchar(400)", maxLength: 400, nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_administration_events", x => x.id);
                    table.CheckConstraint("CK_administration_events_event_code", "event_code IN ('OFFICER_CREATED','OFFICER_ENABLED','OFFICER_DISABLED')");
                    table.ForeignKey(
                        name: "FK_administration_events_actor",
                        column: x => x.actor_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_administration_events_target",
                        column: x => x.target_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "complaints",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    reference = table.Column<string>(type: "varchar(24)", maxLength: 24, nullable: false),
                    title = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false),
                    description = table.Column<string>(type: "varchar(2000)", maxLength: 2000, nullable: false),
                    address = table.Column<string>(type: "varchar(250)", maxLength: 250, nullable: false),
                    latitude = table.Column<double>(type: "double", nullable: false),
                    longitude = table.Column<double>(type: "double", nullable: false),
                    category_id = table.Column<long>(type: "bigint", nullable: false),
                    department_id = table.Column<long>(type: "bigint", nullable: false),
                    reporter_id = table.Column<long>(type: "bigint", nullable: false),
                    reporter_fingerprint = table.Column<string>(type: "char(64)", fixedLength: true, maxLength: 64, nullable: false),
                    anonymous = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: false),
                    status = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    assigned_officer_id = table.Column<long>(type: "bigint", nullable: true),
                    zone_code = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    due_at = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    issue_root_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    updated_at = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    resolved_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    closed_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_complaints", x => x.id);
                    table.CheckConstraint("CK_complaints_closed_at_only_closed", "closed_at IS NULL OR status = 'CLOSED'");
                    table.CheckConstraint("CK_complaints_closed_at_required", "status <> 'CLOSED' OR closed_at IS NOT NULL");
                    table.CheckConstraint("CK_complaints_due_after_created", "due_at > created_at");
                    table.CheckConstraint("CK_complaints_fingerprint_format", "REGEXP_LIKE(reporter_fingerprint, '^[0-9a-f]{64}$', 'c')");
                    table.CheckConstraint("CK_complaints_latitude_range", "latitude BETWEEN -90 AND 90");
                    table.CheckConstraint("CK_complaints_longitude_range", "longitude BETWEEN -180 AND 180");
                    table.CheckConstraint("CK_complaints_officer_iff_assigned", "(status IN ('REPORTED','REJECTED')) = (assigned_officer_id IS NULL)");
                    table.CheckConstraint("CK_complaints_resolved_at_only_resolved", "resolved_at IS NULL OR status IN ('RESOLVED','CLOSED')");
                    table.CheckConstraint("CK_complaints_resolved_at_required", "status NOT IN ('RESOLVED','CLOSED') OR resolved_at IS NOT NULL");
                    table.CheckConstraint("CK_complaints_status_values", "status IN ('REPORTED','ASSIGNED','IN_PROGRESS','RESOLVED','CLOSED','REJECTED')");
                    table.ForeignKey(
                        name: "FK_complaints_assigned_officer",
                        column: x => x.assigned_officer_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_complaints_categories",
                        column: x => x.category_id,
                        principalTable: "categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_complaints_departments",
                        column: x => x.department_id,
                        principalTable: "departments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_complaints_issue_root",
                        column: x => x.issue_root_id,
                        principalTable: "complaints",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_complaints_reporter",
                        column: x => x.reporter_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "login_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", fixedLength: true, nullable: false),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    expires_at = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    revoked_at = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_login_sessions", x => x.id);
                    table.CheckConstraint("CK_login_sessions_expiry", "expires_at > created_at");
                    table.ForeignKey(
                        name: "FK_login_sessions_users",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "complaint_events",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    complaint_id = table.Column<long>(type: "bigint", nullable: false),
                    event_code = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    from_status = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: true),
                    to_status = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    actor_user_id = table.Column<long>(type: "bigint", nullable: false),
                    note = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: true),
                    note_kind = table.Column<string>(type: "varchar(8)", maxLength: 8, nullable: false),
                    subject_name = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_complaint_events", x => x.id);
                    table.CheckConstraint("CK_complaint_events_event_code", "event_code IN ('REPORTED','ASSIGNED','REASSIGNED','REJECTED','WORK_STARTED','PROGRESS_UPDATE','REPAIR_SUBMITTED','CITIZEN_CONFIRMED','REOPENED','DELETED','RESTORED')");
                    table.CheckConstraint("CK_complaint_events_first_event", "(event_code = 'REPORTED') = (from_status IS NULL)");
                    table.CheckConstraint("CK_complaint_events_from_status", "from_status IS NULL OR from_status IN ('REPORTED','ASSIGNED','IN_PROGRESS','RESOLVED','CLOSED','REJECTED')");
                    table.CheckConstraint("CK_complaint_events_note_kind", "note_kind IN ('USER','SYSTEM')");
                    table.CheckConstraint("CK_complaint_events_note_kind_by_code", "(event_code IN ('REPORTED','CITIZEN_CONFIRMED','DELETED','RESTORED')) = (note_kind = 'SYSTEM')");
                    table.CheckConstraint("CK_complaint_events_subject_name", "(event_code IN ('ASSIGNED','REASSIGNED')) = (subject_name IS NOT NULL)");
                    table.CheckConstraint("CK_complaint_events_to_status", "to_status IN ('REPORTED','ASSIGNED','IN_PROGRESS','RESOLVED','CLOSED','REJECTED')");
                    table.ForeignKey(
                        name: "FK_complaint_events_actor",
                        column: x => x.actor_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_complaint_events_complaints",
                        column: x => x.complaint_id,
                        principalTable: "complaints",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "complaint_evidence",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    complaint_id = table.Column<long>(type: "bigint", nullable: false),
                    purpose = table.Column<string>(type: "varchar(8)", maxLength: 8, nullable: false),
                    content_type = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    width = table.Column<int>(type: "int", nullable: false),
                    height = table.Column<int>(type: "int", nullable: false),
                    byte_size = table.Column<int>(type: "int", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_complaint_evidence", x => x.id);
                    table.CheckConstraint("CK_complaint_evidence_content_type", "content_type IN ('image/png','image/jpeg')");
                    table.CheckConstraint("CK_complaint_evidence_dimensions", "width > 0 AND height > 0 AND byte_size > 0");
                    table.CheckConstraint("CK_complaint_evidence_purpose", "purpose IN ('ORIGINAL','REPAIR')");
                    table.ForeignKey(
                        name: "FK_complaint_evidence_complaints",
                        column: x => x.complaint_id,
                        principalTable: "complaints",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "complaint_supports",
                columns: table => new
                {
                    complaint_id = table.Column<long>(type: "bigint", nullable: false),
                    citizen_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_complaint_supports", x => new { x.complaint_id, x.citizen_id });
                    table.ForeignKey(
                        name: "FK_complaint_supports_complaints",
                        column: x => x.complaint_id,
                        principalTable: "complaints",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_complaint_supports_users",
                        column: x => x.citizen_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "evidence_content",
                columns: table => new
                {
                    evidence_id = table.Column<long>(type: "bigint", nullable: false),
                    content = table.Column<byte[]>(type: "longblob", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_evidence_content", x => x.evidence_id);
                    table.ForeignKey(
                        name: "FK_evidence_content_complaint_evidence",
                        column: x => x.evidence_id,
                        principalTable: "complaint_evidence",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.InsertData(
                table: "departments",
                columns: new[] { "id", "code", "enabled", "name" },
                values: new object[,]
                {
                    { 1L, "ROADS", true, "Roads and Infrastructure" },
                    { 2L, "STREET_LIGHTING", true, "Street Lighting" },
                    { 3L, "SANITATION", true, "Sanitation" },
                    { 4L, "WATER_SERVICES", true, "Water Services" },
                    { 5L, "SEWERAGE_DRAINAGE", true, "Sewerage and Drainage" },
                    { 6L, "ANIMAL_CONTROL", true, "Animal Control" },
                    { 7L, "ENFORCEMENT_VIGILANCE", true, "Enforcement and Vigilance" },
                    { 8L, "HORTICULTURE", true, "Horticulture" },
                    { 9L, "PUBLIC_HEALTH", true, "Public Health" }
                });

            migrationBuilder.InsertData(
                table: "categories",
                columns: new[] { "id", "code", "department_id", "icon_code", "name", "target_hours" },
                values: new object[,]
                {
                    { 1L, "ROADS", 1L, "road", "Roads", 168 },
                    { 2L, "STREETLIGHTS", 2L, "streetlight", "Streetlights", 48 },
                    { 3L, "GARBAGE", 3L, "garbage", "Garbage", 24 },
                    { 4L, "WATER_SUPPLY", 4L, "water", "Water supply", 48 },
                    { 5L, "DRAINAGE", 5L, "drain", "Drainage", 72 },
                    { 6L, "SEWER_OVERFLOW", 5L, "sewer", "Sewer overflow", 24 },
                    { 7L, "WATERLOGGING", 5L, "waterlogging", "Waterlogging", 24 },
                    { 8L, "STRAY_ANIMALS", 6L, "animal", "Stray animals", 48 },
                    { 9L, "DEAD_ANIMAL_REMOVAL", 6L, "carcass", "Dead animal removal", 12 },
                    { 10L, "ENCROACHMENT", 7L, "encroachment", "Encroachment", 168 },
                    { 11L, "ILLEGAL_HOARDINGS", 7L, "hoarding", "Illegal hoardings", 120 },
                    { 12L, "PARKS_AND_GARDENS", 8L, "park", "Parks and gardens", 168 },
                    { 13L, "FALLEN_TREES", 8L, "tree", "Fallen trees", 24 },
                    { 14L, "PUBLIC_TOILETS", 3L, "toilet", "Public toilets", 48 },
                    { 15L, "MOSQUITO_CONTROL", 9L, "mosquito", "Mosquito control", 72 },
                    { 16L, "DAMAGED_FOOTPATHS", 1L, "footpath", "Damaged footpaths", 168 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_administration_events_actor",
                table: "administration_events",
                column: "actor_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_administration_events_target",
                table: "administration_events",
                column: "target_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_categories_department",
                table: "categories",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "UX_categories_code",
                table: "categories",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_categories_name",
                table: "categories",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_complaint_events_actor",
                table: "complaint_events",
                column: "actor_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_complaint_events_timeline",
                table: "complaint_events",
                columns: new[] { "complaint_id", "created_at", "id" });

            migrationBuilder.CreateIndex(
                name: "IX_complaint_evidence_complaint",
                table: "complaint_evidence",
                columns: new[] { "complaint_id", "id" });

            migrationBuilder.CreateIndex(
                name: "IX_complaint_supports_citizen",
                table: "complaint_supports",
                column: "citizen_id");

            migrationBuilder.CreateIndex(
                name: "IX_complaints_category_geo",
                table: "complaints",
                columns: new[] { "category_id", "latitude", "longitude" });

            migrationBuilder.CreateIndex(
                name: "IX_complaints_created",
                table: "complaints",
                columns: new[] { "created_at", "id" },
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "IX_complaints_deleted_at",
                table: "complaints",
                column: "deleted_at");

            migrationBuilder.CreateIndex(
                name: "IX_complaints_department_status",
                table: "complaints",
                columns: new[] { "department_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_complaints_issue_root",
                table: "complaints",
                columns: new[] { "issue_root_id", "deleted_at", "status", "reporter_fingerprint" });

            migrationBuilder.CreateIndex(
                name: "IX_complaints_officer_status",
                table: "complaints",
                columns: new[] { "assigned_officer_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_complaints_reporter_created",
                table: "complaints",
                columns: new[] { "reporter_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_complaints_reporter_fingerprint",
                table: "complaints",
                column: "reporter_fingerprint");

            migrationBuilder.CreateIndex(
                name: "IX_complaints_status_created",
                table: "complaints",
                columns: new[] { "status", "created_at" });

            migrationBuilder.CreateIndex(
                name: "UX_complaints_reference",
                table: "complaints",
                column: "reference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_departments_code",
                table: "departments",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_departments_name",
                table: "departments",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_login_sessions_user_id",
                table: "login_sessions",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_users_department_enabled",
                table: "users",
                columns: new[] { "department_id", "enabled" });

            migrationBuilder.CreateIndex(
                name: "IX_users_role_enabled",
                table: "users",
                columns: new[] { "role", "enabled" });

            migrationBuilder.CreateIndex(
                name: "UX_users_email",
                table: "users",
                column: "email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "administration_events");

            migrationBuilder.DropTable(
                name: "complaint_events");

            migrationBuilder.DropTable(
                name: "complaint_supports");

            migrationBuilder.DropTable(
                name: "evidence_content");

            migrationBuilder.DropTable(
                name: "login_sessions");

            migrationBuilder.DropTable(
                name: "complaint_evidence");

            migrationBuilder.DropTable(
                name: "complaints");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropTable(
                name: "categories");

            migrationBuilder.DropTable(
                name: "departments");
        }
    }
}
